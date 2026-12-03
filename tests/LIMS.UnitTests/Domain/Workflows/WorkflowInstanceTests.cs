using LIMS.Domain.Workflows;
using LIMS.Domain.Workflows.Enums;
using LIMS.Domain.Workflows.Exceptions;

namespace LIMS.UnitTests.Domain.Workflows;

public sealed class WorkflowInstanceTests
{
    private static readonly DateTime StartedAt =
        new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    private static WorkflowDefinition CreateActiveDefinition()
    {
        var definition = WorkflowDefinition.Create(
            "SAMPLE_REVIEW",
            "Sample Review",
            null,
            "creator",
            2,
            StartedAt);

        definition.AddStep(
            1,
            "INITIAL_REVIEW",
            "Initial Review",
            null,
            WorkflowStepType.Review,
            true,
            false,
            24,
            "Reviewer",
            StartedAt);

        definition.AddStep(
            2,
            "FINAL_APPROVAL",
            "Final Approval",
            null,
            WorkflowStepType.Approval,
            true,
            true,
            48,
            "Admin",
            StartedAt);

        definition.Activate(StartedAt.AddMinutes(1));

        return definition;
    }

    private static WorkflowInstance StartInstance(
        WorkflowDefinition? definition = null)
    {
        return WorkflowInstance.Start(
            definition ?? CreateActiveDefinition(),
            "Sample",
            Guid.NewGuid(),
            "starter",
            StartedAt.AddHours(1));
    }

    [Fact]
    public void Start_ShouldCreateInProgressInstance()
    {
        var definition = CreateActiveDefinition();

        var referenceId = Guid.NewGuid();

        var instance = WorkflowInstance.Start(
            definition,
            "Sample",
            referenceId,
            "starter",
            StartedAt.AddHours(1));

        Assert.NotEqual(Guid.Empty, instance.Id);
        Assert.Equal(definition.Id, instance.WorkflowDefinitionId);
        Assert.Equal(2, instance.WorkflowDefinitionVersion);
        Assert.Equal(definition.Name, instance.WorkflowName);
        Assert.Equal("Sample", instance.ReferenceType);
        Assert.Equal(referenceId, instance.ReferenceId);
        Assert.Equal("starter", instance.StartedByUserId);
        Assert.Equal(WorkflowInstanceStatus.InProgress, instance.Status);
        Assert.Equal(StartedAt.AddHours(1), instance.StartedAt);
        Assert.Equal(2, instance.Tasks.Count);
    }

    [Fact]
    public void Start_ShouldCreateTasksInSequenceOrder()
    {
        var instance = StartInstance();

        Assert.Equal(
            new[] { 1, 2 },
            instance.Tasks.Select(x => x.Sequence).ToArray());
    }

    [Fact]
    public void Start_ShouldCalculateTaskDueDates()
    {
        var instance = StartInstance();

        var tasks = instance.Tasks.OrderBy(x => x.Sequence).ToArray();

        Assert.Equal(
            StartedAt.AddHours(25),
            tasks[0].DueAt);

        Assert.Equal(
            StartedAt.AddHours(49),
            tasks[1].DueAt);
    }

    [Fact]
    public void Start_ShouldThrow_WhenDefinitionIsNotActive()
    {
        var definition = WorkflowDefinition.Create(
            "DRAFT_WORKFLOW",
            "Draft Workflow",
            null,
            "creator",
            1,
            StartedAt);

        Assert.Throws<WorkflowDomainException>(() =>
            WorkflowInstance.Start(
                definition,
                "Sample",
                Guid.NewGuid(),
                "starter",
                StartedAt));
    }

    [Fact]
    public void Start_ShouldThrow_WhenReferenceIdIsEmpty()
    {
        var definition = CreateActiveDefinition();

        Assert.Throws<WorkflowDomainException>(() =>
            WorkflowInstance.Start(
                definition,
                "Sample",
                Guid.Empty,
                "starter",
                StartedAt));
    }

    [Fact]
    public void Start_ShouldThrow_WhenStartedByUserIsEmpty()
    {
        var definition = CreateActiveDefinition();

        Assert.Throws<WorkflowDomainException>(() =>
            WorkflowInstance.Start(
                definition,
                "Sample",
                Guid.NewGuid(),
                " ",
                StartedAt));
    }

    [Fact]
    public void AssignTask_ShouldAssignTaskToUser()
    {
        var instance = StartInstance();
        var task = instance.Tasks.First();

        instance.AssignTask(
            task.Id,
            "reviewer-1",
            StartedAt.AddHours(2));

        Assert.Equal(WorkflowTaskStatus.Assigned, task.Status);
        Assert.Equal("reviewer-1", task.AssignedToUserId);
    }

    [Fact]
    public void AssignTask_ShouldThrow_WhenTaskDoesNotExist()
    {
        var instance = StartInstance();

        Assert.Throws<WorkflowDomainException>(() =>
            instance.AssignTask(
                Guid.NewGuid(),
                "reviewer-1",
                StartedAt.AddHours(2)));
    }

    [Fact]
    public void StartTask_ShouldThrow_WhenPreviousRequiredTaskIsNotCompleted()
    {
        var instance = StartInstance();

        var secondTask = instance.Tasks
            .Single(x => x.Sequence == 2);

        instance.AssignTask(
            secondTask.Id,
            "admin-1",
            StartedAt.AddHours(2));

        Assert.Throws<WorkflowDomainException>(() =>
            instance.StartTask(
                secondTask.Id,
                "admin-1",
                StartedAt.AddHours(3)));
    }

    [Fact]
    public void CompleteTask_ShouldCompleteWorkflow_WhenAllRequiredTasksAreCompleted()
    {
        var instance = StartInstance();

        var tasks = instance.Tasks
            .OrderBy(x => x.Sequence)
            .ToArray();

        instance.AssignTask(
            tasks[0].Id,
            "reviewer-1",
            StartedAt.AddHours(2));

        instance.StartTask(
            tasks[0].Id,
            "reviewer-1",
            StartedAt.AddHours(3));

        instance.CompleteTask(
            tasks[0].Id,
            "reviewer-1",
            "Review completed",
            StartedAt.AddHours(4));

        Assert.Equal(WorkflowInstanceStatus.InProgress, instance.Status);

        instance.AssignTask(
            tasks[1].Id,
            "admin-1",
            StartedAt.AddHours(5));

        instance.StartTask(
            tasks[1].Id,
            "admin-1",
            StartedAt.AddHours(6));

        var completedAt = StartedAt.AddHours(7);

        instance.CompleteTask(
            tasks[1].Id,
            "admin-1",
            "Approved",
            completedAt);

        Assert.Equal(WorkflowInstanceStatus.Completed, instance.Status);
        Assert.Equal(completedAt, instance.CompletedAt);
        Assert.All(
            tasks,
            task => Assert.Equal(WorkflowTaskStatus.Completed, task.Status));
    }

    [Fact]
    public void CompleteTask_ShouldThrow_WhenTaskIsNotAssignedToUser()
    {
        var instance = StartInstance();
        var task = instance.Tasks.First();

        instance.AssignTask(
            task.Id,
            "reviewer-1",
            StartedAt.AddHours(2));

        Assert.Throws<WorkflowDomainException>(() =>
            instance.CompleteTask(
                task.Id,
                "another-user",
                null,
                StartedAt.AddHours(3)));
    }

    [Fact]
    public void RejectTask_ShouldRejectWorkflowAndCancelRemainingTasks()
    {
        var instance = StartInstance();

        var tasks = instance.Tasks
            .OrderBy(x => x.Sequence)
            .ToArray();

        instance.AssignTask(
            tasks[0].Id,
            "reviewer-1",
            StartedAt.AddHours(2));

        instance.StartTask(
            tasks[0].Id,
            "reviewer-1",
            StartedAt.AddHours(3));

        instance.RejectTask(
            tasks[0].Id,
            "reviewer-1",
            "Insufficient sample information",
            StartedAt.AddHours(4));

        Assert.Equal(WorkflowInstanceStatus.Rejected, instance.Status);
        Assert.Equal(
            WorkflowTaskStatus.Rejected,
            tasks[0].Status);

        Assert.Equal(
            WorkflowTaskStatus.Cancelled,
            tasks[1].Status);
    }

    [Fact]
    public void Cancel_ShouldSetCancelledStatusAndReason()
    {
        var instance = StartInstance();

        var cancelledAt = StartedAt.AddHours(2);

        instance.Cancel(
            "admin-1",
            "Cancelled by administrator",
            cancelledAt);

        Assert.Equal(WorkflowInstanceStatus.Cancelled, instance.Status);
        Assert.Equal(cancelledAt, instance.CancelledAt);
        Assert.Equal(
            "Cancelled by administrator",
            instance.CancellationReason);

        Assert.All(
            instance.Tasks,
            task => Assert.Equal(WorkflowTaskStatus.Cancelled, task.Status));
    }

    [Fact]
    public void Cancel_ShouldNormalizeEmptyReasonToNull()
    {
        var instance = StartInstance();

        instance.Cancel(
            "admin-1",
            " ",
            StartedAt.AddHours(2));

        Assert.Null(instance.CancellationReason);
    }

    [Fact]
    public void Cancel_ShouldThrow_WhenWorkflowIsAlreadyCompleted()
    {
        var instance = StartInstance();

        var tasks = instance.Tasks
            .OrderBy(x => x.Sequence)
            .ToArray();

        foreach (var task in tasks)
        {
            var userId = $"user-{task.Sequence}";

            instance.AssignTask(
                task.Id,
                userId,
                StartedAt.AddHours(task.Sequence + 1));

            instance.StartTask(
                task.Id,
                userId,
                StartedAt.AddHours(task.Sequence + 2));

            instance.CompleteTask(
                task.Id,
                userId,
                null,
                StartedAt.AddHours(task.Sequence + 3));
        }

        Assert.Equal(WorkflowInstanceStatus.Completed, instance.Status);

        Assert.Throws<WorkflowDomainException>(() =>
            instance.Cancel(
                "admin-1",
                null,
                StartedAt.AddHours(10)));
    }

    [Fact]
    public void Suspend_ShouldChangeStatusToSuspended()
    {
        var instance = StartInstance();

        instance.Suspend();

        Assert.Equal(WorkflowInstanceStatus.Suspended, instance.Status);
    }

    [Fact]
    public void Suspend_ShouldThrow_WhenWorkflowIsNotInProgress()
    {
        var instance = StartInstance();
        instance.Suspend();

        Assert.Throws<WorkflowDomainException>(() =>
            instance.Suspend());
    }

    [Fact]
    public void Resume_ShouldReturnWorkflowToInProgress()
    {
        var instance = StartInstance();

        instance.Suspend();
        instance.Resume();

        Assert.Equal(WorkflowInstanceStatus.InProgress, instance.Status);
    }

    [Fact]
    public void Resume_ShouldThrow_WhenWorkflowIsNotSuspended()
    {
        var instance = StartInstance();

        Assert.Throws<WorkflowDomainException>(() =>
            instance.Resume());
    }
}
