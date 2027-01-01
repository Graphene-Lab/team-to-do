using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;
using TeamToDo.Core.Protocol;

namespace TeamToDo.Core.Services;

/// <summary>Draft of a checklist item used when creating a task.</summary>
public readonly record struct SubtaskDraft(string Title, bool Required);

public sealed partial class TeamToDoService
{
    /// <summary>Returns a task by identifier.</summary>
    public TaskItem Task(string taskId) => FindTask(taskId);

    /// <summary>Tasks of a list, visible to the user.</summary>
    public IReadOnlyList<TaskItem> TasksOfList(string listId)
    {
        var now = _clock();
        return State.Tasks.Where(x => x.ListId == listId && TaskRules.IsVisible(x, now))
            .OrderBy(x => x.DueAt ?? DateTime.MaxValue).ThenBy(x => x.Title).ToList();
    }

    /// <summary>Tasks of a team.</summary>
    public IReadOnlyList<TaskItem> TeamTasks(string teamId, bool includeArchived = false) =>
        State.Tasks.Where(x => x.TeamId == teamId && (includeArchived || x.State != TaskState.Archived))
            .OrderBy(x => x.DueAt ?? DateTime.MaxValue).ToList();

    /// <summary>Tasks assigned to the user, from every team (specification §7.6): those waiting
    /// for the acceptance first, then the open ones by due date, then the closed ones (newest
    /// first). Archived tasks stay out.</summary>
    public IReadOnlyList<TaskItem> MyTasks()
    {
        var now = _clock();
        static int Group(TaskItem task) => task.State == TaskState.PendingAcceptance
            ? 0
            : task.State is TaskState.Approved or TaskState.Cancelled or TaskState.Rejected ? 2 : 1;
        return State.Tasks
            .Where(x => x.Assignments.Any(a => a.UserId == MeId && a.State != AssignmentState.Rejected))
            .Where(x => TaskRules.IsVisible(x, now) && x.State != TaskState.Archived)
            .OrderBy(Group)
            .ThenBy(x => Group(x) == 2
                ? DateTime.MaxValue.Ticks - (x.CompletedUtc ?? x.UpdatedUtc).Ticks
                : (x.DueAt ?? DateTime.MaxValue).Ticks)
            .ToList();
    }

    /// <summary>Tasks waiting for the acceptance of the user (inbox).</summary>
    public IReadOnlyList<TaskItem> Inbox()
    {
        var now = _clock();
        return State.Tasks.Where(x => TaskRules.IsVisible(x, now) &&
                                      x.Assignments.Any(a => a.UserId == MeId && a.State == AssignmentState.PendingAcceptance))
            .OrderBy(x => x.DueAt ?? DateTime.MaxValue).ToList();
    }

    /// <summary>Creates a task (specification §7.3 and §7.4).</summary>
    public TaskItem CreateTask(string teamId, string listId, string title, string description = null,
        DateTime? dueAt = null, TaskPriority priority = TaskPriority.Medium,
        IEnumerable<string> assigneeIds = null, IEnumerable<SubtaskDraft> subtasks = null,
        IEnumerable<TimeSpan> reminders = null, DateTime? startVisibilityAt = null, bool? approvalRequired = null,
        DateTime? startAt = null, int? estimatedMinutes = null, Recurrence recurrence = Recurrence.None,
        int recurrenceInterval = 1, DateTime? recurrenceUntil = null, IEnumerable<string> contactNames = null)
    {
        EnsureActiveMember(teamId);
        var team = FindTeam(teamId) ?? throw new DomainException(DomainError.NotFound);
        var list = FindList(listId) ?? throw new DomainException(DomainError.NotFound);
        if (list.TeamId != teamId)
            throw new DomainException(DomainError.NotFound);
        PermissionMatrix.Ensure(TeamAction.CreateTask, ActorFor(team));

        var task = new TaskItem
        {
            TeamId = teamId,
            ListId = listId,
            Title = title,
            Description = description,
            ContactNames = (contactNames ?? Enumerable.Empty<string>()).ToList(),
            CreatedBy = MeId,
            DueAt = dueAt?.ToUniversalTime(),
            StartAt = startAt?.ToUniversalTime(),
            EstimatedMinutes = estimatedMinutes,
            Recurrence = recurrence,
            RecurrenceInterval = Math.Max(1, recurrenceInterval),
            RecurrenceUntil = recurrenceUntil?.ToUniversalTime(),
            StartVisibilityAt = startVisibilityAt?.ToUniversalTime(),
            Priority = priority,
            AcceptanceRequired = team.Mode == TeamMode.Workflow,
            ApprovalRequired = approvalRequired ?? team.Mode == TeamMode.Workflow,
            CreatedUtc = _clock(),
            UpdatedUtc = _clock()
        };

        var wanted = (assigneeIds ?? Array.Empty<string>()).Distinct().ToList();
        foreach (var userId in wanted)
        {
            var member = FindMembership(teamId, userId);
            if (member == null || member.Status != MembershipStatus.Active)
                continue;
            task.Assignments.Add(NewAssignment(task.TaskId, member, team.Mode));
        }

        TaskRules.ValidateNewTask(task, team.Mode, task.Assignments.Select(x => x.UserId).ToList());

        if (task.Assignments.Count > 0)
            task.State = team.Mode == TeamMode.Workflow ? TaskState.PendingAcceptance : TaskState.Accepted;

        foreach (var draft in subtasks ?? Enumerable.Empty<SubtaskDraft>())
        {
            if (string.IsNullOrWhiteSpace(draft.Title))
                continue;
            task.Subtasks.Add(new Subtask
            {
                TaskId = task.TaskId,
                Title = draft.Title.Trim(),
                Required = draft.Required,
                OrderIndex = task.Subtasks.Count
            });
        }

        foreach (var offset in reminders ?? Enumerable.Empty<TimeSpan>())
        {
            var reminder = new Reminder { TaskId = task.TaskId, OffsetBeforeDue = offset };
            TaskRules.ValidateReminder(reminder);
            task.Reminders.Add(reminder);
        }

        Audit(task, "Created", null, task.State.ToString());
        State.Tasks.Add(task);

        var assignees = task.Assignments.Select(x => x.UserId).ToList();
        if (assignees.Count > 0)
        {
            Send(teamId, Audience(task), Command.TaskUpsert, task);
            Notify(teamId, assignees, NotificationKind.NewTaskAssigned, NotificationEntityType.Task,
                task.TaskId, L.NewTaskAssigned, task.Title);
            if (team.Mode == TeamMode.Workflow)
                Notify(teamId, assignees, NotificationKind.TaskPendingAcceptance, NotificationEntityType.Assignment,
                    task.TaskId, L.TaskPendingAcceptance, task.Title);
        }

        Persist();
        return task;
    }

    /// <summary>Assigns an existing task to more members.</summary>
    public void AssignTask(string taskId, IEnumerable<string> userIds)
    {
        var task = FindTask(taskId) ?? throw new DomainException(DomainError.NotFound);
        TaskRules.EnsureNotTerminal(task);
        if (task.State is TaskState.CompletedByAssignees or TaskState.PendingApproval or TaskState.Approved)
            throw new DomainException(DomainError.InvalidTransition);
        EnsureActiveMember(task.TeamId);
        PermissionMatrix.Ensure(TeamAction.AssignTask, ActorFor(task));

        var team = FindTeam(task.TeamId);
        if (team?.Mode == TeamMode.Workflow && task.DueAt == null)
            throw new DomainException(DomainError.DueDateRequiredInWorkflow);

        var added = new List<string>();
        foreach (var userId in (userIds ?? Array.Empty<string>()).Distinct())
        {
            if (task.Assignments.Any(x => x.UserId == userId && x.State != AssignmentState.Rejected))
                continue;
            var member = FindMembership(task.TeamId, userId);
            if (member == null || member.Status != MembershipStatus.Active)
                continue;
            task.Assignments.Add(NewAssignment(task.TaskId, member, team?.Mode ?? TeamMode.Simple));
            added.Add(userId);
        }

        if (added.Count == 0)
            return;

        if (task.State == TaskState.Created)
        {
            var transition = team?.Mode == TeamMode.Workflow ? TaskEvent.SendToInbox : TaskEvent.AssignDirect;
            if (TaskStateMachine.CanTransition(task.State, transition))
                TaskStateMachine.Apply(task, transition, _clock());
        }
        else if (task.State == TaskState.Rejected && team?.Mode == TeamMode.Workflow)
        {
            // The requester can reassign a rejected task (§7.4): the new assignment goes back to the inbox.
            TaskStateMachine.Apply(task, TaskEvent.Reassign, _clock());
        }

        Audit(task, "Assigned", null, string.Join(",", added));
        Send(task.TeamId, Audience(task), Command.TaskUpsert, task);
        Notify(task.TeamId, added, NotificationKind.NewTaskAssigned, NotificationEntityType.Task,
            task.TaskId, L.NewTaskAssigned, task.Title);
        Persist();
    }

    /// <summary>The assignee accepts the task (specification §7.4).</summary>
    public void AcceptTask(string taskId)
    {
        var task = FindTask(taskId) ?? throw new DomainException(DomainError.NotFound);
        var assignment = MyAssignment(task) ?? throw new DomainException(DomainError.NotFound);
        PermissionMatrix.Ensure(TeamAction.AcceptTask, ActorFor(task));

        AcceptCore(task, assignment, _clock());
        Audit(task, "Accepted");
        Notify(task.TeamId, RequesterAndOwner(task), NotificationKind.TaskAccepted,
            NotificationEntityType.Assignment, task.TaskId, L.TaskAcceptedNotify, task.Title);
        Send(task.TeamId, Audience(task), Command.TaskAccept, Action(task, assignment));
        Persist();
    }

    /// <summary>The assignee rejects the task.</summary>
    public void RejectTask(string taskId, string reason)
    {
        var task = FindTask(taskId) ?? throw new DomainException(DomainError.NotFound);
        var assignment = MyAssignment(task) ?? throw new DomainException(DomainError.NotFound);
        PermissionMatrix.Ensure(TeamAction.AcceptTask, ActorFor(task));

        RejectCore(task, assignment, reason, _clock(),
            PolicyFor(task.TeamId).ReturnToRequesterOnRejection);
        Audit(task, "Rejected", null, reason);
        Notify(task.TeamId, RequesterAndOwner(task), NotificationKind.TaskRejectedByAssignee,
            NotificationEntityType.Assignment, task.TaskId, L.TaskRejectedByAssignee, task.Title);
        Send(task.TeamId, Audience(task), Command.TaskReject, Action(task, assignment, reason));
        Persist();
    }

    /// <summary>The assignee starts working on the task.</summary>
    public void StartTask(string taskId)
    {
        var task = FindTask(taskId) ?? throw new DomainException(DomainError.NotFound);
        var assignment = MyAssignment(task) ?? throw new DomainException(DomainError.NotFound);
        PermissionMatrix.Ensure(TeamAction.CompleteTask, ActorFor(task));

        StartCore(task, assignment, _clock());
        Audit(task, "Started");
        Send(task.TeamId, Audience(task), Command.TaskStart, Action(task, assignment));
        Persist();
    }

    /// <summary>The assignee completes the task (AC-04, §12.6).</summary>
    public void CompleteTask(string taskId, string note = null)
    {
        var task = FindTask(taskId) ?? throw new DomainException(DomainError.NotFound);
        var assignment = MyAssignment(task) ?? throw new DomainException(DomainError.NotFound);
        PermissionMatrix.Ensure(TeamAction.CompleteTask, ActorFor(task));

        CompleteCore(task, assignment, note, _clock());
        Audit(task, "Completed", null, note);

        Notify(task.TeamId, RequesterAndOwner(task), NotificationKind.TaskCompleted,
            NotificationEntityType.Task, task.TaskId, L.TaskCompletedNotify, task.Title);
        if (task.State == TaskState.PendingApproval)
            Notify(task.TeamId, RequesterAndOwner(task), NotificationKind.TaskPendingApproval,
                NotificationEntityType.Approval, task.TaskId, L.TaskPendingApproval, task.Title);

        if (task.State is TaskState.PendingApproval or TaskState.Approved)
            SpawnRecurrence(task);

        Send(task.TeamId, Audience(task), Command.TaskComplete, Action(task, assignment, note));
        Persist();
    }

    /// <summary>Creates the next occurrence of a recurring task once, when the current one is completed.</summary>
    private void SpawnRecurrence(TaskItem task)
    {
        if (task.Recurrence == Recurrence.None || !string.IsNullOrEmpty(task.NextTaskId))
            return;
        var nextDue = RecurrenceRules.NextDue(task);
        if (nextDue == null)
            return;

        var team = FindTeam(task.TeamId);
        var length = task.StartAt != null && task.DueAt != null ? task.DueAt.Value - task.StartAt.Value : (TimeSpan?)null;
        var clone = new TaskItem
        {
            TeamId = task.TeamId,
            ListId = task.ListId,
            Title = task.Title,
            Description = task.Description,
            CreatedBy = task.CreatedBy,
            DueAt = nextDue,
            StartAt = length != null ? nextDue.Value - length.Value : null,
            EstimatedMinutes = task.EstimatedMinutes,
            Recurrence = task.Recurrence,
            RecurrenceInterval = task.RecurrenceInterval,
            RecurrenceUntil = task.RecurrenceUntil,
            Priority = task.Priority,
            AcceptanceRequired = task.AcceptanceRequired,
            ApprovalRequired = task.ApprovalRequired,
            CreatedUtc = _clock(),
            UpdatedUtc = _clock()
        };

        foreach (var previous in task.Assignments.Where(x => x.State != AssignmentState.Rejected))
        {
            var member = FindMembership(task.TeamId, previous.UserId);
            if (member != null && member.Status == MembershipStatus.Active)
                clone.Assignments.Add(NewAssignment(clone.TaskId, member, team?.Mode ?? TeamMode.Simple));
        }

        if (clone.Assignments.Count > 0)
            clone.State = team?.Mode == TeamMode.Workflow ? TaskState.PendingAcceptance : TaskState.Accepted;

        foreach (var subtask in task.Subtasks)
            clone.Subtasks.Add(new Subtask
            {
                TaskId = clone.TaskId,
                Title = subtask.Title,
                Required = subtask.Required,
                OrderIndex = clone.Subtasks.Count
            });
        foreach (var reminder in task.Reminders)
            clone.Reminders.Add(new Reminder
            {
                TaskId = clone.TaskId,
                OffsetBeforeDue = reminder.OffsetBeforeDue,
                Channel = reminder.Channel
            });

        Audit(clone, "Created", null, clone.State.ToString(), "recurrence");
        State.Tasks.Add(clone);
        task.NextTaskId = clone.TaskId;
        task.UpdatedUtc = _clock();

        Send(task.TeamId, Audience(task), Command.TaskUpsert, task);
        var assignees = clone.Assignments.Select(x => x.UserId).ToList();
        Send(clone.TeamId, Audience(clone), Command.TaskUpsert, clone);
        if (assignees.Count > 0)
            Notify(clone.TeamId, assignees, NotificationKind.NewTaskAssigned, NotificationEntityType.Task,
                clone.TaskId, L.NewTaskAssigned, clone.Title);
    }

    /// <summary>The requester approves the task.</summary>
    public void ApproveTask(string taskId)
    {
        var task = FindTask(taskId) ?? throw new DomainException(DomainError.NotFound);
        TaskRules.EnsureNotTerminal(task);
        EnsureActiveMember(task.TeamId);
        PermissionMatrix.Ensure(TeamAction.ApproveTask, ActorFor(task));

        ApproveCore(task, _clock());
        Audit(task, "Approved");
        Notify(task.TeamId, Assignees(task), NotificationKind.TaskApproved, NotificationEntityType.Approval,
            task.TaskId, L.TaskApprovedNotify, task.Title);
        Send(task.TeamId, Audience(task), Command.TaskApprove, new TaskActionPayload { TaskId = task.TaskId });
        Persist();
    }

    /// <summary>The requester rejects the completion and increments the rework counter.</summary>
    public void RejectCompletionTask(string taskId, string reason)
    {
        var task = FindTask(taskId) ?? throw new DomainException(DomainError.NotFound);
        TaskRules.EnsureNotTerminal(task);
        EnsureActiveMember(task.TeamId);
        PermissionMatrix.Ensure(TeamAction.ApproveTask, ActorFor(task));

        RejectCompletionCore(task, reason, _clock());
        Audit(task, "CompletionRejected", null, reason, reason);
        Notify(task.TeamId, Assignees(task), NotificationKind.TaskRejectedByRequester,
            NotificationEntityType.Approval, task.TaskId, L.TaskRejectedByRequester, task.Title);
        Send(task.TeamId, Audience(task), Command.TaskRejectCompletion,
            new TaskActionPayload { TaskId = task.TaskId, Reason = reason });
        CheckEscalation(task);
        Persist();
    }

    /// <summary>The assignee resumes a rejected task.</summary>
    public void ReopenTask(string taskId)
    {
        var task = FindTask(taskId) ?? throw new DomainException(DomainError.NotFound);
        var assignment = MyAssignment(task) ?? throw new DomainException(DomainError.NotFound);
        PermissionMatrix.Ensure(TeamAction.CompleteTask, ActorFor(task));

        ReopenCore(task, assignment, _clock());
        Audit(task, "Reopened");
        Send(task.TeamId, Audience(task), Command.TaskReopen, Action(task, assignment));
        Persist();
    }

    /// <summary>Cancels a task.</summary>
    public void CancelTask(string taskId)
    {
        var task = FindTask(taskId) ?? throw new DomainException(DomainError.NotFound);
        TaskRules.EnsureNotTerminal(task);
        EnsureActiveMember(task.TeamId);
        var actor = ActorFor(task);
        if (!actor.IsRequester && !actor.IsOwnerOrAdmin)
            throw new DomainException(DomainError.Forbidden);

        TaskStateMachine.Apply(task, TaskEvent.Cancel, _clock());
        Audit(task, "Cancelled");
        Send(task.TeamId, ActiveMembers(task.TeamId).Select(x => x.UserId), Command.TaskCancel,
            new TaskActionPayload { TaskId = task.TaskId });
        Persist();
    }

    /// <summary>Archives an approved task.</summary>
    public void ArchiveTask(string taskId)
    {
        var task = FindTask(taskId) ?? throw new DomainException(DomainError.NotFound);
        TaskRules.EnsureNotTerminal(task);
        EnsureActiveMember(task.TeamId);
        var actor = ActorFor(task);
        if (!actor.IsRequester && !actor.IsOwnerOrAdmin)
            throw new DomainException(DomainError.Forbidden);

        TaskStateMachine.Apply(task, TaskEvent.Archive, _clock());
        Audit(task, "Archived");
        Send(task.TeamId, ActiveMembers(task.TeamId).Select(x => x.UserId), Command.TaskArchive,
            new TaskActionPayload { TaskId = task.TaskId });
        Persist();
    }

    /// <summary>Transfers a task to another member ("申し送り", specification §7.5).</summary>
    public void TransferTask(string taskId, string toUserId)
    {
        var task = FindTask(taskId) ?? throw new DomainException(DomainError.NotFound);
        TaskRules.EnsureCanTransfer(task);
        EnsureActiveMember(task.TeamId);
        PermissionMatrix.Ensure(TeamAction.TransferTask, ActorFor(task));

        var target = FindMembership(task.TeamId, toUserId);
        if (target == null || target.Status != MembershipStatus.Active || toUserId == MeId)
            throw new DomainException(DomainError.NotFound);

        var previous = MyAssignment(task);
        if (previous != null)
        {
            previous.State = AssignmentState.Rejected;
            previous.RejectedUtc = _clock();
            previous.RejectionReason = "transferred";
        }

        var team = FindTeam(task.TeamId);
        task.Assignments.Add(NewAssignment(task.TaskId, target, TeamMode.Workflow));
        task.UpdatedUtc = _clock();
        Audit(task, "Transferred", previous?.UserId, toUserId);

        Send(task.TeamId, new[] { toUserId }, Command.TaskTransfer, new TaskTransferPayload
        {
            Task = task,
            FromUserId = MeId,
            ToUserId = toUserId,
            ToPublicKey = target.PublicKey,
            ToDisplayName = target.DisplayName
        });
        Send(task.TeamId, Audience(task).Where(x => x != toUserId), Command.TaskUpsert, task);
        Notify(task.TeamId, new[] { toUserId }, NotificationKind.TaskPendingAcceptance,
            NotificationEntityType.Assignment, task.TaskId, L.TaskPendingAcceptance, task.Title);
        Notify(task.TeamId, new[] { task.CreatedBy }, NotificationKind.TaskAccepted,
            NotificationEntityType.Task, task.TaskId, L.TaskAcceptedNotify, task.Title);
        Persist();
    }

    /// <summary>Changes the due date according to specification §9.</summary>
    public void ChangeDueDate(string taskId, DateTime newDueUtc)
    {
        var task = FindTask(taskId) ?? throw new DomainException(DomainError.NotFound);
        TaskRules.EnsureNotTerminal(task);
        EnsureActiveMember(task.TeamId);
        var team = FindTeam(task.TeamId);
        var actor = ActorFor(task);
        DueDateRules.EnsureCanChange(task, team?.Mode ?? TeamMode.Simple, actor, newDueUtc);
        TaskRules.ValidatePeriod(task.StartAt, newDueUtc.ToUniversalTime());

        var old = task.DueAt;
        task.DueAt = newDueUtc.ToUniversalTime();
        ReminderScheduler.Recalculate(task);
        Audit(task, "DueDateChanged", old?.ToString("O"), task.DueAt.Value.ToString("O"));

        Send(task.TeamId, Audience(task), Command.TaskDueDateChanged, new DueDateChangedPayload
        {
            TaskId = task.TaskId,
            NewDueUtc = task.DueAt.Value,
            OldDueUtc = old,
            AuthorId = MeId
        });
        Notify(task.TeamId, Assignees(task), NotificationKind.DueDateApproaching,
            NotificationEntityType.Task, task.TaskId, L.DueDateChanged, task.Title);
        Persist();
    }

    /// <summary>Replaces the reminders of a task.</summary>
    public void SetReminders(string taskId, IEnumerable<Reminder> reminders)
    {
        var task = FindTask(taskId) ?? throw new DomainException(DomainError.NotFound);
        TaskRules.EnsureNotTerminal(task);
        EnsureActiveMember(task.TeamId);
        PermissionMatrix.Ensure(TeamAction.CreateReminder, ActorFor(task));

        var list = new List<Reminder>();
        foreach (var reminder in reminders ?? Enumerable.Empty<Reminder>())
        {
            TaskRules.ValidateReminder(reminder);
            list.Add(new Reminder
            {
                TaskId = task.TaskId,
                OffsetBeforeDue = reminder.OffsetBeforeDue,
                Channel = reminder.Channel
            });
        }

        task.Reminders = list;
        Audit(task, "RemindersChanged", null, list.Count.ToString());
        Send(task.TeamId, Audience(task), Command.ReminderSet, task);
        Persist();
    }

    /// <summary>Adds a checklist item.</summary>
    public Subtask AddSubtask(string taskId, string title, bool required = false, string assignedTo = null)
    {
        var task = FindTask(taskId) ?? throw new DomainException(DomainError.NotFound);
        TaskRules.EnsureNotTerminal(task);
        var actor = ActorFor(task);
        PermissionMatrix.Ensure(TeamAction.Comment, actor);
        if (actor.IsAssignee && !actor.IsRequester && !actor.Policy.AssigneeCanCreateSubtask)
            throw new DomainException(DomainError.Forbidden);
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException(DomainError.TitleRequired);

        var subtask = new Subtask
        {
            TaskId = task.TaskId,
            Title = title.Trim(),
            Required = required,
            AssignedTo = assignedTo,
            OrderIndex = task.Subtasks.Count
        };
        task.Subtasks.Add(subtask);
        Audit(task, "SubtaskAdded", null, subtask.Title);
        Send(task.TeamId, Audience(task), Command.SubtaskUpsert, subtask);
        Persist();
        return subtask;
    }

    /// <summary>Marks a checklist item as completed or open.</summary>
    public void ToggleSubtask(string taskId, string subtaskId, bool completed)
    {
        var task = FindTask(taskId) ?? throw new DomainException(DomainError.NotFound);
        TaskRules.EnsureNotTerminal(task);
        PermissionMatrix.Ensure(TeamAction.Comment, ActorFor(task));
        var subtask = task.Subtasks.FirstOrDefault(x => x.SubtaskId == subtaskId)
                      ?? throw new DomainException(DomainError.NotFound);
        subtask.Completed = completed;
        Audit(task, "SubtaskChanged", subtask.Title, completed ? "done" : "open");
        Send(task.TeamId, Audience(task), Command.SubtaskUpsert, subtask);
        Persist();
    }

    /// <summary>Starts the stopwatch of the assignment of the user (specification §4.12).</summary>
    public void StartStopwatch(string taskId)
    {
        var task = FindTask(taskId) ?? throw new DomainException(DomainError.NotFound);
        var assignment = MyAssignment(task) ?? throw new DomainException(DomainError.NotFound);
        PermissionMatrix.Ensure(TeamAction.UseStopwatch, ActorFor(task));
        if (assignment.StopwatchRunning)
            return;
        assignment.StopwatchRunning = true;
        assignment.StopwatchStartedUtc = _clock();
        Send(task.TeamId, Audience(task), Command.StopwatchUpdate, new StopwatchPayload
        {
            TaskId = task.TaskId,
            AssignmentId = assignment.AssignmentId,
            UserId = MeId,
            Operation = StopwatchPayload.StopwatchOperation.Start,
            Utc = _clock()
        });
        Persist();
    }

    /// <summary>Pauses the stopwatch and accumulates the elapsed time.</summary>
    public void PauseStopwatch(string taskId)
    {
        var task = FindTask(taskId) ?? throw new DomainException(DomainError.NotFound);
        var assignment = MyAssignment(task) ?? throw new DomainException(DomainError.NotFound);
        PermissionMatrix.Ensure(TeamAction.UseStopwatch, ActorFor(task));
        if (!assignment.StopwatchRunning)
            return;

        var now = _clock();
        if (assignment.StopwatchStartedUtc != null)
            assignment.StopwatchAccumulatedSeconds +=
                (int)Math.Max(0, (now - assignment.StopwatchStartedUtc.Value).TotalSeconds);
        assignment.StopwatchRunning = false;
        assignment.StopwatchStartedUtc = null;
        assignment.TimeSpentSeconds = assignment.StopwatchAccumulatedSeconds;

        Send(task.TeamId, Audience(task), Command.StopwatchUpdate, new StopwatchPayload
        {
            TaskId = task.TaskId,
            AssignmentId = assignment.AssignmentId,
            UserId = MeId,
            Operation = StopwatchPayload.StopwatchOperation.Pause,
            Utc = now
        });
        Persist();
    }

    // ---------------------------------------------------------------- core transitions

    private TaskAssignment NewAssignment(string taskId, Membership member, TeamMode mode) => new()
    {
        TaskId = taskId,
        UserId = member.UserId,
        PublicKey = member.PublicKey,
        DisplayName = member.DisplayName,
        State = mode == TeamMode.Workflow ? AssignmentState.PendingAcceptance : AssignmentState.Accepted,
        AcceptedUtc = mode == TeamMode.Workflow ? null : _clock()
    };

    private static TaskActionPayload Action(TaskItem task, TaskAssignment assignment, string note = null) => new()
    {
        TaskId = task.TaskId,
        AssignmentId = assignment?.AssignmentId,
        UserId = assignment?.UserId,
        Note = note
    };

    private IEnumerable<string> Assignees(TaskItem task) =>
        task.Assignments.Where(x => x.State != AssignmentState.Rejected).Select(x => x.UserId).Distinct();

    /// <summary>
    /// Every active member of the team: the tasks of a list are visible to the whole team, so the state
    /// changes are broadcast to all the members and not only to the assignees.
    /// </summary>
    private IEnumerable<string> Audience(TaskItem task) =>
        ActiveMembers(task.TeamId).Select(x => x.UserId).Distinct();

    private IEnumerable<string> RequesterAndOwner(TaskItem task)
    {
        var list = new List<string> { task.CreatedBy };
        var owner = FindTeam(task.TeamId)?.OwnerId;
        if (!string.IsNullOrEmpty(owner))
            list.Add(owner);
        return list.Where(x => !string.IsNullOrEmpty(x)).Distinct();
    }

    private static void AcceptCore(TaskItem task, TaskAssignment assignment, DateTime now)
    {
        if (assignment == null)
            throw new DomainException(DomainError.NotFound);
        if (assignment.State is AssignmentState.Accepted or AssignmentState.InProgress or AssignmentState.Completed)
            return;
        // An overdue task can still be accepted: the due date passed while the assignee had not answered yet.
        if (assignment.State != AssignmentState.PendingAcceptance ||
            task.State is not (TaskState.PendingAcceptance or TaskState.Accepted or TaskState.Overdue))
            throw new DomainException(DomainError.InvalidTransition);

        assignment.State = AssignmentState.Accepted;
        assignment.AcceptedUtc = now;
        task.UpdatedUtc = now;

        var active = TaskRules.ActiveAssignments(task);
        if (TaskStateMachine.CanTransition(task.State, TaskEvent.FirstAssigneeAccepted))
            TaskStateMachine.Apply(task, TaskEvent.FirstAssigneeAccepted, now);
    }

    private static void RejectCore(TaskItem task, TaskAssignment assignment, string reason, DateTime now,
        bool returnToRequester = false)
    {
        if (assignment == null)
            throw new DomainException(DomainError.NotFound);
        if (assignment.State != AssignmentState.PendingAcceptance)
            throw new DomainException(DomainError.InvalidTransition);
        assignment.State = AssignmentState.Rejected;
        assignment.RejectedUtc = now;
        assignment.RejectionReason = reason;
        task.UpdatedUtc = now;

        if ((returnToRequester || TaskRules.ActiveAssignments(task).Count == 0) &&
            TaskStateMachine.CanTransition(task.State, TaskEvent.AssigneeRejected))
            TaskStateMachine.Apply(task, TaskEvent.AssigneeRejected, now);
    }

    private static void StartCore(TaskItem task, TaskAssignment assignment, DateTime now)
    {
        if (assignment == null)
            throw new DomainException(DomainError.NotFound);
        if (task.State is TaskState.PendingAcceptance or TaskState.Created or TaskState.Rejected ||
            task.IsTerminal)
            throw new DomainException(DomainError.InvalidTransition);
        assignment.State = AssignmentState.InProgress;
        task.UpdatedUtc = now;
        if (TaskStateMachine.CanTransition(task.State, TaskEvent.StartWork))
            TaskStateMachine.Apply(task, TaskEvent.StartWork, now);
    }

    private static void CompleteCore(TaskItem task, TaskAssignment assignment, string note, DateTime now)
    {
        if (assignment == null)
            throw new DomainException(DomainError.NotFound);
        if (task.State is TaskState.PendingAcceptance or TaskState.Created or TaskState.Rejected ||
            task.IsTerminal)
            throw new DomainException(DomainError.InvalidTransition);
        TaskRules.EnsureRequiredSubtasksCompleted(task);

        assignment.State = AssignmentState.Completed;
        assignment.CompletedUtc = now;
        assignment.CompletionNote = note;
        assignment.ApprovalStatus = task.ApprovalRequired ? ApprovalStatus.Pending : ApprovalStatus.NotRequired;
        if (assignment.StopwatchRunning && assignment.StopwatchStartedUtc != null)
        {
            assignment.StopwatchAccumulatedSeconds +=
                (int)Math.Max(0, (now - assignment.StopwatchStartedUtc.Value).TotalSeconds);
            assignment.StopwatchRunning = false;
            assignment.StopwatchStartedUtc = null;
        }

        assignment.TimeSpentSeconds = assignment.StopwatchAccumulatedSeconds;
        task.UpdatedUtc = now;

        if (!TaskRules.AllActiveAssignmentsCompleted(task))
            return;
        if (TaskStateMachine.CanTransition(task.State, TaskEvent.Complete))
            TaskStateMachine.Apply(task, TaskEvent.Complete, now);
        if (task.ApprovalRequired && TaskStateMachine.CanTransition(task.State, TaskEvent.RequestApproval))
            TaskStateMachine.Apply(task, TaskEvent.RequestApproval, now);
    }

    private static void ApproveCore(TaskItem task, DateTime now)
    {
        if (task.State == TaskState.Approved)
            return;
        TaskStateMachine.Apply(task, TaskEvent.Approve, now);
        foreach (var assignment in task.Assignments)
            if (assignment.State == AssignmentState.Completed)
                assignment.ApprovalStatus = ApprovalStatus.Approved;
    }

    private static void RejectCompletionCore(TaskItem task, string reason, DateTime now)
    {
        task.ReworkCount++;
        TaskStateMachine.Apply(task, TaskEvent.RejectCompletion, now);
        foreach (var assignment in task.Assignments)
        {
            if (assignment.State != AssignmentState.Completed)
                continue;
            assignment.ApprovalStatus = ApprovalStatus.Rejected;
            assignment.State = AssignmentState.Reopened;
            assignment.CompletedUtc = null;
        }
    }

    private static void ReopenCore(TaskItem task, TaskAssignment assignment, DateTime now)
    {
        if (assignment == null)
            throw new DomainException(DomainError.NotFound);
        assignment.State = AssignmentState.Reopened;
        if (TaskStateMachine.CanTransition(task.State, TaskEvent.Reopen))
            TaskStateMachine.Apply(task, TaskEvent.Reopen, now);
        task.UpdatedUtc = now;
    }

    private void CheckEscalation(TaskItem task)
    {
        if (task.ReworkCount < 3)
            return;
        var targets = RequesterAndOwner(task).ToList();
        Notify(task.TeamId, targets, NotificationKind.TaskRejectedByRequester, NotificationEntityType.Task,
            task.TaskId, L.EscalationWarning, task.ReworkCount.ToString());
    }

    // ---------------------------------------------------------------- incoming

    private void ApplyTaskUpsert(TaskItem task, ProtocolEnvelope envelope)
    {
        if (task == null || string.IsNullOrEmpty(task.TaskId))
            return;
        var membership = Me(task.TeamId);
        if (membership == null || membership.Status != MembershipStatus.Active)
            throw new DomainException(DomainError.TaskNotAccessible);
        if (envelope != null)
            EnsureSender(task.TeamId, envelope.SenderId);

        var existing = FindTask(task.TaskId);
        if (existing == null)
        {
            State.Tasks.Add(task);
            ReplayOrphans(task.TaskId);
        }
        else
        {
            if (task.UpdatedUtc < existing.UpdatedUtc)
                return;
            MergeTaskCollections(task, existing);
            var index = State.Tasks.IndexOf(existing);
            State.Tasks[index] = task;
        }

        // The notifications of a new task are pushed by the sender, so no local one is raised here.
    }

    /// <summary>Keeps the collections of the replaced task that the incoming copy does not carry
    /// (comments, attachments, voice notes, subtasks, history): an upsert built before them must not
    /// erase them.</summary>
    private static void MergeTaskCollections(TaskItem target, TaskItem source)
    {
        foreach (var comment in source.Comments ?? new List<Comment>())
            if (target.Comments.All(x => x.CommentId != comment.CommentId))
                target.Comments.Add(comment);
        target.Comments = target.Comments.OrderByDescending(x => x.CreatedUtc).ToList();
        foreach (var attachment in source.Attachments ?? new List<Attachment>())
            if (target.Attachments.All(x => x.AttachmentId != attachment.AttachmentId))
                target.Attachments.Add(attachment);
        foreach (var note in source.VoiceNotes ?? new List<VoiceNote>())
            if (target.VoiceNotes.All(x => x.VoiceNoteId != note.VoiceNoteId))
                target.VoiceNotes.Add(note);
        foreach (var subtask in source.Subtasks ?? new List<Subtask>())
            if (target.Subtasks.All(x => x.SubtaskId != subtask.SubtaskId))
                target.Subtasks.Add(subtask);
        foreach (var entry in source.History ?? new List<TaskHistoryEntry>())
            if (target.History.All(x => x.HistoryId != entry.HistoryId))
                target.History.Add(entry);
        target.History = target.History.OrderByDescending(x => x.Utc).ToList();
    }

    private void ApplyTaskCommand(Command command, TaskActionPayload payload, ProtocolEnvelope envelope)
    {
        if (payload == null)
            return;
        var senderId = envelope?.SenderId;
        var task = FindTask(payload.TaskId);
        if (task == null)
        {
            HoldOrphan(payload.TaskId, command, envelope);
            return;
        }

        var sender = EnsureSender(task.TeamId, senderId);
        var isAdmin = sender.Role is TeamRole.Owner or TeamRole.Admin;
        var isRequester = task.CreatedBy == senderId;

        var assignment = !string.IsNullOrEmpty(payload.AssignmentId)
            ? task.Assignments.FirstOrDefault(x => x.AssignmentId == payload.AssignmentId)
            : task.Assignments.FirstOrDefault(x => x.UserId == payload.UserId);

        var now = _clock();
        switch (command)
        {
            case Command.TaskAccept:
                EnsureAssignmentActor(assignment, senderId, isAdmin);
                AcceptCore(task, assignment, now);
                break;
            case Command.TaskReject:
                EnsureAssignmentActor(assignment, senderId, isAdmin);
                RejectCore(task, assignment, payload.Reason, now,
                    PolicyFor(task.TeamId).ReturnToRequesterOnRejection);
                break;
            case Command.TaskStart:
                EnsureAssignmentActor(assignment, senderId, isAdmin);
                ImplicitAccept(task, assignment, senderId, now);
                StartCore(task, assignment, now);
                break;
            case Command.TaskComplete:
                EnsureAssignmentActor(assignment, senderId, isAdmin);
                ImplicitAccept(task, assignment, senderId, now);
                CompleteCore(task, assignment, payload.Note, now);
                break;
            case Command.TaskApprove:
                EnsureRequesterOrAdmin(isRequester, isAdmin);
                ApproveCore(task, now);
                break;
            case Command.TaskRejectCompletion:
                EnsureRequesterOrAdmin(isRequester, isAdmin);
                RejectCompletionCore(task, payload.Reason, now);
                Audit(task, "CompletionRejected", null, payload.Reason, payload.Reason);
                break;
            case Command.TaskReopen:
                EnsureAssignmentActor(assignment, senderId, isAdmin);
                ReopenCore(task, assignment, now);
                break;
            case Command.TaskCancel:
                EnsureRequesterOrAdmin(isRequester, isAdmin);
                TaskStateMachine.Apply(task, TaskEvent.Cancel, now);
                break;
            case Command.TaskArchive:
                EnsureRequesterOrAdmin(isRequester, isAdmin);
                TaskStateMachine.Apply(task, TaskEvent.Archive, now);
                break;
        }
    }

    private static void EnsureAssignmentActor(TaskAssignment assignment, string senderId, bool isAdmin)
    {
        if (assignment == null || assignment.UserId != senderId && !isAdmin)
            throw new DomainException(DomainError.Forbidden);
    }

    /// <summary>
    /// Starting or completing implies the acceptance: the commands can arrive out of order, and the
    /// assignee that works on the task has accepted it in practice.
    /// </summary>
    private static void ImplicitAccept(TaskItem task, TaskAssignment assignment, string senderId, DateTime now)
    {
        if (assignment == null || assignment.UserId != senderId ||
            assignment.State != AssignmentState.PendingAcceptance)
            return;

        assignment.State = AssignmentState.Accepted;
        assignment.AcceptedUtc = now;
        var active = TaskRules.ActiveAssignments(task);
        if (TaskStateMachine.CanTransition(task.State, TaskEvent.FirstAssigneeAccepted))
            TaskStateMachine.Apply(task, TaskEvent.FirstAssigneeAccepted, now);
    }

    private static void EnsureRequesterOrAdmin(bool isRequester, bool isAdmin)
    {
        if (!isRequester && !isAdmin)
            throw new DomainException(DomainError.Forbidden);
    }

    private Membership EnsureSender(string teamId, string senderId)
    {
        var membership = FindMembership(teamId, senderId);
        if (membership == null || membership.Status != MembershipStatus.Active)
            throw new DomainException(DomainError.Forbidden);
        return membership;
    }

    private void EnsureSenderAdmin(string teamId, string senderId)
    {
        var membership = EnsureSender(teamId, senderId);
        if (membership.Role is not (TeamRole.Owner or TeamRole.Admin))
            throw new DomainException(DomainError.Forbidden);
    }

    private void ApplyTaskTransfer(TaskTransferPayload payload, ProtocolEnvelope envelope)
    {
        if (payload?.Task == null)
            return;
        var sender = EnsureSender(payload.Task.TeamId, envelope.SenderId);
        var isRequester = payload.Task.CreatedBy == envelope.SenderId;
        if (payload.FromUserId != envelope.SenderId && !isRequester &&
            sender.Role is not (TeamRole.Owner or TeamRole.Admin))
            throw new DomainException(DomainError.Forbidden);

        var existing = FindTask(payload.Task.TaskId);
        if (existing == null)
        {
            State.Tasks.Add(payload.Task);
            ReplayOrphans(payload.Task.TaskId);
        }
        else
        {
            MergeTaskCollections(payload.Task, existing);
            State.Tasks[State.Tasks.IndexOf(existing)] = payload.Task;
        }
    }

    private void ApplyDueDateChanged(DueDateChangedPayload payload, ProtocolEnvelope envelope)
    {
        if (payload == null)
            return;
        var task = FindTask(payload.TaskId);
        if (task == null)
        {
            HoldOrphan(payload.TaskId, Command.TaskDueDateChanged, envelope);
            return;
        }
        var sender = EnsureSender(task.TeamId, envelope.SenderId);
        var team = FindTeam(task.TeamId);
        var isAssignee = task.Assignments.Any(x => x.UserId == envelope.SenderId &&
                                                   x.State != AssignmentState.Rejected);
        var allowed = task.CreatedBy == envelope.SenderId ||
                      sender.Role is TeamRole.Owner or TeamRole.Admin ||
                      team?.Mode == TeamMode.Simple && isAssignee &&
                      (team.Policy?.AssigneeCanChangeDueDateSimple ?? true);
        if (!allowed)
            throw new DomainException(DomainError.Forbidden);

        var old = task.DueAt;
        if (team?.Mode == TeamMode.Workflow && old != null && payload.NewDueUtc < old.Value)
            throw new DomainException(DomainError.DueDateCannotBeAnticipated);

        task.DueAt = payload.NewDueUtc;
        ReminderScheduler.Recalculate(task);
        TaskRules.AddHistory(task, payload.AuthorId, "DueDateChanged", old?.ToString("O"),
            payload.NewDueUtc.ToString("O"), null, _clock());
    }
}
