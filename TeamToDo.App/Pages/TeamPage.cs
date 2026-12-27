namespace TeamToDo.App.Pages;

using TeamToDo.App.Services;
using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;

/// <summary>Detail of a team: members, invite link, lists, templates, broadcast and policies.</summary>
public sealed class TeamPage : PageBase
{
    private readonly string _teamId;
    private bool _showLink;

    public TeamPage(string teamId)
    {
        _teamId = teamId;
        Title = T.Get(L.Teams);
    }

    protected override View BuildContent()
    {
        var team = App.Service.Teams().FirstOrDefault(x => x.TeamId == _teamId);
        if (team == null)
            return Scroll(Ui.Label(T.Get(L.ErrorNotFound), 14, false, Ui.Danger));

        BackgroundColor = Ui.TeamColor(team.Color);
        Title = team.Name;
        var me = App.Service.Members(_teamId).FirstOrDefault(x => x.UserId == App.Service.MeId);
        var isAdmin = me?.Role is TeamRole.Owner or TeamRole.Admin;

        var header = new VerticalStackLayout
        {
            Spacing = 4,
            Children = { Ui.Caption(team.Mode == TeamMode.Workflow ? T.Get(L.ModeWorkflow) : T.Get(L.ModeSimple)) }
        };

        var inviteLink = App.Service.GetInviteLink(_teamId);
        var invite = Ui.Card(
            Ui.Label(T.Get(L.InviteLink), 17, true),
            Ui.Caption(_showLink ? inviteLink : ShortenLink(inviteLink)),
            Ui.Row(
                Ui.Button(T.Get(L.Copy), () => _ = CopyAsync(inviteLink), false),
                Ui.Button(T.Get(L.Share), () => _ = ShareAsync(team.Name, inviteLink), false),
                Ui.Button(_showLink ? T.Get(L.Close) : T.Get(L.InviteLink), () =>
                {
                    _showLink = !_showLink;
                    Rebuild();
                }, false)));

        var members = new VerticalStackLayout { Spacing = 6 };
        foreach (var member in App.Service.Members(_teamId))
        {
            var role = member.Role switch
            {
                TeamRole.Owner => T.Get(L.Owner),
                TeamRole.Admin => T.Get(L.Admin),
                _ => T.Get(L.Member)
            };
            if (member.Status == MembershipStatus.Invited)
                role += " · " + T.Get(L.InvitePending);
            var row = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                }
            };
            row.Add(new VerticalStackLayout
            {
                Spacing = 2,
                Children = { Ui.Label(member.DisplayName ?? member.UserId, 15, true), Ui.Caption(role) }
            }, 0, 0);

            if (isAdmin && member.Role != TeamRole.Owner && member.UserId != App.Service.MeId)
            {
                var userId = member.UserId;
                row.Add(Ui.Button(T.Get(L.Remove), () => _ = RemoveAsync(userId), false), 1, 0);
            }

            members.Children.Add(row);
        }

        var isOwner = team.OwnerId == App.Service.MeId;
        var memberViews = new List<View> { Ui.Label(T.Get(L.Members), 17, true), members };
        if (isOwner || isAdmin)
            memberViews.Add(Ui.Button(T.Get(isOwner ? L.AddFromContacts : L.SendInviteLink), () => _ = AddMemberAsync(), false));
        var membersCard = Ui.Card(memberViews.ToArray());

        var lists = new VerticalStackLayout { Spacing = 6 };
        foreach (var list in App.Service.Lists(_teamId, true))
        {
            var listId = list.ListId;
            var row = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                }
            };
            var title = Ui.Label(list.Name + (list.Archived ? " (" + T.Get(L.Archived) + ")" : string.Empty), 15, true);
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) => Navigate(new ListPage(_teamId, listId));
            title.GestureRecognizers.Add(tap);
            row.Add(title, 0, 0);
            if (!list.Archived)
                row.Add(Ui.Button(T.Get(L.ArchiveList), () => _ = Guard(() =>
                {
                    App.Service.ArchiveList(listId);
                    Rebuild();
                }), false), 1, 0);
            lists.Children.Add(row);
        }

        var listsCard = Ui.Card(
            Ui.Label(T.Get(L.Lists), 17, true),
            lists,
            Ui.Button(T.Get(L.NewList), () => _ = NewListAsync(), false));

        var projects = new VerticalStackLayout { Spacing = 6 };
        foreach (var project in App.Service.Projects(_teamId))
        {
            var projectId = project.ProjectId;
            var title = Ui.Label(project.Name + " · " + ProjectPage.StatusName(project.Status), 15, true);
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) => Navigate(new ProjectPage(projectId));
            title.GestureRecognizers.Add(tap);
            projects.Children.Add(title);
        }

        var projectsCard = Ui.Card(
            Ui.Label(T.Get(L.Projects), 17, true),
            projects,
            Ui.Row(
                Ui.Button(T.Get(L.NewProject), () => _ = NewProjectAsync(), false),
                Ui.Button(T.Get(L.Reports), () => Navigate(new ReportsPage(_teamId)), false)));

        var templates = new VerticalStackLayout { Spacing = 6 };
        foreach (var template in App.Service.Templates(_teamId))
        {
            var templateId = template.TemplateId;
            var row = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                }
            };
            row.Add(Ui.Label(template.Name, 15, true), 0, 0);
            row.Add(Ui.Row(
                Ui.Button(T.Get(L.UseTemplate), () => _ = UseTemplateAsync(templateId), false),
                Ui.Button(T.Get(L.ExportTemplate), () => _ = CopyAsync(App.Service.ExportTemplate(templateId)), false)), 1, 0);
            templates.Children.Add(row);
        }

        var templatesCard = Ui.Card(
            Ui.Label(T.Get(L.Templates), 17, true),
            templates,
            Ui.Button(T.Get(L.SaveAsTemplate), () => _ = NewTemplateAsync(), false),
            Ui.Button(T.Get(L.ImportTemplate), () => _ = ImportTemplateAsync(), false));

        var actions = new VerticalStackLayout { Spacing = 8 };
        actions.Children.Add(Ui.Button(T.Get(L.Reputation), () => Navigate(new ReputationPage(_teamId)), false));
        if (isAdmin)
        {
            actions.Children.Add(Ui.Button(T.Get(L.Broadcast), () => _ = BroadcastAsync(), false));
            actions.Children.Add(Ui.Row(
                Ui.Button(T.Get(L.Rename), () => _ = RenameTeamAsync(team), false),
                Ui.Button(T.Get(L.TeamColor), () => _ = ChangeColorAsync(team), false)));
            actions.Children.Add(PolicyCard(team.Policy));
        }

        return Scroll(header, invite, membersCard, projectsCard, listsCard, templatesCard, actions);
    }

    private View PolicyCard(TeamPolicy policy)
    {
        var stack = new VerticalStackLayout { Spacing = 6 };
        stack.Children.Add(Ui.Label(T.Get(L.TeamRules), 17, true));
        stack.Children.Add(SwitchRow(T.Get(L.AllowRequesterInvite), policy.RequesterCanInvite, value =>
        {
            policy.RequesterCanInvite = value;
            Save(policy);
        }));
        stack.Children.Add(SwitchRow(T.Get(L.AllowMembersCreateList), policy.MembersCanCreateList, value =>
        {
            policy.MembersCanCreateList = value;
            Save(policy);
        }));
        stack.Children.Add(SwitchRow(T.Get(L.AllowMembersCreateTask), policy.MembersCanCreateTask, value =>
        {
            policy.MembersCanCreateTask = value;
            Save(policy);
        }));
        stack.Children.Add(SwitchRow(T.Get(L.AllowAssigneeDueDate), policy.AssigneeCanChangeDueDateSimple, value =>
        {
            policy.AssigneeCanChangeDueDateSimple = value;
            Save(policy);
        }));
        stack.Children.Add(SwitchRow(T.Get(L.AllowAssigneeTransfer), policy.AssigneeCanTransfer, value =>
        {
            policy.AssigneeCanTransfer = value;
            Save(policy);
        }));
        stack.Children.Add(SwitchRow(T.Get(L.AllowAssigneeSubtask), policy.AssigneeCanCreateSubtask, value =>
        {
            policy.AssigneeCanCreateSubtask = value;
            Save(policy);
        }));
        stack.Children.Add(SwitchRow(T.Get(L.RejectReturnsTask), policy.ReturnToRequesterOnRejection, value =>
        {
            policy.ReturnToRequesterOnRejection = value;
            Save(policy);
        }));
        stack.Children.Add(SwitchRow(T.Get(L.ReputationVisible), policy.ReputationVisibleToTeam, value =>
        {
            policy.ReputationVisibleToTeam = value;
            Save(policy);
        }));
        return Ui.Card(stack);
    }

    private void Save(TeamPolicy policy)
    {
        var team = App.Service.Teams().FirstOrDefault(x => x.TeamId == _teamId);
        if (team == null)
            return;
        App.Service.UpdateTeam(_teamId, team.Name, team.Mode, team.Color, policy);
    }

    private View SwitchRow(string text, bool value, Action<bool> onChanged)
    {
        var toggle = new Switch { IsToggled = value, OnColor = Ui.Primary, HorizontalOptions = LayoutOptions.End };
        toggle.Toggled += (_, e) => onChanged(e.Value);
        var grid = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        grid.Add(Ui.Label(text, 13), 0, 0);
        grid.Add(toggle, 1, 0);
        return grid;
    }

    private async Task NewListAsync()
    {
        var name = await Prompt(T.Get(L.NewList), T.Get(L.ListName), T.Get(L.Create), T.Get(L.Cancel));
        if (string.IsNullOrWhiteSpace(name))
            return;
        if (await Guard(() => App.Service.CreateList(_teamId, name)))
            Rebuild();
    }

    private async Task NewProjectAsync()
    {
        var name = await Prompt(T.Get(L.NewProject), T.Get(L.Title), T.Get(L.Create), T.Get(L.Cancel));
        if (string.IsNullOrWhiteSpace(name))
            return;
        if (await Guard(() => App.Service.CreateProject(_teamId, name)))
            Rebuild();
    }

    private async Task NewTemplateAsync()
    {
        var name = await Prompt(T.Get(L.SaveAsTemplate), T.Get(L.TemplateName), T.Get(L.Save), T.Get(L.Cancel));
        if (string.IsNullOrWhiteSpace(name))
            return;
        var title = await Prompt(T.Get(L.SaveAsTemplate), T.Get(L.Title), T.Get(L.Save), T.Get(L.Cancel));
        if (string.IsNullOrWhiteSpace(title))
            return;
        if (await Guard(() => App.Service.SaveTemplate(_teamId, name, new[] { new TemplateTaskPayload { Title = title } })))
            Rebuild();
    }

    private async Task UseTemplateAsync(string templateId)
    {
        var lists = App.Service.Lists(_teamId);
        if (lists.Count == 0)
        {
            await Alert(T.Get(L.NoLists));
            return;
        }

        var choice = await Choose(T.Get(L.Lists), T.Get(L.Cancel), null,
            lists.Select(x => x.Name).ToArray());
        var list = lists.FirstOrDefault(x => x.Name == choice);
        if (list == null)
            return;
        if (await Guard(() => App.Service.CreateFromTemplate(_teamId, list.ListId, templateId)))
            await Alert(T.Get(L.Done));
    }

    private async Task ImportTemplateAsync()
    {
        var json = await Clipboard.GetTextAsync();
        if (string.IsNullOrWhiteSpace(json))
        {
            await Alert(T.Get(L.Error));
            return;
        }

        if (await Guard(() => App.Service.ImportTemplate(_teamId, json)))
        {
            await Alert(T.Get(L.Done));
            Rebuild();
        }
    }

    private static string ShortenLink(string link) =>
        string.IsNullOrEmpty(link) ? "—" : link.Length <= 32 ? link : link[..32] + "…";

    private async Task RenameTeamAsync(Team team)
    {
        var name = await Prompt(T.Get(L.Rename), T.Get(L.TeamName), T.Get(L.Save), T.Get(L.Cancel));
        if (string.IsNullOrWhiteSpace(name))
            return;
        if (!await Guard(() => App.Service.UpdateTeam(_teamId, name, team.Mode, team.Color, team.Policy)))
            return;
        Title = name.Trim();
        Rebuild();
    }

    private async Task ChangeColorAsync(Team team)
    {
        var color = await ColorPicker.PickAsync(this, T);
        if (color == null)
            return;
        if (await Guard(() => App.Service.UpdateTeam(_teamId, team.Name, team.Mode, color, team.Policy)))
            Rebuild();
    }

    private async Task BroadcastAsync()
    {
        var body = await Prompt(T.Get(L.BroadcastTitle), T.Get(L.Message), T.Get(L.Send), T.Get(L.Cancel));
        if (string.IsNullOrWhiteSpace(body))
            return;
        if (await Guard(() => App.Service.Broadcast(_teamId, body)))
            Rebuild();
    }

    private async Task AddMemberAsync()
    {
        if (App.Service.AddableContacts(_teamId).Count == 0)
        {
            await Alert(T.Get(L.NoAddableContacts));
            return;
        }

        Navigate(new AddMemberPage(_teamId));
    }

    private async Task RemoveAsync(string userId)
    {
        if (!await Confirm(T.Get(L.RemoveMember) + "?"))
            return;
        if (await Guard(() => App.Service.RemoveMember(_teamId, userId)))
            Rebuild();
    }

    private async Task CopyAsync(string value)
    {
        await Clipboard.Default.SetTextAsync(value);
        await Alert(T.Get(L.Copied));
    }

    private async Task ShareAsync(string name, string link)
    {
        await Share.Default.RequestAsync(new ShareTextRequest
        {
            Title = name,
            Text = name + " — " + link
        });
    }
}
