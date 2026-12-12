using TeamToDo.Core.Domain;
using TeamToDo.Core.Protocol;

namespace TeamToDo.Core.Services;

public sealed partial class TeamToDoService
{
    /// <summary>
    /// Assigns a "Thank You" point. Only after approval; when the task was completed late only the
    /// scores 1 and 2 are available (specification §10, AC-07, AC-08).
    /// </summary>
    public ThankYouPoint GiveThankYou(string taskId, string toUserId, int score, string comment = null)
    {
        var task = FindTask(taskId) ?? throw new DomainException(DomainError.NotFound);
        EnsureActiveMember(task.TeamId);
        PermissionMatrix.Ensure(TeamAction.AssignThankYouPoint, ActorFor(task));
        ThankYouRules.EnsureCanAssign(task, score);

        var assignment = task.Assignments.FirstOrDefault(x => x.UserId == toUserId && x.State == AssignmentState.Completed)
                         ?? throw new DomainException(DomainError.NotFound);
        if (State.ThankYouPoints.Any(x => x.TaskId == task.TaskId && x.AssignmentId == assignment.AssignmentId))
            throw new DomainException(DomainError.AlreadyScored);

        var point = new ThankYouPoint
        {
            TaskId = task.TaskId,
            AssignmentId = assignment.AssignmentId,
            FromUserId = MeId,
            ToUserId = toUserId,
            Score = score,
            Comment = comment,
            CreatedUtc = _clock()
        };
        State.ThankYouPoints.Add(point);
        ApplyReputation(toUserId);
        Audit(task, "ThankYou", null, score.ToString(), comment);

        Send(task.TeamId, new[] { toUserId }, Command.ThankYouPost, point);
        Persist();
        return point;
    }

    /// <summary>Aggregated reputation of a member (specification §10.2).</summary>
    public double ReputationOf(string userId) => ThankYouRules.Aggregate(State.ThankYouPoints, userId);

    /// <summary>Points received by a member today; this is the only detail the member sees.</summary>
    public int DailyPointsOf(string userId) => ThankYouRules.DailyTotal(State.ThankYouPoints, userId, _clock());

    /// <summary>Detail of the points of a member, reserved to the owner and the admins.</summary>
    public IReadOnlyList<ThankYouPoint> PointsOf(string teamId, string userId)
    {
        var membership = Me(teamId);
        if (membership == null || membership.Role == TeamRole.Member)
            throw new DomainException(DomainError.Forbidden);
        var taskIds = State.Tasks.Where(x => x.TeamId == teamId).Select(x => x.TaskId).ToHashSet();
        return State.ThankYouPoints.Where(x => x.ToUserId == userId && taskIds.Contains(x.TaskId))
            .OrderByDescending(x => x.CreatedUtc).ToList();
    }

    /// <summary>Flower shown for a score (specification §10.2).</summary>
    public static FlowerState FlowerOf(int score) => ThankYouRules.Flower(score);

    private void ApplyReputation(string userId)
    {
        var score = ReputationOf(userId);
        if (State.Me?.UserId == userId)
            State.Me.ReputationScore = score;
        var known = State.KnownUsers.FirstOrDefault(x => x.UserId == userId);
        if (known != null)
            known.ReputationScore = score;
    }

    private void ApplyThankYou(ThankYouPoint point, ProtocolEnvelope envelope)
    {
        if (point == null || State.ThankYouPoints.Any(x => x.FeedbackId == point.FeedbackId))
            return;
        if (envelope != null)
        {
            var task = FindTask(point.TaskId) ?? throw new DomainException(DomainError.NotFound);
            var sender = EnsureSender(task.TeamId, envelope.SenderId);
            if (point.FromUserId != envelope.SenderId ||
                task.CreatedBy != envelope.SenderId && sender.Role is not (TeamRole.Owner or TeamRole.Admin))
                throw new DomainException(DomainError.Forbidden);
        }

        State.ThankYouPoints.Add(point);
        ApplyReputation(point.ToUserId);
    }
}
