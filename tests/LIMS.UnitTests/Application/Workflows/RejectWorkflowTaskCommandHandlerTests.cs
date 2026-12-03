
using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Persistence;
using LIMS.Application.Abstractions.Time;
using LIMS.Application.Workflows.Abstractions;
using LIMS.Application.Workflows.Commands;
using LIMS.Application.Workflows.Handlers;
using LIMS.Domain.Workflows;
using LIMS.Domain.Workflows.Enums;
using LIMS.Domain.Workflows.Exceptions;
using Xunit;

namespace LIMS.UnitTests.Application.Workflows;

public sealed class RejectWorkflowTaskCommandHandlerTests
{
    private static readonly DateTime FixedUtc =
        new(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc);

    private const string UserId = "user-1";

    [Fact]
    public async Task HandleAsync_ShouldRejectAssignedTask()
    {
        var instance = CreateAssignedInstance();
        var task = instance.Tasks.Single();
        var handler = CreateHandler(instance);

        var result = await handler.HandleAsync(
            CreateCommand(instance.Id, task.Id, "  Incorrect data  "));

        Assert.True(result);
        Assert.Equal(WorkflowTaskStatus.Rejected, task.Status);
        Assert.Equal(UserId, task.CompletedByUserId);
        Assert.Equal("Incorrect data", task.RejectionReason);
        Assert.Equal(FixedUtc, task.CompletedAt);
    }

    [Fact]
    public async Task HandleAsync_ShouldRejectInProgressTask()
    {
        var instance = CreateInProgressTaskInstance();
        var task = instance.Tasks.Single();
        var handler = CreateHandler(instance);

        var result = await handler.HandleAsync(
            CreateCommand(instance.Id, task.Id, "Rejected"));

        Assert.True(result);
        Assert.Equal(WorkflowTaskStatus.Rejected, task.Status);
        Assert.Equal(UserId, task.CompletedByUserId);
        Assert.Equal("Rejected", task.RejectionReason);
    }

    [Fact]
    public async Task HandleAsync_ShouldTrimRejectionReason()
    {
        var instance = CreateAssignedInstance();
        var task = instance.Tasks.Single();
        var handler = CreateHandler(instance);

        await handler.HandleAsync(
            CreateCommand(instance.Id, task.Id, "  Needs correction  "));

        Assert.Equal("Needs correction", task.RejectionReason);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowUnauthorizedAccessException_WhenUserIsNotAuthenticated()
    {
        var instance = CreateAssignedInstance();
        var currentUser = CreateCurrentUser();
        currentUser.IsAuthenticated = false;
        var handler = CreateHandler(instance, currentUser);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(
                CreateCommand(instance.Id, instance.Tasks.Single().Id)));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowUnauthorizedAccessException_WhenUserIdIsEmpty()
    {
        var instance = CreateAssignedInstance();
        var currentUser = CreateCurrentUser();
        currentUser.UserId = " ";
        var handler = CreateHandler(instance, currentUser);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(
                CreateCommand(instance.Id, instance.Tasks.Single().Id)));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowArgumentException_WhenWorkflowInstanceIdIsEmpty()
    {
        var instance = CreateAssignedInstance();
        var handler = CreateHandler(instance);

        await Assert.ThrowsAsync<ArgumentException>(
            () => handler.HandleAsync(
                CreateCommand(Guid.Empty, instance.Tasks.Single().Id)));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowArgumentException_WhenTaskIdIsEmpty()
    {
        var instance = CreateAssignedInstance();
        var handler = CreateHandler(instance);

        await Assert.ThrowsAsync<ArgumentException>(
            () => handler.HandleAsync(
                CreateCommand(instance.Id, Guid.Empty)));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowArgumentException_WhenReasonIsNull()
    {
        var instance = CreateAssignedInstance();
        var handler = CreateHandler(instance);

        await Assert.ThrowsAsync<ArgumentException>(
            () => handler.HandleAsync(
                CreateCommand(instance.Id, instance.Tasks.Single().Id, null!)));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public async Task HandleAsync_ShouldThrowArgumentException_WhenReasonIsBlank(
        string reason)
    {
        var instance = CreateAssignedInstance();
        var handler = CreateHandler(instance);

        await Assert.ThrowsAsync<ArgumentException>(
            () => handler.HandleAsync(
                CreateCommand(instance.Id, instance.Tasks.Single().Id, reason)));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowKeyNotFoundException_WhenInstanceDoesNotExist()
    {
        var repository = new FakeWorkflowInstanceRepository();
        var handler = CreateHandlerWithRepository(repository);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => handler.HandleAsync(
                CreateCommand(Guid.NewGuid(), Guid.NewGuid())));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowKeyNotFoundException_WhenTaskDoesNotExist()
    {
        var instance = CreateAssignedInstance();
        var handler = CreateHandler(instance);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => handler.HandleAsync(
                CreateCommand(instance.Id, Guid.NewGuid())));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowUnauthorizedAccessException_WhenUserDoesNotHaveRequiredRole()
    {
        var instance = CreateAssignedInstance();
        var currentUser = CreateCurrentUser();
        currentUser.Roles = ["Researcher"];
        var handler = CreateHandler(instance, currentUser);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(
                CreateCommand(instance.Id, instance.Tasks.Single().Id)));
    }

    [Fact]
    public async Task HandleAsync_ShouldMatchRequiredRoleCaseInsensitively()
    {
        var instance = CreateAssignedInstance();
        var currentUser = CreateCurrentUser();
        currentUser.Roles = ["reviewer"];
        var handler = CreateHandler(instance, currentUser);

        var result = await handler.HandleAsync(
            CreateCommand(instance.Id, instance.Tasks.Single().Id));

        Assert.True(result);
        Assert.Equal(
            WorkflowTaskStatus.Rejected,
            instance.Tasks.Single().Status);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowWorkflowDomainException_WhenTaskIsNotAssigned()
    {
        var instance = CreateInProgressInstance();
        var handler = CreateHandler(instance);

        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(
                CreateCommand(instance.Id, instance.Tasks.Single().Id)));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowWorkflowDomainException_WhenTaskIsAssignedToAnotherUser()
    {
        var instance = CreateInProgressInstance();
        var task = instance.Tasks.Single();

        instance.AssignTask(task.Id, "another-user", FixedUtc);

        var handler = CreateHandler(instance);

        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(
                CreateCommand(instance.Id, task.Id)));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowWorkflowDomainException_WhenTaskIsAlreadyCompleted()
    {
        var instance = CreateAssignedInstance();
        var task = instance.Tasks.Single();

        instance.CompleteTask(task.Id, UserId, null, FixedUtc);

        var handler = CreateHandler(instance);

        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(
                CreateCommand(instance.Id, task.Id)));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowWorkflowDomainException_WhenReasonExceedsMaximumLength()
    {
        var instance = CreateAssignedInstance();
        var handler = CreateHandler(instance);

        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(
                CreateCommand(
                    instance.Id,
                    instance.Tasks.Single().Id,
                    new string('a', 2001))));
    }

    [Fact]
    public async Task HandleAsync_ShouldPassCancellationTokenToRepositoryAndUnitOfWork()
    {
        var instance = CreateAssignedInstance();
        var repository = new FakeWorkflowInstanceRepository(instance);
        var unitOfWork = new FakeUnitOfWork();

        var handler = CreateHandlerWithRepository(
            repository,
            unitOfWork: unitOfWork);

        using var cts = new CancellationTokenSource();
        var token = cts.Token;

        await handler.HandleAsync(
            CreateCommand(instance.Id, instance.Tasks.Single().Id),
            token);

        Assert.Equal(token, repository.LastCancellationToken);
        Assert.Equal(token, unitOfWork.LastCancellationToken);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldNotSaveChanges_WhenRejectionFails()
    {
        var instance = CreateInProgressInstance();
        var unitOfWork = new FakeUnitOfWork();
        var handler = CreateHandler(instance, unitOfWork: unitOfWork);

        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(
                CreateCommand(instance.Id, instance.Tasks.Single().Id)));

        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    private static RejectWorkflowTaskCommand CreateCommand(
        Guid instanceId,
        Guid taskId,
        string reason = "Invalid task")
    {
        return new RejectWorkflowTaskCommand(
            instanceId,
            taskId,
            reason);
    }

    private static WorkflowInstance CreateInProgressInstance()
    {
        var definition = WorkflowDefinition.Create(
            "TEST-WORKFLOW",
            "Test Workflow",
            null,
            "creator",
            1,
            FixedUtc);

        definition.AddStep(
            1,
            "REVIEW",
            "Review",
            null,
            WorkflowStepType.Review,
            true,
            false,
            null,
            "Reviewer",
            FixedUtc);

        definition.Activate(FixedUtc);

        return WorkflowInstance.Start(
            definition,
            "SampleRequest",
            Guid.NewGuid(),
            "starter",
            FixedUtc);
    }

    private static WorkflowInstance CreateAssignedInstance()
    {
        var instance = CreateInProgressInstance();
        var task = instance.Tasks.Single();

        instance.AssignTask(task.Id, UserId, FixedUtc);

        return instance;
    }

    private static WorkflowInstance CreateInProgressTaskInstance()
    {
        var instance = CreateAssignedInstance();
        var task = instance.Tasks.Single();

        instance.StartTask(task.Id, UserId, FixedUtc);

        return instance;
    }

    private static FakeCurrentUser CreateCurrentUser()
    {
        return new FakeCurrentUser
        {
            IsAuthenticated = true,
            UserId = UserId,
            UserName = "Test User",
            Email = "test@example.com",
            Roles = ["Reviewer"]
        };
    }

    private static RejectWorkflowTaskCommandHandler CreateHandler(
        WorkflowInstance? instance = null,
        FakeCurrentUser? currentUser = null,
        FakeUnitOfWork? unitOfWork = null)
    {
        return CreateHandlerWithRepository(
            new FakeWorkflowInstanceRepository(instance),
            currentUser,
            unitOfWork);
    }

    private static RejectWorkflowTaskCommandHandler CreateHandlerWithRepository(
        FakeWorkflowInstanceRepository repository,
        FakeCurrentUser? currentUser = null,
        FakeUnitOfWork? unitOfWork = null)
    {
        return new RejectWorkflowTaskCommandHandler(
            repository,
            currentUser ?? CreateCurrentUser(),
            unitOfWork ?? new FakeUnitOfWork(),
            new FakeDateTimeProvider
            {
                UtcNow = new DateTimeOffset(FixedUtc)
            });
    }

    private sealed class FakeWorkflowInstanceRepository
        : IWorkflowInstanceRepository
    {
        private readonly List<WorkflowInstance> _instances = [];

        public CancellationToken LastCancellationToken { get; private set; }

        public FakeWorkflowInstanceRepository(
            WorkflowInstance? instance = null)
        {
            if (instance is not null)
                _instances.Add(instance);
        }

        public Task<WorkflowInstance?> GetWithDetailsAsync(
            Guid workflowInstanceId,
            CancellationToken cancellationToken = default)
        {
            LastCancellationToken = cancellationToken;

            return Task.FromResult(
                _instances.FirstOrDefault(x => x.Id == workflowInstanceId));
        }

        public Task<IReadOnlyCollection<WorkflowInstance>> GetByReferenceAsync(
            string referenceType,
            Guid referenceId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyCollection<WorkflowInstance>>(
                _instances.Where(x =>
                    x.ReferenceType == referenceType &&
                    x.ReferenceId == referenceId).ToArray());
        }

        public Task<IReadOnlyCollection<WorkflowInstance>> GetByDefinitionIdAsync(
            Guid workflowDefinitionId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyCollection<WorkflowInstance>>(
                _instances.Where(x =>
                    x.WorkflowDefinitionId == workflowDefinitionId).ToArray());
        }

        public Task<IReadOnlyCollection<WorkflowInstance>> GetByStatusAsync(
            WorkflowInstanceStatus status,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyCollection<WorkflowInstance>>(
                _instances.Where(x => x.Status == status).ToArray());
        }

        public Task<IReadOnlyCollection<WorkflowInstance>> GetByStartedByUserIdAsync(
            string userId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyCollection<WorkflowInstance>>(
                _instances.Where(x => x.StartedByUserId == userId).ToArray());
        }

        public Task AddAsync(
            WorkflowInstance entity,
            CancellationToken cancellationToken = default)
        {
            _instances.Add(entity);
            return Task.CompletedTask;
        }

        public void Update(WorkflowInstance entity)
        {
        }

        public void Remove(WorkflowInstance entity)
        {
            _instances.Remove(entity);
        }

        public Task<WorkflowInstance?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                _instances.FirstOrDefault(x => x.Id == id));
        }
    }
}
