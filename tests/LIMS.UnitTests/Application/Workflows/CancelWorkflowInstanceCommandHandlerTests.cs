using LIMS.Application.Abstractions.Time;
using LIMS.Application.Workflows.Abstractions;
using LIMS.Application.Workflows.Commands;
using LIMS.Application.Workflows.Handlers;
using LIMS.Domain.Workflows;
using LIMS.Domain.Workflows.Enums;
using LIMS.Domain.Workflows.Exceptions;
using Xunit;

namespace LIMS.UnitTests.Application.Workflows;

public sealed class CancelWorkflowInstanceCommandHandlerTests
{
    private static readonly DateTimeOffset FixedUtc =
        new(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task HandleAsync_ShouldCancelInstanceAndSaveChanges_WhenUserIsAuthorized()
    {
        var instance = CreateInProgressInstance();
        var repository = new FakeWorkflowInstanceRepository();
        repository.Seed(instance);

        var unitOfWork = new FakeUnitOfWork();
        var dateTimeProvider = new FakeDateTimeProvider
        {
            UtcNow = FixedUtc
        };

        var handler = CreateHandler(
            repository,
            unitOfWork,
            dateTimeProvider);

        var result = await handler.HandleAsync(
            new CancelWorkflowInstanceCommand(
                instance.Id,
                "  Cancelled for testing  "));

        Assert.True(result);
        Assert.Equal(WorkflowInstanceStatus.Cancelled, instance.Status);
        Assert.Equal("Cancelled for testing", instance.CancellationReason);
        Assert.Equal(FixedUtc.UtcDateTime, instance.CancelledAt);
        Assert.Equal(1, repository.GetWithDetailsCallCount);
        Assert.Equal(instance.Id, repository.LastQueriedId);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldCancelInstanceWithoutReason_WhenReasonIsNull()
    {
        var instance = CreateInProgressInstance();
        var repository = new FakeWorkflowInstanceRepository();
        repository.Seed(instance);

        var unitOfWork = new FakeUnitOfWork();
        var handler = CreateHandler(repository, unitOfWork);

        var result = await handler.HandleAsync(
            new CancelWorkflowInstanceCommand(instance.Id, null));

        Assert.True(result);
        Assert.Equal(WorkflowInstanceStatus.Cancelled, instance.Status);
        Assert.Null(instance.CancellationReason);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldNormalizeBlankReasonToNull()
    {
        var instance = CreateInProgressInstance();
        var repository = new FakeWorkflowInstanceRepository();
        repository.Seed(instance);

        var unitOfWork = new FakeUnitOfWork();
        var handler = CreateHandler(repository, unitOfWork);

        await handler.HandleAsync(
            new CancelWorkflowInstanceCommand(instance.Id, "   "));

        Assert.Null(instance.CancellationReason);
        Assert.Equal(WorkflowInstanceStatus.Cancelled, instance.Status);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowUnauthorizedAccessException_WhenUserIsNotAuthenticated()
    {
        var user = CreateAuthorizedUser();
        user.IsAuthenticated = false;

        var handler = CreateHandler(currentUser: user);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(
                new CancelWorkflowInstanceCommand(Guid.NewGuid(), null)));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowUnauthorizedAccessException_WhenUserIdIsEmpty()
    {
        var user = CreateAuthorizedUser();
        user.UserId = " ";

        var handler = CreateHandler(currentUser: user);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(
                new CancelWorkflowInstanceCommand(Guid.NewGuid(), null)));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowUnauthorizedAccessException_WhenUserIsNotAdmin()
    {
        var user = CreateAuthorizedUser();
        user.Roles = ["Researcher"];

        var handler = CreateHandler(currentUser: user);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(
                new CancelWorkflowInstanceCommand(Guid.NewGuid(), null)));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowUnauthorizedAccessException_WhenManagePermissionIsMissing()
    {
        var user = CreateAuthorizedUser();
        user.Permissions = [];

        var handler = CreateHandler(currentUser: user);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(
                new CancelWorkflowInstanceCommand(Guid.NewGuid(), null)));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowArgumentException_WhenInstanceIdIsEmpty()
    {
        var repository = new FakeWorkflowInstanceRepository();
        var unitOfWork = new FakeUnitOfWork();

        var handler = CreateHandler(repository, unitOfWork);

        await Assert.ThrowsAsync<ArgumentException>(
            () => handler.HandleAsync(
                new CancelWorkflowInstanceCommand(Guid.Empty, null)));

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
            () => handler.HandleAsync(
                new CancelWorkflowInstanceCommand(Guid.NewGuid(), null)));

        Assert.Equal(1, repository.GetWithDetailsCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Theory]
    [InlineData(WorkflowInstanceStatus.Completed)]
    [InlineData(WorkflowInstanceStatus.Rejected)]
    [InlineData(WorkflowInstanceStatus.Cancelled)]
    public async Task HandleAsync_ShouldThrowWorkflowDomainException_WhenInstanceIsTerminal(
        WorkflowInstanceStatus status)
    {
        var instance = CreateInstanceWithStatus(status);
        var repository = new FakeWorkflowInstanceRepository();
        repository.Seed(instance);

        var unitOfWork = new FakeUnitOfWork();
        var handler = CreateHandler(repository, unitOfWork);

        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(
                new CancelWorkflowInstanceCommand(instance.Id, "Test")));

        Assert.Equal(status, instance.Status);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldCancelSuspendedInstance()
    {
        var instance = CreateInProgressInstance();
        instance.Suspend();

        var repository = new FakeWorkflowInstanceRepository();
        repository.Seed(instance);

        var unitOfWork = new FakeUnitOfWork();
        var handler = CreateHandler(repository, unitOfWork);

        var result = await handler.HandleAsync(
            new CancelWorkflowInstanceCommand(instance.Id, "Cancel suspended"));

        Assert.True(result);
        Assert.Equal(WorkflowInstanceStatus.Cancelled, instance.Status);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowWorkflowDomainException_WhenReasonExceedsMaximumLength()
    {
        var instance = CreateInProgressInstance();
        var repository = new FakeWorkflowInstanceRepository();
        repository.Seed(instance);

        var unitOfWork = new FakeUnitOfWork();
        var handler = CreateHandler(repository, unitOfWork);

        var reason = new string('x', 2001);

        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(
                new CancelWorkflowInstanceCommand(instance.Id, reason)));

        Assert.Equal(WorkflowInstanceStatus.InProgress, instance.Status);
        Assert.Null(instance.CancelledAt);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldPassCancellationTokenToRepositoryAndUnitOfWork()
    {
        var instance = CreateInProgressInstance();
        var repository = new FakeWorkflowInstanceRepository();
        repository.Seed(instance);

        var unitOfWork = new FakeUnitOfWork();
        var handler = CreateHandler(repository, unitOfWork);

        using var cancellationSource = new CancellationTokenSource();
        var token = cancellationSource.Token;

        await handler.HandleAsync(
            new CancelWorkflowInstanceCommand(instance.Id, null),
            token);

        Assert.Equal(token, repository.LastCancellationToken);
        Assert.Equal(token, unitOfWork.LastCancellationToken);
    }

    private static CancelWorkflowInstanceCommandHandler CreateHandler(
        FakeWorkflowInstanceRepository? repository = null,
        FakeUnitOfWork? unitOfWork = null,
        FakeDateTimeProvider? dateTimeProvider = null,
        FakeCurrentUser? currentUser = null)
    {
        return new CancelWorkflowInstanceCommandHandler(
            repository ?? new FakeWorkflowInstanceRepository(),
            currentUser ?? CreateAuthorizedUser(),
            unitOfWork ?? new FakeUnitOfWork(),
            dateTimeProvider ?? new FakeDateTimeProvider
            {
                UtcNow = FixedUtc
            });
    }

    private static FakeCurrentUser CreateAuthorizedUser()
    {
        return new FakeCurrentUser
        {
            UserId = "admin-001",
            IsAuthenticated = true,
            Roles = ["Admin"],
            Permissions = ["Laboratory.Workflows.Manage"]
        };
    }

    private static WorkflowInstance CreateInProgressInstance()
    {
        return WorkflowInstance.Start(
            CreateActiveDefinition(),
            "Sample",
            Guid.NewGuid(),
            "user-001",
            FixedUtc.UtcDateTime);
    }

    private static WorkflowInstance CreateInstanceWithStatus(
        WorkflowInstanceStatus status)
    {
        var instance = CreateInProgressInstance();
        var taskId = instance.Tasks.Single().Id;

        switch (status)
        {
            case WorkflowInstanceStatus.Cancelled:
                instance.Cancel("admin-001", "Already cancelled", FixedUtc.UtcDateTime);
                break;

            case WorkflowInstanceStatus.Completed:
                instance.AssignTask(taskId, "user-001", FixedUtc.UtcDateTime);
                instance.CompleteTask(
                    taskId,
                    "user-001",
                    null,
                    FixedUtc.UtcDateTime.AddMinutes(1));
                break;

            case WorkflowInstanceStatus.Rejected:
                instance.AssignTask(taskId, "user-001", FixedUtc.UtcDateTime);
                instance.RejectTask(
                    taskId,
                    "user-001",
                    "Already rejected",
                    FixedUtc.UtcDateTime.AddMinutes(1));
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(status));
        }

        return instance;
    }

    private static WorkflowDefinition CreateActiveDefinition()
    {
        var definition = WorkflowDefinition.Create(
            "CANCEL_TEST",
            "Cancel Test Workflow",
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

        return definition;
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
