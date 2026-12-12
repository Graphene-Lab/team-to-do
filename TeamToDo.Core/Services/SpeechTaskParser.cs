using System.Text.RegularExpressions;
using TeamToDo.Core.Domain;

namespace TeamToDo.Core.Services;

/// <summary>Task created from a spoken or written sentence.</summary>
public sealed class ParsedTask
{
    public string Title { get; set; }
    public bool AssignToAll { get; set; }
    public List<string> AssigneeIds { get; set; } = new();
    public DateTime? DueAt { get; set; }
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
}

/// <summary>
/// Vocal creation of a task (specification §3.1). The sentence is parsed in the six supported languages,
/// for example "Compra il latte, assegnalo a tutti" or "Buy milk, assign it to everyone".
/// </summary>
public static class SpeechTaskParser
{
    private static readonly string[] AssignAllPatterns =
    {
        "assegnalo a tutti", "assegna a tutti", "a tutti i membri", "a tutto il team",
        "assign it to everyone", "assign to everyone", "assign to all", "to everybody",
        "assignez à tous", "à toute l'équipe",
        "asignar a todos", "a todo el equipo",
        "allen zuweisen", "an alle", "an das ganze team",
        "назначить всем", "всем участникам", "всей команде"
    };

    private static readonly string[] TodayWords = { "oggi", "today", "aujourd'hui", "hoy", "heute", "сегодня" };
    private static readonly string[] TomorrowWords = { "domani", "tomorrow", "demain", "mañana", "morgen", "завтра" };

    private static readonly string[] UrgentWords = { "urgente", "urgent", "dringend", "срочно" };
    private static readonly string[] HighWords = { "alta priorità", "priorità alta", "high priority", "priorité haute", "prioridad alta", "hohe priorität", "высокий приоритет" };
    private static readonly string[] LowWords = { "bassa priorità", "priorità bassa", "low priority", "priorité basse", "prioridad baja", "niedrige priorität", "низкий приоритет" };

    private static readonly Regex InDays = new(
        @"(?:tra|in|dans|en|in|через)\s+(\d{1,2})\s*(?:giorni?|days?|jours?|d[ií]as?|tage?n?|дн\w*)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex NextWeek = new(
        @"(?:prossima settimana|next week|semaine prochaine|pr[oó]xima semana|n[aä]chste woche|следующ\w+ недел\w+)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>Parses a sentence into a task draft.</summary>
    public static ParsedTask Parse(string sentence, IEnumerable<Membership> members, DateTime now)
    {
        var result = new ParsedTask();
        if (string.IsNullOrWhiteSpace(sentence))
            return result;

        var text = sentence.Trim();
        var lower = text.ToLowerInvariant();

        foreach (var pattern in AssignAllPatterns)
        {
            if (!lower.Contains(pattern))
                continue;
            result.AssignToAll = true;
            text = Regex.Replace(text, Regex.Escape(pattern), string.Empty, RegexOptions.IgnoreCase);
            lower = text.ToLowerInvariant();
            break;
        }

        if (members != null && !result.AssignToAll)
        {
            foreach (var member in members.Where(x => x.Status == MembershipStatus.Active))
            {
                var name = member.DisplayName;
                if (string.IsNullOrWhiteSpace(name))
                    continue;
                if (!lower.Contains(name.ToLowerInvariant()))
                    continue;
                result.AssigneeIds.Add(member.UserId);
                text = Regex.Replace(text, Regex.Escape(name), string.Empty, RegexOptions.IgnoreCase);
                lower = text.ToLowerInvariant();
            }
        }

        if (UrgentWords.Any(x => lower.Contains(x)))
            result.Priority = TaskPriority.Urgent;
        else if (HighWords.Any(x => lower.Contains(x)))
            result.Priority = TaskPriority.High;
        else if (LowWords.Any(x => lower.Contains(x)))
            result.Priority = TaskPriority.Low;

        var day = now.Date.AddDays(1).AddHours(18);
        if (TodayWords.Any(x => lower.Contains(x)))
            day = now.Date.AddHours(18);
        else if (TomorrowWords.Any(x => lower.Contains(x)))
            day = now.Date.AddDays(1).AddHours(18);
        else if (NextWeek.IsMatch(lower))
            day = now.Date.AddDays(7).AddHours(18);
        else
        {
            var match = InDays.Match(lower);
            if (match.Success && int.TryParse(match.Groups[1].Value, out var days))
                day = now.Date.AddDays(days).AddHours(18);
            else
                day = default;
        }

        result.DueAt = day == default ? null : day;

        foreach (var word in TodayWords.Concat(TomorrowWords).Concat(UrgentWords))
            text = Regex.Replace(text, Regex.Escape(word), string.Empty, RegexOptions.IgnoreCase);
        text = InDays.Replace(text, string.Empty);
        text = NextWeek.Replace(text, string.Empty);
        text = Regex.Replace(text, @"\s{2,}", " ").Trim(' ', ',', ';', '.', '-');

        result.Title = text.Length == 0 ? sentence.Trim() : char.ToUpperInvariant(text[0]) + text[1..];
        return result;
    }
}
