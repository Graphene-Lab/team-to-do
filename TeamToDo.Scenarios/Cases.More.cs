using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;
using TeamToDo.Core.Protocol;
using TeamToDo.Core.Services;

namespace TeamToDo.Scenarios;

internal static partial class Cases
{
    /// <summary>Cases that complete the coverage: permissions, multi assignee, visibility, calendar,
    /// speech, remote validation, roles, templates and stopwatch.</summary>
    public static IEnumerable<Case> MoreAll()
    {
        // ------------------------------------------------------------ permissions
        yield return new("P01", "Permessi", "La matrice dei permessi rispetta il ruolo", () =>
        {
            var owner = new ActorContext { Role = TeamRole.Owner, Policy = new TeamPolicy() };
            var admin = new ActorContext { Role = TeamRole.Admin, Policy = new TeamPolicy() };
            var requester = new ActorContext { Role = TeamRole.Member, IsRequester = true, HasTaskAccess = true };
            var assignee = new ActorContext { Role = TeamRole.Member, IsAssignee = true, HasTaskAccess = true };
            var member = new ActorContext { Role = TeamRole.Member, HasTaskAccess = true };
            var outsider = new ActorContext { Role = TeamRole.Member, HasTaskAccess = false };

            Assert(PermissionMatrix.Check(TeamAction.RemoveMembers, owner).Allowed, "owner rimuove");
            Assert(!PermissionMatrix.Check(TeamAction.RemoveMembers, admin).Allowed == false, "admin rimuove");
            Assert(!PermissionMatrix.Check(TeamAction.RemoveMembers, member).Allowed, "membro non rimuove");
            Assert(PermissionMatrix.Check(TeamAction.ApproveTask, requester).Allowed, "richiedente approva");
            Assert(!PermissionMatrix.Check(TeamAction.ApproveTask, assignee).Allowed, "assegnatario non approva");
            Assert(PermissionMatrix.Check(TeamAction.AcceptTask, assignee).Allowed, "assegnatario accetta");
            Assert(!PermissionMatrix.Check(TeamAction.AcceptTask, member).Allowed, "membro non accetta");
            Assert(PermissionMatrix.Check(TeamAction.Comment, member).Allowed, "membro con accesso commenta");
            Assert(!PermissionMatrix.Check(TeamAction.Comment, outsider).Allowed, "senza accesso non commenta");
            Assert(PermissionMatrix.Check(TeamAction.UseStopwatch, assignee).Allowed, "cronometro");
            Assert(!PermissionMatrix.Check(TeamAction.CreateReminder, assignee).Allowed, "promemoria");
            Assert(PermissionMatrix.Check(TeamAction.CreateReminder, requester).Allowed, "richiedente promemoria");
            Assert(!PermissionMatrix.Check(TeamAction.SendBroadcast, member).Allowed, "broadcast");
            Assert(PermissionMatrix.Check(TeamAction.SendBroadcast, admin).Allowed, "admin broadcast");
        });

        yield return new("P02", "Permessi", "Un membro non crea liste se la policy lo vieta", () =>
        {
            using var h = Three(out var team);
            var error = Throws<DomainException>(() => h.B.CreateList(team.TeamId, "Non permessa"));
            Assert(error.Error == DomainError.Forbidden, error.Error.ToString());
        });

        yield return new("P03", "Permessi", "Un membro non crea task se la policy lo vieta", () =>
        {
            using var h = Three(out var team);
            var list = h.A.CreateList(team.TeamId, "Lista");
            h.Wait(() => h.B.Lists(team.TeamId).Count == 1, "lista");
            h.A.UpdateTeam(team.TeamId, team.Name, team.Mode, team.Color, new TeamPolicy { MembersCanCreateTask = false });
            // The check runs on B, so the policy must have reached B, not only C.
            h.Wait(() => h.B.Teams().FirstOrDefault(x => x.TeamId == team.TeamId)?.Policy?.MembersCanCreateTask == false, "policy");
            var error = Throws<DomainException>(() => h.B.CreateTask(team.TeamId, list.ListId, "Non permesso"));
            Assert(error.Error == DomainError.Forbidden, error.Error.ToString());
        });

        yield return new("P04", "Permessi", "Un membro non assegna senza delega", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Assegnazione");
            h.Wait(() => h.B.Task(task.TaskId) != null, "task");
            var error = Throws<DomainException>(() => h.B.AssignTask(task.TaskId, new[] { h.C.MeId }));
            Assert(error.Error == DomainError.Forbidden, error.Error.ToString());
        });

        yield return new("P05", "Permessi", "L'assegnatario non crea promemoria", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Promemoria non permesso");
            h.Wait(() => h.B.Task(task.TaskId) != null, "task");
            var error = Throws<DomainException>(() => h.B.SetReminders(task.TaskId,
                new[] { new Reminder { OffsetBeforeDue = TimeSpan.FromHours(1) } }));
            Assert(error.Error == DomainError.Forbidden, error.Error.ToString());
        });

        yield return new("P06", "Permessi", "L'assegnatario non trasferisce se la policy lo vieta", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Trasferimento non permesso");
            h.Wait(() => h.B.Task(task.TaskId) != null, "task");
            var error = Throws<DomainException>(() => h.B.TransferTask(task.TaskId, h.C.MeId));
            Assert(error.Error == DomainError.Forbidden, error.Error.ToString());
        });

        yield return new("P07", "Permessi", "L'assegnatario non aggiunge checklist se la policy lo vieta", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Checklist non permessa");
            h.Wait(() => h.B.Task(task.TaskId) != null, "task");
            h.A.UpdateTeam(team.TeamId, team.Name, team.Mode, team.Color,
                new TeamPolicy { AssigneeCanCreateSubtask = false });
            h.Wait(() => h.C.Teams().FirstOrDefault(x => x.TeamId == team.TeamId)?.Policy?.AssigneeCanCreateSubtask == false, "policy");
            var error = Throws<DomainException>(() => h.B.AddSubtask(task.TaskId, "Non permesso", true));
            Assert(error.Error == DomainError.Forbidden, error.Error.ToString());
        });

        yield return new("P08", "Permessi", "Un membro non modifica le impostazioni del team", () =>
        {
            using var h = Three(out var team);
            var error = Throws<DomainException>(() =>
                h.B.UpdateTeam(team.TeamId, "Hack", TeamMode.Simple, "#000000", new TeamPolicy()));
            Assert(error.Error == DomainError.Forbidden, error.Error.ToString());
        });

        yield return new("P09", "Permessi", "Un membro non rimuove altri membri", () =>
        {
            using var h = Three(out var team);
            var error = Throws<DomainException>(() => h.B.RemoveMember(team.TeamId, h.C.MeId));
            Assert(error.Error == DomainError.Forbidden, error.Error.ToString());
        });

        yield return new("P10", "Permessi", "L'assegnatario non approva il proprio lavoro", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Auto approvazione");
            h.Wait(() => h.B.Inbox().Count == 1, "inbox");
            h.B.AcceptTask(task.TaskId);
            h.Wait(() => h.B.Task(task.TaskId).State == TaskState.Accepted, "accettato");
            h.B.CompleteTask(task.TaskId);
            h.Wait(() => h.B.Task(task.TaskId).State == TaskState.PendingApproval, "approvazione");
            var error = Throws<DomainException>(() => h.B.ApproveTask(task.TaskId));
            Assert(error.Error == DomainError.Forbidden, error.Error.ToString());
        });

        // ------------------------------------------------------------ display name
        yield return new("D01", "Identità", "Il nome visualizzato si propaga ai membri", () =>
        {
            using var h = Three(out var team);
            h.A.SetDisplayName("Andrea");
            h.Wait(() => h.B.Members(team.TeamId).FirstOrDefault(x => x.UserId == h.A.MeId)?.DisplayName == "Andrea", "B");
            h.Wait(() => h.C.Members(team.TeamId).FirstOrDefault(x => x.UserId == h.A.MeId)?.DisplayName == "Andrea", "C");
            Assert(h.A.State.Me.DisplayName == "Andrea", "locale");
        });

        yield return new("D02", "Identità", "Un nome visualizzato vuoto è rifiutato", () =>
        {
            using var h = Harness.Create();
            var error = Throws<DomainException>(() => h.A.SetDisplayName(" "));
            Assert(error.Error == DomainError.DisplayNameRequired, error.Error.ToString());
        });

        yield return new("D03", "Identità", "Il codice del contatto letto dal QR aggiunge il contatto", () =>
        {
            using var h = Harness.Create();
            // The QR code of the profile page encodes exactly this string.
            var code = ContactCard.Create(h.B.MeId, "Bruno", h.B.State.Me.PublicKey);
            Assert(code.StartsWith(ContactCard.Prefix, StringComparison.Ordinal), "prefisso");

            h.A.AddContact(ContactCard.Parse(code));
            var contact = h.A.Contacts().FirstOrDefault(x => x.UserId == h.B.MeId);
            Assert(contact != null, "contatto assente");
            Assert(contact.PublicKey == h.B.State.Me.PublicKey, "chiave pubblica");
            Assert(contact.DisplayName == "Bruno", "nome");

            // The scanner may hand back the payload without the prefix.
            var bare = code[ContactCard.Prefix.Length..];
            Assert(ContactCard.Parse(bare).UserId == h.B.MeId, "senza prefisso");

            var rejected = Throws<DomainException>(() => ContactCard.Parse("non-un-codice"));
            Assert(rejected.Error == DomainError.InvalidInvite, rejected.Error.ToString());
        });

        // ------------------------------------------------------------ multi assignee
        yield return new("M01", "Multi assegnatario", "Il task è attivo alla prima accettazione", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Due accettazioni", h.B.MeId, h.C.MeId);
            h.Wait(() => h.B.Inbox().Count == 1 && h.C.Inbox().Count == 1, "inbox");
            h.B.AcceptTask(task.TaskId);
            h.Wait(() => h.A.Task(task.TaskId).Assignments.FirstOrDefault(x => x.UserId == h.B.MeId)?.State == AssignmentState.Accepted,
                "primo");
            Assert(h.A.Task(task.TaskId).State == TaskState.Accepted, h.A.Task(task.TaskId).State.ToString());
            h.C.AcceptTask(task.TaskId);
            h.Wait(() => h.A.Task(task.TaskId).Assignments.FirstOrDefault(x => x.UserId == h.C.MeId)?.State == AssignmentState.Accepted,
                "secondo");
            Assert(h.A.Task(task.TaskId).State == TaskState.Accepted, h.A.Task(task.TaskId).State.ToString());
        });

        yield return new("M02", "Multi assegnatario", "L'approvazione arriva solo quando tutti completano", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Due completamenti", h.B.MeId, h.C.MeId);
            h.Wait(() => h.B.Inbox().Count == 1 && h.C.Inbox().Count == 1, "inbox");
            h.B.AcceptTask(task.TaskId);
            h.C.AcceptTask(task.TaskId);
            h.Wait(() => h.A.Task(task.TaskId).State == TaskState.Accepted, "accettato");
            h.B.CompleteTask(task.TaskId);
            h.Wait(() => h.A.Task(task.TaskId).Assignments.FirstOrDefault(x => x.UserId == h.B.MeId)?.State == AssignmentState.Completed,
                "primo completato");
            Assert(h.A.Task(task.TaskId).State != TaskState.PendingApproval, "approvazione anticipata");
            h.C.CompleteTask(task.TaskId);
            h.Wait(() => h.A.Task(task.TaskId).State == TaskState.PendingApproval, "approvazione");
        });

        yield return new("M04", "Multi assegnatario", "Chi ha accettato completa senza attendere gli altri", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Completa subito", h.B.MeId, h.C.MeId);
            h.Wait(() => h.B.Inbox().Count == 1 && h.C.Inbox().Count == 1, "inbox");
            h.B.AcceptTask(task.TaskId);
            h.Wait(() => h.A.Task(task.TaskId).State == TaskState.Accepted, "attivo");
            h.B.CompleteTask(task.TaskId);
            h.Wait(() => h.A.Task(task.TaskId).Assignments.FirstOrDefault(x => x.UserId == h.B.MeId)?.State == AssignmentState.Completed,
                "completato");
            Assert(h.A.Task(task.TaskId).State != TaskState.PendingApproval, "approvazione anticipata");
            h.C.AcceptTask(task.TaskId);
            h.C.CompleteTask(task.TaskId);
            h.Wait(() => h.A.Task(task.TaskId).State == TaskState.PendingApproval, "approvazione");
        });

        yield return new("M03", "Multi assegnatario", "Dopo un rifiuto il richiedente riassegna", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Riassegnabile");
            h.Wait(() => h.B.Inbox().Count == 1, "inbox");
            h.B.RejectTask(task.TaskId, "non disponibile");
            h.Wait(() => h.A.Task(task.TaskId).State == TaskState.Rejected, "rifiutato");

            h.A.AssignTask(task.TaskId, new[] { h.C.MeId });
            h.Wait(() => h.A.Task(task.TaskId).State == TaskState.PendingAcceptance, "inviato di nuovo");
            h.Wait(() => h.C.Inbox().Any(x => x.TaskId == task.TaskId), "inbox di C");
            h.C.AcceptTask(task.TaskId);
            h.Wait(() => h.A.Task(task.TaskId).State == TaskState.Accepted, "accettato");
        });

        // ------------------------------------------------------------ visibility and details
        yield return new("S01", "Visibilità", "Il task non è visibile prima della data di inizio", () =>
        {
            using var h = Three(out var team);
            var list = h.A.CreateList(team.TeamId, "Lista");
            h.Wait(() => h.C.Lists(team.TeamId).Count == 1, "lista");
            var task = h.A.CreateTask(team.TeamId, list.ListId, "Futuro", dueAt: h.Clock.Now.AddDays(3),
                assigneeIds: new[] { h.B.MeId }, startVisibilityAt: h.Clock.Now.AddDays(1));
            h.Wait(() => h.B.Task(task.TaskId) != null, "task");
            Assert(h.B.MyTasks().All(x => x.TaskId != task.TaskId), "visibile nei miei task");
            Assert(h.B.Inbox().All(x => x.TaskId != task.TaskId), "visibile in inbox");
            h.Clock.Advance(TimeSpan.FromDays(1).Add(TimeSpan.FromHours(1)));
            Assert(h.B.MyTasks().Any(x => x.TaskId == task.TaskId), "non visibile dopo");
            Assert(h.B.Inbox().Any(x => x.TaskId == task.TaskId), "non in inbox dopo");
        });

        yield return new("S02", "Visibilità", "Descrizione e priorità si propagano", () =>
        {
            using var h = Three(out var team);
            var list = h.A.CreateList(team.TeamId, "Lista");
            h.Wait(() => h.C.Lists(team.TeamId).Count == 1, "lista");
            var task = h.A.CreateTask(team.TeamId, list.ListId, "Dettagliata", "Il dettaglio",
                h.Clock.Now.AddDays(2), TaskPriority.High, new[] { h.B.MeId });
            h.Wait(() => h.B.Task(task.TaskId)?.Priority == TaskPriority.High, "priorità");
            Assert(h.B.Task(task.TaskId).Description == "Il dettaglio", "descrizione");
        });

        // ------------------------------------------------------------ notifications extra
        yield return new("N06", "Notifiche", "Più promemoria si ricalcolano dopo il posticipo", () =>
        {
            using var h = Three(out var team);
            var due = h.Clock.Now.AddHours(10);
            var task = WorkflowTask(h, team, "Due promemoria", null,
                new[] { TimeSpan.FromHours(5), TimeSpan.FromHours(2) }, due, h.B.MeId);
            h.Wait(() => h.A.Task(task.TaskId) != null, "task");
            h.A.ChangeDueDate(task.TaskId, due.AddHours(2));
            var updated = h.A.Task(task.TaskId);
            Assert(updated.Reminders.Count == 2 && updated.Reminders.All(x => !x.Sent), "promemoria");
            Assert(ReminderScheduler.FireTime(updated, updated.Reminders[0]) == due.AddHours(2) - TimeSpan.FromHours(5),
                "ricalcolato");
        });

        yield return new("N07", "Notifiche", "Il digest email contiene il testo e rispetta la disattivazione", () =>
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
                L.NewTaskAssigned, "Task X");
            Assert(centre.FlushEmailAsync().GetAwaiter().GetResult() == 1, "invio");
            Assert(sender.Sent[0].Body.Contains("Task X"), "corpo");
            Assert(sender.Sent[0].Subject == new Localizer().Get(L.AppName), "oggetto");

            state.Me.NotificationPreferences.EmailCadence = EmailCadence.Disabled;
            centre.Raise("1", NotificationKind.TaskApproved, NotificationEntityType.Task, "t1", "team",
                L.TaskApprovedNotify, "Task X");
            clock.Advance(TimeSpan.FromHours(1));
            Assert(centre.FlushEmailAsync().GetAwaiter().GetResult() == 0, "disattivata");
        });

        yield return new("N08", "Notifiche", "Con le notifiche in-app spente lo storico resta vuoto", () =>
        {
            var state = new TeamToDoState
            {
                Me = new UserProfile
                {
                    UserId = "1",
                    NotificationPreferences = new NotificationPreferences
                    {
                        InAppEnabled = false,
                        PushEnabled = true,
                        EmailEnabled = false
                    }
                }
            };
            var centre = new NotificationCenter(state, new Localizer(), null, () => DateTime.UtcNow);
            centre.Raise("1", NotificationKind.NewTaskAssigned, NotificationEntityType.Task, "t1", "team",
                L.NewTaskAssigned, "X");
            Assert(centre.History("1").Count == 0, "storico");
            Assert(centre.UnreadCount("1") == 0, "non lette");
            Assert(state.Notifications.Any(x => x.Channel == NotificationChannel.Push), "canale push");
        });

        yield return new("N09", "Notifiche", "Il testo della notifica è formattato con gli argomenti", () =>
        {
            var state = new TeamToDoState
            {
                Me = new UserProfile
                {
                    UserId = "1",
                    NotificationPreferences = new NotificationPreferences { InAppEnabled = true, EmailEnabled = false }
                }
            };
            var centre = new NotificationCenter(state, new Localizer(), null, () => DateTime.UtcNow);
            centre.Raise("1", NotificationKind.NewTaskAssigned, NotificationEntityType.Task, "t1", "team",
                L.NewTaskAssigned, "Task Z");
            Assert(centre.Text(centre.History("1")[0]).Contains("Task Z"), "testo");
        });

        // ------------------------------------------------------------ calendar
        yield return new("CAL01", "Calendario", "L'export .ics contiene l'evento e ignora i task senza scadenza", () =>
        {
            var task = new TaskItem
            {
                Title = "Evento; con, caratteri",
                Description = "linea1\nlinea2",
                DueAt = new DateTime(2026, 12, 13, 18, 0, 0, DateTimeKind.Utc)
            };
            var ics = CalendarExport.BuildIcs(task);
            Assert(ics.Contains("BEGIN:VEVENT") && ics.Contains("DTSTART:20261213T180000Z"), "evento");
            Assert(ics.Contains("Evento\\; con\\, caratteri"), "escape");
            Assert(ics.Contains("linea1\\nlinea2"), "descrizione");
            var empty = CalendarExport.BuildIcs(new TaskItem());
            Assert(empty.Contains("BEGIN:VCALENDAR") && !empty.Contains("BEGIN:VEVENT"), "senza scadenza");
        });

        yield return new("CAL02", "Calendario", "I task sono raggruppati per giorno e colorati per team", () =>
        {
            var now = new DateTime(2026, 12, 13, 9, 0, 0, DateTimeKind.Utc);
            var team = new Team { Color = "#123456" };
            var today = new TaskItem { Title = "Oggi", DueAt = now.Date.AddHours(18) };
            var tomorrow = new TaskItem { Title = "Domani", DueAt = now.Date.AddDays(1).AddHours(18) };
            var noDue = new TaskItem { Title = "Senza scadenza" };
            var tasks = new[] { today, tomorrow, noDue };

            Assert(CalendarData.TasksOn(now.Date, tasks, now).Single().Title == "Oggi", "giorno");
            var counts = CalendarData.CountByDay(tasks);
            Assert(counts.Count == 2 && counts[now.Date] == 1 && counts[now.Date.AddDays(1)] == 1, "conteggi");
            Assert(CalendarData.TeamColour(today, team) == "#123456", "colore");
        });

        yield return new("CAL03", "Calendario", "Un task non visibile prima della data di inizio non compare", () =>
        {
            var now = new DateTime(2026, 12, 13, 9, 0, 0, DateTimeKind.Utc);
            var task = new TaskItem
            {
                Title = "Futuro",
                DueAt = now.AddDays(2),
                StartVisibilityAt = now.AddDays(1)
            };
            Assert(CalendarData.TasksOn(now.Date.AddDays(2), new[] { task }, now).Count == 0, "nascosto");
            Assert(CalendarData.TasksOn(now.Date.AddDays(2), new[] { task }, now.AddDays(1)).Count == 1, "visibile");
        });

        // ------------------------------------------------------------ speech
        yield return new("SP01", "Creazione vocale", "Il parser riconosce le sei lingue", () =>
        {
            var members = new List<Membership>
            {
                new() { UserId = "2", DisplayName = "Mario", Status = MembershipStatus.Active }
            };
            var now = new DateTime(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

            var italian = SpeechTaskParser.Parse("Compra il latte, assegnalo a tutti", members, now);
            Assert(italian.Title.Contains("latte") && italian.AssignToAll, "it");
            var english = SpeechTaskParser.Parse("Buy milk tomorrow, urgent", members, now);
            Assert(english.DueAt == now.Date.AddDays(1).AddHours(18) && english.Priority == TaskPriority.Urgent, "en");
            Assert(SpeechTaskParser.Parse("Acheter du pain demain", members, now).DueAt == now.Date.AddDays(1).AddHours(18), "fr");
            Assert(SpeechTaskParser.Parse("Comprar leche mañana", members, now).DueAt == now.Date.AddDays(1).AddHours(18), "es");
            Assert(SpeechTaskParser.Parse("Milch kaufen morgen", members, now).DueAt == now.Date.AddDays(1).AddHours(18), "de");
            Assert(SpeechTaskParser.Parse("Купить молоко, назначить всем", members, now).AssignToAll, "ru");
            var named = SpeechTaskParser.Parse("Prepara il report per Mario tra 3 giorni", members, now);
            Assert(named.AssigneeIds.SequenceEqual(new[] { "2" }) &&
                   named.DueAt == now.Date.AddDays(3).AddHours(18), "nome e giorni");
        });

        // ------------------------------------------------------------ remote validation
        yield return new("SEC01", "Sicurezza", "Un'approvazione remota fuori stato è rifiutata", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Approvazione anticipata");
            h.Wait(() => h.B.Task(task.TaskId) != null, "task");
            DomainException rejected = null;
            h.B.CommandRejected += (_, error) => rejected = error;
            h.SendRaw(h.A, h.B.MeId, Command.TaskApprove, new TaskActionPayload { TaskId = task.TaskId });
            h.Wait(() => rejected != null, "rifiuto");
            Assert(rejected.Error == DomainError.InvalidTransition, rejected.Error.ToString());
        });

        yield return new("SEC02", "Sicurezza", "Un trasferimento remoto da un estraneo è rifiutato", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Trasferimento remoto");
            h.Wait(() => h.B.Task(task.TaskId) != null, "task");
            DomainException rejected = null;
            h.B.CommandRejected += (_, error) => rejected = error;
            h.SendRaw(h.C, h.B.MeId, Command.TaskTransfer, new TaskTransferPayload
            {
                Task = task,
                FromUserId = h.A.MeId,
                ToUserId = h.C.MeId,
                ToPublicKey = h.C.State.Me.PublicKey,
                ToDisplayName = "C"
            });
            h.Wait(() => rejected != null, "rifiuto");
            Assert(rejected.Error == DomainError.Forbidden, rejected.Error.ToString());
        });

        yield return new("SEC03", "Sicurezza", "Un cambio scadenza remoto da un membro è rifiutato", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Scadenza remota");
            h.Wait(() => h.B.Task(task.TaskId) != null, "task");
            DomainException rejected = null;
            h.B.CommandRejected += (_, error) => rejected = error;
            h.SendRaw(h.C, h.B.MeId, Command.TaskDueDateChanged, new DueDateChangedPayload
            {
                TaskId = task.TaskId,
                NewDueUtc = h.Clock.Now.AddDays(10),
                AuthorId = h.C.MeId
            });
            h.Wait(() => rejected != null, "rifiuto");
            Assert(rejected.Error == DomainError.Forbidden, rejected.Error.ToString());
        });

        yield return new("SEC04", "Sicurezza", "Un promemoria remoto dall'assegnatario è rifiutato", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Promemoria remoto");
            h.Wait(() => h.A.Task(task.TaskId) != null, "task");
            DomainException rejected = null;
            h.A.CommandRejected += (_, error) => rejected = error;
            h.SendRaw(h.B, h.A.MeId, Command.ReminderSet, task);
            h.Wait(() => rejected != null, "rifiuto");
            Assert(rejected.Error == DomainError.Forbidden, rejected.Error.ToString());
        });

        yield return new("SEC05", "Sicurezza", "Solo l'admin cambia i ruoli, ognuno il proprio nome", () =>
        {
            using var h = Three(out var team);
            DomainException rejected = null;
            h.A.CommandRejected += (_, error) => rejected = error;
            h.SendRaw(h.B, h.A.MeId, Command.MembershipChanged, new MembershipChangedPayload
            {
                Member = new Membership
                {
                    TeamId = team.TeamId,
                    UserId = h.C.MeId,
                    DisplayName = "C",
                    Role = TeamRole.Admin,
                    Status = MembershipStatus.Active
                }
            });
            h.Wait(() => rejected != null, "rifiuto");
            Assert(rejected.Error == DomainError.Forbidden, rejected.Error.ToString());

            h.SendRaw(h.B, h.A.MeId, Command.MembershipChanged, new MembershipChangedPayload
            {
                Member = new Membership
                {
                    TeamId = team.TeamId,
                    UserId = h.B.MeId,
                    DisplayName = "Bruno",
                    Status = MembershipStatus.Active
                }
            });
            h.Wait(() => h.A.Members(team.TeamId).FirstOrDefault(x => x.UserId == h.B.MeId)?.DisplayName == "Bruno", "nome");
        });

        yield return new("SEC06", "Sicurezza", "Un membro non modifica il team via protocollo", () =>
        {
            using var h = Three(out var team);
            DomainException rejected = null;
            h.B.CommandRejected += (_, error) => rejected = error;
            h.SendRaw(h.C, h.B.MeId, Command.TeamUpsert, new Team
            {
                TeamId = team.TeamId,
                Name = "Hack",
                OwnerId = h.A.MeId,
                Mode = TeamMode.Simple
            });
            h.Wait(() => rejected != null, "rifiuto");
            Assert(rejected.Error == DomainError.Forbidden, rejected.Error.ToString());
            Assert(h.B.Teams().First(x => x.TeamId == team.TeamId).Name == "Squadra", "nome cambiato");
        });

        yield return new("SEC07", "Sicurezza", "Un membro non invia broadcast via protocollo", () =>
        {
            using var h = Three(out var team);
            DomainException rejected = null;
            h.A.CommandRejected += (_, error) => rejected = error;
            h.SendRaw(h.B, h.A.MeId, Command.BroadcastPost, new BroadcastMessage
            {
                TeamId = team.TeamId,
                SenderId = h.B.MeId,
                Body = "non permesso"
            });
            h.Wait(() => rejected != null, "rifiuto");
            Assert(rejected.Error == DomainError.Forbidden, rejected.Error.ToString());
        });

        yield return new("SEC08", "Sicurezza", "Solo il richiedente assegna i punti via protocollo", () =>
        {
            using var h = Three(out var team);
            var task = ApprovedTask(h, team, "Punti remoti");
            DomainException rejected = null;
            h.A.CommandRejected += (_, error) => rejected = error;
            h.SendRaw(h.C, h.A.MeId, Command.ThankYouPost, new ThankYouPoint
            {
                TaskId = task.TaskId,
                AssignmentId = task.Assignments[0].AssignmentId,
                FromUserId = h.C.MeId,
                ToUserId = h.B.MeId,
                Score = 5
            });
            h.Wait(() => rejected != null, "rifiuto");
            Assert(rejected.Error == DomainError.Forbidden, rejected.Error.ToString());
        });

        // ------------------------------------------------------------ roles and templates
        yield return new("T11", "Team", "L'ultimo owner non si può declassare", () =>
        {
            using var h = Three(out var team);
            var error = Throws<DomainException>(() => h.A.SetRole(team.TeamId, h.A.MeId, TeamRole.Member));
            Assert(error.Error == DomainError.TeamNeedsOwner, error.Error.ToString());
        });

        yield return new("T12", "Team", "Un membro rimosso può rientrare col link", () =>
        {
            using var h = Three(out var team);
            var link = h.A.GetInviteLink(team.TeamId);
            h.A.RemoveMember(team.TeamId, h.B.MeId);
            h.Wait(() => h.B.Members(team.TeamId).All(x => x.UserId != h.B.MeId), "rimosso");
            h.B.JoinTeam(link);
            h.Wait(() => h.A.Members(team.TeamId).Any(x => x.UserId == h.B.MeId &&
                                                            x.Status == MembershipStatus.Active), "rientrato");
        });

        yield return new("T13", "Team", "La rimozione annulla il task senza altri assegnatari", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Pendente");
            h.Wait(() => h.B.Inbox().Count == 1, "inbox");
            h.A.RemoveMember(team.TeamId, h.B.MeId);
            Assert(h.A.Task(task.TaskId).State == TaskState.Cancelled, h.A.Task(task.TaskId).State.ToString());
            h.Wait(() => h.C.Task(task.TaskId).State == TaskState.Cancelled, "propagato");
        });

        yield return new("TB05", "Template e broadcast", "Un template privato non si usa né si esporta", () =>
        {
            using var h = Three(out var team);
            var list = h.A.CreateList(team.TeamId, "Lista");
            var template = h.A.SaveTemplate(team.TeamId, "Privato", new[]
            {
                new TemplateTaskPayload { Title = "X" }
            }, shared: false);
            Assert(h.B.Templates(team.TeamId).All(x => x.TemplateId != template.TemplateId), "visibile");
            var use = Throws<DomainException>(() => h.B.CreateFromTemplate(team.TeamId, list.ListId, template.TemplateId));
            Assert(use.Error is DomainError.Forbidden or DomainError.NotFound, use.Error.ToString());
            var export = Throws<DomainException>(() => h.B.ExportTemplate(template.TemplateId));
            Assert(export.Error is DomainError.Forbidden or DomainError.NotFound, export.Error.ToString());
        });

        // ------------------------------------------------------------ stopwatch resume
        yield return new("C06", "Collaborazione", "Il cronometro somma più sessioni", () =>
        {
            using var h = Three(out var team);
            var task = WorkflowTask(h, team, "Due sessioni");
            h.Wait(() => h.B.Task(task.TaskId) != null, "task");
            h.B.StartStopwatch(task.TaskId);
            h.Clock.Advance(TimeSpan.FromMinutes(10));
            h.B.PauseStopwatch(task.TaskId);
            h.B.StartStopwatch(task.TaskId);
            h.Clock.Advance(TimeSpan.FromMinutes(5));
            h.B.PauseStopwatch(task.TaskId);
            var time = h.B.Task(task.TaskId).Assignments[0].TimeSpentSeconds;
            Assert(time >= 899, "tempo " + time);
            h.Wait(() => h.A.Task(task.TaskId).Assignments[0].TimeSpentSeconds >= 899, "propagato");
        });
    }
}
