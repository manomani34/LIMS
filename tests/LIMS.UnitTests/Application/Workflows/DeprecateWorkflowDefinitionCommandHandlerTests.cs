using LIMS.Application.Workflows.Commands;
using LIMS.Application.Workflows.Handlers;
using LIMS.Domain.Workflows;
using LIMS.Domain.Workflows.Enums;
using LIMS.Domain.Workflows.Exceptions;
using Xunit;

namespace LIMS.UnitTests.Application.Workflows;

public sealed class DeprecateWorkflowDefinitionCommandHandlerTests
{
    private static readonly DateTime CreatedAt =
        new(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);

    private static readonly DateTime ActivatedAt =
        new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    private static readonly DateTime DeprecatedAt =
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
        return WorkflowDefinition.Create(
            "SAMPLE-APPROVAL",
            "Sample Approval",
            "Workflow description",
            "admin-1",
            1,
            CreatedAt);
    }

    private static WorkflowDefinition CreateActiveDefinition()
    {
        var definition = CreateDefinition();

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

        definition.Activate(ActivatedAt);

        return definition;
    }

    private static DeprecateWorkflowDefinitionCommand CreateCommand(
        Guid definitionId)
    {
        return new DeprecateWorkflowDefinitionCommand(definitionId);
    }

    private static DeprecateWorkflowDefinitionCommandHandler CreateHandler(
        FakeWorkflowDefinitionRepository repository,
        FakeCurrentUser? user = null,
        FakeUnitOfWork? unitOfWork = null,
        FakeDateTimeProvider? dateTimeProvider = null)
    {
        return new DeprecateWorkflowDefinitionCommandHandler(
            repository,
            user ?? CreateAuthorizedUser(),
            unitOfWork ?? new FakeUnitOfWork(),
            dateTimeProvider ?? new FakeDateTimeProvider
            {
                UtcNow = new DateTimeOffset(DeprecatedAt)
            });
    }

    [Fact]
    public async Task HandleAsync_ShouldDeprecateDefinition_WhenDefinitionIsActive()
    {
        var definition = CreateActiveDefinition();

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var unitOfWork = new FakeUnitOfWork();

        var handler = CreateHandler(
            repository,
            unitOfWork: unitOfWork);

        var result = await handler.HandleAsync(
            CreateCommand(definition.Id));

        Assert.True(result);
        Assert.Equal(WorkflowDefinitionStatus.Deprecated, definition.Status);
        Assert.Equal(DeprecatedAt, definition.DeprecatedAt);
        Assert.Equal(DeprecatedAt, definition.UpdatedAt);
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
    public async Task HandleAsync_ShouldThrow_WhenDefinitionIsDraft()
    {
        var definition = CreateDefinition();

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var unitOfWork = new FakeUnitOfWork();

        var handler = CreateHandler(
            repository,
            unitOfWork: unitOfWork);

        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(CreateCommand(definition.Id)));

        Assert.Equal(WorkflowDefinitionStatus.Draft, definition.Status);
        Assert.Null(definition.DeprecatedAt);
        Assert.Equal(0, repository.UpdateCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrow_WhenDefinitionIsAlreadyDeprecated()
    {
        var definition = CreateActiveDefinition();
        definition.Deprecate(DeprecatedAt.AddDays(-1));

        var originalDeprecatedAt = definition.DeprecatedAt;

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var unitOfWork = new FakeUnitOfWork();

        var handler = CreateHandler(
            repository,
            unitOfWork: unitOfWork);

        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(CreateCommand(definition.Id)));

        Assert.Equal(
            WorkflowDefinitionStatus.Deprecated,
            definition.Status);

        Assert.Equal(originalDeprecatedAt, definition.DeprecatedAt);
        Assert.Equal(0, repository.UpdateCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrow_WhenUserIsNotAuthenticated()
    {
        var definition = CreateActiveDefinition();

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
        var definition = CreateActiveDefinition();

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
        var definition = CreateActiveDefinition();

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
        var definition = CreateActiveDefinition();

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
