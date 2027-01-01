namespace TeamToDo.App.Pages;

using Microsoft.Maui.Storage;
using TeamToDo.App.Services;
using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;
using TeamToDo.Core.Services;

/// <summary>Detail of a task with every action allowed by the state machine and by the permissions.</summary>
public sealed class TaskPage : PageBase
{
    private readonly string _taskId;
    private string _comment;

    public TaskPage(string taskId)
    {
        _taskId = taskId;
        Title = T.Get(L.Title);
    }

    protected override View BuildContent()
    {
        var task = App.Service.Task(_taskId);
        if (task == null)
            return Scroll(Ui.Label(T.Get(L.ErrorNotFound), 14, false, Ui.Danger));
        Title = task.Title;

        var team = App.Service.TeamOf(task);
        if (team != null)
            BackgroundColor = Ui.TeamColor(team.Color);
        var list = App.Service.ListOf(task);
        var membership = App.Service.Members(task.TeamId).FirstOrDefault(x => x.UserId == App.Service.MeId);
        var isAdmin = membership?.Role is TeamRole.Owner or TeamRole.Admin;
        var isRequester = task.CreatedBy == App.Service.MeId;
        var mine = task.Assignments.FirstOrDefault(x => x.UserId == App.Service.MeId &&
                                                        x.State != AssignmentState.Rejected);
        var isAssignee = mine != null;
        var summary = App.Service.SummaryOf(task);

        var header = new VerticalStackLayout
        {
            Spacing = 6,
            Children = { Widgets.StateChip(T, task.State) }
        };

        var info = new VerticalStackLayout { Spacing = 3 };
        info.Children.Add(Ui.Caption(T.Get(L.Teams) + ": " + (team?.Name ?? "—")));
        info.Children.Add(Ui.Caption(T.Get(L.Lists) + ": " + (list?.Name ?? "—")));
        info.Children.Add(Ui.Caption(T.Get(L.Created) + ": " + Ui.Short(task.CreatedUtc)));
        info.Children.Add(Ui.Caption(T.Get(L.DueDate) + ": " + Ui.Short(task.DueAt)));
        if (task.StartAt != null)
            info.Children.Add(Ui.Caption(T.Get(L.StartDate) + ": " + Ui.Short(task.StartAt)));
        if (task.EstimatedMinutes != null)
            info.Children.Add(Ui.Caption(T.Get(L.EstimatedMinutes) + ": " + task.EstimatedMinutes));
        if (task.Recurrence != Recurrence.None)
            info.Children.Add(Ui.Caption(T.Get(L.Recurrence) + ": " + RecurrenceName(task.Recurrence) +
                                         (task.RecurrenceInterval > 1 ? " ×" + task.RecurrenceInterval : string.Empty)));
        var project = App.Service.Project(list?.ProjectId);
        if (project != null)
            info.Children.Add(Ui.Caption(T.Get(L.Project) + ": " + project.Name));
        info.Children.Add(Ui.Caption(T.Get(L.Priority) + ": " + PriorityName(task.Priority)));
        info.Children.Add(Ui.Caption(T.Get(L.CompletedCount, summary.Completed, summary.Total)));
        if (!string.IsNullOrWhiteSpace(task.Description))
            info.Children.Add(Ui.Label(task.Description, 14));
        if (task.ContactNames.Count > 0)
            info.Children.Add(Ui.Caption(T.Get(L.ContactNames) + ": " + string.Join(", ", task.ContactNames)));
        foreach (var assignment in task.Assignments)
            info.Children.Add(Ui.Caption((assignment.DisplayName ?? assignment.UserId) + " · " + AssignmentMark(assignment)));
        if (task.ReworkCount >= 3)
            info.Children.Add(Ui.Label(T.Get(L.EscalationWarning, task.ReworkCount), 13, true, Ui.Danger));

        var actions = new VerticalStackLayout { Spacing = 8 };

        if (mine?.State == AssignmentState.PendingAcceptance)
        {
            actions.Children.Add(Ui.Button(T.Get(L.Accept), () => Do(() => App.Service.AcceptTask(_taskId))));
            actions.Children.Add(Ui.Button(T.Get(L.Reject), () => _ = RejectAsync(), false));
        }

        if (isAssignee && task.State is TaskState.Accepted or TaskState.Reopened or TaskState.InProgress)
            actions.Children.Add(Ui.Button(T.Get(L.StartWork), () => Do(() => App.Service.StartTask(_taskId)), false));

        if (isAssignee && task.State is TaskState.Accepted or TaskState.InProgress or TaskState.Overdue or TaskState.Reopened)
        {
            var complete = Ui.Button(T.Get(L.Complete), () => _ = CompleteAsync());
            complete.IsEnabled = App.Service.CanComplete(task);
            actions.Children.Add(complete);
            if (!complete.IsEnabled)
                actions.Children.Add(Ui.Caption(T.Get(L.RequiredSubtasksOpen)));
        }

        if (isAssignee && task.State == TaskState.Rejected)
            actions.Children.Add(Ui.Button(T.Get(L.Reopen), () => Do(() => App.Service.ReopenTask(_taskId)), false));

        if ((isRequester || isAdmin) && task.State is TaskState.CompletedByAssignees or TaskState.PendingApproval)
        {
            actions.Children.Add(Ui.Button(T.Get(L.Approve), () => Do(() => App.Service.ApproveTask(_taskId))));
            actions.Children.Add(Ui.Button(T.Get(L.RejectCompletion), () => _ = RejectCompletionAsync(), false));
        }

        if (isRequester && task.State == TaskState.Approved && !AlreadyScored(task))
            actions.Children.Add(Ui.Button(T.Get(L.GivePoints), () => _ = ThankYouAsync(task), false));

        if (task.DueAt != null)
            actions.Children.Add(Ui.Button(T.Get(L.AddToCalendar), () => _ = ExportToCalendarAsync(task), false));

        if ((isAssignee || isRequester || isAdmin) && task.State is not (TaskState.Approved or TaskState.Archived or TaskState.Cancelled))
            actions.Children.Add(Ui.Button(T.Get(L.Transfer), () => _ = TransferAsync(task), false));

        if ((isRequester || isAdmin) && !task.IsTerminal && task.State != TaskState.Approved)
            actions.Children.Add(Ui.Button(T.Get(L.CancelTask),
                () => _ = ConfirmDoAsync(T.Get(L.CancelTask) + "?", () => App.Service.CancelTask(_taskId)), false));

        if ((isRequester || isAdmin) && task.State == TaskState.Approved)
            actions.Children.Add(Ui.Button(T.Get(L.ArchiveTask),
                () => _ = ConfirmDoAsync(T.Get(L.ArchiveTask) + "?", () => App.Service.ArchiveTask(_taskId)), false));

        if (isAssignee)
            actions.Children.Add(StopwatchCard(task, mine));

        var subtasks = new VerticalStackLayout { Spacing = 4 };
        foreach (var subtask in task.Subtasks.OrderBy(x => x.OrderIndex))
        {
            var subtaskId = subtask.SubtaskId;
            var check = new CheckBox { IsChecked = subtask.Completed, Color = Ui.Primary };
            check.CheckedChanged += (_, e) =>
            {
                try
                {
                    App.Service.ToggleSubtask(_taskId, subtaskId, e.Value);
                }
                catch (Exception exception)
                {
                    _ = Alert(exception.Message);
                }
            };
            var row = new Grid
            {
                ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) }
            };
            row.Add(check, 0, 0);
            row.Add(Ui.Label((subtask.Required ? "★ " : string.Empty) + subtask.Title, 14), 1, 0);
            subtasks.Children.Add(row);
        }

        var subtasksCard = Ui.Card(
            Ui.Label(T.Get(L.Checklist), 17, true),
            subtasks,
            Ui.Button(T.Get(L.AddSubtask), () => _ = AddSubtaskAsync(), false));

        var comments = new VerticalStackLayout { Spacing = 6 };
        foreach (var comment in task.Comments.Take(20))
        {
            comments.Children.Add(new VerticalStackLayout
            {
                Spacing = 1,
                Children =
                {
                    Ui.Label(comment.Body, 14),
                    Ui.Caption((comment.AuthorName ?? comment.AuthorId) + " · " + Ui.Short(comment.CreatedUtc))
                }
            });
        }

        var commentEntry = Ui.Entry(T.Get(L.AddComment), _comment);
        commentEntry.TextChanged += (_, e) => _comment = e.NewTextValue;
        var commentsCard = Ui.Card(
            Ui.Label(T.Get(L.Comments), 17, true),
            comments,
            commentEntry,
            Ui.Button(T.Get(L.Send), () => Do(() =>
            {
                var body = _comment;
                _comment = null;
                var mentions = App.Service.Members(task.TeamId)
                    .Where(m => m.Status == MembershipStatus.Active && !string.IsNullOrEmpty(m.DisplayName) &&
                                body != null && body.Contains("@" + m.DisplayName, StringComparison.OrdinalIgnoreCase))
                    .Select(m => m.UserId).ToList();
                App.Service.AddComment(_taskId, body, mentions);
                Rebuild();
            }), false));

        var attachments = new VerticalStackLayout { Spacing = 4 };
        foreach (var attachment in task.Attachments)
        {
            var attachmentId = attachment.AttachmentId;
            attachments.Children.Add(Ui.Button("📎 " + attachment.FileName,
                () => _ = OpenAttachmentAsync(attachmentId), false));
        }

        var attachmentsCard = Ui.Card(
            Ui.Label(T.Get(L.Attachments), 17, true),
            attachments,
            Ui.Button(T.Get(L.AddAttachment), () => _ = AddAttachmentAsync(), false));

        var voices = new VerticalStackLayout { Spacing = 4 };
        foreach (var note in task.VoiceNotes)
        {
            var noteId = note.VoiceNoteId;
            voices.Children.Add(Ui.Button("🎙 " + note.DurationSeconds + "s " + (note.Transcription ?? string.Empty),
                () => _ = PlayVoiceAsync(noteId), false));
        }

        var voicesCard = Ui.Card(
            Ui.Label(T.Get(L.VoiceNote), 17, true),
            voices,
            Ui.Button(T.Get(L.RecordVoiceNote), () => _ = AddVoiceAsync(), false));

        var reminders = new VerticalStackLayout { Spacing = 2 };
        foreach (var reminder in task.Reminders)
            reminders.Children.Add(Ui.Caption(T.Get(L.ReminderBefore) + " " + OffsetText(reminder.OffsetBeforeDue) +
                                              " · " + T.Get(reminder.Sent ? L.ReminderSent : L.ReminderPending)));

        var remindersCard = Ui.Card(
            Ui.Label(T.Get(L.Reminders), 17, true),
            reminders,
            Ui.Row(
                Ui.Button("1 " + T.Get(L.Day), () => AddReminder(TimeSpan.FromDays(1)), false),
                Ui.Button("3 " + T.Get(L.Hours), () => AddReminder(TimeSpan.FromHours(3)), false)));

        View dueCard = null;
        var canChangeDue = team?.Mode == TeamMode.Workflow
            ? isRequester || isAdmin
            : isRequester || isAdmin || isAssignee && (team?.Policy?.AssigneeCanChangeDueDateSimple ?? true);
        if (canChangeDue)
        {
            var date = new DatePicker { Date = task.DueAt?.ToLocalTime().Date ?? DateTime.Today.AddDays(1) };
            var time = new TimePicker { Time = task.DueAt?.ToLocalTime().TimeOfDay ?? new TimeSpan(18, 0, 0) };
            dueCard = Ui.Card(
                Ui.Label(T.Get(L.DueDate), 17, true),
                team?.Mode == TeamMode.Workflow ? Ui.Caption(T.Get(L.OnlyPostpone)) : new BoxView { HeightRequest = 0 },
                date, time,
                Ui.Button(T.Get(L.Save), () => Do(() =>
                {
                    App.Service.ChangeDueDate(_taskId,
                        (date.Date ?? DateTime.Today).Add(time.Time ?? new TimeSpan(18, 0, 0)).ToUniversalTime());
                    Rebuild();
                }), false));
        }

        var history = new VerticalStackLayout { Spacing = 2 };
        foreach (var entry in task.History.Take(10))
            history.Children.Add(Ui.Caption(Ui.Short(entry.Utc) + " · " + HistoryText.Describe(T, entry)));
        var historyCard = Ui.Card(Ui.Label(T.Get(L.History), 17, true), history);

        var parts = new List<View> { header, Ui.Card(info), actions };
        if (actions.Children.Count == 0)
            parts.Add(Ui.Caption(T.Get(L.Status) + ": " + T.State(task.State)));
        parts.Add(subtasksCard);
        parts.Add(commentsCard);
        parts.Add(attachmentsCard);
        parts.Add(voicesCard);
        if (isRequester || isAdmin)
            parts.Add(remindersCard);
        if (dueCard != null)
            parts.Add(dueCard);
        parts.Add(historyCard);
        return Scroll(parts.ToArray());
    }

    private View StopwatchCard(TaskItem task, TaskAssignment assignment)
    {
        var elapsed = assignment.StopwatchAccumulatedSeconds;
        if (assignment.StopwatchRunning && assignment.StopwatchStartedUtc != null)
            elapsed += (int)Math.Max(0, (DateTime.UtcNow - assignment.StopwatchStartedUtc.Value).TotalSeconds);

        return Ui.Card(
            Ui.Label(T.Get(L.Stopwatch) + ": " + TimeSpan.FromSeconds(elapsed).ToString(@"hh\:mm\:ss"), 15, true),
            Ui.Row(
                Ui.Button(T.Get(L.Start), () => Do(() => App.Service.StartStopwatch(_taskId)), false),
                Ui.Button(T.Get(L.Pause), () => Do(() => App.Service.PauseStopwatch(_taskId)), false)));
    }

    private async Task ConfirmDoAsync(string question, Action action)
    {
        if (!await Confirm(question))
            return;
        Do(action);
    }

    private string OffsetText(TimeSpan offset)
    {
        if (offset.TotalDays >= 1)
        {
            var days = (int)offset.TotalDays;
            return days + " " + T.Get(days == 1 ? L.Day : L.Days);
        }

        var hours = (int)offset.TotalHours;
        return hours + " " + T.Get(hours == 1 ? L.Hour : L.Hours);
    }

    private void Do(Action action)
    {
        try
        {
            action();
            Rebuild();
        }
        catch (DomainException exception)
        {
            _ = Alert(T.GetError(exception));
        }
        catch (Exception exception)
        {
            _ = Alert(exception.Message);
        }
    }

    private async Task CompleteAsync()
    {
        var note = await Prompt(T.Get(L.Complete), T.Get(L.CompletionNote), T.Get(L.Complete), T.Get(L.Cancel));
        if (note == null)
            return;
        Do(() => App.Service.CompleteTask(_taskId, note));
    }

    private async Task RejectAsync()
    {
        var reason = await Prompt(T.Get(L.Reject), T.Get(L.RejectReason), T.Get(L.Reject), T.Get(L.Cancel));
        if (reason == null)
            return;
        Do(() => App.Service.RejectTask(_taskId, reason));
    }

    private async Task RejectCompletionAsync()
    {
        var reason = await Prompt(T.Get(L.RejectCompletion), T.Get(L.RejectReason), T.Get(L.Reject), T.Get(L.Cancel));
        if (reason == null)
            return;
        Do(() => App.Service.RejectCompletionTask(_taskId, reason));
    }

    private async Task TransferAsync(TaskItem task)
    {
        var members = App.Service.Members(task.TeamId)
            .Where(x => x.Status == MembershipStatus.Active && x.UserId != App.Service.MeId &&
                        task.Assignments.All(a => a.UserId != x.UserId || a.State == AssignmentState.Rejected))
            .ToList();
        if (members.Count == 0)
        {
            await Alert(T.Get(L.NoMembersToTransfer));
            return;
        }

        var choice = await Choose(T.Get(L.TransferTo), T.Get(L.Cancel), null,
            members.Select(x => x.DisplayName ?? x.UserId).ToArray());
        var target = members.FirstOrDefault(x => (x.DisplayName ?? x.UserId) == choice);
        if (target == null)
            return;
        Do(() => App.Service.TransferTask(_taskId, target.UserId));
    }

    private async Task ThankYouAsync(TaskItem task)
    {
        var completed = task.Assignments.Where(x => x.State == AssignmentState.Completed).ToList();
        if (completed.Count == 0)
        {
            await Alert(T.Get(L.NoCompletedAssignee));
            return;
        }

        var target = completed[0];
        if (completed.Count > 1)
        {
            var choice = await Choose(T.Get(L.Assignees), T.Get(L.Cancel), null,
                completed.Select(x => x.DisplayName ?? x.UserId).ToArray());
            target = completed.FirstOrDefault(x => (x.DisplayName ?? x.UserId) == choice);
            if (target == null)
                return;
        }

        var scores = ThankYouRules.AvailableScores(task);
        var scoreChoice = await Choose(T.Get(L.GivePoints), T.Get(L.Cancel), null,
            scores.Select(x => x.ToString()).ToArray());
        if (!int.TryParse(scoreChoice, out var score))
            return;
        var comment = await Prompt(T.Get(L.ThankYou), T.Get(L.Message), T.Get(L.Send), T.Get(L.Cancel));
        Do(() => App.Service.GiveThankYou(_taskId, target.UserId, score, comment));
    }

    private async Task AddSubtaskAsync()
    {
        var title = await Prompt(T.Get(L.AddSubtask), T.Get(L.Title), T.Get(L.Create), T.Get(L.Cancel));
        if (string.IsNullOrWhiteSpace(title))
            return;
        var required = await Ask(T.Get(L.AddSubtask), T.Get(L.Required) + "?");
        Do(() => App.Service.AddSubtask(_taskId, title, required));
    }

    private void AddReminder(TimeSpan offset)
    {
        var task = App.Service.Task(_taskId);
        if (task == null)
            return;
        var reminders = task.Reminders.Select(x => new Reminder
        {
            OffsetBeforeDue = x.OffsetBeforeDue,
            Channel = x.Channel
        }).ToList();
        reminders.Add(new Reminder { OffsetBeforeDue = offset, Channel = NotificationChannel.Email });
        Do(() => App.Service.SetReminders(_taskId, reminders));
    }

    private async Task AddAttachmentAsync()
    {
        try
        {
            var file = await FilePicker.Default.PickAsync();
            if (file == null)
                return;
            await using var stream = await file.OpenReadAsync();
            using var memory = new MemoryStream();
            await stream.CopyToAsync(memory);
            Do(() => App.Service.AddAttachment(_taskId, file.FileName, file.ContentType, memory.ToArray()));
        }
        catch (Exception exception)
        {
            await Alert(exception.Message);
        }
    }

    private async Task AddVoiceAsync()
    {
        try
        {
            var file = await FilePicker.Default.PickAsync();
            if (file == null)
                return;
            await using var stream = await file.OpenReadAsync();
            using var memory = new MemoryStream();
            await stream.CopyToAsync(memory);
            var duration = await Prompt(T.Get(L.VoiceNote), T.Get(L.VoiceNote) + " (s)", T.Get(L.Save), T.Get(L.Cancel),
                keyboard: Keyboard.Numeric);
            if (!int.TryParse(duration, out var seconds))
                seconds = 0;
            var transcription = await Prompt(T.Get(L.VoiceNote), T.Get(L.Description), T.Get(L.Save), T.Get(L.Cancel));
            Do(() => App.Service.AddVoiceNote(_taskId, memory.ToArray(), seconds, null, transcription));
        }
        catch (Exception exception)
        {
            await Alert(exception.Message);
        }
    }

    private async Task OpenAttachmentAsync(string attachmentId)
    {
        var content = App.Service.AttachmentContent(_taskId, attachmentId);
        if (content.Length == 0)
            return;
        var task = App.Service.Task(_taskId);
        var attachment = task.Attachments.First(x => x.AttachmentId == attachmentId);
        await OpenAsync(attachment.FileName, content);
    }

    private async Task PlayVoiceAsync(string voiceNoteId)
    {
        var content = App.Service.VoiceNoteContent(_taskId, voiceNoteId);
        if (content.Length == 0)
            return;
        await OpenAsync("voice-note-" + voiceNoteId + ".m4a", content);
    }

    private static async Task OpenAsync(string fileName, byte[] content)
    {
        var path = Path.Combine(FileSystem.CacheDirectory, fileName);
        await File.WriteAllBytesAsync(path, content);
        await Launcher.Default.OpenAsync(new OpenFileRequest(fileName, new ReadOnlyFile(path)));
    }

    private async Task ExportToCalendarAsync(TaskItem task)
    {
        try
        {
            var ics = CalendarExport.BuildIcs(task);
            var path = Path.Combine(FileSystem.CacheDirectory, CalendarExport.FileName(task.Title));
            await File.WriteAllTextAsync(path, ics, System.Text.Encoding.UTF8);
            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = task.Title,
                File = new ShareFile(path)
            });
        }
        catch (Exception exception)
        {
            await Alert(exception.Message);
        }
    }

    private bool AlreadyScored(TaskItem task) =>
        App.Service.State.ThankYouPoints.Any(x => x.TaskId == task.TaskId);

    private static string AssignmentMark(TaskAssignment assignment)
    {
        var state = assignment.State switch
        {
            AssignmentState.Completed => "✓",
            AssignmentState.InProgress => "▶",
            AssignmentState.Rejected => "✗",
            AssignmentState.Reopened => "↻",
            AssignmentState.Accepted => "•",
            _ => "…"
        };
        return assignment.ApprovalStatus switch
        {
            ApprovalStatus.Approved => state + " ✓",
            ApprovalStatus.Rejected => state + " ✗",
            ApprovalStatus.Pending => state + " …",
            _ => state
        };
    }

    private string PriorityName(TaskPriority priority) => priority switch
    {
        TaskPriority.Low => T.Get(L.Low),
        TaskPriority.High => T.Get(L.High),
        TaskPriority.Urgent => T.Get(L.Urgent),
        _ => T.Get(L.Medium)
    };

    private string RecurrenceName(Recurrence recurrence) => recurrence switch
    {
        Recurrence.Daily => T.Get(L.Daily),
        Recurrence.Weekly => T.Get(L.Weekly),
        _ => T.Get(L.Monthly)
    };
}
