using TeamToDo.Core.Domain;

namespace TeamToDo.Core.Protocol;

/// <summary>Identity announced by a device.</summary>
public sealed class HelloPayload
{
    public string UserId { get; set; }
    public string DisplayName { get; set; }
    public string PublicKey { get; set; }
    public string AppVersion { get; set; }
    public Language Language { get; set; }
}

/// <summary>Team and membership sent with <see cref="Command.TeamJoin"/>.</summary>
public sealed class TeamJoinPayload
{
    public Team Team { get; set; }
    public Membership Member { get; set; }
}

/// <summary>Membership added, changed or removed.</summary>
public sealed class MembershipChangedPayload
{
    public Membership Member { get; set; }
    public bool Removed { get; set; }
}

/// <summary>Order of the lists after a drag and drop.</summary>
public sealed class ListReorderPayload
{
    public List<string> ListIds { get; set; } = new();
}

/// <summary>Action performed on a single assignment.</summary>
public sealed class TaskActionPayload
{
    public string TaskId { get; set; }
    public string AssignmentId { get; set; }
    public string UserId { get; set; }
    public string Reason { get; set; }
    public string Note { get; set; }
}

/// <summary>Transfer of a task to another member.</summary>
public sealed class TaskTransferPayload
{
    public TaskItem Task { get; set; }
    public string FromUserId { get; set; }
    public string ToUserId { get; set; }
    public string ToPublicKey { get; set; }
    public string ToDisplayName { get; set; }
}

/// <summary>Change of the due date.</summary>
public sealed class DueDateChangedPayload
{
    public string TaskId { get; set; }
    public DateTime NewDueUtc { get; set; }
    public DateTime? OldDueUtc { get; set; }
    public string AuthorId { get; set; }
}

/// <summary>A notification to show on the recipient device.</summary>
public sealed class NotificationPushPayload
{
    public string RecipientId { get; set; }
    public NotificationKind Kind { get; set; }
    public NotificationEntityType EntityType { get; set; }
    public string EntityId { get; set; }
    public string TeamId { get; set; }
    public string MessageKey { get; set; }
    public List<string> MessageArgs { get; set; } = new();
}

/// <summary>Start, pause or resume of the stopwatch of an assignment.</summary>
public sealed class StopwatchPayload
{
    public enum StopwatchOperation
    {
        Start = 0,
        Pause = 1,
        Resume = 2
    }

    public string TaskId { get; set; }
    public string AssignmentId { get; set; }
    public string UserId { get; set; }
    public StopwatchOperation Operation { get; set; }
    public DateTime Utc { get; set; } = DateTime.UtcNow;
}

/// <summary>Request of a snapshot of the shared teams.</summary>
public sealed class SyncRequestPayload
{
    public List<string> TeamIds { get; set; } = new();
    public bool FullSnapshot { get; set; }
}

/// <summary>Snapshot of the teams a user takes part in, used to restore a device.</summary>
public sealed class SyncSnapshotPayload
{
    public List<Team> Teams { get; set; } = new();
    public List<Project> Projects { get; set; } = new();
    public List<Membership> Memberships { get; set; } = new();
    public List<TaskList> Lists { get; set; } = new();
    public List<TaskItem> Tasks { get; set; } = new();
    public List<Template> Templates { get; set; } = new();
    public List<ThankYouPoint> ThankYouPoints { get; set; } = new();
}

/// <summary>Positive or negative answer to a command.</summary>
public sealed class AckPayload
{
    public string MessageId { get; set; }
    public bool Ok { get; set; }
    public DomainError? Error { get; set; }
    public string Detail { get; set; }
}
