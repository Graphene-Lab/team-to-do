namespace TeamToDo.App.Pages;

using TeamToDo.App.Services;
using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;

/// <summary>Teams of the user; from here the user creates a team or joins one with an invite code.</summary>
public sealed class TeamsPage : PageBase
{
    public TeamsPage()
    {
        Title = T.Get(L.Teams);
    }

    protected override View BuildContent()
    {
        var header = Ui.Label(T.Get(L.Teams), 24, true);

        var actions = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 10
        };
        actions.Add(Ui.Button(T.Get(L.CreateTeam), () => _ = CreateTeamAsync()), 0, 0);
        actions.Add(Ui.Button(T.Get(L.JoinTeam), () => _ = JoinTeamAsync(), false), 1, 0);

        var list = new VerticalStackLayout { Spacing = 10 };
        var teams = App.Service.Teams();
        if (teams.Count == 0)
            list.Children.Add(Ui.Label(T.Get(L.NoTeams), 14, false, Ui.Muted));

        foreach (var team in teams)
        {
            var members = App.Service.Members(team.TeamId).Count;
            var card = Ui.Card(
                new Grid
                {
                    ColumnDefinitions =
                    {
                        new ColumnDefinition(GridLength.Auto),
                        new ColumnDefinition(GridLength.Star)
                    },
                    ColumnSpacing = 10,
                    Children =
                    {
                        Ui.TeamBar(team.Color),
                        new VerticalStackLayout
                        {
                            Spacing = 2,
                            Children =
                            {
                                Ui.Label(team.Name, 17, true),
                                Ui.Caption((team.Mode == TeamMode.Workflow ? T.Get(L.ModeWorkflow) : T.Get(L.ModeSimple)) +
                                           " · " + members + " " +
                                           (members == 1 ? T.Get(L.Member).ToLowerInvariant() : T.Get(L.Members).ToLowerInvariant()))
                            }
                        }
                    }
                });
            var tap = new TapGestureRecognizer();
            var teamId = team.TeamId;
            tap.Tapped += (_, _) => Navigate(new TeamPage(teamId));
            card.GestureRecognizers.Add(tap);
            list.Children.Add(card);
        }

        return Scroll(header, actions, list);
    }

    private async Task CreateTeamAsync()
    {
        var name = await Prompt(T.Get(L.CreateTeam), T.Get(L.TeamName), T.Get(L.Create), T.Get(L.Cancel));
        if (string.IsNullOrWhiteSpace(name))
            return;

        var mode = await Choose(T.Get(L.Mode), T.Get(L.Cancel), null,
            T.Get(L.ModeSimple), T.Get(L.ModeWorkflow));
        if (mode == null)
            return;
        var teamMode = mode == T.Get(L.ModeWorkflow) ? TeamMode.Workflow : TeamMode.Simple;

        var color = await PickColorAsync();
        if (color == null)
            return;

        if (!await Guard(() => App.Service.CreateTeam(name, teamMode, color)))
            return;
        await Alert(T.Get(L.TeamCreated) + ": " + name);
        Rebuild();
    }

    /// <summary>Shows the colours as swatches, not as hexadecimal codes.</summary>
    private async Task<string> PickColorAsync()
    {
        var colors = new[] { "#2E7D5B", "#4A90E2", "#B3261E", "#8D6E00", "#6A1B9A", "#00838F" };
        var completion = new TaskCompletionSource<string>();

        var grid = new Grid { ColumnSpacing = 16, RowSpacing = 16, HorizontalOptions = LayoutOptions.Center };
        for (var i = 0; i < 3; i++)
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        for (var i = 0; i < 2; i++)
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

        for (var i = 0; i < colors.Length; i++)
        {
            var hex = colors[i];
            var swatch = new Border
            {
                BackgroundColor = Ui.ParseColor(hex),
                WidthRequest = 72,
                HeightRequest = 72,
                Stroke = Colors.White,
                StrokeThickness = 3,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 36 }
            };
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) =>
            {
                completion.TrySetResult(hex);
                await Navigation.PopModalAsync();
            };
            swatch.GestureRecognizers.Add(tap);
            grid.Add(swatch, i % 3, i / 3);
        }

        var page = new ContentPage
        {
            BackgroundColor = Ui.Background,
            Title = T.Get(L.TeamColor),
            Content = new VerticalStackLayout
            {
                Spacing = 24,
                Padding = 24,
                VerticalOptions = LayoutOptions.Center,
                Children =
                {
                    Ui.Label(T.Get(L.TeamColor), 20, true),
                    grid,
                    Ui.Button(T.Get(L.Cancel), async () =>
                    {
                        completion.TrySetResult(null);
                        await Navigation.PopModalAsync();
                    }, false)
                }
            }
        };
        page.Disappearing += (_, _) => completion.TrySetResult(null);

        await Navigation.PushModalAsync(page);
        return await completion.Task;
    }

    private async Task JoinTeamAsync()
    {
        var code = await Prompt(T.Get(L.JoinTeam), T.Get(L.InviteCode), T.Get(L.JoinTeam), T.Get(L.Cancel));
        if (string.IsNullOrWhiteSpace(code))
            return;
        if (!await Guard(() => App.Service.JoinTeam(code)))
            return;
        await Alert(T.Get(L.JoinedTeam));
        Rebuild();
    }
}
