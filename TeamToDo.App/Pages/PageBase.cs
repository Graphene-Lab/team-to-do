namespace TeamToDo.App.Pages;

using TeamToDo.App.Services;
using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;

/// <summary>Base class of the pages: rebuilds the content when the state changes.</summary>
public abstract class PageBase : ContentPage
{
    private bool _hooked;
    private int _modalDepth;
    private bool _rebuildPending;
    private TopBar _topBar;

    protected PageBase(string title = null)
    {
        Title = title;
        BackgroundColor = Ui.Background;
        // Settings live behind the gear in the top-right (the bottom-right tab is the QR scanner).
        if (GetType() != typeof(ProfilePage) && GetType() != typeof(SetupPage))
        {
            ToolbarItems.Add(new ToolbarItem
            {
                IconImageSource = "settings_gear.png",
                Text = AppServices.Current.Texts.Get(L.Settings),
                Command = new Command(async () => await Shell.Current.Navigation.PushAsync(new ProfilePage()))
            });
            // Notifications: the bell with the unread badge in the top-left, same style as the gear.
            _topBar = new TopBar(this);
            Shell.SetTitleView(this, _topBar);
        }
    }

    protected static AppServices App => AppServices.Current;

    protected static Localizer T => AppServices.Current.Texts;

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (!_hooked)
        {
            App.Changed += OnChanged;
            App.ErrorRaised += OnError;
            _hooked = true;
        }

        Rebuild();
    }

    protected override void OnDisappearing()
    {
        if (_hooked)
        {
            App.Changed -= OnChanged;
            App.ErrorRaised -= OnError;
            _hooked = false;
        }

        base.OnDisappearing();
    }

    private void OnChanged() => MainThread.BeginInvokeOnMainThread(Rebuild);

    private void OnError(string message) =>
        MainThread.BeginInvokeOnMainThread(async () => await Alert(message));

    protected void Rebuild()
    {
        // Replacing the content while a dialog is open makes WinUI fail: the rebuild is postponed.
        if (_modalDepth > 0)
        {
            _rebuildPending = true;
            return;
        }

        try
        {
            Content = BuildContent();
        }
        catch (Exception exception)
        {
            Content = new ScrollView
            {
                Content = new VerticalStackLayout
                {
                    Padding = 20,
                    Children = { Ui.Label(exception.Message, 14, false, Ui.Danger) }
                }
            };
        }

        _topBar?.Refresh();
    }

    protected abstract View BuildContent();

    protected static ScrollView Scroll(params View[] children)
    {
        var stack = new VerticalStackLayout { Spacing = 12, Padding = new Thickness(16, 12, 16, 24) };
        foreach (var child in children)
            stack.Children.Add(child);
        return new ScrollView { Content = stack };
    }

    protected static void Navigate(Page page) => _ = Shell.Current.Navigation.PushAsync(page);

    private async Task<T> Modal<T>(Func<Task<T>> action)
    {
        _modalDepth++;
        try
        {
            return await action();
        }
        finally
        {
            _modalDepth--;
            if (_modalDepth == 0 && _rebuildPending)
            {
                _rebuildPending = false;
                Rebuild();
            }
        }
    }

    private async Task Modal(Func<Task> action)
    {
        _modalDepth++;
        try
        {
            await action();
        }
        finally
        {
            _modalDepth--;
            if (_modalDepth == 0 && _rebuildPending)
            {
                _rebuildPending = false;
                Rebuild();
            }
        }
    }

    protected Task Alert(string message) =>
        Modal(() => DisplayAlertAsync(T.Get(L.AppName), message, T.Get(L.Ok)));

    protected Task<bool> Confirm(string message) =>
        Modal(() => DisplayAlertAsync(T.Get(L.AppName), message, T.Get(L.Yes), T.Get(L.No)));

    protected Task<bool> Ask(string title, string message) =>
        Modal(() => DisplayAlertAsync(title, message, T.Get(L.Yes), T.Get(L.No)));

    protected Task<string> Prompt(string title, string message, string accept, string cancel,
        string placeholder = null, Keyboard keyboard = null) =>
        Modal(() => DisplayPromptAsync(title, message, accept, cancel, placeholder, -1, keyboard));

    protected Task<string> Choose(string title, string cancel, string destruction, params string[] options) =>
        Modal(() => DisplayActionSheetAsync(title, cancel, destruction, options));

    /// <summary>Runs an operation and shows the localised error instead of letting it escape.</summary>
    protected async Task<bool> Guard(Action action)
    {
        try
        {
            action();
            return true;
        }
        catch (DomainException exception)
        {
            await Alert(T.GetError(exception));
            return false;
        }
        catch (Exception exception)
        {
            await Alert(exception.Message);
            return false;
        }
    }
}
