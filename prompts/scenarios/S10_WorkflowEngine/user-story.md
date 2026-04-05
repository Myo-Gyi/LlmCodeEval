# User Story: Workflow Engine Service

**As a** system administrator,  
**I want to** define and execute multi-step approval workflows with conditions and timeouts,  
**So that** business processes follow defined rules and approval chains.

## Acceptance Criteria

1. **Register Workflow**: Workflow definitions can be registered with a name and ordered list of steps. Duplicate workflow names return an error.

2. **Start Workflow**: Starting a workflow creates a new instance with a unique ID, initial data, status `InProgress`, and positions at step 0. Adds a history entry.

3. **Step Execution**: Each step may require approval (`RequiresApproval = true`) from a specific role (`ApproverRole`). Steps may also have a conditional check.

4. **Approval**: When a step requires approval, the workflow status becomes `AwaitingApproval`. The `ApproveStep` method advances to the next step if the actor's role matches the required `ApproverRole`. Mismatched roles are rejected.

5. **Rejection**: The `RejectStep` method sets the workflow status to `Rejected` and records the reason. Only steps that are `AwaitingApproval` can be rejected.

6. **Conditional Steps**: If a step has a `ConditionalField` and `ConditionalValue`, the workflow data must contain a matching key-value pair to proceed. Non-matching conditions cause the workflow to fail.

7. **Advance Workflow**: Moves to the next step. If the next step requires approval, sets status to `AwaitingApproval`. If there are no more steps, sets status to `Completed`.

8. **Cancel Workflow**: Workflows that are `NotStarted`, `InProgress`, or `AwaitingApproval` can be cancelled. Already completed/rejected/timed-out workflows cannot.

9. **Timeout Processing**: `ProcessTimeouts` checks all active workflows. If the current step has a timeout and the workflow has been on that step longer than the timeout duration, the workflow is marked as `TimedOut`. Returns the count of timed-out workflows.

10. **History**: Every state change is recorded with step name, action, actor role, optional comment, and timestamp.
