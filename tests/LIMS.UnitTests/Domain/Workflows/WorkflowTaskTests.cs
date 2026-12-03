
using LIMS.Domain.Workflows;
using LIMS.Domain.Workflows.Enums;
using LIMS.Domain.Workflows.Exceptions;

namespace LIMS.UnitTests.Domain.Workflows;

public sealed class WorkflowTaskTests
{
    private static readonly DateTime StartedAt =
        new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    private static WorkflowInstance CreateInstance(
    bool isRequired = true,
    bool allowReassignment = false)
    {
        var definition = WorkflowDefinition.Create(
            "TASK_TEST",
            "Task Test Workflow",
            null,
            "creator",
            1,
            StartedAt);

        // Step اصلی مورد آزمایش
        definition.AddStep(
            1,
            "TEST_TASK",
            "Test Task",
            null,
            WorkflowStepType.Task,
            isRequired,
            allowReassignment,
            null,
            null,
            StartedAt);

        // فعال‌سازی Workflow حداقل یک Step اجباری می‌خواهد.
        if (!isRequired)
        {
            definition.AddStep(
                2,
                "REQUIRED_TASK",
                "Required Task",
                null,
                WorkflowStepType.Task,
                true,
                false,
                null,
                null,
                StartedAt);
        }

        definition.Activate(StartedAt.AddMinutes(1));

        return WorkflowInstance.Start(
            definition,
            "Sample",
            Guid.NewGuid(),
            "starter",
            StartedAt.AddHours(1));
    }

    [Fact]
    public void AssignTask_ShouldSetAssignedUserAndTimestamp()
    {
        var instance = CreateInstance();
        var task = Assert.Single(instance.Tasks);
        var assignedAt = StartedAt.AddHours(2);

        instance.AssignTask(task.Id, "user-1", assignedAt);

        Assert.Equal(WorkflowTaskStatus.Assigned, task.Status);
        Assert.Equal("user-1", task.AssignedToUserId);
        Assert.Equal(assignedAt, task.AssignedAt);
    }

    [Fact]
    public void AssignTask_ShouldNormalizeAssignedUserId()
    {
        var instance = CreateInstance();
        var task = Assert.Single(instance.Tasks);

        instance.AssignTask(task.Id, " user-1 ", StartedAt.AddHours(2));

        Assert.Equal("user-1", task.AssignedToUserId);
    }

    [Fact]
    public void AssignTask_ShouldThrow_WhenAssignedUserIsEmpty()
    {
        var instance = CreateInstance();
        var task = Assert.Single(instance.Tasks);

        Assert.Throws<WorkflowDomainException>(() =>
            instance.AssignTask(task.Id, " ", StartedAt.AddHours(2)));
    }

    [Fact]
    public void AssignTask_ShouldThrow_WhenReassignmentIsNotAllowed()
    {
        var instance = CreateInstance(allowReassignment: false);
        var task = Assert.Single(instance.Tasks);

        instance.AssignTask(task.Id, "user-1", StartedAt.AddHours(2));

        Assert.Throws<WorkflowDomainException>(() =>
            instance.AssignTask(task.Id, "user-2", StartedAt.AddHours(3)));
    }

    [Fact]
    public void AssignTask_ShouldAllowReassignment_WhenEnabled()
    {
        var instance = CreateInstance(allowReassignment: true);
        var task = Assert.Single(instance.Tasks);

        instance.AssignTask(task.Id, "user-1", StartedAt.AddHours(2));
        instance.AssignTask(task.Id, "user-2", StartedAt.AddHours(3));

        Assert.Equal(WorkflowTaskStatus.Assigned, task.Status);
        Assert.Equal("user-2", task.AssignedToUserId);
        Assert.Equal(StartedAt.AddHours(3), task.AssignedAt);
    }

    [Fact]
    public void StartTask_ShouldSetInProgressStatus()
    {
        var instance = CreateInstance();
        var task = Assert.Single(instance.Tasks);
        var startedAt = StartedAt.AddHours(3);

        instance.AssignTask(task.Id, "user-1", StartedAt.AddHours(2));
        instance.StartTask(task.Id, "user-1", startedAt);

        Assert.Equal(WorkflowTaskStatus.InProgress, task.Status);
        Assert.Equal(startedAt, task.StartedAt);
    }

    [Fact]
    public void StartTask_ShouldThrow_WhenUserIsNotAssigned()
    {
        var instance = CreateInstance();
        var task = Assert.Single(instance.Tasks);

        instance.AssignTask(task.Id, "user-1", StartedAt.AddHours(2));

        Assert.Throws<WorkflowDomainException>(() =>
            instance.StartTask(task.Id, "user-2", StartedAt.AddHours(3)));
    }

    [Fact]
    public void CompleteTask_ShouldSetCompletionInformation()
    {
        var instance = CreateInstance();
        var task = Assert.Single(instance.Tasks);
        var completedAt = StartedAt.AddHours(4);

        instance.AssignTask(task.Id, "user-1", StartedAt.AddHours(2));
        instance.StartTask(task.Id, "user-1", StartedAt.AddHours(3));

        instance.CompleteTask(
            task.Id,
            "user-1",
            "Task completed successfully",
            completedAt);

        Assert.Equal(WorkflowTaskStatus.Completed, task.Status);
        Assert.Equal("user-1", task.CompletedByUserId);
        Assert.Equal("Task completed successfully", task.CompletionComments);
        Assert.Equal(completedAt, task.CompletedAt);
        Assert.Equal(WorkflowInstanceStatus.Completed, instance.Status);
    }

    [Fact]
    public void CompleteTask_ShouldNormalizeEmptyCommentsToNull()
    {
        var instance = CreateInstance();
        var task = Assert.Single(instance.Tasks);

        instance.AssignTask(task.Id, "user-1", StartedAt.AddHours(2));

        instance.CompleteTask(
            task.Id,
            "user-1",
            " ",
            StartedAt.AddHours(3));

        Assert.Null(task.CompletionComments);
    }

    [Fact]
    public void CompleteTask_ShouldThrow_WhenUserIsNotAssigned()
    {
        var instance = CreateInstance();
        var task = Assert.Single(instance.Tasks);

        instance.AssignTask(task.Id, "user-1", StartedAt.AddHours(2));

        Assert.Throws<WorkflowDomainException>(() =>
            instance.CompleteTask(
                task.Id,
                "user-2",
                null,
                StartedAt.AddHours(3)));
    }

    [Fact]
    public void RejectTask_ShouldSetRejectionInformation()
    {
        var instance = CreateInstance();
        var task = Assert.Single(instance.Tasks);
        var rejectedAt = StartedAt.AddHours(3);

        instance.AssignTask(task.Id, "user-1", StartedAt.AddHours(2));

        instance.RejectTask(
            task.Id,
            "user-1",
            "Insufficient information",
            rejectedAt);

        Assert.Equal(WorkflowTaskStatus.Rejected, task.Status);
        Assert.Equal("Insufficient information", task.RejectionReason);
        Assert.Equal("user-1", task.CompletedByUserId);
        Assert.Equal(rejectedAt, task.CompletedAt);
        Assert.Equal(WorkflowInstanceStatus.Rejected, instance.Status);
    }

    [Fact]
    public void RejectTask_ShouldThrow_WhenReasonIsEmpty()
    {
        var instance = CreateInstance();
        var task = Assert.Single(instance.Tasks);

        instance.AssignTask(task.Id, "user-1", StartedAt.AddHours(2));

        Assert.Throws<WorkflowDomainException>(() =>
            instance.RejectTask(
                task.Id,
                "user-1",
                " ",
                StartedAt.AddHours(3)));
    }

    [Fact]
    public void RejectTask_ShouldThrow_WhenUserIsNotAssigned()
    {
        var instance = CreateInstance();
        var task = Assert.Single(instance.Tasks);

        instance.AssignTask(task.Id, "user-1", StartedAt.AddHours(2));

        Assert.Throws<WorkflowDomainException>(() =>
            instance.RejectTask(
                task.Id,
                "user-2",
                "Rejected",
                StartedAt.AddHours(3)));
    }

    [Fact]
    public void SkipTask_ShouldSkipOptionalTask()
    {
        var instance = CreateInstance(isRequired: false);
        var tasks = instance.Tasks.OrderBy(x => x.Sequence).ToArray();

        var optionalTask = tasks[0];
        var requiredTask = tasks[1];

        instance.SkipTask(optionalTask.Id, StartedAt.AddHours(2));

        Assert.Equal(WorkflowTaskStatus.Skipped, optionalTask.Status);
        Assert.Equal(StartedAt.AddHours(2), optionalTask.CompletedAt);
        Assert.Equal(WorkflowInstanceStatus.InProgress, instance.Status);

        instance.AssignTask(
            requiredTask.Id,
            "user-1",
            StartedAt.AddHours(3));

        instance.CompleteTask(
            requiredTask.Id,
            "user-1",
            null,
            StartedAt.AddHours(4));

        Assert.Equal(WorkflowInstanceStatus.Completed, instance.Status);
    }

    [Fact]
    public void SkipTask_ShouldThrow_WhenTaskIsRequired()
    {
        var instance = CreateInstance(isRequired: true);
        var task = Assert.Single(instance.Tasks);

        Assert.Throws<WorkflowDomainException>(() =>
            instance.SkipTask(task.Id, StartedAt.AddHours(2)));
    }

    [Fact]
    public void Cancel_ShouldCancelPendingTask()
    {
        var instance = CreateInstance();
        var task = Assert.Single(instance.Tasks);
        var cancelledAt = StartedAt.AddHours(2);

        instance.Cancel("admin-1", "Cancelled", cancelledAt);

        Assert.Equal(WorkflowTaskStatus.Cancelled, task.Status);
        Assert.Equal(cancelledAt, task.CompletedAt);
    }

    [Fact]
    public void Cancel_ShouldPreserveCompletedTask()
    {
        var instance = CreateInstance();
        var task = Assert.Single(instance.Tasks);

        instance.AssignTask(task.Id, "user-1", StartedAt.AddHours(2));

        instance.CompleteTask(
            task.Id,
            "user-1",
            null,
            StartedAt.AddHours(3));

        var completedAt = task.CompletedAt;

        Assert.Throws<WorkflowDomainException>(() =>
            instance.Cancel("admin-1", null, StartedAt.AddHours(4)));

        Assert.Equal(WorkflowTaskStatus.Completed, task.Status);
        Assert.Equal(completedAt, task.CompletedAt);
    }
}
