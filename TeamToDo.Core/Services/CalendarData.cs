using TeamToDo.Core.Domain;

namespace TeamToDo.Core.Services;

/// <summary>Grouping of the tasks by day for the internal calendar.</summary>
public static class CalendarData
{
    /// <summary>First day occupied by a task: its start, or its due date when there is no start.</summary>
    public static DateTime FirstDay(TaskItem task) =>
        (task.StartAt ?? task.DueAt ?? DateTime.MaxValue).ToLocalTime().Date;

    /// <summary>Last day occupied by a task.</summary>
    public static DateTime LastDay(TaskItem task) =>
        (task.DueAt ?? task.StartAt ?? DateTime.MinValue).ToLocalTime().Date;

    /// <summary>True when a multi-day task covers the given day, start and due included.</summary>
    public static bool Covers(TaskItem task, DateTime day)
    {
        if (task?.DueAt == null && task?.StartAt == null)
            return false;
        return day.Date >= FirstDay(task) && day.Date <= LastDay(task);
    }

    /// <summary>True when the task lasts more than one day.</summary>
    public static bool IsMultiDay(TaskItem task) => task != null && FirstDay(task) < LastDay(task);

    /// <summary>Tasks that fall on a day, visible at the given instant.</summary>
    public static IReadOnlyList<TaskItem> TasksOn(DateTime day, IEnumerable<TaskItem> tasks, DateTime? now = null)
    {
        var reference = now ?? DateTime.UtcNow;
        return (tasks ?? Enumerable.Empty<TaskItem>())
            .Where(task => Covers(task, day) && TaskRules.IsVisible(task, reference))
            .OrderBy(task => task.DueAt ?? task.StartAt)
            .ToList();
    }

    /// <summary>Number of tasks per day, for the dots of the month view.</summary>
    public static IReadOnlyDictionary<DateTime, int> CountByDay(IEnumerable<TaskItem> tasks)
    {
        var counts = new Dictionary<DateTime, int>();
        foreach (var task in tasks ?? Enumerable.Empty<TaskItem>())
        {
            var last = LastDay(task);
            for (var day = FirstDay(task); day <= last; day = day.AddDays(1))
                counts[day] = counts.TryGetValue(day, out var count) ? count + 1 : 1;
        }

        return counts;
    }

    /// <summary>Colour of the team of a task, used for the calendar event.</summary>
    public static string TeamColour(TaskItem task, Team team) =>
        string.IsNullOrWhiteSpace(team?.Color) ? "#4A90E2" : team.Color;
}
