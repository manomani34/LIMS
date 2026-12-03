using LIMS.Application.Workflows.Commands;
using LIMS.Application.Workflows.Handlers;
using LIMS.Domain.Workflows;
using LIMS.Domain.Workflows.Enums;
using LIMS.Domain.Workflows.Exceptions;
using Xunit;

namespace LIMS.UnitTests.Application.Workflows;

public sealed class RemoveWorkflowStepCommandHandlerTests
{
    private static readonly DateTime CreatedAt =
        new(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);

    private static readonly DateTime UpdatedAt =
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
            "Original description",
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

        definition.AddStep(
            2,
            "FINAL-APPROVAL",
            "Final Approval",
            "Final approval description",
            WorkflowStepType.Approval,
            true,
            false,
            48,
            "Admin",
            CreatedAt);

        return definition;
    }

    private static RemoveWorkflowStepCommand CreateCommand(
        Guid definitionId,
        Guid stepId)
    {
        return new RemoveWorkflowStepCommand(definitionId, stepId);
    }

    [Fact]
    public async Task HandleAsync_ShouldRemoveStep_WhenCommandIsValid()
    {
        var definition = CreateDefinition();
        var stepToRemove = definition.Steps.First();
        var remainingStep = definition.Steps.Last();

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var unitOfWork = new FakeUnitOfWork();

        var dateTimeProvider = new FakeDateTimeProvider
        {
            UtcNow = new DateTimeOffset(UpdatedAt)
        };

        var handler = new RemoveWorkflowStepCommandHandler(
            repository,
            CreateAuthorizedUser(),
            unitOfWork,
            dateTimeProvider);

        var command = CreateCommand(definition.Id, stepToRemove.Id);

        var result = await handler.HandleAsync(command);

        Assert.True(result);
        Assert.Single(definition.Steps);
        Assert.DoesNotContain(
            definition.Steps,
            step => step.Id == stepToRemove.Id);

        Assert.Contains(
            definition.Steps,
            step => step.Id == remainingStep.Id);

        Assert.Equal(UpdatedAt, definition.UpdatedAt);
        Assert.Equal(1, repository.UpdateCallCount);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldReturnFalse_WhenDefinitionDoesNotExist()
    {
        var repository = new FakeWorkflowDefinitionRepository();
        var unitOfWork = new FakeUnitOfWork();

        var handler = new RemoveWorkflowStepCommandHandler(
            repository,
            CreateAuthorizedUser(),
            unitOfWork,
            new FakeDateTimeProvider
            {
                UtcNow = new DateTimeOffset(UpdatedAt)
            });

        var command = CreateCommand(Guid.NewGuid(), Guid.NewGuid());

        var result = await handler.HandleAsync(command);

        Assert.False(result);
        Assert.Equal(0, repository.UpdateCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrow_WhenStepDoesNotExist()
    {
        var definition = CreateDefinition();

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var unitOfWork = new FakeUnitOfWork();

        var handler = new RemoveWorkflowStepCommandHandler(
            repository,
            CreateAuthorizedUser(),
            unitOfWork,
            new FakeDateTimeProvider
            {
                UtcNow = new DateTimeOffset(UpdatedAt)
            });

        var command = CreateCommand(definition.Id, Guid.NewGuid());

        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(command));

        Assert.Equal(0, repository.UpdateCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrow_WhenDefinitionIsActive()
    {
        var definition = CreateDefinition();
        var step = definition.Steps.First();

        definition.Activate(CreatedAt.AddDays(1));

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var unitOfWork = new FakeUnitOfWork();

        var handler = new RemoveWorkflowStepCommandHandler(
            repository,
            CreateAuthorizedUser(),
            unitOfWork,
            new FakeDateTimeProvider
            {
                UtcNow = new DateTimeOffset(UpdatedAt)
            });

        var command = CreateCommand(definition.Id, step.Id);

        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(command));

        Assert.Equal(2, definition.Steps.Count);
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

        var handler = new RemoveWorkflowStepCommandHandler(
            repository,
            user,
            new FakeUnitOfWork(),
            new FakeDateTimeProvider
            {
                UtcNow = new DateTimeOffset(UpdatedAt)
            });

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(
                CreateCommand(definition.Id, definition.Steps.First().Id)));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrow_WhenUserIsNotAdmin()
    {
        var definition = CreateDefinition();

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var user = CreateAuthorizedUser();
        user.Roles = ["Researcher"];

        var handler = new RemoveWorkflowStepCommandHandler(
            repository,
            user,
            new FakeUnitOfWork(),
            new FakeDateTimeProvider
            {
                UtcNow = new DateTimeOffset(UpdatedAt)
            });

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(
                CreateCommand(definition.Id, definition.Steps.First().Id)));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrow_WhenUserDoesNotHavePermission()
    {
        var definition = CreateDefinition();

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var user = CreateAuthorizedUser();
        user.Permissions = [];

        var handler = new RemoveWorkflowStepCommandHandler(
            repository,
            user,
            new FakeUnitOfWork(),
            new FakeDateTimeProvider
            {
                UtcNow = new DateTimeOffset(UpdatedAt)
            });

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(
                CreateCommand(definition.Id, definition.Steps.First().Id)));
    }

    [Fact]
    public async Task HandleAsync_ShouldPassCancellationTokenToDependencies()
    {
        var definition = CreateDefinition();
        var step = definition.Steps.First();

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var unitOfWork = new FakeUnitOfWork();

        var handler = new RemoveWorkflowStepCommandHandler(
            repository,
            CreateAuthorizedUser(),
            unitOfWork,
            new FakeDateTimeProvider
            {
                UtcNow = new DateTimeOffset(UpdatedAt)
            });

        using var cancellationSource = new CancellationTokenSource();
        var cancellationToken = cancellationSource.Token;

        var result = await handler.HandleAsync(
            CreateCommand(definition.Id, step.Id),
            cancellationToken);

        Assert.True(result);
        Assert.Equal(cancellationToken, repository.LastCancellationToken);
        Assert.Equal(cancellationToken, unitOfWork.LastCancellationToken);
    }
}
