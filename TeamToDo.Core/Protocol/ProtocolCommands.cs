using System.Text;

namespace TeamToDo.Core.Protocol;

/// <summary>
/// Commands of the "Team To Do" sub-application protocol.
/// The packets are routed by the cloud router (RouterServer) inside the
/// <c>SubApplicationCommandWithParameters</c> message of EncryptedMessaging, exactly like the
/// existing "cloud", "sync" and "web" sub-applications do.
/// </summary>
public enum Command : ushort
{
    /// <summary>Announce the identity of a device.</summary>
    Hello = 0,
    /// <summary>Reply to <see cref="Hello"/>.</summary>
    HelloAck = 1,

    /// <summary>Create or update a team.</summary>
    TeamUpsert = 10,
    /// <summary>A user asks to join a team through an invite link.</summary>
    TeamJoin = 11,
    /// <summary>A membership was added, changed or removed.</summary>
    MembershipChanged = 12,
    /// <summary>Remove a member from a team.</summary>
    MembershipRemoved = 13,
    /// <summary>Create or update a project.</summary>
    ProjectUpsert = 14,

    /// <summary>Create or update a list.</summary>
    ListUpsert = 20,
    /// <summary>Archive a list.</summary>
    ListArchive = 21,
    /// <summary>Persist the drag and drop order of the lists.</summary>
    ListReorder = 22,

    /// <summary>Create or update a task.</summary>
    TaskUpsert = 30,
    /// <summary>The requester assigned the task to a member.</summary>
    TaskAssign = 31,
    /// <summary>An assignee accepted the task.</summary>
    TaskAccept = 32,
    /// <summary>An assignee rejected the task.</summary>
    TaskReject = 33,
    /// <summary>An assignee started working.</summary>
    TaskStart = 34,
    /// <summary>An assignee completed the task.</summary>
    TaskComplete = 35,
    /// <summary>The requester approved the task.</summary>
    TaskApprove = 36,
    /// <summary>The requester rejected the completion.</summary>
    TaskRejectCompletion = 37,
    /// <summary>An assignee resumed a rejected task.</summary>
    TaskReopen = 38,
    /// <summary>The task was cancelled.</summary>
    TaskCancel = 39,
    /// <summary>The task was archived.</summary>
    TaskArchive = 40,
    /// <summary>The task was transferred to another member.</summary>
    TaskTransfer = 41,
    /// <summary>The due date changed.</summary>
    TaskDueDateChanged = 42,

    /// <summary>A comment was added.</summary>
    CommentAdd = 50,
    /// <summary>An attachment was added.</summary>
    AttachmentAdd = 51,
    /// <summary>A voice note was added.</summary>
    VoiceNoteAdd = 52,
    /// <summary>A subtask was created or updated.</summary>
    SubtaskUpsert = 53,
    /// <summary>Start, pause or resume the stopwatch of an assignment.</summary>
    StopwatchUpdate = 54,

    /// <summary>Configure the reminders of a task.</summary>
    ReminderSet = 60,
    /// <summary>A notification must be shown to the recipient.</summary>
    NotificationPush = 61,
    /// <summary>The recipient read the notifications.</summary>
    NotificationAck = 62,

    /// <summary>Create or update a template.</summary>
    TemplateUpsert = 70,
    /// <summary>A message broadcast by an owner or admin.</summary>
    BroadcastPost = 71,

    /// <summary>A "Thank You" point was assigned.</summary>
    ThankYouPost = 80,

    /// <summary>A direct message (chat) between two contacts.</summary>
    DirectMessage = 90,
    /// <summary>The sender's own contact card, sent when a contact is added (payload: ContactCardPayload).</summary>
    ContactCard = 91,

    /// <summary>Ask a peer for a snapshot of the shared teams.</summary>
    SyncRequest = 100,
    /// <summary>Snapshot of the shared teams, used to restore a device.</summary>
    SyncSnapshot = 101,

    /// <summary>Positive acknowledgement of a command.</summary>
    Ack = 200,
    /// <summary>The command was refused by a domain rule.</summary>
    Error = 201
}

/// <summary>Constants of the protocol.</summary>
public static class ProtocolCommands
{
    /// <summary>Sub-application identifier: the two ASCII bytes "tt".</summary>
    public static readonly ushort AppId = BitConverter.ToUInt16(Encoding.ASCII.GetBytes("tt"), 0);

    /// <summary>Version of the wire format.</summary>
    public const int Version = 1;

    /// <summary>Human readable name of the sub-application.</summary>
    public const string Name = "team-to-do";
}
