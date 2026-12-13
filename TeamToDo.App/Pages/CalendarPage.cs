using Plugin.Maui.Calendar.Controls;
using Plugin.Maui.Calendar.Enums;
using Plugin.Maui.Calendar.Models;
using TeamToDo.App.Services;
using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;
using TeamToDo.Core.Services;
using CultureInfo = System.Globalization.CultureInfo;
using CultureNotFoundException = System.Globalization.CultureNotFoundException;

namespace TeamToDo.App.Pages;

/// <summary>Internal calendar of the tasks of the user, with a month and a week view.</summary>
public sealed class CalendarPage : PageBase
{
    private DateTime _selected = DateTime.Today;
    private bool _week;
    private int _scope;
    private VerticalStackLayout _agenda;

    public CalendarPage()
    {
        Title = T.Get(L.Calendar);
    }

    protected override View BuildContent()
    {
        var calendar = new Calendar
        {
            CalendarLayout = _week ? WeekLayout.Week : WeekLayout.Month,
            WeekViewUnit = WeekViewUnit.MonthName,
            Culture = CalendarCulture(),
            FirstDayOfWeek = DayOfWeek.Monday,
            EventIndicatorType = EventIndicatorType.BottomDot,
            SelectedDate = _selected,
            EventsScrollViewVisible = false,
            HeightRequest = _week ? 280 : 430,
            Events = BuildEvents()
        };
        calendar.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(Calendar.SelectedDate))
            {
                _selected = calendar.SelectedDate ?? _selected;
                RefreshAgenda();
            }
        };

        var header = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        header.Add(Ui.Label(T.Get(L.Calendar), 24, true), 0, 0);
        header.Add(Ui.Row(
            Ui.Button(T.Get(L.MonthView), () =>
            {
                _week = false;
                Rebuild();
            }, !_week),
            Ui.Button(T.Get(L.WeekView), () =>
            {
                _week = true;
                Rebuild();
            }, _week)), 1, 0);

        var teams = App.Service.Teams().ToList();
        if (_scope > teams.Count)
            _scope = 0;
        var scopePicker = Ui.Picker(
            new[] { T.Get(L.MyTasks) }.Concat(teams.Select(team => team.Name)), _scope, index =>
            {
                _scope = index;
                Rebuild();
            });

        _agenda = new VerticalStackLayout { Spacing = 8 };
        RefreshAgenda();

        return Scroll(header, scopePicker, calendar, _agenda);
    }

    /// <summary>Tasks of the selected scope: my tasks, or every task of a team.</summary>
    private IEnumerable<TaskItem> CalendarTasks()
    {
        var teams = App.Service.Teams().ToList();
        var tasks = _scope > 0 && _scope <= teams.Count
            ? App.Service.TeamTasks(teams[_scope - 1].TeamId)
            : App.Service.MyTasks();
        return tasks.Where(task => task.State is not (TaskState.Archived or TaskState.Cancelled));
    }

    private EventCollection BuildEvents()
    {
        var byDay = new Dictionary<DateTime, DayEventCollection<CalendarEvent>>();
        foreach (var task in CalendarTasks().Where(task => task.DueAt != null || task.StartAt != null))
        {
            var last = CalendarData.LastDay(task);
            for (var day = CalendarData.FirstDay(task); day <= last; day = day.AddDays(1))
            {
                if (!byDay.TryGetValue(day, out var dayEvents))
                {
                    dayEvents = new DayEventCollection<CalendarEvent>();
                    byDay.Add(day, dayEvents);
                }

                dayEvents.Add(new CalendarEvent
                {
                    Name = task.Title,
                    TaskId = task.TaskId,
                    Color = Ui.ParseColor(CalendarData.TeamColour(task, App.Service.TeamOf(task)))
                });
            }
        }

        var events = new EventCollection();
        foreach (var pair in byDay)
        {
            pair.Value.Colors = pair.Value.Select(item => item.Color).Take(5).ToList();
            events.Add(pair.Key, pair.Value);
        }

        return events;
    }

    private void RefreshAgenda()
    {
        if (_agenda == null)
            return;

        _agenda.Children.Clear();
        _agenda.Children.Add(Ui.Label(_selected.ToString("dd/MM/yyyy"), 16, true));
        var tasks = CalendarData.TasksOn(_selected, CalendarTasks());
        if (tasks.Count == 0)
        {
            _agenda.Children.Add(Ui.Caption(T.Get(L.NoTasks)));
            return;
        }

        foreach (var task in tasks)
            _agenda.Children.Add(Widgets.TaskCard(App, task, () => Navigate(new TaskPage(task.TaskId))));
    }

    private static CultureInfo CalendarCulture()
    {
        try
        {
            return new CultureInfo(Localizer.Code(App.Service.State.Settings.Language));
        }
        catch (CultureNotFoundException)
        {
            // A published app can run in globalization-invariant mode: only the invariant culture exists.
            return CultureInfo.InvariantCulture;
        }
    }
}
