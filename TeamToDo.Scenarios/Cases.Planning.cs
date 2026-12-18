using TeamToDo.Core.Domain;
using TeamToDo.Core.Services;

namespace TeamToDo.Scenarios;

internal static partial class Cases
{
    /// <summary>Projects, periods, team calendar, reports, recurrence and the employee mode.</summary>
    public static IEnumerable<Case> PlanningAll()
    {
        // ------------------------------------------------------------ projects and reports
        yield return new("PR01", "Progetti", "Il progetto si propaga e il report conta le sue attività", () =>
        {
            using var h = Three(out var team);
            var project = h.A.CreateProject(team.TeamId, "Migrazione", "MIG", h.A.MeId,
                h.Clock.Now.AddDays(-2), h.Clock.Now.AddDays(10));
            h.Wait(() => h.B.Projects(team.TeamId).Any(x => x.ProjectId == project.ProjectId), "progetto");
            var list = h.A.CreateList(team.TeamId, "Backlog", null, project.ProjectId);
            h.Wait(() => h.C.Lists(team.TeamId).Any(x => x.ListId == list.ListId &&
                                                         x.ProjectId == project.ProjectId), "lista nel progetto");

            var first = h.A.CreateTask(team.TeamId, list.ListId, "Primo", dueAt: h.Clock.Now.AddDays(3),
                assigneeIds: new[] { h.B.MeId });
            h.A.CreateTask(team.TeamId, list.ListId, "Secondo", dueAt: h.Clock.Now.AddDays(4),
                assigneeIds: new[] { h.B.MeId });
            h.Wait(() => h.B.Inbox().Count == 2, "inbox");

            h.B.AcceptTask(first.TaskId);
            h.B.CompleteTask(first.TaskId);
            h.Wait(() => h.A.Task(first.TaskId).State == TaskState.PendingApproval, "completato");
            h.A.ApproveTask(first.TaskId);
            h.Wait(() => h.A.Task(first.TaskId).State == TaskState.Approved, "approvato");

            var report = h.A.ProjectReport(project.ProjectId);
            Assert(report.Total == 2 && report.Completed == 1 && report.Open == 1,
                $"{report.Total}/{report.Completed}/{report.Open}");
            Assert(Math.Abs(report.Progress - 50) < 0.01, "progresso " + report.Progress);

            var people = h.A.PeopleReport(team.TeamId);
            Assert(people.Any(x => x.UserId == h.B.MeId && x.Completed == 1), "report persona");
        });

        yield return new("PR02", "Progetti", "Un progetto senza permesso non si crea", () =>
        {
            using var h = Three(out var team);
            h.A.UpdateTeam(team.TeamId, team.Name, team.Mode, team.Color,
                new TeamPolicy { MembersCanCreateProject = false });
            h.Wait(() => h.B.Teams().FirstOrDefault(x => x.TeamId == team.TeamId)?.Policy?.MembersCanCreateProject == false, "policy");
            var error = Throws<DomainException>(() => h.B.CreateProject(team.TeamId, "Non permesso"));
            Assert(error.Error == DomainError.Forbidden, error.Error.ToString());
        });

        // ------------------------------------------------------------ period
        yield return new("PR03", "Periodo", "Un task multi-giorno occupa tutti i giorni del periodo", () =>
        {
            var start = new DateTime(2026, 1, 1, 9, 0, 0, DateTimeKind.Local);
            var due = new DateTime(2026, 1, 5, 13, 0, 0, DateTimeKind.Local);
            var task = new TaskItem
            {
                Title = "Periodo",
                StartAt = start.ToUniversalTime(),
                DueAt = due.ToUniversalTime()
            };

            Assert(CalendarData.Covers(task, new DateTime(2026, 1, 1)), "primo giorno");
            Assert(CalendarData.Covers(task, new DateTime(2026, 1, 3)), "giorno centrale");
            Assert(CalendarData.Covers(task, new DateTime(2026, 1, 5)), "ultimo giorno");
            Assert(!CalendarData.Covers(task, new DateTime(2026, 1, 6)), "dopo la scadenza");
            Assert(CalendarData.IsMultiDay(task), "multi giorno");
            Assert(CalendarData.CountByDay(new[] { task }).Count == 5, "cinque giorni");
            Assert(CalendarData.TasksOn(new DateTime(2026, 1, 4), new[] { task }).Count == 1, "giorno 4");

            var ics = CalendarExport.BuildIcs(task);
            var expected = "DTSTART:" + start.ToUniversalTime().ToString("yyyyMMdd'T'HHmmss'Z'");
            Assert(ics.Contains(expected), expected);
        });

        yield return new("PR04", "Periodo", "L'inizio dopo la scadenza è rifiutato", () =>
        {
            using var h = Three(out var team, TeamMode.Simple);
            var list = h.A.CreateList(team.TeamId, "Lista");
            var error = Throws<DomainException>(() => h.A.CreateTask(team.TeamId, list.ListId, "Invertito",
                dueAt: h.Clock.Now.AddDays(1), assigneeIds: new[] { h.B.MeId },
                startAt: h.Clock.Now.AddDays(3)));
            Assert(error.Error == DomainError.InvalidPeriod, error.Error.ToString());

            var task = h.A.CreateTask(team.TeamId, list.ListId, "Valido",
                dueAt: h.Clock.Now.AddDays(5), assigneeIds: new[] { h.B.MeId },
                startAt: h.Clock.Now.AddDays(3));
            h.Wait(() => h.B.Task(task.TaskId) != null, "task");
            Assert(h.B.Task(task.TaskId).StartAt != null, "inizio propagato");
            var change = Throws<DomainException>(() =>
                h.A.ChangeDueDate(task.TaskId, h.Clock.Now.AddDays(1)));
            Assert(change.Error == DomainError.InvalidPeriod, change.Error.ToString());
        });

        // ------------------------------------------------------------ team calendar
        yield return new("PR05", "Calendario", "La vista team mostra i task di tutti i membri", () =>
        {
            using var h = Three(out var team);
            var list = h.A.CreateList(team.TeamId, "Lista");
            var task = h.A.CreateTask(team.TeamId, list.ListId, "Visibile al team",
                dueAt: h.Clock.Now.AddDays(1), assigneeIds: new[] { h.B.MeId });
            h.Wait(() => h.C.Task(task.TaskId) != null, "task al terzo");

            var mine = h.C.MyTasks();
            Assert(mine.All(x => x.TaskId != task.TaskId), "non è un mio task");
            Assert(h.C.TeamTasks(team.TeamId).Any(x => x.TaskId == task.TaskId), "vista team");

            var day = h.C.Task(task.TaskId).DueAt.Value.ToLocalTime().Date;
            Assert(CalendarData.TasksOn(day, h.C.TeamTasks(team.TeamId))
                .Any(x => x.TaskId == task.TaskId), "evento del team");
        });

        // ------------------------------------------------------------ recurrence
        yield return new("PR06", "Ricorrenza", "Il task ricorrente genera la scadenza successiva", () =>
        {
            using var h = Three(out var team);
            var list = h.A.CreateList(team.TeamId, "Lista");
            var due = h.Clock.Now.AddDays(1);
            var task = h.A.CreateTask(team.TeamId, list.ListId, "Rapporto", dueAt: due,
                assigneeIds: new[] { h.B.MeId }, recurrence: Recurrence.Daily);
            h.Wait(() => h.B.Inbox().Count == 1, "inbox");

            h.B.AcceptTask(task.TaskId);
            h.B.CompleteTask(task.TaskId);
            h.Wait(() => h.A.Task(task.TaskId).NextTaskId != null, "successiva");

            var next = h.A.Task(h.A.Task(task.TaskId).NextTaskId);
            Assert(next != null, "occorrenza");
            Assert(next.DueAt.Value.Date == due.ToUniversalTime().Date.AddDays(1), "scadenza " + next.DueAt);
            Assert(next.Recurrence == Recurrence.Daily, "catena");
            Assert(h.A.TeamTasks(team.TeamId).Count(x => x.Title == "Rapporto") == 2, "una sola occorrenza");
            h.Wait(() => h.B.Task(next.TaskId) != null, "propagata");
        });

        yield return new("PR07", "Ricorrenza", "La serie si ferma alla data finale", () =>
        {
            using var h = Three(out var team);
            var list = h.A.CreateList(team.TeamId, "Lista");
            var due = h.Clock.Now.AddDays(1);
            var task = h.A.CreateTask(team.TeamId, list.ListId, "Ultimo", dueAt: due,
                assigneeIds: new[] { h.B.MeId }, recurrence: Recurrence.Weekly, recurrenceUntil: due);
            h.Wait(() => h.B.Inbox().Count == 1, "inbox");

            h.B.AcceptTask(task.TaskId);
            h.B.CompleteTask(task.TaskId);
            h.Wait(() => h.A.Task(task.TaskId).State == TaskState.PendingApproval, "completato");
            Assert(h.A.Task(task.TaskId).NextTaskId == null, "nessuna occorrenza");
            Assert(h.A.TeamTasks(team.TeamId).Count(x => x.Title == "Ultimo") == 1, "una sola");
        });

        // ------------------------------------------------------------ employee mode
        yield return new("PR08", "Modalità impiegato", "Senza PIN non si entra in modalità impiegato", () =>
        {
            using var h = Three(out var team);
            var error = Throws<DomainException>(() => h.A.SetMode(UserMode.Employee));
            Assert(error.Error == DomainError.PinRequired, error.Error.ToString());
            Assert(h.A.Mode == UserMode.Boss, "boss");
        });

        yield return new("PR09", "Modalità impiegato", "In modalità impiegato non si assegnano task e si esce solo col PIN", () =>
        {
            using var h = Three(out var team);
            var list = h.A.CreateList(team.TeamId, "Lista");
            var task = h.A.CreateTask(team.TeamId, list.ListId, "Dal boss",
                dueAt: h.Clock.Now.AddDays(1), assigneeIds: new[] { h.A.MeId });
            h.Wait(() => h.A.Inbox().Count == 1, "inbox");

            h.A.SetPin("1234");
            h.A.SetMode(UserMode.Employee);
            Assert(h.A.Mode == UserMode.Employee, "impiegato");
            Assert(h.A.HasPin, "pin");

            var create = Throws<DomainException>(() => h.A.CreateTask(team.TeamId, list.ListId, "Dal dipendente"));
            Assert(create.Error == DomainError.Forbidden, create.Error.ToString());
            var assign = Throws<DomainException>(() => h.A.AssignTask(task.TaskId, new[] { h.C.MeId }));
            Assert(assign.Error == DomainError.Forbidden, assign.Error.ToString());
            var listCreate = Throws<DomainException>(() => h.A.CreateList(team.TeamId, "Dal dipendente"));
            Assert(listCreate.Error == DomainError.Forbidden, listCreate.Error.ToString());

            // L'impiegato esegue e comunica l'avanzamento.
            h.A.AcceptTask(task.TaskId);
            h.A.StartTask(task.TaskId);

            var wrong = Throws<DomainException>(() => h.A.ExitEmployeeMode("9999"));
            Assert(wrong.Error == DomainError.WrongPin, wrong.Error.ToString());
            h.A.ExitEmployeeMode("1234");
            Assert(h.A.Mode == UserMode.Boss, "boss");

            h.A.CreateTask(team.TeamId, list.ListId, "Di nuovo dal boss",
                dueAt: h.Clock.Now.AddDays(2), assigneeIds: new[] { h.B.MeId });
        });
    }
}
