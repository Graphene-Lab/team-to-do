using System.Globalization;
using System.Reflection;
using TeamToDo.Core.Domain;

namespace TeamToDo.Core.Localization;

/// <summary>
/// Localisation of the application. Six languages are shipped; English is the default when the device
/// language is not supported, otherwise the device language is selected automatically.
/// </summary>
public sealed class Localizer
{
    private static readonly Dictionary<Language, Dictionary<string, string>> Catalog = new()
    {
        [Language.En] = StringsEn.Map,
        [Language.It] = StringsIt.Map,
        [Language.Fr] = StringsFr.Map,
        [Language.Es] = StringsEs.Map,
        [Language.De] = StringsDe.Map,
        [Language.Ru] = StringsRu.Map
    };

    private Language _language = Language.En;

    /// <summary>All the shipped languages.</summary>
    public static IReadOnlyList<Language> SupportedLanguages { get; } =
        new[] { Language.En, Language.It, Language.Fr, Language.Es, Language.De, Language.Ru };

    /// <summary>Current language.</summary>
    public Language Language
    {
        get => _language;
        set => _language = SupportedLanguages.Contains(value) ? value : Language.En;
    }

    /// <summary>Maps a two letter ISO language of the device to a supported language, English as fallback.</summary>
    public static Language DetectFromDevice(string twoLetterIsoLanguage)
    {
        return (twoLetterIsoLanguage ?? string.Empty).ToLowerInvariant() switch
        {
            "it" => Language.It,
            "fr" => Language.Fr,
            "es" => Language.Es,
            "de" => Language.De,
            "ru" => Language.Ru,
            _ => Language.En
        };
    }

    /// <summary>Detects the language from the current UI culture of the device.</summary>
    public static Language DetectFromDevice() => DetectFromDevice(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);

    /// <summary>Two letter code of a language.</summary>
    public static string Code(Language language) => language switch
    {
        Language.It => "it",
        Language.Fr => "fr",
        Language.Es => "es",
        Language.De => "de",
        Language.Ru => "ru",
        _ => "en"
    };

    /// <summary>Name of the language, in the language itself.</summary>
    public static string DisplayName(Language language) => language switch
    {
        Language.It => "Italiano",
        Language.Fr => "Français",
        Language.Es => "Español",
        Language.De => "Deutsch",
        Language.Ru => "Русский",
        _ => "English"
    };

    /// <summary>Localised text of a key, formatted with the arguments. Falls back to English, then to the key.</summary>
    public string Get(string key, params object[] args)
    {
        if (string.IsNullOrEmpty(key))
            return string.Empty;

        var text = Catalog[_language].TryGetValue(key, out var value)
            ? value
            : Catalog[Language.En].TryGetValue(key, out var fallback)
                ? fallback
                : key;

        if (args is { Length: > 0 })
        {
            try
            {
                return string.Format(CultureInfo.InvariantCulture, text, args);
            }
            catch (FormatException)
            {
                return text;
            }
        }

        return text;
    }

    /// <summary>Localised name of a task state.</summary>
    public string State(TaskState state) =>
        StateNames.Map.TryGetValue(_language, out var map) && map.TryGetValue(state, out var value)
            ? value
            : StateNames.Map[Language.En][state];

    /// <summary>Localised text of a key in a specific language.</summary>
    public static string Get(Language language, string key, params object[] args)
    {
        var localization = new Localizer { Language = language };
        return localization.Get(key, args);
    }

    /// <summary>Localised message of a domain error.</summary>
    public string GetError(DomainException exception) => exception == null
        ? Get(L.Error)
        : Get(ErrorKey(exception.Error), exception.Args);

    /// <summary>Key of a domain error.</summary>
    public static string ErrorKey(DomainError error) => error switch
    {
        DomainError.InvalidTransition => L.ErrorInvalidTransition,
        DomainError.TitleRequired => L.ErrorTitleRequired,
        DomainError.DisplayNameRequired => L.ErrorDisplayNameRequired,
        DomainError.DueDateRequiredInWorkflow => L.ErrorDueDateRequiredInWorkflow,
        DomainError.AssigneeRequiredInWorkflow => L.ErrorAssigneeRequiredInWorkflow,
        DomainError.DueDateImmutableForAssignee => L.ErrorDueDateImmutableForAssignee,
        DomainError.DueDateCannotBeAnticipated => L.ErrorDueDateCannotBeAnticipated,
        DomainError.RequiredSubtaskIncomplete => L.ErrorRequiredSubtaskIncomplete,
        DomainError.ReminderOffsetInvalid => L.ErrorReminderOffsetInvalid,
        DomainError.VoiceNoteAudioRequired => L.ErrorVoiceNoteAudioRequired,
        DomainError.VoiceNoteTooLong => L.ErrorVoiceNoteTooLong,
        DomainError.TerminalState => L.ErrorTerminalState,
        DomainError.TransferNotAllowed => L.ErrorTransferNotAllowed,
        DomainError.Forbidden => L.ErrorForbidden,
        DomainError.NotFound => L.ErrorNotFound,
        DomainError.TeamNeedsOwner => L.ErrorTeamNeedsOwner,
        DomainError.InvalidScore => L.ErrorInvalidScore,
        DomainError.ScoreLimitedToNegative => L.ErrorScoreLimitedToNegative,
        DomainError.ThankYouOnlyAfterApproval => L.ErrorThankYouOnlyAfterApproval,
        DomainError.InvalidInvite => L.ErrorInvalidInvite,
        DomainError.DuplicateMember => L.ErrorDuplicateMember,
        DomainError.OwnerCannotBeRemoved => L.ErrorOwnerCannotBeRemoved,
        DomainError.TaskNotAccessible => L.ErrorTaskNotAccessible,
        DomainError.InvalidPassphrase => L.InvalidPassphrase,
        DomainError.AlreadyScored => L.ErrorAlreadyScored,
        DomainError.InvalidPeriod => L.ErrorInvalidPeriod,
        DomainError.PinRequired => L.PinRequired,
        DomainError.WrongPin => L.WrongPin,
        DomainError.MessageRequired => L.ErrorMessageRequired,
        _ => L.Error
    };

    /// <summary>Every key declared in <see cref="L"/>, used by the completeness check.</summary>
    public static IReadOnlyList<string> AllKeys() =>
        typeof(L).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(x => x.IsLiteral && x.FieldType == typeof(string))
            .Select(x => (string)x.GetRawConstantValue())
            .OrderBy(x => x, StringComparer.Ordinal)
            .ToList();

    /// <summary>True when the language contains the key.</summary>
    public static bool HasKey(Language language, string key) =>
        Catalog.TryGetValue(language, out var map) && map.ContainsKey(key);

    /// <summary>Localised name of a task state in a specific language.</summary>
    public static string StateName(Language language, TaskState state) =>
        StateNames.Map.TryGetValue(language, out var map) && map.TryGetValue(state, out var value)
            ? value
            : StateNames.Map[Language.En][state];
}
