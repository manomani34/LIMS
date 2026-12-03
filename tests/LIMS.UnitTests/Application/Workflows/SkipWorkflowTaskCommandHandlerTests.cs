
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

public sealed class SkipWorkflowTaskCommandHandlerTests
{
    private static readonly DateTime FixedUtc =
        new(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc);

    private const string UserId = "admin-1";
    private const string ManagePermission = "Laboratory.Workflows.Manage";

    [Fact]
    public async Task HandleAsync_ShouldSkipOptionalPendingTask()
    {
        var instance = CreateInProgressInstance();
        var task = instance.Tasks.First(x => !x.IsRequired);
        var handler = CreateHandler(instance);

        var result = await handler.HandleAsync(
            CreateCommand(instance.Id, task.Id));

        Assert.True(result);
        Assert.Equal(WorkflowTaskStatus.Skipped, task.Status);
        Assert.Equal(FixedUtc, task.CompletedAt);
    }

    [Fact]
    public async Task HandleAsync_ShouldSkipOptionalAssignedTask()
    {
        var instance = CreateInProgressInstance();
        var task = instance.Tasks.First(x => !x.IsRequired);

        instance.AssignTask(task.Id, UserId, FixedUtc);

        var handler = CreateHandler(instance);

        var result = await handler.HandleAsync(
            CreateCommand(instance.Id, task.Id));

        Assert.True(result);
        Assert.Equal(WorkflowTaskStatus.Skipped, task.Status);
        Assert.Equal(FixedUtc, task.CompletedAt);
    }

    [Fact]
    public async Task HandleAsync_ShouldSkipOptionalInProgressTask()
    {
        var instance = CreateInProgressInstance();
        var task = instance.Tasks.First(x => !x.IsRequired);

        instance.AssignTask(task.Id, UserId, FixedUtc);
        instance.StartTask(task.Id, UserId, FixedUtc);

        var handler = CreateHandler(instance);

        var result = await handler.HandleAsync(
            CreateCommand(instance.Id, task.Id));

        Assert.True(result);
        Assert.Equal(WorkflowTaskStatus.Skipped, task.Status);
        Assert.Equal(FixedUtc, task.CompletedAt);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowUnauthorizedAccessException_WhenUserIsNotAuthenticated()
    {
        var instance = CreateInProgressInstance();
        var currentUser = CreateCurrentUser();
        currentUser.IsAuthenticated = false;
        var handler = CreateHandler(instance, currentUser);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(
                CreateCommand(
                    instance.Id,
                    instance.Tasks.First(x => !x.IsRequired).Id)));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowUnauthorizedAccessException_WhenUserIdIsEmpty()
    {
        var instance = CreateInProgressInstance();
        var currentUser = CreateCurrentUser();
        currentUser.UserId = " ";
        var handler = CreateHandler(instance, currentUser);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(
                CreateCommand(
                    instance.Id,
                    instance.Tasks.First(x => !x.IsRequired).Id)));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowUnauthorizedAccessException_WhenUserIsNotAdmin()
    {
        var instance = CreateInProgressInstance();
        var currentUser = CreateCurrentUser();
        currentUser.Roles = ["Researcher"];
        var handler = CreateHandler(instance, currentUser);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(
                CreateCommand(
                    instance.Id,
                    instance.Tasks.First(x => !x.IsRequired).Id)));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowUnauthorizedAccessException_WhenUserDoesNotHaveManagePermission()
    {
        var instance = CreateInProgressInstance();
        var currentUser = CreateCurrentUser();
        currentUser.Permissions = [];
        var handler = CreateHandler(instance, currentUser);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(
                CreateCommand(
                    instance.Id,
                    instance.Tasks.First(x => !x.IsRequired).Id)));
    }

    [Fact]
    public async Task HandleAsync_ShouldAcceptAdminRoleCaseInsensitively()
    {
        var instance = CreateInProgressInstance();
        var currentUser = CreateCurrentUser();
        currentUser.Roles = ["admin"];
        var handler = CreateHandler(instance, currentUser);

        var task = instance.Tasks.First(x => !x.IsRequired);

        var result = await handler.HandleAsync(
            CreateCommand(instance.Id, task.Id));

        Assert.True(result);
        Assert.Equal(WorkflowTaskStatus.Skipped, task.Status);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowArgumentException_WhenWorkflowInstanceIdIsEmpty()
    {
        var instance = CreateInProgressInstance();
        var handler = CreateHandler(instance);

        await Assert.ThrowsAsync<ArgumentException>(
            () => handler.HandleAsync(
                CreateCommand(
                    Guid.Empty,
                    instance.Tasks.First(x => !x.IsRequired).Id)));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowArgumentException_WhenTaskIdIsEmpty()
    {
        var instance = CreateInProgressInstance();
        var handler = CreateHandler(instance);

        await Assert.ThrowsAsync<ArgumentException>(
            () => handler.HandleAsync(
                CreateCommand(instance.Id, Guid.Empty)));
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
    public async Task HandleAsync_ShouldThrowWorkflowDomainException_WhenTaskDoesNotExist()
    {
        var instance = CreateInProgressInstance();
        var handler = CreateHandler(instance);

        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(
                CreateCommand(instance.Id, Guid.NewGuid())));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowWorkflowDomainException_WhenRequiredTaskIsSkipped()
    {
        var instance = CreateInProgressInstance();
        var task = instance.Tasks.Single(x => x.IsRequired);
        var handler = CreateHandler(instance);

        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(
                CreateCommand(instance.Id, task.Id)));

        Assert.Equal(WorkflowTaskStatus.Pending, task.Status);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowWorkflowDomainException_WhenTaskIsAlreadyCompleted()
    {
        var instance = CreateInProgressInstance();
        var task = instance.Tasks.First(x => !x.IsRequired);

        instance.AssignTask(task.Id, UserId, FixedUtc);
        instance.CompleteTask(task.Id, UserId, null, FixedUtc);

        var handler = CreateHandler(instance);

        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(
                CreateCommand(instance.Id, task.Id)));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowWorkflowDomainException_WhenWorkflowIsSuspended()
    {
        var instance = CreateInProgressInstance();
        var task = instance.Tasks.First(x => !x.IsRequired);

        instance.Suspend();

        var handler = CreateHandler(instance);

        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(
                CreateCommand(instance.Id, task.Id)));
    }

    [Fact]
    public async Task HandleAsync_ShouldPassCancellationTokenToRepositoryAndUnitOfWork()
    {
        var instance = CreateInProgressInstance();
        var task = instance.Tasks.First(x => !x.IsRequired);
        var repository = new FakeWorkflowInstanceRepository(instance);
        var unitOfWork = new FakeUnitOfWork();

        var handler = CreateHandlerWithRepository(
            repository,
            unitOfWork: unitOfWork);

        using var cts = new CancellationTokenSource();
        var token = cts.Token;

        await handler.HandleAsync(
            CreateCommand(instance.Id, task.Id),
            token);

        Assert.Equal(token, repository.LastCancellationToken);
        Assert.Equal(token, unitOfWork.LastCancellationToken);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldNotSaveChanges_WhenSkippingFails()
    {
        var instance = CreateInProgressInstance();
        var task = instance.Tasks.Single(x => x.IsRequired);
        var unitOfWork = new FakeUnitOfWork();
        var handler = CreateHandler(instance, unitOfWork: unitOfWork);

        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(
                CreateCommand(instance.Id, task.Id)));

        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    private static SkipWorkflowTaskCommand CreateCommand(
        Guid instanceId,
        Guid taskId)
    {
        return new SkipWorkflowTaskCommand(instanceId, taskId);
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
            "OPTIONAL",
            "Optional Task",
            null,
            WorkflowStepType.Task,
            false,
            false,
            null,
            null,
            FixedUtc);

        definition.AddStep(
            2,
            "REQUIRED",
            "Required Task",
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

    private static FakeCurrentUser CreateCurrentUser()
    {
        return new FakeCurrentUser
        {
            IsAuthenticated = true,
            UserId = UserId,
            UserName = "Test Admin",
            Email = "admin@example.com",
            Roles = ["Admin"],
            Permissions = [ManagePermission]
        };
    }

    private static SkipWorkflowTaskCommandHandler CreateHandler(
        WorkflowInstance? instance = null,
        FakeCurrentUser? currentUser = null,
        FakeUnitOfWork? unitOfWork = null)
    {
        return CreateHandlerWithRepository(
            new FakeWorkflowInstanceRepository(instance),
            currentUser,
            unitOfWork);
    }

    private static SkipWorkflowTaskCommandHandler CreateHandlerWithRepository(
        FakeWorkflowInstanceRepository repository,
        FakeCurrentUser? currentUser = null,
        FakeUnitOfWork? unitOfWork = null)
    {
        return new SkipWorkflowTaskCommandHandler(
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
