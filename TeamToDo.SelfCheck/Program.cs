using System.Diagnostics;
using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;
using TeamToDo.Core.Protocol;
using TeamToDo.Core.Services;

namespace TeamToDo.SelfCheck;

/// <summary>
/// Executable checklist of the functional specification. Every check prints PASS or FAIL and the process
/// exits with a non zero code when at least one check fails.
/// </summary>
internal static class Program
{
    private static int _passed;
    private static readonly List<string> Failures = new();

    private static int Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Console.WriteLine("Team To Do — self-check of the functional specification");
        Console.WriteLine();

        Run("Localisation: six complete dictionaries", LocalisationComplete);
        Run("Localisation: device language selection", LocalisationDevice);
        Run("Localisation: domain error messages", LocalisationErrors);
        Run("Identità: nome visualizzato obbligatorio e proposto", DisplayNameRule);

        Run("AC-01 title required", TitleRequired);
        Run("§6.2 valid transitions", ValidTransitions);
        Run("AC-10 unlisted transitions rejected", InvalidTransitions);
        Run("§6.1 terminal states", TerminalStates);
        Run("AC-02 workflow send creates inbox assignment", WorkflowSendCreatesInbox);
        Run("AC-03 only accept or reject while pending", PendingAcceptanceActions);
        Run("AC-04 required checklist and approval", RequiredChecklistAndApproval);
        Run("AC-05 due date immutable for the assignee", DueDateImmutableForAssignee);
        Run("AC-06 due date can only be postponed", DueDateOnlyPostponed);
        Run("AC-07 Thank You points update reputation", ThankYouPoints);
        Run("AC-08 late task limits the score to 1-2", LateTaskScoreLimit);
        Run("Calendario: export .ics", CalendarExportCheck);

        Run("§5 permission matrix", PermissionMatrixCheck);
        Run("§4.6 multi assignee summary", MultiAssigneeSummary);
        Run("§4.11 reminders", ReminderRules);
        Run("§8.4 email cadence", EmailCadenceCheck);
        Run("§12.3 member removal", MemberRemoval);
        Run("§12.12 escalation after three reworks", EscalationCheck);
        Run("§12.13 voice note without audio", VoiceNoteCheck);
        Run("§12.15 transfer of approved task forbidden", TransferForbidden);
        Run("§12.8 team isolation", TeamIsolation);
        Run("§7.5 task transfer", TaskTransfer);
        Run("§4.13 templates", TemplatesCheck);
        Run("§7.8 broadcast", BroadcastCheck);
        Run("§8.1 notification history", NotificationHistory);
        Run("§3.1 vocal task creation", SpeechParsing);
        Run("§4.2 invite link", InviteLinkCheck);
        Run("Protocol end-to-end between two users", EndToEnd);

        Console.WriteLine();
        Console.WriteLine($"Passed: {_passed}   Failed: {Failures.Count}");
        if (Failures.Count > 0)
        {
            Console.WriteLine();
            foreach (var failure in Failures)
                Console.WriteLine("  FAIL " + failure);
            return 1;
        }

        Console.WriteLine("All checks passed.");
        return 0;
    }

    // ------------------------------------------------------------------ checks

    private static void LocalisationComplete()
    {
        var keys = Localizer.AllKeys();
        Assert(keys.Count > 150, $"expected more than 150 keys, found {keys.Count}");
        var problems = new List<string>();
        var samples = new[]
        {
            L.IdentityTitle, L.MyTasks, L.Accept, L.Complete, L.ErrorTitleRequired, L.NotificationHistory
        };

        foreach (var language in Localizer.SupportedLanguages)
        {
            foreach (var key in keys)
            {
                if (!Localizer.HasKey(language, key))
                {
                    problems.Add($"{language} misses key {key}");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(Localizer.Get(language, key)))
                    problems.Add($"{language}/{key} is empty");
            }

            if (language == Language.En)
                continue;

            // A dictionary copied from the English one would be identical almost everywhere.
            var identical = keys.Count(key => Localizer.Get(language, key) == Localizer.Get(Language.En, key));
            if (identical > keys.Count / 10)
                problems.Add($"{language} has {identical} values identical to English");
            foreach (var key in samples)
            {
                if (Localizer.Get(language, key) == Localizer.Get(Language.En, key))
                    problems.Add($"{language}/{key} was not translated");
            }
        }

        if (problems.Count > 0)
            throw new Exception(string.Join("; ", problems.Take(25)) +
                                (problems.Count > 25 ? $" (+{problems.Count - 25} more)" : string.Empty));

        foreach (var language in Localizer.SupportedLanguages)
        foreach (var state in Enum.GetValues<TaskState>())
            Assert(!string.IsNullOrWhiteSpace(Localizer.StateName(language, state)),
                $"missing state name {language}/{state}");
    }

    private static void LocalisationDevice()
    {
        Assert(Localizer.DetectFromDevice("it") == Language.It, "it");
        Assert(Localizer.DetectFromDevice("fr") == Language.Fr, "fr");
        Assert(Localizer.DetectFromDevice("es") == Language.Es, "es");
        Assert(Localizer.DetectFromDevice("de") == Language.De, "de");
        Assert(Localizer.DetectFromDevice("ru") == Language.Ru, "ru");
        Assert(Localizer.DetectFromDevice("en") == Language.En, "en");
        Assert(Localizer.DetectFromDevice("ja") == Language.En, "unsupported language must fall back to English");
    }

    private static void LocalisationErrors()
    {
        var localizer = new Localizer { Language = Language.It };
        foreach (var error in Enum.GetValues<DomainError>())
        {
            var key = Localizer.ErrorKey(error);
            Assert(Localizer.HasKey(Language.It, key), $"missing error key for {error}");
            Assert(!string.IsNullOrWhiteSpace(localizer.Get(key)), error.ToString());
        }
    }

    private static void TitleRequired()
    {
        var (owner, _, _) = SingleUser();
        var team = owner.CreateTeam("T", TeamMode.Simple);
        var list = owner.CreateList(team.TeamId, "L");
        var exception = Throws<DomainException>(() => owner.CreateTask(team.TeamId, list.ListId, "  "));
        Assert(exception.Error == DomainError.TitleRequired, exception.Error.ToString());
    }

    private static void ValidTransitions()
    {
        Assert(TaskStateMachine.Next(TaskState.Created, TaskEvent.SendToInbox) == TaskState.PendingAcceptance, "send");
        Assert(TaskStateMachine.Next(TaskState.Created, TaskEvent.AssignDirect) == TaskState.Accepted, "assign");
        Assert(TaskStateMachine.Next(TaskState.PendingAcceptance, TaskEvent.FirstAssigneeAccepted) == TaskState.Accepted, "accept");
        Assert(TaskStateMachine.Next(TaskState.Accepted, TaskEvent.StartWork) == TaskState.InProgress, "start");
        Assert(TaskStateMachine.Next(TaskState.InProgress, TaskEvent.Complete) == TaskState.CompletedByAssignees, "complete");
        Assert(TaskStateMachine.Next(TaskState.CompletedByAssignees, TaskEvent.RequestApproval) == TaskState.PendingApproval, "approval request");
        Assert(TaskStateMachine.Next(TaskState.PendingApproval, TaskEvent.Approve) == TaskState.Approved, "approve");
        Assert(TaskStateMachine.Next(TaskState.PendingApproval, TaskEvent.RejectCompletion) == TaskState.Rejected, "reject completion");
        Assert(TaskStateMachine.Next(TaskState.Rejected, TaskEvent.Reopen) == TaskState.Reopened, "reopen");
        Assert(TaskStateMachine.Next(TaskState.Reopened, TaskEvent.Complete) == TaskState.CompletedByAssignees, "complete again");
        Assert(TaskStateMachine.Next(TaskState.Approved, TaskEvent.Archive) == TaskState.Archived, "archive");
        Assert(TaskStateMachine.Next(TaskState.Accepted, TaskEvent.DueDatePassed) == TaskState.Overdue, "overdue");
        Assert(TaskStateMachine.Next(TaskState.Overdue, TaskEvent.Complete) == TaskState.CompletedByAssignees, "late complete");
        Assert(TaskStateMachine.Next(TaskState.InProgress, TaskEvent.Cancel) == TaskState.Cancelled, "cancel");
    }

    private static void InvalidTransitions()
    {
        var states = Enum.GetValues<TaskState>();
        var events = Enum.GetValues<TaskEvent>();
        var allowed = new HashSet<(TaskState, TaskEvent)>
        {
            (TaskState.Created, TaskEvent.SendToInbox), (TaskState.Created, TaskEvent.AssignDirect),
            (TaskState.PendingAcceptance, TaskEvent.FirstAssigneeAccepted),
            (TaskState.PendingAcceptance, TaskEvent.AssigneeRejected),
            (TaskState.Accepted, TaskEvent.StartWork), (TaskState.Reopened, TaskEvent.StartWork),
            (TaskState.Accepted, TaskEvent.Complete), (TaskState.InProgress, TaskEvent.Complete),
            (TaskState.Overdue, TaskEvent.Complete), (TaskState.Reopened, TaskEvent.Complete),
            (TaskState.CompletedByAssignees, TaskEvent.RequestApproval),
            (TaskState.CompletedByAssignees, TaskEvent.Approve), (TaskState.PendingApproval, TaskEvent.Approve),
            (TaskState.CompletedByAssignees, TaskEvent.RejectCompletion),
            (TaskState.PendingApproval, TaskEvent.RejectCompletion),
            (TaskState.Rejected, TaskEvent.Reopen), (TaskState.Approved, TaskEvent.Archive),
            (TaskState.Rejected, TaskEvent.Reassign)
        };
        foreach (var state in states)
        {
            if (state is not (TaskState.Approved or TaskState.Overdue or TaskState.Archived or TaskState.Cancelled))
                allowed.Add((state, TaskEvent.DueDatePassed));
            if (state is not (TaskState.Archived or TaskState.Cancelled))
                allowed.Add((state, TaskEvent.Cancel));

            foreach (var transition in events)
            {
                var expected = allowed.Contains((state, transition));
                Assert(TaskStateMachine.CanTransition(state, transition) == expected,
                    $"{state}/{transition} expected {expected}");
                if (!expected)
                {
                    var exception = Throws<DomainException>(() => TaskStateMachine.Next(state, transition));
                    Assert(exception.Error == DomainError.InvalidTransition, "wrong error");
                }
            }
        }
    }

    private static void TerminalStates()
    {
        Assert(TaskStateMachine.IsTerminal(TaskState.Archived), "archived");
        Assert(TaskStateMachine.IsTerminal(TaskState.Cancelled), "cancelled");
        Assert(TaskStateMachine.AllowedEvents(TaskState.Archived).Count == 0, "archived has no exit");
        Assert(TaskStateMachine.AllowedEvents(TaskState.Cancelled).Count == 0, "cancelled has no exit");

        var task = new TaskItem { State = TaskState.Archived };
        var exception = Throws<DomainException>(() => TaskRules.EnsureNotTerminal(task));
        Assert(exception.Error == DomainError.TerminalState, exception.Error.ToString());
    }

    private static void WorkflowSendCreatesInbox()
    {
        var harness = Harness.Create();
        var team = harness.Owner.CreateTeam("Squadra", TeamMode.Workflow);
        harness.Member.JoinTeam(harness.Owner.GetInviteLink(team.TeamId));
        WaitUntil(() => harness.Owner.Members(team.TeamId).Count == 2, "join");
        var list = harness.Owner.CreateList(team.TeamId, "Backlog");
        WaitUntil(() => harness.Member.Lists(team.TeamId).Count == 1, "list propagation");

        var task = harness.Owner.CreateTask(team.TeamId, list.ListId, "Preparare il report",
            dueAt: harness.Clock.Now.AddDays(2), assigneeIds: new[] { harness.Member.MeId });
        WaitUntil(() => harness.Member.State.Tasks.Count == 1, "task propagation");

        var remote = harness.Member.State.Tasks[0];
        Assert(remote.State == TaskState.PendingAcceptance, remote.State.ToString());
        Assert(remote.Assignments.Count == 1, "one assignment");
        Assert(remote.Assignments[0].State == AssignmentState.PendingAcceptance, "pending acceptance");
        Assert(task.AcceptanceRequired, "acceptance required in workflow");
        Assert(harness.Member.Inbox().Count == 1, "task in inbox");
        Assert(harness.Member.Notifications.History(harness.Member.MeId)
            .Any(x => x.Kind == NotificationKind.TaskPendingAcceptance), "notification sent");
    }

    private static void PendingAcceptanceActions()
    {
        Assert(!TaskStateMachine.CanTransition(TaskState.PendingAcceptance, TaskEvent.Complete), "cannot complete");
        Assert(!TaskStateMachine.CanTransition(TaskState.PendingAcceptance, TaskEvent.StartWork), "cannot start");
        Assert(TaskStateMachine.CanTransition(TaskState.PendingAcceptance, TaskEvent.AssigneeRejected), "can reject");
        Assert(TaskStateMachine.CanTransition(TaskState.PendingAcceptance, TaskEvent.FirstAssigneeAccepted), "can accept");

        var harness = Harness.Create();
        var team = harness.Owner.CreateTeam("Squadra", TeamMode.Workflow);
        harness.Member.JoinTeam(harness.Owner.GetInviteLink(team.TeamId));
        WaitUntil(() => harness.Owner.Members(team.TeamId).Count == 2, "join");
        var list = harness.Owner.CreateList(team.TeamId, "Backlog");
        WaitUntil(() => harness.Member.Lists(team.TeamId).Count == 1, "list");
        var task = harness.Owner.CreateTask(team.TeamId, list.ListId, "Attesa",
            dueAt: harness.Clock.Now.AddDays(1), assigneeIds: new[] { harness.Member.MeId });
        WaitUntil(() => harness.Member.State.Tasks.Count == 1, "task");

        var complete = Throws<DomainException>(() => harness.Member.CompleteTask(task.TaskId));
        Assert(complete.Error == DomainError.InvalidTransition, complete.Error.ToString());

        harness.Member.AcceptTask(task.TaskId);
        WaitUntil(() => harness.Member.State.Tasks[0].State == TaskState.Accepted, "accepted");
        WaitUntil(() => harness.Owner.State.Tasks[0].State == TaskState.Accepted, "accepted on the requester");
    }

    private static void RequiredChecklistAndApproval()
    {
        var harness = Harness.Create();
        var team = harness.Owner.CreateTeam("Squadra", TeamMode.Workflow);
        harness.Member.JoinTeam(harness.Owner.GetInviteLink(team.TeamId));
        WaitUntil(() => harness.Owner.Members(team.TeamId).Count == 2, "join");
        var list = harness.Owner.CreateList(team.TeamId, "Backlog");
        WaitUntil(() => harness.Member.Lists(team.TeamId).Count == 1, "list");

        var task = harness.Owner.CreateTask(team.TeamId, list.ListId, "Con checklist",
            dueAt: harness.Clock.Now.AddDays(1), assigneeIds: new[] { harness.Member.MeId },
            subtasks: new[] { new SubtaskDraft("Verifica", true), new SubtaskDraft("Extra", false) });
        WaitUntil(() => harness.Member.State.Tasks.Count == 1, "task");
        harness.Member.AcceptTask(task.TaskId);
        WaitUntil(() => harness.Member.State.Tasks[0].State == TaskState.Accepted, "accepted");

        var exception = Throws<DomainException>(() => harness.Member.CompleteTask(task.TaskId));
        Assert(exception.Error == DomainError.RequiredSubtaskIncomplete, exception.Error.ToString());

        var remote = harness.Member.State.Tasks[0];
        harness.Member.ToggleSubtask(task.TaskId, remote.Subtasks[0].SubtaskId, true);
        WaitUntil(() => harness.Owner.State.Tasks[0].Subtasks[0].Completed, "checklist propagation");

        harness.Member.CompleteTask(task.TaskId, "fatto");
        WaitUntil(() => harness.Member.State.Tasks[0].State == TaskState.PendingApproval, "pending approval");
        WaitUntil(() => harness.Owner.State.Tasks[0].State == TaskState.PendingApproval, "pending approval on the requester");
        Assert(harness.Owner.Notifications.History(harness.Owner.MeId)
            .Any(x => x.Kind == NotificationKind.TaskPendingApproval), "approval notification");
    }

    private static void DueDateImmutableForAssignee()
    {
        var harness = Harness.Create();
        var team = harness.Owner.CreateTeam("Squadra", TeamMode.Workflow);
        harness.Member.JoinTeam(harness.Owner.GetInviteLink(team.TeamId));
        WaitUntil(() => harness.Owner.Members(team.TeamId).Count == 2, "join");
        var list = harness.Owner.CreateList(team.TeamId, "Backlog");
        WaitUntil(() => harness.Member.Lists(team.TeamId).Count == 1, "list");
        var task = harness.Owner.CreateTask(team.TeamId, list.ListId, "Scadenza",
            dueAt: harness.Clock.Now.AddDays(3), assigneeIds: new[] { harness.Member.MeId });
        WaitUntil(() => harness.Member.State.Tasks.Count == 1, "task");

        var exception = Throws<DomainException>(() =>
            harness.Member.ChangeDueDate(task.TaskId, harness.Clock.Now.AddDays(5)));
        Assert(exception.Error == DomainError.DueDateImmutableForAssignee, exception.Error.ToString());
    }

    private static void DueDateOnlyPostponed()
    {
        var harness = Harness.Create();
        var team = harness.Owner.CreateTeam("Squadra", TeamMode.Workflow);
        harness.Member.JoinTeam(harness.Owner.GetInviteLink(team.TeamId));
        WaitUntil(() => harness.Owner.Members(team.TeamId).Count == 2, "join");
        var list = harness.Owner.CreateList(team.TeamId, "Backlog");
        var due = harness.Clock.Now.AddDays(3);
        var task = harness.Owner.CreateTask(team.TeamId, list.ListId, "Scadenza",
            dueAt: due, assigneeIds: new[] { harness.Member.MeId });

        WaitUntil(() => harness.Member.State.Tasks.Count == 1, "task");
        WaitUntil(() => harness.Member.State.Tasks[0].DueAt == due, "task on the assignee");

        var exception = Throws<DomainException>(() =>
            harness.Owner.ChangeDueDate(task.TaskId, due.AddDays(-1)));
        Assert(exception.Error == DomainError.DueDateCannotBeAnticipated, exception.Error.ToString());

        harness.Owner.ChangeDueDate(task.TaskId, due.AddDays(2));
        Assert(harness.Owner.State.Tasks[0].DueAt == due.AddDays(2), "postponed");
        WaitUntil(() => harness.Member.State.Tasks[0].DueAt == due.AddDays(2), "postponement propagated");
        Assert(harness.Owner.State.Tasks[0].History.Any(x => x.Action == "DueDateChanged"), "history");
    }

    private static void ThankYouPoints()
    {
        var harness = ApprovedTask(out var task);
        var point = harness.Owner.GiveThankYou(task.TaskId, harness.Member.MeId, 5, "ottimo");
        Assert(point.Score == 5, "score");
        Assert(harness.Owner.ReputationOf(harness.Member.MeId) == 1, "positive reputation");
        Assert(ThankYouRules.Flower(5) == FlowerState.Bloomed, "blooming flower");
        WaitUntil(() => harness.Member.ReputationOf(harness.Member.MeId) == 1, "reputation propagated");
        Assert(harness.Member.DailyPointsOf(harness.Member.MeId) == 5, "daily total");
        Assert(harness.Member.State.Me.ReputationScore == 1, "profile reputation");
    }

    private static void LateTaskScoreLimit()
    {
        var harness = ApprovedTask(out var task, dueOffsetDays: -2);
        Assert(TaskRules.CompletedLate(task), "task must be late");
        var scores = ThankYouRules.AvailableScores(task);
        Assert(scores.SequenceEqual(new[] { 1, 2 }), "only 1 and 2 available");
        var exception = Throws<DomainException>(() => harness.Owner.GiveThankYou(task.TaskId, harness.Member.MeId, 5));
        Assert(exception.Error == DomainError.ScoreLimitedToNegative, exception.Error.ToString());
        var point = harness.Owner.GiveThankYou(task.TaskId, harness.Member.MeId, 2);
        Assert(point.Score == 2, "negative score accepted");
        Assert(ThankYouRules.Flower(1) == FlowerState.Withered, "withered flower");
        Assert(ThankYouRules.ColourBand(1) == "red", "red band");
        Assert(ThankYouRules.ColourBand(5) == "blue", "blue band");
    }

    private static void CalendarExportCheck()
    {
        var task = new TaskItem
        {
            Title = "Evento; con, caratteri",
            Description = "linea1\nlinea2",
            DueAt = new DateTime(2026, 12, 13, 18, 0, 0, DateTimeKind.Utc)
        };
        var ics = CalendarExport.BuildIcs(task);
        Assert(ics.Contains("BEGIN:VEVENT") && ics.Contains("DTSTART:20261213T180000Z"), "evento");
        Assert(ics.Contains("Evento\\; con\\, caratteri"), "escape");
        Assert(ics.Contains("linea1\\nlinea2"), "descrizione");
        var empty = CalendarExport.BuildIcs(new TaskItem());
        Assert(empty.Contains("BEGIN:VCALENDAR") && !empty.Contains("BEGIN:VEVENT"), "senza scadenza");
    }

    private static void PermissionMatrixCheck()
    {
        var owner = new ActorContext { Role = TeamRole.Owner, Policy = new TeamPolicy() };
        var admin = new ActorContext { Role = TeamRole.Admin, Policy = new TeamPolicy() };
        var requester = new ActorContext { Role = TeamRole.Member, IsRequester = true, HasTaskAccess = true };
        var assignee = new ActorContext { Role = TeamRole.Member, IsAssignee = true, HasTaskAccess = true };
        var member = new ActorContext { Role = TeamRole.Member, HasTaskAccess = true };
        var outsider = new ActorContext { Role = TeamRole.Member, HasTaskAccess = false };

        Assert(PermissionMatrix.Check(TeamAction.RemoveMembers, owner).Allowed, "owner removes");
        Assert(PermissionMatrix.Check(TeamAction.RemoveMembers, admin).Allowed, "admin removes");
        Assert(!PermissionMatrix.Check(TeamAction.RemoveMembers, member).Allowed, "member cannot remove");
        Assert(PermissionMatrix.Check(TeamAction.ApproveTask, requester).Allowed, "requester approves");
        Assert(!PermissionMatrix.Check(TeamAction.ApproveTask, assignee).Allowed, "assignee cannot approve");
        Assert(PermissionMatrix.Check(TeamAction.AcceptTask, assignee).Allowed, "assignee accepts");
        Assert(!PermissionMatrix.Check(TeamAction.AcceptTask, member).Allowed, "member cannot accept");
        Assert(PermissionMatrix.Check(TeamAction.Comment, member).Allowed, "member with access comments");
        Assert(!PermissionMatrix.Check(TeamAction.Comment, outsider).Allowed, "no access, no comment");
        Assert(PermissionMatrix.Check(TeamAction.UseStopwatch, assignee).Allowed, "assignee stopwatch");
        Assert(!PermissionMatrix.Check(TeamAction.CreateReminder, assignee).Allowed, "assignee cannot create reminders");
        Assert(PermissionMatrix.Check(TeamAction.CreateReminder, requester).Allowed, "requester creates reminders");
        Assert(!PermissionMatrix.Check(TeamAction.SendBroadcast, member).Allowed, "member cannot broadcast");
        Assert(PermissionMatrix.Check(TeamAction.SendBroadcast, admin).Allowed, "admin broadcasts");

        var policy = new TeamPolicy { MembersCanCreateList = true, MembersCanCreateTask = true };
        Assert(PermissionMatrix.Check(TeamAction.CreateList, new ActorContext { Policy = policy }).Allowed, "policy list");
        Assert(PermissionMatrix.Check(TeamAction.CreateTask, new ActorContext { Policy = policy }).Allowed, "policy task");

        var template = new ActorContext { TemplateIsShared = true };
        Assert(PermissionMatrix.Check(TeamAction.UseTemplate, template).Allowed, "shared template");
        Assert(!PermissionMatrix.Check(TeamAction.UseTemplate, new ActorContext()).Allowed, "private template of others");

        var exception = Throws<DomainException>(() => PermissionMatrix.Ensure(TeamAction.ApproveTask, assignee));
        Assert(exception.Error == DomainError.Forbidden, "ensure throws");
    }

    private static void MultiAssigneeSummary()
    {
        var task = new TaskItem();
        for (var i = 0; i < 5; i++)
            task.Assignments.Add(new TaskAssignment
            {
                UserId = i.ToString(),
                State = i < 3 ? AssignmentState.Completed : AssignmentState.Accepted
            });
        Assert(TaskRules.Summary(task) == (3, 5), "3 of 5");

        task.Assignments[4].State = AssignmentState.Rejected;
        Assert(TaskRules.Summary(task) == (3, 4), "rejected assignments are excluded");
        Assert(!TaskRules.AllActiveAssignmentsCompleted(task), "not all completed");

        foreach (var assignment in task.Assignments.Where(x => x.State != AssignmentState.Rejected))
            assignment.State = AssignmentState.Completed;
        Assert(TaskRules.AllActiveAssignmentsCompleted(task), "all active completed");
    }

    private static void ReminderRules()
    {
        var exception = Throws<DomainException>(() => TaskRules.ValidateReminder(new Reminder
        {
            OffsetBeforeDue = TimeSpan.Zero
        }));
        Assert(exception.Error == DomainError.ReminderOffsetInvalid, exception.Error.ToString());
        Throws<DomainException>(() => TaskRules.ValidateReminder(new Reminder
        {
            OffsetBeforeDue = TimeSpan.FromHours(-1)
        }));

        var clock = new FakeClock(new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc));
        var task = new TaskItem
        {
            DueAt = clock.Now.AddHours(5),
            State = TaskState.Accepted,
            Reminders = new List<Reminder>
            {
                new() { OffsetBeforeDue = TimeSpan.FromHours(3), Channel = NotificationChannel.Email },
                new() { OffsetBeforeDue = TimeSpan.FromHours(1), Channel = NotificationChannel.Push }
            }
        };
        Assert(ReminderScheduler.FireTime(task, task.Reminders[0]) == clock.Now.AddHours(2), "fire time");
        var scheduler = new ReminderScheduler(clock.Call);
        Assert(scheduler.DueNow(new[] { task }).Count == 0, "nothing due yet");
        clock.Advance(TimeSpan.FromHours(2));
        var due = scheduler.DueNow(new[] { task });
        Assert(due.Count == 1 && due[0].Reminder.Channel == NotificationChannel.Email, "first reminder due");

        task.State = TaskState.Approved;
        Assert(scheduler.DueNow(new[] { task }).Count == 0, "approved suppresses");
        task.State = TaskState.Cancelled;
        Assert(scheduler.DueNow(new[] { task }).Count == 0, "cancelled suppresses");
        task.State = TaskState.Archived;
        Assert(scheduler.DueNow(new[] { task }).Count == 0, "archived suppresses");

        task.State = TaskState.Accepted;
        task.Reminders[0].Sent = true;
        ReminderScheduler.Recalculate(task);
        Assert(task.Reminders[0].Sent, "sent reminder is kept");
        Assert(task.Reminders[1].SentUtc == null, "pending reminder recalculated");
    }

    private static void EmailCadenceCheck()
    {
        var clock = new FakeClock(new DateTime(2026, 12, 12, 8, 0, 0, DateTimeKind.Utc));
        var state = new TeamToDoState
        {
            Me = new UserProfile
            {
                UserId = "1",
                Email = "user@example.com",
                NotificationPreferences = new NotificationPreferences
                {
                    EmailCadence = EmailCadence.Every10Minutes,
                    EmailEnabled = true
                }
            }
        };
        var sender = new RecordingEmailSender();
        var centre = new NotificationCenter(state, new Localizer(), sender, clock.Call);
        centre.Raise("1", NotificationKind.NewTaskAssigned, NotificationEntityType.Task, "t1", "team",
            L.NewTaskAssigned, "Task");
        var sent = centre.FlushEmailAsync().GetAwaiter().GetResult();
        Assert(sent == 1, $"first digest sent, got {sent}");
        Assert(sender.Sent.Count == 1, "one email");

        centre.Raise("1", NotificationKind.TaskApproved, NotificationEntityType.Task, "t1", "team",
            L.TaskApprovedNotify, "Task");
        clock.Advance(TimeSpan.FromMinutes(5));
        Assert(centre.FlushEmailAsync().GetAwaiter().GetResult() == 0, "cadence not elapsed");
        clock.Advance(TimeSpan.FromMinutes(6));
        Assert(centre.FlushEmailAsync().GetAwaiter().GetResult() == 1, "cadence elapsed");
        Assert(sender.Sent.Count == 2, "two emails");

        state.Me.NotificationPreferences.EmailCadence = EmailCadence.Disabled;
        centre.Raise("1", NotificationKind.TaskCompleted, NotificationEntityType.Task, "t1", "team",
            L.TaskCompletedNotify, "Task");
        clock.Advance(TimeSpan.FromHours(30));
        Assert(centre.FlushEmailAsync().GetAwaiter().GetResult() == 0, "disabled cadence");
    }

    private static void MemberRemoval()
    {
        var harness = Harness.Create();
        var team = harness.Owner.CreateTeam("Squadra", TeamMode.Workflow);
        harness.Member.JoinTeam(harness.Owner.GetInviteLink(team.TeamId));
        WaitUntil(() => harness.Owner.Members(team.TeamId).Count == 2, "join");
        var list = harness.Owner.CreateList(team.TeamId, "Backlog");
        var task = harness.Owner.CreateTask(team.TeamId, list.ListId, "Da riassegnare",
            dueAt: harness.Clock.Now.AddDays(1), assigneeIds: new[] { harness.Member.MeId });

        harness.Owner.RemoveMember(team.TeamId, harness.Member.MeId);
        var assignment = task.Assignments.First();
        Assert(assignment.State == AssignmentState.Rejected, "assignment rejected");
        Assert(assignment.RejectionReason == "member-removed", "reason");
        Assert(harness.Owner.Members(team.TeamId).Count == 1, "member removed");
        WaitUntil(() => harness.Member.Members(team.TeamId).All(x => x.UserId != harness.Member.MeId),
            "removal propagated");

        var ownerRemoval = Throws<DomainException>(() => harness.Owner.RemoveMember(team.TeamId, harness.Owner.MeId));
        Assert(ownerRemoval.Error == DomainError.OwnerCannotBeRemoved, ownerRemoval.Error.ToString());
    }

    private static void EscalationCheck()
    {
        var (service, team, list) = SingleUserWithTeam();
        var task = service.CreateTask(team.TeamId, list.ListId, "Rilavorata");
        task.ReworkCount = 3;
        Assert(service.Escalations().Any(x => x.TaskId == task.TaskId), "task in escalation list");

        var other = service.CreateTask(team.TeamId, list.ListId, "Normale");
        other.ReworkCount = 2;
        Assert(service.Escalations().All(x => x.TaskId != other.TaskId), "not escalated");
    }

    private static void VoiceNoteCheck()
    {
        var (service, team, list) = SingleUserWithTeam();
        var task = service.CreateTask(team.TeamId, list.ListId, "Nota vocale");
        var exception = Throws<DomainException>(() => service.AddVoiceNote(task.TaskId, null, 10));
        Assert(exception.Error == DomainError.VoiceNoteAudioRequired, exception.Error.ToString());

        var note = service.AddVoiceNote(task.TaskId, new byte[] { 1, 2, 3 }, 12, null, "trascrizione");
        Assert(note.DurationSeconds == 12, "duration");
        Assert(service.VoiceNoteContent(task.TaskId, note.VoiceNoteId).Length == 3, "audio");
    }

    private static void TransferForbidden()
    {
        var harness = ApprovedTask(out var task);
        var exception = Throws<DomainException>(() => harness.Owner.TransferTask(task.TaskId, harness.Member.MeId));
        Assert(exception.Error == DomainError.TransferNotAllowed, exception.Error.ToString());
    }

    private static void TeamIsolation()
    {
        var harness = Harness.Create();
        var team = harness.Owner.CreateTeam("Privato", TeamMode.Simple);
        var exception = Throws<DomainException>(() => harness.Member.CreateList(team.TeamId, "Intrusione"));
        Assert(exception.Error == DomainError.TaskNotAccessible, exception.Error.ToString());
        Assert(harness.Member.TeamTasks(team.TeamId).Count == 0, "no tasks visible");
        Assert(harness.Member.Teams().All(x => x.TeamId != team.TeamId), "team not visible");
    }

    private static void TaskTransfer()
    {
        var harness = Harness.Create(3);
        var team = harness.Owner.CreateTeam("Squadra", TeamMode.Workflow);
        team.Policy.AssigneeCanTransfer = true;
        harness.Owner.UpdateTeam(team.TeamId, team.Name, team.Mode, team.Color, team.Policy);

        var second = harness.Peers[1];
        var third = harness.Peers[2];
        second.JoinTeam(harness.Owner.GetInviteLink(team.TeamId));
        third.JoinTeam(harness.Owner.GetInviteLink(team.TeamId));
        WaitUntil(() => harness.Owner.Members(team.TeamId).Count == 3, "members");
        var list = harness.Owner.CreateList(team.TeamId, "Backlog");
        WaitUntil(() => third.Lists(team.TeamId).Count == 1, "list");

        var task = harness.Owner.CreateTask(team.TeamId, list.ListId, "Trasferibile",
            dueAt: harness.Clock.Now.AddDays(2), assigneeIds: new[] { second.MeId });
        WaitUntil(() => second.State.Tasks.Count == 1, "task on second");
        second.AcceptTask(task.TaskId);
        WaitUntil(() => second.State.Tasks[0].State == TaskState.Accepted, "accepted");

        second.TransferTask(task.TaskId, third.MeId);
        var transferred = second.State.Tasks[0];
        Assert(transferred.Assignments.Any(x => x.UserId == second.MeId && x.State == AssignmentState.Rejected &&
                                                 x.RejectionReason == "transferred"), "old assignment rejected");
        Assert(transferred.Assignments.Any(x => x.UserId == third.MeId &&
                                                 x.State == AssignmentState.PendingAcceptance), "new assignment");
        WaitUntil(() => third.State.Tasks.Any(x => x.Assignments.Any(a => a.UserId == third.MeId)), "transfer propagated");
        WaitUntil(() => harness.Owner.State.Tasks[0].Assignments.Any(x => x.UserId == third.MeId), "requester notified");
    }

    private static void TemplatesCheck()
    {
        var harness = Harness.Create();
        var team = harness.Owner.CreateTeam("Squadra", TeamMode.Simple);
        harness.Member.JoinTeam(harness.Owner.GetInviteLink(team.TeamId));
        WaitUntil(() => harness.Owner.Members(team.TeamId).Count == 2, "join");
        var list = harness.Owner.CreateList(team.TeamId, "Backlog");
        WaitUntil(() => harness.Member.Lists(team.TeamId).Count == 1, "list");

        var template = harness.Owner.SaveTemplate(team.TeamId, "Onboarding", new[]
        {
            new TemplateTaskPayload
            {
                Title = "Creare account",
                Priority = TaskPriority.High,
                Checklist = new List<string> { "Email", "Password" }
            }
        });
        WaitUntil(() => harness.Member.Templates(team.TeamId).Count == 1, "template shared");

        var created = harness.Owner.CreateFromTemplate(team.TeamId, list.ListId, template.TemplateId);
        Assert(created.Count == 1, "one task from template");
        Assert(created[0].Subtasks.Count == 2, "checklist created");
        Assert(created[0].Priority == TaskPriority.High, "priority copied");

        var json = harness.Owner.ExportTemplate(template.TemplateId);
        var imported = harness.Member.ImportTemplate(team.TeamId, json);
        Assert(imported.TemplateId != template.TemplateId, "new id");
        Assert(imported.TaskPayload.Count == 1, "payload imported");
    }

    private static void BroadcastCheck()
    {
        var harness = Harness.Create();
        var team = harness.Owner.CreateTeam("Squadra", TeamMode.Simple);
        harness.Member.JoinTeam(harness.Owner.GetInviteLink(team.TeamId));
        WaitUntil(() => harness.Owner.Members(team.TeamId).Count == 2, "join");

        var message = harness.Owner.Broadcast(team.TeamId, "Riunione alle 15");
        Assert(message.Body.Contains("15"), "message");
        WaitUntil(() => harness.Member.Broadcasts(team.TeamId).Count == 1, "broadcast propagated");
        WaitUntil(() => harness.Member.Notifications.History(harness.Member.MeId)
            .Any(x => x.Kind == NotificationKind.BroadcastMessage), "broadcast notification");

        var exception = Throws<DomainException>(() => harness.Member.Broadcast(team.TeamId, "Non permesso"));
        Assert(exception.Error == DomainError.Forbidden, exception.Error.ToString());
    }

    private static void NotificationHistory()
    {
        var (service, _, _) = SingleUser();
        service.Notifications.Raise(service.MeId, NotificationKind.NewTaskAssigned,
            NotificationEntityType.Task, "t1", "team", L.NewTaskAssigned, "A");
        service.Notifications.Raise(service.MeId, NotificationKind.TaskApproved,
            NotificationEntityType.Task, "t2", "team", L.TaskApprovedNotify, "B");
        Assert(service.Notifications.History(service.MeId).Count == 2, "history");
        Assert(service.UnreadNotifications() == 2, "unread");
        var marked = service.Notifications.MarkAllRead(service.MeId);
        Assert(marked == 2, "marked");
        Assert(service.UnreadNotifications() == 0, "all read");
        var text = service.Notifications.Text(service.Notifications.History(service.MeId)[0]);
        Assert(text.Contains("A") || text.Contains("B"), "localised text");
    }

    private static void SpeechParsing()
    {
        var members = new List<Membership>
        {
            new() { UserId = "2", DisplayName = "Mario", Status = MembershipStatus.Active },
            new() { UserId = "3", DisplayName = "Lucia", Status = MembershipStatus.Active }
        };
        var now = new DateTime(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

        var italian = SpeechTaskParser.Parse("Compra il latte, assegnalo a tutti", members, now);
        Assert(italian.Title.Contains("latte", StringComparison.OrdinalIgnoreCase), italian.Title);
        Assert(italian.AssignToAll, "assign to all");

        var english = SpeechTaskParser.Parse("Buy milk tomorrow, urgent", members, now);
        Assert(english.DueAt == now.Date.AddDays(1).AddHours(18), "tomorrow");
        Assert(english.Priority == TaskPriority.Urgent, "urgent");

        var named = SpeechTaskParser.Parse("Prepara il report per Mario tra 3 giorni", members, now);
        Assert(named.AssigneeIds.SequenceEqual(new[] { "2" }), "named assignee");
        Assert(named.DueAt == now.Date.AddDays(3).AddHours(18), "in three days");

        var russian = SpeechTaskParser.Parse("Купить молоко, назначить всем", members, now);
        Assert(russian.AssignToAll, "russian assign to all");

        var french = SpeechTaskParser.Parse("Acheter du pain demain", members, now);
        Assert(french.DueAt == now.Date.AddDays(1).AddHours(18), "french tomorrow");
    }

    private static void InviteLinkCheck()
    {
        var team = new Team { Name = "Squadra", OwnerId = "1", Mode = TeamMode.Workflow, Color = "#123456" };
        var code = InviteLink.Create(team, "Andrea", "PUBKEY");
        var parsed = InviteLink.Parse(code);
        Assert(parsed.TeamId == team.TeamId, "team id");
        Assert(parsed.TeamName == "Squadra", "name");
        Assert(parsed.Mode == TeamMode.Workflow, "mode");
        Assert(parsed.OwnerPublicKey == "PUBKEY", "public key");
        Assert(parsed.OwnerName == "Andrea", "owner name");

        var exception = Throws<DomainException>(() => InviteLink.Parse("not-a-link"));
        Assert(exception.Error == DomainError.InvalidInvite, exception.Error.ToString());
    }

    private static void EndToEnd()
    {
        var harness = Harness.Create();
        var clock = harness.Clock;
        var owner = harness.Owner;
        var member = harness.Member;

        var team = owner.CreateTeam("Progetto", TeamMode.Workflow);
        member.JoinTeam(owner.GetInviteLink(team.TeamId));
        WaitUntil(() => owner.Members(team.TeamId).Count == 2, "join");
        WaitUntil(() => member.Members(team.TeamId).Count == 2, "membership snapshot");

        var list = owner.CreateList(team.TeamId, "Sprint");
        WaitUntil(() => member.Lists(team.TeamId).Count == 1, "list");

        var task = owner.CreateTask(team.TeamId, list.ListId, "Rilasciare la versione",
            "Verificare e pubblicare", clock.Now.AddDays(2), TaskPriority.High,
            new[] { member.MeId },
            new[] { new SubtaskDraft("Test", true) },
            new[] { TimeSpan.FromDays(1), TimeSpan.FromHours(3) });
        WaitUntil(() => member.State.Tasks.Count == 1, "task");

        member.AcceptTask(task.TaskId);
        WaitUntil(() => owner.State.Tasks[0].State == TaskState.Accepted, "accepted");
        Assert(owner.Notifications.History(owner.MeId).Any(x => x.Kind == NotificationKind.TaskAccepted), "accepted notification");

        member.StartTask(task.TaskId);
        WaitUntil(() => owner.State.Tasks[0].State == TaskState.InProgress, "in progress");
        member.StartStopwatch(task.TaskId);
        clock.Advance(TimeSpan.FromMinutes(30));
        member.PauseStopwatch(task.TaskId);
        Assert(member.State.Tasks[0].Assignments[0].TimeSpentSeconds >= 1799, "stopwatch accumulated");

        var remote = member.State.Tasks[0];
        member.ToggleSubtask(task.TaskId, remote.Subtasks[0].SubtaskId, true);
        WaitUntil(() => owner.State.Tasks[0].Subtasks[0].Completed, "checklist propagated");
        member.CompleteTask(task.TaskId, "pubblicato");
        WaitUntil(() => owner.State.Tasks[0].State == TaskState.PendingApproval, "pending approval");

        owner.RejectCompletionTask(task.TaskId, "manca il changelog");
        WaitUntil(() => member.State.Tasks[0].State == TaskState.Rejected, "rejected");
        Assert(member.State.Tasks[0].ReworkCount == 1, "rework counter");

        member.ReopenTask(task.TaskId);
        WaitUntil(() => member.State.Tasks[0].State == TaskState.Reopened, "reopened");
        member.CompleteTask(task.TaskId, "changelog aggiunto");
        WaitUntil(() => owner.State.Tasks[0].State == TaskState.PendingApproval, "second approval");

        owner.ApproveTask(task.TaskId);
        WaitUntil(() => member.State.Tasks[0].State == TaskState.Approved, "approved");
        WaitUntil(() => member.Notifications.History(member.MeId).Any(x => x.Kind == NotificationKind.TaskApproved),
            "approved notification");

        owner.GiveThankYou(task.TaskId, member.MeId, 4, "buon lavoro");
        WaitUntil(() => member.State.ThankYouPoints.Count == 1, "points");
        Assert(member.State.Me.ReputationScore == 1, "reputation");

        owner.ArchiveTask(task.TaskId);
        WaitUntil(() => member.State.Tasks[0].State == TaskState.Archived, "archived");
        Assert(TaskStateMachine.IsTerminal(member.State.Tasks[0].State), "terminal");

        var history = owner.State.Tasks[0].History;
        Assert(history.Any(x => x.Action == "CompletionRejected"), "history of the rejection");
    }

    // ------------------------------------------------------------------ harness

    private sealed class FakeClock
    {
        public FakeClock(DateTime now) => Now = now;
        public DateTime Now { get; private set; }
        public DateTime Call() => Now;
        public void Advance(TimeSpan delta) => Now = Now.Add(delta);
    }

    private sealed class Harness
    {
        public Dictionary<string, InMemoryTransport> Network { get; } = new();
        public List<TeamToDoService> Peers { get; } = new();
        public TeamToDoService Owner => Peers[0];
        public TeamToDoService Member => Peers[1];
        public FakeClock Clock { get; private set; }

        public void Pump()
        {
            foreach (var peer in Peers)
                peer.ProcessPending();
        }

        public static Harness Create(int peers = 2)
        {
            var harness = new Harness
            {
                Clock = new FakeClock(new DateTime(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc))
            };
            for (var i = 0; i < peers; i++)
            {
                var id = (i + 1).ToString();
                var transport = new InMemoryTransport(harness.Network, id, "PUB-" + id);
                var service = new TeamToDoService(new MemoryStateStore(), new Localizer(), harness.Clock.Call);
                service.Connect(transport, "User" + id);
                harness.Peers.Add(service);
            }

            _current = harness;
            return harness;
        }
    }

    private static (TeamToDoService Service, Team Team, TaskList List) SingleUserWithTeam()
    {
        var (service, team, _) = SingleUser();
        var list = service.CreateList(team.TeamId, "Lista");
        return (service, team, list);
    }

    private static void DisplayNameRule()
    {
        Assert(DisplayNames.Suggest("andrea") == "Andrea", "proposta dal sistema");
        Assert(DisplayNames.Suggest("  ") == null, "vuoto");
        Assert(DisplayNames.Suggest("1234") == null, "senza lettere");
        Assert(DisplayNames.Suggest("android") == null, "nome generico");
        Assert(DisplayNames.Normalize("  Anna ") == "Anna", "spazi rimossi");
        var error = Throws<DomainException>(() => DisplayNames.Normalize(" "));
        Assert(error.Error == DomainError.DisplayNameRequired, error.Error.ToString());
    }

    private static (TeamToDoService Service, Team Team, TaskList List) SingleUser()
    {
        var network = new Dictionary<string, InMemoryTransport>();
        var clock = new FakeClock(new DateTime(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc));
        var service = new TeamToDoService(new MemoryStateStore(), new Localizer(), clock.Call);
        service.Connect(new InMemoryTransport(network, "1", "PUB-1"), "Solo");
        var team = service.CreateTeam("Solo", TeamMode.Simple);
        return (service, team, null);
    }

    private static Harness ApprovedTask(out TaskItem task, int dueOffsetDays = 1)
    {
        var harness = Harness.Create();
        var team = harness.Owner.CreateTeam("Squadra", TeamMode.Workflow);
        harness.Member.JoinTeam(harness.Owner.GetInviteLink(team.TeamId));
        WaitUntil(() => harness.Owner.Members(team.TeamId).Count == 2, "join");
        var list = harness.Owner.CreateList(team.TeamId, "Backlog");
        WaitUntil(() => harness.Member.Lists(team.TeamId).Count == 1, "list");
        task = harness.Owner.CreateTask(team.TeamId, list.ListId, "Approvato",
            dueAt: harness.Clock.Now.AddDays(dueOffsetDays), assigneeIds: new[] { harness.Member.MeId });
        WaitUntil(() => harness.Member.State.Tasks.Count == 1, "task");
        harness.Member.AcceptTask(task.TaskId);
        WaitUntil(() => harness.Member.State.Tasks[0].State == TaskState.Accepted, "accepted");
        harness.Member.CompleteTask(task.TaskId);
        WaitUntil(() => harness.Owner.State.Tasks[0].State == TaskState.PendingApproval, "pending approval");
        harness.Owner.ApproveTask(task.TaskId);
        task = harness.Owner.State.Tasks[0];
        Assert(task.State == TaskState.Approved, "approved");
        return harness;
    }

    // ------------------------------------------------------------------ assertion helpers

    private static void Run(string name, Action check)
    {
        try
        {
            check();
            _passed++;
            Console.WriteLine("PASS  " + name);
        }
        catch (Exception exception)
        {
            var detail = exception is NullReferenceException
                ? exception.ToString()
                : exception.Message;
            Failures.Add(name + " — " + detail);
            Console.WriteLine("FAIL  " + name + " — " + detail);
        }
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition)
            throw new Exception(message);
    }

    private static T Throws<T>(Action action) where T : Exception
    {
        try
        {
            action();
        }
        catch (T exception)
        {
            return exception;
        }
        catch (Exception exception)
        {
            throw new Exception($"expected {typeof(T).Name}, got {exception.GetType().Name}: {exception.Message}");
        }

        throw new Exception($"expected {typeof(T).Name}, nothing was thrown");
    }

    private static void WaitUntil(Func<bool> condition, string description, int timeoutMilliseconds = 4000)
    {
        var watch = Stopwatch.StartNew();
        while (watch.ElapsedMilliseconds < timeoutMilliseconds)
        {
            _current?.Pump();
            if (condition())
                return;
            Thread.Sleep(10);
        }

        throw new Exception("timeout waiting for " + description);
    }

    private static Harness _current;
}
