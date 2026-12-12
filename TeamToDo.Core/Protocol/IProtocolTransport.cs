using TeamToDo.Core.Domain;

namespace TeamToDo.Core.Protocol;

/// <summary>Transport of the protocol messages.</summary>
public interface IProtocolTransport : IDisposable
{
    /// <summary>True when the router connection is up.</summary>
    bool IsConnected { get; }

    /// <summary>Local user id of this device.</summary>
    string UserId { get; }

    /// <summary>Local public key of this device.</summary>
    string PublicKey { get; }

    /// <summary>Sends a command to a peer. Returns false when the recipient cannot be addressed.</summary>
    bool Send(ProtocolRecipient recipient, Command command, ProtocolEnvelope envelope);

    /// <summary>Raised for every protocol message received from a peer.</summary>
    event Action<Command, ProtocolEnvelope, string> Received;
}
