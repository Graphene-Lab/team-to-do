namespace TeamToDo.App.Services;

using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;

/// <summary>Reusable visual components.</summary>
public static class Widgets
{
    public static View StateChip(Localizer texts, TaskState state)
    {
        var color = state switch
        {
            TaskState.Approved => Color.FromArgb("#1B5E20"),
            TaskState.Overdue => Ui.Danger,
            TaskState.Rejected or TaskState.Cancelled => Ui.Danger,
            TaskState.PendingAcceptance or TaskState.PendingApproval => Color.FromArgb("#8D6E00"),
            TaskState.InProgress or TaskState.Reopened => Color.FromArgb("#0D47A1"),
            _ => Ui.Muted
        };
        return new Border
        {
            BackgroundColor = color.WithAlpha(0.12f),
            Stroke = color,
            StrokeThickness = 1,
            Padding = new Thickness(8, 2),
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 8 },
            Content = Ui.Label(texts.State(state), 11, true, color),
            VerticalOptions = LayoutOptions.Start
        };
    }

    public static View Badge(string text, Color color) => new Border
    {
        BackgroundColor = color,
        StrokeThickness = 0,
        Padding = new Thickness(8, 2),
        StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 8 },
        Content = Ui.Label(text, 11, true, Colors.White)
    };

    /// <summary>Card of a task used in "My Tasks", in the inbox and in the lists.</summary>
    public static View TaskCard(AppServices app, TaskItem task, Action onTap)
    {
        var texts = app.Texts;
        var team = app.Service.TeamOf(task);
        var list = app.Service.ListOf(task);
        var summary = app.Service.SummaryOf(task);
        var now = DateTime.UtcNow;

        var header = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        header.Add(Ui.Label(task.Title, 16, true), 0, 0);
        header.Add(StateChip(texts, task.State), 1, 0);

        var subtitle = Ui.Caption((team?.Name ?? "—") + (list == null ? string.Empty : " · " + list.Name));

        var dueColor = task.DueAt != null && task.DueAt < now && !task.IsTerminal ? Ui.Danger : Ui.Muted;
        var due = Ui.Label(texts.Get(L.DueDate) + ": " + Ui.Short(task.DueAt), 12, false, dueColor);

        var badges = new HorizontalStackLayout { Spacing = 6 };
        if (task.State == TaskState.Overdue)
            badges.Children.Add(Badge(texts.Get(L.Overdue), Ui.Danger));
        else if (app.Service.IsDueSoon(task))
            badges.Children.Add(Badge(texts.Get(L.DueSoon), Color.FromArgb("#8D6E00")));
        if (summary.Total > 1)
            badges.Children.Add(Badge(texts.Get(L.CompletedCount, summary.Completed, summary.Total), Ui.Primary));
        if (task.ReworkCount >= 3)
            badges.Children.Add(Badge("!", Ui.Danger));

        var content = new VerticalStackLayout
        {
            Spacing = 4,
            Children = { header, subtitle, due, badges }
        };

        var row = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star)
            },
            ColumnSpacing = 10
        };
        row.Add(Ui.TeamBar(team?.Color), 0, 0);
        row.Add(content, 1, 0);

        var card = Ui.Card(row);
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => onTap();
        card.GestureRecognizers.Add(tap);
        return card;
    }

    public static View NotificationRow(AppServices app, Notification notification)
    {
        var unread = notification.Status != NotificationStatus.Read;
        var text = app.Service.Notifications.Text(notification);
        var when = notification.CreatedUtc.ToLocalTime().ToString("dd/MM HH:mm");
        return new Border
        {
            BackgroundColor = unread ? Color.FromArgb("#E8F3EE") : Ui.Surface,
            Stroke = Color.FromArgb("#E3E3DE"),
            StrokeThickness = 1,
            Padding = 12,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
            Content = new VerticalStackLayout
            {
                Spacing = 2,
                Children = { Ui.Label(text, 14, unread), Ui.Caption(when) }
            }
        };
    }
}
