namespace TeamToDo.App.Pages;

using TeamToDo.App.Services;
using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;

/// <summary>"Assigned to me": every task assigned to the user, from every team (specification §7.6).</summary>
public sealed class TasksPage : PageBase
{
    private string _teamId;
    private TaskState? _state;
    private string _search;
    private bool _showFilters;
    private VerticalStackLayout _list;

    public TasksPage()
    {
        Title = T.Get(L.MyTasks);
    }

    protected override View BuildContent()
    {
        var calendarButton = Ui.Button("📅", () => Navigate(new CalendarPage()), false);
        calendarButton.WidthRequest = 46;
        var header = Ui.Row(calendarButton);
        header.HorizontalOptions = LayoutOptions.End;

        var parts = new List<View>
        {
            header,
            Ui.Button(T.Get(L.NewTask), () => Navigate(new NewTaskPage())),
            Ui.Button(T.Get(L.Filters) + (_showFilters ? " ▲" : " ▼"), () =>
            {
                _showFilters = !_showFilters;
                Rebuild();
            }, false),
            Ui.Label(T.Get(L.MyTasksHint), 13, false, Ui.Muted)
        };

        if (_showFilters)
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
                FillList();
            });
            var statePicker = Ui.Picker(stateNames, stateIndex, index =>
            {
                _state = index <= 0 ? null : states[index - 1];
                FillList();
            });

            var search = Ui.Entry(T.Get(L.Search), _search);
            search.TextChanged += (_, e) =>
            {
                _search = e.NewTextValue;
                FillList();
            };

            parts.Add(Ui.Card(
                Ui.Caption(T.Get(L.FilterTeam)), teamPicker,
                Ui.Caption(T.Get(L.FilterStatus)), statePicker,
                search));
        }

        _list = new VerticalStackLayout { Spacing = 10 };
        parts.Add(_list);
        FillList();
        return Scroll(parts.ToArray());
    }

    private void FillList()
    {
        if (_list == null)
            return;
        _list.Children.Clear();
        var tasks = App.Service.FilterMyTasks(_teamId, _state, null, _search);
        if (tasks.Count == 0)
            _list.Children.Add(Ui.Label(T.Get(L.NoTasks), 14, false, Ui.Muted));
        foreach (var task in tasks)
            _list.Children.Add(Widgets.TaskCard(App, task, () => Navigate(new TaskPage(task.TaskId))));
    }
}
