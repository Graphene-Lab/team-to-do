using EncryptedMessaging;
using TeamToDo.Core.Domain;

namespace TeamToDo.Core.Protocol;

/// <summary>
/// Transport that rides on the encrypted messaging channel: the packets are addressed to a user id and
/// routed by the cloud router (RouterServer).
/// <para>
/// The router forwards a packet only when the recipient already knows the sender, so the first contact is
/// introduced with our contact card. The packet is sent more than once (the receiver discards the
/// duplicates by message id) because the router does not queue a direct packet for a recipient that is
/// momentarily between two polls.
/// </para>
/// </summary>
public sealed class EncryptedTransport : IProtocolTransport
{
    private const int MaxAttempts = 3;

    private readonly Context _context;
    private readonly List<PendingPacket> _pending = new();
    private readonly object _gate = new();
    private Task _worker;
    private bool _disposed;

    public EncryptedTransport(Context context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _context.OnContactEvent += OnMessage;
    }

    public bool IsConnected => _context.IsConnected;

    public string UserId => _context.My.Id.ToString();

    public string PublicKey => _context.My.GetPublicKey();

    public event Action<Command, ProtocolEnvelope, string> Received;

    public bool Send(ProtocolRecipient recipient, Command command, ProtocolEnvelope envelope)
    {
        if (_disposed || string.IsNullOrWhiteSpace(recipient.PublicKey))
            return false;

        lock (_gate)
            _pending.Add(new PendingPacket(recipient, command, envelope, 0, DateTime.UtcNow, DateTime.UtcNow));
        Services.Diag.Log($"send queue {command} to {recipient.UserId} connected={IsConnected}");
        EnsureWorker();
        return true;
    }

    private void EnsureWorker()
    {
        if (_worker != null)
            return;
        lock (_gate)
            _worker ??= Task.Run(WorkerLoopAsync);
    }

    private async Task WorkerLoopAsync()
    {
        while (!_disposed)
        {
            PendingPacket due = null;
            lock (_gate)
            {
                var now = DateTime.UtcNow;
                due = _pending.FirstOrDefault(x => x.DueUtc <= now);
                if (due != null)
                    _pending.Remove(due);
            }

            if (due == null)
            {
                await Task.Delay(100).ConfigureAwait(false);
                continue;
            }

            if (!_context.IsConnected)
            {
                // The packet is kept while the device is offline (up to two minutes).
                if (DateTime.UtcNow - due.CreatedUtc < TimeSpan.FromMinutes(2))
                {
                    lock (_gate)
                        _pending.Add(due with { DueUtc = DateTime.UtcNow.AddSeconds(2) });
                }

                continue;
            }

            try
            {
                SendOnce(due);
                Services.Diag.Log($"sent {due.Command} to {due.Recipient.UserId} attempt={due.Attempts + 1}");
            }
            catch (Exception exception)
            {
                Services.Diag.Log($"send failed {due.Command}: {exception.Message}");
            }

            if (due.Attempts + 1 < MaxAttempts && !_disposed)
            {
                var delay = due.Attempts == 0 ? 1200 : 2500;
                lock (_gate)
                    _pending.Add(due with
                    {
                        Attempts = due.Attempts + 1,
                        DueUtc = DateTime.UtcNow.AddMilliseconds(delay)
                    });
            }
        }
    }

    private void SendOnce(PendingPacket packet)
    {
        var contact = ResolveContact(packet.Recipient);
        if (contact == null)
            return;

        _context.Messaging.SendCommandToSubApplication(contact, ProtocolCommands.AppId,
            (ushort)packet.Command, true, true, ProtocolJson.SerializeBytes(packet.Envelope));
    }

    private Contact ResolveContact(ProtocolRecipient recipient)
    {
        if (!ulong.TryParse(recipient.UserId, out var userId))
            return null;

        var existing = _context.Contacts.GetContactByUserID(userId);
        if (existing != null)
            return existing;

        Services.Diag.Log($"introduce contact {recipient.UserId}");
        // SendMyContact.Send introduces us to the recipient: without the contact card the recipient
        // discards the messages coming from an unknown user.
        return _context.Contacts.AddContactByKeys(recipient.PublicKey, null, Modality.Client,
            Contacts.SendMyContact.Send);
    }

    private void OnMessage(Message message)
    {
        if (message == null)
            return;

        Services.Diag.Log($"event type={message.Type} from={message.Contact?.UserId}");

        if (message.Type != MessageFormat.MessageType.SubApplicationCommandWithParameters &&
            message.Type != MessageFormat.MessageType.SubApplicationCommandWithData)
            return;

        if (!message.GetSubApplicationCommand(out var appId, out var command, out var parameters))
            return;
        if (appId != ProtocolCommands.AppId || parameters == null || parameters.Count == 0)
            return;

        var envelope = ProtocolJson.Deserialize<ProtocolEnvelope>(parameters[0]);
        if (envelope == null)
            return;

        if (string.IsNullOrEmpty(envelope.SenderId) && message.Contact?.UserId != null)
            envelope.SenderId = message.Contact.UserId.Value.ToString();

        Services.Diag.Log($"received {command} from {envelope.SenderId}");
        Received?.Invoke((Command)command, envelope, envelope.SenderId);
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        _context.OnContactEvent -= OnMessage;
    }

    private sealed record PendingPacket(ProtocolRecipient Recipient, Command Command, ProtocolEnvelope Envelope,
        int Attempts, DateTime DueUtc, DateTime CreatedUtc);
}
