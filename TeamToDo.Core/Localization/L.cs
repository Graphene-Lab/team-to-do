namespace TeamToDo.Core.Localization;

/// <summary>
/// Catalogue of the localisation keys. The self-check enumerates this class and verifies that every
/// key exists in all the six shipped languages.
/// </summary>
public static class L
{
    // Application
    public const string AppName = "AppName";
    public const string Tagline = "Tagline";

    // Identity
    public const string IdentityTitle = "IdentityTitle";
    public const string DisplayName = "DisplayName";
    public const string Passphrase = "Passphrase";
    public const string PassphraseHelp = "PassphraseHelp";
    public const string GenerateNewIdentity = "GenerateNewIdentity";
    public const string RecoverWithPassphrase = "RecoverWithPassphrase";
    public const string EntryPoint = "EntryPoint";
    public const string EntryPointHelp = "EntryPointHelp";
    public const string Connect = "Connect";
    public const string Connected = "Connected";
    public const string Disconnected = "Disconnected";
    public const string UserId = "UserId";
    public const string PublicKey = "PublicKey";
    public const string Copy = "Copy";
    public const string Copied = "Copied";
    public const string IdentityCreated = "IdentityCreated";
    public const string InvalidPassphrase = "InvalidPassphrase";
    public const string Connecting = "Connecting";
    public const string ConnectionFailed = "ConnectionFailed";
    public const string Logout = "Logout";

    // Navigation
    public const string MyTasks = "MyTasks";
    public const string Teams = "Teams";
    public const string Inbox = "Inbox";
    public const string Notifications = "Notifications";
    public const string Contacts = "Contacts";
    public const string Settings = "Settings";
    public const string Reputation = "Reputation";
    public const string Templates = "Templates";
    public const string Broadcast = "Broadcast";

    // Teams
    public const string CreateTeam = "CreateTeam";
    public const string TeamName = "TeamName";
    public const string Mode = "Mode";
    public const string ModeSimple = "ModeSimple";
    public const string ModeWorkflow = "ModeWorkflow";
    public const string ModeSimpleHelp = "ModeSimpleHelp";
    public const string ModeWorkflowHelp = "ModeWorkflowHelp";
    public const string Color = "Color";
    public const string Create = "Create";
    public const string JoinTeam = "JoinTeam";
    public const string InviteCode = "InviteCode";
    public const string InviteLink = "InviteLink";
    public const string InviteEmail = "InviteEmail";
    public const string Members = "Members";
    public const string Owner = "Owner";
    public const string Admin = "Admin";
    public const string Member = "Member";
    public const string RemoveMember = "RemoveMember";
    public const string TeamCreated = "TeamCreated";
    public const string JoinedTeam = "JoinedTeam";
    public const string NoTeams = "NoTeams";
    public const string TeamColor = "TeamColor";
    public const string TeamRules = "TeamRules";
    public const string Share = "Share";

    // Lists
    public const string Lists = "Lists";
    public const string NewList = "NewList";
    public const string ListName = "ListName";
    public const string ArchiveList = "ArchiveList";
    public const string Archived = "Archived";
    public const string NoLists = "NoLists";
    public const string MoveUp = "MoveUp";
    public const string MoveDown = "MoveDown";

    // Tasks
    public const string NewTask = "NewTask";
    public const string Title = "Title";
    public const string DueDate = "DueDate";
    public const string DueDateRequired = "DueDateRequired";
    public const string Priority = "Priority";
    public const string Low = "Low";
    public const string Medium = "Medium";
    public const string High = "High";
    public const string Urgent = "Urgent";
    public const string Assignees = "Assignees";
    public const string AssignToAll = "AssignToAll";
    public const string StartVisibility = "StartVisibility";
    public const string Checklist = "Checklist";
    public const string AddSubtask = "AddSubtask";
    public const string Required = "Required";
    public const string Subtasks = "Subtasks";
    public const string Comments = "Comments";
    public const string AddComment = "AddComment";
    public const string Attachments = "Attachments";
    public const string AddAttachment = "AddAttachment";
    public const string VoiceNote = "VoiceNote";
    public const string RecordVoiceNote = "RecordVoiceNote";
    public const string Stopwatch = "Stopwatch";
    public const string Start = "Start";
    public const string Pause = "Pause";
    public const string Resume = "Resume";
    public const string Reminders = "Reminders";
    public const string AddReminder = "AddReminder";
    public const string ReminderBefore = "ReminderBefore";
    public const string Days = "Days";
    public const string Hours = "Hours";
    public const string Minutes = "Minutes";
    public const string Accept = "Accept";
    public const string Reject = "Reject";
    public const string RejectReason = "RejectReason";
    public const string StartWork = "StartWork";
    public const string Complete = "Complete";
    public const string CompletionNote = "CompletionNote";
    public const string Approve = "Approve";
    public const string RejectCompletion = "RejectCompletion";
    public const string Reopen = "Reopen";
    public const string CancelTask = "CancelTask";
    public const string ArchiveTask = "ArchiveTask";
    public const string Transfer = "Transfer";
    public const string TransferTo = "TransferTo";
    public const string OnlyPostpone = "OnlyPostpone";
    public const string DueDateLocked = "DueDateLocked";
    public const string DueDateChanged = "DueDateChanged";
    public const string RequiredSubtasksOpen = "RequiredSubtasksOpen";
    public const string NoTasks = "NoTasks";
    public const string CompletedCount = "CompletedCount";
    public const string Overdue = "Overdue";
    public const string DueSoon = "DueSoon";
    public const string Status = "Status";
    public const string Filter = "Filter";
    public const string FilterAll = "FilterAll";
    public const string FilterTeam = "FilterTeam";
    public const string FilterStatus = "FilterStatus";
    public const string Search = "Search";
    public const string Description = "Description";
    public const string ContactNames = "ContactNames";
    public const string Created = "Created";

    // Notifications
    public const string NotificationHistory = "NotificationHistory";
    public const string MarkAllRead = "MarkAllRead";
    public const string NoNotifications = "NoNotifications";
    public const string NewTaskAssigned = "NewTaskAssigned";
    public const string TaskPendingAcceptance = "TaskPendingAcceptance";
    public const string TaskAcceptedNotify = "TaskAcceptedNotify";
    public const string TaskRejectedByAssignee = "TaskRejectedByAssignee";
    public const string TaskCompletedNotify = "TaskCompletedNotify";
    public const string TaskPendingApproval = "TaskPendingApproval";
    public const string TaskApprovedNotify = "TaskApprovedNotify";
    public const string TaskRejectedByRequester = "TaskRejectedByRequester";
    public const string NewComment = "NewComment";
    public const string MentionInComment = "MentionInComment";
    public const string NewTeamMember = "NewTeamMember";
    public const string BroadcastMessage = "BroadcastMessage";
    public const string DueDateApproaching = "DueDateApproaching";
    public const string OverdueNotify = "OverdueNotify";

    // Reputation
    public const string ThankYou = "ThankYou";
    public const string ThankYouPoints = "ThankYouPoints";
    public const string Score = "Score";
    public const string GivePoints = "GivePoints";
    public const string FlowerWithered = "FlowerWithered";
    public const string FlowerNeutral = "FlowerNeutral";
    public const string FlowerBloomed = "FlowerBloomed";
    public const string ReputationScore = "ReputationScore";
    public const string TodayPoints = "TodayPoints";
    public const string AdminDetail = "AdminDetail";
    public const string Visibility = "Visibility";

    // Templates
    public const string TemplateName = "TemplateName";
    public const string Shared = "Shared";
    public const string Exportable = "Exportable";
    public const string UseTemplate = "UseTemplate";
    public const string SaveAsTemplate = "SaveAsTemplate";
    public const string ExportTemplate = "ExportTemplate";
    public const string ImportTemplate = "ImportTemplate";
    public const string NoTemplates = "NoTemplates";

    // Broadcast
    public const string BroadcastTitle = "BroadcastTitle";
    public const string Message = "Message";
    public const string Send = "Send";

    // Settings
    public const string Language = "Language";
    public const string EmailCadence = "EmailCadence";
    public const string Cadence10m = "Cadence10m";
    public const string Cadence30m = "Cadence30m";
    public const string Cadence1h = "Cadence1h";
    public const string Cadence6h = "Cadence6h";
    public const string Cadence12h = "Cadence12h";
    public const string Cadence24h = "Cadence24h";
    public const string CadenceOff = "CadenceOff";
    public const string PushEnabled = "PushEnabled";
    public const string EmailEnabled = "EmailEnabled";
    public const string InAppEnabled = "InAppEnabled";
    public const string CalendarSync = "CalendarSync";
    public const string CalendarConnected = "CalendarConnected";
    public const string RemoveEventOnCompletion = "RemoveEventOnCompletion";
    public const string MyContact = "MyContact";
    public const string ContactCode = "ContactCode";
    public const string AddContact = "AddContact";
    public const string KnownContacts = "KnownContacts";
    public const string NoContacts = "NoContacts";
    public const string ContactAdded = "ContactAdded";
    public const string InvalidContact = "InvalidContact";
    public const string ScanQr = "ScanQr";
    public const string PasteCode = "PasteCode";
    public const string ScanHint = "ScanHint";
    public const string ScanTab = "ScanTab";
    public const string ScanPairingDone = "ScanPairingDone";
    public const string ScanPairingFailed = "ScanPairingFailed";
    public const string ScanQrUnknown = "ScanQrUnknown";
    public const string CameraUnavailable = "CameraUnavailable";
    public const string AddToCalendar = "AddToCalendar";
    public const string ExportCalendar = "ExportCalendar";
    public const string Calendar = "Calendar";
    public const string MonthView = "MonthView";
    public const string WeekView = "WeekView";
    public const string StartDate = "StartDate";
    public const string Project = "Project";
    public const string Projects = "Projects";
    public const string NewProject = "NewProject";
    public const string ProjectCode = "ProjectCode";
    public const string ProjectManager = "ProjectManager";
    public const string ProjectStatus = "ProjectStatus";
    public const string Rename = "Rename";
    public const string StatusPlanned = "StatusPlanned";
    public const string StatusActive = "StatusActive";
    public const string StatusOnHold = "StatusOnHold";
    public const string StatusCompleted = "StatusCompleted";
    public const string StatusCancelled = "StatusCancelled";
    public const string Report = "Report";
    public const string Reports = "Reports";
    public const string EstimatedMinutes = "EstimatedMinutes";
    public const string ActualMinutes = "ActualMinutes";
    public const string Progress = "Progress";
    public const string OnTime = "OnTime";
    public const string Late = "Late";
    public const string Recurrence = "Recurrence";
    public const string Daily = "Daily";
    public const string Weekly = "Weekly";
    public const string Monthly = "Monthly";
    public const string RepeatUntil = "RepeatUntil";
    public const string DeviceMode = "DeviceMode";
    public const string BossMode = "BossMode";
    public const string EmployeeMode = "EmployeeMode";
    public const string SetPin = "SetPin";
    public const string EnterPin = "EnterPin";
    public const string WrongPin = "WrongPin";
    public const string PinRequired = "PinRequired";
    public const string PinSet = "PinSet";
    public const string EmployeeModeHint = "EmployeeModeHint";
    public const string ErrorInvalidPeriod = "ErrorInvalidPeriod";
    public const string CalendarError = "CalendarError";
    public const string ReputationVisible = "ReputationVisible";
    public const string AllowAssigneeDueDate = "AllowAssigneeDueDate";
    public const string AllowRequesterInvite = "AllowRequesterInvite";
    public const string AllowMembersCreateTask = "AllowMembersCreateTask";
    public const string AllowMembersCreateList = "AllowMembersCreateList";
    public const string AllowAssigneeTransfer = "AllowAssigneeTransfer";
    public const string AllowAssigneeSubtask = "AllowAssigneeSubtask";
    public const string RejectReturnsTask = "RejectReturnsTask";
    public const string SaveSettings = "SaveSettings";
    public const string Saved = "Saved";
    public const string About = "About";
    public const string Version = "Version";

    // Escalation
    public const string EscalationWarning = "EscalationWarning";

    // Generic
    public const string Yes = "Yes";
    public const string No = "No";
    public const string Ok = "Ok";
    public const string Close = "Close";
    public const string Delete = "Delete";
    public const string Cancel = "Cancel";
    public const string Save = "Save";
    public const string Retry = "Retry";
    public const string Offline = "Offline";
    public const string Restore = "Restore";
    public const string Backup = "Backup";
    public const string Done = "Done";
    public const string Loading = "Loading";
    public const string Error = "Error";
    public const string Warning = "Warning";

    // Domain errors
    public const string ErrorInvalidTransition = "ErrorInvalidTransition";
    public const string ErrorTitleRequired = "ErrorTitleRequired";
    public const string ErrorDisplayNameRequired = "ErrorDisplayNameRequired";
    public const string ErrorDueDateRequiredInWorkflow = "ErrorDueDateRequiredInWorkflow";
    public const string ErrorAssigneeRequiredInWorkflow = "ErrorAssigneeRequiredInWorkflow";
    public const string ErrorDueDateImmutableForAssignee = "ErrorDueDateImmutableForAssignee";
    public const string ErrorDueDateCannotBeAnticipated = "ErrorDueDateCannotBeAnticipated";
    public const string ErrorRequiredSubtaskIncomplete = "ErrorRequiredSubtaskIncomplete";
    public const string ErrorReminderOffsetInvalid = "ErrorReminderOffsetInvalid";
    public const string ErrorVoiceNoteAudioRequired = "ErrorVoiceNoteAudioRequired";
    public const string ErrorVoiceNoteTooLong = "ErrorVoiceNoteTooLong";
    public const string ErrorTerminalState = "ErrorTerminalState";
    public const string ErrorTransferNotAllowed = "ErrorTransferNotAllowed";
    public const string ErrorForbidden = "ErrorForbidden";
    public const string ErrorNotFound = "ErrorNotFound";
    public const string ErrorTeamNeedsOwner = "ErrorTeamNeedsOwner";
    public const string ErrorInvalidScore = "ErrorInvalidScore";
    public const string ErrorScoreLimitedToNegative = "ErrorScoreLimitedToNegative";
    public const string ErrorThankYouOnlyAfterApproval = "ErrorThankYouOnlyAfterApproval";
    public const string ErrorInvalidInvite = "ErrorInvalidInvite";
    public const string ErrorDuplicateMember = "ErrorDuplicateMember";
    public const string ErrorOwnerCannotBeRemoved = "ErrorOwnerCannotBeRemoved";
    public const string ErrorTaskNotAccessible = "ErrorTaskNotAccessible";
    public const string ErrorAlreadyScored = "ErrorAlreadyScored";

    // Chat
    public const string Chat = "Chat";
    public const string NoMessages = "NoMessages";
    public const string WriteMessage = "WriteMessage";
    public const string Unread = "Unread";
    public const string ErrorMessageRequired = "ErrorMessageRequired";

    // Labels added for clarity
    public const string MyTasksHint = "MyTasksHint";
    public const string Filters = "Filters";
    public const string History = "History";
    public const string Remove = "Remove";
    public const string Day = "Day";
    public const string Hour = "Hour";
    public const string ReminderPending = "ReminderPending";
    public const string ReminderSent = "ReminderSent";
    public const string NoMembersToTransfer = "NoMembersToTransfer";
    public const string NoCompletedAssignee = "NoCompletedAssignee";
    public const string ChatHint = "ChatHint";
    public const string ScanTitle = "ScanTitle";
    public const string HistoryAssigned = "HistoryAssigned";
    public const string HistoryStarted = "HistoryStarted";
    public const string HistoryCompleted = "HistoryCompleted";
    public const string HistoryCompletionRejected = "HistoryCompletionRejected";
    public const string HistoryReopened = "HistoryReopened";
    public const string HistoryTransferred = "HistoryTransferred";
    public const string HistoryDueDateChanged = "HistoryDueDateChanged";
    public const string HistoryRemindersChanged = "HistoryRemindersChanged";
    public const string HistorySubtaskAdded = "HistorySubtaskAdded";
    public const string HistorySubtaskChanged = "HistorySubtaskChanged";
    public const string HistoryCommentAdded = "HistoryCommentAdded";
    public const string HistoryAttachmentAdded = "HistoryAttachmentAdded";
    public const string HistoryVoiceNoteAdded = "HistoryVoiceNoteAdded";
    public const string HistoryThankYou = "HistoryThankYou";

    // Direct add of a known contact to a team
    public const string AddFromContacts = "AddFromContacts";
    public const string InvitePending = "InvitePending";
    public const string NoAddableContacts = "NoAddableContacts";
    public const string MemberAdded = "MemberAdded";
    public const string InviteSent = "InviteSent";
    public const string SendInviteLink = "SendInviteLink";
    public const string JoinFromChat = "JoinFromChat";
    public const string InviteNotDelivered = "InviteNotDelivered";

    // Agent progress comments (PhoneMissionTool)
    public const string AgentUpdateHeader = "AgentUpdateHeader";
    public const string AgentCompletedHeader = "AgentCompletedHeader";
    public const string AgentFailedHeader = "AgentFailedHeader";
    public const string AgentNoChange = "AgentNoChange";
    public const string AgentChatReceived = "AgentChatReceived";
    public const string AgentChatNewTask = "AgentChatNewTask";
}
