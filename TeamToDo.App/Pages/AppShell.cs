namespace TeamToDo.App.Pages;

using TeamToDo.Core.Localization;

/// <summary>Shell with the five main sections of the application.</summary>
public sealed class AppShell : Shell
{
    public AppShell()
    {
        Build();
    }

    /// <summary>Rebuilds the tabs, used when the language changes.</summary>
    public void Build()
    {
        var texts = Services.AppServices.Current.Texts;
        Items.Clear();

        var tabs = new TabBar();
        tabs.Items.Add(Tab(texts.Get(L.MyTasks), typeof(TasksPage), "tab_tasks.png"));
        tabs.Items.Add(Tab(texts.Get(L.Teams), typeof(TeamsPage), "tab_teams.png"));
        tabs.Items.Add(Tab(texts.Get(L.Inbox), typeof(InboxPage), "tab_inbox.png"));
        tabs.Items.Add(Tab(texts.Get(L.Notifications), typeof(AlertsPage), "tab_alerts.png"));
        tabs.Items.Add(Tab(texts.Get(L.Settings), typeof(ProfilePage), "tab_profile.png"));
        Items.Add(tabs);
    }

    private static ShellContent Tab(string title, Type page, string icon) => new()
    {
        Title = title,
        Icon = icon,
        ContentTemplate = new DataTemplate(page)
    };
}
