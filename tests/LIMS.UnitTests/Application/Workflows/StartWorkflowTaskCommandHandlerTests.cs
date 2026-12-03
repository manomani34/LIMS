using LIMS.Application.Workflows.Abstractions;
using LIMS.Application.Workflows.Commands;
using LIMS.Application.Workflows.Handlers;
using LIMS.Domain.Workflows;
using LIMS.Domain.Workflows.Enums;
using LIMS.Domain.Workflows.Exceptions;
using Xunit;

namespace LIMS.UnitTests.Application.Workflows;

public sealed class StartWorkflowTaskCommandHandlerTests
{
    private static readonly DateTimeOffset FixedUtc =
        new(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task HandleAsync_ShouldStartAssignedTaskAndSaveChanges_WhenUserIsAuthorized()
    {
        var instance = CreateInProgressInstance();
        var task = instance.Tasks.Single();

        instance.AssignTask(
            task.Id,
            "researcher-001",
            FixedUtc.UtcDateTime);

        var repository = new FakeWorkflowInstanceRepository();
        repository.Seed(instance);

        var unitOfWork = new FakeUnitOfWork();
        var handler = CreateHandler(repository, unitOfWork);

        var result = await handler.HandleAsync(
            new StartWorkflowTaskCommand(instance.Id, task.Id));

        Assert.True(result);
        Assert.Equal(WorkflowTaskStatus.InProgress, task.Status);
        Assert.Equal(FixedUtc.UtcDateTime, task.StartedAt);
        Assert.Equal("researcher-001", task.AssignedToUserId);
        Assert.Equal(1, repository.GetWithDetailsCallCount);
        Assert.Equal(instance.Id, repository.LastQueriedId);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldAcceptRoleWithDifferentLetterCase()
    {
        var instance = CreateInProgressInstance();
        var task = instance.Tasks.Single();

        instance.AssignTask(
            task.Id,
            "researcher-001",
            FixedUtc.UtcDateTime);

        var repository = new FakeWorkflowInstanceRepository();
        repository.Seed(instance);

        var user = CreateAuthenticatedUser();
        user.Roles = ["reviewer"];

        var unitOfWork = new FakeUnitOfWork();
        var handler = CreateHandler(
            repository,
            unitOfWork,
            currentUser: user);

        var result = await handler.HandleAsync(
            new StartWorkflowTaskCommand(instance.Id, task.Id));

        Assert.True(result);
        Assert.Equal(WorkflowTaskStatus.InProgress, task.Status);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowUnauthorizedAccessException_WhenUserIsNotAuthenticated()
    {
        var user = CreateAuthenticatedUser();
        user.IsAuthenticated = false;

        var handler = CreateHandler(currentUser: user);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(CreateCommand()));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowUnauthorizedAccessException_WhenUserIdIsEmpty()
    {
        var user = CreateAuthenticatedUser();
        user.UserId = " ";

        var handler = CreateHandler(currentUser: user);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(CreateCommand()));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowArgumentException_WhenInstanceIdIsEmpty()
    {
        var repository = new FakeWorkflowInstanceRepository();
        var unitOfWork = new FakeUnitOfWork();
        var handler = CreateHandler(repository, unitOfWork);

        await Assert.ThrowsAsync<ArgumentException>(
            () => handler.HandleAsync(
                new StartWorkflowTaskCommand(Guid.Empty, Guid.NewGuid())));

        Assert.Equal(0, repository.GetWithDetailsCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowArgumentException_WhenTaskIdIsEmpty()
    {
        var repository = new FakeWorkflowInstanceRepository();
        var unitOfWork = new FakeUnitOfWork();
        var handler = CreateHandler(repository, unitOfWork);

        await Assert.ThrowsAsync<ArgumentException>(
            () => handler.HandleAsync(
                new StartWorkflowTaskCommand(Guid.NewGuid(), Guid.Empty)));

        Assert.Equal(0, repository.GetWithDetailsCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowKeyNotFoundException_WhenInstanceDoesNotExist()
    {
        var repository = new FakeWorkflowInstanceRepository();
        var unitOfWork = new FakeUnitOfWork();
        var handler = CreateHandler(repository, unitOfWork);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => handler.HandleAsync(CreateCommand()));

        Assert.Equal(1, repository.GetWithDetailsCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowKeyNotFoundException_WhenTaskDoesNotExist()
    {
        var instance = CreateInProgressInstance();
        var repository = new FakeWorkflowInstanceRepository();
        repository.Seed(instance);

        var unitOfWork = new FakeUnitOfWork();
        var handler = CreateHandler(repository, unitOfWork);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => handler.HandleAsync(
                new StartWorkflowTaskCommand(
                    instance.Id,
                    Guid.NewGuid())));

        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowUnauthorizedAccessException_WhenUserDoesNotHaveRequiredRole()
    {
        var instance = CreateInProgressInstance();
        var task = instance.Tasks.Single();

        instance.AssignTask(
            task.Id,
            "researcher-001",
            FixedUtc.UtcDateTime);

        var repository = new FakeWorkflowInstanceRepository();
        repository.Seed(instance);

        var user = CreateAuthenticatedUser();
        user.Roles = ["Researcher"];

        var unitOfWork = new FakeUnitOfWork();
        var handler = CreateHandler(
            repository,
            unitOfWork,
            currentUser: user);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(
                new StartWorkflowTaskCommand(instance.Id, task.Id)));

        Assert.Equal(WorkflowTaskStatus.Assigned, task.Status);
        Assert.Null(task.StartedAt);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowWorkflowDomainException_WhenTaskIsNotAssigned()
    {
        var instance = CreateInProgressInstance();
        var task = instance.Tasks.Single();

        var repository = new FakeWorkflowInstanceRepository();
        repository.Seed(instance);

        var unitOfWork = new FakeUnitOfWork();
        var handler = CreateHandler(repository, unitOfWork);

        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(
                new StartWorkflowTaskCommand(instance.Id, task.Id)));

        Assert.Equal(WorkflowTaskStatus.Pending, task.Status);
        Assert.Null(task.StartedAt);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowWorkflowDomainException_WhenTaskIsAssignedToAnotherUser()
    {
        var instance = CreateInProgressInstance();
        var task = instance.Tasks.Single();

        instance.AssignTask(
            task.Id,
            "another-user",
            FixedUtc.UtcDateTime);

        var repository = new FakeWorkflowInstanceRepository();
        repository.Seed(instance);

        var unitOfWork = new FakeUnitOfWork();
        var handler = CreateHandler(repository, unitOfWork);

        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(
                new StartWorkflowTaskCommand(instance.Id, task.Id)));

        Assert.Equal(WorkflowTaskStatus.Assigned, task.Status);
        Assert.Null(task.StartedAt);
        Assert.Equal("another-user", task.AssignedToUserId);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowWorkflowDomainException_WhenTaskIsAlreadyStarted()
    {
        var instance = CreateInProgressInstance();
        var task = instance.Tasks.Single();

        instance.AssignTask(
            task.Id,
            "researcher-001",
            FixedUtc.UtcDateTime);

        instance.StartTask(
            task.Id,
            "researcher-001",
            FixedUtc.UtcDateTime.AddMinutes(1));

        var repository = new FakeWorkflowInstanceRepository();
        repository.Seed(instance);

        var unitOfWork = new FakeUnitOfWork();
        var handler = CreateHandler(repository, unitOfWork);

        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(
                new StartWorkflowTaskCommand(instance.Id, task.Id)));

        Assert.Equal(WorkflowTaskStatus.InProgress, task.Status);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowWorkflowDomainException_WhenInstanceIsSuspended()
    {
        var instance = CreateInProgressInstance();
        var task = instance.Tasks.Single();

        instance.AssignTask(
            task.Id,
            "researcher-001",
            FixedUtc.UtcDateTime);

        instance.Suspend();

        var repository = new FakeWorkflowInstanceRepository();
        repository.Seed(instance);

        var unitOfWork = new FakeUnitOfWork();
        var handler = CreateHandler(repository, unitOfWork);

        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(
                new StartWorkflowTaskCommand(instance.Id, task.Id)));

        Assert.Equal(WorkflowTaskStatus.Assigned, task.Status);
        Assert.Null(task.StartedAt);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldPassCancellationTokenToRepositoryAndUnitOfWork()
    {
        var instance = CreateInProgressInstance();
        var task = instance.Tasks.Single();

        instance.AssignTask(
            task.Id,
            "researcher-001",
            FixedUtc.UtcDateTime);

        var repository = new FakeWorkflowInstanceRepository();
        repository.Seed(instance);

        var unitOfWork = new FakeUnitOfWork();
        var handler = CreateHandler(repository, unitOfWork);

        using var cancellationSource = new CancellationTokenSource();
        var token = cancellationSource.Token;

        await handler.HandleAsync(
            new StartWorkflowTaskCommand(instance.Id, task.Id),
            token);

        Assert.Equal(token, repository.LastCancellationToken);
        Assert.Equal(token, unitOfWork.LastCancellationToken);
    }

    private static StartWorkflowTaskCommand CreateCommand()
    {
        return new StartWorkflowTaskCommand(
            Guid.NewGuid(),
            Guid.NewGuid());
    }

    private static StartWorkflowTaskCommandHandler CreateHandler(
        FakeWorkflowInstanceRepository? repository = null,
        FakeUnitOfWork? unitOfWork = null,
        FakeDateTimeProvider? dateTimeProvider = null,
        FakeCurrentUser? currentUser = null)
    {
        return new StartWorkflowTaskCommandHandler(
            repository ?? new FakeWorkflowInstanceRepository(),
            currentUser ?? CreateAuthenticatedUser(),
            unitOfWork ?? new FakeUnitOfWork(),
            dateTimeProvider ?? new FakeDateTimeProvider
            {
                UtcNow = FixedUtc
            });
    }

    private static FakeCurrentUser CreateAuthenticatedUser()
    {
        return new FakeCurrentUser
        {
            UserId = "researcher-001",
            IsAuthenticated = true,
            Roles = ["Reviewer"]
        };
    }

    private static WorkflowInstance CreateInProgressInstance()
    {
        var definition = WorkflowDefinition.Create(
            "START_TASK_TEST",
            "Start Task Test Workflow",
            null,
            "creator-001",
            1,
            FixedUtc.UtcDateTime);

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
            FixedUtc.UtcDateTime);

        definition.Activate(FixedUtc.UtcDateTime.AddMinutes(1));

        return WorkflowInstance.Start(
            definition,
            "Sample",
            Guid.NewGuid(),
            "user-001",
            FixedUtc.UtcDateTime);
    }

    private sealed class FakeWorkflowInstanceRepository
        : IWorkflowInstanceRepository
    {
        private readonly Dictionary<Guid, WorkflowInstance> _instances = [];

        public int GetWithDetailsCallCount { get; private set; }

        public Guid? LastQueriedId { get; private set; }

        public CancellationToken LastCancellationToken { get; private set; }

        public void Seed(WorkflowInstance instance)
        {
            _instances[instance.Id] = instance;
        }

        public Task<WorkflowInstance?> GetWithDetailsAsync(
            Guid workflowInstanceId,
            CancellationToken cancellationToken = default)
        {
            GetWithDetailsCallCount++;
            LastQueriedId = workflowInstanceId;
            LastCancellationToken = cancellationToken;

            _instances.TryGetValue(workflowInstanceId, out var instance);

            return Task.FromResult(instance);
        }

        public Task<WorkflowInstance?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            _instances.TryGetValue(id, out var instance);
            return Task.FromResult(instance);
        }

        public Task<IReadOnlyCollection<WorkflowInstance>> GetByReferenceAsync(
            string referenceType,
            Guid referenceId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyCollection<WorkflowInstance>>(
                _instances.Values
                    .Where(x => x.ReferenceType == referenceType &&
                                x.ReferenceId == referenceId)
                    .ToArray());

        public Task<IReadOnlyCollection<WorkflowInstance>> GetByDefinitionIdAsync(
            Guid workflowDefinitionId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyCollection<WorkflowInstance>>(
                _instances.Values
                    .Where(x => x.WorkflowDefinitionId == workflowDefinitionId)
                    .ToArray());

        public Task<IReadOnlyCollection<WorkflowInstance>> GetByStatusAsync(
            WorkflowInstanceStatus status,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyCollection<WorkflowInstance>>(
                _instances.Values
                    .Where(x => x.Status == status)
                    .ToArray());

        public Task<IReadOnlyCollection<WorkflowInstance>> GetByStartedByUserIdAsync(
            string userId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyCollection<WorkflowInstance>>(
                _instances.Values
                    .Where(x => x.StartedByUserId == userId)
                    .ToArray());

        public Task AddAsync(
            WorkflowInstance entity,
            CancellationToken cancellationToken = default)
        {
            _instances.Add(entity.Id, entity);
            return Task.CompletedTask;
        }

        public void Update(WorkflowInstance entity)
        {
            _instances[entity.Id] = entity;
        }

        public void Remove(WorkflowInstance entity)
        {
            _instances.Remove(entity.Id);
        }
    }
}
