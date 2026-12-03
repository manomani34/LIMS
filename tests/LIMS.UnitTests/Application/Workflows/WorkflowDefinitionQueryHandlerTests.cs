
using LIMS.Application.Workflows.Abstractions;
using LIMS.Application.Workflows.Handlers;
using LIMS.Application.Workflows.Queries;
using LIMS.Domain.Workflows;
using LIMS.Domain.Workflows.Enums;
using Xunit;

namespace LIMS.UnitTests.Application.Workflows;

public sealed class WorkflowDefinitionQueryHandlerTests
{
    private static readonly DateTime FixedUtc =
        new(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc);

    private static FakeCurrentUser CreateAdmin()
    {
        return new FakeCurrentUser
        {
            UserId = "admin-001",
            IsAuthenticated = true,
            Roles = ["Admin"],
            Permissions = ["Laboratory.Workflows.Manage"]
        };
    }

    private static WorkflowDefinition CreateDefinition(
        string code = "SAMPLE_REVIEW",
        WorkflowDefinitionStatus status = WorkflowDefinitionStatus.Active,
        int version = 1)
    {
        var definition = WorkflowDefinition.Create(
            code,
            "Sample Review",
            "Sample review workflow",
            "creator-001",
            version,
            FixedUtc);

        if (status != WorkflowDefinitionStatus.Draft)
        {
            definition.AddStep(
                1,
                "INITIAL_REVIEW",
                "Initial Review",
                null,
                WorkflowStepType.Review,
                true,
                false,
                24,
                "Reviewer",
                FixedUtc.AddMinutes(1));

            definition.Activate(FixedUtc.AddMinutes(2));

            if (status == WorkflowDefinitionStatus.Deprecated)
            {
                definition.Deprecate(FixedUtc.AddMinutes(3));
            }
            else if (status == WorkflowDefinitionStatus.Archived)
            {
                definition.Deprecate(FixedUtc.AddMinutes(3));
                definition.Archive(FixedUtc.AddMinutes(4));
            }
        }

        return definition;
    }

    [Fact]
    public async Task GetById_ShouldReturnDefinitionDetails()
    {
        var definition = CreateDefinition();

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var handler = new GetWorkflowDefinitionByIdQueryHandler(
            repository,
            CreateAdmin());

        var result = await handler.HandleAsync(
            new GetWorkflowDefinitionByIdQuery(definition.Id));

        Assert.NotNull(result);
        Assert.Equal(definition.Id, result.Id);
        Assert.Equal(definition.Code, result.Code);
        Assert.Equal(definition.Name, result.Name);
        Assert.Equal(definition.Status, result.Status);
        Assert.Equal(definition.Version, result.Version);
        Assert.Single(result.Steps);
    }

    [Fact]
    public async Task GetById_ShouldReturnNull_WhenDefinitionDoesNotExist()
    {
        var handler = new GetWorkflowDefinitionByIdQueryHandler(
            new FakeWorkflowDefinitionRepository(),
            CreateAdmin());

        var result = await handler.HandleAsync(
            new GetWorkflowDefinitionByIdQuery(Guid.NewGuid()));

        Assert.Null(result);
    }

    [Fact]
    public async Task GetByCodeAndVersion_ShouldReturnDefinitionDetails()
    {
        var definition = CreateDefinition(
            code: "EXPERIMENT_REVIEW",
            version: 3);

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(definition);

        var handler = new GetWorkflowDefinitionByCodeAndVersionQueryHandler(
            repository,
            CreateAdmin());

        var result = await handler.HandleAsync(
            new GetWorkflowDefinitionByCodeAndVersionQuery(
                "EXPERIMENT_REVIEW",
                3));

        Assert.NotNull(result);
        Assert.Equal(definition.Id, result.Id);
        Assert.Equal("EXPERIMENT_REVIEW", result.Code);
        Assert.Equal(3, result.Version);
    }

    [Fact]
    public async Task GetByCodeAndVersion_ShouldReturnNull_WhenDefinitionDoesNotExist()
    {
        var handler = new GetWorkflowDefinitionByCodeAndVersionQueryHandler(
            new FakeWorkflowDefinitionRepository(),
            CreateAdmin());

        var result = await handler.HandleAsync(
            new GetWorkflowDefinitionByCodeAndVersionQuery(
                "UNKNOWN",
                1));

        Assert.Null(result);
    }

    [Theory]
    [InlineData("", 1)]
    [InlineData("VALID_CODE", 0)]
    [InlineData("VALID_CODE", -1)]
    public async Task GetByCodeAndVersion_ShouldReturnNull_WhenQueryIsInvalid(
        string code,
        int version)
    {
        var handler = new GetWorkflowDefinitionByCodeAndVersionQueryHandler(
            new FakeWorkflowDefinitionRepository(),
            CreateAdmin());

        var result = await handler.HandleAsync(
            new GetWorkflowDefinitionByCodeAndVersionQuery(
                code,
                version));

        Assert.Null(result);
    }

    [Fact]
    public async Task GetByStatus_ShouldReturnOnlyDefinitionsWithRequestedStatus()
    {
        var active = CreateDefinition(
            "ACTIVE_WORKFLOW",
            WorkflowDefinitionStatus.Active);

        var draft = CreateDefinition(
            "DRAFT_WORKFLOW",
            WorkflowDefinitionStatus.Draft);

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(active);
        repository.Seed(draft);

        var handler = new GetWorkflowDefinitionsByStatusQueryHandler(
            repository,
            CreateAdmin());

        var result = await handler.HandleAsync(
            new GetWorkflowDefinitionsByStatusQuery(
                WorkflowDefinitionStatus.Active));

        var item = Assert.Single(result);

        Assert.Equal(active.Id, item.Id);
        Assert.Equal(WorkflowDefinitionStatus.Active, item.Status);
    }

    [Fact]
    public async Task GetByStatus_ShouldReturnEmptyCollection_WhenNoDefinitionMatches()
    {
        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(CreateDefinition());

        var handler = new GetWorkflowDefinitionsByStatusQueryHandler(
            repository,
            CreateAdmin());

        var result = await handler.HandleAsync(
            new GetWorkflowDefinitionsByStatusQuery(
                WorkflowDefinitionStatus.Draft));

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetActiveDefinitions_ShouldReturnOnlyActiveDefinitions()
    {
        var active1 = CreateDefinition("ACTIVE_A");
        var active2 = CreateDefinition("ACTIVE_B");
        var draft = CreateDefinition(
            "DRAFT_A",
            WorkflowDefinitionStatus.Draft);

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(active1);
        repository.Seed(draft);
        repository.Seed(active2);

        var handler = new GetActiveWorkflowDefinitionsQueryHandler(
            repository,
            CreateAdmin());

        var result = await handler.HandleAsync(
            new GetActiveWorkflowDefinitionsQuery());

        Assert.Equal(2, result.Count);
        Assert.All(
            result,
            item => Assert.Equal(
                WorkflowDefinitionStatus.Active,
                item.Status));

        Assert.Equal(
            result.OrderBy(x => x.Code).Select(x => x.Code),
            result.Select(x => x.Code));
    }

    [Theory]
    [InlineData(false, "admin-001", "Admin", true)]
    [InlineData(true, null, "Admin", true)]
    [InlineData(true, "researcher-001", "Researcher", true)]
    public async Task Query_ShouldThrowUnauthorizedAccessException_WhenUserIsNotWorkflowManager(
        bool isAuthenticated,
        string? userId,
        string role,
        bool hasPermission)
    {
        var user = new FakeCurrentUser
        {
            UserId = userId,
            IsAuthenticated = isAuthenticated,
            Roles = [role],
            Permissions = hasPermission
                ? ["Laboratory.Workflows.Manage"]
                : []
        };

        var handler = new GetActiveWorkflowDefinitionsQueryHandler(
            new FakeWorkflowDefinitionRepository(),
            user);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(
                new GetActiveWorkflowDefinitionsQuery()));
    }
}
