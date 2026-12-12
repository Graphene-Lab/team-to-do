namespace TeamToDo.App.Pages;

using TeamToDo.App.Services;
using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;

/// <summary>History of the in-app notifications, with "mark all as read" (specification §8.1).</summary>
public sealed class AlertsPage : PageBase
{
    public AlertsPage()
    {
        Title = T.Get(L.Notifications);
    }

    protected override View BuildContent()
    {
        var header = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        header.Add(Ui.Label(T.Get(L.Notifications), 24, true), 0, 0);
        header.Add(Ui.Button(T.Get(L.MarkAllRead), () =>
        {
            App.Service.Notifications.MarkAllRead(App.Service.MeId);
            App.Service.SaveSettings();
            Rebuild();
        }, false), 1, 0);

        var notifications = App.Service.Notifications.History(App.Service.MeId);
        var list = new VerticalStackLayout { Spacing = 8 };
        if (notifications.Count == 0)
            list.Children.Add(Ui.Label(T.Get(L.NoNotifications), 14, false, Ui.Muted));
        foreach (var notification in notifications.Take(100))
            list.Children.Add(Widgets.NotificationRow(App, notification));

        return Scroll(header, list);
    }
}
