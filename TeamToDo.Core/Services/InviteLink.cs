using System.Text;
using System.Text.Json;
using TeamToDo.Core.Domain;
using TeamToDo.Core.Protocol;

namespace TeamToDo.Core.Services;

/// <summary>Content of a team invite, shareable as link, email or WhatsApp message.</summary>
public sealed class InvitePayload
{
    public int V { get; set; } = 1;
    public string TeamId { get; set; }
    public string TeamName { get; set; }
    public TeamMode Mode { get; set; }
    public string Color { get; set; }
    public string OwnerId { get; set; }
    public string OwnerName { get; set; }
    public string OwnerPublicKey { get; set; }
}

/// <summary>Encoding and decoding of the team invite code (specification §4.2, §7.1).</summary>
public static class InviteLink
{
    public const string Prefix = "ttd://join/";

    /// <summary>Builds the invite code of a team.</summary>
    public static string Create(Team team, string ownerName, string ownerPublicKey)
    {
        var payload = new InvitePayload
        {
            TeamId = team.TeamId,
            TeamName = team.Name,
            Mode = team.Mode,
            Color = team.Color,
            OwnerId = team.OwnerId,
            OwnerName = ownerName,
            OwnerPublicKey = ownerPublicKey
        };
        var json = ProtocolJson.Serialize(payload);
        return Prefix + Base64Url(Encoding.UTF8.GetBytes(json));
    }

    /// <summary>Reads an invite code. Accepts the full link or only the base64 part.</summary>
    public static InvitePayload Parse(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException(DomainError.InvalidInvite);

        var value = code.Trim();
        var index = value.IndexOf(Prefix, StringComparison.OrdinalIgnoreCase);
        if (index >= 0)
            value = value[(index + Prefix.Length)..];
        value = value.Trim();

        try
        {
            var json = Encoding.UTF8.GetString(FromBase64Url(value));
            var payload = ProtocolJson.Deserialize<InvitePayload>(json);
            if (payload == null || string.IsNullOrEmpty(payload.TeamId) || string.IsNullOrEmpty(payload.OwnerPublicKey))
                throw new DomainException(DomainError.InvalidInvite);
            return payload;
        }
        catch (DomainException)
        {
            throw;
        }
        catch (Exception)
        {
            throw new DomainException(DomainError.InvalidInvite);
        }
    }

    private static string Base64Url(byte[] data) =>
        Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] FromBase64Url(string value)
    {
        var text = value.Replace('-', '+').Replace('_', '/');
        switch (text.Length % 4)
        {
            case 2: text += "=="; break;
            case 3: text += "="; break;
        }

        return Convert.FromBase64String(text);
    }
}
