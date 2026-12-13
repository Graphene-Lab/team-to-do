namespace TeamToDo.Core.Domain;

/// <summary>Team level switches that make some permissions configurable (specification §5).</summary>
public sealed class TeamPolicy
{
    public bool MembersCanCreateList { get; set; }
    public bool MembersCanCreateTask { get; set; } = true;
    public bool RequesterCanInvite { get; set; }
    public bool AssigneeCanChangeDueDateSimple { get; set; } = true;
    public bool AssigneeCanTransfer { get; set; }
    public bool AssigneeCanCreateSubtask { get; set; } = true;
    public bool MembersCanCreateProject { get; set; } = true;
    public bool ReputationVisibleToTeam { get; set; } = true;
    /// <summary>When true a rejection returns the task to the requester even if other assignees remain.</summary>
    public bool ReturnToRequesterOnRejection { get; set; }
}

/// <summary>Describes who is asking, relative to a team, a list and a task.</summary>
public sealed class ActorContext
{
    public string UserId { get; set; }
    public TeamRole Role { get; set; } = TeamRole.Member;
    public bool IsRequester { get; set; }
    public bool IsAssignee { get; set; }
    public bool IsListCreator { get; set; }
    public bool HasTaskAccess { get; set; }
    public bool AssigneeHasDelegation { get; set; }
    public bool TemplateIsShared { get; set; }
    public bool IsTemplateCreator { get; set; }
    /// <summary>True when the device is in employee mode: the app only executes what the boss assigns.</summary>
    public bool EmployeeMode { get; set; }
    public TeamPolicy Policy { get; set; } = new();

    public bool IsOwnerOrAdmin => Role is TeamRole.Owner or TeamRole.Admin;
}

/// <summary>Outcome of a permission check.</summary>
public readonly struct PermissionResult
{
    private PermissionResult(bool allowed, string reason)
    {
        Allowed = allowed;
        Reason = reason;
    }

    public bool Allowed { get; }
    public string Reason { get; }

    public static PermissionResult Yes() => new(true, null);
    public static PermissionResult No(string reason) => new(false, reason);
}

/// <summary>The permission matrix of specification §5, encoded as executable rules.</summary>
public static class PermissionMatrix
{
    /// <summary>Actions reserved to the boss: in employee mode the app only executes assignments.</summary>
    private static readonly HashSet<TeamAction> BlockedInEmployeeMode = new()
    {
        TeamAction.CreateTeam,
        TeamAction.InviteMembers,
        TeamAction.RemoveMembers,
        TeamAction.SendBroadcast,
        TeamAction.CreateList,
        TeamAction.ArchiveList,
        TeamAction.CreateTask,
        TeamAction.AssignTask,
        TeamAction.TransferTask,
        TeamAction.ChangeDueDateWorkflow,
        TeamAction.CreateReminder,
        TeamAction.AssignThankYouPoint,
        TeamAction.UseTemplate
    };

    public static PermissionResult Check(TeamAction action, ActorContext actor)
    {
        if (actor == null)
            return PermissionResult.No(nameof(ActorContext));

        if (actor.EmployeeMode && BlockedInEmployeeMode.Contains(action))
            return PermissionResult.No("employee-mode");

        switch (action)
        {
            case TeamAction.CreateTeam:
                return PermissionResult.Yes();

            case TeamAction.InviteMembers:
                if (actor.IsOwnerOrAdmin || actor.Policy.RequesterCanInvite && actor.IsRequester)
                    return PermissionResult.Yes();
                return PermissionResult.No("owner-or-admin");

            case TeamAction.RemoveMembers:
            case TeamAction.SendBroadcast:
                return actor.IsOwnerOrAdmin ? PermissionResult.Yes() : PermissionResult.No("owner-or-admin");

            case TeamAction.CreateList:
                if (actor.IsOwnerOrAdmin || actor.Policy.MembersCanCreateList)
                    return PermissionResult.Yes();
                return PermissionResult.No("team-policy");

            case TeamAction.ArchiveList:
                if (actor.IsOwnerOrAdmin || actor.IsListCreator)
                    return PermissionResult.Yes();
                return PermissionResult.No("list-creator");

            case TeamAction.CreateTask:
                if (actor.IsOwnerOrAdmin || actor.Policy.MembersCanCreateTask)
                    return PermissionResult.Yes();
                return PermissionResult.No("team-policy");

            case TeamAction.AssignTask:
                if (actor.IsOwnerOrAdmin || actor.IsRequester || actor.AssigneeHasDelegation)
                    return PermissionResult.Yes();
                return PermissionResult.No("requester-or-delegation");

            case TeamAction.AcceptTask:
                return actor.IsAssignee ? PermissionResult.Yes() : PermissionResult.No("assignee");

            case TeamAction.TransferTask:
                if (actor.IsOwnerOrAdmin || actor.IsRequester || actor.IsAssignee && actor.Policy.AssigneeCanTransfer)
                    return PermissionResult.Yes();
                return PermissionResult.No("owner-requester-or-policy");

            case TeamAction.CompleteTask:
                return actor.IsAssignee ? PermissionResult.Yes() : PermissionResult.No("assignee");

            case TeamAction.ApproveTask:
                if (actor.IsOwnerOrAdmin || actor.IsRequester)
                    return PermissionResult.Yes();
                return PermissionResult.No("requester");

            case TeamAction.ChangeDueDateWorkflow:
                if (actor.IsOwnerOrAdmin || actor.IsRequester)
                    return PermissionResult.Yes();
                return PermissionResult.No("requester");

            case TeamAction.Comment:
            case TeamAction.AttachFile:
            case TeamAction.RecordVoiceNote:
                return actor.HasTaskAccess ? PermissionResult.Yes() : PermissionResult.No("task-access");

            case TeamAction.CreateReminder:
                if (actor.IsOwnerOrAdmin || actor.IsRequester)
                    return PermissionResult.Yes();
                return PermissionResult.No("requester");

            case TeamAction.UseStopwatch:
                return actor.IsAssignee ? PermissionResult.Yes() : PermissionResult.No("assignee");

            case TeamAction.UseTemplate:
                if (actor.TemplateIsShared || actor.IsTemplateCreator || actor.IsOwnerOrAdmin)
                    return PermissionResult.Yes();
                return PermissionResult.No("shared-template");

            case TeamAction.AssignThankYouPoint:
                if (actor.IsOwnerOrAdmin || actor.IsRequester)
                    return PermissionResult.Yes();
                return PermissionResult.No("requester");

            default:
                return PermissionResult.No("unknown-action");
        }
    }

    /// <summary>Throws when the action is not allowed.</summary>
    public static void Ensure(TeamAction action, ActorContext actor)
    {
        var result = Check(action, actor);
        if (!result.Allowed)
            throw new DomainException(DomainError.Forbidden, $"{action}: {result.Reason}");
    }
}
