using LIMS.Application.Workflows.Commands;
using LIMS.Application.Workflows.Handlers;
using LIMS.Domain.Workflows;
using LIMS.Domain.Workflows.Enums;
using LIMS.Domain.Workflows.Exceptions;
using Xunit;

namespace LIMS.UnitTests.Application.Workflows;

public sealed class ActivateWorkflowDefinitionCommandHandlerTests
{
    private static readonly DateTime CreatedAt =
        new(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);

    private static readonly DateTime ActivatedAt =
        new(2026, 2, 1, 12, 0, 0, DateTimeKind.Utc);

    private static FakeCurrentUser CreateAuthorizedUser()
    {
        return new FakeCurrentUser
        {
            IsAuthenticated = true,
            UserId = "admin-1",
            UserName = "Admin",
            Roles = ["Admin"],
            Permissions = ["Laboratory.Workflows.Manage"]
        };
    }

    private static WorkflowDefinition CreateDefinition()
    {
        var definition = WorkflowDefinition.Create(
            "SAMPLE-APPROVAL",
            "Sample Approval",
            "Workflow description",
            "admin-1",
            1,
            CreatedAt);

        definition.AddStep(
            1,
            "INITIAL-REVIEW",
            "Initial Review",
            "Initial review description",
            WorkflowStepType.Review,
            true,
            false,
            24,
            "Reviewer",
            CreatedAt);

        return definition;
    }

    private static ActivateWorkflowDefinitionCommand CreateCommand(Guid definitionId)
    {
        return new ActivateWorkflowDefinitionCommand(definitionId);
    }

    private static ActivateWorkflowDefinitionCommandHandler CreateHandler(
        FakeWorkflowDefinitionRepository repository,
        FakeCurrentUser? user = null,
        FakeUnitOfWork? unitOfWork = null,
        FakeDateTimeProvider? dateTimeProvider = null)
    {
        return new ActivateWorkflowDefinitionCommandHandler(
            repository,
            user ?? CreateAuthorizedUser(),
            unitOfWork ?? new FakeUnitOfWork(),
            dateTimeProvider ?? new FakeDateTimeProvider
            {
                UtcNow = new DateTimeOffset(ActivatedAt)
            });
    }

    [Fact]
    public async Task HandleAsync_ShouldActivateDefinition_WhenDefinitionIsValid()
    {
        var definition = CreateDefinition();

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var unitOfWork = new FakeUnitOfWork();

        var handler = CreateHandler(
            repository,
            unitOfWork: unitOfWork);

        var result = await handler.HandleAsync(
            CreateCommand(definition.Id));

        Assert.True(result);
        Assert.Equal(WorkflowDefinitionStatus.Active, definition.Status);
        Assert.Equal(ActivatedAt, definition.ActivatedAt);
        Assert.Equal(ActivatedAt, definition.UpdatedAt);
        Assert.Equal(1, repository.UpdateCallCount);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldReturnFalse_WhenDefinitionDoesNotExist()
    {
        var repository = new FakeWorkflowDefinitionRepository();
        var unitOfWork = new FakeUnitOfWork();

        var handler = CreateHandler(
            repository,
            unitOfWork: unitOfWork);

        var result = await handler.HandleAsync(
            CreateCommand(Guid.NewGuid()));

        Assert.False(result);
        Assert.Equal(0, repository.UpdateCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrow_WhenDefinitionHasNoSteps()
    {
        var definition = WorkflowDefinition.Create(
            "EMPTY-WORKFLOW",
            "Empty Workflow",
            null,
            "admin-1",
            1,
            CreatedAt);

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var unitOfWork = new FakeUnitOfWork();

        var handler = CreateHandler(
            repository,
            unitOfWork: unitOfWork);

        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(CreateCommand(definition.Id)));

        Assert.Equal(WorkflowDefinitionStatus.Draft, definition.Status);
        Assert.Equal(0, repository.UpdateCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrow_WhenDefinitionHasNoRequiredSteps()
    {
        var definition = WorkflowDefinition.Create(
            "OPTIONAL-WORKFLOW",
            "Optional Workflow",
            null,
            "admin-1",
            1,
            CreatedAt);

        definition.AddStep(
            1,
            "OPTIONAL-REVIEW",
            "Optional Review",
            null,
            WorkflowStepType.Review,
            false,
            false,
            null,
            null,
            CreatedAt);

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var unitOfWork = new FakeUnitOfWork();

        var handler = CreateHandler(
            repository,
            unitOfWork: unitOfWork);

        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(CreateCommand(definition.Id)));

        Assert.Equal(WorkflowDefinitionStatus.Draft, definition.Status);
        Assert.Null(definition.ActivatedAt);
        Assert.Equal(0, repository.UpdateCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrow_WhenDefinitionIsAlreadyActive()
    {
        var definition = CreateDefinition();
        definition.Activate(CreatedAt.AddDays(1));

        var originalActivatedAt = definition.ActivatedAt;

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var unitOfWork = new FakeUnitOfWork();

        var handler = CreateHandler(
            repository,
            unitOfWork: unitOfWork);

        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(CreateCommand(definition.Id)));

        Assert.Equal(WorkflowDefinitionStatus.Active, definition.Status);
        Assert.Equal(originalActivatedAt, definition.ActivatedAt);
        Assert.Equal(0, repository.UpdateCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrow_WhenUserIsNotAuthenticated()
    {
        var definition = CreateDefinition();

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var user = CreateAuthorizedUser();
        user.IsAuthenticated = false;

        var handler = CreateHandler(repository, user);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(CreateCommand(definition.Id)));

        Assert.Equal(0, repository.UpdateCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrow_WhenUserIsNotAdmin()
    {
        var definition = CreateDefinition();

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var user = CreateAuthorizedUser();
        user.Roles = ["Researcher"];

        var handler = CreateHandler(repository, user);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(CreateCommand(definition.Id)));

        Assert.Equal(0, repository.UpdateCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrow_WhenUserDoesNotHavePermission()
    {
        var definition = CreateDefinition();

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var user = CreateAuthorizedUser();
        user.Permissions = [];

        var handler = CreateHandler(repository, user);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(CreateCommand(definition.Id)));

        Assert.Equal(0, repository.UpdateCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldPassCancellationTokenToDependencies()
    {
        var definition = CreateDefinition();

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var unitOfWork = new FakeUnitOfWork();

        var handler = CreateHandler(
            repository,
            unitOfWork: unitOfWork);

        using var cancellationSource = new CancellationTokenSource();
        var cancellationToken = cancellationSource.Token;

        var result = await handler.HandleAsync(
            CreateCommand(definition.Id),
            cancellationToken);

        Assert.True(result);
        Assert.Equal(cancellationToken, repository.LastCancellationToken);
        Assert.Equal(cancellationToken, unitOfWork.LastCancellationToken);
    }
}
