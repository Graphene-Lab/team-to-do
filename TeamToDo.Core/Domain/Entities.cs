namespace TeamToDo.Core.Domain;

/// <summary>Creates the string identifiers used by every entity.</summary>
public static class Ids
{
    /// <summary>Returns a new unique identifier.</summary>
    public static string New() => Guid.NewGuid().ToString("n");
}

/// <summary>Configuration of the notification channels for a user (specification §4.1, §8.4).</summary>
public sealed class NotificationPreferences
{
    public bool PushEnabled { get; set; } = true;
    public bool EmailEnabled { get; set; } = true;
    public bool InAppEnabled { get; set; } = true;
    public EmailCadence EmailCadence { get; set; } = EmailCadence.EveryHour;
}

/// <summary>A user of the application (specification §4.1).</summary>
public sealed class UserProfile
{
    public string UserId { get; set; }
    public string DisplayName { get; set; }
    public string Email { get; set; }
    public string PublicKey { get; set; }
    public string AvatarUrl { get; set; }
    public NotificationPreferences NotificationPreferences { get; set; } = new();
    public double ReputationScore { get; set; }
    public Language Locale { get; set; } = Language.En;
    public string Timezone { get; set; } = "UTC";
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>A team (specification §4.2).</summary>
public sealed class Team
{
    public string TeamId { get; set; } = Ids.New();
    public string Name { get; set; }
    public string OwnerId { get; set; }
    public TeamMode Mode { get; set; } = TeamMode.Simple;
    public string InviteLink { get; set; }
    public bool InviteEmailEnabled { get; set; } = true;
    public string Color { get; set; } = TeamColors.Default;
    /// <summary>Team switches that make some permissions configurable (specification §5).</summary>
    public TeamPolicy Policy { get; set; } = new();
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>Membership of a user in a team (specification §4.3).</summary>
public sealed class Membership
{
    public string MembershipId { get; set; } = Ids.New();
    public string TeamId { get; set; }
    public string UserId { get; set; }
    public string PublicKey { get; set; }
    public string DisplayName { get; set; }
    public TeamRole Role { get; set; } = TeamRole.Member;
    public MembershipStatus Status { get; set; } = MembershipStatus.Invited;
    public DateTime? JoinedUtc { get; set; }
}

/// <summary>
/// A direct invitation to a contact already in the address book: the owner added the contact to the
/// team without an invite link, and the invitation is kept until the contact's app acknowledges it
/// (the router does not keep packets for a device that is off, so it is sent again until then).
/// </summary>
public sealed class TeamInvite
{
    public string TeamId { get; set; }
    public string UserId { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime? LastSentUtc { get; set; }
    public int Attempts { get; set; }
    /// <summary>Identifier of the last invitation envelope sent: the contact's acknowledgment answers it.</summary>
    public string LastMessageId { get; set; }
}

/// <summary>
/// A contact card waiting to be delivered to a new contact: the router does not keep packets for a
/// device that is off, so the card is sent again (same fast/slow schedule and limits as a pending
/// invitation) until the contact's app acknowledges it or answers with its own card. The card
/// exchange itself stops at the recipient's dedup: a card already known is never answered.
/// </summary>
public sealed class PendingContactCard
{
    public string UserId { get; set; }
    public string PublicKey { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime? LastSentUtc { get; set; }
    public int Attempts { get; set; }
    /// <summary>Identifier of the last card envelope sent: the recipient's acknowledgment answers it.</summary>
    public string LastMessageId { get; set; }
}

/// <summary>A list of tasks inside a team (specification §4.4).</summary>
public sealed class TaskList
{
    public string ListId { get; set; } = Ids.New();
    public string TeamId { get; set; }
    public string ProjectId { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public string CreatedBy { get; set; }
    public bool Archived { get; set; }
    public int OrderIndex { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>A task (specification §4.5).</summary>
public sealed class TaskItem
{
    public string TaskId { get; set; } = Ids.New();
    public string TeamId { get; set; }
    public string ListId { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
    /// <summary>Reference contacts (full names, e.g. "Mario Rossi") the task is about. The
    /// PhoneMissionTool mirror copies them into the agent task's contacts: the agent's address
    /// book turns them into caller ids, so the task reaches the deterministic phone context (and
    /// the agent's chats) without anyone searching for it. Team To Do itself keeps its own address
    /// book (privacy first): these are just names, no phone numbers or other contact data.</summary>
    public List<string> ContactNames { get; set; } = new();
    public string CreatedBy { get; set; }
    public DateTime? DueAt { get; set; }
    public DateTime? StartAt { get; set; }
    public int? EstimatedMinutes { get; set; }
    public Recurrence Recurrence { get; set; } = Recurrence.None;
    public int RecurrenceInterval { get; set; } = 1;
    public DateTime? RecurrenceUntil { get; set; }
    /// <summary>Occurrence generated when this task was completed, so the series is spawned once.</summary>
    public string NextTaskId { get; set; }
    public DateTime? StartVisibilityAt { get; set; }
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public TaskState State { get; set; } = TaskState.Created;
    public bool AcceptanceRequired { get; set; }
    public bool ApprovalRequired { get; set; }
    public int ReworkCount { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedUtc { get; set; }
    public DateTime? ApprovedUtc { get; set; }
    public DateTime? ArchivedUtc { get; set; }
    public List<TaskAssignment> Assignments { get; set; } = new();
    public List<Subtask> Subtasks { get; set; } = new();
    public List<Comment> Comments { get; set; } = new();
    public List<Attachment> Attachments { get; set; } = new();
    public List<VoiceNote> VoiceNotes { get; set; } = new();
    public List<Reminder> Reminders { get; set; } = new();
    public List<TaskHistoryEntry> History { get; set; } = new();

    /// <summary>True when the task is in a terminal state and cannot transition any more.</summary>
    public bool IsTerminal => State is TaskState.Archived or TaskState.Cancelled;
}

/// <summary>Assignment of a task to a user (specification §4.6).</summary>
public sealed class TaskAssignment
{
    public string AssignmentId { get; set; } = Ids.New();
    public string TaskId { get; set; }
    public string UserId { get; set; }
    public string PublicKey { get; set; }
    public string DisplayName { get; set; }
    public AssignmentState State { get; set; } = AssignmentState.PendingAcceptance;
    public DateTime? AcceptedUtc { get; set; }
    public DateTime? CompletedUtc { get; set; }
    public DateTime? RejectedUtc { get; set; }
    public string RejectionReason { get; set; }
    public string CompletionNote { get; set; }
    public ApprovalStatus ApprovalStatus { get; set; } = ApprovalStatus.NotRequired;
    public int TimeSpentSeconds { get; set; }
    public bool StopwatchRunning { get; set; }
    public DateTime? StopwatchStartedUtc { get; set; }
    public int StopwatchAccumulatedSeconds { get; set; }
}

/// <summary>A subtask or checklist item (specification §4.7).</summary>
public sealed class Subtask
{
    public string SubtaskId { get; set; } = Ids.New();
    public string TaskId { get; set; }
    public string Title { get; set; }
    public bool Completed { get; set; }
    public bool Required { get; set; }
    public string AssignedTo { get; set; }
    public int OrderIndex { get; set; }
}

/// <summary>A comment on a task (specification §4.8).</summary>
public sealed class Comment
{
    public string CommentId { get; set; } = Ids.New();
    public string TaskId { get; set; }
    public string AuthorId { get; set; }
    public string AuthorName { get; set; }
    public string Body { get; set; }
    public List<string> Mentions { get; set; } = new();
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>An attachment of a task (specification §4.9).</summary>
public sealed class Attachment
{
    public string AttachmentId { get; set; } = Ids.New();
    public string TaskId { get; set; }
    public string UploadedBy { get; set; }
    public string FileUrl { get; set; }
    public string FileType { get; set; }
    public string FileName { get; set; }
    public string ContentBase64 { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>A voice note attached to a task or comment (specification §4.10).</summary>
public sealed class VoiceNote
{
    public string VoiceNoteId { get; set; } = Ids.New();
    public string TaskId { get; set; }
    public string CommentId { get; set; }
    public string AuthorId { get; set; }
    public string AudioUrl { get; set; }
    public string AudioBase64 { get; set; }
    public int DurationSeconds { get; set; }
    public string Transcription { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>A reminder for a task (specification §4.11).</summary>
public sealed class Reminder
{
    public string ReminderId { get; set; } = Ids.New();
    public string TaskId { get; set; }
    public TimeSpan OffsetBeforeDue { get; set; }
    public NotificationChannel Channel { get; set; } = NotificationChannel.Email;
    public bool Sent { get; set; }
    public DateTime? SentUtc { get; set; }
}

/// <summary>A stopwatch entry of an assignment (specification §4.12).</summary>
public sealed class StopwatchEntry
{
    public string StopwatchId { get; set; } = Ids.New();
    public string AssignmentId { get; set; }
    public DateTime StartedUtc { get; set; } = DateTime.UtcNow;
    public DateTime? PausedUtc { get; set; }
    public DateTime? ResumedUtc { get; set; }
    public int AccumulatedSeconds { get; set; }
    public bool Running { get; set; }
}

/// <summary>Payload used by a template to create tasks (specification §4.13).</summary>
public sealed class TemplateTaskPayload
{
    public string Title { get; set; }
    public string Description { get; set; }
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public List<string> Checklist { get; set; } = new();
    public List<TimeSpan> Reminders { get; set; } = new();
}

/// <summary>A reusable template (specification §4.13).</summary>
public sealed class Template
{
    public string TemplateId { get; set; } = Ids.New();
    public string TeamId { get; set; }
    public string Name { get; set; }
    public string CreatedBy { get; set; }
    public bool IsShared { get; set; } = true;
    public bool Exportable { get; set; } = true;
    public List<TemplateTaskPayload> TaskPayload { get; set; } = new();
}

/// <summary>A notification (specification §4.14).</summary>
public sealed class Notification
{
    public string NotificationId { get; set; } = Ids.New();
    public string RecipientId { get; set; }
    public NotificationKind Kind { get; set; }
    public NotificationEntityType EntityType { get; set; }
    public string EntityId { get; set; }
    public string TeamId { get; set; }
    public NotificationChannel Channel { get; set; } = NotificationChannel.InApp;
    public NotificationStatus Status { get; set; } = NotificationStatus.Queued;
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    /// <summary>Localisation key of the message text.</summary>
    public string MessageKey { get; set; }
    /// <summary>Arguments used to format <see cref="MessageKey"/>.</summary>
    public List<string> MessageArgs { get; set; } = new();
}

/// <summary>A "Thank You" point (specification §4.16).</summary>
public sealed class ThankYouPoint
{
    public string FeedbackId { get; set; } = Ids.New();
    public string TaskId { get; set; }
    public string AssignmentId { get; set; }
    public string FromUserId { get; set; }
    public string ToUserId { get; set; }
    public int Score { get; set; }
    public string Comment { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>A message broadcast by an owner or admin (specification §4.17).</summary>
public sealed class BroadcastMessage
{
    public string MessageId { get; set; } = Ids.New();
    public string TeamId { get; set; }
    public string SenderId { get; set; }
    public string Body { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>A direct message exchanged with a contact (chat).</summary>
public sealed class DirectMessage
{
    public string MessageId { get; set; } = Ids.New();
    public string FromUserId { get; set; }
    public string FromName { get; set; }
    public string ToUserId { get; set; }
    public string Body { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    /// <summary>When the recipient read the message, null while unread.</summary>
    public DateTime? ReadUtc { get; set; }
}

/// <summary>Audit entry of a task change (specification §9.2, §12.10).</summary>
public sealed class TaskHistoryEntry
{
    public string HistoryId { get; set; } = Ids.New();
    public string TaskId { get; set; }
    public DateTime Utc { get; set; } = DateTime.UtcNow;
    public string AuthorId { get; set; }
    public string Action { get; set; }
    public string OldValue { get; set; }
    public string NewValue { get; set; }
    public string Note { get; set; }
}
