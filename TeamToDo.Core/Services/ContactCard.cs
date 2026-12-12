using System.Text;
using TeamToDo.Core.Domain;
using TeamToDo.Core.Protocol;

namespace TeamToDo.Core.Services;

/// <summary>Content of a contact card, shared as string or QR code.</summary>
public sealed class ContactCardPayload
{
    public int V { get; set; } = 1;
    public string UserId { get; set; }
    public string DisplayName { get; set; }
    public string PublicKey { get; set; }
}

/// <summary>
/// The contact card of a user: a string that can be shown as a QR code, copied or sent, and read by the
/// other user to add the contact (same idea as the QR code of the Cryptogram project).
/// </summary>
public static class ContactCard
{
    public const string Prefix = "ttd://contact/";

    /// <summary>Builds the contact code of a user.</summary>
    public static string Create(string userId, string displayName, string publicKey)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(publicKey))
            throw new DomainException(DomainError.InvalidInvite);

        var payload = new ContactCardPayload
        {
            UserId = userId,
            DisplayName = displayName,
            PublicKey = publicKey
        };
        return Prefix + Base64Url(Encoding.UTF8.GetBytes(ProtocolJson.Serialize(payload)));
    }

    /// <summary>Reads a contact code, with or without the prefix.</summary>
    public static ContactCardPayload Parse(string code)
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
            var payload = ProtocolJson.Deserialize<ContactCardPayload>(json);
            if (payload == null || string.IsNullOrEmpty(payload.UserId) || string.IsNullOrEmpty(payload.PublicKey))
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
