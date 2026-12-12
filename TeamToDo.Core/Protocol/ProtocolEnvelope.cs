using System.Text.Json;
using System.Text.Json.Serialization;
using TeamToDo.Core.Domain;

namespace TeamToDo.Core.Protocol;

/// <summary>Envelope of every protocol message.</summary>
public sealed class ProtocolEnvelope
{
    /// <summary>Unique identifier of the message, used to discard duplicates.</summary>
    public string Id { get; set; } = Ids.New();

    /// <summary>Identifier of the message this one answers, if any.</summary>
    public string ReplyTo { get; set; }

    /// <summary>Version of the wire format.</summary>
    public int Version { get; set; } = ProtocolCommands.Version;

    /// <summary>Team the message refers to.</summary>
    public string TeamId { get; set; }

    /// <summary>User id of the sender.</summary>
    public string SenderId { get; set; }

    /// <summary>Display name of the sender.</summary>
    public string SenderName { get; set; }

    /// <summary>Public key of the sender, so the recipient can answer without a previous contact exchange.</summary>
    public string SenderPublicKey { get; set; }

    /// <summary>Creation time in UTC.</summary>
    public DateTime SentUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Command specific payload, serialised as JSON.</summary>
    public string Payload { get; set; }
}

/// <summary>JSON settings shared by the protocol and the local store.</summary>
public static class ProtocolJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, Options);

    public static byte[] SerializeBytes<T>(T value) => JsonSerializer.SerializeToUtf8Bytes(value, Options);

    public static T Deserialize<T>(string json) =>
        string.IsNullOrWhiteSpace(json) ? default : JsonSerializer.Deserialize<T>(json, Options);

    public static T Deserialize<T>(byte[] json) =>
        json == null || json.Length == 0 ? default : JsonSerializer.Deserialize<T>(json, Options);

    /// <summary>Puts a typed payload inside an envelope.</summary>
    public static ProtocolEnvelope WithPayload<T>(this ProtocolEnvelope envelope, T payload)
    {
        envelope.Payload = Serialize(payload);
        return envelope;
    }

    /// <summary>Reads the typed payload of an envelope.</summary>
    public static T PayloadAs<T>(this ProtocolEnvelope envelope) => Deserialize<T>(envelope?.Payload);
}

/// <summary>A protocol peer: user id plus the public key needed to open a contact.</summary>
public readonly record struct ProtocolRecipient(string UserId, string PublicKey);
