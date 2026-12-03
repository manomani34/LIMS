
using LIMS.Application.Workflows.Commands;
using LIMS.Application.Workflows.Handlers;
using LIMS.Domain.Workflows;
using LIMS.Domain.Workflows.Exceptions;
using Xunit;

namespace LIMS.UnitTests.Application.Workflows;

public sealed class UpdateWorkflowDefinitionCommandHandlerTests
{
    private static readonly DateTime FixedUtc =
        new(2026, 12, 3, 14, 30, 0, DateTimeKind.Utc);

    private static readonly DateTime UpdatedUtc =
        new(2026, 12, 3, 15, 30, 0, DateTimeKind.Utc);

    private static WorkflowDefinition CreateDefinition()
    {
        return WorkflowDefinition.Create(
            "SAMPLE_REVIEW",
            "Original Name",
            "Original Description",
            "admin-001",
            1,
            FixedUtc);
    }

    private static UpdateWorkflowDefinitionCommand CreateCommand(
        Guid? id = null,
        string name = "Updated Name",
        string? description = "Updated Description")
    {
        return new UpdateWorkflowDefinitionCommand(
            id ?? Guid.NewGuid(),
            name,
            description);
    }

    private static UpdateWorkflowDefinitionCommandHandler CreateHandler(
        FakeWorkflowDefinitionRepository repository,
        FakeCurrentUser? currentUser = null,
        FakeUnitOfWork? unitOfWork = null,
        FakeDateTimeProvider? clock = null)
    {
        return new UpdateWorkflowDefinitionCommandHandler(
            repository,
            currentUser ?? new FakeCurrentUser
            {
                UserId = "admin-001",
                IsAuthenticated = true,
                Roles = ["Admin"],
                Permissions = ["Laboratory.Workflows.Manage"]
            },
            unitOfWork ?? new FakeUnitOfWork(),
            clock ?? new FakeDateTimeProvider
            {
                UtcNow = new DateTimeOffset(UpdatedUtc)
            });
    }

    [Fact]
    public async Task Handle_ShouldUpdateDefinitionAndSaveChanges()
    {
        var definition = CreateDefinition();

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var unitOfWork = new FakeUnitOfWork();

        var handler = CreateHandler(
            repository,
            unitOfWork: unitOfWork);

        var command = CreateCommand(
            definition.Id,
            "Updated Name",
            "Updated Description");

        var result = await handler.HandleAsync(command);

        Assert.True(result);
        Assert.Equal("Updated Name", definition.Name);
        Assert.Equal("Updated Description", definition.Description);
        Assert.Equal(UpdatedUtc, definition.UpdatedAt);

        Assert.Equal(1, repository.UpdateCallCount);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_ShouldUpdateDescriptionToNull()
    {
        var definition = CreateDefinition();

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var handler = CreateHandler(repository);

        var result = await handler.HandleAsync(
            CreateCommand(
                definition.Id,
                description: null));

        Assert.True(result);
        Assert.Null(definition.Description);
        Assert.Equal(1, repository.UpdateCallCount);
    }

    [Fact]
    public async Task Handle_ShouldReturnFalseWhenDefinitionDoesNotExist()
    {
        var repository = new FakeWorkflowDefinitionRepository();
        var unitOfWork = new FakeUnitOfWork();

        var handler = CreateHandler(
            repository,
            unitOfWork: unitOfWork);

        var result = await handler.HandleAsync(CreateCommand());

        Assert.False(result);
        Assert.Equal(0, repository.UpdateCallCount);
        Assert.Equal(0, repository.AddCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_ShouldThrowWhenUserIsNotAuthenticated()
    {
        var definition = CreateDefinition();

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var unitOfWork = new FakeUnitOfWork();

        var currentUser = new FakeCurrentUser
        {
            UserId = "admin-001",
            IsAuthenticated = false,
            Roles = ["Admin"],
            Permissions = ["Laboratory.Workflows.Manage"]
        };

        var handler = CreateHandler(
            repository,
            currentUser,
            unitOfWork);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(
                CreateCommand(definition.Id)));

        Assert.Equal(0, repository.UpdateCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_ShouldThrowWhenUserIsNotAdmin()
    {
        var definition = CreateDefinition();

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var unitOfWork = new FakeUnitOfWork();

        var currentUser = new FakeCurrentUser
        {
            UserId = "researcher-001",
            IsAuthenticated = true,
            Roles = ["Researcher"],
            Permissions = ["Laboratory.Workflows.Manage"]
        };

        var handler = CreateHandler(
            repository,
            currentUser,
            unitOfWork);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(
                CreateCommand(definition.Id)));

        Assert.Equal(0, repository.UpdateCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_ShouldThrowWhenPermissionIsMissing()
    {
        var definition = CreateDefinition();

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var unitOfWork = new FakeUnitOfWork();

        var currentUser = new FakeCurrentUser
        {
            UserId = "admin-001",
            IsAuthenticated = true,
            Roles = ["Admin"],
            Permissions = []
        };

        var handler = CreateHandler(
            repository,
            currentUser,
            unitOfWork);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(
                CreateCommand(definition.Id)));

        Assert.Equal(0, repository.UpdateCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_ShouldThrowWhenNameIsInvalid(string name)
    {
        var definition = CreateDefinition();

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var unitOfWork = new FakeUnitOfWork();

        var handler = CreateHandler(
            repository,
            unitOfWork: unitOfWork);

        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(
                CreateCommand(
                    definition.Id,
                    name: name)));

        Assert.Equal("Original Name", definition.Name);
        Assert.Equal(0, repository.UpdateCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_ShouldPassCancellationTokenToRepositoryAndUnitOfWork()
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

        await handler.HandleAsync(
            CreateCommand(definition.Id),
            cancellationToken);

        Assert.Equal(cancellationToken, repository.LastCancellationToken);
        Assert.Equal(cancellationToken, unitOfWork.LastCancellationToken);
    }
}
