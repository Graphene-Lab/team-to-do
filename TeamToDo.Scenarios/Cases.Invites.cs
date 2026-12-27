using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;
using TeamToDo.Core.Services;

namespace TeamToDo.Scenarios;

/// <summary>Scenarios of the direct add of a known contact to a team: delivery, acknowledgment, retry, expiry and fallback.</summary>
internal static partial class Cases
{
    private static IEnumerable<Case> InvitesAll()
    {
        yield return new("IN01", "Inviti", "Il proprietario aggiunge un contatto conosciuto: entra nel team e conferma", () =>
        {
            using var h = Harness.Create(peers: 2);
            h.A.AddContact(new ContactCardPayload { UserId = h.B.MeId, DisplayName = "Bea", PublicKey = "PUB-2" });
            var team = h.A.CreateTeam("Casa", TeamMode.Simple);
            Assert(h.A.AddableContacts(team.TeamId).Any(c => c.UserId == h.B.MeId), "il contatto è tra gli aggiungibili");

            h.A.AddMember(team.TeamId, h.B.MeId);
            Assert(h.A.IsInvitePending(team.TeamId, h.B.MeId), "l'invito è in attesa");
            Assert(h.A.Members(team.TeamId).Single(m => m.UserId == h.B.MeId).Status == MembershipStatus.Invited,
                "il membro aggiunto è in attesa di conferma");

            h.Wait(() => h.B.Teams().Any(t => t.TeamId == team.TeamId), "team arrivato a B");
            h.Wait(() => h.B.Members(team.TeamId).Any(m => m.UserId == h.B.MeId && m.Status == MembershipStatus.Active),
                "B è membro attivo nel proprio device");
            h.Wait(() => !h.A.IsInvitePending(team.TeamId, h.B.MeId), "invito confermato");
            Assert(h.A.Members(team.TeamId).Single(m => m.UserId == h.B.MeId).Status == MembershipStatus.Active,
                "A vede B attivo dopo la conferma");
            Assert(!h.A.AddableContacts(team.TeamId).Any(c => c.UserId == h.B.MeId), "B non è più tra gli aggiungibili");

            var list = h.A.CreateList(team.TeamId, "Backlog");
            h.Wait(() => h.B.Lists(team.TeamId).Count == 1, "lista arrivata a B");
            var task = h.A.CreateTask(team.TeamId, list.ListId, "Comprare il pane", dueAt: h.Clock.Now.AddDays(1),
                assigneeIds: new[] { h.B.MeId });
            h.Wait(() => h.B.Task(task.TaskId) != null, "task arrivato a B");
        });

        yield return new("IN02", "Inviti", "Contatto offline: l'invito resta in attesa e riparte alla riconnessione", () =>
        {
            using var h = Harness.Create(peers: 2);
            h.A.AddContact(new ContactCardPayload { UserId = h.B.MeId, DisplayName = "Bea", PublicKey = "PUB-2" });
            var team = h.A.CreateTeam("Casa", TeamMode.Simple);
            h.Transport(h.B).SetConnected(false);

            h.A.AddMember(team.TeamId, h.B.MeId);
            h.Pump();
            Assert(h.A.IsInvitePending(team.TeamId, h.B.MeId), "invito in attesa con B offline");
            Assert(!h.B.Teams().Any(t => t.TeamId == team.TeamId), "B non ha ricevuto il team");

            // While offline a tick does not deliver and the attempt is not repeated before the interval.
            var attempts = h.A.State.PendingInvites.Single().Attempts;
            h.A.Tick(h.Clock.Now.AddSeconds(30));
            Assert(h.A.State.PendingInvites.Single().Attempts == attempts, "nessun tentativo prima dell'intervallo");
            h.Clock.Advance(TimeSpan.FromSeconds(61));
            h.A.Tick(h.Clock.Now);
            Assert(h.A.State.PendingInvites.Single().Attempts == attempts + 1, "un nuovo tentativo dopo l'intervallo");

            h.Transport(h.B).SetConnected(true);
            h.A.RequestSync();
            h.Wait(() => h.B.Teams().Any(t => t.TeamId == team.TeamId), "team arrivato a B alla riconnessione");
            h.Wait(() => !h.A.IsInvitePending(team.TeamId, h.B.MeId), "invito confermato");
        });

        yield return new("IN03", "Inviti", "Un admin non può aggiungere direttamente: manda il link di invito in chat", () =>
        {
            using var h = Harness.Create();
            var team = h.A.CreateTeam("Casa", TeamMode.Simple);
            h.B.JoinTeam(h.A.GetInviteLink(team.TeamId));
            h.Wait(() => h.A.Members(team.TeamId).Any(m => m.UserId == h.B.MeId), "B nel team");
            h.Wait(() => h.B.Teams().Any(t => t.TeamId == team.TeamId), "team a B");
            h.A.SetRole(team.TeamId, h.B.MeId, TeamRole.Admin);
            h.Wait(() => h.B.Members(team.TeamId).Any(m => m.UserId == h.B.MeId && m.Role == TeamRole.Admin), "B admin");
            h.B.AddContact(new ContactCardPayload { UserId = h.C.MeId, DisplayName = "Carla", PublicKey = "PUB-3" });

            var forbidden = false;
            try { h.B.AddMember(team.TeamId, h.C.MeId); }
            catch (DomainException ex) { forbidden = ex.Error == DomainError.Forbidden; }
            Assert(forbidden, "l'admin non aggiunge direttamente");
            Assert(h.B.AddableContacts(team.TeamId).Any(c => c.UserId == h.C.MeId), "C è tra gli aggiungibili di B");

            var message = h.B.InviteByChat(team.TeamId, h.C.MeId);
            Assert(message.Body.Contains(InviteLink.Prefix, StringComparison.Ordinal), "il messaggio porta il link di invito");
            h.Wait(() => h.C.UnreadFrom(h.B.MeId) == 1, "messaggio arrivato a C");
            var link = h.C.Conversation(h.B.MeId).Last().Body
                .Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Single(line => line.Contains(InviteLink.Prefix, StringComparison.Ordinal));
            h.C.JoinTeam(link);
            h.Wait(() => h.A.Members(team.TeamId).Any(m => m.UserId == h.C.MeId && m.Status == MembershipStatus.Active),
                "C nel team dopo il link");
            h.Wait(() => h.C.Teams().Any(t => t.TeamId == team.TeamId), "team a C");
        });

        yield return new("IN04", "Inviti", "Invito mai confermato: scade, il membro viene tolto e l'owner è avvisato", () =>
        {
            using var h = Harness.Create(peers: 2);
            h.A.AddContact(new ContactCardPayload { UserId = h.B.MeId, DisplayName = "Bea", PublicKey = "PUB-2" });
            var team = h.A.CreateTeam("Casa", TeamMode.Simple);
            h.Transport(h.B).SetConnected(false);
            h.A.AddMember(team.TeamId, h.B.MeId);

            var rounds = 0;
            while (h.A.IsInvitePending(team.TeamId, h.B.MeId) && rounds++ < TeamToDoService.MaxInviteAttempts + 5)
                h.A.RetryPendingInvites(force: true);
            Assert(!h.A.IsInvitePending(team.TeamId, h.B.MeId), "l'invito scade dopo i tentativi previsti");
            Assert(rounds <= TeamToDoService.MaxInviteAttempts + 2, "nessun tentativo oltre il limite");
            Assert(h.A.Members(team.TeamId).All(m => m.UserId != h.B.MeId), "il membro non confermato viene tolto");
            Assert(h.A.State.Notifications.Any(n => n.MessageKey == L.InviteNotDelivered), "l'owner è avvisato");
            Assert(h.A.AddableContacts(team.TeamId).Any(c => c.UserId == h.B.MeId), "B torna tra gli aggiungibili");

            // The age limit withdraws an invitation still within the attempts.
            h.Transport(h.B).SetConnected(true);
            h.A.AddMember(team.TeamId, h.B.MeId);
            h.Transport(h.B).SetConnected(false);
            h.Clock.Advance(TeamToDoService.InviteMaxAge + TimeSpan.FromMinutes(1));
            h.A.RetryPendingInvites();
            Assert(!h.A.IsInvitePending(team.TeamId, h.B.MeId), "l'invito scade anche per età");
            Assert(h.A.Members(team.TeamId).All(m => m.UserId != h.B.MeId), "membro tolto alla scadenza per età");

            // Back online, the owner can add the contact again.
            h.Transport(h.B).SetConnected(true);
            h.A.AddMember(team.TeamId, h.B.MeId);
            h.Wait(() => h.B.Teams().Any(t => t.TeamId == team.TeamId), "team arrivato a B al secondo tentativo");
            h.Wait(() => !h.A.IsInvitePending(team.TeamId, h.B.MeId), "secondo invito confermato");
        });

        yield return new("IN05", "Inviti", "L'agent abbinato si aggiunge dai contatti come un membro qualsiasi", () =>
        {
            using var h = Harness.Create();
            var agent = h.AddPeer("9", "PUB-9", "Steward");
            h.A.AddAgent(new ContactCardPayload { UserId = "9", DisplayName = "Steward", PublicKey = "PUB-9" });
            var team = h.A.CreateTeam("Casa", TeamMode.Simple);
            h.Wait(() => agent.State.Memberships.Any(x => x.TeamId == team.TeamId && x.UserId == "9" &&
                                                          x.Status == MembershipStatus.Active), "l'agent è nel team creato");

            h.A.RemoveMember(team.TeamId, "9");
            h.Wait(() => agent.State.Memberships.Any(x => x.TeamId == team.TeamId && x.UserId == "9" &&
                                                          x.Status == MembershipStatus.Removed), "agent rimosso");
            Assert(h.A.AddableContacts(team.TeamId).Any(c => c.UserId == "9"), "l'agent è tra gli aggiungibili");

            h.A.AddMember(team.TeamId, "9");
            h.Wait(() => agent.State.Memberships.Any(x => x.TeamId == team.TeamId && x.UserId == "9" &&
                                                          x.Status == MembershipStatus.Active), "agent di nuovo attivo");
            h.Wait(() => !h.A.IsInvitePending(team.TeamId, "9"), "invito all'agent confermato");
        });

        yield return new("IN06", "Inviti", "Il link rigenerato da un admin porta la chiave del proprietario: il nuovo contatto entra", () =>
        {
            using var h = Harness.Create();
            var team = h.A.CreateTeam("Casa", TeamMode.Simple);
            h.B.JoinTeam(h.A.GetInviteLink(team.TeamId));
            h.Wait(() => h.A.Members(team.TeamId).Any(m => m.UserId == h.B.MeId), "B nel team");
            h.Wait(() => h.B.Teams().Any(t => t.TeamId == team.TeamId), "team a B");
            h.A.SetRole(team.TeamId, h.B.MeId, TeamRole.Admin);
            h.Wait(() => h.B.Members(team.TeamId).Any(m => m.UserId == h.B.MeId && m.Role == TeamRole.Admin), "B admin");

            h.B.UpdateTeam(team.TeamId, "Casa nuova", TeamMode.Simple, team.Color, null);
            var link = h.B.GetInviteLink(team.TeamId);
            var payload = InviteLink.Parse(link);
            Assert(payload.OwnerId == h.A.MeId && payload.OwnerPublicKey == "PUB-1",
                "il link porta il proprietario e la sua chiave, non quella di chi lo ha rigenerato");
            h.Wait(() => h.A.Teams().Any(t => t.TeamId == team.TeamId && t.Name == "Casa nuova"), "rinomina arrivata ad A");

            h.C.JoinTeam(link);
            h.Wait(() => h.A.Members(team.TeamId).Any(m => m.UserId == h.C.MeId && m.Status == MembershipStatus.Active),
                "C nel team con il link dell'admin");
            h.Wait(() => h.C.Teams().Any(t => t.TeamId == team.TeamId && t.Name == "Casa nuova"), "team a C");
        });
    }
}
