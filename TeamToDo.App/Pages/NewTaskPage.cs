namespace TeamToDo.App.Pages;

using Microsoft.Maui.Storage;
using TeamToDo.App.Services;
using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;
using TeamToDo.Core.Services;

/// <summary>Creation of a task, with the fields required by the two operating modes.</summary>
public sealed class NewTaskPage : PageBase
{
    private string _teamId;
    private string _listId;
    private string _title;
    private string _description;
    private string _contactNames;
    private bool _hasDue = true;
    private DateTime _dueDate;
    private TimeSpan _dueTime = new(18, 0, 0);
    private DateTime? _startVisibility;
    private DateTime? _startDate;
    private string _estimate;
    private int _recurrence;
    private int _interval = 1;
    private DateTime? _repeatUntil;
    private int _priority = 1;
    private bool _assignAll;
    private bool _assigneesInitialised;
    private readonly HashSet<string> _selected = new();
    private readonly List<SubtaskDraft> _drafts = new();
    private readonly List<TimeSpan> _reminders = new();

    public NewTaskPage(string teamId = null, string listId = null)
    {
        _teamId = teamId;
        _listId = listId;
        _dueDate = DateTime.Today.AddDays(1);
        Title = T.Get(L.NewTask);
    }

    protected override View BuildContent()
    {
        var teams = App.Service.Teams().ToList();
        if (teams.Count == 0)
        {
            return Scroll(
                Ui.Card(Ui.Label(T.Get(L.NoTeams), 14, false, Ui.Muted)),
                Ui.Button(T.Get(L.CreateTeam), () => Navigate(new TeamsPage())));
        }

        if (_teamId == null)
        {
            // Start from the team last used, or the first one that already has lists: a team
            // without lists is never preferred over one where a task can be placed right away.
            var lastTeam = Preferences.Default.Get("ttd_last_team", string.Empty);
            _teamId = teams.FirstOrDefault(x => x.TeamId == lastTeam && App.Service.Lists(x.TeamId).Count > 0)?.TeamId
                      ?? teams.FirstOrDefault(x => App.Service.Lists(x.TeamId).Count > 0)?.TeamId
                      ?? teams[0].TeamId;
        }
        var team = teams.FirstOrDefault(x => x.TeamId == _teamId) ?? teams[0];
        _teamId = team.TeamId;

        var teamPicker = Ui.Picker(teams.Select(x => x.Name),
            Math.Max(0, teams.FindIndex(x => x.TeamId == _teamId)), index =>
            {
                _teamId = teams[index].TeamId;
                _listId = null;
                _selected.Clear();
                _selected.Add(App.Service.MeId);
                Rebuild();
            });

        var lists = App.Service.Lists(_teamId).ToList();
        if (lists.Count == 0)
        {
            // A team without lists must not leave the page with nothing to do: the team can be
            // switched here and its first list created on the spot.
            return Scroll(
                Ui.Card(
                    Ui.Caption(T.Get(L.Teams)), teamPicker,
                    Ui.Label(T.Get(L.NoLists), 14, false, Ui.Muted),
                    Ui.Button(T.Get(L.NewList), () => _ = CreateListAsync())),
                Ui.Button(T.Get(L.Cancel), () => _ = Navigation.PopAsync(), false));
        }

        if (_listId == null || lists.All(x => x.ListId != _listId))
        {
            var lastList = Preferences.Default.Get("ttd_last_list", string.Empty);
            _listId = lists.FirstOrDefault(x => x.ListId == lastList)?.ListId ?? lists[0].ListId;
        }

        if (!_assigneesInitialised)
        {
            // The user creating a task from "Assigned to me" is an assignee by default.
            _assigneesInitialised = true;
            _selected.Add(App.Service.MeId);
        }

        var members = App.Service.Members(_teamId)
            .Where(x => x.Status == MembershipStatus.Active)
            .OrderByDescending(x => x.UserId == App.Service.MeId)
            .ToList();

        var listPicker = Ui.Picker(lists.Select(x => x.Name),
            Math.Max(0, lists.FindIndex(x => x.ListId == _listId)), index => _listId = lists[index].ListId);
        var priorityPicker = Ui.Picker(new[] { T.Get(L.Low), T.Get(L.Medium), T.Get(L.High), T.Get(L.Urgent) },
            _priority, index => _priority = index);

        var titleEntry = Ui.Entry(T.Get(L.Title), _title);
        titleEntry.MaxLength = 200;
        titleEntry.TextChanged += (_, e) => _title = e.NewTextValue;
        var descriptionEditor = Ui.Editor(T.Get(L.Description), _description);
        descriptionEditor.TextChanged += (_, e) => _description = e.NewTextValue;
        // Reference contacts (full names): the agent's mirror copies them into the task contacts, so
        // the task reaches the deterministic phone context of that person (see the core TaskItem).
        var contactNamesEntry = Ui.Entry(T.Get(L.ContactNames), _contactNames);
        contactNamesEntry.MaxLength = 400;
        contactNamesEntry.TextChanged += (_, e) => _contactNames = e.NewTextValue;

        var hasDue = new Switch { IsToggled = _hasDue, OnColor = Ui.Primary };
        hasDue.Toggled += (_, e) => _hasDue = e.Value;
        var datePicker = new DatePicker { Date = _dueDate };
        datePicker.DateSelected += (_, _) => _dueDate = datePicker.Date ?? _dueDate;
        var timePicker = new TimePicker { Time = _dueTime };
        timePicker.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(TimePicker.Time))
                _dueTime = timePicker.Time ?? _dueTime;
        };

        var startSwitch = new Switch { IsToggled = _startVisibility != null, OnColor = Ui.Primary };
        var startDate = new DatePicker { Date = _startVisibility ?? DateTime.Today };
        startSwitch.Toggled += (_, e) =>
            _startVisibility = e.Value ? startDate.Date ?? DateTime.Today : null;
        startDate.DateSelected += (_, _) =>
        {
            if (startSwitch.IsToggled)
                _startVisibility = startDate.Date ?? DateTime.Today;
        };

        var assignees = new VerticalStackLayout { Spacing = 4 };
        foreach (var member in members)
        {
            var userId = member.UserId;
            var check = new CheckBox { IsChecked = _selected.Contains(userId), Color = Ui.Primary };
            check.CheckedChanged += (_, e) =>
            {
                if (e.Value)
                    _selected.Add(userId);
                else
                    _selected.Remove(userId);
            };
            var row = new Grid
            {
                ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) }
            };
            row.Add(check, 0, 0);
            row.Add(Ui.Label(member.DisplayName ?? userId, 14), 1, 0);
            assignees.Children.Add(row);
        }

        var assignAll = new Switch { IsToggled = _assignAll, OnColor = Ui.Primary };
        assignAll.Toggled += (_, e) => _assignAll = e.Value;

        var checklist = new VerticalStackLayout { Spacing = 4 };
        foreach (var draft in _drafts.ToList())
        {
            var current = draft;
            var row = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                }
            };
            row.Add(Ui.Label((current.Required ? "★ " : "• ") + current.Title, 14), 0, 0);
            row.Add(Ui.Button("×", () =>
            {
                _drafts.Remove(current);
                Rebuild();
            }, false), 1, 0);
            checklist.Children.Add(row);
        }

        var reminderList = new VerticalStackLayout { Spacing = 2 };
        foreach (var reminder in _reminders.ToList())
        {
            var current = reminder;
            var row = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                }
            };
            row.Add(Ui.Label(T.Get(L.ReminderBefore) + " " + Describe(current), 13), 0, 0);
            row.Add(Ui.Button("×", () =>
            {
                _reminders.Remove(current);
                Rebuild();
            }, false), 1, 0);
            reminderList.Children.Add(row);
        }

        var create = Ui.Button(T.Get(L.Create), () => _ = CreateAsync(team));

        var periodSwitch = new Switch { IsToggled = _startDate != null, OnColor = Ui.Primary };
        var periodDate = new DatePicker { Date = _startDate ?? _dueDate };
        periodSwitch.Toggled += (_, e) => _startDate = e.Value ? periodDate.Date ?? DateTime.Today : null;
        periodDate.DateSelected += (_, _) =>
        {
            if (periodSwitch.IsToggled)
                _startDate = periodDate.Date ?? DateTime.Today;
        };

        var estimateEntry = Ui.Entry("60", _estimate, true);
        estimateEntry.TextChanged += (_, e) => _estimate = e.NewTextValue;

        var recurrencePicker = Ui.Picker(
            new[] { "—", T.Get(L.Daily), T.Get(L.Weekly), T.Get(L.Monthly) }, _recurrence, index =>
            {
                _recurrence = index;
                Rebuild();
            });

        var intervalEntry = Ui.Entry("1", _interval.ToString(), true);
        intervalEntry.TextChanged += (_, e) =>
        {
            if (int.TryParse(e.NewTextValue, out var value))
                _interval = Math.Max(1, value);
        };
        var repeatUntil = new DatePicker { Date = _repeatUntil ?? _dueDate.AddMonths(1) };
        repeatUntil.DateSelected += (_, _) => _repeatUntil = repeatUntil.Date;

        var period = new List<View>
        {
            Ui.Label(T.Get(L.StartDate), 17, true),
            Ui.Row(Ui.Label(T.Get(L.StartDate), 14), periodSwitch),
            periodDate,
            Ui.Caption(T.Get(L.EstimatedMinutes)), estimateEntry,
            Ui.Caption(T.Get(L.Recurrence)), recurrencePicker
        };
        if (_recurrence > 0)
        {
            period.Add(Ui.Caption(T.Get(L.Days) + " / " + T.Get(L.Weekly)));
            period.Add(intervalEntry);
            period.Add(Ui.Caption(T.Get(L.RepeatUntil)));
            period.Add(repeatUntil);
        }

        var selectedList = lists.FirstOrDefault(x => x.ListId == _listId);
        var project = App.Service.Project(selectedList?.ProjectId);

        return Scroll(
            Ui.Card(
                Ui.Caption(T.Get(L.Teams)), teamPicker,
                Ui.Caption(T.Get(L.Lists)), listPicker,
                project == null ? Ui.Caption(string.Empty) : Ui.Caption(T.Get(L.Project) + ": " + project.Name),
                Ui.Caption(T.Get(L.Title)), titleEntry,
                Ui.Caption(T.Get(L.Description)), descriptionEditor,
                Ui.Caption(T.Get(L.ContactNames)), contactNamesEntry,
                Ui.Caption(T.Get(L.Priority)), priorityPicker),
            Ui.Card(
                Ui.Label(T.Get(L.DueDate), 17, true),
                team.Mode == TeamMode.Workflow ? Ui.Caption(T.Get(L.DueDateRequired)) : new BoxView { HeightRequest = 0 },
                hasDue, datePicker, timePicker),
            Ui.Card(period.ToArray()),
            Ui.Card(
                Ui.Label(T.Get(L.StartVisibility), 17, true),
                Ui.Row(Ui.Label(T.Get(L.StartVisibility), 14), startSwitch),
                startDate),
            Ui.Card(
                Ui.Label(T.Get(L.Assignees), 17, true),
                Ui.Row(Ui.Label(T.Get(L.AssignToAll), 14), assignAll),
                assignees),
            Ui.Card(
                Ui.Label(T.Get(L.Checklist), 17, true),
                checklist,
                Ui.Button(T.Get(L.AddSubtask), () => _ = AddSubtaskAsync(), false)),
            Ui.Card(
                Ui.Label(T.Get(L.Reminders), 17, true),
                reminderList,
                Ui.Row(
                    Ui.Button("1 " + T.Get(L.Day), () =>
                    {
                        _reminders.Add(TimeSpan.FromDays(1));
                        Rebuild();
                    }, false),
                    Ui.Button("3 " + T.Get(L.Hours), () =>
                    {
                        _reminders.Add(TimeSpan.FromHours(3));
                        Rebuild();
                    }, false))),
            create);
    }

    private async Task CreateListAsync()
    {
        var name = await Prompt(T.Get(L.NewList), T.Get(L.ListName), T.Get(L.Create), T.Get(L.Cancel));
        if (string.IsNullOrWhiteSpace(name))
            return;
        if (!await Guard(() => App.Service.CreateList(_teamId, name)))
            return;
        Rebuild();
    }

    private async Task AddSubtaskAsync()
    {
        var title = await Prompt(T.Get(L.AddSubtask), T.Get(L.Title), T.Get(L.Create), T.Get(L.Cancel));
        if (string.IsNullOrWhiteSpace(title))
            return;
        var required = await Ask(T.Get(L.AddSubtask), T.Get(L.Required) + "?");
        _drafts.Add(new SubtaskDraft(title, required));
        Rebuild();
    }

    private async Task CreateAsync(Team team)
    {
        try
        {
            var due = _hasDue ? _dueDate.Date.Add(_dueTime) : (DateTime?)null;
            var estimate = int.TryParse(_estimate, out var minutes) && minutes > 0 ? minutes : (int?)null;
            var assignees = _assignAll
                ? App.Service.Members(_teamId).Where(x => x.Status == MembershipStatus.Active).Select(x => x.UserId).ToList()
                : _selected.ToList();
            if (assignees.Count == 0 && team.Mode == TeamMode.Simple)
                assignees.Add(App.Service.MeId);

            var contactNames = (_contactNames ?? "")
                .Split(new[] { ',', ';', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();
            App.Service.CreateTask(_teamId, _listId, _title, _description, due, (TaskPriority)_priority,
                assignees, _drafts, _reminders, _startVisibility, null,
                _startDate, estimate, (Recurrence)_recurrence, _interval,
                _recurrence > 0 ? _repeatUntil : null, contactNames);
            Preferences.Default.Set("ttd_last_team", _teamId);
            Preferences.Default.Set("ttd_last_list", _listId);
            await Navigation.PopAsync();
        }
        catch (DomainException exception)
        {
            await Alert(T.GetError(exception));
        }
        catch (Exception exception)
        {
            await Alert(exception.Message);
        }
    }

    private static string Describe(TimeSpan value) =>
        value.TotalDays >= 1 ? $"{(int)value.TotalDays} d" : $"{(int)value.TotalHours} h";
}
