namespace TeamToDo.App.Pages;

using TeamToDo.App.Services;
using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;
using TeamToDo.Core.Services;

/// <summary>A project: period, status, progress, lists and its report.</summary>
public sealed class ProjectPage : PageBase
{
    private readonly string _projectId;

    public ProjectPage(string projectId)
    {
        _projectId = projectId;
        Title = T.Get(L.Project);
    }

    protected override View BuildContent()
    {
        var project = App.Service.Project(_projectId);
        if (project == null)
            return Scroll(Ui.Label(T.Get(L.ErrorNotFound), 14, false, Ui.Danger));

        var report = App.Service.ProjectReport(_projectId);
        var manager = App.Service.Members(project.TeamId)
            .FirstOrDefault(member => member.UserId == project.ManagerId);

        var header = new VerticalStackLayout
        {
            Spacing = 4,
            Children =
            {
                Ui.Label(project.Name, 24, true),
                Ui.Caption((project.Code ?? "—") + " · " + StatusName(project.Status)),
                Ui.Caption(Period(project) + " · " + T.Get(L.ProjectManager) + " " +
                           (manager?.DisplayName ?? project.ManagerId ?? "—"))
            }
        };

        var numbers = Ui.Card(
            Ui.Label(T.Get(L.Report), 17, true),
            Ui.Label(report.Progress.ToString("0.#") + "%", 22, true, Ui.Primary),
            Ui.Caption(T.Get(L.CompletedCount, report.Completed, report.Total)),
            Ui.Caption(T.Get(L.Overdue) + ": " + report.Overdue),
            Ui.Caption(T.Get(L.EstimatedMinutes) + ": " + report.EstimatedMinutes +
                       " · " + T.Get(L.ActualMinutes) + ": " + report.ActualMinutes));

        var statuses = new[]
        {
            ProjectStatus.Planned, ProjectStatus.Active, ProjectStatus.OnHold,
            ProjectStatus.Completed, ProjectStatus.Cancelled
        };
        var statusPicker = Ui.Picker(statuses.Select(StatusName),
            Math.Max(0, Array.IndexOf(statuses, project.Status)), index =>
                _ = Guard(() =>
                {
                    App.Service.UpdateProject(_projectId, status: statuses[index]);
                    Rebuild();
                }));

        var lists = new VerticalStackLayout { Spacing = 6 };
        foreach (var list in App.Service.Lists(project.TeamId).Where(list => list.ProjectId == _projectId))
        {
            var listId = list.ListId;
            var title = Ui.Label(list.Name, 15, true);
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) => Navigate(new ListPage(project.TeamId, listId));
            title.GestureRecognizers.Add(tap);
            lists.Children.Add(title);
        }

        var actions = Ui.Card(
            Ui.Label(T.Get(L.ProjectStatus), 17, true),
            statusPicker,
            Ui.Button(T.Get(L.NewList), () => _ = NewListAsync(project.TeamId), false),
            Ui.Button(T.Get(L.Rename), () => _ = RenameAsync(project.Name), false));

        return Scroll(header, numbers, Ui.Card(Ui.Label(T.Get(L.Lists), 17, true), lists), actions);
    }

    private async Task NewListAsync(string teamId)
    {
        var name = await Prompt(T.Get(L.NewList), T.Get(L.ListName), T.Get(L.Create), T.Get(L.Cancel));
        if (string.IsNullOrWhiteSpace(name))
            return;
        if (await Guard(() => App.Service.CreateList(teamId, name, null, _projectId)))
            Rebuild();
    }

    private async Task RenameAsync(string current)
    {
        var name = await Prompt(T.Get(L.Project), T.Get(L.Title), T.Get(L.Save), T.Get(L.Cancel));
        if (string.IsNullOrWhiteSpace(name))
            return;
        if (await Guard(() => App.Service.UpdateProject(_projectId, name: name)))
            Rebuild();
    }

    private static string Period(Project project)
    {
        var start = project.StartAt?.ToLocalTime().ToString("dd/MM/yyyy");
        var due = project.DueAt?.ToLocalTime().ToString("dd/MM/yyyy");
        return (start ?? "…") + " → " + (due ?? "…");
    }

    internal static string StatusName(ProjectStatus status) => status switch
    {
        ProjectStatus.Planned => T.Get(L.StatusPlanned),
        ProjectStatus.Active => T.Get(L.StatusActive),
        ProjectStatus.OnHold => T.Get(L.StatusOnHold),
        ProjectStatus.Completed => T.Get(L.StatusCompleted),
        _ => T.Get(L.StatusCancelled)
    };
}
