namespace TeamToDo.Core.Domain;

/// <summary>Operating mode of a team (specification §3).</summary>
public enum TeamMode
{
    /// <summary>Collaborative simple mode (mode A).</summary>
    Simple = 0,
    /// <summary>Workflow with accountability (mode B).</summary>
    Workflow = 1
}

/// <summary>Role of a user inside a team (specification §4.3).</summary>
public enum TeamRole
{
    Owner = 0,
    Admin = 1,
    Member = 2
}

/// <summary>Lifecycle of a membership (specification §4.3).</summary>
public enum MembershipStatus
{
    Invited = 0,
    Active = 1,
    Removed = 2
}

/// <summary>Global state of a task (specification §6.1).</summary>
public enum TaskState
{
    Created = 0,
    PendingAcceptance = 1,
    Accepted = 2,
    InProgress = 3,
    CompletedByAssignees = 4,
    PendingApproval = 5,
    Approved = 6,
    Rejected = 7,
    Reopened = 8,
    Overdue = 9,
    Cancelled = 10,
    Archived = 11
}

/// <summary>State of a single assignment (specification §6.3).</summary>
public enum AssignmentState
{
    PendingAcceptance = 0,
    Accepted = 1,
    InProgress = 2,
    Completed = 3,
    Rejected = 4,
    Reopened = 5
}

/// <summary>Approval status of a single assignment (specification §4.6).</summary>
public enum ApprovalStatus
{
    NotRequired = 0,
    Pending = 1,
    Approved = 2,
    Rejected = 3
}

/// <summary>Priority of a task (specification §4.5).</summary>
public enum TaskPriority
{
    Low = 0,
    Medium = 1,
    High = 2,
    Urgent = 3
}

/// <summary>Delivery channel of a notification or reminder (specification §8.1).</summary>
public enum NotificationChannel
{
    Push = 0,
    Email = 1,
    InApp = 2
}

/// <summary>Kind of notification, one per mandatory trigger of specification §8.2.</summary>
public enum NotificationKind
{
    NewTaskAssigned = 0,
    TaskPendingAcceptance = 1,
    TaskAccepted = 2,
    TaskRejectedByAssignee = 3,
    TaskCompleted = 4,
    TaskPendingApproval = 5,
    TaskApproved = 6,
    TaskRejectedByRequester = 7,
    NewComment = 8,
    MentionInComment = 9,
    NewTeamMember = 10,
    BroadcastMessage = 11,
    DueDateApproaching = 12,
    Overdue = 13
}

/// <summary>State of a notification (specification §4.14).</summary>
public enum NotificationStatus
{
    Queued = 0,
    Sent = 1,
    Read = 2
}

/// <summary>Entity a notification refers to (specification §4.14).</summary>
public enum NotificationEntityType
{
    Task = 0,
    Comment = 1,
    Team = 2,
    Assignment = 3,
    Approval = 4,
    Mention = 5,
    Broadcast = 6
}

/// <summary>Events accepted by the task state machine (specification §6.2).</summary>
public enum TaskEvent
{
    /// <summary>Send a task to the assignee inbox (workflow mode).</summary>
    SendToInbox = 0,
    /// <summary>Direct assignment (simple mode).</summary>
    AssignDirect = 1,
    /// <summary>All assignees accepted.</summary>
    FirstAssigneeAccepted = 2,
    /// <summary>An assignee rejected the task.</summary>
    AssigneeRejected = 3,
    /// <summary>The due date has passed.</summary>
    DueDatePassed = 4,
    /// <summary>An assignee started working.</summary>
    StartWork = 5,
    /// <summary>All active assignments completed.</summary>
    Complete = 6,
    /// <summary>The task is submitted to the requester for approval.</summary>
    RequestApproval = 7,
    /// <summary>The requester approved the completion.</summary>
    Approve = 8,
    /// <summary>The requester rejected the completion.</summary>
    RejectCompletion = 9,
    /// <summary>An assignee resumed a rejected task.</summary>
    Reopen = 10,
    /// <summary>The task is archived.</summary>
    Archive = 11,
    /// <summary>The task is cancelled.</summary>
    Cancel = 12,
    /// <summary>The requester reassigns a rejected task (specification §7.4).</summary>
    Reassign = 13
}

/// <summary>Actions governed by the permission matrix of specification §5.</summary>
public enum TeamAction
{
    CreateTeam = 0,
    InviteMembers = 1,
    RemoveMembers = 2,
    CreateList = 3,
    ArchiveList = 4,
    CreateTask = 5,
    AssignTask = 6,
    AcceptTask = 7,
    TransferTask = 8,
    CompleteTask = 9,
    ApproveTask = 10,
    ChangeDueDateWorkflow = 11,
    Comment = 12,
    AttachFile = 13,
    RecordVoiceNote = 14,
    CreateReminder = 15,
    UseStopwatch = 16,
    UseTemplate = 17,
    SendBroadcast = 18,
    AssignThankYouPoint = 19
}

/// <summary>Cadence of aggregated email notifications (specification §8.4).</summary>
public enum EmailCadence
{
    Every10Minutes = 10,
    Every30Minutes = 30,
    EveryHour = 60,
    Every6Hours = 360,
    Every12Hours = 720,
    Every24Hours = 1440,
    Disabled = 0
}

/// <summary>Interface languages shipped with the application.</summary>
public enum Language
{
    En = 0,
    It = 1,
    Fr = 2,
    Es = 3,
    De = 4,
    Ru = 5
}

/// <summary>Visual state of the reputation flower (specification §10.2).</summary>
public enum FlowerState
{
    Withered = 0,
    Neutral = 1,
    Bloomed = 2
}
