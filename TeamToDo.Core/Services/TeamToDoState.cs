using TeamToDo.Core.Domain;

namespace TeamToDo.Core.Services;

/// <summary>Settings of the application, persisted with the state.</summary>
public sealed class AppSettings
{
    public Language Language { get; set; } = Language.En;
    public string EntryPoint { get; set; } = "server.tc0.it";
    public UserMode Mode { get; set; } = UserMode.Boss;
    public string PinSalt { get; set; }
    public string PinHash { get; set; }
    public NotificationPreferences Notifications { get; set; } = new();
    public string SmtpHost { get; set; }
    public int SmtpPort { get; set; } = 587;
    public string SmtpUser { get; set; }
    public string SmtpPassword { get; set; }
    public string FromAddress { get; set; }
    public string FromName { get; set; } = "Team To Do";
    public bool UseSsl { get; set; } = true;
    public DateTime? LastEmailSentUtc { get; set; }
    public bool ReputationVisibleToTeam { get; set; } = true;
    /// <summary>Maximum accepted duration of a voice note (0 = no limit).</summary>
    public int VoiceNoteMaxSeconds { get; set; } = 30;
    /// <summary>User id of the paired PhoneMissionTool agent, when one is linked.</summary>
    public string AgentUserId { get; set; }
    /// <summary>Display name of the agent, the role it plays toward the boss (default "Steward").</summary>
    public string AgentName { get; set; }
}

/// <summary>Everything the application persists on the device.</summary>
public sealed class TeamToDoState
{
    public string SchemaVersion { get; set; } = "1";
    public UserProfile Me { get; set; }
    public AppSettings Settings { get; set; } = new();
    public List<Team> Teams { get; set; } = new();
    public List<Project> Projects { get; set; } = new();
    public List<Membership> Memberships { get; set; } = new();
    public List<TaskList> Lists { get; set; } = new();
    public List<TaskItem> Tasks { get; set; } = new();
    public List<Template> Templates { get; set; } = new();
    public List<Notification> Notifications { get; set; } = new();
    public List<ThankYouPoint> ThankYouPoints { get; set; } = new();
    public List<BroadcastMessage> Broadcasts { get; set; } = new();
    public List<DirectMessage> DirectMessages { get; set; } = new();
    /// <summary>Direct invitations to contacts not acknowledged yet, retried until they answer.</summary>
    public List<TeamInvite> PendingInvites { get; set; } = new();
    /// <summary>Contact cards to new contacts not acknowledged yet, retried until they answer.</summary>
    public List<PendingContactCard> PendingContactCards { get; set; } = new();
    public List<UserProfile> KnownUsers { get; set; } = new();
    /// <summary>Identifiers of the messages already applied, used to ignore duplicates.</summary>
    public List<string> ProcessedMessages { get; set; } = new();

    /// <summary>Remembers a message identifier, keeping the list bounded.</summary>
    public bool MarkProcessed(string messageId, int limit = 500)
    {
        if (string.IsNullOrEmpty(messageId) || ProcessedMessages.Contains(messageId))
            return false;
        ProcessedMessages.Add(messageId);
        if (ProcessedMessages.Count > limit)
            ProcessedMessages.RemoveRange(0, ProcessedMessages.Count - limit);
        return true;
    }
}
