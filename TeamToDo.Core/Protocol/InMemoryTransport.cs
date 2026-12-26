using TeamToDo.Core.Domain;

namespace TeamToDo.Core.Protocol;

/// <summary>
/// Transport used by the self-check and by the offline preview of the application: it delivers the
/// envelopes to the peers registered on the same instance, without a network connection.
/// </summary>
public sealed class InMemoryTransport : IProtocolTransport
{
    private readonly Dictionary<string, InMemoryTransport> _network;
    private readonly string _userId;
    private readonly string _publicKey;
    private bool _connected = true;

    public InMemoryTransport(Dictionary<string, InMemoryTransport> network, string userId, string publicKey)
    {
        _network = network;
        _userId = userId;
        _publicKey = publicKey;
        _network[userId] = this;
    }

    public bool IsConnected => _connected;

    public string UserId => _userId;

    public string PublicKey => _publicKey;

    public event Action<Command, ProtocolEnvelope, string> Received;

    /// <summary>Simulates a network failure for the given device.</summary>
    public void SetConnected(bool connected) => _connected = connected;

    public bool Send(ProtocolRecipient recipient, Command command, ProtocolEnvelope envelope)
    {
        if (!_connected)
            return false;
        if (!_network.TryGetValue(recipient.UserId, out var peer) || !peer._connected)
            return false;

        envelope.SenderId = _userId;
        envelope.SenderPublicKey = _publicKey;
        // Delivered in send order, like a router: the receiver only queues the command (ProcessPending
        // applies it), so this never re-enters the sender.
        peer.Deliver(command, ProtocolJson.Deserialize<ProtocolEnvelope>(ProtocolJson.Serialize(envelope)));
        return true;
    }

    /// <summary>Delivers an envelope locally, as the router would do.</summary>
    public void Deliver(Command command, ProtocolEnvelope envelope) => Received?.Invoke(command, envelope, envelope.SenderId);

    public void Dispose()
    {
        _connected = false;
        _network.Remove(_userId);
    }
}
