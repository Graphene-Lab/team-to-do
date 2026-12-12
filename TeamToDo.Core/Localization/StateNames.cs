using TeamToDo.Core.Domain;

namespace TeamToDo.Core.Localization;

/// <summary>Localised names of the task states, one table per language.</summary>
internal static class StateNames
{
    internal static readonly Dictionary<Language, Dictionary<TaskState, string>> Map = new()
    {
        [Language.En] = new()
        {
            [TaskState.Created] = "Draft",
            [TaskState.PendingAcceptance] = "Waiting for acceptance",
            [TaskState.Accepted] = "Accepted",
            [TaskState.InProgress] = "In progress",
            [TaskState.CompletedByAssignees] = "Completed by the assignees",
            [TaskState.PendingApproval] = "Waiting for approval",
            [TaskState.Approved] = "Approved",
            [TaskState.Rejected] = "Rejected",
            [TaskState.Reopened] = "Reopened",
            [TaskState.Overdue] = "Overdue",
            [TaskState.Cancelled] = "Cancelled",
            [TaskState.Archived] = "Archived"
        },
        [Language.It] = new()
        {
            [TaskState.Created] = "Bozza",
            [TaskState.PendingAcceptance] = "In attesa di accettazione",
            [TaskState.Accepted] = "Accettato",
            [TaskState.InProgress] = "In corso",
            [TaskState.CompletedByAssignees] = "Completato dagli assegnatari",
            [TaskState.PendingApproval] = "In attesa di approvazione",
            [TaskState.Approved] = "Approvato",
            [TaskState.Rejected] = "Rifiutato",
            [TaskState.Reopened] = "Riaperto",
            [TaskState.Overdue] = "Scaduto",
            [TaskState.Cancelled] = "Annullato",
            [TaskState.Archived] = "Archiviato"
        },
        [Language.Fr] = new()
        {
            [TaskState.Created] = "Brouillon",
            [TaskState.PendingAcceptance] = "En attente d'acceptation",
            [TaskState.Accepted] = "Acceptée",
            [TaskState.InProgress] = "En cours",
            [TaskState.CompletedByAssignees] = "Terminée par les destinataires",
            [TaskState.PendingApproval] = "En attente d'approbation",
            [TaskState.Approved] = "Approuvée",
            [TaskState.Rejected] = "Refusée",
            [TaskState.Reopened] = "Rouverte",
            [TaskState.Overdue] = "En retard",
            [TaskState.Cancelled] = "Annulée",
            [TaskState.Archived] = "Archivée"
        },
        [Language.Es] = new()
        {
            [TaskState.Created] = "Borrador",
            [TaskState.PendingAcceptance] = "Esperando aceptación",
            [TaskState.Accepted] = "Aceptada",
            [TaskState.InProgress] = "En curso",
            [TaskState.CompletedByAssignees] = "Completada por los asignados",
            [TaskState.PendingApproval] = "Esperando aprobación",
            [TaskState.Approved] = "Aprobada",
            [TaskState.Rejected] = "Rechazada",
            [TaskState.Reopened] = "Reabierta",
            [TaskState.Overdue] = "Vencida",
            [TaskState.Cancelled] = "Cancelada",
            [TaskState.Archived] = "Archivada"
        },
        [Language.De] = new()
        {
            [TaskState.Created] = "Entwurf",
            [TaskState.PendingAcceptance] = "Wartet auf Annahme",
            [TaskState.Accepted] = "Angenommen",
            [TaskState.InProgress] = "In Arbeit",
            [TaskState.CompletedByAssignees] = "Von den Zugewiesenen abgeschlossen",
            [TaskState.PendingApproval] = "Wartet auf Freigabe",
            [TaskState.Approved] = "Freigegeben",
            [TaskState.Rejected] = "Abgelehnt",
            [TaskState.Reopened] = "Wieder geöffnet",
            [TaskState.Overdue] = "Überfällig",
            [TaskState.Cancelled] = "Storniert",
            [TaskState.Archived] = "Archiviert"
        },
        [Language.Ru] = new()
        {
            [TaskState.Created] = "Черновик",
            [TaskState.PendingAcceptance] = "Ожидает принятия",
            [TaskState.Accepted] = "Принята",
            [TaskState.InProgress] = "В работе",
            [TaskState.CompletedByAssignees] = "Завершена исполнителями",
            [TaskState.PendingApproval] = "Ожидает утверждения",
            [TaskState.Approved] = "Утверждена",
            [TaskState.Rejected] = "Отклонена",
            [TaskState.Reopened] = "Переоткрыта",
            [TaskState.Overdue] = "Просрочена",
            [TaskState.Cancelled] = "Отменена",
            [TaskState.Archived] = "В архиве"
        }
    };
}
