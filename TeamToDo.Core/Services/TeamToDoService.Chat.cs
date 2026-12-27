using TeamToDo.Core.Domain;
using TeamToDo.Core.Protocol;

namespace TeamToDo.Core.Services;

public sealed partial class TeamToDoService
{
    /// <summary>Sends a direct message (chat) to a known contact, with or without a shared team.</summary>
    public DirectMessage SendDirectMessage(string toUserId, string body)
    {
        if (string.IsNullOrWhiteSpace(body))
            throw new DomainException(DomainError.MessageRequired);
        if (string.IsNullOrWhiteSpace(toUserId) || toUserId == MeId)
            throw new DomainException(DomainError.NotFound);
        var publicKey = ContactPublicKey(toUserId);
        if (string.IsNullOrEmpty(publicKey))
            throw new DomainException(DomainError.NotFound);

        var message = new DirectMessage
        {
            FromUserId = MeId,
            FromName = State.Me?.DisplayName,
            ToUserId = toUserId,
            Body = body.Trim(),
            CreatedUtc = _clock()
        };
        State.DirectMessages.Insert(0, message);
        if (Transport != null)
        {
            var envelope = NewEnvelope(null).WithPayload(message);
            Transport.Send(new ProtocolRecipient(toUserId, publicKey), Command.DirectMessage, envelope);
        }

        Persist();
        return message;
    }

    /// <summary>Public key of a contact: the known contacts first, then the team memberships.</summary>
    public string ContactPublicKey(string userId)
    {
        var known = State.KnownUsers.FirstOrDefault(x => x.UserId == userId);
        if (!string.IsNullOrEmpty(known?.PublicKey))
            return known.PublicKey;
        return State.Memberships.FirstOrDefault(x => x.UserId == userId && !string.IsNullOrEmpty(x.PublicKey))?.PublicKey;
    }

    /// <summary>Conversation with a contact, oldest first.</summary>
    public IReadOnlyList<DirectMessage> Conversation(string userId) =>
        State.DirectMessages
            .Where(x => (x.FromUserId == userId && x.ToUserId == MeId) || (x.FromUserId == MeId && x.ToUserId == userId))
            .OrderBy(x => x.CreatedUtc)
            .ToList();

    /// <summary>Messages received from a contact and not yet read, oldest first.</summary>
    public IReadOnlyList<DirectMessage> UnreadMessagesFrom(string userId) =>
        State.DirectMessages
            .Where(x => x.FromUserId == userId && x.ToUserId == MeId && x.ReadUtc == null)
            .OrderBy(x => x.CreatedUtc)
            .ToList();

    /// <summary>Unread messages received from a contact.</summary>
    public int UnreadFrom(string userId) =>
        State.DirectMessages.Count(x => x.FromUserId == userId && x.ToUserId == MeId && x.ReadUtc == null);

    /// <summary>Total unread direct messages.</summary>
    public int UnreadDirectMessages() =>
        State.DirectMessages.Count(x => x.ToUserId == MeId && x.ReadUtc == null);

    /// <summary>Marks the conversation with a contact as read.</summary>
    public void MarkConversationRead(string userId)
    {
        var changed = false;
        foreach (var message in State.DirectMessages.Where(x =>
                     x.FromUserId == userId && x.ToUserId == MeId && x.ReadUtc == null))
        {
            message.ReadUtc = _clock();
            changed = true;
        }

        if (changed)
            Persist();
    }

    private void ApplyDirectMessage(DirectMessage message, ProtocolEnvelope envelope)
    {
        if (message == null || string.IsNullOrWhiteSpace(message.MessageId) ||
            string.IsNullOrWhiteSpace(message.FromUserId))
            return;
        if (envelope != null && message.FromUserId != envelope.SenderId)
            return;
        if (message.ToUserId != MeId)
            return;
        if (State.DirectMessages.Any(x => x.MessageId == message.MessageId))
            return;

        State.DirectMessages.Insert(0, message);
        // The sender becomes a known contact, so the chat can be answered.
        if (State.KnownUsers.All(x => x.UserId != message.FromUserId) &&
            !string.IsNullOrEmpty(envelope?.SenderPublicKey))
        {
            State.KnownUsers.Add(new UserProfile
            {
                UserId = message.FromUserId,
                DisplayName = message.FromName ?? envelope.SenderName,
                PublicKey = envelope.SenderPublicKey
            });
        }
    }
}
