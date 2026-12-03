using LIMS.Application.Workflows.Abstractions;
using LIMS.Application.Workflows.Commands;
using LIMS.Application.Workflows.Handlers;
using LIMS.Domain.Workflows;
using LIMS.Domain.Workflows.Enums;
using LIMS.Domain.Workflows.Exceptions;
using Xunit;

namespace LIMS.UnitTests.Application.Workflows;

public sealed class ResumeWorkflowInstanceCommandHandlerTests
{
    private static readonly DateTime FixedUtc =
        new(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task HandleAsync_ShouldResumeInstanceAndSaveChanges_WhenUserIsAuthorized()
    {
        var instance = CreateSuspendedInstance();
        var repository = new FakeWorkflowInstanceRepository();
        repository.Seed(instance);

        var unitOfWork = new FakeUnitOfWork();
        var handler = CreateHandler(repository, unitOfWork);

        var result = await handler.HandleAsync(
            new ResumeWorkflowInstanceCommand(instance.Id));

        Assert.True(result);
        Assert.Equal(WorkflowInstanceStatus.InProgress, instance.Status);
        Assert.Equal(1, repository.GetWithDetailsCallCount);
        Assert.Equal(instance.Id, repository.LastQueriedId);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowUnauthorizedAccessException_WhenUserIsNotAuthenticated()
    {
        var user = CreateAuthorizedUser();
        user.IsAuthenticated = false;

        var handler = CreateHandler(currentUser: user);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(
                new ResumeWorkflowInstanceCommand(Guid.NewGuid())));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowUnauthorizedAccessException_WhenUserIdIsEmpty()
    {
        var user = CreateAuthorizedUser();
        user.UserId = " ";

        var handler = CreateHandler(currentUser: user);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(
                new ResumeWorkflowInstanceCommand(Guid.NewGuid())));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowUnauthorizedAccessException_WhenUserIsNotAdmin()
    {
        var user = CreateAuthorizedUser();
        user.Roles = ["Researcher"];

        var handler = CreateHandler(currentUser: user);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(
                new ResumeWorkflowInstanceCommand(Guid.NewGuid())));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowUnauthorizedAccessException_WhenManagePermissionIsMissing()
    {
        var user = CreateAuthorizedUser();
        user.Permissions = [];

        var handler = CreateHandler(currentUser: user);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(
                new ResumeWorkflowInstanceCommand(Guid.NewGuid())));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowArgumentException_WhenInstanceIdIsEmpty()
    {
        var repository = new FakeWorkflowInstanceRepository();
        var unitOfWork = new FakeUnitOfWork();
        var handler = CreateHandler(repository, unitOfWork);

        await Assert.ThrowsAsync<ArgumentException>(
            () => handler.HandleAsync(
                new ResumeWorkflowInstanceCommand(Guid.Empty)));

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
                new ResumeWorkflowInstanceCommand(Guid.NewGuid())));

        Assert.Equal(1, repository.GetWithDetailsCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Theory]
    [InlineData(WorkflowInstanceStatus.InProgress)]
    [InlineData(WorkflowInstanceStatus.Cancelled)]
    [InlineData(WorkflowInstanceStatus.Completed)]
    [InlineData(WorkflowInstanceStatus.Rejected)]
    public async Task HandleAsync_ShouldThrowWorkflowDomainException_WhenInstanceIsNotSuspended(
        WorkflowInstanceStatus status)
    {
        var instance = CreateInstanceWithStatus(status);
        var repository = new FakeWorkflowInstanceRepository();
        repository.Seed(instance);

        var unitOfWork = new FakeUnitOfWork();
        var handler = CreateHandler(repository, unitOfWork);

        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(
                new ResumeWorkflowInstanceCommand(instance.Id)));

        Assert.Equal(status, instance.Status);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldNotSaveChanges_WhenInstanceDoesNotExist()
    {
        var repository = new FakeWorkflowInstanceRepository();
        var unitOfWork = new FakeUnitOfWork();
        var handler = CreateHandler(repository, unitOfWork);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => handler.HandleAsync(
                new ResumeWorkflowInstanceCommand(Guid.NewGuid())));

        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldPassCancellationTokenToRepositoryAndUnitOfWork()
    {
        var instance = CreateSuspendedInstance();
        var repository = new FakeWorkflowInstanceRepository();
        repository.Seed(instance);

        var unitOfWork = new FakeUnitOfWork();
        var handler = CreateHandler(repository, unitOfWork);

        using var cancellationSource = new CancellationTokenSource();
        var token = cancellationSource.Token;

        await handler.HandleAsync(
            new ResumeWorkflowInstanceCommand(instance.Id),
            token);

        Assert.Equal(token, repository.LastCancellationToken);
        Assert.Equal(token, unitOfWork.LastCancellationToken);
    }

    private static ResumeWorkflowInstanceCommandHandler CreateHandler(
        FakeWorkflowInstanceRepository? repository = null,
        FakeUnitOfWork? unitOfWork = null,
        FakeCurrentUser? currentUser = null)
    {
        return new ResumeWorkflowInstanceCommandHandler(
            repository ?? new FakeWorkflowInstanceRepository(),
            currentUser ?? CreateAuthorizedUser(),
            unitOfWork ?? new FakeUnitOfWork());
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

    private static WorkflowInstance CreateSuspendedInstance()
    {
        var instance = CreateInProgressInstance();
        instance.Suspend();

        return instance;
    }

    private static WorkflowInstance CreateInProgressInstance()
    {
        return WorkflowInstance.Start(
            CreateActiveDefinition(),
            "Sample",
            Guid.NewGuid(),
            "user-001",
            FixedUtc);
    }

    private static WorkflowInstance CreateInstanceWithStatus(
        WorkflowInstanceStatus status)
    {
        var instance = CreateInProgressInstance();
        var taskId = instance.Tasks.Single().Id;

        switch (status)
        {
            case WorkflowInstanceStatus.InProgress:
                break;

            case WorkflowInstanceStatus.Cancelled:
                instance.Cancel("admin-001", "Test cancellation", FixedUtc);
                break;

            case WorkflowInstanceStatus.Completed:
                instance.AssignTask(taskId, "user-001", FixedUtc);
                instance.CompleteTask(
                    taskId,
                    "user-001",
                    null,
                    FixedUtc.AddMinutes(1));
                break;

            case WorkflowInstanceStatus.Rejected:
                instance.AssignTask(taskId, "user-001", FixedUtc);
                instance.RejectTask(
                    taskId,
                    "user-001",
                    "Test rejection",
                    FixedUtc.AddMinutes(1));
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(status));
        }

        return instance;
    }

    private static WorkflowDefinition CreateActiveDefinition()
    {
        var definition = WorkflowDefinition.Create(
            "RESUME_TEST",
            "Resume Test Workflow",
            null,
            "creator-001",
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

        definition.Activate(FixedUtc.AddMinutes(1));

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
