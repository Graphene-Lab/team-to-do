using TeamToDo.App.Pages;
using TeamToDo.App.Services;

namespace TeamToDo.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
        return builder.Build();
    }
}

/// <summary>Application entry point.</summary>
public sealed class App : Application
{
    protected override Window CreateWindow(IActivationState activationState)
    {
        AppServices.Start();
        var window = new Window(AppServices.Current.HasIdentity ? new AppShell() : new SetupPage());
        var profile = AppServices.Current.Profile;
        if (!string.IsNullOrEmpty(profile))
            window.Title = "Team To Do — " + profile;
        return window;
    }
}
