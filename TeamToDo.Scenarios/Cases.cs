using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;
using TeamToDo.Core.Protocol;
using TeamToDo.Core.Services;

namespace TeamToDo.Scenarios;

/// <summary>One check of the suite: identifier, area, description and the scenario.</summary>
internal sealed record Case(string Id, string Area, string Title, Action Run);

/// <summary>Scenarios with three users who exchange tasks and team work.</summary>
internal static partial class Cases
{
    public static IEnumerable<Case> All() => Base().Concat(MoreAll()).Concat(PlanningAll()).Concat(AgentAll()).Concat(ChatAll()).Concat(InvitesAll()).Concat(ContactsAll());

    private static IEnumerable<Case> Base()
    {
        // ------------------------------------------------------------ localisation and identity
        yield return new("L01", "Localizzazione", "I sei dizionari contengono tutte le chiavi", () =>
        {
            var keys = Localizer.AllKeys();
            Assert(keys.Count > 170, "chiavi attese > 170, trovate " + keys.Count);
            foreach (var language in Localizer.SupportedLanguages)
            foreach (var key in keys)
            {
                Assert(Localizer.HasKey(language, key), $"{language} senza {key}");
                Assert(!string.IsNullOrWhiteSpace(Localizer.Get(language, key)), $"{language}/{key} vuoto");
            }
        });

        yield return new("L02", "Localizzazione", "I nomi degli stati esistono nelle sei lingue", () =>
        {
            foreach (var language in Localizer.SupportedLanguages)
            foreach (var state in Enum.GetValues<TaskState>())
                Assert(!string.IsNullOrWhiteSpace(Localizer.StateName(language, state)), $"{language}/{state}");
        });

        yield return new("L03", "Localizzazione", "Ogni errore di dominio ha un messaggio localizzato", () =>
        {
            foreach (var error in Enum.GetValues<DomainError>())
                Assert(Localizer.HasKey(Language.It, Localizer.ErrorKey(error)), error.ToString());
        });

        yield return new("L04", "Localizzazione", "La lingua del device sceglie il dizionario, con fallback inglese", () =>
        {
            Assert(Localizer.DetectFromDevice("it") == Language.It, "it");
            Assert(Localizer.DetectFromDevice("fr") == Language.Fr, "fr");
            Assert(Localizer.DetectFromDevice("es") == Language.Es, "es");
            Assert(Localizer.DetectFromDevice("de") == Language.De, "de");
            Assert(Localizer.DetectFromDevice("ru") == Language.Ru, "ru");
            Assert(Localizer.DetectFromDevice("ja") == Language.En, "fallback");
        });

        // ------------------------------------------------------------ teams
        yield return new("T01", "Team", "Creazione team semplice con owner attivo", () =>
        {
            using var h = Harness.Create();
            var team = h.A.CreateTeam("Semplice", TeamMode.Simple);
            var members = h.A.Members(team.TeamId);
            Assert(team.Mode == TeamMode.Simple, "modo");
            Assert(members.Count == 1 && members[0].Role == TeamRole.Owner && members[0].Status == MembershipStatus.Active,
                "owner");
        });

        yield return new("T02", "Team", "Creazione team workflow", () =>
        {
            using var h = Harness.Create();
            var team = h.A.CreateTeam("Workflow", TeamMode.Workflow);
            Assert(team.Mode == TeamMode.Workflow, "modo");
        });

        yield return new("T03", "Team", "Il link di invito si legge e un link non valido è rifiutato", () =>
        {
            var team = new Team { Name = "X", OwnerId = "1", Mode = TeamMode.Workflow, Color = "#123456" };
            var code = InviteLink.Create(team, "Andrea", "PUBKEY");
            var parsed = InviteLink.Parse(code);
            Assert(parsed.TeamId == team.TeamId && parsed.OwnerName == "Andrea" && parsed.Mode == TeamMode.Workflow, "parse");
            var error = Throws<DomainException>(() => InviteLink.Parse("non-un-link"));
            Assert(error.Error == DomainError.InvalidInvite, error.Error.ToString());
        });

        yield return new("T04", "Team", "Tre utenti entrano e vedono gli stessi membri", () =>
        {
            using var h = Three(out var team);
            Assert(h.A.Members(team.TeamId).Count == 3, "A");
            Assert(h.B.Members(team.TeamId).Count == 3, "B");
            Assert(h.C.Members(team.TeamId).Count == 3, "C");
        });

        yield return new("T05", "Team", "Un secondo ingresso dello stesso utente è rifiutato", () =>
        {
            using var h = Three(out var team);
            var error = Throws<DomainException>(() => h.B.JoinTeam(h.A.GetInviteLink(team.TeamId)));
            Assert(error.Error == DomainError.DuplicateMember, error.Error.ToString());
        });

        yield return new("T06", "Team", "Il cambio di ruolo si propaga", () =>
        {
            using var h = Three(out var team);
            h.A.SetRole(team.TeamId, h.B.MeId, TeamRole.Admin);
            h.Wait(() => h.C.Members(team.TeamId).Any(x => x.UserId == h.B.MeId && x.Role == TeamRole.Admin), "ruolo admin");
        });

        yield return new("T07", "Team", "La rimozione di un membro rifiuta le sue assegnazioni", () =>
        {
            using var h = Three(out var team);
            var list = h.A.CreateList(team.TeamId, "Lista");
            h.Wait(() => h.C.Lists(team.TeamId).Count == 1, "lista");
            var task = h.A.CreateTask(team.TeamId, list.ListId, "Da riassegnare", dueAt: h.Clock.Now.AddDays(1),
                assigneeIds: new[] { h.B.MeId });
            h.Wait(() => h.B.Inbox().Count == 1, "inbox");

            h.A.RemoveMember(team.TeamId, h.B.MeId);
            Assert(task.Assignments.All(x => x.State == AssignmentState.Rejected), "assegnazione rifiutata");
            h.Wait(() => h.C.Members(team.TeamId).All(x => x.UserId != h.B.MeId), "rimozione propagata");
        });

        yield return new("T08", "Team", "L'owner non si può rimuovere", () =>
        {
            using var h = Three(out var team);
            var error = Throws<DomainException>(() => h.A.RemoveMember(team.TeamId, h.A.MeId));
            Assert(error.Error == DomainError.OwnerCannotBeRemoved, error.Error.ToString());
        });

        yield return new("T09", "Team", "Le impostazioni del team si propagano ai membri", () =>
        {
            using var h = Three(out var team);
            var policy = new TeamPolicy { MembersCanCreateList = true, MembersCanCreateTask = false };
            h.A.UpdateTeam(team.TeamId, "Rinominata", TeamMode.Simple, "#112233", policy);
            h.Wait(() => h.C.Teams().FirstOrDefault(x => x.TeamId == team.TeamId)?.Name == "Rinominata", "nome");
            var remote = h.C.Teams().First(x => x.TeamId == team.TeamId);
            Assert(remote.Mode == TeamMode.Simple && remote.Policy.MembersCanCreateList, "modo e policy");
        });

        yield return new("T10", "Team", "Un estraneo non accede al team", () =>
        {
            using var h = Harness.Create(4);
            var team = h.A.CreateTeam("Privato", TeamMode.Simple);
            var outsider = h.Peers[3];
            var error = Throws<DomainException>(() => outsider.CreateList(team.TeamId, "Intrusione"));
            Assert(error.Error == DomainError.TaskNotAccessible, error.Error.ToString());
            Assert(outsider.TeamTasks(team.TeamId).Count == 0, "task visibili");
        });

        // ------------------------------------------------------------ lists
        yield return new("LST01", "Liste", "La lista creata si propaga", () =>
        {
            using var h = Three(out var team);
            h.A.CreateList(team.TeamId, "Backlog");
            h.Wait(() => h.B.Lists(team.TeamId).Count == 1 && h.C.Lists(team.TeamId).Count == 1, "lista");
        });

        yield return new("LST02", "Liste", "Il riordino si propaga", () =>
        {
            using var h = Three(out var team);
            var first = h.A.CreateList(team.TeamId, "Prima");
            var second = h.A.CreateList(team.TeamId, "Seconda");
            h.Wait(() => h.C.Lists(team.TeamId).Count == 2, "due liste");
            h.A.ReorderLists(team.TeamId, new[] { second.ListId, first.ListId });
            h.Wait(() => h.C.Lists(team.TeamId)[0].ListId == second.ListId, "ordine");
        });

        yield return new("LST03", "Liste", "L'archiviazione nasconde la lista ma conserva i task", () =>
        {
            using var h = Three(out var team);
            var list = h.A.CreateList(team.TeamId, "Archiviabile");
            h.Wait(() => h.C.Lists(team.TeamId).Count == 1, "lista");
            h.A.ArchiveList(list.ListId);
            h.Wait(() => h.C.Lists(team.TeamId, true).FirstOrDefault(x => x.ListId == list.ListId)?.Archived == true, "archiviata");
            Assert(h.C.Lists(team.TeamId).Count == 0, "nascosta");
        });

        // ------------------------------------------------------------ simple tasks
        yield return new("TS01", "Task semplice", "Il titolo vuoto è rifiutato", () =>
        {
            using var h = Three(out var team, TeamMode.Simple);
            var list = h.A.CreateList(team.TeamId, "Lista");
            var error = Throws<DomainException>(() => h.A.CreateTask(team.TeamId, list.ListId, "  "));
            Assert(error.Error == DomainError.TitleRequired, error.Error.ToString());
        });

        yield return new("TS02", "Task semplice", "Un task senza assegnatari resta bozza", () =>
        {
            using var h = Three(out var team, TeamMode.Simple);
            var list = h.A.CreateList(team.TeamId, "Lista");
            var task = h.A.CreateTask(team.TeamId, list.ListId, "Bozza");
            Assert(task.State == TaskState.Created && task.Assignments.Count == 0, task.State.ToString());
        });

        yield return new("TS03", "Task semplice", "L'assegnazione diretta rende il task accettato per tutti", () =>
        {
            using var h = Three(out var team, TeamMode.Simple);
            var list = h.A.CreateList(team.TeamId, "Lista");
            var task = h.A.CreateTask(team.TeamId, list.ListId, "Diretto", assigneeIds: new[] { h.B.MeId });
            h.Wait(() => h.C.Task(task.TaskId) != null, "task su C");
            Assert(task.State == TaskState.Accepted && h.C.Task(task.TaskId).State == TaskState.Accepted, "accettato");
            Assert(h.B.MyTasks().Any(x => x.TaskId == task.TaskId), "nei miei task");
        });

        yield return new("TS04", "Task semplice", "Due assegnatari completano e il riepilogo arriva a 2 su 2", () =>
        {
            using var h = Three(out var team, TeamMode.Simple);
            var list = h.A.CreateList(team.TeamId, "Lista");
            var task = h.A.CreateTask(team.TeamId, list.ListId, "Coppia",
                assigneeIds: new[] { h.B.MeId, h.C.MeId });
            h.Wait(() => h.B.Task(task.TaskId) != null && h.C.Task(task.TaskId) != null, "task");

            h.B.CompleteTask(task.TaskId);
            h.Wait(() => h.A.SummaryOf(h.A.Task(task.TaskId)) == (1, 2), "1 su 2");
            h.C.CompleteTask(task.TaskId);
            h.Wait(() => h.A.Task(task.TaskId).State == TaskState.CompletedByAssignees, "completato");
            Assert(h.A.SummaryOf(h.A.Task(task.TaskId)) == (2, 2), "2 su 2");
        });

        yield return new("TS05", "Task semplice", "L'annullamento si propaga", () =>
        {
            using var h = Three(out var team, TeamMode.Simple);
            var list = h.A.CreateList(team.TeamId, "Lista");
            var task = h.A.CreateTask(team.TeamId, list.ListId, "Annullabile", assigneeIds: new[] { h.B.MeId });
            h.Wait(() => h.C.Task(task.TaskId) != null, "task");
            h.A.CancelTask(task.TaskId);
            h.Wait(() => h.C.Task(task.TaskId).State == TaskState.Cancelled, "annullato");
        });

        yield return new("TS06", "Task semplice", "Si archivia solo un task approvato", () =>
        {
            using var h = Three(out var team, TeamMode.Simple);
            var list = h.A.CreateList(team.TeamId, "Lista");
            var task = h.A.CreateTask(team.TeamId, list.ListId, "Archiviabile", assigneeIds: new[] { h.B.MeId },
                approvalRequired: true);
            h.Wait(() => h.B.Task(task.TaskId) != null, "task");

            var invalid = Throws<DomainException>(() => h.A.ArchiveTask(task.TaskId));
            Assert(invalid.Error == DomainError.InvalidTransition, invalid.Error.ToString());

            h.B.CompleteTask(task.TaskId);
            h.Wait(() => h.A.Task(task.TaskId).State == TaskState.PendingApproval, "approvazione");
            h.A.ApproveTask(task.TaskId);
            h.A.ArchiveTask(task.TaskId);
            h.Wait(() => h.C.Task(task.TaskId).State == TaskState.Archived, "archiviato");
        });

        yield return new("TS07", "Task semplice", "La scadenza segue i permessi della modalità semplice", () =>
        {
            using var h = Three(out var team, TeamMode.Simple);
            var list = h.A.CreateList(team.TeamId, "Lista");
            var due = h.Clock.Now.AddDays(2);
            var task = h.A.CreateTask(team.TeamId, list.ListId, "Scadenza", dueAt: due,
                assigneeIds: new[] { h.B.MeId });
            h.Wait(() => h.B.Task(task.TaskId) != null, "task");

            h.B.ChangeDueDate(task.TaskId, due.AddDays(1));
            h.Wait(() => h.A.Task(task.TaskId).DueAt == due.AddDays(1), "posticipata");

            var policy = new TeamPolicy { AssigneeCanChangeDueDateSimple = false };
            h.A.UpdateTeam(team.TeamId, team.Name, team.Mode, team.Color, policy);
            h.Wait(() => h.B.Teams().FirstOrDefault(x => x.TeamId == team.TeamId)?.Policy?.AssigneeCanChangeDueDateSimple == false, "policy");
            var error = Throws<DomainException>(() => h.B.ChangeDueDate(task.TaskId, due.AddDays(3)));
            Assert(error.Error == DomainError.Forbidden, error.Error.ToString());
        });

        // ------------------------------------------------------------ workflow tasks
        yield return new("W01", "Task workflow", "La scadenza è obbligatoria", () =>
        {
            using var h = Three(out var team);
            var list = h.A.CreateList(team.TeamId, "Lista");
            var error = Throws<DomainException>(() => h.A.CreateTask(team.TeamId, list.ListId, "Senza scadenza",
                assigneeIds: new[] { h.B.MeId }));
            Assert(error.Error == DomainError.DueDateRequiredInWorkflow, error.Error.ToString());
        });

        yield return new("W02", "Task workflow", "Senza assegnatari il task resta bozza e non è inviabile", () =>
        {
            using var h = Three(out var team);
            var list = h.A.CreateList(team.TeamId, "Lista");
            var task = h.A.CreateTask(team.TeamId, list.ListId, "Bozza", dueAt: h.Clock.Now.AddDays(1));
            Assert(task.State == TaskState.Created, task.State.ToString());
            Assert(!TaskRules.CanBeSent(task, TeamMode.Workflow), "inviabile");
        });

        yield return new("W03", "Task workflow", "L'invio crea l'inbox e la notifica", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Inviato");
            h.Wait(() => h.B.Inbox().Count == 1, "inbox");
            Assert(h.B.Task(task.TaskId).State == TaskState.PendingAcceptance, "stato");
            Assert(h.B.Notifications.History(h.B.MeId).Any(x => x.Kind == NotificationKind.TaskPendingAcceptance),
                "notifica");
        });

        yield return new("W04", "Task workflow", "In attesa si può solo accettare o rifiutare", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "In attesa");
            h.Wait(() => h.B.Inbox().Count == 1, "inbox");
            var complete = Throws<DomainException>(() => h.B.CompleteTask(task.TaskId));
            var start = Throws<DomainException>(() => h.B.StartTask(task.TaskId));
            Assert(complete.Error == DomainError.InvalidTransition, "complete");
            Assert(start.Error == DomainError.InvalidTransition, "start");
        });

        yield return new("W05", "Task workflow", "L'accettazione porta il task ad accettato", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Accettato");
            h.Wait(() => h.B.Inbox().Count == 1, "inbox");
            h.B.AcceptTask(task.TaskId);
            h.Wait(() => h.A.Task(task.TaskId).State == TaskState.Accepted, "accettato");
            Assert(h.A.Notifications.History(h.A.MeId).Any(x => x.Kind == NotificationKind.TaskAccepted), "notifica");
        });

        yield return new("W06", "Task workflow", "Il rifiuto dell'assegnatario torna al richiedente", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Rifiutato");
            h.Wait(() => h.B.Inbox().Count == 1, "inbox");
            h.B.RejectTask(task.TaskId, "non competenza");
            h.Wait(() => h.A.Task(task.TaskId).State == TaskState.Rejected, "rifiutato");
            Assert(h.A.Notifications.History(h.A.MeId).Any(x => x.Kind == NotificationKind.TaskRejectedByAssignee),
                "notifica");
        });

        yield return new("W07", "Task workflow", "Con più assegnatari un rifiuto non chiude il task", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Coppia", h.B.MeId, h.C.MeId);
            h.Wait(() => h.B.Inbox().Count == 1 && h.C.Inbox().Count == 1, "inbox");
            h.B.RejectTask(task.TaskId, "non ora");
            Assert(h.A.Task(task.TaskId).State == TaskState.PendingAcceptance, h.A.Task(task.TaskId).State.ToString());
        });

        yield return new("W08", "Task workflow", "Con la policy il rifiuto torna subito al richiedente", () =>
        {
            using var h = Three(out var team);
            h.A.UpdateTeam(team.TeamId, team.Name, team.Mode, team.Color,
                new TeamPolicy { ReturnToRequesterOnRejection = true });
            h.Wait(() => h.C.Teams().FirstOrDefault(x => x.TeamId == team.TeamId)?.Policy?.ReturnToRequesterOnRejection == true, "policy");
            var task = WorkflowTask(h, team, "Ritorno", h.B.MeId, h.C.MeId);
            h.Wait(() => h.B.Inbox().Count == 1 && h.C.Inbox().Count == 1, "inbox");
            h.B.RejectTask(task.TaskId, "no");
            h.Wait(() => h.A.Task(task.TaskId).State == TaskState.Rejected, "rifiutato");
        });

        yield return new("W09", "Task workflow", "L'avvio porta il task in corso", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "In corso");
            h.Wait(() => h.B.Inbox().Count == 1, "inbox");
            h.B.AcceptTask(task.TaskId);
            h.Wait(() => h.A.Task(task.TaskId).State == TaskState.Accepted, "accettato");
            h.B.StartTask(task.TaskId);
            h.Wait(() => h.A.Task(task.TaskId).State == TaskState.InProgress, "in corso");
        });

        yield return new("W10", "Task workflow", "Il sottocompito obbligatorio blocca il completamento", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Checklist", new[] { new SubtaskDraft("Verifica", true) });
            h.Wait(() => h.B.Inbox().Count == 1, "inbox");
            h.B.AcceptTask(task.TaskId);
            h.Wait(() => h.B.Task(task.TaskId).State == TaskState.Accepted, "accettato");
            var error = Throws<DomainException>(() => h.B.CompleteTask(task.TaskId));
            Assert(error.Error == DomainError.RequiredSubtaskIncomplete, error.Error.ToString());
        });

        yield return new("W11", "Task workflow", "Il completamento chiede l'approvazione", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Da approvare", new[] { new SubtaskDraft("Verifica", true) });
            h.Wait(() => h.B.Inbox().Count == 1, "inbox");
            h.B.AcceptTask(task.TaskId);
            h.Wait(() => h.B.Task(task.TaskId).State == TaskState.Accepted, "accettato");
            var subtaskId = h.B.Task(task.TaskId).Subtasks[0].SubtaskId;
            h.B.ToggleSubtask(task.TaskId, subtaskId, true);
            h.Wait(() => h.A.Task(task.TaskId).Subtasks[0].Completed, "checklist");
            h.B.CompleteTask(task.TaskId, "fatto");
            h.Wait(() => h.A.Task(task.TaskId).State == TaskState.PendingApproval, "in approvazione");
            Assert(h.A.Notifications.History(h.A.MeId).Any(x => x.Kind == NotificationKind.TaskPendingApproval),
                "notifica");
        });

        yield return new("W12", "Task workflow", "L'approvazione chiude il task", () =>
        {
            using var h = Three(out var team);
            var task = ApprovedTask(h, team, "Approvato");
            Assert(task.State == TaskState.Approved, task.State.ToString());
            Assert(task.Assignments.All(x => x.ApprovalStatus == ApprovalStatus.Approved), "assegnazioni");
            h.Wait(() => h.B.Notifications.History(h.B.MeId).Any(x => x.Kind == NotificationKind.TaskApproved),
                "notifica");
        });

        yield return new("W13", "Task workflow", "Il rifiuto del completamento incrementa le rilavorazioni", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Rilavorato");
            h.Wait(() => h.B.Inbox().Count == 1, "inbox");
            h.B.AcceptTask(task.TaskId);
            h.Wait(() => h.B.Task(task.TaskId).State == TaskState.Accepted, "accettato");
            h.Wait(() => h.A.Task(task.TaskId).State == TaskState.Accepted, "accettato su A");
            h.B.CompleteTask(task.TaskId);
            h.Wait(() => h.A.Task(task.TaskId).State == TaskState.PendingApproval, "approvazione");
            h.A.RejectCompletionTask(task.TaskId, "manca il dettaglio");
            h.Wait(() => h.A.Task(task.TaskId).State == TaskState.Rejected, "rifiutato");
            Assert(h.A.Task(task.TaskId).ReworkCount == 1, "contatore");
            h.Wait(() => h.B.Task(task.TaskId).Assignments[0].State == AssignmentState.Reopened, "riaperta");
            Assert(h.B.Notifications.History(h.B.MeId).Any(x => x.Kind == NotificationKind.TaskRejectedByRequester),
                "notifica");
        });

        yield return new("W14", "Task workflow", "La riapertura permette di completare e approvare", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Ciclo");
            h.Wait(() => h.B.Inbox().Count == 1, "inbox");
            h.B.AcceptTask(task.TaskId);
            h.Wait(() => h.B.Task(task.TaskId).State == TaskState.Accepted, "accettato");
            h.B.CompleteTask(task.TaskId);
            h.Wait(() => h.A.Task(task.TaskId).State == TaskState.PendingApproval, "approvazione");
            h.A.RejectCompletionTask(task.TaskId, "no");
            h.Wait(() => h.B.Task(task.TaskId).State == TaskState.Rejected, "rifiutato");

            h.B.ReopenTask(task.TaskId);
            h.Wait(() => h.B.Task(task.TaskId).State == TaskState.Reopened, "riaperto");
            h.B.CompleteTask(task.TaskId);
            h.Wait(() => h.A.Task(task.TaskId).State == TaskState.PendingApproval, "seconda approvazione");
            h.A.ApproveTask(task.TaskId);
            h.Wait(() => h.B.Task(task.TaskId).State == TaskState.Approved, "approvato");
        });

        yield return new("W15", "Task workflow", "Tre rilavorazioni finiscono nell'escalation", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Escalation");
            h.Wait(() => h.A.Task(task.TaskId) != null, "task");
            h.A.Task(task.TaskId).ReworkCount = 3;
            Assert(h.A.Escalations().Any(x => x.TaskId == task.TaskId), "escalation");
        });

        yield return new("W16", "Task workflow", "L'assegnatario non può cambiare la scadenza", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Scadenza bloccata");
            h.Wait(() => h.B.Task(task.TaskId) != null, "task");
            var error = Throws<DomainException>(() => h.B.ChangeDueDate(task.TaskId, h.Clock.Now.AddDays(9)));
            Assert(error.Error == DomainError.DueDateImmutableForAssignee, error.Error.ToString());
        });

        yield return new("W17", "Task workflow", "Il richiedente può solo posticipare, con storico", () =>
        {
            using var h = Three(out var team);
            var due = h.Clock.Now.AddDays(3);
            var task = WorkflowTask(h, team, "Scadenza", dueAt: due);
            h.Wait(() => h.B.Task(task.TaskId) != null, "task");

            var error = Throws<DomainException>(() => h.A.ChangeDueDate(task.TaskId, due.AddDays(-1)));
            Assert(error.Error == DomainError.DueDateCannotBeAnticipated, error.Error.ToString());

            h.A.ChangeDueDate(task.TaskId, due.AddDays(2));
            Assert(h.A.Task(task.TaskId).DueAt == due.AddDays(2), "posticipata");
            Assert(h.A.Task(task.TaskId).History.Any(x => x.Action == "DueDateChanged"), "storico");
            h.Wait(() => h.B.Task(task.TaskId).DueAt == due.AddDays(2), "propagata");
        });

        yield return new("W18", "Task workflow", "Il trasferimento crea la nuova assegnazione", () =>
        {
            using var h = Three(out var team);
            h.A.UpdateTeam(team.TeamId, team.Name, team.Mode, team.Color,
                new TeamPolicy { AssigneeCanTransfer = true });
            h.Wait(() => h.B.Teams().FirstOrDefault(x => x.TeamId == team.TeamId)?.Policy?.AssigneeCanTransfer == true, "policy");
            var task = WorkflowTask(h, team, "Trasferibile");
            h.Wait(() => h.B.Inbox().Count == 1, "inbox");
            h.B.AcceptTask(task.TaskId);
            h.Wait(() => h.B.Task(task.TaskId).State == TaskState.Accepted, "accettato");

            h.B.TransferTask(task.TaskId, h.C.MeId);
            var transferred = h.B.Task(task.TaskId);
            Assert(transferred.Assignments.Any(x => x.UserId == h.B.MeId && x.State == AssignmentState.Rejected &&
                                                     x.RejectionReason == "transferred"), "vecchia chiusa");
            Assert(transferred.Assignments.Any(x => x.UserId == h.C.MeId &&
                                                     x.State == AssignmentState.PendingAcceptance), "nuova");
            h.Wait(() => h.C.Inbox().Any(x => x.TaskId == task.TaskId), "inbox di C");
            h.Wait(() => h.A.Task(task.TaskId).Assignments.Any(x => x.UserId == h.C.MeId), "richiedente");
        });

        yield return new("W19", "Task workflow", "Un task approvato non si trasferisce", () =>
        {
            using var h = Three(out var team);
            var task = ApprovedTask(h, team, "Approvato");
            var error = Throws<DomainException>(() => h.A.TransferTask(task.TaskId, h.C.MeId));
            Assert(error.Error == DomainError.TransferNotAllowed, error.Error.ToString());
        });

        yield return new("W20", "Task workflow", "Gli stati terminali non cambiano più", () =>
        {
            using var h = Three(out var team, TeamMode.Simple);
            var list = h.A.CreateList(team.TeamId, "Lista");
            var task = h.A.CreateTask(team.TeamId, list.ListId, "Chiuso", assigneeIds: new[] { h.B.MeId },
                approvalRequired: true);
            h.Wait(() => h.B.Task(task.TaskId) != null, "task");
            h.B.CompleteTask(task.TaskId);
            h.Wait(() => h.A.Task(task.TaskId).State == TaskState.PendingApproval, "approvazione");
            h.A.ApproveTask(task.TaskId);
            h.A.ArchiveTask(task.TaskId);

            var error = Throws<DomainException>(() => h.A.CancelTask(task.TaskId));
            Assert(error.Error == DomainError.TerminalState, error.Error.ToString());
            Assert(TaskStateMachine.IsTerminal(h.A.Task(task.TaskId).State), "terminale");
        });

        yield return new("W21", "Task workflow", "La scadenza superata porta il task a scaduto", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Scade", dueAt: h.Clock.Now.AddHours(1));
            h.Wait(() => h.A.Task(task.TaskId) != null, "task");
            h.Clock.Advance(TimeSpan.FromHours(2));
            h.A.Tick();
            Assert(h.A.Task(task.TaskId).State == TaskState.Overdue, h.A.Task(task.TaskId).State.ToString());
            Assert(h.A.Notifications.History(h.A.MeId).Any(x => x.Kind == NotificationKind.Overdue), "notifica");
        });

        yield return new("W22", "Task workflow", "Un task in ritardo accetta solo punteggi 1 e 2", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "In ritardo", dueAt: h.Clock.Now.AddDays(-1));
            h.Wait(() => h.B.Inbox().Count == 1, "inbox");
            h.B.AcceptTask(task.TaskId);
            h.Wait(() => h.B.Task(task.TaskId).State == TaskState.Accepted, "accettato");
            h.Wait(() => h.A.Task(task.TaskId).State == TaskState.Accepted, "accettato su A");
            h.B.CompleteTask(task.TaskId);
            h.Wait(() => h.A.Task(task.TaskId).State == TaskState.PendingApproval, "approvazione");
            h.A.ApproveTask(task.TaskId);

            Assert(ThankYouRules.AvailableScores(h.A.Task(task.TaskId)).SequenceEqual(new[] { 1, 2 }), "punteggi");
            var error = Throws<DomainException>(() => h.A.GiveThankYou(task.TaskId, h.B.MeId, 5));
            Assert(error.Error == DomainError.ScoreLimitedToNegative, error.Error.ToString());
            h.A.GiveThankYou(task.TaskId, h.B.MeId, 2);
        });

        // ------------------------------------------------------------ collaboration
        yield return new("C01", "Collaborazione", "Commento con menzione: notifica al menzionato", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Commenti");
            h.Wait(() => h.B.Task(task.TaskId) != null, "task");
            h.B.AddComment(task.TaskId, "ciao @User3", new[] { h.C.MeId });
            h.Wait(() => h.A.Task(task.TaskId).Comments.Count == 1, "commento");
            h.Wait(() => h.C.Notifications.History(h.C.MeId).Any(x => x.Kind == NotificationKind.MentionInComment),
                "menzione");
        });

        yield return new("C02", "Collaborazione", "L'allegato arriva ai membri con il contenuto", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Allegato");
            h.Wait(() => h.B.Task(task.TaskId) != null, "task");
            var bytes = new byte[] { 1, 2, 3, 4 };
            var attachment = h.B.AddAttachment(task.TaskId, "prova.txt", "text/plain", bytes);
            h.Wait(() => h.A.Task(task.TaskId).Attachments.Count == 1, "allegato");
            Assert(h.A.AttachmentContent(task.TaskId, attachment.AttachmentId).SequenceEqual(bytes), "contenuto");
        });

        yield return new("C03", "Collaborazione", "La nota vocale richiede audio e rispetta la durata massima", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Voce");
            h.Wait(() => h.B.Task(task.TaskId) != null, "task");

            var noAudio = Throws<DomainException>(() => h.B.AddVoiceNote(task.TaskId, null, 10));
            Assert(noAudio.Error == DomainError.VoiceNoteAudioRequired, noAudio.Error.ToString());
            var tooLong = Throws<DomainException>(() => h.B.AddVoiceNote(task.TaskId, new byte[] { 1 }, 60));
            Assert(tooLong.Error == DomainError.VoiceNoteTooLong, tooLong.Error.ToString());

            var note = h.B.AddVoiceNote(task.TaskId, new byte[] { 7, 8 }, 10);
            h.Wait(() => h.A.Task(task.TaskId).VoiceNotes.Count == 1, "nota");
            Assert(h.A.VoiceNoteContent(task.TaskId, note.VoiceNoteId).SequenceEqual(new byte[] { 7, 8 }), "audio");
        });

        yield return new("C04", "Collaborazione", "Il sottocompito si propaga e si spunta", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Sottocompiti");
            h.Wait(() => h.B.Task(task.TaskId) != null, "task");
            var subtask = h.B.AddSubtask(task.TaskId, "Controllo", true);
            h.Wait(() => h.A.Task(task.TaskId).Subtasks.Count == 1, "sottocompito");
            h.B.ToggleSubtask(task.TaskId, subtask.SubtaskId, true);
            h.Wait(() => h.A.Task(task.TaskId).Subtasks[0].Completed, "spuntato");
        });

        yield return new("C05", "Collaborazione", "Il cronometro somma il tempo e lo propaga", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Cronometro");
            h.Wait(() => h.B.Task(task.TaskId) != null, "task");
            h.B.StartStopwatch(task.TaskId);
            h.Clock.Advance(TimeSpan.FromMinutes(30));
            h.B.PauseStopwatch(task.TaskId);
            var time = h.B.Task(task.TaskId).Assignments[0].TimeSpentSeconds;
            Assert(time >= 1799, "tempo " + time);
            h.Wait(() => h.A.Task(task.TaskId).Assignments[0].TimeSpentSeconds >= 1799, "propagato");
        });

        // ------------------------------------------------------------ templates and broadcast
        yield return new("TB01", "Template e broadcast", "Il template condiviso è visibile ai membri", () =>
        {
            using var h = Three(out var team);
            h.A.SaveTemplate(team.TeamId, "Onboarding", new[]
            {
                new TemplateTaskPayload { Title = "Creare account", Priority = TaskPriority.High }
            });
            h.Wait(() => h.C.Templates(team.TeamId).Count == 1, "template");
        });

        yield return new("TB02", "Template e broadcast", "Il template crea task con checklist e priorità", () =>
        {
            using var h = Three(out var team);
            var list = h.A.CreateList(team.TeamId, "Lista");
            var template = h.A.SaveTemplate(team.TeamId, "Pacchetto", new[]
            {
                new TemplateTaskPayload
                {
                    Title = "Preparare",
                    Priority = TaskPriority.Urgent,
                    Checklist = new List<string> { "A", "B" }
                }
            });
            var created = h.A.CreateFromTemplate(team.TeamId, list.ListId, template.TemplateId);
            Assert(created.Count == 1 && created[0].Subtasks.Count == 2 && created[0].Priority == TaskPriority.Urgent,
                "task dal template");
        });

        yield return new("TB03", "Template e broadcast", "Il template si esporta e si importa", () =>
        {
            using var h = Three(out var team);
            var template = h.A.SaveTemplate(team.TeamId, "Esportabile", new[]
            {
                new TemplateTaskPayload { Title = "X" }
            });
            var json = h.A.ExportTemplate(template.TemplateId);
            var imported = h.B.ImportTemplate(team.TeamId, json);
            Assert(imported.TemplateId != template.TemplateId, "nuovo id");
            h.Wait(() => h.C.Templates(team.TeamId).Count == 2, "importato");
        });

        yield return new("TB04", "Template e broadcast", "Il broadcast arriva a tutti e i membri non lo inviano", () =>
        {
            using var h = Three(out var team);
            h.A.Broadcast(team.TeamId, "Riunione alle 15");
            h.Wait(() => h.B.Broadcasts(team.TeamId).Count == 1 && h.C.Broadcasts(team.TeamId).Count == 1, "broadcast");
            h.Wait(() => h.B.Notifications.History(h.B.MeId).Any(x => x.Kind == NotificationKind.BroadcastMessage),
                "notifica");
            var error = Throws<DomainException>(() => h.B.Broadcast(team.TeamId, "non permesso"));
            Assert(error.Error == DomainError.Forbidden, error.Error.ToString());
        });

        // ------------------------------------------------------------ feedback
        yield return new("F01", "Thank You", "I punti si assegnano solo dopo l'approvazione", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Non approvato");
            h.Wait(() => h.B.Task(task.TaskId) != null, "task");
            var error = Throws<DomainException>(() => h.A.GiveThankYou(task.TaskId, h.B.MeId, 5));
            Assert(error.Error == DomainError.ThankYouOnlyAfterApproval, error.Error.ToString());
        });

        yield return new("F02", "Thank You", "Il punteggio deve essere tra 1 e 5", () =>
        {
            using var h = Three(out var team);
            var task = ApprovedTask(h, team, "Punteggio");
            var error = Throws<DomainException>(() => h.A.GiveThankYou(task.TaskId, h.B.MeId, 6));
            Assert(error.Error == DomainError.InvalidScore, error.Error.ToString());
            var point = h.A.GiveThankYou(task.TaskId, h.B.MeId, 5);
            Assert(point.Score == 5, "punto");
        });

        yield return new("F03", "Thank You", "Reputazione, fiore e totale giornaliero", () =>
        {
            using var h = Three(out var team);
            var task = ApprovedTask(h, team, "Reputazione");
            h.A.GiveThankYou(task.TaskId, h.B.MeId, 5);
            Assert(h.A.ReputationOf(h.B.MeId) == 1, "reputazione");
            Assert(ThankYouRules.Flower(5) == FlowerState.Bloomed, "fiore");
            h.Wait(() => h.B.ReputationOf(h.B.MeId) == 1, "propagata");
            Assert(h.B.DailyPointsOf(h.B.MeId) == 5, "giornaliero");
        });

        yield return new("F04", "Thank You", "Il dettaglio è riservato agli amministratori", () =>
        {
            using var h = Three(out var team);
            var task = ApprovedTask(h, team, "Dettaglio");
            h.A.GiveThankYou(task.TaskId, h.B.MeId, 4);
            Assert(h.A.PointsOf(team.TeamId, h.B.MeId).Count == 1, "owner");
            var error = Throws<DomainException>(() => h.C.PointsOf(team.TeamId, h.B.MeId));
            Assert(error.Error == DomainError.Forbidden, error.Error.ToString());
        });

        yield return new("F05", "Thank You", "Lo stesso task non si valuta due volte", () =>
        {
            using var h = Three(out var team);
            var task = ApprovedTask(h, team, "Una volta");
            h.A.GiveThankYou(task.TaskId, h.B.MeId, 5);
            var error = Throws<DomainException>(() => h.A.GiveThankYou(task.TaskId, h.B.MeId, 4));
            Assert(error.Error == DomainError.AlreadyScored, error.Error.ToString());
        });

        // ------------------------------------------------------------ notifications and reminders
        yield return new("N01", "Notifiche", "Storico, non lette e segna tutto come letto", () =>
        {
            using var h = Harness.Create();
            h.A.Notifications.Raise(h.A.MeId, NotificationKind.NewTaskAssigned, NotificationEntityType.Task, "t1",
                "team", L.NewTaskAssigned, "A");
            h.A.Notifications.Raise(h.A.MeId, NotificationKind.TaskApproved, NotificationEntityType.Task, "t2",
                "team", L.TaskApprovedNotify, "B");
            Assert(h.A.Notifications.History(h.A.MeId).Count == 2, "storico");
            Assert(h.A.UnreadNotifications() == 2, "non lette");
            Assert(h.A.Notifications.MarkAllRead(h.A.MeId) == 2, "lette");
            Assert(h.A.UnreadNotifications() == 0, "azzerate");
        });

        yield return new("N02", "Notifiche", "Il promemoria è soppresso sui task chiusi", () =>
        {
            var clock = new FakeClock(new DateTime(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc));
            var task = new TaskItem
            {
                DueAt = clock.Now.AddHours(5),
                State = TaskState.Accepted,
                Reminders = new List<Reminder> { new() { OffsetBeforeDue = TimeSpan.FromHours(3) } }
            };
            var scheduler = new ReminderScheduler(clock.Call);
            Assert(ReminderScheduler.FireTime(task, task.Reminders[0]) == clock.Now.AddHours(2), "orario");
            Assert(scheduler.DueNow(new[] { task }).Count == 0, "non ancora");
            clock.Advance(TimeSpan.FromHours(2));
            Assert(scheduler.DueNow(new[] { task }).Count == 1, "dovuto");
            task.State = TaskState.Approved;
            Assert(scheduler.DueNow(new[] { task }).Count == 0, "approvato");
            task.State = TaskState.Cancelled;
            Assert(scheduler.DueNow(new[] { task }).Count == 0, "annullato");
            task.State = TaskState.Archived;
            Assert(scheduler.DueNow(new[] { task }).Count == 0, "archiviato");
        });

        yield return new("N03", "Notifiche", "Il promemoria arriva alla scadenza calcolata", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Promemoria", reminders: new[] { TimeSpan.FromHours(3) },
                dueAt: h.Clock.Now.AddHours(5));
            h.Wait(() => h.A.Task(task.TaskId) != null, "task");
            h.Clock.Advance(TimeSpan.FromHours(2));
            h.A.Tick();
            Assert(h.A.Task(task.TaskId).Reminders[0].Sent, "inviato");
            Assert(h.A.Notifications.History(h.A.MeId).Any(x => x.Kind == NotificationKind.DueDateApproaching),
                "notifica");
        });

        yield return new("N04", "Notifiche", "La cadenza email aggrega e rispetta l'intervallo", () =>
        {
            var clock = new FakeClock(new DateTime(2026, 12, 12, 8, 0, 0, DateTimeKind.Utc));
            var state = new TeamToDoState
            {
                Me = new UserProfile
                {
                    UserId = "1",
                    Email = "user@example.com",
                    NotificationPreferences = new NotificationPreferences
                    {
                        EmailCadence = EmailCadence.Every10Minutes,
                        EmailEnabled = true
                    }
                }
            };
            var sender = new RecordingEmailSender();
            var centre = new NotificationCenter(state, new Localizer(), sender, clock.Call);
            centre.Raise("1", NotificationKind.NewTaskAssigned, NotificationEntityType.Task, "t1", "team",
                L.NewTaskAssigned, "A");
            Assert(centre.FlushEmailAsync().GetAwaiter().GetResult() == 1, "prima email");
            centre.Raise("1", NotificationKind.TaskApproved, NotificationEntityType.Task, "t1", "team",
                L.TaskApprovedNotify, "A");
            clock.Advance(TimeSpan.FromMinutes(5));
            Assert(centre.FlushEmailAsync().GetAwaiter().GetResult() == 0, "non ancora");
            clock.Advance(TimeSpan.FromMinutes(6));
            Assert(centre.FlushEmailAsync().GetAwaiter().GetResult() == 1, "seconda email");
        });

        yield return new("N05", "Notifiche", "I trigger del ciclo di vita arrivano ai destinatari", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Ciclo notifiche");
            h.Wait(() => h.B.Inbox().Count == 1, "inbox");
            Assert(h.B.Notifications.History(h.B.MeId).Any(x => x.Kind == NotificationKind.TaskPendingAcceptance),
                "in attesa");
            h.B.AcceptTask(task.TaskId);
            h.Wait(() => h.A.Notifications.History(h.A.MeId).Any(x => x.Kind == NotificationKind.TaskAccepted),
                "accettato");
            h.B.CompleteTask(task.TaskId);
            h.Wait(() => h.A.Notifications.History(h.A.MeId).Any(x => x.Kind == NotificationKind.TaskCompleted),
                "completato");
            h.Wait(() => h.A.Notifications.History(h.A.MeId).Any(x => x.Kind == NotificationKind.TaskPendingApproval),
                "approvazione");
            h.A.ApproveTask(task.TaskId);
            h.Wait(() => h.B.Notifications.History(h.B.MeId).Any(x => x.Kind == NotificationKind.TaskApproved),
                "approvato");
        });

        // ------------------------------------------------------------ security and protocol
        yield return new("X01", "Sicurezza", "Un messaggio duplicato viene applicato una volta", () =>
        {
            using var h = Harness.Create();
            var envelope = new ProtocolEnvelope
            {
                SenderId = h.A.MeId,
                SenderName = "A",
                SenderPublicKey = h.A.State.Me.PublicKey
            }.WithPayload(new HelloPayload { UserId = h.A.MeId, DisplayName = "A", PublicKey = h.A.State.Me.PublicKey });

            h.SendEnvelope(h.A, h.B.MeId, Command.Hello, envelope);
            Thread.Sleep(200);
            Assert(h.B.ProcessPending() == 1, "primo");
            h.SendEnvelope(h.A, h.B.MeId, Command.Hello, envelope);
            Thread.Sleep(200);
            Assert(h.B.ProcessPending() == 0, "duplicato");
        });

        yield return new("X02", "Sicurezza", "Un comando da un estraneo è rifiutato", () =>
        {
            using var h = Harness.Create(4);
            var team = h.A.CreateTeam("Privato", TeamMode.Simple);
            var outsider = h.Peers[3];
            DomainException rejected = null;
            h.A.CommandRejected += (_, error) => rejected = error;
            h.SendRaw(outsider, h.A.MeId, Command.ListUpsert, new TaskList { TeamId = team.TeamId, Name = "hack" });
            h.Wait(() => rejected != null, "rifiuto");
            Assert(rejected.Error == DomainError.Forbidden, rejected.Error.ToString());
        });

        yield return new("X03", "Sicurezza", "Il join per un altro utente è rifiutato", () =>
        {
            using var h = Three(out var team);
            DomainException rejected = null;
            h.A.CommandRejected += (_, error) => rejected = error;
            h.SendRaw(h.B, h.A.MeId, Command.TeamJoin, new TeamJoinPayload
            {
                Team = team,
                Member = new Membership
                {
                    TeamId = team.TeamId,
                    UserId = h.C.MeId,
                    PublicKey = h.C.State.Me.PublicKey,
                    DisplayName = "C",
                    Status = MembershipStatus.Active
                }
            });
            h.Pump();
            h.Wait(() => rejected != null, "rifiuto");
            Assert(rejected.Error == DomainError.Forbidden, rejected.Error.ToString());
        });

        yield return new("X04", "Sicurezza", "Uno snapshot da un estraneo è ignorato", () =>
        {
            using var h = Harness.Create(4);
            var team = h.A.CreateTeam("Privato", TeamMode.Simple);
            var outsider = h.Peers[3];
            h.SendRaw(outsider, h.A.MeId, Command.SyncSnapshot, new SyncSnapshotPayload
            {
                Teams = new List<Team> { team },
                Memberships = new List<Membership>(),
                Lists = new List<TaskList> { new() { TeamId = team.TeamId, Name = "iniettata" } }
            });
            h.Pump();
            Assert(h.A.Lists(team.TeamId).Count == 0, "lista iniettata");
        });

        yield return new("X05", "Sicurezza", "Ogni transizione non prevista è rifiutata", () =>
        {
            var allowed = new HashSet<(TaskState, TaskEvent)>
            {
                (TaskState.Created, TaskEvent.SendToInbox), (TaskState.Created, TaskEvent.AssignDirect),
                (TaskState.PendingAcceptance, TaskEvent.FirstAssigneeAccepted),
                (TaskState.PendingAcceptance, TaskEvent.AssigneeRejected),
                (TaskState.Accepted, TaskEvent.StartWork), (TaskState.Reopened, TaskEvent.StartWork),
                (TaskState.Accepted, TaskEvent.Complete), (TaskState.InProgress, TaskEvent.Complete),
                (TaskState.Overdue, TaskEvent.Complete), (TaskState.Reopened, TaskEvent.Complete),
                (TaskState.CompletedByAssignees, TaskEvent.RequestApproval),
                (TaskState.CompletedByAssignees, TaskEvent.Approve), (TaskState.PendingApproval, TaskEvent.Approve),
                (TaskState.CompletedByAssignees, TaskEvent.RejectCompletion),
                (TaskState.PendingApproval, TaskEvent.RejectCompletion),
                (TaskState.Rejected, TaskEvent.Reopen), (TaskState.Approved, TaskEvent.Archive),
                (TaskState.Rejected, TaskEvent.Reassign)
            };
            foreach (var state in Enum.GetValues<TaskState>())
            {
                if (state is not (TaskState.Approved or TaskState.Overdue or TaskState.Archived or TaskState.Cancelled))
                    allowed.Add((state, TaskEvent.DueDatePassed));
                if (state is not (TaskState.Archived or TaskState.Cancelled))
                    allowed.Add((state, TaskEvent.Cancel));

                foreach (var transition in Enum.GetValues<TaskEvent>())
                {
                    var expected = allowed.Contains((state, transition));
                    Assert(TaskStateMachine.CanTransition(state, transition) == expected, $"{state}/{transition}");
                    if (!expected)
                    {
                        var error = Throws<DomainException>(() => TaskStateMachine.Next(state, transition));
                        Assert(error.Error == DomainError.InvalidTransition, "errore");
                    }
                }
            }
        });

        yield return new("X06", "Sicurezza", "Un task terminale non cambia più", () =>
        {
            var task = new TaskItem { State = TaskState.Archived };
            var error = Throws<DomainException>(() => TaskRules.EnsureNotTerminal(task));
            Assert(error.Error == DomainError.TerminalState, error.Error.ToString());
            Assert(TaskStateMachine.AllowedEvents(TaskState.Archived).Count == 0, "uscite");
            Assert(TaskStateMachine.AllowedEvents(TaskState.Cancelled).Count == 0, "uscite");
        });

        yield return new("X07", "Sicurezza", "Il cambio device recupera il team con lo snapshot", () =>
        {
            using var h = Three(out var team);
            var list = h.A.CreateList(team.TeamId, "Backlog");
            h.Wait(() => h.C.Lists(team.TeamId).Count == 1, "lista");
            var task = h.A.CreateTask(team.TeamId, list.ListId, "Da recuperare", dueAt: h.Clock.Now.AddDays(1),
                assigneeIds: new[] { h.B.MeId });
            h.Wait(() => h.B.Task(task.TaskId) != null, "task");

            var link = h.A.GetInviteLink(team.TeamId);
            h.B.Dispose();
            var transport = h.AddTransport("2", "PUB-2");
            var device = new TeamToDoService(new MemoryStateStore(), new Localizer(), h.Clock.Call);
            device.Connect(transport, "B");
            h.Peers.Add(device);
            device.JoinTeam(link);
            h.Wait(() => device.Task(task.TaskId) != null, "snapshot");
            Assert(device.Lists(team.TeamId).Count == 1, "lista recuperata");
            Assert(device.Members(team.TeamId).Count == 3, "membri recuperati");
        });

        yield return new("X08", "Sicurezza", "Una notifica per un altro destinatario è ignorata", () =>
        {
            using var h = Three(out var team);
            var before = h.C.Notifications.History(h.C.MeId).Count;
            h.SendRaw(h.A, h.C.MeId, Command.NotificationPush, new NotificationPushPayload
            {
                RecipientId = h.B.MeId,
                Kind = NotificationKind.NewTaskAssigned,
                EntityType = NotificationEntityType.Task,
                EntityId = "x",
                TeamId = team.TeamId,
                MessageKey = L.NewTaskAssigned,
                MessageArgs = new List<string> { "x" }
            });
            h.Pump();
            Assert(h.C.Notifications.History(h.C.MeId).Count == before, "notifica estranea");
        });

        yield return new("X09", "Sicurezza", "I task del team non sono visibili agli estranei", () =>
        {
            using var h = Harness.Create(4);
            var team = h.A.CreateTeam("Privato", TeamMode.Simple);
            var list = h.A.CreateList(team.TeamId, "Lista");
            var task = h.A.CreateTask(team.TeamId, list.ListId, "Segreto", assigneeIds: new[] { h.A.MeId });
            var outsider = h.Peers[3];
            Assert(outsider.TeamTasks(team.TeamId).Count == 0, "task visibili");
            Assert(outsider.Task(task.TaskId) == null, "task recuperabile");
        });
    }

    // ------------------------------------------------------------------ helpers

    private static Harness Three(out Team team, TeamMode mode = TeamMode.Workflow)
    {
        var harness = Harness.Create();
        team = harness.A.CreateTeam("Squadra", mode);
        var teamId = team.TeamId;
        harness.B.JoinTeam(harness.A.GetInviteLink(teamId));
        harness.C.JoinTeam(harness.A.GetInviteLink(teamId));
        harness.Wait(() => harness.A.Members(teamId).Count == 3, "tre membri");
        return harness;
    }

    private static TaskItem WorkflowTask(Harness h, Team team, string title, params string[] assignees) =>
        WorkflowTask(h, team, title, null, null, null, assignees);

    private static TaskItem WorkflowTask(Harness h, Team team, string title, SubtaskDraft[] subtasks,
        IEnumerable<TimeSpan> reminders = null, DateTime? dueAt = null, params string[] assignees)
    {
        var list = h.A.CreateList(team.TeamId, "Lista " + title);
        h.Wait(() => h.C.Lists(team.TeamId).Count > 0, "lista");
        var targets = assignees.Length > 0 ? assignees : new[] { h.B.MeId };
        var task = h.A.CreateTask(team.TeamId, list.ListId, title, dueAt: dueAt ?? h.Clock.Now.AddDays(2),
            assigneeIds: targets, subtasks: subtasks, reminders: reminders);
        h.Wait(() => targets.All(id => h.A.Members(team.TeamId).Any(m => m.UserId == id)), "membri");
        return task;
    }

    private static TaskItem WorkflowTask(Harness h, Team team, string title, DateTime? dueAt) =>
        WorkflowTask(h, team, title, null, null, dueAt, h.B.MeId);

    private static TaskItem WorkflowTask(Harness h, Team team, string title, IEnumerable<TimeSpan> reminders,
        DateTime? dueAt) => WorkflowTask(h, team, title, null, reminders, dueAt, h.B.MeId);

    private static TaskItem ApprovedTask(Harness h, Team team, string title)
    {
        var task = WorkflowTask(h, team, title);
        h.Wait(() => h.B.Inbox().Count == 1, "inbox");
        h.B.AcceptTask(task.TaskId);
        h.Wait(() => h.B.Task(task.TaskId).State == TaskState.Accepted, "accettato");
        h.B.CompleteTask(task.TaskId);
        h.Wait(() => h.A.Task(task.TaskId).State == TaskState.PendingApproval, "approvazione");
        h.A.ApproveTask(task.TaskId);
        h.Wait(() => h.A.Task(task.TaskId).State == TaskState.Approved, "approvato");
        return h.A.Task(task.TaskId);
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition)
            throw new Exception(message);
    }

    private static T Throws<T>(Action action) where T : Exception
    {
        try
        {
            action();
        }
        catch (T exception)
        {
            return exception;
        }
        catch (Exception exception)
        {
            throw new Exception($"atteso {typeof(T).Name}, ottenuto {exception.GetType().Name}: {exception.Message}");
        }

        throw new Exception($"atteso {typeof(T).Name}, nulla è stato lanciato");
    }
}
