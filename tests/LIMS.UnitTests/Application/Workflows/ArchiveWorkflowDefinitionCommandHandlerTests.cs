using LIMS.Application.Workflows.Commands;
using LIMS.Application.Workflows.Handlers;
using LIMS.Domain.Workflows;
using LIMS.Domain.Workflows.Enums;
using LIMS.Domain.Workflows.Exceptions;
using Xunit;

namespace LIMS.UnitTests.Application.Workflows;

public sealed class ArchiveWorkflowDefinitionCommandHandlerTests
{
    private static readonly DateTime CreatedAt =
        new(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);

    private static readonly DateTime ActivatedAt =
        new(2026, 1, 2, 10, 0, 0, DateTimeKind.Utc);

    private static readonly DateTime DeprecatedAt =
        new(2026, 1, 3, 10, 0, 0, DateTimeKind.Utc);

    private static readonly DateTime ArchivedAt =
        new(2026, 1, 4, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task HandleAsync_WhenDefinitionIsDeprecated_ShouldArchiveSuccessfully()
    {
        // Arrange
        var definition = CreateDeprecatedDefinition();
        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var currentUser = CreateManager();
        var unitOfWork = new FakeUnitOfWork();
        var dateTimeProvider = new FakeDateTimeProvider
        {
            UtcNow = new DateTimeOffset(ArchivedAt)
        };

        var handler = new ArchiveWorkflowDefinitionCommandHandler(
            repository,
            currentUser,
            unitOfWork,
            dateTimeProvider);

        var command = new ArchiveWorkflowDefinitionCommand(definition.Id);

        // Act
        var result = await handler.HandleAsync(command);

        // Assert
        Assert.True(result);
        Assert.Equal(WorkflowDefinitionStatus.Archived, definition.Status);
        Assert.Equal(ArchivedAt, definition.ArchivedAt);
        Assert.Equal(ArchivedAt, definition.UpdatedAt);

        Assert.Equal(1, repository.UpdateCallCount);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_WhenDefinitionDoesNotExist_ShouldReturnFalse()
    {
        // Arrange
        var repository = new FakeWorkflowDefinitionRepository();

        var handler = new ArchiveWorkflowDefinitionCommandHandler(
            repository,
            CreateManager(),
            new FakeUnitOfWork(),
            new FakeDateTimeProvider
            {
                UtcNow = new DateTimeOffset(ArchivedAt)
            });

        var command = new ArchiveWorkflowDefinitionCommand(Guid.NewGuid());

        // Act
        var result = await handler.HandleAsync(command);

        // Assert
        Assert.False(result);
        Assert.Equal(0, repository.UpdateCallCount);
    }

    [Fact]
    public async Task HandleAsync_WhenDefinitionIsDraft_ShouldThrowWorkflowDomainException()
    {
        // Arrange
        var definition = CreateDraftDefinition();
        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var handler = new ArchiveWorkflowDefinitionCommandHandler(
            repository,
            CreateManager(),
            new FakeUnitOfWork(),
            new FakeDateTimeProvider
            {
                UtcNow = new DateTimeOffset(ArchivedAt)
            });

        var command = new ArchiveWorkflowDefinitionCommand(definition.Id);

        // Act & Assert
        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(command));
    }

    [Fact]
    public async Task HandleAsync_WhenDefinitionIsActive_ShouldThrowWorkflowDomainException()
    {
        // Arrange
        var definition = CreateActiveDefinition();
        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var handler = new ArchiveWorkflowDefinitionCommandHandler(
            repository,
            CreateManager(),
            new FakeUnitOfWork(),
            new FakeDateTimeProvider
            {
                UtcNow = new DateTimeOffset(ArchivedAt)
            });

        var command = new ArchiveWorkflowDefinitionCommand(definition.Id);

        // Act & Assert
        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(command));
    }

    [Fact]
    public async Task HandleAsync_WhenDefinitionIsAlreadyArchived_ShouldThrowWorkflowDomainException()
    {
        // Arrange
        var definition = CreateArchivedDefinition();
        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var handler = new ArchiveWorkflowDefinitionCommandHandler(
            repository,
            CreateManager(),
            new FakeUnitOfWork(),
            new FakeDateTimeProvider
            {
                UtcNow = new DateTimeOffset(ArchivedAt.AddDays(1))
            });

        var command = new ArchiveWorkflowDefinitionCommand(definition.Id);

        // Act & Assert
        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(command));
    }

    [Fact]
    public async Task HandleAsync_WhenUserIsNotAuthenticated_ShouldThrowUnauthorizedAccessException()
    {
        // Arrange
        var currentUser = CreateManager();
        currentUser.IsAuthenticated = false;

        var handler = new ArchiveWorkflowDefinitionCommandHandler(
            new FakeWorkflowDefinitionRepository(),
            currentUser,
            new FakeUnitOfWork(),
            new FakeDateTimeProvider());

        var command = new ArchiveWorkflowDefinitionCommand(Guid.NewGuid());

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(command));
    }

    [Fact]
    public async Task HandleAsync_WhenUserIsNotAdmin_ShouldThrowUnauthorizedAccessException()
    {
        // Arrange
        var currentUser = CreateManager();
        currentUser.Roles = new[] { "Researcher" };

        var handler = new ArchiveWorkflowDefinitionCommandHandler(
            new FakeWorkflowDefinitionRepository(),
            currentUser,
            new FakeUnitOfWork(),
            new FakeDateTimeProvider());

        var command = new ArchiveWorkflowDefinitionCommand(Guid.NewGuid());

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(command));
    }

    [Fact]
    public async Task HandleAsync_WhenUserDoesNotHaveRequiredPermission_ShouldThrowUnauthorizedAccessException()
    {
        // Arrange
        var currentUser = CreateManager();
        currentUser.Permissions = Array.Empty<string>();

        var handler = new ArchiveWorkflowDefinitionCommandHandler(
            new FakeWorkflowDefinitionRepository(),
            currentUser,
            new FakeUnitOfWork(),
            new FakeDateTimeProvider());

        var command = new ArchiveWorkflowDefinitionCommand(Guid.NewGuid());

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(command));
    }

    [Fact]
    public async Task HandleAsync_ShouldForwardCancellationTokenToDependencies()
    {
        // Arrange
        var definition = CreateDeprecatedDefinition();
        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var unitOfWork = new FakeUnitOfWork();

        var handler = new ArchiveWorkflowDefinitionCommandHandler(
            repository,
            CreateManager(),
            unitOfWork,
            new FakeDateTimeProvider
            {
                UtcNow = new DateTimeOffset(ArchivedAt)
            });

        using var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;

        var command = new ArchiveWorkflowDefinitionCommand(definition.Id);

        // Act
        var result = await handler.HandleAsync(command, cancellationToken);

        // Assert
        Assert.True(result);
        Assert.Equal(cancellationToken, repository.LastCancellationToken);
        Assert.Equal(cancellationToken, unitOfWork.LastCancellationToken);
    }

    private static FakeCurrentUser CreateManager()
    {
        return new FakeCurrentUser
        {
            IsAuthenticated = true,
            UserId = "admin-user",
            UserName = "Admin",
            Roles = new[] { "Admin" },
            Permissions = new[] { "Laboratory.Workflows.Manage" }
        };
    }

    private static WorkflowDefinition CreateDraftDefinition()
    {
        return WorkflowDefinition.Create(
            "TEST-WORKFLOW",
            "Test Workflow",
            "Workflow for unit testing",
            "admin-user",
            1,
            CreatedAt);
    }

    private static WorkflowDefinition CreateActiveDefinition()
    {
        var definition = CreateDraftDefinition();

        definition.AddStep(
            1,
            "REVIEW",
            "Review",
            null,
            WorkflowStepType.Review,
            true,
            false,
            null,
            null,
            CreatedAt);

        definition.Activate(ActivatedAt);

        return definition;
    }

    private static WorkflowDefinition CreateDeprecatedDefinition()
    {
        var definition = CreateActiveDefinition();
        definition.Deprecate(DeprecatedAt);

        return definition;
    }

    private static WorkflowDefinition CreateArchivedDefinition()
    {
        var definition = CreateDeprecatedDefinition();
        definition.Archive(ArchivedAt);

        return definition;
    }
}
