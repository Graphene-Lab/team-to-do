namespace TeamToDo.App.Pages;

using TeamToDo.App.Services;
using TeamToDo.Core.Localization;
using ZXing.Net.Maui;
using ZXing.Net.Maui.Controls;

/// <summary>
/// Reads the QR code of a contact card with the camera of the device and returns its text, which is the
/// same code the profile page shows. The page closes itself as soon as a QR code is decoded.
/// </summary>
public sealed class ScanPage : ContentPage
{
    private readonly TaskCompletionSource<string> _result = new();
    private readonly CameraBarcodeReaderView _camera;
    private bool _closed;

    private ScanPage()
    {
        var texts = AppServices.Current.Texts;
        Title = texts.Get(L.ScanQr);
        BackgroundColor = Ui.Background;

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

        var bottom = new VerticalStackLayout
        {
            Spacing = 8,
            Padding = new Thickness(16, 12, 16, 20),
            Children =
            {
                Ui.Caption(texts.Get(L.ScanHint)),
                Ui.Button(texts.Get(L.Cancel), () => _ = CloseAsync(null), false)
            }
        };

        var grid = new Grid
        {
            RowDefinitions = { new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto) }
        };
        grid.Add(_camera, 0, 0);
        grid.Add(bottom, 0, 1);
        Content = grid;
    }

    /// <summary>Opens the scanner and returns the text of the first QR code read, or null when cancelled.</summary>
    public static async Task<string> ScanAsync(INavigation navigation)
    {
        var page = new ScanPage();
        await navigation.PushAsync(page);
        return await page._result.Task;
    }

    /// <summary>True when the platform has a camera handler (the Windows target has none).</summary>
    public static bool IsSupported
    {
        get
        {
            try
            {
                return BarcodeScanning.IsSupported;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _ = EnsurePermissionAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (_closed)
            return;
        // The user left with the back gesture: no code to return.
        _closed = true;
        _camera.IsDetecting = false;
        _result.TrySetResult(null);
    }

    private async Task EnsurePermissionAsync()
    {
        try
        {
            var status = await Permissions.CheckStatusAsync<Permissions.Camera>();
            if (status != PermissionStatus.Granted)
                status = await Permissions.RequestAsync<Permissions.Camera>();
            if (status != PermissionStatus.Granted)
                await CloseAsync(null, AppServices.Current.Texts.Get(L.CameraUnavailable));
        }
        catch (Exception)
        {
            await CloseAsync(null, AppServices.Current.Texts.Get(L.CameraUnavailable));
        }
    }

    private void OnDetected(object sender, BarcodeDetectionEventArgs e)
    {
        if (_closed)
            return;
        var value = e?.Results?.FirstOrDefault()?.Value;
        if (string.IsNullOrWhiteSpace(value))
            return;
        // The event fires on the camera thread: navigation and the alert need the main thread.
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            try
            {
                await CloseAsync(value);
            }
            catch (Exception)
            {
            }
        });
    }

    private async Task CloseAsync(string value, string message = null)
    {
        if (_closed)
            return;
        _closed = true;
        _camera.IsDetecting = false;

        if (message != null)
            await DisplayAlertAsync(AppServices.Current.Texts.Get(L.AppName), message,
                AppServices.Current.Texts.Get(L.Ok));

        if (Navigation.NavigationStack.Count > 1)
            await Navigation.PopAsync();
        _result.TrySetResult(value);
    }
}
