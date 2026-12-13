using System.Text;
using TeamToDo.Core.Domain;

namespace TeamToDo.Core.Services;

/// <summary>
/// Export of the tasks in the iCalendar format (.ics): the file can be imported by any calendar
/// (Google Calendar, Outlook, Apple Calendar) without the application depending on any of them.
/// </summary>
public static class CalendarExport
{
    /// <summary>Builds an iCalendar file with the tasks that have a due date.</summary>
    public static string BuildIcs(IEnumerable<TaskItem> tasks)
    {
        var text = new StringBuilder();
        text.AppendLine("BEGIN:VCALENDAR");
        text.AppendLine("VERSION:2.0");
        text.AppendLine("PRODID:-//Graphene Lab//Team To Do//EN");
        text.AppendLine("CALSCALE:GREGORIAN");
        text.AppendLine("METHOD:PUBLISH");

        foreach (var task in tasks ?? Enumerable.Empty<TaskItem>())
        {
            if (task?.DueAt == null)
                continue;
            var start = (task.StartAt ?? task.DueAt.Value).ToUniversalTime();
            var end = task.DueAt.Value.ToUniversalTime();
            if (end <= start)
                end = start.AddMinutes(30);
            text.AppendLine("BEGIN:VEVENT");
            text.AppendLine("UID:" + task.TaskId + "@team-to-do");
            text.AppendLine("DTSTAMP:" + DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmss'Z'"));
            text.AppendLine("DTSTART:" + start.ToString("yyyyMMdd'T'HHmmss'Z'"));
            text.AppendLine("DTEND:" + end.ToString("yyyyMMdd'T'HHmmss'Z'"));
            text.AppendLine("SUMMARY:" + Escape(task.Title));
            if (!string.IsNullOrWhiteSpace(task.Description))
                text.AppendLine("DESCRIPTION:" + Escape(task.Description));
            text.AppendLine("STATUS:" + (task.State == TaskState.Cancelled ? "CANCELLED" : "CONFIRMED"));
            text.AppendLine("X-TEAMTODO-TASKID:" + task.TaskId);
            text.AppendLine("END:VEVENT");
        }

        text.AppendLine("END:VCALENDAR");
        return text.ToString();
    }

    /// <summary>Builds the iCalendar file of a single task.</summary>
    public static string BuildIcs(TaskItem task) => BuildIcs(task == null ? Array.Empty<TaskItem>() : new[] { task });

    /// <summary>File name suggested for the export.</summary>
    public static string FileName(string title)
    {
        var safe = new string((title ?? "team-to-do")
            .Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray()).Trim('-');
        return (string.IsNullOrEmpty(safe) ? "team-to-do" : safe) + ".ics";
    }

    private static string Escape(string value) =>
        (value ?? string.Empty)
        .Replace("\\", "\\\\")
        .Replace(";", "\\;")
        .Replace(",", "\\,")
        .Replace("\r\n", "\\n")
        .Replace("\n", "\\n");
}
