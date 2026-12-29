using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;
using TeamToDo.Core.Protocol;

namespace TeamToDo.Core.Services;

public sealed partial class TeamToDoService
{
    private static readonly TimeSpan InviteFastRetry = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan InviteSlowRetry = TimeSpan.FromMinutes(10);

    /// <summary>Attempts after which an invitation nobody acknowledged is withdrawn.</summary>
    public const int MaxInviteAttempts = 50;

    /// <summary>Age after which an invitation nobody acknowledged is withdrawn.</summary>
    public static readonly TimeSpan InviteMaxAge = TimeSpan.FromHours(12);

    /// <summary>Contacts known on this device that are not members of the team yet (nor invited).</summary>
    public IReadOnlyList<UserProfile> AddableContacts(string teamId)
    {
        return State.KnownUsers
            .Where(x => !string.IsNullOrEmpty(x.PublicKey) && x.UserId != MeId &&
                        State.Memberships.All(m => m.TeamId != teamId || m.UserId != x.UserId ||
                                                   m.Status is not (MembershipStatus.Active or MembershipStatus.Invited)))
            .OrderBy(x => x.DisplayName ?? x.UserId, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    /// <summary>True while the team waits for a directly added contact to confirm the invitation.</summary>
    public bool IsInvitePending(string teamId, string userId) =>
        State.PendingInvites.Any(x => x.TeamId == teamId && x.UserId == userId);

    /// <summary>
    /// Adds a contact already in the address book to the team without an invite link: the contact
    /// becomes an invited member and receives the team, its membership and a snapshot. Only the owner
    /// can do it, because the contact's app accepts a team it does not know only from its owner. The
    /// router does not keep packets for a device that is off, so the invitation is kept and sent again
    /// until the contact's app acknowledges it; after <see cref="MaxInviteAttempts"/> attempts or
    /// <see cref="InviteMaxAge"/> it is withdrawn and the owner is told to use the invite link.
    /// </summary>
    public Membership AddMember(string teamId, string userId)
    {
        var team = FindTeam(teamId) ?? throw new DomainException(DomainError.NotFound);
        PermissionMatrix.Ensure(TeamAction.InviteMembers, ActorFor(team));
        if (team.OwnerId != MeId)
            throw new DomainException(DomainError.Forbidden, "AddMember: owner-only");
        if (string.IsNullOrWhiteSpace(userId) || userId == MeId)
            throw new DomainException(DomainError.NotFound);

        var known = State.KnownUsers.FirstOrDefault(x => x.UserId == userId && !string.IsNullOrWhiteSpace(x.PublicKey))
                    ?? throw new DomainException(DomainError.NotFound);

        var membership = FindMembership(teamId, userId);
        if (membership != null && membership.Status == MembershipStatus.Active)
            throw new DomainException(DomainError.DuplicateMember);

        if (membership == null)
        {
            membership = new Membership { TeamId = teamId, UserId = userId };
            State.Memberships.Add(membership);
        }

        membership.PublicKey = known.PublicKey;
        membership.DisplayName = string.IsNullOrWhiteSpace(known.DisplayName) ? userId : known.DisplayName;
        membership.Role = TeamRole.Member;
        membership.Status = MembershipStatus.Invited;
        membership.JoinedUtc = null;

        var invite = State.PendingInvites.FirstOrDefault(x => x.TeamId == teamId && x.UserId == userId);
        if (invite == null)
        {
            invite = new TeamInvite { TeamId = teamId, UserId = userId, CreatedUtc = _clock() };
            State.PendingInvites.Add(invite);
        }

        SendInvite(team, membership, invite);
        Persist();
        return membership;
    }

    /// <summary>
    /// Sends the invite link to a contact as a chat message: the way in for a member who can invite
    /// but is not the owner (the contact's app accepts a new team only from its owner).
    /// </summary>
    public DirectMessage InviteByChat(string teamId, string userId)
    {
        var team = FindTeam(teamId) ?? throw new DomainException(DomainError.NotFound);
        PermissionMatrix.Ensure(TeamAction.InviteMembers, ActorFor(team));
        if (string.IsNullOrWhiteSpace(userId) || userId == MeId ||
            string.IsNullOrWhiteSpace(ContactPublicKey(userId)))
            throw new DomainException(DomainError.NotFound);

        var link = GetInviteLink(teamId);
        return SendDirectMessage(userId, team.Name + "\n" + link);
    }

    /// <summary>
    /// Sends again the pending invitations whose retry time has come (all of them when
    /// <paramref name="force"/> is true, e.g. right after the device reconnects) and withdraws the
    /// ones that expired. Returns the number of invitations attempted.
    /// </summary>
    public int RetryPendingInvites(bool force = false)
    {
        if (State.PendingInvites.Count == 0)
            return 0;

        var now = _clock();
        var attempted = 0;
        var changed = false;
        foreach (var invite in State.PendingInvites.ToList())
        {
            var team = FindTeam(invite.TeamId);
            var membership = FindMembership(invite.TeamId, invite.UserId);
            if (team == null || membership == null || membership.Status != MembershipStatus.Invited ||
                invite.Attempts >= MaxInviteAttempts || now - invite.CreatedUtc > InviteMaxAge)
            {
                WithdrawInvite(invite, membership);
                changed = true;
                continue;
            }

            if (!force && invite.LastSentUtc != null &&
                now - invite.LastSentUtc.Value < (invite.Attempts < 10 ? InviteFastRetry : InviteSlowRetry))
                continue;

            SendInvite(team, membership, invite);
            attempted++;
            changed = true;
        }

        if (changed)
            Persist();
        return attempted;
    }

    private void WithdrawInvite(TeamInvite invite, Membership membership)
    {
        State.PendingInvites.Remove(invite);
        if (membership == null || membership.Status != MembershipStatus.Invited)
            return;

        membership.Status = MembershipStatus.Removed;
        Send(invite.TeamId, ActiveMembers(invite.TeamId).Select(x => x.UserId).Concat(new[] { invite.UserId }),
            Command.MembershipRemoved, new MembershipChangedPayload { Member = membership, Removed = true });
        Notify(invite.TeamId, new[] { MeId }, NotificationKind.NewTeamMember, NotificationEntityType.Team,
            invite.TeamId, L.InviteNotDelivered, membership.DisplayName ?? invite.UserId);
    }

    private bool SendInvite(Team team, Membership membership, TeamInvite invite)
    {
        // An attempt counts even when the transport cannot take the packet now: the retry waits for
        // the next interval instead of repeating on every tick.
        invite.Attempts++;
        invite.LastSentUtc = _clock();

        var key = ContactPublicKey(membership.UserId);
        if (Transport == null || string.IsNullOrEmpty(key))
            return false;

        var recipient = new ProtocolRecipient(membership.UserId, key);
        var teamEnvelope = NewEnvelope(team.TeamId).WithPayload(team);
        if (!Transport.Send(recipient, Command.TeamUpsert, teamEnvelope))
            return false;

        // The membership travels as an invitation: the contact's app accepts it at once and answers
        // with an Ack on this envelope, which closes the pending invitation on the owner's device.
        var memberEnvelope = NewEnvelope(team.TeamId).WithPayload(new MembershipChangedPayload { Member = membership });
        if (!Transport.Send(recipient, Command.MembershipChanged, memberEnvelope))
            return false;
        invite.LastMessageId = memberEnvelope.Id;

        Send(team.TeamId, ActiveMembers(team.TeamId).Select(x => x.UserId), Command.MembershipChanged,
            new MembershipChangedPayload { Member = membership });
        SendSnapshot(team.TeamId, membership.UserId);
        return true;
    }

    private void ApplyAck(AckPayload payload, ProtocolEnvelope envelope)
    {
        if (payload == null || !payload.Ok || string.IsNullOrEmpty(envelope?.SenderId))
            return;
        var invite = State.PendingInvites.FirstOrDefault(x =>
            x.LastMessageId == payload.MessageId && x.UserId == envelope.SenderId);
        if (invite == null)
        {
            // Not an invitation: the acknowledgment may close a pending contact card (the card was
            // delivered and applied; the card exchange itself is stopped by the recipient's dedup).
            State.PendingContactCards.RemoveAll(x =>
                x.LastMessageId == payload.MessageId && x.UserId == envelope.SenderId);
            return;
        }

        State.PendingInvites.Remove(invite);
        var membership = FindMembership(invite.TeamId, invite.UserId);
        if (membership == null || membership.Status != MembershipStatus.Invited)
            return;

        membership.Status = MembershipStatus.Active;
        membership.JoinedUtc ??= _clock();
        Send(invite.TeamId, ActiveMembers(invite.TeamId).Select(x => x.UserId), Command.MembershipChanged,
            new MembershipChangedPayload { Member = membership });
        Notify(invite.TeamId, new[] { FindTeam(invite.TeamId)?.OwnerId }, NotificationKind.NewTeamMember,
            NotificationEntityType.Team, invite.TeamId, L.NewTeamMember, membership.DisplayName ?? invite.UserId);
    }
}
