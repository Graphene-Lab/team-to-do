namespace TeamToDo.App.Pages;

using TeamToDo.App.Services;
using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;
using TeamToDo.Core.Services;

/// <summary>Minimal one-to-one chat with a contact (a person of the team or the paired agent).</summary>
public sealed class ChatPage : PageBase
{
    private readonly string _contactId;
    private string _draft;

    public ChatPage(string contactId, string displayName)
    {
        _contactId = contactId;
        Title = string.IsNullOrWhiteSpace(displayName) ? T.Get(L.Chat) : displayName;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        App.Service.MarkConversationRead(_contactId);
    }

    protected override View BuildContent()
    {
        var messages = App.Service.Conversation(_contactId);
        var list = new VerticalStackLayout { Spacing = 6 };
        if (messages.Count == 0)
            list.Children.Add(Ui.Label(T.Get(L.NoMessages), 14, false, Ui.Muted));

        foreach (var message in messages)
        {
            var mine = message.FromUserId == App.Service.MeId;
            var body = new VerticalStackLayout
            {
                Spacing = 2,
                Children =
                {
                    Ui.Label(message.Body, 14),
                    Ui.Caption((mine ? App.Service.State.Me?.DisplayName ?? App.Service.MeId : message.FromName ?? message.FromUserId) +
                               " · " + Ui.Short(message.CreatedUtc))
                }
            };
            var card = Ui.Card(body);
            card.HorizontalOptions = mine ? LayoutOptions.End : LayoutOptions.Start;
            card.MaximumWidthRequest = 560;
            list.Children.Add(card);

            // An invite link sent by another member can be accepted from the chat.
            var link = mine ? null : InviteLinkIn(message.Body);
            if (link != null)
            {
                var join = Ui.Button(T.Get(L.JoinFromChat), () => _ = JoinAsync(link), false);
                join.HorizontalOptions = LayoutOptions.Start;
                list.Children.Add(join);
            }
        }

        var entry = Ui.Entry(T.Get(L.WriteMessage), _draft);
        entry.TextChanged += (_, e) => _draft = e.NewTextValue;
        entry.Completed += (_, _) => Send();
        return Scroll(
            list,
            Ui.Card(entry, Ui.Button(T.Get(L.Send), Send, false)));
    }

    private static string InviteLinkIn(string body)
    {
        if (string.IsNullOrEmpty(body))
            return null;
        var start = body.IndexOf(InviteLink.Prefix, StringComparison.OrdinalIgnoreCase);
        if (start < 0)
            return null;
        var end = start;
        while (end < body.Length && !char.IsWhiteSpace(body[end]))
            end++;
        var link = body[start..end];
        try
        {
            var teamId = InviteLink.Parse(link).TeamId;
            var me = App.Service.Members(teamId).FirstOrDefault(x => x.UserId == App.Service.MeId);
            return me != null && me.Status == MembershipStatus.Active ? null : link;
        }
        catch (DomainException)
        {
            return null;
        }
    }

    private async Task JoinAsync(string link)
    {
        if (!await Guard(() => App.Service.JoinTeam(link)))
            return;
        await Alert(T.Get(L.JoinedTeam));
        Rebuild();
    }

    private void Send() => _ = SendAsync();

    private async Task SendAsync()
    {
        var body = _draft;
        if (string.IsNullOrWhiteSpace(body))
            return;
        if (!await Guard(() => App.Service.SendDirectMessage(_contactId, body)))
            return;
        _draft = null;
        Rebuild();
    }
}
