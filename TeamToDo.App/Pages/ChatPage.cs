namespace TeamToDo.App.Pages;

using TeamToDo.App.Services;
using TeamToDo.Core.Localization;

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
        var name = App.Service.Contacts().FirstOrDefault(x => x.UserId == _contactId)?.DisplayName ?? _contactId;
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
        }

        var entry = Ui.Entry(T.Get(L.WriteMessage), _draft);
        entry.TextChanged += (_, e) => _draft = e.NewTextValue;
        entry.Completed += (_, _) => Send();
        return Scroll(
            Ui.Label(name, 24, true),
            list,
            Ui.Card(entry, Ui.Button(T.Get(L.Send), Send, false)));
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
