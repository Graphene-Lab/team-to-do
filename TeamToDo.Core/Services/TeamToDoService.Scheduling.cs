using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;

namespace TeamToDo.Core.Services;

public sealed partial class TeamToDoService
{
    /// <summary>
    /// Periodic job of the device: moves the tasks to overdue, delivers the reminders and flushes the
    /// aggregated email (specification §8.3, §8.4, §12.7).
    /// </summary>
    public int Tick() => Tick(_clock());

    /// <summary>Runs the periodic job at the given instant.</summary>
    public int Tick(DateTime now)
    {
        var changes = ProcessPending();
        changes += RetryPendingInvites();
        changes += RetryPendingContactCards();

        foreach (var task in State.Tasks.ToList())
        {
            if (!TaskRules.ApplyOverdueIfNeeded(task, now))
                continue;
            Audit(task, "Overdue");
            var targets = Assignees(task).Concat(RequesterAndOwner(task)).Distinct().ToList();
            Notify(task.TeamId, targets, NotificationKind.Overdue, NotificationEntityType.Task,
                task.TaskId, L.OverdueNotify, task.Title);
            changes++;
        }

        foreach (var (task, reminder) in Reminders.DueNow(State.Tasks))
        {
            var targets = Assignees(task).Concat(RequesterAndOwner(task)).Distinct().ToList();
            Notify(task.TeamId, targets, NotificationKind.DueDateApproaching, NotificationEntityType.Task,
                task.TaskId, L.DueDateApproaching, task.Title);
            ReminderScheduler.MarkSent(reminder, now);
            changes++;
        }

        if (changes > 0)
            Persist();
        return changes;
    }

    /// <summary>Periodic job including the aggregated email delivery.</summary>
    public async Task<int> TickAsync(CancellationToken cancellationToken = default)
    {
        var changes = Tick();
        changes += await Notifications.FlushEmailAsync(cancellationToken).ConfigureAwait(false);
        if (changes > 0)
            Persist();
        return changes;
    }

    /// <summary>Tasks with three or more reworks (specification §12.12).</summary>
    public IReadOnlyList<TaskItem> Escalations() =>
        State.Tasks.Where(x => x.ReworkCount >= 3 && x.State != TaskState.Archived).ToList();

    /// <summary>Tasks whose due date has passed and that are still open.</summary>
    public IReadOnlyList<TaskItem> OverdueTasks() =>
        State.Tasks.Where(x => x.DueAt != null && x.DueAt < _clock() &&
                               x.State is not (TaskState.Approved or TaskState.Archived or TaskState.Cancelled))
            .OrderBy(x => x.DueAt).ToList();

    /// <summary>Tasks due within the given window.</summary>
    public IReadOnlyList<TaskItem> DueSoonTasks(TimeSpan window)
    {
        var now = _clock();
        return State.Tasks.Where(x => x.DueAt != null && x.DueAt >= now && x.DueAt <= now + window &&
                                      x.State is not (TaskState.Approved or TaskState.Archived or TaskState.Cancelled))
            .OrderBy(x => x.DueAt).ToList();
    }

    /// <summary>Every visible task of a team, used by the team view of the calendar.</summary>
    public IReadOnlyList<TaskItem> TeamTasks(string teamId)
    {
        var membership = Me(teamId);
        if (membership == null || membership.Status != MembershipStatus.Active)
            return Array.Empty<TaskItem>();
        var now = _clock();
        return State.Tasks.Where(x => x.TeamId == teamId && TaskRules.IsVisible(x, now))
            .OrderBy(x => x.DueAt ?? x.StartAt ?? DateTime.MaxValue).ToList();
    }

    /// <summary>"My Tasks" view with the filters of specification §7.6.</summary>
    public IReadOnlyList<TaskItem> FilterMyTasks(string teamId = null, TaskState? state = null,
        TaskPriority? priority = null, string search = null)
    {
        var tasks = MyTasks().AsEnumerable();
        if (!string.IsNullOrEmpty(teamId))
            tasks = tasks.Where(x => x.TeamId == teamId);
        if (state != null)
            tasks = tasks.Where(x => x.State == state);
        if (priority != null)
            tasks = tasks.Where(x => x.Priority == priority);
        if (!string.IsNullOrWhiteSpace(search))
            tasks = tasks.Where(x => (x.Title ?? string.Empty).Contains(search, StringComparison.CurrentCultureIgnoreCase) ||
                                     (x.Description ?? string.Empty).Contains(search, StringComparison.CurrentCultureIgnoreCase));
        return tasks.ToList();
    }

    /// <summary>Unread notifications of the local user.</summary>
    public int UnreadNotifications() => Notifications.UnreadCount(MeId);

    /// <summary>Team of a task.</summary>
    public Team TeamOf(TaskItem task) => task == null ? null : FindTeam(task.TeamId);

    /// <summary>List of a task.</summary>
    public TaskList ListOf(TaskItem task) => task == null ? null : FindList(task.ListId);

    /// <summary>Summary "X of Y completed" of a task.</summary>
    public (int Completed, int Total) SummaryOf(TaskItem task) => TaskRules.Summary(task);

    /// <summary>True when the user can complete the task now.</summary>
    public bool CanComplete(TaskItem task) =>
        task != null && task.Assignments.Any(x => x.UserId == MeId && x.State != AssignmentState.Rejected) &&
        !task.Subtasks.Any(x => x.Required && !x.Completed) && !task.IsTerminal;

    /// <summary>True when the task is in the inbox of the user.</summary>
    public bool IsInInbox(TaskItem task) =>
        task != null && task.Assignments.Any(x => x.UserId == MeId && x.State == AssignmentState.PendingAcceptance);

    /// <summary>True when the task is waiting for the approval of the user.</summary>
    public bool IsWaitingMyApproval(TaskItem task) =>
        task != null && task.CreatedBy == MeId &&
        task.State is TaskState.CompletedByAssignees or TaskState.PendingApproval;

    /// <summary>True when the user can assign a Thank You point to the task.</summary>
    public bool CanGiveThankYou(TaskItem task) =>
        task != null && task.State == TaskState.Approved && task.CreatedBy == MeId;

    /// <summary>Colour of the team used for the border of the task in "My Tasks" (specification §4.2).</summary>
    public string TeamColourOf(TaskItem task) => TeamColors.Normalize(TeamOf(task)?.Color);

    /// <summary>True when the task is due soon, used to highlight it.</summary>
    public bool IsDueSoon(TaskItem task, TimeSpan? window = null)
    {
        if (task?.DueAt == null)
            return false;
        var now = _clock();
        return task.DueAt >= now && task.DueAt <= now + (window ?? TimeSpan.FromHours(24));
    }
}
