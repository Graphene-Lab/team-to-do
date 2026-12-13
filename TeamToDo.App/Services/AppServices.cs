namespace TeamToDo.App.Services;

using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Storage;
using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;
using TeamToDo.Core.Services;

/// <summary>
/// Composition root of the application: owns the service, the identity, the persistence path and the
/// periodic job. The user interface talks only to this class.
/// </summary>
public sealed class AppServices
{
    private const string PassphraseKey = "teamtodo.passphrase";
    private const string SmtpKey = "teamtodo.smtp";

    private readonly string _profile;
    private readonly string _dataDirectory;
    private readonly bool _portable;
    private readonly string _instanceId;
    private readonly SemaphoreSlim _connectGate = new(1, 1);
    private IdentityService _identity;
    private IDispatcherTimer _timer;
    private bool _ticking;
    private DateTime _lastReconnectUtc = DateTime.MinValue;
    private DateTime _lastStatusLogUtc = DateTime.MinValue;

    public static AppServices Current { get; private set; }

    public TeamToDoService Service { get; private set; }

    public Localizer Texts => Service.Texts;

    public bool IsConfigured => _identity != null;

    /// <summary>True when the device already has an identity: the first screen is the application, not the setup.</summary>
    public bool HasIdentity => _identity != null || Service.State.Me != null;

    public bool IsConnected => _identity?.IsConnected == true;

    public string UserId => _identity?.UserId;

    public string PublicKey => _identity?.PublicKey;

    public string Passphrase => _identity?.Passphrase;

    /// <summary>Label of the instance, used by the window title during the tests.</summary>
    public string Profile => _profile;

    public event Action Changed;

    public event Action<string> ErrorRaised;

    public static void Start()
    {
        if (Current != null)
            return;
        Current = new AppServices();
        Current.Initialize();
    }

    private AppServices()
    {
        _profile = Environment.GetEnvironmentVariable("TEAMTODO_INSTANCE") ?? string.Empty;
        _instanceId = Environment.GetEnvironmentVariable("TEAMTODO_INSTANCE_ID")
                      ?? (string.IsNullOrEmpty(_profile) ? null : "team-to-do-" + _profile);
        var overrideDirectory = Environment.GetEnvironmentVariable("TEAMTODO_DATA_DIR");
        _portable = !string.IsNullOrWhiteSpace(overrideDirectory);
        _dataDirectory = _portable ? overrideDirectory : FileSystem.AppDataDirectory;
        if (_portable && !Directory.Exists(_dataDirectory))
            Directory.CreateDirectory(_dataDirectory);

        var path = Path.Combine(_dataDirectory, "teamtodo-state.json");
        var store = new JsonStateStore(path);
        var texts = new Localizer();
        Service = new TeamToDoService(store, texts, null, new SmtpEmailSender(() => Service.State.Settings));
    }

    private void Initialize()
    {
        Service.Changed += () => MainThread.BeginInvokeOnMainThread(() => Changed?.Invoke());
        Service.ErrorRaised += message => MainThread.BeginInvokeOnMainThread(() => ErrorRaised?.Invoke(message));
        Service.CommandRejected += (sender, exception) =>
            MainThread.BeginInvokeOnMainThread(() =>
                ErrorRaised?.Invoke(Texts.GetError(exception)));

        if (Service.State.Me == null)
            Service.SetLanguage(Localizer.DetectFromDevice());
        else
            Texts.Language = Service.State.Settings.Language;

        StartTimer();
        _ = LoadSmtpPasswordAsync();
        _ = AutoConnectAsync();
    }

    private async Task AutoConnectAsync()
    {
        try
        {
            var passphrase = await ReadPassphraseAsync();
            if (string.IsNullOrWhiteSpace(passphrase))
            {
                // First start: the identity is created only when the user has given a name.
                return;
            }

            await ConnectAsync(Service.State.Settings.EntryPoint, passphrase, Service.State.Me?.DisplayName);
        }
        catch (Exception exception)
        {
            ErrorRaised?.Invoke(exception.Message);
        }
    }

    /// <summary>Creates or recovers the identity and connects to the cloud router.</summary>
    public async Task ConnectAsync(string entryPoint, string passphrase, string displayName)
    {
        await _connectGate.WaitAsync().ConfigureAwait(false);
        try
        {
            await ConnectCoreAsync(entryPoint, passphrase, displayName).ConfigureAwait(false);
        }
        finally
        {
            _connectGate.Release();
        }
    }

    private async Task ConnectCoreAsync(string entryPoint, string passphrase, string displayName)
    {
        if (string.IsNullOrWhiteSpace(entryPoint))
            entryPoint = Service.State.Settings.EntryPoint;

        Diag.Log($"connect start entry={entryPoint} display={displayName}");

        // The old context is closed before the new one is created: two contexts with the same
        // instance id would share the same encrypted storage.
        Service.Disconnect();
        _identity?.Dispose();
        _identity = null;

        var identity = IdentityService.Create(entryPoint, string.IsNullOrWhiteSpace(passphrase) ? null : passphrase,
            displayName, _instanceId);
        await WritePassphraseAsync(identity.Passphrase);

        _identity = identity;
        identity.Context.OnRouterConnectionChange = connected =>
            Diag.Log($"router connection={connected}");

        Service.State.Settings.EntryPoint = entryPoint;
        Service.Connect(identity.CreateTransport(), displayName);
        Service.RequestSync();
        RetrySyncLater();
        Diag.Log($"connect end user={identity.UserId} connected={identity.IsConnected}");
        Changed?.Invoke();
    }

    private void RetrySyncLater()
    {
        _ = Task.Run(async () =>
        {
            try
            {
                // The router connection is established asynchronously: ask again for the snapshot.
                await Task.Delay(TimeSpan.FromSeconds(8));
                Service.RequestSync();
            }
            catch (Exception)
            {
                // the periodic job will retry
            }
        });
    }

    /// <summary>Forgets the identity on this device. The passphrase still allows to recover it.</summary>
    public void Logout()
    {
        _identity?.Dispose();
        _identity = null;
        Service.Disconnect();
        Changed?.Invoke();
    }

    public async Task<string> ReadPassphraseAsync()
    {
        if (_portable && File.Exists(PassphraseFilePath))
            return File.ReadAllText(PassphraseFilePath);

        try
        {
            var value = await SecureStorage.Default.GetAsync(PassphraseStorageKey);
            if (!string.IsNullOrEmpty(value))
                return value;
        }
        catch (Exception)
        {
            // SecureStorage is not available on this platform: fall back to the preferences.
        }

        return Preferences.Default.Get(PassphraseStorageKey, (string)null);
    }

    private string PassphraseStorageKey =>
        string.IsNullOrEmpty(_profile) ? PassphraseKey : PassphraseKey + "." + _profile;

    private string PassphraseFilePath => Path.Combine(_dataDirectory, "identity.passphrase");

    private async Task WritePassphraseAsync(string passphrase)
    {
        if (_portable)
        {
            File.WriteAllText(PassphraseFilePath, passphrase ?? string.Empty);
            return;
        }

        try
        {
            await SecureStorage.Default.SetAsync(PassphraseStorageKey, passphrase);
            return;
        }
        catch (Exception)
        {
            // fall through
        }

        Preferences.Default.Set(PassphraseStorageKey, passphrase);
    }

    /// <summary>Deletes the local data of the device.</summary>
    public void DeleteLocalData()
    {
        try
        {
            SecureStorage.Default.Remove(PassphraseStorageKey);
        }
        catch (Exception)
        {
            // ignore
        }

        Preferences.Default.Remove(PassphraseStorageKey);
        if (File.Exists(PassphraseFilePath))
            File.Delete(PassphraseFilePath);
        _identity?.Dispose();
        _identity = null;
        Service.Reset();
        Service.SetLanguage(Localizer.DetectFromDevice());
        Changed?.Invoke();
    }

    public void SetLanguage(Language language) => Service.SetLanguage(language);

    /// <summary>Name proposed by the operating system, or null when the platform does not expose it.</summary>
    public static string SuggestedDisplayName()
    {
        try
        {
            if (DeviceInfo.Platform == DevicePlatform.Android || DeviceInfo.Platform == DevicePlatform.iOS)
                return null;
            return DisplayNames.Suggest(Environment.UserName);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>Changes the display name shown to the other members.</summary>
    public void SetDisplayName(string name)
    {
        if (_identity != null)
            _identity.DisplayName = name;
        Service.SetDisplayName(name);
        Changed?.Invoke();
    }

    private string SmtpStorageKey =>
        string.IsNullOrEmpty(_profile) ? SmtpKey : SmtpKey + "." + _profile;

    /// <summary>Stores the SMTP password outside the state file.</summary>
    public async Task SetSmtpPasswordAsync(string password)
    {
        try
        {
            await SecureStorage.Default.SetAsync(SmtpStorageKey, password ?? string.Empty);
        }
        catch (Exception)
        {
            Preferences.Default.Set(SmtpStorageKey, password ?? string.Empty);
        }

        Service.State.Settings.SmtpPassword = password;
        Service.SaveSettings();
    }

    private async Task LoadSmtpPasswordAsync()
    {
        try
        {
            var value = await SecureStorage.Default.GetAsync(SmtpStorageKey);
            if (string.IsNullOrEmpty(value))
                value = Preferences.Default.Get(SmtpStorageKey, (string)null);
            if (!string.IsNullOrEmpty(value))
                Service.State.Settings.SmtpPassword = value;
        }
        catch (Exception)
        {
            // the email channel stays disabled when the password cannot be read
        }
    }

    public void Refresh() => Service.ProcessPending();

    private void StartTimer()
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher == null)
            return;
        _timer = dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromSeconds(3);
        _timer.IsRepeating = true;
        _timer.Tick += async (_, _) =>
        {
            if (_ticking)
                return;
            _ticking = true;
            try
            {
                if (_identity != null && !_identity.IsConnected &&
                    DateTime.UtcNow - _lastReconnectUtc > TimeSpan.FromSeconds(15))
                {
                    _lastReconnectUtc = DateTime.UtcNow;
                    Diag.Log("re-establish connection");
                    IdentityService.ReEstablishConnection();
                }

                await Service.TickAsync();

                if (DateTime.UtcNow - _lastStatusLogUtc > TimeSpan.FromSeconds(30))
                {
                    _lastStatusLogUtc = DateTime.UtcNow;
                    Diag.Log($"status connected={_identity?.IsConnected}");
                }
            }
            catch (Exception)
            {
                // the periodic job must never stop the application
            }
            finally
            {
                _ticking = false;
            }
        };
        _timer.Start();
    }
}
