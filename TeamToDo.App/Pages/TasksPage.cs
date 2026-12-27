namespace TeamToDo.App.Pages;

using TeamToDo.App.Services;
using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;

/// <summary>"My Tasks": every task assigned to the user, from every team (specification §7.6).</summary>
public sealed class TasksPage : PageBase
{
    private string _teamId;
    private TaskState? _state;
    private string _search;

    public TasksPage()
    {
        Title = T.Get(L.MyTasks);
    }

    protected override View BuildContent()
    {
        var teams = App.Service.Teams().ToList();
        var teamNames = new List<string> { T.Get(L.FilterAll) };
        teamNames.AddRange(teams.Select(x => x.Name));
        var teamIndex = _teamId == null ? 0 : Math.Max(0, teams.FindIndex(x => x.TeamId == _teamId) + 1);

        var states = Enum.GetValues<TaskState>();
        var stateNames = new List<string> { T.Get(L.FilterAll) };
        stateNames.AddRange(states.Select(x => T.State(x)));
        var stateIndex = _state == null ? 0 : Array.IndexOf(states, _state.Value) + 1;

        var teamPicker = Ui.Picker(teamNames, teamIndex, index =>
        {
            _teamId = index <= 0 ? null : teams[index - 1].TeamId;
            Rebuild();
        });
        var statePicker = Ui.Picker(stateNames, stateIndex, index =>
        {
            _state = index <= 0 ? null : states[index - 1];
            Rebuild();
        });

        var search = Ui.Entry(T.Get(L.Search), _search);
        search.TextChanged += (_, e) =>
        {
            _search = e.NewTextValue;
        };
        search.Completed += (_, _) => Rebuild();

        var header = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        header.Add(Ui.Label(T.Get(L.MyTasks), 24, true), 0, 0);
        var unread = App.Service.UnreadNotifications();
        var add = Ui.Button("+", () => Navigate(new NewTaskPage()));
        add.WidthRequest = 46;
        var calendarButton = Ui.Button("📅", () => Navigate(new CalendarPage()), false);
        calendarButton.WidthRequest = 46;
        var chatButton = Ui.Button("💬", () => Navigate(new ChatsPage()), false);
        chatButton.WidthRequest = 46;
        header.Add(new VerticalStackLayout
        {
            Spacing = 2,
            Children =
            {
                Ui.Row(add, calendarButton, chatButton),
                unread > 0 ? Ui.Caption(unread.ToString()) : new BoxView { HeightRequest = 0 }
            }
        }, 1, 0);

        var filters = Ui.Card(
            Ui.Caption(T.Get(L.FilterTeam)), teamPicker,
            Ui.Caption(T.Get(L.FilterStatus)), statePicker,
            search,
            Ui.Button(T.Get(L.Filter), Rebuild, false));

        var tasks = App.Service.FilterMyTasks(_teamId, _state, null, _search);
        var list = new VerticalStackLayout { Spacing = 10 };
        if (tasks.Count == 0)
            list.Children.Add(Ui.Label(T.Get(L.NoTasks), 14, false, Ui.Muted));
        foreach (var task in tasks)
            list.Children.Add(Widgets.TaskCard(App, task, () => Navigate(new TaskPage(task.TaskId))));

        return Scroll(header, filters, list);
    }
}
