namespace TeamToDo.App.Pages;

using TeamToDo.Core.Localization;

/// <summary>Shell with the five main sections of the application.</summary>
public sealed class AppShell : Shell
{
    /// <summary>Background of the top bar and of the tab bar: white title, icons and gear on navy.</summary>
    private static readonly Color Bar = Color.FromArgb("#1B3147");

    public AppShell()
    {
        Build();
    }

    /// <summary>Rebuilds the tabs, used when the language changes.</summary>
    public void Build()
    {
        var texts = Services.AppServices.Current.Texts;
        Items.Clear();

        // The bars are dark on every platform, so the white gear, bell and title stay readable.
        Shell.SetBackgroundColor(this, Bar);
        Shell.SetForegroundColor(this, Colors.White);
        Shell.SetTitleColor(this, Colors.White);
        Shell.SetUnselectedColor(this, Colors.White.WithAlpha(0.7f));
        Shell.SetTabBarBackgroundColor(this, Bar);
        Shell.SetTabBarForegroundColor(this, Colors.White);
        Shell.SetTabBarUnselectedColor(this, Colors.White.WithAlpha(0.7f));

        var tabs = new TabBar();
        tabs.Items.Add(Tab(texts.Get(L.MyTasks), typeof(TasksPage), "tab_tasks.png"));
        tabs.Items.Add(Tab(texts.Get(L.Teams), typeof(TeamsPage), "tab_teams.png"));
        tabs.Items.Add(Tab(texts.Get(L.Inbox), typeof(InboxPage), "tab_inbox.png"));
        tabs.Items.Add(Tab(texts.Get(L.Contacts), typeof(ContactsPage), "tab_contacts.png"));
        // Bottom-right: the QR scanner (contact cards and PhoneMissionTool pairing); settings are
        // behind the gear in the top-right. Platforms without a camera handler keep the settings tab.
        tabs.Items.Add(ScanPage.IsSupported
            ? Tab(texts.Get(L.ScanTab), typeof(ScanTabPage), "tab_scan.png")
            : Tab(texts.Get(L.Settings), typeof(ProfilePage), "tab_profile.png"));
        Items.Add(tabs);
    }

    private static ShellContent Tab(string title, Type page, string icon) => new()
    {
        Title = title,
        Icon = icon,
        ContentTemplate = new DataTemplate(page)
    };
}
