using System.Net;
using System.Net.Mail;
using System.Text;
using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;

namespace TeamToDo.Core.Services;

/// <summary>An email message.</summary>
public sealed class EmailMessage
{
    public string To { get; set; }
    public string Subject { get; set; }
    public string Body { get; set; }
}

/// <summary>Channel used to deliver the email notifications.</summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}

/// <summary>SMTP implementation of the email channel.</summary>
public sealed class SmtpEmailSender : IEmailSender
{
    private readonly Func<AppSettings> _settings;

    public SmtpEmailSender(Func<AppSettings> settings) => _settings = settings;

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        var settings = _settings();
        if (settings == null || string.IsNullOrWhiteSpace(settings.SmtpHost) || string.IsNullOrWhiteSpace(message?.To))
            return;

        using var client = new SmtpClient(settings.SmtpHost, settings.SmtpPort)
        {
            EnableSsl = settings.UseSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network
        };
        if (!string.IsNullOrWhiteSpace(settings.SmtpUser))
            client.Credentials = new NetworkCredential(settings.SmtpUser, settings.SmtpPassword);

        using var mail = new MailMessage
        {
            From = new MailAddress(settings.FromAddress ?? settings.SmtpUser ?? "team-to-do@localhost",
                settings.FromName, Encoding.UTF8),
            Subject = message.Subject,
            Body = message.Body,
            IsBodyHtml = false,
            SubjectEncoding = Encoding.UTF8,
            BodyEncoding = Encoding.UTF8
        };
        mail.To.Add(message.To);
        await client.SendMailAsync(mail, cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>Sender that records the messages instead of delivering them, used by the self-check.</summary>
public sealed class RecordingEmailSender : IEmailSender
{
    public List<EmailMessage> Sent { get; } = new();

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        Sent.Add(message);
        return Task.CompletedTask;
    }
}

/// <summary>
/// In-app notification centre with history, "mark all as read" and aggregated email cadence
/// (specification §8).
/// </summary>
public sealed class NotificationCenter
{
    private readonly TeamToDoState _state;
    private readonly Localizer _texts;
    private readonly IEmailSender _email;
    private readonly Func<DateTime> _clock;

    public NotificationCenter(TeamToDoState state, Localizer texts, IEmailSender email = null,
        Func<DateTime> clock = null)
    {
        _state = state ?? throw new ArgumentNullException(nameof(state));
        _texts = texts ?? new Localizer();
        _email = email;
        _clock = clock ?? (() => DateTime.UtcNow);
    }

    /// <summary>Raised every time a notification is created.</summary>
    public event Action<Notification> Raised;

    /// <summary>Creates a notification for a recipient, on every channel enabled by the preferences.</summary>
    public Notification Raise(string recipientId, NotificationKind kind, NotificationEntityType entityType,
        string entityId, string teamId, string messageKey, params string[] args)
    {
        if (string.IsNullOrEmpty(recipientId))
            return null;

        var preferences = _state.Me?.NotificationPreferences ?? new NotificationPreferences();
        var notification = new Notification
        {
            RecipientId = recipientId,
            Kind = kind,
            EntityType = entityType,
            EntityId = entityId,
            TeamId = teamId,
            MessageKey = messageKey,
            MessageArgs = args?.ToList() ?? new List<string>(),
            Channel = NotificationChannel.InApp,
            Status = NotificationStatus.Sent,
            CreatedUtc = _clock()
        };

        if (!preferences.InAppEnabled && preferences.PushEnabled)
            notification.Channel = NotificationChannel.Push;

        _state.Notifications.Insert(0, notification);

        if (preferences.EmailEnabled && preferences.EmailCadence != EmailCadence.Disabled)
        {
            _state.Notifications.Insert(0, new Notification
            {
                RecipientId = recipientId,
                Kind = kind,
                EntityType = entityType,
                EntityId = entityId,
                TeamId = teamId,
                MessageKey = messageKey,
                MessageArgs = args?.ToList() ?? new List<string>(),
                Channel = NotificationChannel.Email,
                Status = NotificationStatus.Queued,
                CreatedUtc = notification.CreatedUtc
            });
        }

        Raised?.Invoke(notification);
        return notification;
    }

    /// <summary>History of the in-app notifications of a user, newest first.</summary>
    public IReadOnlyList<Notification> History(string userId) =>
        _state.Notifications.Where(x => x.RecipientId == userId && x.Channel == NotificationChannel.InApp).ToList();

    /// <summary>Number of unread in-app notifications.</summary>
    public int UnreadCount(string userId) =>
        _state.Notifications.Count(x => x.RecipientId == userId && x.Status != NotificationStatus.Read &&
                                        x.Channel == NotificationChannel.InApp);

    /// <summary>Marks every in-app notification of the user as read.</summary>
    public int MarkAllRead(string userId)
    {
        var count = 0;
        foreach (var notification in _state.Notifications.Where(x => x.RecipientId == userId &&
                                                                    x.Channel == NotificationChannel.InApp &&
                                                                    x.Status != NotificationStatus.Read))
        {
            notification.Status = NotificationStatus.Read;
            count++;
        }

        return count;
    }

    /// <summary>Localised text of a notification.</summary>
    public string Text(Notification notification) =>
        _texts.Get(notification.MessageKey, notification.MessageArgs?.Cast<object>().ToArray() ?? Array.Empty<object>());

    /// <summary>
    /// Sends the queued email notifications when the configured cadence has elapsed. Push notifications
    /// are never aggregated.
    /// </summary>
    public async Task<int> FlushEmailAsync(CancellationToken cancellationToken = default)
    {
        if (_email == null)
            return 0;

        var preferences = _state.Me?.NotificationPreferences;
        if (preferences == null || !preferences.EmailEnabled || preferences.EmailCadence == EmailCadence.Disabled)
            return 0;

        var now = _clock();
        var cadence = TimeSpan.FromMinutes((int)preferences.EmailCadence);
        var last = _state.Settings.LastEmailSentUtc;
        if (last != null && now - last.Value < cadence)
            return 0;

        var queued = _state.Notifications
            .Where(x => x.RecipientId == _state.Me.UserId && x.Channel == NotificationChannel.Email &&
                        x.Status == NotificationStatus.Queued)
            .OrderBy(x => x.CreatedUtc)
            .ToList();
        if (queued.Count == 0)
            return 0;

        var body = new StringBuilder();
        foreach (var notification in queued)
            body.AppendLine("• " + Text(notification));
        var message = new EmailMessage
        {
            To = _state.Me.Email,
            Subject = _texts.Get(L.AppName),
            Body = body.ToString()
        };

        try
        {
            await _email.SendAsync(message, cancellationToken).ConfigureAwait(false);
            foreach (var notification in queued)
                notification.Status = NotificationStatus.Sent;
            _state.Settings.LastEmailSentUtc = now;
            return queued.Count;
        }
        catch (Exception)
        {
            return 0;
        }
    }
}
