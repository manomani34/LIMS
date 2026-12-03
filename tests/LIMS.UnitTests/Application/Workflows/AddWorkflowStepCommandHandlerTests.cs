
using LIMS.Application.Workflows.Commands;
using LIMS.Application.Workflows.Handlers;
using LIMS.Domain.Workflows;
using LIMS.Domain.Workflows.Enums;
using LIMS.Domain.Workflows.Exceptions;
using Xunit;

namespace LIMS.UnitTests.Application.Workflows;

public sealed class AddWorkflowStepCommandHandlerTests
{
    private static readonly DateTime FixedUtc =
        new(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc);

    private static readonly DateTimeOffset FixedDateTimeOffset =
        new(FixedUtc);

    private static WorkflowDefinition CreateDefinition()
    {
        return WorkflowDefinition.Create(
            "SAMPLE_REVIEW",
            "Sample Review",
            "Sample review workflow",
            "admin-001",
            1,
            FixedUtc);
    }

    private static AddWorkflowStepCommand CreateCommand(
        Guid? definitionId = null,
        int sequence = 1,
        string code = "REVIEW",
        string name = "Review",
        string? description = "Review sample",
        WorkflowStepType type = WorkflowStepType.Task,
        bool isRequired = true,
        bool allowReassignment = false,
        int? dueAfterHours = 24,
        string? requiredRole = "Reviewer")
    {
        return new AddWorkflowStepCommand(
            definitionId ?? Guid.NewGuid(),
            sequence,
            code,
            name,
            description,
            type,
            isRequired,
            allowReassignment,
            dueAfterHours,
            requiredRole);
    }

    private static AddWorkflowStepCommandHandler CreateHandler(
        FakeWorkflowDefinitionRepository repository,
        FakeCurrentUser? currentUser = null,
        FakeUnitOfWork? unitOfWork = null,
        FakeDateTimeProvider? clock = null)
    {
        return new AddWorkflowStepCommandHandler(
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
                UtcNow = FixedDateTimeOffset
            });
    }

    [Fact]
    public async Task Handle_ShouldAddStepAndSaveChanges()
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

        var step = Assert.Single(definition.Steps);

        Assert.NotEqual(Guid.Empty, result);
        Assert.Equal(result, step.Id);
        Assert.Equal(definition.Id, step.WorkflowDefinitionId);
        Assert.Equal(1, step.Sequence);
        Assert.Equal("REVIEW", step.Code);
        Assert.Equal("Review", step.Name);
        Assert.Equal("Review sample", step.Description);
        Assert.Equal(WorkflowStepType.Task, step.Type);
        Assert.True(step.IsRequired);
        Assert.False(step.AllowReassignment);
        Assert.Equal(24, step.DueAfterHours);
        Assert.Equal("Reviewer", step.RequiredRole);

        Assert.Equal(1, repository.UpdateCallCount);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_ShouldNormalizeStepCode()
    {
        var definition = CreateDefinition();

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var handler = CreateHandler(repository);

        await handler.HandleAsync(
            CreateCommand(
                definition.Id,
                code: " sample_review "));

        var step = Assert.Single(definition.Steps);

        Assert.Equal("SAMPLE_REVIEW", step.Code);
    }

    [Fact]
    public async Task Handle_ShouldAddStepWithOptionalPropertiesNull()
    {
        var definition = CreateDefinition();

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var handler = CreateHandler(repository);

        await handler.HandleAsync(
            CreateCommand(
                definition.Id,
                description: null,
                dueAfterHours: null,
                requiredRole: null));

        var step = Assert.Single(definition.Steps);

        Assert.Null(step.Description);
        Assert.Null(step.DueAfterHours);
        Assert.Null(step.RequiredRole);
    }

    [Fact]
    public async Task Handle_ShouldReturnStepIdForAddedStep()
    {
        var definition = CreateDefinition();

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var handler = CreateHandler(repository);

        var stepId = await handler.HandleAsync(
            CreateCommand(definition.Id));

        Assert.Contains(
            definition.Steps,
            step => step.Id == stepId);
    }

    [Fact]
    public async Task Handle_ShouldThrowWhenDefinitionDoesNotExist()
    {
        var repository = new FakeWorkflowDefinitionRepository();
        var unitOfWork = new FakeUnitOfWork();

        var handler = CreateHandler(
            repository,
            unitOfWork: unitOfWork);

        var exception = await Assert.ThrowsAsync<KeyNotFoundException>(
            () => handler.HandleAsync(CreateCommand()));

        Assert.Contains("not found", exception.Message);
        Assert.Equal(0, repository.UpdateCallCount);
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

        Assert.Empty(definition.Steps);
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

        Assert.Empty(definition.Steps);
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

        Assert.Empty(definition.Steps);
        Assert.Equal(0, repository.UpdateCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_ShouldThrowWhenSequenceIsDuplicated()
    {
        var definition = CreateDefinition();

        definition.AddStep(
            1,
            "FIRST",
            "First Step",
            null,
            WorkflowStepType.Task,
            true,
            false,
            null,
            null,
            FixedUtc);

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
                    sequence: 1,
                    code: "SECOND")));

        Assert.Single(definition.Steps);
        Assert.Equal(0, repository.UpdateCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_ShouldThrowWhenStepCodeIsDuplicated()
    {
        var definition = CreateDefinition();

        definition.AddStep(
            1,
            "REVIEW",
            "First Review",
            null,
            WorkflowStepType.Task,
            true,
            false,
            null,
            null,
            FixedUtc);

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
                    sequence: 2,
                    code: "review")));

        Assert.Single(definition.Steps);
        Assert.Equal(0, repository.UpdateCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Handle_ShouldThrowWhenSequenceIsInvalid(int sequence)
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
                    sequence: sequence)));

        Assert.Empty(definition.Steps);
        Assert.Equal(0, repository.UpdateCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_ShouldThrowWhenStepCodeIsInvalid()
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
                    code: "INVALID CODE")));

        Assert.Empty(definition.Steps);
        Assert.Equal(0, repository.UpdateCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_ShouldThrowWhenStepNameIsMissing()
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
                    name: "")));

        Assert.Empty(definition.Steps);
        Assert.Equal(0, repository.UpdateCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_ShouldThrowWhenDueAfterHoursIsInvalid()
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
                    dueAfterHours: 0)));

        Assert.Empty(definition.Steps);
        Assert.Equal(0, repository.UpdateCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_ShouldThrowWhenStepTypeIsInvalid()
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
                    type: (WorkflowStepType)999)));

        Assert.Empty(definition.Steps);
        Assert.Equal(0, repository.UpdateCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_ShouldThrowWhenDefinitionIsActive()
    {
        var definition = CreateDefinition();

        definition.AddStep(
            1,
            "FIRST",
            "First Step",
            null,
            WorkflowStepType.Task,
            true,
            false,
            null,
            null,
            FixedUtc);

        definition.Activate(FixedUtc);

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
                    sequence: 2,
                    code: "SECOND")));

        Assert.Single(definition.Steps);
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
