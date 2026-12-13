using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;
using TeamToDo.Core.Protocol;

namespace TeamToDo.Core.Services;

public sealed partial class TeamToDoService
{
    /// <summary>Lists of a team, in the drag and drop order (specification §4.4).</summary>
    public IReadOnlyList<TaskList> Lists(string teamId, bool includeArchived = false) =>
        State.Lists.Where(x => x.TeamId == teamId && (includeArchived || !x.Archived))
            .OrderBy(x => x.OrderIndex).ThenBy(x => x.Name).ToList();

    /// <summary>Creates a list, optionally inside a project (specification §7.2).</summary>
    public TaskList CreateList(string teamId, string name, string description = null, string projectId = null)
    {
        EnsureActiveMember(teamId);
        var team = FindTeam(teamId) ?? throw new DomainException(DomainError.NotFound);
        PermissionMatrix.Ensure(TeamAction.CreateList, ActorFor(team));
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException(DomainError.TitleRequired);
        if (!string.IsNullOrWhiteSpace(projectId))
        {
            var project = Project(projectId);
            if (project == null || project.TeamId != teamId)
                throw new DomainException(DomainError.NotFound);
        }

        var list = new TaskList
        {
            TeamId = teamId,
            ProjectId = projectId,
            Name = name.Trim(),
            Description = description,
            CreatedBy = MeId,
            OrderIndex = State.Lists.Where(x => x.TeamId == teamId).Select(x => x.OrderIndex).DefaultIfEmpty(-1).Max() + 1,
            CreatedUtc = _clock(),
            UpdatedUtc = _clock()
        };
        State.Lists.Add(list);
        Send(teamId, ActiveMembers(teamId).Select(x => x.UserId), Command.ListUpsert, list);
        Persist();
        return list;
    }

    /// <summary>Archives a list; the tasks are not deleted, they leave the main view (specification §4.4).</summary>
    public void ArchiveList(string listId, bool archived = true)
    {
        var list = FindList(listId) ?? throw new DomainException(DomainError.NotFound);
        EnsureActiveMember(list.TeamId);
        var actor = new ActorContext
        {
            UserId = MeId,
            Role = Me(list.TeamId)?.Role ?? TeamRole.Member,
            IsListCreator = list.CreatedBy == MeId,
            HasTaskAccess = true,
            Policy = PolicyFor(list.TeamId)
        };
        PermissionMatrix.Ensure(TeamAction.ArchiveList, actor);

        list.Archived = archived;
        list.UpdatedUtc = _clock();
        Send(list.TeamId, ActiveMembers(list.TeamId).Select(x => x.UserId), Command.ListArchive, list);
        Persist();
    }

    /// <summary>Persists the order of the lists after a drag and drop (specification §4.4).</summary>
    public void ReorderLists(string teamId, IEnumerable<string> orderedListIds)
    {
        EnsureActiveMember(teamId);
        var index = 0;
        var ids = orderedListIds?.ToList() ?? new List<string>();
        foreach (var listId in ids)
        {
            var list = FindList(listId);
            if (list == null || list.TeamId != teamId)
                continue;
            list.OrderIndex = index++;
            list.UpdatedUtc = _clock();
        }

        Send(teamId, ActiveMembers(teamId).Select(x => x.UserId), Command.ListReorder,
            new ListReorderPayload { ListIds = ids });
        Persist();
    }

    // ---------------------------------------------------------------- incoming

    private void ApplyListUpsert(TaskList list, ProtocolEnvelope envelope)
    {
        if (list == null || string.IsNullOrEmpty(list.ListId))
            return;
        if (envelope != null)
            EnsureSender(list.TeamId, envelope.SenderId);
        var existing = FindList(list.ListId);
        if (existing == null)
        {
            State.Lists.Add(list);
            return;
        }

        existing.Name = list.Name;
        existing.Description = list.Description;
        existing.ProjectId = list.ProjectId;
        existing.Archived = list.Archived;
        existing.OrderIndex = list.OrderIndex;
        existing.UpdatedUtc = list.UpdatedUtc;
    }

    private void ApplyListArchive(TaskList list, ProtocolEnvelope envelope)
    {
        if (list == null)
            return;
        if (envelope != null)
            EnsureSender(list.TeamId, envelope.SenderId);
        var existing = FindList(list.ListId);
        if (existing == null)
            return;
        existing.Archived = list.Archived;
        existing.UpdatedUtc = list.UpdatedUtc;
    }

    private void ApplyListReorder(ListReorderPayload payload, ProtocolEnvelope envelope)
    {
        if (payload?.ListIds == null)
            return;
        if (!string.IsNullOrEmpty(envelope.TeamId))
            EnsureSender(envelope.TeamId, envelope.SenderId);
        var index = 0;
        foreach (var listId in payload.ListIds)
        {
            var list = FindList(listId);
            if (list == null)
                continue;
            list.OrderIndex = index++;
            list.UpdatedUtc = _clock();
        }
    }
}
