namespace TeamToDo.Core.Domain;

/// <summary>Validation rules and derived values of a task (specification §12).</summary>
public static class TaskRules
{
    public const int TitleMaxLength = 200;
    public const int ContactNameMaxLength = 80;
    public const int MaxContactNames = 5;

    /// <summary>Validates the fields required to create a task (AC-01).</summary>
    public static void ValidateNewTask(TaskItem task, TeamMode mode, IReadOnlyCollection<string> assigneeIds)
    {
        if (task == null)
            throw new DomainException(DomainError.NotFound, nameof(task));
        if (string.IsNullOrWhiteSpace(task.Title))
            throw new DomainException(DomainError.TitleRequired);
        if (task.Title.Length > TitleMaxLength)
            task.Title = task.Title[..TitleMaxLength];
        task.ContactNames = (task.ContactNames ?? new List<string>())
            .Select(n => (n ?? "").Trim())
            .Where(n => n.Length > 0)
            .Select(n => n.Length > ContactNameMaxLength ? n[..ContactNameMaxLength].TrimEnd() : n)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(MaxContactNames)
            .ToList();
        ValidatePeriod(task.StartAt, task.DueAt);
        if (mode == TeamMode.Workflow && assigneeIds is { Count: > 0 })
        {
            if (task.DueAt == null)
                throw new DomainException(DomainError.DueDateRequiredInWorkflow);
        }
    }

    /// <summary>The start of a period cannot follow its end (§12.4).</summary>
    public static void ValidatePeriod(DateTime? startAt, DateTime? dueAt)
    {
        if (startAt != null && dueAt != null && startAt > dueAt)
            throw new DomainException(DomainError.InvalidPeriod);
    }

    /// <summary>True when a task can be sent to the inbox: at least one assignee and a due date in workflow mode.</summary>
    public static bool CanBeSent(TaskItem task, TeamMode mode)
    {
        if (task.Assignments.Count == 0)
            return false;
        return mode != TeamMode.Workflow || task.DueAt != null;
    }

    /// <summary>Blocks the completion when a required subtask is still open (AC-04, §12.6).</summary>
    public static void EnsureRequiredSubtasksCompleted(TaskItem task)
    {
        if (task.Subtasks.Any(x => x.Required && !x.Completed))
            throw new DomainException(DomainError.RequiredSubtaskIncomplete);
    }

    /// <summary>Validates a reminder offset (specification §12.14).</summary>
    public static void ValidateReminder(Reminder reminder)
    {
        if (reminder == null || reminder.OffsetBeforeDue <= TimeSpan.Zero)
            throw new DomainException(DomainError.ReminderOffsetInvalid);
    }

    /// <summary>Validates a voice note (specification §12.13 and §4.10).</summary>
    public static void ValidateVoiceNote(VoiceNote note, int maxSeconds = 0)
    {
        if (note == null || string.IsNullOrWhiteSpace(note.AudioBase64) && string.IsNullOrWhiteSpace(note.AudioUrl))
            throw new DomainException(DomainError.VoiceNoteAudioRequired);
        if (maxSeconds > 0 && note.DurationSeconds > maxSeconds)
            throw new DomainException(DomainError.VoiceNoteTooLong);
    }

    /// <summary>Rejects any change on a task in a terminal state (specification §12.11).</summary>
    public static void EnsureNotTerminal(TaskItem task)
    {
        if (task.IsTerminal)
            throw new DomainException(DomainError.TerminalState);
    }

    /// <summary>Transfer is not allowed on approved or archived tasks (specification §12.15).</summary>
    public static void EnsureCanTransfer(TaskItem task)
    {
        EnsureNotTerminal(task);
        if (task.State is TaskState.Approved or TaskState.Archived)
            throw new DomainException(DomainError.TransferNotAllowed);
    }

    /// <summary>Active assignments are those still counting for the completion summary.</summary>
    public static IReadOnlyList<TaskAssignment> ActiveAssignments(TaskItem task) =>
        task.Assignments.Where(x => x.State != AssignmentState.Rejected).ToList();

    /// <summary>True when every active assignment is completed.</summary>
    public static bool AllActiveAssignmentsCompleted(TaskItem task)
    {
        var active = ActiveAssignments(task);
        return active.Count > 0 && active.All(x => x.State == AssignmentState.Completed);
    }

    /// <summary>Summary "X/Y completed" of a multi assignee task (specification §4.6).</summary>
    public static (int Completed, int Total) Summary(TaskItem task)
    {
        var active = ActiveAssignments(task);
        return (active.Count(x => x.State == AssignmentState.Completed), active.Count);
    }

    /// <summary>Moves a task to overdue when its due date has passed (specification §12.7).</summary>
    public static bool ApplyOverdueIfNeeded(TaskItem task, DateTime now)
    {
        if (task.DueAt == null || task.DueAt >= now)
            return false;
        if (task.State is TaskState.Approved or TaskState.Archived or TaskState.Cancelled or TaskState.Overdue)
            return false;
        TaskStateMachine.Apply(task, TaskEvent.DueDatePassed, now);
        return true;
    }

    /// <summary>Visibility of a task before its start date (specification §4.5).</summary>
    public static bool IsVisible(TaskItem task, DateTime now) =>
        task.StartVisibilityAt == null || task.StartVisibilityAt <= now;

    /// <summary>True when the task was completed after the due date.</summary>
    public static bool CompletedLate(TaskItem task) =>
        task.DueAt != null && task.CompletedUtc != null && task.CompletedUtc > task.DueAt;

    /// <summary>Appends an audit entry to the task history.</summary>
    public static void AddHistory(TaskItem task, string authorId, string action, string oldValue = null,
        string newValue = null, string note = null, DateTime? now = null)
    {
        task.History.Insert(0, new TaskHistoryEntry
        {
            TaskId = task.TaskId,
            AuthorId = authorId,
            Action = action,
            OldValue = oldValue,
            NewValue = newValue,
            Note = note,
            Utc = now ?? DateTime.UtcNow
        });
    }
}

/// <summary>Rules on the due date (specification §9).</summary>
public static class DueDateRules
{
    /// <summary>
    /// In workflow mode the assignee can never change the due date (AC-05) and the requester can only
    /// postpone it, never anticipate it (AC-06).
    /// </summary>
    public static void EnsureCanChange(TaskItem task, TeamMode mode, ActorContext actor, DateTime newDueUtc)
    {
        if (task == null)
            throw new DomainException(DomainError.NotFound, nameof(task));

        if (mode == TeamMode.Workflow)
        {
            if (!actor.IsOwnerOrAdmin && !actor.IsRequester)
                throw new DomainException(DomainError.DueDateImmutableForAssignee);
            if (task.DueAt != null && newDueUtc < task.DueAt.Value)
                throw new DomainException(DomainError.DueDateCannotBeAnticipated);
        }
        else
        {
            var allowed = actor.IsOwnerOrAdmin || actor.IsRequester ||
                          actor.IsAssignee && actor.Policy.AssigneeCanChangeDueDateSimple;
            if (!allowed)
                throw new DomainException(DomainError.Forbidden);
        }
    }

    /// <summary>Recomputes the reminders not yet sent after a postponement (specification §9.2).</summary>
    public static IReadOnlyList<Reminder> PendingRemindersToRecalculate(TaskItem task) =>
        task.Reminders.Where(x => !x.Sent).ToList();
}

/// <summary>Rules for the "Thank You" points and the reputation flower (specification §10).</summary>
public static class ThankYouRules
{
    /// <summary>Scores available for a task: 1-2 when completed late, 1-5 otherwise (AC-08).</summary>
    public static IReadOnlyList<int> AvailableScores(TaskItem task) =>
        TaskRules.CompletedLate(task) ? new[] { 1, 2 } : new[] { 1, 2, 3, 4, 5 };

    /// <summary>Validates a score against the state of the task.</summary>
    public static void EnsureCanAssign(TaskItem task, int score)
    {
        if (task == null)
            throw new DomainException(DomainError.NotFound, nameof(task));
        if (task.State != TaskState.Approved)
            throw new DomainException(DomainError.ThankYouOnlyAfterApproval);
        if (score is < 1 or > 5)
            throw new DomainException(DomainError.InvalidScore);
        if (!AvailableScores(task).Contains(score))
            throw new DomainException(DomainError.ScoreLimitedToNegative);
    }

    /// <summary>Flower state for a score.</summary>
    public static FlowerState Flower(int score) => score switch
    {
        <= 2 => FlowerState.Withered,
        3 => FlowerState.Neutral,
        _ => FlowerState.Bloomed
    };

    /// <summary>Reputation delta contributed by a score.</summary>
    public static int Delta(int score) => score switch
    {
        <= 2 => -1,
        3 => 0,
        _ => 1
    };

    /// <summary>Aggregated reputation of a user.</summary>
    public static double Aggregate(IEnumerable<ThankYouPoint> points, string userId)
    {
        var list = points.Where(x => x.ToUserId == userId).ToList();
        return list.Count == 0 ? 0 : list.Sum(x => Delta(x.Score));
    }

    /// <summary>Daily total shown to the assignee, who never sees the individual score (specification §10.2).</summary>
    public static int DailyTotal(IEnumerable<ThankYouPoint> points, string userId, DateTime dayUtc) =>
        points.Where(x => x.ToUserId == userId && x.CreatedUtc.Date == dayUtc.Date).Sum(x => x.Score);

    /// <summary>Colour band used by the admin distribution chart (blue/light blue positive, yellow/red negative).</summary>
    public static string ColourBand(int score) => score switch
    {
        <= 2 => "red",
        3 => "yellow",
        _ => "blue"
    };
}
