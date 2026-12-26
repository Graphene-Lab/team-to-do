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
    }
}
