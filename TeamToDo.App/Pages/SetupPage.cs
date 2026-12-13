namespace TeamToDo.App.Pages;

using TeamToDo.App.Services;
using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;

/// <summary>First start: the identity is created with a mandatory display name, proposed by the system.</summary>
public sealed class SetupPage : PageBase
{
    private bool _swapped;

    public SetupPage()
    {
        Title = T.Get(L.AppName);
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        App.Changed += OnReady;
        if (App.HasIdentity)
            SwapToShell();
    }

    protected override void OnDisappearing()
    {
        App.Changed -= OnReady;
        base.OnDisappearing();
    }

    private void OnReady() => MainThread.BeginInvokeOnMainThread(() =>
    {
        if (App.HasIdentity)
            SwapToShell();
    });

    protected override View BuildContent()
    {
        var name = Ui.Entry(T.Get(L.DisplayName),
            App.Service.State.Me?.DisplayName ?? AppServices.SuggestedDisplayName());
        var entry = Ui.Entry(T.Get(L.EntryPoint),
            string.IsNullOrWhiteSpace(App.Service.State.Settings.EntryPoint)
                ? "server.tc0.it"
                : App.Service.State.Settings.EntryPoint);
        var passphrase = Ui.Entry(T.Get(L.Passphrase));

        return Scroll(
            Ui.Label(T.Get(L.AppName), 28, true),
            Ui.Label(T.Get(L.Tagline), 14, false, Ui.Muted),
            Ui.Label(T.Get(L.PassphraseHelp), 12, false, Ui.Muted),
            Ui.Card(
                Ui.Caption(T.Get(L.DisplayName)), name,
                Ui.Caption(T.Get(L.EntryPoint)), entry,
                Ui.Caption(T.Get(L.Passphrase)), passphrase),
            Ui.Button(T.Get(L.GenerateNewIdentity), () => _ = ConnectAsync(entry.Text, null, name.Text)),
            Ui.Button(T.Get(L.RecoverWithPassphrase),
                () => _ = ConnectAsync(entry.Text, passphrase.Text, name.Text), false));
    }

    private async Task ConnectAsync(string entryPoint, string passphrase, string displayName)
    {
        var name = (displayName ?? string.Empty).Trim();
        if (name.Length == 0)
        {
            await Alert(T.Get(L.ErrorDisplayNameRequired));
            return;
        }

        try
        {
            await App.ConnectAsync(entryPoint, passphrase, name);
            SwapToShell();
        }
        catch (DomainException exception)
        {
            await Alert(T.GetError(exception));
        }
        catch (Exception exception)
        {
            await Alert(exception.Message);
        }
    }

    private void SwapToShell()
    {
        if (_swapped)
            return;
        _swapped = true;
        var windows = Application.Current?.Windows;
        if (windows == null || windows.Count == 0)
            return;
        windows[0].Page = new AppShell();
    }
}
