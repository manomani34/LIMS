using LIMS.Application.Workflows.Commands;
using LIMS.Application.Workflows.Handlers;
using LIMS.Domain.Workflows;
using LIMS.Domain.Workflows.Enums;
using LIMS.Domain.Workflows.Exceptions;
using Xunit;

namespace LIMS.UnitTests.Application.Workflows;

public sealed class UpdateWorkflowStepCommandHandlerTests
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
            "Original step description",
            WorkflowStepType.Review,
            true,
            false,
            24,
            "Reviewer",
            CreatedAt);

        return definition;
    }

    private static UpdateWorkflowStepCommand CreateCommand(
        Guid definitionId,
        Guid stepId)
    {
        return new UpdateWorkflowStepCommand(
            definitionId,
            stepId,
            2,
            "FINAL-REVIEW",
            "Final Review",
            "Updated description",
            WorkflowStepType.Approval,
            true,
            true,
            48,
            "Admin");
    }

    [Fact]
    public async Task HandleAsync_ShouldUpdateStep_WhenCommandIsValid()
    {
        var definition = CreateDefinition();
        var step = definition.Steps.Single();

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var user = CreateAuthorizedUser();
        var unitOfWork = new FakeUnitOfWork();

        var dateTimeProvider = new FakeDateTimeProvider
        {
            UtcNow = new DateTimeOffset(UpdatedAt)
        };

        var handler = new UpdateWorkflowStepCommandHandler(
            repository,
            user,
            unitOfWork,
            dateTimeProvider);

        var command = CreateCommand(definition.Id, step.Id);

        var result = await handler.HandleAsync(command);

        Assert.True(result);
        Assert.Equal(2, step.Sequence);
        Assert.Equal("FINAL-REVIEW", step.Code);
        Assert.Equal("Final Review", step.Name);
        Assert.Equal("Updated description", step.Description);
        Assert.Equal(WorkflowStepType.Approval, step.Type);
        Assert.True(step.IsRequired);
        Assert.True(step.AllowReassignment);
        Assert.Equal(48, step.DueAfterHours);
        Assert.Equal("Admin", step.RequiredRole);

        Assert.Equal(1, repository.UpdateCallCount);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldReturnFalse_WhenDefinitionDoesNotExist()
    {
        var repository = new FakeWorkflowDefinitionRepository();
        var unitOfWork = new FakeUnitOfWork();

        var handler = new UpdateWorkflowStepCommandHandler(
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

        var handler = new UpdateWorkflowStepCommandHandler(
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
    public async Task HandleAsync_ShouldThrow_WhenSequenceIsInvalid()
    {
        var definition = CreateDefinition();
        var step = definition.Steps.Single();

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var handler = new UpdateWorkflowStepCommandHandler(
            repository,
            CreateAuthorizedUser(),
            new FakeUnitOfWork(),
            new FakeDateTimeProvider
            {
                UtcNow = new DateTimeOffset(UpdatedAt)
            });

        var command = CreateCommand(definition.Id, step.Id) with
        {
            Sequence = 0
        };

        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(command));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrow_WhenCodeIsInvalid()
    {
        var definition = CreateDefinition();
        var step = definition.Steps.Single();

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var handler = new UpdateWorkflowStepCommandHandler(
            repository,
            CreateAuthorizedUser(),
            new FakeUnitOfWork(),
            new FakeDateTimeProvider
            {
                UtcNow = new DateTimeOffset(UpdatedAt)
            });

        var command = CreateCommand(definition.Id, step.Id) with
        {
            Code = "invalid code!"
        };

        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(command));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrow_WhenNameIsInvalid()
    {
        var definition = CreateDefinition();
        var step = definition.Steps.Single();

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var handler = new UpdateWorkflowStepCommandHandler(
            repository,
            CreateAuthorizedUser(),
            new FakeUnitOfWork(),
            new FakeDateTimeProvider
            {
                UtcNow = new DateTimeOffset(UpdatedAt)
            });

        var command = CreateCommand(definition.Id, step.Id) with
        {
            Name = " "
        };

        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(command));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrow_WhenDueAfterHoursIsInvalid()
    {
        var definition = CreateDefinition();
        var step = definition.Steps.Single();

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var handler = new UpdateWorkflowStepCommandHandler(
            repository,
            CreateAuthorizedUser(),
            new FakeUnitOfWork(),
            new FakeDateTimeProvider
            {
                UtcNow = new DateTimeOffset(UpdatedAt)
            });

        var command = CreateCommand(definition.Id, step.Id) with
        {
            DueAfterHours = 0
        };

        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(command));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrow_WhenUserIsNotAuthenticated()
    {
        var definition = CreateDefinition();

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var user = CreateAuthorizedUser();
        user.IsAuthenticated = false;

        var handler = new UpdateWorkflowStepCommandHandler(
            repository,
            user,
            new FakeUnitOfWork(),
            new FakeDateTimeProvider
            {
                UtcNow = new DateTimeOffset(UpdatedAt)
            });

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(
                CreateCommand(definition.Id, definition.Steps.Single().Id)));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrow_WhenUserIsNotAdmin()
    {
        var definition = CreateDefinition();

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var user = CreateAuthorizedUser();
        user.Roles = ["Researcher"];

        var handler = new UpdateWorkflowStepCommandHandler(
            repository,
            user,
            new FakeUnitOfWork(),
            new FakeDateTimeProvider
            {
                UtcNow = new DateTimeOffset(UpdatedAt)
            });

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(
                CreateCommand(definition.Id, definition.Steps.Single().Id)));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrow_WhenUserDoesNotHavePermission()
    {
        var definition = CreateDefinition();

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var user = CreateAuthorizedUser();
        user.Permissions = [];

        var handler = new UpdateWorkflowStepCommandHandler(
            repository,
            user,
            new FakeUnitOfWork(),
            new FakeDateTimeProvider
            {
                UtcNow = new DateTimeOffset(UpdatedAt)
            });

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(
                CreateCommand(definition.Id, definition.Steps.Single().Id)));
    }

    [Fact]
    public async Task HandleAsync_ShouldPassCancellationTokenToDependencies()
    {
        var definition = CreateDefinition();
        var step = definition.Steps.Single();

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var unitOfWork = new FakeUnitOfWork();

        var handler = new UpdateWorkflowStepCommandHandler(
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

    [Fact]
    public async Task HandleAsync_ShouldUpdateNullableFields()
    {
        var definition = CreateDefinition();
        var step = definition.Steps.Single();

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var handler = new UpdateWorkflowStepCommandHandler(
            repository,
            CreateAuthorizedUser(),
            new FakeUnitOfWork(),
            new FakeDateTimeProvider
            {
                UtcNow = new DateTimeOffset(UpdatedAt)
            });

        var command = CreateCommand(definition.Id, step.Id) with
        {
            Description = null,
            RequiredRole = null,
            DueAfterHours = null
        };

        var result = await handler.HandleAsync(command);

        Assert.True(result);
        Assert.Null(step.Description);
        Assert.Null(step.RequiredRole);
        Assert.Null(step.DueAfterHours);
    }
}
