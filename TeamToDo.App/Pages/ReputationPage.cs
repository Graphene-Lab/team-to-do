namespace TeamToDo.App.Pages;

using TeamToDo.App.Services;
using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;

/// <summary>Reputation of the members with the flower indicator (specification §10).</summary>
public sealed class ReputationPage : PageBase
{
    private readonly string _teamId;

    public ReputationPage(string teamId)
    {
        _teamId = teamId;
        Title = T.Get(L.Reputation);
    }

    protected override View BuildContent()
    {
        var members = _teamId == null
            ? App.Service.Teams()
                .SelectMany(t => App.Service.Members(t.TeamId))
                .GroupBy(x => x.UserId)
                .Select(x => x.First())
                .ToList()
            : App.Service.Members(_teamId);

        var isAdmin = _teamId != null &&
                      App.Service.Members(_teamId).FirstOrDefault(x => x.UserId == App.Service.MeId)?.Role
                      is TeamRole.Owner or TeamRole.Admin;

        var stack = new VerticalStackLayout { Spacing = 8 };
        foreach (var member in members)
        {
            var visible = CanSeeScore(member);
            var score = App.Service.ReputationOf(member.UserId);
            var flower = visible
                ? score > 0 ? Flower(FlowerState.Bloomed) : score < 0 ? Flower(FlowerState.Withered) : Flower(FlowerState.Neutral)
                : "•";
            var daily = member.UserId == App.Service.MeId ? App.Service.DailyPointsOf(member.UserId) : (int?)null;

            var row = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                },
                ColumnSpacing = 10
            };
            row.Add(Ui.Label(flower, 24), 0, 0);
            row.Add(new VerticalStackLayout
            {
                Spacing = 2,
                Children =
                {
                    Ui.Label(member.DisplayName ?? member.UserId, 15, true),
                    Ui.Caption(T.Get(L.ReputationScore) + ": " + (visible ? score.ToString("0") : "—") +
                               (daily == null ? string.Empty : " · " + T.Get(L.TodayPoints) + ": " + daily))
                }
            }, 1, 0);

            var userId = member.UserId;
            if (isAdmin)
                row.Add(Ui.Button(T.Get(L.AdminDetail), () => _ = ShowDetailAsync(userId), false), 2, 0);
            stack.Children.Add(Ui.Card(row));
        }

        return Scroll(Ui.Label(T.Get(L.Reputation), 24, true), stack);
    }

    private bool CanSeeScore(Membership member)
    {
        if (member.UserId == App.Service.MeId)
            return true;

        var settings = App.Service.State.Settings;
        if (!settings.ReputationVisibleToTeam)
            return false;

        if (_teamId == null)
            return false;
        var me = App.Service.Members(_teamId).FirstOrDefault(x => x.UserId == App.Service.MeId);
        if (me?.Role is TeamRole.Owner or TeamRole.Admin)
            return true;
        var team = App.Service.Teams().FirstOrDefault(x => x.TeamId == _teamId);
        return team?.Policy?.ReputationVisibleToTeam ?? true;
    }

    private async Task ShowDetailAsync(string userId)
    {
        if (_teamId == null)
        {
            await Alert(T.Get(L.NoTeams));
            return;
        }

        try
        {
            var points = App.Service.PointsOf(_teamId, userId);
            var text = points.Count == 0
                ? T.Get(L.NoTasks)
                : string.Join("\n", points.Take(20).Select(x =>
                    Ui.Short(x.CreatedUtc) + " · " + x.Score + " · " + ThankYouRules.ColourBand(x.Score) +
                    (string.IsNullOrEmpty(x.Comment) ? string.Empty : " · " + x.Comment)));
            await Alert(text);
        }
        catch (DomainException exception)
        {
            await Alert(T.GetError(exception));
        }
    }

    private static string Flower(FlowerState state) => state switch
    {
        FlowerState.Bloomed => "🌻",
        FlowerState.Withered => "🥀",
        _ => "🌼"
    };
}
