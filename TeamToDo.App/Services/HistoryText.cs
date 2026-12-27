namespace TeamToDo.App.Services;

using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;

/// <summary>Human-readable, localised description of a task history entry.</summary>
public static class HistoryText
{
    public static string Describe(Localizer texts, TaskHistoryEntry entry)
    {
        var label = entry.Action switch
        {
            "Created" => texts.Get(L.Created),
            "Assigned" => texts.Get(L.HistoryAssigned),
            "Accepted" => texts.State(TaskState.Accepted),
            "Rejected" => texts.State(TaskState.Rejected),
            "Started" => texts.Get(L.HistoryStarted),
            "Completed" => texts.Get(L.HistoryCompleted),
            "Approved" => texts.State(TaskState.Approved),
            "CompletionRejected" => texts.Get(L.HistoryCompletionRejected),
            "Reopened" => texts.Get(L.HistoryReopened),
            "Cancelled" => texts.State(TaskState.Cancelled),
            "Archived" => texts.State(TaskState.Archived),
            "Transferred" => texts.Get(L.HistoryTransferred),
            "DueDateChanged" => texts.Get(L.HistoryDueDateChanged),
            "RemindersChanged" => texts.Get(L.HistoryRemindersChanged),
            "SubtaskAdded" => texts.Get(L.HistorySubtaskAdded),
            "SubtaskChanged" => texts.Get(L.HistorySubtaskChanged),
            "CommentAdded" => texts.Get(L.HistoryCommentAdded),
            "AttachmentAdded" => texts.Get(L.HistoryAttachmentAdded),
            "VoiceNoteAdded" => texts.Get(L.HistoryVoiceNoteAdded),
            "ThankYou" => texts.Get(L.HistoryThankYou),
            "Overdue" => texts.State(TaskState.Overdue),
            _ => entry.Action
        };
        var detail = entry.Action switch
        {
            "CompletionRejected" or "Rejected" => entry.Note ?? entry.NewValue,
            "SubtaskAdded" => entry.NewValue,
            _ => null
        };
        return string.IsNullOrWhiteSpace(detail) ? label : label + ": " + detail;
    }
}
