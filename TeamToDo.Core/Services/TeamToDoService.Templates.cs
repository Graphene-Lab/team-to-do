using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;
using TeamToDo.Core.Protocol;

namespace TeamToDo.Core.Services;

public sealed partial class TeamToDoService
{
    /// <summary>Templates available to the user in a team (specification §4.13).</summary>
    public IReadOnlyList<Template> Templates(string teamId) =>
        State.Templates.Where(x => x.TeamId == teamId && (x.IsShared || x.CreatedBy == MeId))
            .OrderBy(x => x.Name).ToList();

    /// <summary>Creates or updates a template.</summary>
    public Template SaveTemplate(string teamId, string name, IEnumerable<TemplateTaskPayload> payload,
        bool shared = true, bool exportable = true, string templateId = null)
    {
        EnsureActiveMember(teamId);
        var team = FindTeam(teamId) ?? throw new DomainException(DomainError.NotFound);
        var actor = ActorFor(team);
        if (!actor.IsOwnerOrAdmin && !actor.Policy.MembersCanCreateTask)
            throw new DomainException(DomainError.Forbidden);
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException(DomainError.TitleRequired);

        var template = templateId == null ? null : State.Templates.FirstOrDefault(x => x.TemplateId == templateId);
        if (template == null)
        {
            template = new Template { TeamId = teamId, CreatedBy = MeId };
            State.Templates.Add(template);
        }

        template.Name = name.Trim();
        template.IsShared = shared;
        template.Exportable = exportable;
        template.TaskPayload = payload?.ToList() ?? new List<TemplateTaskPayload>();

        // A private template stays on the device of its creator.
        if (shared)
            Send(teamId, ActiveMembers(teamId).Select(x => x.UserId), Command.TemplateUpsert, template);
        Persist();
        return template;
    }

    /// <summary>Creates the tasks of a template in a list.</summary>
    public IReadOnlyList<TaskItem> CreateFromTemplate(string teamId, string listId, string templateId,
        IEnumerable<string> assigneeIds = null, DateTime? dueAt = null)
    {
        var template = State.Templates.FirstOrDefault(x => x.TemplateId == templateId)
                       ?? throw new DomainException(DomainError.NotFound);
        var team = FindTeam(teamId) ?? throw new DomainException(DomainError.NotFound);
        var actor = ActorFor(team);
        actor.TemplateIsShared = template.IsShared;
        actor.IsTemplateCreator = template.CreatedBy == MeId;
        PermissionMatrix.Ensure(TeamAction.UseTemplate, actor);

        var created = new List<TaskItem>();
        foreach (var payload in template.TaskPayload)
        {
            var task = CreateTask(teamId, listId, payload.Title, payload.Description, dueAt, payload.Priority,
                assigneeIds, payload.Checklist.Select(x => new SubtaskDraft(x, false)), payload.Reminders);
            created.Add(task);
        }

        return created;
    }

    /// <summary>Serialises a template so it can be shared with another member (specification §4.13).</summary>
    public string ExportTemplate(string templateId)
    {
        var template = State.Templates.FirstOrDefault(x => x.TemplateId == templateId)
                       ?? throw new DomainException(DomainError.NotFound);
        if (!template.Exportable || !template.IsShared && template.CreatedBy != MeId)
            throw new DomainException(DomainError.Forbidden);
        return ProtocolJson.Serialize(template);
    }

    /// <summary>Imports a template exported by another member.</summary>
    public Template ImportTemplate(string teamId, string json)
    {
        EnsureActiveMember(teamId);
        var template = ProtocolJson.Deserialize<Template>(json) ?? throw new DomainException(DomainError.InvalidInvite);
        template.TemplateId = Ids.New();
        template.TeamId = teamId;
        template.CreatedBy = MeId;
        State.Templates.Add(template);
        Send(teamId, ActiveMembers(teamId).Select(x => x.UserId), Command.TemplateUpsert, template);
        Persist();
        return template;
    }

    /// <summary>Broadcast message of an owner or admin (specification §7.8).</summary>
    public BroadcastMessage Broadcast(string teamId, string body)
    {
        EnsureActiveMember(teamId);
        var team = FindTeam(teamId) ?? throw new DomainException(DomainError.NotFound);
        PermissionMatrix.Ensure(TeamAction.SendBroadcast, ActorFor(team));
        if (string.IsNullOrWhiteSpace(body))
            throw new DomainException(DomainError.TitleRequired);

        var message = new BroadcastMessage
        {
            TeamId = teamId,
            SenderId = MeId,
            Body = body.Trim(),
            CreatedUtc = _clock()
        };
        State.Broadcasts.Insert(0, message);

        var members = ActiveMembers(teamId).Select(x => x.UserId).ToList();
        Send(teamId, members, Command.BroadcastPost, message);
        Notify(teamId, members.Where(x => x != MeId), NotificationKind.BroadcastMessage,
            NotificationEntityType.Broadcast, message.MessageId, L.BroadcastMessage, message.Body);
        Persist();
        return message;
    }

    /// <summary>Broadcast messages of a team, newest first.</summary>
    public IReadOnlyList<BroadcastMessage> Broadcasts(string teamId) =>
        State.Broadcasts.Where(x => x.TeamId == teamId).OrderByDescending(x => x.CreatedUtc).ToList();

    // ---------------------------------------------------------------- incoming

    private void ApplyTemplate(Template template, ProtocolEnvelope envelope)
    {
        if (template == null || string.IsNullOrEmpty(template.TemplateId))
            return;
        if (envelope != null)
            EnsureSender(template.TeamId, envelope.SenderId);
        var existing = State.Templates.FirstOrDefault(x => x.TemplateId == template.TemplateId);
        if (existing == null)
        {
            State.Templates.Add(template);
            return;
        }

        existing.Name = template.Name;
        existing.IsShared = template.IsShared;
        existing.Exportable = template.Exportable;
        existing.TaskPayload = template.TaskPayload;
    }

    private void ApplyBroadcast(BroadcastMessage message, ProtocolEnvelope envelope)
    {
        if (message == null || State.Broadcasts.Any(x => x.MessageId == message.MessageId))
            return;
        if (envelope != null)
            EnsureSenderAdmin(message.TeamId, envelope.SenderId);
        State.Broadcasts.Insert(0, message);
        Notifications.Raise(MeId, NotificationKind.BroadcastMessage, NotificationEntityType.Broadcast,
            message.MessageId, message.TeamId, L.BroadcastMessage, message.Body);
    }
}
