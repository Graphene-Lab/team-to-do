namespace TeamToDo.App.Pages;

using TeamToDo.App.Services;
using TeamToDo.Core.Localization;

/// <summary>Tasks of a list.</summary>
public sealed class ListPage : PageBase
{
    private readonly string _teamId;
    private readonly string _listId;

    public ListPage(string teamId, string listId)
    {
        _teamId = teamId;
        _listId = listId;
        Title = T.Get(L.Lists);
    }

    protected override View BuildContent()
    {
        var list = App.Service.Lists(_teamId, true).FirstOrDefault(x => x.ListId == _listId);
        if (list != null)
            Title = list.Name;
        var header = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        header.Add(Ui.Label(T.Get(L.NewTask), 13, false, Ui.Muted), 0, 0);
        header.Add(Ui.Button("+", () => Navigate(new NewTaskPage(_teamId, _listId))), 1, 0);

        var tasks = App.Service.TasksOfList(_listId);
        var stack = new VerticalStackLayout { Spacing = 10 };
        if (tasks.Count == 0)
            stack.Children.Add(Ui.Label(T.Get(L.NoTasks), 14, false, Ui.Muted));
        foreach (var task in tasks)
            stack.Children.Add(Widgets.TaskCard(App, task, () => Navigate(new TaskPage(task.TaskId))));

        return Scroll(header, stack);
    }
}
