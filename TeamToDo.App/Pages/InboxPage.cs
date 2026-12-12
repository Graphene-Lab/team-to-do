namespace TeamToDo.App.Pages;

using TeamToDo.App.Services;
using TeamToDo.Core.Localization;

/// <summary>Inbox of the workflow mode: tasks waiting for the acceptance of the user.</summary>
public sealed class InboxPage : PageBase
{
    public InboxPage()
    {
        Title = T.Get(L.Inbox);
    }

    protected override View BuildContent()
    {
        var header = Ui.Label(T.Get(L.Inbox), 24, true);
        var tasks = App.Service.Inbox();
        var list = new VerticalStackLayout { Spacing = 10 };

        if (tasks.Count == 0)
            list.Children.Add(Ui.Label(T.Get(L.NoTasks), 14, false, Ui.Muted));

        foreach (var task in tasks)
        {
            var taskId = task.TaskId;
            var accept = Ui.Button(T.Get(L.Accept), () =>
            {
                _ = Guard(() =>
                {
                    App.Service.AcceptTask(taskId);
                    Rebuild();
                });
            });
            var reject = Ui.Button(T.Get(L.Reject), () => _ = RejectAsync(taskId), false);

            var buttons = new Grid
            {
                ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) },
                ColumnSpacing = 8
            };
            buttons.Add(accept, 0, 0);
            buttons.Add(reject, 1, 0);

            list.Children.Add(new VerticalStackLayout
            {
                Spacing = 6,
                Children =
                {
                    Widgets.TaskCard(App, task, () => Navigate(new TaskPage(taskId))),
                    buttons
                }
            });
        }

        return Scroll(header, list);
    }

    private async Task RejectAsync(string taskId)
    {
        var reason = await Prompt(T.Get(L.Reject), T.Get(L.RejectReason), T.Get(L.Reject), T.Get(L.Cancel));
        if (reason == null)
            return;
        if (await Guard(() => App.Service.RejectTask(taskId, reason)))
            Rebuild();
    }
}
