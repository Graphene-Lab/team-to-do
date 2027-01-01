using TeamToDo.Core.Domain;
using TeamToDo.Core.Protocol;
using TeamToDo.Core.Services;

namespace TeamToDo.Scenarios;

/// <summary>Scenarios of the paired agent (PhoneMissionTool): contact, membership, assigned tasks, rename.</summary>
internal static partial class Cases
{
    private static ContactCardPayload AgentCard(string name = "Steward") => new()
    {
        UserId = "9",
        DisplayName = name,
        PublicKey = "PUB-9"
    };

    private static IEnumerable<Case> AgentAll()
    {
        yield return new("AG01", "Agente", "L'abbinamento aggiunge l'agent come contatto e membro attivo dei miei team", () =>
        {
            using var h = Harness.Create();
            var team = h.A.CreateTeam("Casa", TeamMode.Simple);
            h.A.AddAgent(AgentCard());

            var member = h.A.Members(team.TeamId).FirstOrDefault(x => x.UserId == "9");
            Assert(member != null && member.Status == MembershipStatus.Active && member.Role == TeamRole.Member,
                "membro attivo");
            Assert(h.A.Contacts().Any(x => x.UserId == "9" && x.DisplayName == "Steward"), "contatto");
            Assert(h.A.State.Settings.AgentUserId == "9" && h.A.State.Settings.AgentName == "Steward", "impostazioni");

            // A team created after the pairing includes the agent too.
            var second = h.A.CreateTeam("Ufficio", TeamMode.Simple);
            Assert(h.A.Members(second.TeamId).Any(x => x.UserId == "9" && x.Status == MembershipStatus.Active),
                "nuovo team");
        });

        yield return new("AG02", "Agente", "Il task assegnato all'agent gli arriva e lui lo accetta", () =>
        {
            using var h = Harness.Create();
            var agent = h.AddPeer("9", "PUB-9", "Steward");
            var team = h.A.CreateTeam("Casa", TeamMode.Simple);
            h.A.AddAgent(AgentCard());
            h.Wait(() => agent.State.Teams.Any(x => x.TeamId == team.TeamId) &&
                         agent.State.Memberships.Any(x => x.TeamId == team.TeamId && x.UserId == "9" &&
                                                          x.Status == MembershipStatus.Active), "l'agent ha il team");

            var list = h.A.CreateList(team.TeamId, "Backlog");
            h.Wait(() => agent.Lists(team.TeamId).Count == 1, "lista");
            var task = h.A.CreateTask(team.TeamId, list.ListId, "Prepara il preventivo", dueAt: h.Clock.Now.AddDays(1),
                assigneeIds: new[] { "9" });
            h.Wait(() => agent.State.Tasks.Any(x => x.TaskId == task.TaskId), "il task arriva all'agent");

            agent.AcceptTask(task.TaskId);
            h.Wait(() => h.A.State.Tasks.First(x => x.TaskId == task.TaskId).Assignments.Any(a =>
                a.UserId == "9" && a.State == AssignmentState.Accepted), "accettato");

            // I contatti di riferimento arrivano con il task all'agent: sono quelli che il mirror
            // copia nei contatti del task locale (contesto telefonico deterministico).
            var withContacts = h.A.CreateTask(team.TeamId, list.ListId, "Pratica Rossi", dueAt: h.Clock.Now.AddDays(1),
                assigneeIds: new[] { "9" }, contactNames: new[] { " Mario Rossi ", "mario rossi", "Anna Bianchi" });
            h.Wait(() => agent.State.Tasks.Any(x => x.TaskId == withContacts.TaskId), "task con contatti all'agent");
            var mirrored = agent.State.Tasks.First(x => x.TaskId == withContacts.TaskId);
            Assert(mirrored.ContactNames.Count == 2 && mirrored.ContactNames[0] == "Mario Rossi" && mirrored.ContactNames[1] == "Anna Bianchi",
                "contatti di riferimento normalizzati e portati all'agent");
        });

        yield return new("AG04", "Agente", "Uno snapshot arrivato prima del team crea comunque team, membri e task", () =>
        {
            using var h = Harness.Create();
            var agent = h.AddPeer("9", "PUB-9", "Steward");
            var team = h.A.CreateTeam("Casa", TeamMode.Simple);
            var list = h.A.CreateList(team.TeamId, "Backlog");
            var task = h.A.CreateTask(team.TeamId, list.ListId, "Solo snapshot", dueAt: h.Clock.Now.AddDays(1),
                assigneeIds: new[] { "9" });
            var snapshot = new SyncSnapshotPayload
            {
                Teams = new List<Team> { team },
                Memberships = new List<Membership>
                {
                    h.A.State.Memberships.First(m => m.TeamId == team.TeamId && m.UserId == h.A.MeId),
                    new Membership
                    {
                        TeamId = team.TeamId, UserId = "9", PublicKey = "PUB-9", DisplayName = "Steward",
                        Role = TeamRole.Member, Status = MembershipStatus.Active
                    }
                },
                Lists = new List<TaskList> { list },
                Tasks = new List<TaskItem> { task }
            };
            h.SendRaw(h.A, "9", Command.SyncSnapshot, snapshot);
            h.Wait(() => agent.State.Tasks.Any(t => t.TaskId == task.TaskId), "task dallo snapshot");
            Assert(agent.State.Memberships.Any(m => m.TeamId == team.TeamId && m.UserId == "9" &&
                                                    m.Status == MembershipStatus.Active), "membro dallo snapshot");
        });

        yield return new("AG03", "Agente", "Il nuovo nome dell'agent rinomina anche il contatto", () =>
        {
            using var h = Harness.Create();
            var agent = h.AddPeer("9", "PUB-9", "Steward");
            var team = h.A.CreateTeam("Casa", TeamMode.Simple);
            h.A.AddAgent(AgentCard());
            h.Wait(() => agent.State.Memberships.Any(x => x.TeamId == team.TeamId && x.UserId == "9" &&
                                                          x.Status == MembershipStatus.Active), "l'agent è nel team");

            agent.SetDisplayName("Ambrogio");
            h.Wait(() => h.A.Contacts().Any(x => x.UserId == "9" && x.DisplayName == "Ambrogio"), "contatto rinominato");
            Assert(h.A.Members(team.TeamId).Any(x => x.UserId == "9" && x.DisplayName == "Ambrogio"),
                "membro rinominato");
        });

        yield return new("AG05", "Agente", "Un task workflow scaduto prima dell'accettazione si accetta lo stesso", () =>
        {
            using var h = Harness.Create();
            var agent = h.AddPeer("9", "PUB-9", "Steward");
            var team = h.A.CreateTeam("Casa", TeamMode.Workflow);
            h.A.AddAgent(AgentCard());
            h.Wait(() => agent.State.Teams.Any(x => x.TeamId == team.TeamId) &&
                         agent.State.Memberships.Any(x => x.TeamId == team.TeamId && x.UserId == "9" &&
                                                          x.Status == MembershipStatus.Active), "l'agent ha il team");
            var list = h.A.CreateList(team.TeamId, "Backlog");
            h.Wait(() => agent.Lists(team.TeamId).Count == 1, "lista");
            var task = h.A.CreateTask(team.TeamId, list.ListId, "Scaduto in attesa", dueAt: h.Clock.Now.AddHours(1),
                assigneeIds: new[] { "9" });
            h.Wait(() => agent.State.Tasks.Any(x => x.TaskId == task.TaskId), "il task arriva all'agent");

            h.Clock.Advance(TimeSpan.FromHours(2));
            agent.Tick();
            h.Wait(() => agent.State.Tasks.First(x => x.TaskId == task.TaskId).State == TaskState.Overdue,
                "il task è scaduto");
            agent.AcceptTask(task.TaskId);
            agent.StartTask(task.TaskId);
            agent.CompleteTask(task.TaskId, "fatto in ritardo");
            h.Wait(() => h.A.State.Tasks.First(x => x.TaskId == task.TaskId).State == TaskState.PendingApproval,
                "completato dopo la scadenza");
            Assert(h.A.State.Tasks.First(x => x.TaskId == task.TaskId).Assignments.Any(a =>
                a.UserId == "9" && a.State == AssignmentState.Completed), "assignment completato");
        });

        yield return new("AG06", "Agente", "Un task chiuso non si riassegna", () =>
        {
            using var h = Harness.Create();
            var team = h.A.CreateTeam("Casa", TeamMode.Simple);
            h.A.AddAgent(AgentCard());
            h.Wait(() => h.A.Members(team.TeamId).Any(x => x.UserId == "9" && x.Status == MembershipStatus.Active),
                "l'agent è nel team");
            var list = h.A.CreateList(team.TeamId, "Backlog");
            var task = h.A.CreateTask(team.TeamId, list.ListId, "Gia fatto", dueAt: h.Clock.Now.AddDays(1),
                assigneeIds: new[] { h.A.MeId });
            h.A.StartTask(task.TaskId);
            h.A.CompleteTask(task.TaskId, "fatto");
            var refused = false;
            try { h.A.AssignTask(task.TaskId, new[] { "9" }); }
            catch (DomainException ex) { refused = ex.Error == DomainError.InvalidTransition; }
            Assert(refused, "riassegnare un task chiuso viene rifiutato");
        });

        yield return new("AG07", "Agente", "La ricorrenza creata dall'agent resta del richiedente", () =>
        {
            using var h = Harness.Create();
            var agent = h.AddPeer("9", "PUB-9", "Steward");
            var team = h.A.CreateTeam("Casa", TeamMode.Workflow);
            h.A.AddAgent(AgentCard());
            h.Wait(() => agent.State.Teams.Any(x => x.TeamId == team.TeamId) &&
                         agent.State.Memberships.Any(x => x.TeamId == team.TeamId && x.UserId == "9" &&
                                                          x.Status == MembershipStatus.Active), "l'agent ha il team");
            var list = h.A.CreateList(team.TeamId, "Backlog");
            h.Wait(() => agent.Lists(team.TeamId).Count == 1, "lista");
            var task = h.A.CreateTask(team.TeamId, list.ListId, "Controllo giornaliero", dueAt: h.Clock.Now.AddDays(1),
                assigneeIds: new[] { "9" }, recurrence: Recurrence.Daily);
            h.Wait(() => agent.State.Tasks.Any(x => x.TaskId == task.TaskId), "il task arriva all'agent");

            agent.AcceptTask(task.TaskId);
            agent.StartTask(task.TaskId);
            agent.CompleteTask(task.TaskId, "fatto");
            h.Wait(() => h.A.State.Tasks.Any(x => x.TaskId != task.TaskId && x.Title == "Controllo giornaliero"),
                "la ricorrenza arriva al boss");
            var clone = h.A.State.Tasks.First(x => x.TaskId != task.TaskId && x.Title == "Controllo giornaliero");
            Assert(clone.CreatedBy == h.A.MeId, "la ricorrenza resta del richiedente");
        });
    }
}
