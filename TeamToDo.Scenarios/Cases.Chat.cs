using TeamToDo.Core.Domain;
using TeamToDo.Core.Protocol;
using TeamToDo.Core.Services;

namespace TeamToDo.Scenarios;

/// <summary>Scenarios of the direct chat between contacts, of commands arriving before the task, and of the upsert merge.</summary>
internal static partial class Cases
{
    private static IEnumerable<Case> ChatAll()
    {
        yield return new("CH01", "Chat", "Due contatti si scrivono in chat: consegna, risposta e non letti", () =>
        {
            using var h = Harness.Create(peers: 2);
            h.A.AddContact(new ContactCardPayload { UserId = h.B.MeId, DisplayName = "Bea", PublicKey = "PUB-2" });
            h.B.AddContact(new ContactCardPayload { UserId = h.A.MeId, DisplayName = "Ana", PublicKey = "PUB-1" });

            h.A.SendDirectMessage(h.B.MeId, "Ciao, come va il preventivo?");
            h.Wait(() => h.B.UnreadFrom(h.A.MeId) == 1, "messaggio arrivato");
            Assert(h.B.Conversation(h.A.MeId).Last().Body == "Ciao, come va il preventivo?", "testo del messaggio");
            Assert(h.A.UnreadDirectMessages() == 0, "nessun non letto per chi scrive");

            h.B.MarkConversationRead(h.A.MeId);
            Assert(h.B.UnreadFrom(h.A.MeId) == 0, "conversazione segnata letta");

            h.Clock.Advance(TimeSpan.FromSeconds(5));
            h.B.SendDirectMessage(h.A.MeId, "Tutto bene, lo mando stasera.");
            h.Wait(() => h.A.UnreadFrom(h.B.MeId) == 1, "risposta arrivata");
            Assert(h.A.Conversation(h.B.MeId).Count == 2, "due messaggi nella conversazione");
            Assert(h.A.Conversation(h.B.MeId).First().Body.StartsWith("Ciao"), "ordine dal più vecchio");
        });

        yield return new("CH02", "Chat", "Si può scrivere all'agent abbinato, che risponde come contatto", () =>
        {
            using var h = Harness.Create();
            var agent = h.AddPeer("9", "PUB-9", "Steward");
            h.A.AddAgent(new ContactCardPayload { UserId = "9", DisplayName = "Steward", PublicKey = "PUB-9" });

            h.A.SendDirectMessage("9", "A che punto siamo?");
            h.Wait(() => agent.UnreadFrom(h.A.MeId) == 1, "messaggio all'agent");
            agent.MarkConversationRead(h.A.MeId);
            agent.SendDirectMessage(h.A.MeId, "Sto preparando il preventivo.");
            h.Wait(() => h.A.UnreadFrom("9") == 1, "risposta dell'agent");
            Assert(h.A.ContactPublicKey("9") == "PUB-9", "l'agent è un contatto raggiungibile");
        });

        yield return new("CH03", "Chat", "Messaggio vuoto o contatto sconosciuto rifiutati", () =>
        {
            using var h = Harness.Create();
            var empty = false;
            try { h.A.SendDirectMessage(h.B.MeId, "   "); }
            catch (DomainException ex) { empty = ex.Error == DomainError.MessageRequired; }
            Assert(empty, "messaggio vuoto rifiutato");

            var unknown = false;
            try { h.A.SendDirectMessage("999", "ciao"); }
            catch (DomainException ex) { unknown = ex.Error == DomainError.NotFound; }
            Assert(unknown, "contatto sconosciuto rifiutato");
        });

        yield return new("OR01", "Chat", "Un comando arrivato prima del task viene applicato quando il task arriva", () =>
        {
            using var h = Harness.Create();
            var team = h.A.CreateTeam("Casa", TeamMode.Simple);
            h.B.JoinTeam(h.A.GetInviteLink(team.TeamId));
            h.Wait(() => h.A.Members(team.TeamId).Any(m => m.UserId == h.B.MeId), "B nel team");
            h.Wait(() => h.B.Teams().Any(t => t.TeamId == team.TeamId), "team a B");
            var list = h.A.CreateList(team.TeamId, "Backlog");
            h.Wait(() => h.B.Lists(team.TeamId).Count == 1, "lista a B");
            var task = new TaskItem
            {
                TaskId = "task-in-ritardo", TeamId = team.TeamId, ListId = list.ListId, Title = "Prepara il preventivo",
                CreatedBy = h.A.MeId, UpdatedUtc = h.Clock.Now
            };
            var comment = new Comment
            {
                TaskId = task.TaskId, AuthorId = h.A.MeId, AuthorName = "User1", Body = "Prima del task",
                CreatedUtc = h.Clock.Now
            };
            h.SendRaw(h.A, h.B.MeId, Command.CommentAdd, comment);
            h.Pump();
            Assert(h.B.Task(task.TaskId) == null, "B non conosce ancora il task");

            h.SendRaw(h.A, h.B.MeId, Command.TaskUpsert, task);
            h.Wait(() => h.B.Task(task.TaskId) != null, "task arrivato");
            h.Pump();
            var received = h.B.Task(task.TaskId);
            Assert(received != null && received.Comments.Any(c => c.Body == "Prima del task"),
                "il commento tenuto da parte viene applicato al task");
        });

        yield return new("MR01", "Chat", "Un TaskUpsert non cancella i commenti arrivati dopo la sua costruzione", () =>
        {
            using var h = Harness.Create();
            var team = h.A.CreateTeam("Casa", TeamMode.Simple);
            h.B.JoinTeam(h.A.GetInviteLink(team.TeamId));
            h.Wait(() => h.A.Members(team.TeamId).Any(m => m.UserId == h.B.MeId), "B nel team");
            h.Wait(() => h.B.Teams().Any(t => t.TeamId == team.TeamId), "team a B");
            var list = h.A.CreateList(team.TeamId, "Backlog");
            h.Wait(() => h.B.Lists(team.TeamId).Count == 1, "lista a B");
            var task = h.A.CreateTask(team.TeamId, list.ListId, "Chiamare il fornitore", dueAt: h.Clock.Now.AddDays(1),
                assigneeIds: new[] { h.B.MeId });
            h.Wait(() => h.B.Task(task.TaskId) != null, "task a B");

            h.B.AddComment(task.TaskId, "Fatto, aspetto conferma");
            h.Wait(() => h.A.Task(task.TaskId)!.Comments.Any(c => c.Body == "Fatto, aspetto conferma"), "commento ad A");

            var copy = h.A.Task(task.TaskId)!;
            copy.Comments.Clear();
            copy.UpdatedUtc = h.Clock.Now.AddMinutes(5);
            h.SendRaw(h.A, h.B.MeId, Command.TaskUpsert, copy);
            h.Wait(() => h.B.Task(task.TaskId)!.UpdatedUtc == copy.UpdatedUtc, "upsert applicato");
            Assert(h.B.Task(task.TaskId)!.Comments.Any(c => c.Body == "Fatto, aspetto conferma"),
                "il commento sopravvive alla sostituzione");
        });

        yield return new("AG08", "Agente", "Un doppio completamento di un task ricorrente non crea due cloni", () =>
        {
            using var h = Harness.Create();
            var agent = h.AddPeer("9", "PUB-9", "Steward");
            var team = h.A.CreateTeam("Casa", TeamMode.Workflow);
            h.A.AddAgent(new ContactCardPayload { UserId = "9", DisplayName = "Steward", PublicKey = "PUB-9" });
            h.Wait(() => agent.State.Memberships.Any(x => x.TeamId == team.TeamId && x.UserId == "9" &&
                                                          x.Status == MembershipStatus.Active), "l'agent è nel team");
            var list = h.A.CreateList(team.TeamId, "Backlog");
            h.Wait(() => agent.Lists(team.TeamId).Count == 1, "lista");
            var task = h.A.CreateTask(team.TeamId, list.ListId, "Controllo giornaliero", dueAt: h.Clock.Now.AddDays(1),
                assigneeIds: new[] { "9" }, recurrence: Recurrence.Daily);
            h.Wait(() => agent.State.Tasks.Any(x => x.TaskId == task.TaskId), "task all'agent");

            agent.AcceptTask(task.TaskId);
            agent.StartTask(task.TaskId);
            agent.CompleteTask(task.TaskId, "fatto");
            agent.CompleteTask(task.TaskId, "fatto di nuovo");
            h.Wait(() => h.A.State.Tasks.Any(x => x.TaskId != task.TaskId && x.Title == "Controllo giornaliero"),
                "clone arrivato");
            h.Pump();
            Assert(h.A.State.Tasks.Count(x => x.Title == "Controllo giornaliero") == 2,
                "un solo clone per la serie");
        });
    }
}
