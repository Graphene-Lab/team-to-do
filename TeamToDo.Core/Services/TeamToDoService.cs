using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;
using TeamToDo.Core.Protocol;

namespace TeamToDo.Core.Services;

/// <summary>
/// Application service: owns the state, applies the domain rules and exchanges the protocol commands
/// with the other members of the teams through the cloud router.
/// </summary>
public sealed partial class TeamToDoService : IDisposable
{
    private readonly Func<DateTime> _clock;

    public TeamToDoService(IStateStore store, Localizer texts = null, Func<DateTime> clock = null,
        IEmailSender emailSender = null)
    {
        Store = store ?? throw new ArgumentNullException(nameof(store));
        Texts = texts ?? new Localizer();
        _clock = clock ?? (() => DateTime.UtcNow);
        State = store.Load() ?? new TeamToDoState();
        Texts.Language = State.Settings.Language;
        Notifications = new NotificationCenter(State, Texts, emailSender, _clock);
        Reminders = new ReminderScheduler(_clock);
    }

    /// <summary>Persistent state of the device.</summary>
    public TeamToDoState State { get; }

    /// <summary>Localisation of the user interface and of the notifications.</summary>
    public Localizer Texts { get; }

    /// <summary>Persistence layer.</summary>
    public IStateStore Store { get; }

    /// <summary>Notification centre.</summary>
    public NotificationCenter Notifications { get; }

    /// <summary>Reminder engine.</summary>
    public ReminderScheduler Reminders { get; }

    /// <summary>Transport of the protocol, null until <see cref="Connect"/> is called.</summary>
    public IProtocolTransport Transport { get; private set; }

    /// <summary>Raised when the state changes and the user interface must be refreshed.</summary>
    public event Action Changed;

    /// <summary>Raised with a localised message when an operation fails.</summary>
    public event Action<string> ErrorRaised;

    /// <summary>Raised when a command of another user could not be applied.</summary>
    public event Action<string, DomainException> CommandRejected;

    /// <summary>Local user id.</summary>
    public string MeId => State.Me?.UserId;

    /// <summary>True when the router connection is up.</summary>
    public bool IsConnected => Transport?.IsConnected == true;

    /// <summary>Binds the service to a transport and initialises the local profile.</summary>
    public void Connect(IProtocolTransport transport, string displayName = null)
    {
        if (transport == null)
            throw new ArgumentNullException(nameof(transport));

        if (Transport != null)
        {
            Transport.Received -= OnReceived;
            Transport.Dispose();
        }

        Transport = transport;
        Transport.Received += OnReceived;
        while (_pending.TryDequeue(out _))
        {
            // a new connection starts with an empty queue
        }

        State.Me ??= new UserProfile();
        State.Me.UserId = transport.UserId;
        State.Me.PublicKey = transport.PublicKey;
        if (!string.IsNullOrWhiteSpace(displayName))
            State.Me.DisplayName = displayName;
        State.Me.Locale = State.Settings.Language;
        State.Me.UpdatedUtc = _clock();

        Persist();
        Changed?.Invoke();
    }

    /// <summary>Changes the interface language and persists the choice.</summary>
    public void SetLanguage(Language language)
    {
        State.Settings.Language = language;
        Texts.Language = language;
        if (State.Me != null)
            State.Me.Locale = language;
        Persist();
        Changed?.Invoke();
    }

    /// <summary>Saves the state and notifies the user interface.</summary>
    internal void Persist(bool notify = true)
    {
        Store.Save(State);
        if (notify)
            Changed?.Invoke();
    }

    /// <summary>Persists the settings changed by the user interface.</summary>
    public void SaveSettings() => Persist();

    internal void RaiseError(DomainException exception)
    {
        ErrorRaised?.Invoke(Texts.GetError(exception));
    }

    // ---------------------------------------------------------------- lookup helpers

    internal Team FindTeam(string teamId) => State.Teams.FirstOrDefault(x => x.TeamId == teamId);

    internal TaskItem FindTask(string taskId) => State.Tasks.FirstOrDefault(x => x.TaskId == taskId);

    internal TaskList FindList(string listId) => State.Lists.FirstOrDefault(x => x.ListId == listId);

    internal Membership FindMembership(string teamId, string userId) =>
        State.Memberships.FirstOrDefault(x => x.TeamId == teamId && x.UserId == userId);

    internal Membership Me(string teamId) => FindMembership(teamId, MeId);

    internal IReadOnlyList<Membership> ActiveMembers(string teamId) =>
        State.Memberships.Where(x => x.TeamId == teamId && x.Status == MembershipStatus.Active).ToList();

    internal TeamPolicy PolicyFor(string teamId) => FindTeam(teamId)?.Policy ?? new TeamPolicy();

    internal void EnsureActiveMember(string teamId)
    {
        var membership = Me(teamId);
        if (membership == null || membership.Status != MembershipStatus.Active)
            throw new DomainException(DomainError.TaskNotAccessible);
    }

    internal ActorContext ActorFor(TaskItem task)
    {
        var membership = Me(task.TeamId);
        return new ActorContext
        {
            UserId = MeId,
            Role = membership?.Role ?? TeamRole.Member,
            IsRequester = task.CreatedBy == MeId,
            IsAssignee = task.Assignments.Any(x => x.UserId == MeId && x.State != AssignmentState.Rejected),
            IsListCreator = FindList(task.ListId)?.CreatedBy == MeId,
            HasTaskAccess = membership?.Status == MembershipStatus.Active,
            EmployeeMode = State.Settings?.Mode == UserMode.Employee,
            Policy = PolicyFor(task.TeamId)
        };
    }

    internal ActorContext ActorFor(Team team)
    {
        var membership = Me(team.TeamId);
        return new ActorContext
        {
            UserId = MeId,
            Role = membership?.Role ?? TeamRole.Member,
            HasTaskAccess = membership?.Status == MembershipStatus.Active,
            EmployeeMode = State.Settings?.Mode == UserMode.Employee,
            Policy = team.Policy ?? new TeamPolicy()
        };
    }

    internal TaskAssignment MyAssignment(TaskItem task) =>
        task.Assignments.FirstOrDefault(x => x.UserId == MeId && x.State != AssignmentState.Rejected);

    // ---------------------------------------------------------------- protocol helpers

    internal ProtocolEnvelope NewEnvelope(string teamId)
    {
        return new ProtocolEnvelope
        {
            TeamId = teamId,
            SenderId = MeId,
            SenderName = State.Me?.DisplayName,
            SenderPublicKey = State.Me?.PublicKey
        };
    }

    internal int Send(string teamId, IEnumerable<string> userIds, Command command, object payload)
    {
        if (Transport == null || userIds == null)
            return 0;

        var sent = 0;
        foreach (var userId in userIds.Where(x => !string.IsNullOrEmpty(x) && x != MeId).Distinct())
        {
            var membership = FindMembership(teamId, userId);
            if (string.IsNullOrEmpty(membership?.PublicKey))
                continue;
            var envelope = NewEnvelope(teamId).WithPayload(payload);
            if (Transport.Send(new ProtocolRecipient(userId, membership.PublicKey), command, envelope))
                sent++;
        }

        return sent;
    }

    internal void SendTo(string teamId, string userId, Command command, object payload)
    {
        if (!string.IsNullOrEmpty(userId))
            Send(teamId, new[] { userId }, command, payload);
    }

    /// <summary>Creates a notification locally or on the device of another member.</summary>
    internal void Notify(string teamId, IEnumerable<string> userIds, NotificationKind kind,
        NotificationEntityType entityType, string entityId, string messageKey, params string[] args)
    {
        foreach (var userId in (userIds ?? Array.Empty<string>()).Where(x => !string.IsNullOrEmpty(x)).Distinct())
        {
            if (userId == MeId)
            {
                Notifications.Raise(userId, kind, entityType, entityId, teamId, messageKey, args);
                continue;
            }

            SendTo(teamId, userId, Command.NotificationPush, new NotificationPushPayload
            {
                RecipientId = userId,
                Kind = kind,
                EntityType = entityType,
                EntityId = entityId,
                TeamId = teamId,
                MessageKey = messageKey,
                MessageArgs = args?.ToList() ?? new List<string>()
            });
        }
    }

    /// <summary>Records an audit entry and keeps the state consistent.</summary>
    internal void Audit(TaskItem task, string action, string oldValue = null, string newValue = null,
        string note = null)
    {
        TaskRules.AddHistory(task, MeId, action, oldValue, newValue, note, _clock());
        task.UpdatedUtc = _clock();
    }

    // ---------------------------------------------------------------- incoming commands

    private readonly System.Collections.Concurrent.ConcurrentQueue<(Command Command, ProtocolEnvelope Envelope)> _pending = new();

    // Commands received for a task not known yet (a command can overtake the TaskUpsert that
    // introduces the task): kept bounded and replayed when the task arrives.
    private readonly List<(string TaskId, Command Command, ProtocolEnvelope Envelope)> _orphans = new();

    /// <summary>Keeps a command whose task is not known yet, so it is applied when the task arrives.</summary>
    internal bool HoldOrphan(string taskId, Command command, ProtocolEnvelope envelope)
    {
        if (string.IsNullOrEmpty(taskId) || envelope == null)
            return false;
        if (_orphans.Count >= 64)
            _orphans.RemoveAt(0);
        _orphans.Add((taskId, command, envelope));
        Diag.Log($"held {command} for unknown task {taskId}");
        return true;
    }

    /// <summary>Applies in arrival order the commands held for a task that has just arrived.</summary>
    private void ReplayOrphans(string taskId)
    {
        if (string.IsNullOrEmpty(taskId))
            return;
        var matches = _orphans.Where(x => x.TaskId == taskId).ToList();
        if (matches.Count == 0)
            return;
        _orphans.RemoveAll(x => x.TaskId == taskId);
        foreach (var item in matches)
        {
            try
            {
                Apply(item.Command, item.Envelope);
            }
            catch (DomainException exception)
            {
                Diag.Log($"rejected held {item.Command} from {item.Envelope.SenderId}: {exception.Error}");
                CommandRejected?.Invoke(item.Envelope.SenderId, exception);
                SendAck(item.Envelope, false, exception.Error);
            }
            catch (Exception exception)
            {
                Diag.Log($"failed held {item.Command} from {item.Envelope.SenderId}: {exception}");
            }
        }
    }

    /// <summary>
    /// Receives a command from the network. The envelope is queued: the state is modified only by
    /// <see cref="ProcessPending"/> (or <see cref="Tick()"/>), so every mutation happens on the caller
    /// thread and the state is never changed concurrently.
    /// </summary>
    private void OnReceived(Command command, ProtocolEnvelope envelope, string senderId)
    {
        if (envelope == null || string.IsNullOrEmpty(envelope.SenderId))
            return;
        if (envelope.SenderId == MeId)
            return;
        Diag.Log($"queue {command} from {envelope.SenderId}");
        _pending.Enqueue((command, envelope));
    }

    /// <summary>Applies the commands received from the network. Returns the number of commands applied.</summary>
    public int ProcessPending()
    {
        var applied = 0;
        while (_pending.TryDequeue(out var item))
        {
            var envelope = item.Envelope;
            if (!State.MarkProcessed(envelope.Id))
                continue;

            try
            {
                Apply(item.Command, envelope);
                applied++;
                Diag.Log($"applied {item.Command} from {envelope.SenderId}");
            }
            catch (DomainException exception)
            {
                Diag.Log($"rejected {item.Command} from {envelope.SenderId}: {exception.Error}");
                CommandRejected?.Invoke(envelope.SenderId, exception);
                SendAck(envelope, false, exception.Error);
            }
            catch (Exception exception)
            {
                Diag.Log($"failed {item.Command} from {envelope.SenderId}: {exception}");
                CommandRejected?.Invoke(envelope.SenderId,
                    new DomainException(DomainError.InvalidTransition, exception.Message));
            }
        }

        if (applied > 0)
            Persist();
        return applied;
    }

    private void SendAck(ProtocolEnvelope envelope, bool ok, DomainError? error = null, string detail = null)
    {
        if (string.IsNullOrEmpty(envelope.SenderPublicKey))
            return;
        var reply = NewEnvelope(envelope.TeamId).WithPayload(new AckPayload
        {
            MessageId = envelope.Id,
            Ok = ok,
            Error = error,
            Detail = detail
        });
        reply.ReplyTo = envelope.Id;
        Transport?.Send(new ProtocolRecipient(envelope.SenderId, envelope.SenderPublicKey), Command.Ack, reply);
    }

    private void Apply(Command command, ProtocolEnvelope envelope)
    {
        switch (command)
        {
            case Command.Hello:
                ApplyHello(envelope);
                break;
            case Command.HelloAck:
                ApplyHello(envelope);
                break;
            case Command.TeamUpsert:
                ApplyTeamUpsert(envelope.PayloadAs<Team>(), envelope);
                break;
            case Command.TeamJoin:
                ApplyTeamJoin(envelope.PayloadAs<TeamJoinPayload>(), envelope);
                break;
            case Command.MembershipChanged:
                ApplyMembershipChanged(envelope.PayloadAs<MembershipChangedPayload>(), envelope);
                break;
            case Command.MembershipRemoved:
                ApplyMembershipChanged(envelope.PayloadAs<MembershipChangedPayload>(), envelope);
                break;
            case Command.ProjectUpsert:
                ApplyProjectUpsert(envelope.PayloadAs<Project>(), envelope);
                break;
            case Command.ListUpsert:
                ApplyListUpsert(envelope.PayloadAs<TaskList>(), envelope);
                break;
            case Command.ListArchive:
                ApplyListArchive(envelope.PayloadAs<TaskList>(), envelope);
                break;
            case Command.ListReorder:
                ApplyListReorder(envelope.PayloadAs<ListReorderPayload>(), envelope);
                break;
            case Command.TaskUpsert:
                ApplyTaskUpsert(envelope.PayloadAs<TaskItem>(), envelope);
                break;
            case Command.TaskAssign:
                ApplyTaskUpsert(envelope.PayloadAs<TaskItem>(), envelope);
                break;
            case Command.TaskAccept:
            case Command.TaskReject:
            case Command.TaskStart:
            case Command.TaskComplete:
            case Command.TaskApprove:
            case Command.TaskRejectCompletion:
            case Command.TaskReopen:
            case Command.TaskCancel:
            case Command.TaskArchive:
                ApplyTaskCommand(command, envelope.PayloadAs<TaskActionPayload>(), envelope);
                break;
            case Command.TaskTransfer:
                ApplyTaskTransfer(envelope.PayloadAs<TaskTransferPayload>(), envelope);
                break;
            case Command.TaskDueDateChanged:
                ApplyDueDateChanged(envelope.PayloadAs<DueDateChangedPayload>(), envelope);
                break;
            case Command.CommentAdd:
                ApplyComment(envelope.PayloadAs<Comment>(), envelope);
                break;
            case Command.AttachmentAdd:
                ApplyAttachment(envelope.PayloadAs<Attachment>(), envelope);
                break;
            case Command.VoiceNoteAdd:
                ApplyVoiceNote(envelope.PayloadAs<VoiceNote>(), envelope);
                break;
            case Command.SubtaskUpsert:
                ApplySubtask(envelope.PayloadAs<Subtask>(), envelope);
                break;
            case Command.StopwatchUpdate:
                ApplyStopwatch(envelope.PayloadAs<StopwatchPayload>(), envelope);
                break;
            case Command.ReminderSet:
                ApplyReminders(envelope.PayloadAs<TaskItem>(), envelope);
                break;
            case Command.NotificationPush:
                ApplyNotificationPush(envelope.PayloadAs<NotificationPushPayload>());
                break;
            case Command.NotificationAck:
                Notifications.MarkAllRead(MeId);
                break;
            case Command.TemplateUpsert:
                ApplyTemplate(envelope.PayloadAs<Template>(), envelope);
                break;
            case Command.BroadcastPost:
                ApplyBroadcast(envelope.PayloadAs<BroadcastMessage>(), envelope);
                break;
            case Command.ThankYouPost:
                ApplyThankYou(envelope.PayloadAs<ThankYouPoint>(), envelope);
                break;
            case Command.DirectMessage:
                ApplyDirectMessage(envelope.PayloadAs<DirectMessage>(), envelope);
                break;
            case Command.ContactCard:
                ApplyContactCard(envelope.PayloadAs<ContactCardPayload>(), envelope);
                break;
            case Command.SyncRequest:
                AnswerSyncRequest(envelope.PayloadAs<SyncRequestPayload>(), envelope);
                break;
            case Command.SyncSnapshot:
                ApplySyncSnapshot(envelope.PayloadAs<SyncSnapshotPayload>(), envelope);
                break;
            case Command.Ack:
                ApplyAck(envelope.PayloadAs<AckPayload>(), envelope);
                break;
            case Command.Error:
                break;
            default:
                throw new DomainException(DomainError.InvalidTransition, command.ToString());
        }
    }

    private void ApplyHello(ProtocolEnvelope envelope)
    {
        if (string.IsNullOrEmpty(envelope.SenderId))
            return;
        var known = State.KnownUsers.FirstOrDefault(x => x.UserId == envelope.SenderId);
        if (known == null)
        {
            known = new UserProfile { UserId = envelope.SenderId };
            State.KnownUsers.Add(known);
        }

        known.PublicKey = envelope.SenderPublicKey ?? known.PublicKey;
        known.DisplayName = envelope.SenderName ?? known.DisplayName;
    }

    private void ApplyNotificationPush(NotificationPushPayload payload)
    {
        if (payload == null || payload.RecipientId != MeId)
            return;
        Notifications.Raise(MeId, payload.Kind, payload.EntityType, payload.EntityId, payload.TeamId,
            payload.MessageKey, payload.MessageArgs?.ToArray() ?? Array.Empty<string>());
    }

    /// <summary>Detaches the transport without touching the local data.</summary>
    public void Disconnect()
    {
        if (Transport == null)
            return;
        Transport.Received -= OnReceived;
        Transport.Dispose();
        Transport = null;
    }

    /// <summary>Clears every local datum, keeping the application usable.</summary>
    public void Reset()
    {
        Disconnect();
        State.Me = null;
        State.Teams.Clear();
        State.Memberships.Clear();
        State.Projects.Clear();
        State.Lists.Clear();
        State.Tasks.Clear();
        State.Templates.Clear();
        State.Notifications.Clear();
        State.ThankYouPoints.Clear();
        State.Broadcasts.Clear();
        State.DirectMessages.Clear();
        State.PendingInvites.Clear();
        State.PendingContactCards.Clear();
        State.KnownUsers.Clear();
        State.ProcessedMessages.Clear();
        State.Settings = new AppSettings();
        Persist();
    }

    public void Dispose()
    {
        Disconnect();
    }
}
