using LlmCodeEval.Contracts.Scenarios.S10_WorkflowEngine;
using LlmCodeEval.Tests.TestInfrastructure;
using Xunit;

namespace LlmCodeEval.Tests.Scenarios.S10_WorkflowEngine;

[Scenario("S10_WorkflowEngine")]
public class WorkflowEngineTests
{
    private readonly IWorkflowEngineService? _service;

    public WorkflowEngineTests()
    {
        if (ImplementationLoader.IsConfigured)
            _service = ImplementationLoader.CreateInstance<IWorkflowEngineService>();
    }

    private void EnsureService()
    {
        if (_service == null)
            throw new InvalidOperationException("IMPL_DLL_PATH not set — run via orchestrator.");
    }

    private WorkflowDefinition SimpleWorkflow() => new(
        WorkflowName: "SimpleApproval",
        Steps:
        [
            new WorkflowStep("Submit", RequiresApproval: false, null, null, null, null),
            new WorkflowStep("ManagerReview", RequiresApproval: true, "Manager", null, null, null),
            new WorkflowStep("Complete", RequiresApproval: false, null, null, null, null)
        ]
    );

    private WorkflowDefinition ConditionalWorkflow() => new(
        WorkflowName: "ConditionalFlow",
        Steps:
        [
            new WorkflowStep("Submit", RequiresApproval: false, null, null, null, null),
            new WorkflowStep("CheckPriority", RequiresApproval: false, null, null, "Priority", "High"),
            new WorkflowStep("Complete", RequiresApproval: false, null, null, null, null)
        ]
    );

    [Fact]
    public void RegisterWorkflow_ValidDefinition_Succeeds()
    {
        EnsureService();
        var result = _service!.RegisterWorkflow(SimpleWorkflow());
        Assert.True(result.Success);
    }

    [Fact]
    public void RegisterWorkflow_DuplicateName_Fails()
    {
        EnsureService();
        _service!.RegisterWorkflow(SimpleWorkflow());
        var result = _service.RegisterWorkflow(SimpleWorkflow());
        Assert.False(result.Success);
    }

    [Fact]
    public void StartWorkflow_ValidName_ReturnsInstance()
    {
        EnsureService();
        _service!.RegisterWorkflow(SimpleWorkflow());
        var result = _service.StartWorkflow("SimpleApproval", new Dictionary<string, string>());

        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(WorkflowStatus.InProgress, result.Data!.Status);
        Assert.NotEqual(Guid.Empty, result.Data.InstanceId);
    }

    [Fact]
    public void StartWorkflow_UnknownName_Fails()
    {
        EnsureService();
        var result = _service!.StartWorkflow("NonExistent", new Dictionary<string, string>());
        Assert.False(result.Success);
    }

    [Fact]
    public void GetWorkflowInstance_Existing_ReturnsInstance()
    {
        EnsureService();
        _service!.RegisterWorkflow(SimpleWorkflow());
        var started = _service.StartWorkflow("SimpleApproval", new Dictionary<string, string>());

        var result = _service.GetWorkflowInstance(started.Data!.InstanceId);
        Assert.True(result.Success);
        Assert.Equal(started.Data.InstanceId, result.Data!.InstanceId);
    }

    [Fact]
    public void AdvanceWorkflow_ToApprovalStep_SetsAwaitingApproval()
    {
        EnsureService();
        _service!.RegisterWorkflow(SimpleWorkflow());
        var instance = _service.StartWorkflow("SimpleApproval", new Dictionary<string, string>());

        var result = _service.AdvanceWorkflow(instance.Data!.InstanceId);

        Assert.True(result.Success);
        Assert.Equal(WorkflowStatus.AwaitingApproval, result.Data!.Status);
    }

    [Fact]
    public void ApproveStep_CorrectRole_AdvancesWorkflow()
    {
        EnsureService();
        _service!.RegisterWorkflow(SimpleWorkflow());
        var instance = _service.StartWorkflow("SimpleApproval", new Dictionary<string, string>());
        _service.AdvanceWorkflow(instance.Data!.InstanceId); // -> AwaitingApproval

        var result = _service.ApproveStep(instance.Data.InstanceId, "Manager", "Looks good");
        Assert.True(result.Success);
    }

    [Fact]
    public void ApproveStep_WrongRole_Fails()
    {
        EnsureService();
        _service!.RegisterWorkflow(SimpleWorkflow());
        var instance = _service.StartWorkflow("SimpleApproval", new Dictionary<string, string>());
        _service.AdvanceWorkflow(instance.Data!.InstanceId);

        var result = _service.ApproveStep(instance.Data.InstanceId, "Intern", "Please?");
        Assert.False(result.Success);
    }

    [Fact]
    public void RejectStep_SetsRejectedStatus()
    {
        EnsureService();
        _service!.RegisterWorkflow(SimpleWorkflow());
        var instance = _service.StartWorkflow("SimpleApproval", new Dictionary<string, string>());
        _service.AdvanceWorkflow(instance.Data!.InstanceId);

        var result = _service.RejectStep(instance.Data.InstanceId, "Manager", "Not approved");

        Assert.True(result.Success);
        Assert.Equal(WorkflowStatus.Rejected, result.Data!.Status);
    }

    [Fact]
    public void AdvanceWorkflow_ConditionalMet_Advances()
    {
        EnsureService();
        _service!.RegisterWorkflow(ConditionalWorkflow());
        var data = new Dictionary<string, string> { { "Priority", "High" } };
        var instance = _service.StartWorkflow("ConditionalFlow", data);

        // Advance past Submit → CheckPriority (conditional met) → should succeed
        var r1 = _service.AdvanceWorkflow(instance.Data!.InstanceId);
        Assert.True(r1.Success);
    }

    [Fact]
    public void AdvanceWorkflow_ConditionalNotMet_Fails()
    {
        EnsureService();
        _service!.RegisterWorkflow(ConditionalWorkflow());
        var data = new Dictionary<string, string> { { "Priority", "Low" } };
        var instance = _service.StartWorkflow("ConditionalFlow", data);

        // Advance past Submit → CheckPriority (conditional NOT met)
        var result = _service.AdvanceWorkflow(instance.Data!.InstanceId);
        // Should fail or not advance past the conditional step
        if (result.Success)
        {
            Assert.NotEqual(WorkflowStatus.Completed, result.Data!.Status);
        }
    }

    [Fact]
    public void CancelWorkflow_ActiveWorkflow_Succeeds()
    {
        EnsureService();
        _service!.RegisterWorkflow(SimpleWorkflow());
        var instance = _service.StartWorkflow("SimpleApproval", new Dictionary<string, string>());

        var result = _service.CancelWorkflow(instance.Data!.InstanceId);

        Assert.True(result.Success);
        Assert.Equal(WorkflowStatus.Cancelled, result.Data!.Status);
    }

    [Fact]
    public void CancelWorkflow_CompletedWorkflow_Fails()
    {
        EnsureService();
        var wf = new WorkflowDefinition("QuickComplete", [
            new WorkflowStep("OnlyStep", RequiresApproval: false, null, null, null, null)
        ]);
        _service!.RegisterWorkflow(wf);
        var instance = _service.StartWorkflow("QuickComplete", new Dictionary<string, string>());
        _service.AdvanceWorkflow(instance.Data!.InstanceId); // should complete

        var result = _service.CancelWorkflow(instance.Data.InstanceId);
        Assert.False(result.Success);
    }

    [Fact]
    public void WorkflowHistory_RecordsActions()
    {
        EnsureService();
        _service!.RegisterWorkflow(SimpleWorkflow());
        var instance = _service.StartWorkflow("SimpleApproval", new Dictionary<string, string>());
        _service.AdvanceWorkflow(instance.Data!.InstanceId);

        var current = _service.GetWorkflowInstance(instance.Data.InstanceId);
        Assert.NotEmpty(current.Data!.History);
    }

    [Fact]
    public void ProcessTimeouts_TimedOutStep_MarksTimedOut()
    {
        EnsureService();
        var wf = new WorkflowDefinition("TimeoutFlow", [
            new WorkflowStep("Submit", RequiresApproval: false, null, null, null, null),
            new WorkflowStep("TimedStep", RequiresApproval: true, "Manager", TimeSpan.FromMinutes(1), null, null)
        ]);
        _service!.RegisterWorkflow(wf);
        var instance = _service.StartWorkflow("TimeoutFlow", new Dictionary<string, string>());
        _service.AdvanceWorkflow(instance.Data!.InstanceId);

        // Simulate time passing
        var timedOut = _service.ProcessTimeouts(DateTime.UtcNow.AddMinutes(5));
        Assert.True(timedOut >= 1);

        var current = _service.GetWorkflowInstance(instance.Data.InstanceId);
        Assert.Equal(WorkflowStatus.TimedOut, current.Data!.Status);
    }
}
