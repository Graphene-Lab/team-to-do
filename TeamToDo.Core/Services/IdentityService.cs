using EncryptedMessaging;
using TeamToDo.Core.Domain;
using TeamToDo.Core.Protocol;

namespace TeamToDo.Core.Services;

/// <summary>
/// Creation and recovery of the user identity. The identity is a secp256k1 key pair generated on the
/// device; the twelve word passphrase derived from it regenerates the same identity on another device.
/// </summary>
public sealed class IdentityService : IDisposable
{
    private IdentityService(Context context, string displayName)
    {
        Context = context;
        DisplayName = displayName;
        if (!string.IsNullOrWhiteSpace(displayName))
            Context.My.SetName(displayName);
    }

    /// <summary>Encrypted messaging context bound to the cloud router.</summary>
    public Context Context { get; }

    /// <summary>Local user id, derived from the public key.</summary>
    public string UserId => Context.My.Id.ToString();

    /// <summary>Public key in Base64 format.</summary>
    public string PublicKey => Context.My.GetPublicKey();

    /// <summary>Twelve word passphrase that regenerates this identity.</summary>
    public string Passphrase => Context.My.GetPassphrase();

    /// <summary>Display name of the user.</summary>
    public string DisplayName
    {
        get => Context.My.Name;
        set => Context.My.SetName(value);
    }

    /// <summary>True when the router connection is up.</summary>
    public bool IsConnected => Context.IsConnected;

    /// <summary>
    /// Creates the context. When <paramref name="passphrase"/> is null a new key pair (and therefore a new
    /// passphrase) is generated; when it is a valid twelve word passphrase the same identity is recovered.
    /// </summary>
    public static IdentityService Create(string entryPoint, string passphrase, string displayName,
        string instanceId = null)
    {
        if (!string.IsNullOrWhiteSpace(passphrase) && !Functions.PassphraseValidation(passphrase))
            throw new DomainException(DomainError.InvalidPassphrase);

        var context = new Context(entryPoint, "mainnet", false, passphrase, Modality.Client,
            instanceId: instanceId ?? ProtocolCommands.Name);
        return new IdentityService(context, displayName);
    }

    /// <summary>Validates a passphrase without creating a context.</summary>
    public static bool IsValidPassphrase(string passphrase) =>
        !string.IsNullOrWhiteSpace(passphrase) && Functions.PassphraseValidation(passphrase);

    /// <summary>Reactivates the connection with the router when it was lost.</summary>
    public static void ReEstablishConnection() => Context.ReEstablishInternetConnection();

    /// <summary>Reactivates THIS identity's connection with the router when it was lost (the static
    /// method only reaches the first context of the process, wrong when several identities share it).</summary>
    public void Reconnect() => Context.ReEstablishConnection();

    /// <summary>Transport of the Team To Do protocol over this identity.</summary>
    public EncryptedTransport CreateTransport() => new(Context);

    public void Dispose() => Context?.Dispose();
}
