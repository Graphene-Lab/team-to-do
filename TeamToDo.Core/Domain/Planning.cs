namespace TeamToDo.Core.Domain;

/// <summary>Lifecycle of a project.</summary>
public enum ProjectStatus
{
    Planned = 0,
    Active = 1,
    OnHold = 2,
    Completed = 3,
    Cancelled = 4
}

/// <summary>How often a task repeats.</summary>
public enum Recurrence
{
    None = 0,
    Daily = 1,
    Weekly = 2,
    Monthly = 3
}

/// <summary>How the device is used: the boss assigns, the employee executes.</summary>
public enum UserMode
{
    Boss = 0,
    Employee = 1
}

/// <summary>A project of a team: it groups lists and tasks and has its own manager and period.</summary>
public sealed class Project
{
    public string ProjectId { get; set; } = Ids.New();
    public string TeamId { get; set; }
    public string Name { get; set; }
    public string Code { get; set; }
    public string Description { get; set; }
    public string ManagerId { get; set; }
    public ProjectStatus Status { get; set; } = ProjectStatus.Active;
    public DateTime? StartAt { get; set; }
    public DateTime? DueAt { get; set; }
    public string Color { get; set; } = "#4A90E2";
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>Next due date of a recurring task.</summary>
public static class RecurrenceRules
{
    public static DateTime? NextDue(TaskItem task)
    {
        if (task?.DueAt == null || task.Recurrence == Recurrence.None)
            return null;
        var interval = Math.Max(1, task.RecurrenceInterval);
        var next = task.Recurrence switch
        {
            Recurrence.Daily => task.DueAt.Value.AddDays(interval),
            Recurrence.Weekly => task.DueAt.Value.AddDays(7 * interval),
            Recurrence.Monthly => task.DueAt.Value.AddMonths(interval),
            _ => task.DueAt.Value
        };
        if (task.RecurrenceUntil != null && next > task.RecurrenceUntil.Value)
            return null;
        return next;
    }
}
