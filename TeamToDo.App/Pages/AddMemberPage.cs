namespace TeamToDo.App.Pages;

using TeamToDo.App.Services;
using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;

/// <summary>
/// Contacts already in the address book that can be brought into a team: the owner adds them
/// directly (the team arrives in their app), anyone else who can invite sends them the invite link.
/// </summary>
public sealed class AddMemberPage : PageBase
{
    private readonly string _teamId;
    private readonly bool _direct;
    private string _search;
    private VerticalStackLayout _list;
    private bool _busy;

    public AddMemberPage(string teamId)
    {
        _teamId = teamId;
        var team = App.Service.Teams().FirstOrDefault(x => x.TeamId == teamId);
        _direct = team != null && team.OwnerId == App.Service.MeId;
        Title = T.Get(_direct ? L.AddFromContacts : L.SendInviteLink);
    }

    protected override View BuildContent()
    {
        var search = Ui.Entry(T.Get(L.Search), _search);
        search.TextChanged += (_, e) =>
        {
            _search = e.NewTextValue;
            FillList();
        };

        _list = new VerticalStackLayout { Spacing = 8 };
        FillList();
        return Scroll(Ui.Card(search), _list);
    }

    private void FillList()
    {
        if (_list == null)
            return;
        _list.Children.Clear();
        var contacts = App.Service.AddableContacts(_teamId)
            .Where(x => string.IsNullOrWhiteSpace(_search) ||
                        (x.DisplayName ?? x.UserId).Contains(_search, StringComparison.CurrentCultureIgnoreCase) ||
                        x.UserId.Contains(_search, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (contacts.Count == 0)
        {
            _list.Children.Add(Ui.Label(T.Get(L.NoAddableContacts), 14, false, Ui.Muted));
            return;
        }

        foreach (var contact in contacts)
        {
            var userId = contact.UserId;
            var name = string.IsNullOrWhiteSpace(contact.DisplayName) ? contact.UserId : contact.DisplayName;
            var row = new Grid
            {
                ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
            };
            var label = Ui.Label(name, 15, true);
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) => _ = AddAsync(userId, name);
            label.GestureRecognizers.Add(tap);
            row.Add(label, 0, 0);
            row.Add(Ui.Button(T.Get(_direct ? L.AddContact : L.Send), () => _ = AddAsync(userId, name), false), 1, 0);
            _list.Children.Add(Ui.Card(row));
        }
    }

    private async Task AddAsync(string userId, string name)
    {
        if (_busy)
            return;
        _busy = true;
        try
        {
            if (_direct)
            {
                if (!await Guard(() => App.Service.AddMember(_teamId, userId)))
                    return;
                await Alert(T.Get(L.MemberAdded, name));
            }
            else
            {
                if (!await Guard(() => App.Service.InviteByChat(_teamId, userId)))
                    return;
                await Alert(T.Get(L.InviteSent, name));
            }

            if (Navigation.NavigationStack.Count > 1)
                await Navigation.PopAsync();
            else
                Rebuild();
        }
        finally
        {
            _busy = false;
        }
    }
}
