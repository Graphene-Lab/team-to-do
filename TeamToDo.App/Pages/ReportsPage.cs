namespace TeamToDo.App.Pages;

using TeamToDo.App.Services;
using TeamToDo.Core.Localization;

/// <summary>Reports of a team: progress of every project and load of every member.</summary>
public sealed class ReportsPage : PageBase
{
    private readonly string _teamId;

    public ReportsPage(string teamId)
    {
        _teamId = teamId;
        Title = T.Get(L.Reports);
    }

    protected override View BuildContent()
    {
        var projects = new VerticalStackLayout { Spacing = 10 };
        foreach (var project in App.Service.Projects(_teamId))
        {
            var report = App.Service.ProjectReport(project.ProjectId);
            var block = new VerticalStackLayout
            {
                Spacing = 2,
                Children =
                {
                    Ui.Label(project.Name, 15, true),
                    Ui.Label(report.Progress.ToString("0.#") + "%", 20, true, Ui.Primary),
                    Ui.Caption(T.Get(L.CompletedCount, report.Completed, report.Total) + " · " +
                               T.Get(L.Overdue) + " " + report.Overdue),
                    Ui.Caption(T.Get(L.EstimatedMinutes) + ": " + report.EstimatedMinutes + " · " +
                               T.Get(L.ActualMinutes) + ": " + report.ActualMinutes)
                }
            };
            var projectId = project.ProjectId;
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) => Navigate(new ProjectPage(projectId));
            block.GestureRecognizers.Add(tap);
            projects.Children.Add(block);
        }

        if (projects.Children.Count == 0)
            projects.Children.Add(Ui.Caption("—"));

        var people = new VerticalStackLayout { Spacing = 10 };
        foreach (var person in App.Service.PeopleReport(_teamId))
        {
            people.Children.Add(new VerticalStackLayout
            {
                Spacing = 2,
                Children =
                {
                    Ui.Label(person.Name, 15, true),
                    Ui.Caption(T.Get(L.CompletedCount, person.Completed, person.Completed + person.Open) +
                               " · " + T.Get(L.Overdue) + " " + person.Overdue),
                    Ui.Caption(T.Get(L.OnTime) + " " + person.OnTime + " · " + T.Get(L.Late) + " " +
                               person.Late + " · " + T.Get(L.ActualMinutes) + " " + person.ActualMinutes)
                }
            });
        }

        if (people.Children.Count == 0)
            people.Children.Add(Ui.Caption("—"));

        return Scroll(
            Ui.Label(T.Get(L.Reports), 24, true),
            Ui.Card(Ui.Label(T.Get(L.Projects), 17, true), projects),
            Ui.Card(Ui.Label(T.Get(L.Members), 17, true), people));
    }
}
