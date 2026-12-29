namespace TeamToDo.App.Pages;

using System.Net.Http;
using System.Text;
using System.Text.Json;
using TeamToDo.App.Services;
using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;
using TeamToDo.Core.Services;
using ZXing.Net.Maui;
using ZXing.Net.Maui.Controls;

/// <summary>
/// The bottom-right tab: the camera reads a QR code — a contact card (added to the address book)
/// or a PhoneMissionTool pairing code (<c>ttd-pair://host:port/token</c>), in which case the app
/// sends its own identity to the tool's local pairing listener. The gear in the top-right opens
/// the settings.
/// </summary>
public sealed class ScanTabPage : ContentPage
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(8) };
    private readonly CameraBarcodeReaderView _camera;
    private readonly Label _status;
    private readonly TopBar _topBar;
    private int _busy;
    private string _last;
    private DateTime _lastAt = DateTime.MinValue;

    public ScanTabPage()
    {
        var texts = AppServices.Current.Texts;
        Title = texts.Get(L.ScanTab);
        BackgroundColor = Ui.Background;

        ToolbarItems.Add(new ToolbarItem
        {
            IconImageSource = "settings_gear.png",
            Text = texts.Get(L.Settings),
            Command = new Command(async () => await Shell.Current.Navigation.PushAsync(new ProfilePage()))
        });
        _topBar = new TopBar(this);
        Shell.SetTitleView(this, _topBar);

        _camera = new CameraBarcodeReaderView
        {
            IsDetecting = true,
            Options = new BarcodeReaderOptions
            {
                Formats = BarcodeFormat.QrCode,
                AutoRotate = true,
                TryHarder = true
            }
        };
        _camera.BarcodesDetected += OnDetected;
        _status = Ui.Caption(texts.Get(L.ScanHint));

        var bottom = new VerticalStackLayout
        {
            Spacing = 8,
            Padding = new Thickness(16, 12, 16, 20),
            Children = { _status }
        };

        var grid = new Grid
        {
            RowDefinitions = { new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto) }
        };
        grid.Add(_camera, 0, 0);
        grid.Add(bottom, 0, 1);
        grid.Add(new Border
        {
            BackgroundColor = Colors.White.WithAlpha(0.85f),
            StrokeThickness = 0,
            Padding = new Thickness(12, 6),
            Margin = new Thickness(0, 12, 0, 0),
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Start,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
            Content = Ui.Label(texts.Get(L.ScanTitle), 14, true)
        }, 0, 0);
        Content = grid;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        AppServices.Current.Changed += OnChanged;
        _topBar.Refresh();
        _ = EnsurePermissionAsync();
    }

    protected override void OnDisappearing()
    {
        AppServices.Current.Changed -= OnChanged;
        base.OnDisappearing();
        _camera.IsDetecting = false;
    }

    private void OnChanged() => MainThread.BeginInvokeOnMainThread(_topBar.Refresh);

    private async Task EnsurePermissionAsync()
    {
        var texts = AppServices.Current.Texts;
        try
        {
            var status = await Permissions.CheckStatusAsync<Permissions.Camera>();
            if (status != PermissionStatus.Granted)
                status = await Permissions.RequestAsync<Permissions.Camera>();
            if (status != PermissionStatus.Granted)
            {
                await DisplayAlertAsync(texts.Get(L.AppName), texts.Get(L.CameraUnavailable), texts.Get(L.Ok));
                return;
            }
            _camera.IsDetecting = true;
        }
        catch (Exception)
        {
            await DisplayAlertAsync(texts.Get(L.AppName), texts.Get(L.CameraUnavailable), texts.Get(L.Ok));
        }
    }

    private void OnDetected(object sender, BarcodeDetectionEventArgs e)
    {
        var value = e?.Results?.FirstOrDefault()?.Value;
        if (string.IsNullOrWhiteSpace(value))
            return;
        var now = DateTime.UtcNow;
        if (value == _last && now - _lastAt < TimeSpan.FromSeconds(3))
            return;
        if (Interlocked.Exchange(ref _busy, 1) == 1)
            return;
        _last = value;
        _lastAt = now;
        // The event fires on the camera thread: the UI (status label, alert) must be touched on
        // the main thread, and an exception escaping an async void handler aborts the process.
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            try
            {
                await HandleAsync(value.Trim());
            }
            catch (Exception)
            {
            }
            finally
            {
                Interlocked.Exchange(ref _busy, 0);
            }
        });
    }

    private async Task HandleAsync(string code)
    {
        var texts = AppServices.Current.Texts;
        var app = AppServices.Current;
        try
        {
            if (code.StartsWith(ContactCard.Prefix, StringComparison.OrdinalIgnoreCase))
            {
                app.Service.AddContact(ContactCard.Parse(code));
                // The code is consumed: stop the camera, or a phone still pointed at it repeats
                // the add (and the pairing) as soon as the alert closes.
                _camera.IsDetecting = false;
                _status.Text = texts.Get(L.ContactAdded);
                await DisplayAlertAsync(texts.Get(L.AppName), texts.Get(L.ContactAdded), texts.Get(L.Ok));
                return;
            }

            if (code.StartsWith("ttd-pair://", StringComparison.OrdinalIgnoreCase))
            {
                var (ok, agent) = await PairAsync(code);
                if (ok && agent != null)
                {
                    try { app.Service.AddAgent(agent); }
                    catch (DomainException) { ok = false; }
                }
                _camera.IsDetecting = false;
                _status.Text = texts.Get(ok ? L.ScanPairingDone : L.ScanPairingFailed);
                await DisplayAlertAsync(texts.Get(L.AppName), _status.Text, texts.Get(L.Ok));
                return;
            }

            _status.Text = texts.Get(L.ScanQrUnknown);
            await DisplayAlertAsync(texts.Get(L.AppName), _status.Text, texts.Get(L.Ok));
        }
        catch (DomainException exception)
        {
            await DisplayAlertAsync(texts.Get(L.AppName), texts.GetError(exception), texts.Get(L.Ok));
        }
        catch (Exception exception)
        {
            await DisplayAlertAsync(texts.Get(L.AppName), exception.Message, texts.Get(L.Ok));
        }
    }

    /// <summary>Posts this device's identity to the PhoneMissionTool pairing listener named by the QR code.
    /// Returns the outcome and the agent contact the tool sends back (null with an older tool).</summary>
    private static async Task<(bool ok, ContactCardPayload agent)> PairAsync(string code)
    {
        var uri = new Uri(code);
        var token = uri.AbsolutePath.Trim('/');
        var host = uri.Host.Contains(':') ? $"[{uri.Host}]" : uri.Host;
        var port = uri.Port > 0 ? uri.Port : 80;
        var app = AppServices.Current;
        var me = app.Service.State.Me;
        var payload = JsonSerializer.Serialize(new
        {
            userId = app.Service.MeId,
            displayName = me?.DisplayName,
            publicKey = me?.PublicKey,
            entryPoint = app.Service.State.Settings.EntryPoint,
            language = Localizer.Code(app.Service.State.Settings.Language)
        });
        using var response = await Http.PostAsync($"http://{host}:{port}/pair?t={Uri.EscapeDataString(token)}",
            new StringContent(payload, Encoding.UTF8, "application/json"));
        if (!response.IsSuccessStatusCode)
            return (false, null);

        try
        {
            var body = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(body);
            if (!doc.RootElement.TryGetProperty("agent", out var agent) || agent.ValueKind != JsonValueKind.Object)
                return (true, null);
            var contact = new ContactCardPayload
            {
                UserId = agent.TryGetProperty("userId", out var u) ? u.GetString() : null,
                DisplayName = agent.TryGetProperty("displayName", out var n) ? n.GetString() : null,
                PublicKey = agent.TryGetProperty("publicKey", out var k) ? k.GetString() : null
            };
            return string.IsNullOrWhiteSpace(contact.UserId) || string.IsNullOrWhiteSpace(contact.PublicKey)
                ? (true, null)
                : (true, contact);
        }
        catch (JsonException)
        {
            return (true, null);
        }
    }
}
