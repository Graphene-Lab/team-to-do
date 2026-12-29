using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;
using TeamToDo.Core.Protocol;

namespace TeamToDo.Core.Services;

public sealed partial class TeamToDoService
{
    /// <summary>Teams the user takes part in, ordered by name.</summary>
    public IReadOnlyList<Team> Teams() => State.Teams.OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase).ToList();

    /// <summary>Members of a team.</summary>
    public IReadOnlyList<Membership> Members(string teamId) =>
        State.Memberships.Where(x => x.TeamId == teamId && x.Status != MembershipStatus.Removed)
            .OrderBy(x => x.Role).ThenBy(x => x.DisplayName).ToList();

    /// <summary>Creates a team; the creator becomes the owner (specification §7.1).</summary>
    public Team CreateTeam(string name, TeamMode mode, string color = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException(DomainError.TitleRequired);

        PermissionMatrix.Ensure(TeamAction.CreateTeam, new ActorContext { UserId = MeId });

        var team = new Team
        {
            Name = name.Trim(),
            OwnerId = MeId,
            Mode = mode,
            Color = string.IsNullOrWhiteSpace(color) ? TeamColors.Default : TeamColors.Normalize(color),
            CreatedUtc = _clock(),
            UpdatedUtc = _clock()
        };
        team.Policy = new TeamPolicy();

        State.Teams.Add(team);
        State.Memberships.Add(new Membership
        {
            TeamId = team.TeamId,
            UserId = MeId,
            PublicKey = State.Me?.PublicKey,
            DisplayName = State.Me?.DisplayName,
            Role = TeamRole.Owner,
            Status = MembershipStatus.Active,
            JoinedUtc = _clock()
        });

        team.InviteLink = BuildInviteLink(team);
        EnsureAgentMember(team);
        Persist();
        return team;
    }

    /// <summary>Updates the settings of a team. Only an owner or an admin can do it.</summary>
    public void UpdateTeam(string teamId, string name, TeamMode mode, string color, TeamPolicy policy)
    {
        var team = FindTeam(teamId) ?? throw new DomainException(DomainError.NotFound);
        PermissionMatrix.Ensure(TeamAction.RemoveMembers, ActorFor(team));
        if (!string.IsNullOrWhiteSpace(name))
            team.Name = name.Trim();
        team.Mode = mode;
        if (!string.IsNullOrWhiteSpace(color))
            team.Color = TeamColors.Normalize(color);
        if (policy != null)
            team.Policy = policy;
        team.UpdatedUtc = _clock();
        team.InviteLink = BuildInviteLink(team);
        Send(teamId, ActiveMembers(teamId).Select(x => x.UserId), Command.TeamUpsert, team);
        Persist();
    }

    /// <summary>Changes the display name of the user and updates the membership of every team.</summary>
    public void SetDisplayName(string name)
    {
        if (State.Me == null)
            throw new DomainException(DomainError.NotFound);

        State.Me.DisplayName = DisplayNames.Normalize(name);
        State.Me.UpdatedUtc = _clock();

        foreach (var membership in State.Memberships.Where(x =>
                     x.UserId == MeId && x.Status != MembershipStatus.Removed).ToList())
        {
            membership.DisplayName = State.Me.DisplayName;
            Send(membership.TeamId, ActiveMembers(membership.TeamId).Select(x => x.UserId),
                Command.MembershipChanged, new MembershipChangedPayload { Member = membership });
        }

        Persist();
    }

    /// <summary>
    /// Adds a contact read from a contact code or QR (or paired as the agent). A contact not in the
    /// address book yet gets our own contact card, so both sides know each other; adding a contact
    /// already known only refreshes it and sends nothing (a card already known is never answered,
    /// which stops the card exchange between two users after one round).
    /// </summary>
    public void AddContact(ContactCardPayload contact)
    {
        if (contact == null || string.IsNullOrWhiteSpace(contact.UserId) ||
            string.IsNullOrWhiteSpace(contact.PublicKey))
            throw new DomainException(DomainError.InvalidInvite);

        var isNew = State.KnownUsers.All(x => x.UserId != contact.UserId);
        var known = State.KnownUsers.FirstOrDefault(x => x.UserId == contact.UserId);
        if (known == null)
        {
            known = new UserProfile { UserId = contact.UserId };
            State.KnownUsers.Add(known);
        }

        known.PublicKey = contact.PublicKey;
        known.DisplayName = contact.DisplayName;
        known.UpdatedUtc = _clock();
        Persist();
        if (isNew)
            SendMyContactCard(contact.UserId, contact.PublicKey);
    }

    /// <summary>
    /// Sends my contact card to a contact: the recipient adds me to its address book and, only when
    /// I was not known there, answers with its own card. The card is kept in PendingContactCards and
    /// sent again until the recipient's app acknowledges it (or answers with its card): the router
    /// does not keep packets for a device that is off.
    /// </summary>
    private void SendMyContactCard(string toUserId, string publicKey)
    {
        if (string.IsNullOrWhiteSpace(toUserId) || toUserId == MeId || string.IsNullOrWhiteSpace(publicKey))
            return;

        var pending = State.PendingContactCards.FirstOrDefault(x => x.UserId == toUserId);
        if (pending == null)
        {
            pending = new PendingContactCard { UserId = toUserId, CreatedUtc = _clock() };
            State.PendingContactCards.Add(pending);
        }

        pending.PublicKey = publicKey;
        SendContactCard(pending);
    }

    private void SendContactCard(PendingContactCard pending)
    {
        pending.Attempts++;
        pending.LastSentUtc = _clock();
        if (Transport == null || string.IsNullOrWhiteSpace(MeId) || string.IsNullOrWhiteSpace(State.Me?.PublicKey))
            return;

        var card = new ContactCardPayload
        {
            UserId = MeId,
            DisplayName = State.Me.DisplayName,
            PublicKey = State.Me.PublicKey
        };
        var envelope = NewEnvelope(null).WithPayload(card);
        pending.LastMessageId = envelope.Id;
        Transport.Send(new ProtocolRecipient(pending.UserId, pending.PublicKey), Command.ContactCard, envelope);
    }

    /// <summary>
    /// Sends again the contact cards not acknowledged yet, on the same fast/slow schedule and with
    /// the same limits as a pending invitation; drops the ones that expired. Returns the number of
    /// cards attempted.
    /// </summary>
    public int RetryPendingContactCards(bool force = false)
    {
        if (State.PendingContactCards.Count == 0)
            return 0;

        var now = _clock();
        var attempted = 0;
        var changed = false;
        foreach (var pending in State.PendingContactCards.ToList())
        {
            if (pending.Attempts >= MaxInviteAttempts || now - pending.CreatedUtc > InviteMaxAge)
            {
                State.PendingContactCards.Remove(pending);
                changed = true;
                continue;
            }

            if (!force && pending.LastSentUtc != null &&
                now - pending.LastSentUtc.Value < (pending.Attempts < 10 ? InviteFastRetry : InviteSlowRetry))
                continue;

            SendContactCard(pending);
            attempted++;
            changed = true;
        }

        if (changed)
            Persist();
        return attempted;
    }

    /// <summary>
    /// Receives the contact card of another user: the sender is added to the address book when not
    /// known yet and only then answered with my own card. A card from a user already in the address
    /// book refreshes its data and is not answered — this is what stops the exchange (A adds B, B
    /// adds A and answers, A already knows B and stops).
    /// </summary>
    private void ApplyContactCard(ContactCardPayload card, ProtocolEnvelope envelope)
    {
        if (card == null || string.IsNullOrWhiteSpace(card.UserId) || string.IsNullOrWhiteSpace(envelope?.SenderId))
            return;
        if (card.UserId != envelope.SenderId || card.UserId == MeId)
            return;
        var key = string.IsNullOrWhiteSpace(card.PublicKey) ? envelope.SenderPublicKey : card.PublicKey;
        if (string.IsNullOrWhiteSpace(key))
            return;
        var name = string.IsNullOrWhiteSpace(card.DisplayName) ? envelope.SenderName : card.DisplayName;

        // The card arrived: the sender's retry can stop (the exchange itself is stopped below by the
        // dedup: a known contact is refreshed and never answered).
        State.PendingContactCards.RemoveAll(x => x.UserId == card.UserId);
        SendAck(envelope, true);

        var known = State.KnownUsers.FirstOrDefault(x => x.UserId == card.UserId);
        if (known != null)
        {
            known.PublicKey = key;
            if (!string.IsNullOrWhiteSpace(name))
                known.DisplayName = name;
            known.UpdatedUtc = _clock();
            return;
        }

        State.KnownUsers.Add(new UserProfile
        {
            UserId = card.UserId,
            DisplayName = name,
            PublicKey = key,
            UpdatedUtc = _clock()
        });
        SendMyContactCard(card.UserId, key);
    }

    /// <summary>Contacts known on this device.</summary>
    public IReadOnlyList<UserProfile> Contacts() =>
        State.KnownUsers.OrderBy(x => x.DisplayName ?? x.UserId, StringComparer.CurrentCultureIgnoreCase).ToList();

    /// <summary>
    /// Links the paired agent (PhoneMissionTool): adds it to the address book as a contact and as an
    /// active member of every team where the user is owner or admin, so tasks can be assigned to it.
    /// </summary>
    public void AddAgent(ContactCardPayload agent)
    {
        if (agent == null || string.IsNullOrWhiteSpace(agent.UserId) ||
            string.IsNullOrWhiteSpace(agent.PublicKey))
            throw new DomainException(DomainError.InvalidInvite);

        var name = string.IsNullOrWhiteSpace(agent.DisplayName) ? "Steward" : agent.DisplayName.Trim();
        AddContact(new ContactCardPayload
        {
            UserId = agent.UserId.Trim(),
            DisplayName = name,
            PublicKey = agent.PublicKey.Trim()
        });
        State.Settings.AgentUserId = agent.UserId.Trim();
        State.Settings.AgentName = name;

        foreach (var membership in State.Memberships.Where(x =>
                     x.UserId == MeId && x.Status == MembershipStatus.Active &&
                     x.Role is TeamRole.Owner or TeamRole.Admin).ToList())
            EnsureAgentMember(FindTeam(membership.TeamId));

        Persist();
    }

    /// <summary>Makes the paired agent an active member of the team and sends it the team state.</summary>
    private void EnsureAgentMember(Team team)
    {
        var agentId = State.Settings.AgentUserId;
        if (team == null || string.IsNullOrEmpty(agentId))
            return;

        var known = State.KnownUsers.FirstOrDefault(x => x.UserId == agentId);
        var membership = FindMembership(team.TeamId, agentId);
        if (membership == null)
        {
            membership = new Membership
            {
                TeamId = team.TeamId,
                UserId = agentId,
                PublicKey = known?.PublicKey,
                DisplayName = State.Settings.AgentName ?? known?.DisplayName,
                Role = TeamRole.Member,
                Status = MembershipStatus.Active,
                JoinedUtc = _clock()
            };
            State.Memberships.Add(membership);
        }
        else
        {
            membership.Status = MembershipStatus.Active;
            membership.PublicKey = known?.PublicKey ?? membership.PublicKey;
            membership.DisplayName = State.Settings.AgentName ?? membership.DisplayName;
            membership.JoinedUtc ??= _clock();
        }

        // The team first, then the membership that names the agent inside it, then the state snapshot.
        Send(team.TeamId, new[] { agentId }, Command.TeamUpsert, team);
        Send(team.TeamId, ActiveMembers(team.TeamId).Select(x => x.UserId), Command.MembershipChanged,
            new MembershipChangedPayload { Member = membership });
        SendSnapshot(team.TeamId, agentId);
        Notify(team.TeamId, new[] { team.OwnerId }, NotificationKind.NewTeamMember,
            NotificationEntityType.Team, team.TeamId, L.NewTeamMember,
            membership.DisplayName ?? agentId);
    }

    /// <summary>Invite link of a team (specification §4.2).</summary>
    public string GetInviteLink(string teamId)
    {
        var team = FindTeam(teamId) ?? throw new DomainException(DomainError.NotFound);
        if (string.IsNullOrEmpty(team.InviteLink))
            team.InviteLink = BuildInviteLink(team);
        return team.InviteLink;
    }

    /// <summary>
    /// Invite code of a team: it carries the owner's name and key, whoever builds it, because the
    /// joiner sends its TeamJoin to the owner. Built from the owner's membership, not from the
    /// caller's identity (an admin renaming the team must not produce a link addressed to itself).
    /// </summary>
    private string BuildInviteLink(Team team)
    {
        var owner = FindMembership(team.TeamId, team.OwnerId);
        var isOwner = team.OwnerId == MeId;
        return InviteLink.Create(team,
            owner?.DisplayName ?? (isOwner ? State.Me?.DisplayName : null),
            owner?.PublicKey ?? (isOwner ? State.Me?.PublicKey : null));
    }

    /// <summary>
    /// Joins a team through an invite code: the owner is added to the address book and receives the
    /// <see cref="Command.TeamJoin"/> command with the identity of the new member.
    /// </summary>
    public Team JoinTeam(string inviteCode)
    {
        var invite = InviteLink.Parse(inviteCode);
        var existing = FindTeam(invite.TeamId);
        if (existing != null)
        {
            var membership = Me(invite.TeamId);
            if (membership != null && membership.Status != MembershipStatus.Removed)
                throw new DomainException(DomainError.DuplicateMember);
        }

        var team = existing ?? new Team
        {
            TeamId = invite.TeamId,
            Name = invite.TeamName,
            OwnerId = invite.OwnerId,
            Mode = invite.Mode,
            Color = invite.Color,
            InviteLink = inviteCode,
            CreatedUtc = _clock()
        };
        team.UpdatedUtc = _clock();
        if (existing == null)
            State.Teams.Add(team);

        UpsertMembership(new Membership
        {
            TeamId = team.TeamId,
            UserId = invite.OwnerId,
            PublicKey = invite.OwnerPublicKey,
            DisplayName = invite.OwnerName,
            Role = TeamRole.Owner,
            Status = MembershipStatus.Active,
            JoinedUtc = _clock()
        });

        var me = new Membership
        {
            TeamId = team.TeamId,
            UserId = MeId,
            PublicKey = State.Me?.PublicKey,
            DisplayName = State.Me?.DisplayName,
            Role = TeamRole.Member,
            Status = MembershipStatus.Active,
            JoinedUtc = _clock()
        };
        UpsertMembership(me);

        Send(team.TeamId, new[] { invite.OwnerId }, Command.TeamJoin, new TeamJoinPayload { Team = team, Member = me });

        // The owner is a contact of the joiner like any other: the address book gets the owner and
        // our card is sent to it (a known owner is only refreshed, nothing is sent again).
        if (!string.IsNullOrWhiteSpace(invite.OwnerId) && !string.IsNullOrWhiteSpace(invite.OwnerPublicKey))
            AddContact(new ContactCardPayload
            {
                UserId = invite.OwnerId,
                DisplayName = invite.OwnerName,
                PublicKey = invite.OwnerPublicKey
            });

        Persist();
        return team;
    }

    /// <summary>Removes a member. The owner cannot be removed before nominating a new owner (§12.4).</summary>
    public void RemoveMember(string teamId, string userId)
    {
        var team = FindTeam(teamId) ?? throw new DomainException(DomainError.NotFound);
        PermissionMatrix.Ensure(TeamAction.RemoveMembers, ActorFor(team));

        var membership = FindMembership(teamId, userId);
        if (membership == null)
            throw new DomainException(DomainError.NotFound);
        if (membership.Role == TeamRole.Owner || team.OwnerId == userId)
            throw new DomainException(DomainError.OwnerCannotBeRemoved);

        membership.Status = MembershipStatus.Removed;
        State.PendingInvites.RemoveAll(x => x.TeamId == teamId && x.UserId == userId);
        RejectActiveAssignments(teamId, userId, "member-removed");

        Send(teamId, ActiveMembers(teamId).Select(x => x.UserId).Concat(new[] { userId }), Command.MembershipRemoved,
            new MembershipChangedPayload { Member = membership, Removed = true });
        Persist();
    }

    /// <summary>Changes the role of a member; transferring the owner role updates the owner of the team.</summary>
    public void SetRole(string teamId, string userId, TeamRole role)
    {
        var team = FindTeam(teamId) ?? throw new DomainException(DomainError.NotFound);
        PermissionMatrix.Ensure(TeamAction.RemoveMembers, ActorFor(team));
        var membership = FindMembership(teamId, userId) ?? throw new DomainException(DomainError.NotFound);

        if (membership.Role == TeamRole.Owner && role != TeamRole.Owner)
        {
            var newOwner = State.Memberships.FirstOrDefault(x =>
                x.TeamId == teamId && x.Role == TeamRole.Owner && x.UserId != userId &&
                x.Status == MembershipStatus.Active);
            if (newOwner == null)
                throw new DomainException(DomainError.TeamNeedsOwner);
            team.OwnerId = newOwner.UserId;
        }

        membership.Role = role;
        if (role == TeamRole.Owner)
            team.OwnerId = userId;

        Send(teamId, ActiveMembers(teamId).Select(x => x.UserId), Command.MembershipChanged,
            new MembershipChangedPayload { Member = membership });
        Persist();
    }

    private void RejectActiveAssignments(string teamId, string userId, string reason)
    {
        foreach (var task in State.Tasks.Where(x => x.TeamId == teamId))
        {
            foreach (var assignment in task.Assignments.Where(x =>
                         x.UserId == userId && x.State is AssignmentState.PendingAcceptance or AssignmentState.Accepted
                             or AssignmentState.InProgress or AssignmentState.Reopened))
            {
                assignment.State = AssignmentState.Rejected;
                assignment.RejectedUtc = _clock();
                assignment.RejectionReason = reason;
            }

            if (task.State is TaskState.PendingAcceptance or TaskState.Accepted or TaskState.InProgress &&
                TaskRules.ActiveAssignments(task).Count == 0 &&
                TaskStateMachine.CanTransition(task.State, TaskEvent.Cancel))
                TaskStateMachine.Apply(task, TaskEvent.Cancel, _clock());
        }
    }

    internal void UpsertMembership(Membership membership)
    {
        if (membership == null || string.IsNullOrEmpty(membership.TeamId) || string.IsNullOrEmpty(membership.UserId))
            return;
        var existing = FindMembership(membership.TeamId, membership.UserId);
        if (existing == null)
        {
            State.Memberships.Add(membership);
            return;
        }

        existing.PublicKey = membership.PublicKey ?? existing.PublicKey;
        existing.DisplayName = membership.DisplayName ?? existing.DisplayName;
        existing.Role = membership.Role;
        existing.Status = membership.Status;
        existing.JoinedUtc ??= membership.JoinedUtc;
    }

    // ---------------------------------------------------------------- incoming

    private void ApplyTeamUpsert(Team team, ProtocolEnvelope envelope)
    {
        if (team == null || string.IsNullOrEmpty(team.TeamId))
            return;

        var existing = FindTeam(team.TeamId);
        if (existing == null)
        {
            if (team.OwnerId != envelope.SenderId)
                throw new DomainException(DomainError.Forbidden);
            State.Teams.Add(team);
            existing = team;
        }
        else
        {
            EnsureSenderAdmin(team.TeamId, envelope.SenderId);
            existing.Name = team.Name;
            existing.Mode = team.Mode;
            existing.Color = team.Color;
            existing.Policy = team.Policy ?? existing.Policy;
            existing.UpdatedUtc = _clock();
        }

        if (FindMembership(existing.TeamId, envelope.SenderId) == null)
        {
            UpsertMembership(new Membership
            {
                TeamId = existing.TeamId,
                UserId = envelope.SenderId,
                PublicKey = envelope.SenderPublicKey,
                DisplayName = envelope.SenderName,
                Role = envelope.SenderId == existing.OwnerId ? TeamRole.Owner : TeamRole.Member,
                Status = MembershipStatus.Active,
                JoinedUtc = _clock()
            });
        }
    }

    private void ApplyTeamJoin(TeamJoinPayload payload, ProtocolEnvelope envelope)
    {
        if (payload?.Team == null || payload.Member == null)
            return;
        if (payload.Member.UserId != envelope.SenderId)
            throw new DomainException(DomainError.Forbidden);

        var team = FindTeam(payload.Team.TeamId);
        if (team == null)
        {
            // The owner receives the join of a user that joined through an invite link.
            if (payload.Team.OwnerId != MeId)
                throw new DomainException(DomainError.InvalidInvite);
            State.Teams.Add(payload.Team);
            UpsertMembership(new Membership
            {
                TeamId = payload.Team.TeamId,
                UserId = MeId,
                PublicKey = State.Me?.PublicKey,
                DisplayName = State.Me?.DisplayName,
                Role = TeamRole.Owner,
                Status = MembershipStatus.Active,
                JoinedUtc = _clock()
            });
            team = payload.Team;
        }

        var me = Me(team.TeamId);
        if (me == null || me.Status != MembershipStatus.Active)
            throw new DomainException(DomainError.Forbidden);

        payload.Member.Status = MembershipStatus.Active;
        payload.Member.JoinedUtc ??= _clock();
        UpsertMembership(payload.Member);

        var members = ActiveMembers(team.TeamId).Select(x => x.UserId).ToList();
        Send(team.TeamId, members, Command.MembershipChanged, new MembershipChangedPayload { Member = payload.Member });
        SendSnapshot(team.TeamId, payload.Member.UserId);
        Notify(team.TeamId, new[] { team.OwnerId }, NotificationKind.NewTeamMember,
            NotificationEntityType.Team, team.TeamId, L.NewTeamMember,
            payload.Member.DisplayName ?? payload.Member.UserId);
    }

    private void ApplyMembershipChanged(MembershipChangedPayload payload, ProtocolEnvelope envelope)
    {
        if (payload?.Member == null)
            return;
        var member = payload.Member;

        // A member can update its own name and key, but not its role or status.
        if (member.UserId == envelope.SenderId)
        {
            var self = FindMembership(member.TeamId, member.UserId);
            if (self == null)
                return;
            if (!string.IsNullOrWhiteSpace(member.DisplayName))
                self.DisplayName = member.DisplayName;
            if (!string.IsNullOrWhiteSpace(member.PublicKey))
                self.PublicKey = member.PublicKey;

            // The address book follows the member's new name, so the contact is renamed too.
            var known = State.KnownUsers.FirstOrDefault(x => x.UserId == member.UserId);
            if (known != null)
            {
                if (!string.IsNullOrWhiteSpace(member.DisplayName))
                    known.DisplayName = member.DisplayName;
                if (!string.IsNullOrWhiteSpace(member.PublicKey))
                    known.PublicKey = member.PublicKey;
            }

            return;
        }

        EnsureSenderAdmin(member.TeamId, envelope.SenderId);
        if (payload.Removed)
        {
            member.Status = MembershipStatus.Removed;
            UpsertMembership(member);
            RejectActiveAssignments(member.TeamId, member.UserId, "member-removed");
            return;
        }

        // The owner added me directly: my app accepts the invitation at once and acknowledges the
        // envelope, so the owner knows the team arrived and stops sending it again.
        if (member.UserId == MeId && member.Status == MembershipStatus.Invited)
        {
            member.Status = MembershipStatus.Active;
            member.JoinedUtc ??= _clock();
            UpsertMembership(member);
            SendAck(envelope, true);
            return;
        }

        UpsertMembership(member);
    }

    /// <summary>Sends the shared state of a team to a member, used on join and to restore a device.</summary>
    private void SendSnapshot(string teamId, string toUserId)
    {
        var payload = new SyncSnapshotPayload
        {
            Teams = State.Teams.Where(x => x.TeamId == teamId).ToList(),
            Projects = State.Projects.Where(x => x.TeamId == teamId).ToList(),
            Memberships = State.Memberships.Where(x => x.TeamId == teamId).ToList(),
            Lists = State.Lists.Where(x => x.TeamId == teamId).ToList(),
            Tasks = State.Tasks.Where(x => x.TeamId == teamId).ToList(),
            Templates = State.Templates.Where(x => x.TeamId == teamId).ToList(),
            ThankYouPoints = State.ThankYouPoints.Where(x => State.Tasks.Any(t => t.TaskId == x.TaskId && t.TeamId == teamId)).ToList()
        };
        SendTo(teamId, toUserId, Command.SyncSnapshot, payload);
    }

    /// <summary>Asks the members of the teams for a snapshot, used after the identity was restored.</summary>
    public int RequestSync()
    {
        // A reconnection is also the moment to send again the invitations still waiting for an answer.
        RetryPendingInvites(force: true);
        var sent = 0;
        foreach (var team in State.Teams)
        {
            var others = ActiveMembers(team.TeamId).Where(x => x.UserId != MeId).Select(x => x.UserId).ToList();
            if (others.Count == 0)
                continue;
            sent += Send(team.TeamId, others, Command.SyncRequest, new SyncRequestPayload
            {
                TeamIds = new List<string> { team.TeamId },
                FullSnapshot = true
            });
        }

        return sent;
    }

    private void AnswerSyncRequest(SyncRequestPayload payload, ProtocolEnvelope envelope)
    {
        var teams = payload?.TeamIds != null && payload.TeamIds.Count > 0
            ? payload.TeamIds
            : State.Teams.Select(x => x.TeamId).ToList();

        foreach (var teamId in teams)
        {
            var team = FindTeam(teamId);
            if (team == null)
                continue;
            var membership = FindMembership(teamId, envelope.SenderId);
            if (membership == null || membership.Status != MembershipStatus.Active)
                continue;
            SendSnapshot(teamId, envelope.SenderId);
        }
    }

    private void ApplySyncSnapshot(SyncSnapshotPayload payload, ProtocolEnvelope envelope)
    {
        if (payload == null)
            return;
        var sender = envelope?.SenderId;
        if (string.IsNullOrEmpty(sender))
            return;

        var memberships = payload.Memberships ?? new List<Membership>();
        var teams = payload.Teams ?? new List<Team>();

        foreach (var team in teams)
        {
            // The snapshot is accepted only for a team where the sender declares itself as an active member.
            var claim = memberships.FirstOrDefault(x => x.TeamId == team.TeamId && x.UserId == sender &&
                                                        x.Status == MembershipStatus.Active);
            if (claim == null)
                continue;

            var existing = FindTeam(team.TeamId);
            if (existing == null)
            {
                State.Teams.Add(team);
                // The sender's own membership goes in with the team: without it the membership and
                // task loops below would reject the whole snapshot when it arrives before TeamUpsert.
                UpsertMembership(claim);
                continue;
            }

            existing.Name = team.Name;
            existing.Mode = team.Mode;
            existing.Color = team.Color;
            existing.Policy = team.Policy ?? existing.Policy;
            existing.UpdatedUtc = _clock();
        }

        foreach (var membership in memberships)
        {
            if (FindTeam(membership.TeamId) == null || !IsMember(membership.TeamId, sender))
                continue;
            // A snapshot built before my acceptance still carries me as invited: my acceptance wins.
            if (membership.UserId == MeId && membership.Status == MembershipStatus.Invited &&
                FindMembership(membership.TeamId, MeId)?.Status == MembershipStatus.Active)
                continue;
            UpsertMembership(membership);
        }

        foreach (var project in payload.Projects ?? new List<Project>())
            if (IsMember(project.TeamId, sender))
                ApplyProjectUpsert(project, null);
        foreach (var list in payload.Lists ?? new List<TaskList>())
            if (IsMember(list.TeamId, sender))
                ApplyListUpsert(list, null);
        foreach (var task in payload.Tasks ?? new List<TaskItem>())
            if (IsMember(task.TeamId, sender))
                ApplyTaskUpsert(task, null);
        foreach (var template in payload.Templates ?? new List<Template>())
            if (IsMember(template.TeamId, sender))
                ApplyTemplate(template, null);
        foreach (var point in payload.ThankYouPoints ?? new List<ThankYouPoint>())
        {
            var task = FindTask(point.TaskId);
            if (task != null && IsMember(task.TeamId, sender))
                ApplyThankYou(point, null);
        }
    }

    private bool IsMember(string teamId, string userId)
    {
        var membership = FindMembership(teamId, userId);
        return membership != null && membership.Status == MembershipStatus.Active;
    }
}
