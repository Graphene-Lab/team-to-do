using TeamToDo.Core.Domain;

namespace TeamToDo.Core.Services;

/// <summary>Grouping of the tasks by day for the internal calendar.</summary>
public static class CalendarData
{
    /// <summary>Tasks due on a day, visible at the given instant.</summary>
    public static IReadOnlyList<TaskItem> TasksOn(DateTime day, IEnumerable<TaskItem> tasks, DateTime? now = null)
    {
        var reference = now ?? DateTime.UtcNow;
        return (tasks ?? Enumerable.Empty<TaskItem>())
            .Where(task => task.DueAt != null &&
                           task.DueAt.Value.ToLocalTime().Date == day.Date &&
                           TaskRules.IsVisible(task, reference))
            .OrderBy(task => task.DueAt)
            .ToList();
    }

    /// <summary>Number of tasks per day, for the dots of the month view.</summary>
    public static IReadOnlyDictionary<DateTime, int> CountByDay(IEnumerable<TaskItem> tasks)
    {
        return (tasks ?? Enumerable.Empty<TaskItem>())
            .Where(task => task.DueAt != null)
            .GroupBy(task => task.DueAt.Value.ToLocalTime().Date)
            .ToDictionary(group => group.Key, group => group.Count());
    }

    /// <summary>Colour of the team of a task, used for the calendar event.</summary>
    public static string TeamColour(TaskItem task, Team team) =>
        string.IsNullOrWhiteSpace(team?.Color) ? "#4A90E2" : team.Color;
}
