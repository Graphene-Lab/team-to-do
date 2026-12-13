using TeamToDo.Core.Domain;

namespace TeamToDo.Core.Services;

/// <summary>Report of a project: tasks, progress and time.</summary>
public sealed record ProjectReport(
    string ProjectId,
    string Name,
    int Total,
    int Completed,
    int Open,
    int Overdue,
    int EstimatedMinutes,
    int ActualMinutes,
    double Progress);

/// <summary>Report of a member: tasks, punctuality and time.</summary>
public sealed record PersonReport(
    string UserId,
    string Name,
    int Open,
    int Completed,
    int Overdue,
    int OnTime,
    int Late,
    int ActualMinutes);

/// <summary>Calculations of the reports, without any dependency on the user interface.</summary>
public static class Reports
{
    public static ProjectReport Project(Project project, IReadOnlyCollection<TaskItem> tasks, DateTime now)
    {
        var active = (tasks ?? Array.Empty<TaskItem>())
            .Where(task => task.State is not (TaskState.Archived or TaskState.Cancelled))
            .ToList();
        var completed = active.Count(task => task.State == TaskState.Approved);
        var overdue = active.Count(task => task.DueAt != null && task.DueAt < now &&
                                           task.State is not (TaskState.Approved or TaskState.Archived
                                               or TaskState.Cancelled));
        var estimated = active.Sum(task => task.EstimatedMinutes ?? 0);
        var actual = active.SelectMany(task => task.Assignments).Sum(assignment => assignment.TimeSpentSeconds) / 60;
        var progress = active.Count == 0 ? 0 : Math.Round(100.0 * completed / active.Count, 1);
        return new ProjectReport(project?.ProjectId, project?.Name, active.Count, completed,
            active.Count - completed, overdue, estimated, actual, progress);
    }

    public static IReadOnlyList<PersonReport> People(IEnumerable<Membership> members,
        IReadOnlyCollection<TaskItem> tasks, DateTime now)
    {
        var list = new List<PersonReport>();
        foreach (var member in members ?? Enumerable.Empty<Membership>())
        {
            var mine = (tasks ?? Array.Empty<TaskItem>())
                .Where(task => task.State is not (TaskState.Archived or TaskState.Cancelled))
                .Where(task => task.Assignments.Any(assignment => assignment.UserId == member.UserId &&
                                                                  assignment.State != AssignmentState.Rejected))
                .ToList();
            var completed = mine.Where(task => task.State == TaskState.Approved).ToList();
            var overdue = mine.Count(task => task.DueAt != null && task.DueAt < now &&
                                             task.State is not (TaskState.Approved or TaskState.Archived
                                                 or TaskState.Cancelled));
            var onTime = completed.Count(task => task.DueAt == null || task.CompletedUtc == null ||
                                                 task.CompletedUtc <= task.DueAt);
            var actual = mine.SelectMany(task => task.Assignments)
                .Where(assignment => assignment.UserId == member.UserId)
                .Sum(assignment => assignment.TimeSpentSeconds) / 60;
            list.Add(new PersonReport(member.UserId, member.DisplayName ?? member.UserId,
                mine.Count - completed.Count, completed.Count, overdue, onTime,
                completed.Count - onTime, actual));
        }

        return list.OrderByDescending(report => report.Open).ToList();
    }
}
