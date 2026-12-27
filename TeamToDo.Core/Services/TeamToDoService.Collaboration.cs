using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;
using TeamToDo.Core.Protocol;

namespace TeamToDo.Core.Services;

public sealed partial class TeamToDoService
{
    /// <summary>Adds a comment to a task, with mentions (specification §4.8, §8.2).</summary>
    public Comment AddComment(string taskId, string body, IEnumerable<string> mentions = null)
    {
        var task = FindTask(taskId) ?? throw new DomainException(DomainError.NotFound);
        TaskRules.EnsureNotTerminal(task);
        PermissionMatrix.Ensure(TeamAction.Comment, ActorFor(task));
        if (string.IsNullOrWhiteSpace(body))
            throw new DomainException(DomainError.TitleRequired);

        var comment = new Comment
        {
            TaskId = task.TaskId,
            AuthorId = MeId,
            AuthorName = State.Me?.DisplayName,
            Body = body.Trim(),
            Mentions = (mentions ?? Array.Empty<string>()).Distinct().ToList(),
            CreatedUtc = _clock()
        };
        task.Comments.Insert(0, comment);
        task.UpdatedUtc = _clock();
        Audit(task, "CommentAdded", null, comment.Body);

        var participants = Assignees(task).Concat(RequesterAndOwner(task)).Distinct().ToList();
        Send(task.TeamId, Audience(task), Command.CommentAdd, comment);
        Notify(task.TeamId, participants.Where(x => x != MeId), NotificationKind.NewComment,
            NotificationEntityType.Comment, comment.CommentId, L.NewComment, task.Title);

        foreach (var mention in comment.Mentions.Where(x => x != MeId))
            Notify(task.TeamId, new[] { mention }, NotificationKind.MentionInComment,
                NotificationEntityType.Mention, comment.CommentId, L.MentionInComment, task.Title);

        Persist();
        return comment;
    }

    /// <summary>Adds an attachment to a task (specification §4.9).</summary>
    public Attachment AddAttachment(string taskId, string fileName, string fileType, byte[] content)
    {
        var task = FindTask(taskId) ?? throw new DomainException(DomainError.NotFound);
        TaskRules.EnsureNotTerminal(task);
        PermissionMatrix.Ensure(TeamAction.AttachFile, ActorFor(task));

        var attachment = new Attachment
        {
            TaskId = task.TaskId,
            UploadedBy = MeId,
            FileName = fileName,
            FileType = fileType,
            ContentBase64 = content == null ? null : Convert.ToBase64String(content),
            CreatedUtc = _clock()
        };
        task.Attachments.Add(attachment);
        task.UpdatedUtc = _clock();
        Audit(task, "AttachmentAdded", null, fileName);
        Send(task.TeamId, Audience(task), Command.AttachmentAdd, attachment);
        Persist();
        return attachment;
    }

    /// <summary>Adds a voice note to a task or to a comment (specification §4.10).</summary>
    public VoiceNote AddVoiceNote(string taskId, byte[] audio, int durationSeconds, string commentId = null,
        string transcription = null)
    {
        var task = FindTask(taskId) ?? throw new DomainException(DomainError.NotFound);
        TaskRules.EnsureNotTerminal(task);
        PermissionMatrix.Ensure(TeamAction.RecordVoiceNote, ActorFor(task));

        var note = new VoiceNote
        {
            TaskId = task.TaskId,
            CommentId = commentId,
            AuthorId = MeId,
            AudioBase64 = audio == null ? null : Convert.ToBase64String(audio),
            DurationSeconds = durationSeconds,
            Transcription = transcription,
            CreatedUtc = _clock()
        };
        TaskRules.ValidateVoiceNote(note, State.Settings.VoiceNoteMaxSeconds);

        task.VoiceNotes.Add(note);
        task.UpdatedUtc = _clock();
        Audit(task, "VoiceNoteAdded", null, durationSeconds.ToString());
        Send(task.TeamId, Audience(task), Command.VoiceNoteAdd, note);
        Persist();
        return note;
    }

    /// <summary>Copies the content of an attachment.</summary>
    public byte[] AttachmentContent(string taskId, string attachmentId)
    {
        var task = FindTask(taskId);
        var attachment = task?.Attachments.FirstOrDefault(x => x.AttachmentId == attachmentId);
        return attachment?.ContentBase64 == null ? Array.Empty<byte>() : Convert.FromBase64String(attachment.ContentBase64);
    }

    /// <summary>Copies the audio of a voice note.</summary>
    public byte[] VoiceNoteContent(string taskId, string voiceNoteId)
    {
        var task = FindTask(taskId);
        var note = task?.VoiceNotes.FirstOrDefault(x => x.VoiceNoteId == voiceNoteId);
        return note?.AudioBase64 == null ? Array.Empty<byte>() : Convert.FromBase64String(note.AudioBase64);
    }

    // ---------------------------------------------------------------- incoming

    private void ApplyComment(Comment comment, ProtocolEnvelope envelope)
    {
        if (comment == null)
            return;
        var task = FindTask(comment.TaskId);
        if (task == null)
        {
            HoldOrphan(comment.TaskId, Command.CommentAdd, envelope);
            return;
        }
        if (envelope != null)
            EnsureSender(task.TeamId, envelope.SenderId);
        if (task.Comments.Any(x => x.CommentId == comment.CommentId))
            return;
        task.Comments.Insert(0, comment);
        task.UpdatedUtc = _clock();
    }

    private void ApplyAttachment(Attachment attachment, ProtocolEnvelope envelope)
    {
        if (attachment == null)
            return;
        var task = FindTask(attachment.TaskId);
        if (task == null)
        {
            HoldOrphan(attachment.TaskId, Command.AttachmentAdd, envelope);
            return;
        }
        if (task.Attachments.Any(x => x.AttachmentId == attachment.AttachmentId))
            return;
        if (envelope != null)
            EnsureSender(task.TeamId, envelope.SenderId);
        task.Attachments.Add(attachment);
        task.UpdatedUtc = _clock();
    }

    private void ApplyVoiceNote(VoiceNote note, ProtocolEnvelope envelope)
    {
        if (note == null)
            return;
        var task = FindTask(note.TaskId);
        if (task == null)
        {
            HoldOrphan(note.TaskId, Command.VoiceNoteAdd, envelope);
            return;
        }
        if (task.VoiceNotes.Any(x => x.VoiceNoteId == note.VoiceNoteId))
            return;
        if (envelope != null)
            EnsureSender(task.TeamId, envelope.SenderId);
        task.VoiceNotes.Add(note);
        task.UpdatedUtc = _clock();
    }

    private void ApplySubtask(Subtask subtask, ProtocolEnvelope envelope)
    {
        if (subtask == null)
            return;
        var task = FindTask(subtask.TaskId);
        if (task == null)
        {
            HoldOrphan(subtask.TaskId, Command.SubtaskUpsert, envelope);
            return;
        }
        if (envelope != null)
            EnsureSender(task.TeamId, envelope.SenderId);
        var existing = task.Subtasks.FirstOrDefault(x => x.SubtaskId == subtask.SubtaskId);
        if (existing == null)
        {
            task.Subtasks.Add(subtask);
            return;
        }

        existing.Title = subtask.Title;
        existing.Completed = subtask.Completed;
        existing.Required = subtask.Required;
        existing.AssignedTo = subtask.AssignedTo;
        existing.OrderIndex = subtask.OrderIndex;
    }

    private void ApplyStopwatch(StopwatchPayload payload, ProtocolEnvelope envelope)
    {
        if (payload == null)
            return;
        var task = FindTask(payload.TaskId);
        if (task == null)
        {
            HoldOrphan(payload.TaskId, Command.StopwatchUpdate, envelope);
            return;
        }
        var assignment = task.Assignments.FirstOrDefault(x => x.AssignmentId == payload.AssignmentId);
        if (assignment == null)
            return;
        if (envelope != null)
            EnsureSender(task.TeamId, envelope.SenderId);

        switch (payload.Operation)
        {
            case StopwatchPayload.StopwatchOperation.Start:
                assignment.StopwatchRunning = true;
                assignment.StopwatchStartedUtc = payload.Utc;
                break;
            case StopwatchPayload.StopwatchOperation.Pause:
                if (assignment.StopwatchStartedUtc != null)
                    assignment.StopwatchAccumulatedSeconds +=
                        (int)Math.Max(0, (payload.Utc - assignment.StopwatchStartedUtc.Value).TotalSeconds);
                assignment.StopwatchRunning = false;
                assignment.StopwatchStartedUtc = null;
                assignment.TimeSpentSeconds = assignment.StopwatchAccumulatedSeconds;
                break;
            case StopwatchPayload.StopwatchOperation.Resume:
                assignment.StopwatchRunning = true;
                assignment.StopwatchStartedUtc = payload.Utc;
                break;
        }
    }

    private void ApplyReminders(TaskItem task, ProtocolEnvelope envelope)
    {
        if (task == null)
            return;
        var existing = FindTask(task.TaskId);
        if (existing == null)
            return;
        if (envelope != null)
        {
            var sender = EnsureSender(existing.TeamId, envelope.SenderId);
            if (existing.CreatedBy != envelope.SenderId && sender.Role is not (TeamRole.Owner or TeamRole.Admin))
                throw new DomainException(DomainError.Forbidden);
        }

        existing.Reminders = task.Reminders ?? new List<Reminder>();
    }
}
