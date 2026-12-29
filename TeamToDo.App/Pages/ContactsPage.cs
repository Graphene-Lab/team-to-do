namespace TeamToDo.App.Pages;

using TeamToDo.App.Services;
using TeamToDo.Core.Localization;

/// <summary>List of the contacts: a contact opens the chat with it (team members and the paired agent).</summary>
public sealed class ContactsPage : PageBase
{
    public ContactsPage()
    {
        Title = T.Get(L.Contacts);
    }

    protected override View BuildContent()
    {
        var list = new VerticalStackLayout { Spacing = 8 };
        var contacts = App.Service.Contacts()
            .OrderByDescending(c => App.Service.UnreadFrom(c.UserId))
            .ThenBy(c => c.DisplayName ?? c.UserId, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        if (contacts.Count == 0)
            list.Children.Add(Ui.Label(T.Get(L.NoContacts), 14, false, Ui.Muted));

        foreach (var contact in contacts)
        {
            var userId = contact.UserId;
            var name = contact.DisplayName ?? contact.UserId;
            var last = App.Service.Conversation(userId).LastOrDefault();
            var unread = App.Service.UnreadFrom(userId);
            var title = Ui.Label(name + (unread > 0 ? $" · {unread} {T.Get(L.Unread).ToLowerInvariant()}" : string.Empty), 15, true);
            var preview = Ui.Caption(last == null ? T.Get(L.NoMessages) : last.Body);
            var card = Ui.Card(title, preview);
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) => Navigate(new ChatPage(userId, name));
            card.GestureRecognizers.Add(tap);
            list.Children.Add(card);
        }

        return Scroll(Ui.Caption(T.Get(L.ChatHint)), list);
    }
}
