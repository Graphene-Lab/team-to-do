namespace TeamToDo.Core.Domain;

/// <summary>Stable codes for every domain rule violation.</summary>
public enum DomainError
{
    InvalidTransition = 0,
    TitleRequired,
    DueDateRequiredInWorkflow,
    AssigneeRequiredInWorkflow,
    DueDateImmutableForAssignee,
    DueDateCannotBeAnticipated,
    RequiredSubtaskIncomplete,
    ReminderOffsetInvalid,
    VoiceNoteAudioRequired,
    TerminalState,
    TransferNotAllowed,
    Forbidden,
    NotFound,
    TeamNeedsOwner,
    InvalidScore,
    ScoreLimitedToNegative,
    ThankYouOnlyAfterApproval,
    InvalidInvite,
    DuplicateMember,
    OwnerCannotBeRemoved,
    TaskNotAccessible,
    InvalidPassphrase,
    AlreadyScored,
    VoiceNoteTooLong,
    InvalidPeriod,
    PinRequired,
    WrongPin,
    DisplayNameRequired,
    MessageRequired
}

/// <summary>Exception raised when a rule of the functional specification is violated.</summary>
public sealed class DomainException : Exception
{
    public DomainException(DomainError error, string message = null, params object[] args)
        : base(message ?? error.ToString())
    {
        Error = error;
        Args = args ?? Array.Empty<object>();
    }

    /// <summary>Machine readable error code, used to localise the message.</summary>
    public DomainError Error { get; }

    /// <summary>Arguments used to format the localised message.</summary>
    public object[] Args { get; }
}
