using TeamToDo.Core.Domain;

namespace TeamToDo.Core.Services;

/// <summary>
/// Computes when a reminder must be delivered (specification §4.11 and §8.3).
/// A reminder fires at <c>due_at - offset</c>; it is never delivered for an approved, archived or
/// cancelled task.
/// </summary>
public sealed class ReminderScheduler
{
    private readonly Func<DateTime> _clock;

    public ReminderScheduler(Func<DateTime> clock = null) => _clock = clock ?? (() => DateTime.UtcNow);

    /// <summary>Instant at which the reminder must be delivered.</summary>
    public static DateTime? FireTime(TaskItem task, Reminder reminder)
    {
        if (task?.DueAt == null || reminder == null)
            return null;
        return task.DueAt.Value - reminder.OffsetBeforeDue;
    }

    /// <summary>True when the reminder must not be sent because of the state of the task.</summary>
    public static bool IsSuppressed(TaskItem task) =>
        task == null || task.State is TaskState.Approved or TaskState.Archived or TaskState.Cancelled;

    /// <summary>Reminders that are due now, across all the tasks.</summary>
    public IReadOnlyList<(TaskItem Task, Reminder Reminder)> DueNow(IEnumerable<TaskItem> tasks)
    {
        var now = _clock();
        var result = new List<(TaskItem, Reminder)>();
        foreach (var task in tasks)
        {
            if (IsSuppressed(task))
                continue;
            foreach (var reminder in task.Reminders)
            {
                if (reminder.Sent)
                    continue;
                var fire = FireTime(task, reminder);
                if (fire != null && fire <= now)
                    result.Add((task, reminder));
            }
        }

        return result;
    }

    /// <summary>Marks a reminder as delivered.</summary>
    public static void MarkSent(Reminder reminder, DateTime now)
    {
        reminder.Sent = true;
        reminder.SentUtc = now;
    }

    /// <summary>
    /// Recomputes the pending reminders after a postponement (specification §9.2): the reminders already
    /// delivered keep their timestamp, the others follow the new due date.
    /// </summary>
    public static void Recalculate(TaskItem task)
    {
        if (task?.DueAt == null)
            return;
        foreach (var reminder in task.Reminders.Where(x => !x.Sent))
            reminder.SentUtc = null;
    }
}
