using TeamToDo.Core.Domain;
using TeamToDo.Core.Protocol;

namespace TeamToDo.Core.Services;

public sealed partial class TeamToDoService
{
    /// <summary>Projects of a team.</summary>
    public IReadOnlyList<Project> Projects(string teamId) =>
        State.Projects.Where(project => project.TeamId == teamId)
            .OrderBy(project => project.Name, StringComparer.CurrentCultureIgnoreCase).ToList();

    /// <summary>Project by identifier.</summary>
    public Project Project(string projectId) =>
        State.Projects.FirstOrDefault(project => project.ProjectId == projectId);

    /// <summary>Creates a project; the creator becomes its manager when no manager is given.</summary>
    public Project CreateProject(string teamId, string name, string code = null, string managerId = null,
        DateTime? startAt = null, DateTime? dueAt = null, string color = null)
    {
        EnsureActiveMember(teamId);
        var team = FindTeam(teamId) ?? throw new DomainException(DomainError.NotFound);
        var actor = ActorFor(team);
        if (!actor.IsOwnerOrAdmin && !actor.Policy.MembersCanCreateProject)
            throw new DomainException(DomainError.Forbidden);
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException(DomainError.TitleRequired);
        if (startAt != null && dueAt != null && startAt > dueAt)
            throw new DomainException(DomainError.InvalidPeriod);

        var project = new Project
        {
            TeamId = teamId,
            Name = name.Trim(),
            Code = code,
            ManagerId = string.IsNullOrWhiteSpace(managerId) ? MeId : managerId,
            Status = ProjectStatus.Active,
            StartAt = startAt?.ToUniversalTime(),
            DueAt = dueAt?.ToUniversalTime(),
            Color = string.IsNullOrWhiteSpace(color) ? "#4A90E2" : color,
            CreatedUtc = _clock(),
            UpdatedUtc = _clock()
        };

        State.Projects.Add(project);
        Send(teamId, ActiveMembers(teamId).Select(member => member.UserId), Command.ProjectUpsert, project);
        Persist();
        return project;
    }

    /// <summary>Updates a project; the owner, an admin or the project manager can do it.</summary>
    public void UpdateProject(string projectId, string name = null, string code = null, string managerId = null,
        ProjectStatus? status = null, DateTime? startAt = null, DateTime? dueAt = null, string color = null)
    {
        var project = Project(projectId) ?? throw new DomainException(DomainError.NotFound);
        EnsureActiveMember(project.TeamId);
        var team = FindTeam(project.TeamId) ?? throw new DomainException(DomainError.NotFound);
        var actor = ActorFor(team);
        if (!actor.IsOwnerOrAdmin && project.ManagerId != MeId)
            throw new DomainException(DomainError.Forbidden);

        if (!string.IsNullOrWhiteSpace(name))
            project.Name = name.Trim();
        if (code != null)
            project.Code = code;
        if (!string.IsNullOrWhiteSpace(managerId))
            project.ManagerId = managerId;
        if (status != null)
            project.Status = status.Value;
        if (startAt != null)
            project.StartAt = startAt.Value.ToUniversalTime();
        if (dueAt != null)
            project.DueAt = dueAt.Value.ToUniversalTime();
        if (color != null)
            project.Color = color;
        if (project.StartAt != null && project.DueAt != null && project.StartAt > project.DueAt)
            throw new DomainException(DomainError.InvalidPeriod);

        project.UpdatedUtc = _clock();
        Send(project.TeamId, ActiveMembers(project.TeamId).Select(member => member.UserId),
            Command.ProjectUpsert, project);
        Persist();
    }

    /// <summary>Report of a project.</summary>
    public ProjectReport ProjectReport(string projectId)
    {
        var project = Project(projectId) ?? throw new DomainException(DomainError.NotFound);
        var listIds = State.Lists.Where(list => list.ProjectId == projectId)
            .Select(list => list.ListId).ToHashSet();
        var tasks = State.Tasks.Where(task => listIds.Contains(task.ListId)).ToList();
        return Reports.Project(project, tasks, _clock());
    }

    /// <summary>Report of the members of a team.</summary>
    public IReadOnlyList<PersonReport> PeopleReport(string teamId)
    {
        EnsureActiveMember(teamId);
        var tasks = State.Tasks.Where(task => task.TeamId == teamId).ToList();
        return Reports.People(ActiveMembers(teamId), tasks, _clock());
    }

    // ---------------------------------------------------------------- incoming

    private void ApplyProjectUpsert(Project project, ProtocolEnvelope envelope)
    {
        if (project == null || string.IsNullOrEmpty(project.ProjectId))
            return;

        if (envelope != null)
            EnsureSender(project.TeamId, envelope.SenderId);
        var existing = Project(project.ProjectId);
        if (existing == null)
        {
            State.Projects.Add(project);
            return;
        }

        existing.Name = project.Name;
        existing.Code = project.Code;
        existing.Description = project.Description;
        existing.ManagerId = project.ManagerId;
        existing.Status = project.Status;
        existing.StartAt = project.StartAt;
        existing.DueAt = project.DueAt;
        existing.Color = project.Color;
        existing.UpdatedUtc = project.UpdatedUtc;
    }
}
