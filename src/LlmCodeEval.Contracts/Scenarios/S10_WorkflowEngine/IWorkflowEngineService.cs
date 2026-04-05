using LlmCodeEval.Contracts.Shared;

namespace LlmCodeEval.Contracts.Scenarios.S10_WorkflowEngine;

public enum WorkflowStatus
{
    NotStarted,
    InProgress,
    AwaitingApproval,
    Approved,
    Rejected,
    Completed,
    TimedOut,
    Cancelled
}

public record WorkflowDefinition(
    string WorkflowName,
    List<WorkflowStep> Steps
);

public record WorkflowStep(
    string StepName,
    bool RequiresApproval,
    string? ApproverRole,       // e.g., "Manager", "Director"
    TimeSpan? Timeout,
    string? ConditionalField,   // field name to evaluate
    string? ConditionalValue    // required value to proceed
);

public record WorkflowInstance(
    Guid InstanceId,
    string WorkflowName,
    WorkflowStatus Status,
    int CurrentStepIndex,
    string CurrentStepName,
    Dictionary<string, string> Data,
    List<WorkflowHistoryEntry> History,
    DateTime CreatedAt,
    DateTime? CompletedAt
);

public record WorkflowHistoryEntry(
    string StepName,
    WorkflowStatus Action,
    string? ActorRole,
    string? Comment,
    DateTime Timestamp
);

public interface IWorkflowEngineService
{
    /// <summary>
    /// Registers a workflow definition that can be instantiated later.
    /// </summary>
    Result RegisterWorkflow(WorkflowDefinition definition);

    /// <summary>
    /// Creates and starts a new workflow instance. Sets status to InProgress
    /// and advances to the first step.
    /// </summary>
    Result<WorkflowInstance> StartWorkflow(string workflowName, Dictionary<string, string> initialData);

    /// <summary>
    /// Gets a workflow instance by ID.
    /// </summary>
    Result<WorkflowInstance> GetWorkflowInstance(Guid instanceId);

    /// <summary>
    /// Approves the current step (if it requires approval). Advances to the next step.
    /// The actorRole must match the step's ApproverRole.
    /// </summary>
    Result<WorkflowInstance> ApproveStep(Guid instanceId, string actorRole, string? comment = null);

    /// <summary>
    /// Rejects the current step. Sets workflow status to Rejected.
    /// </summary>
    Result<WorkflowInstance> RejectStep(Guid instanceId, string actorRole, string reason);

    /// <summary>
    /// Advances the workflow to the next step. If the current step has a conditional,
    /// checks that the workflow data matches. If the next step requires approval,
    /// sets status to AwaitingApproval. If no more steps, sets status to Completed.
    /// </summary>
    Result<WorkflowInstance> AdvanceWorkflow(Guid instanceId);

    /// <summary>
    /// Cancels a workflow that is not yet Completed, Rejected, or TimedOut.
    /// </summary>
    Result<WorkflowInstance> CancelWorkflow(Guid instanceId);

    /// <summary>
    /// Checks all active workflows for timed-out steps and marks them as TimedOut.
    /// Returns the number of workflows that were timed out.
    /// </summary>
    int ProcessTimeouts(DateTime currentTime);
}
