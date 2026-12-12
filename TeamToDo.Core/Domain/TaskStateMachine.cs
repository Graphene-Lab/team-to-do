namespace TeamToDo.Core.Domain;

/// <summary>
/// Explicit state machine of the task (specification §6.1 and §6.2).
/// Every pair not present in the transition table is rejected with a domain exception.
/// </summary>
public static class TaskStateMachine
{
    private static readonly Dictionary<(TaskState From, TaskEvent Event), TaskState> Transitions = Build();

    private static Dictionary<(TaskState, TaskEvent), TaskState> Build()
    {
        var map = new Dictionary<(TaskState, TaskEvent), TaskState>
        {
            // Creation
            [(TaskState.Created, TaskEvent.SendToInbox)] = TaskState.PendingAcceptance,
            [(TaskState.Created, TaskEvent.AssignDirect)] = TaskState.Accepted,

            // Acceptance
            [(TaskState.PendingAcceptance, TaskEvent.FirstAssigneeAccepted)] = TaskState.Accepted,
            [(TaskState.PendingAcceptance, TaskEvent.AssigneeRejected)] = TaskState.Rejected,

            // Work in progress
            [(TaskState.Accepted, TaskEvent.StartWork)] = TaskState.InProgress,
            [(TaskState.Reopened, TaskEvent.StartWork)] = TaskState.InProgress,

            // Completion by the assignees
            [(TaskState.Accepted, TaskEvent.Complete)] = TaskState.CompletedByAssignees,
            [(TaskState.InProgress, TaskEvent.Complete)] = TaskState.CompletedByAssignees,
            [(TaskState.Overdue, TaskEvent.Complete)] = TaskState.CompletedByAssignees,
            [(TaskState.Reopened, TaskEvent.Complete)] = TaskState.CompletedByAssignees,

            // Approval
            [(TaskState.CompletedByAssignees, TaskEvent.RequestApproval)] = TaskState.PendingApproval,
            [(TaskState.CompletedByAssignees, TaskEvent.Approve)] = TaskState.Approved,
            [(TaskState.PendingApproval, TaskEvent.Approve)] = TaskState.Approved,
            [(TaskState.CompletedByAssignees, TaskEvent.RejectCompletion)] = TaskState.Rejected,
            [(TaskState.PendingApproval, TaskEvent.RejectCompletion)] = TaskState.Rejected,

            // Rework
            [(TaskState.Rejected, TaskEvent.Reopen)] = TaskState.Reopened,
            [(TaskState.Rejected, TaskEvent.Reassign)] = TaskState.PendingAcceptance,

            // Closure
            [(TaskState.Approved, TaskEvent.Archive)] = TaskState.Archived
        };

        // Overdue: any non terminal, non approved, non archived, non cancelled state.
        foreach (var state in new[]
                 {
                     TaskState.Created, TaskState.PendingAcceptance, TaskState.Accepted, TaskState.InProgress,
                     TaskState.CompletedByAssignees, TaskState.PendingApproval, TaskState.Rejected, TaskState.Reopened
                 })
        {
            map[(state, TaskEvent.DueDatePassed)] = TaskState.Overdue;
        }

        // Cancellation from any active state.
        foreach (var state in new[]
                 {
                     TaskState.Created, TaskState.PendingAcceptance, TaskState.Accepted, TaskState.InProgress,
                     TaskState.CompletedByAssignees, TaskState.PendingApproval, TaskState.Approved, TaskState.Rejected,
                     TaskState.Reopened, TaskState.Overdue
                 })
        {
            map[(state, TaskEvent.Cancel)] = TaskState.Cancelled;
        }

        return map;
    }

    /// <summary>True when the transition exists in table 6.2.</summary>
    public static bool CanTransition(TaskState from, TaskEvent transition) => Transitions.ContainsKey((from, transition));

    /// <summary>Returns the target state, or throws when the transition is not allowed (AC-10).</summary>
    public static TaskState Next(TaskState from, TaskEvent transition)
    {
        if (!Transitions.TryGetValue((from, transition), out var next))
            throw new DomainException(DomainError.InvalidTransition, $"{from} --{transition}--> ?");
        return next;
    }

    /// <summary>Applies the transition to the task, updating the timestamps of the target state.</summary>
    public static TaskState Apply(TaskItem task, TaskEvent transition, DateTime now)
    {
        var next = Next(task.State, transition);
        task.State = next;
        task.UpdatedUtc = now;
        switch (next)
        {
            case TaskState.CompletedByAssignees:
                task.CompletedUtc ??= now;
                break;
            case TaskState.Approved:
                task.ApprovedUtc = now;
                break;
            case TaskState.Archived:
                task.ArchivedUtc = now;
                break;
        }

        return next;
    }

    /// <summary>Events accepted by a state.</summary>
    public static IReadOnlyList<TaskEvent> AllowedEvents(TaskState state) =>
        Transitions.Where(x => x.Key.From == state).Select(x => x.Key.Event).OrderBy(x => x).ToList();

    /// <summary>True for the terminal states, which have no outgoing transition.</summary>
    public static bool IsTerminal(TaskState state) => state is TaskState.Archived or TaskState.Cancelled;
}
