
using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Persistence;
using LIMS.Application.Abstractions.Time;
using LIMS.Application.Workflows.Abstractions;
using LIMS.Application.Workflows.Commands;
using LIMS.Application.Workflows.Handlers;
using LIMS.Domain.Workflows;
using LIMS.Domain.Workflows.Enums;
using Xunit;
using LIMS.Domain.Workflows.Exceptions;

namespace LIMS.UnitTests.Application.Workflows;

public sealed class CreateWorkflowDefinitionCommandHandlerTests
{
    private static readonly DateTimeOffset FixedUtc =
        new(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);

    private static CreateWorkflowDefinitionCommand CreateCommand(
        string code = "SAMPLE_REVIEW",
        string name = "Sample Review",
        string? description = "Sample review workflow",
        int version = 1)
    {
        return new CreateWorkflowDefinitionCommand(
            code,
            name,
            description,
            version);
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

    private static CreateWorkflowDefinitionCommandHandler CreateHandler(
        FakeWorkflowDefinitionRepository repository,
        FakeCurrentUser? currentUser = null,
        FakeUnitOfWork? unitOfWork = null,
        FakeDateTimeProvider? clock = null)
    {
        return new CreateWorkflowDefinitionCommandHandler(
            repository,
            currentUser ?? CreateAuthorizedUser(),
            unitOfWork ?? new FakeUnitOfWork(),
            clock ?? new FakeDateTimeProvider { UtcNow = FixedUtc });
    }

    [Fact]
    public async Task Handle_ShouldCreateDefinitionAndSaveChanges()
    {
        var repository = new FakeWorkflowDefinitionRepository();
        var unitOfWork = new FakeUnitOfWork();

        var handler = CreateHandler(
            repository,
            unitOfWork: unitOfWork);

        var id = await handler.HandleAsync(CreateCommand());

        Assert.NotEqual(Guid.Empty, id);
        Assert.Equal(1, repository.AddCallCount);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);

        var definition = Assert.Single(repository.Definitions);

        Assert.Equal(id, definition.Id);
        Assert.Equal("SAMPLE_REVIEW", definition.Code);
        Assert.Equal("Sample Review", definition.Name);
        Assert.Equal("Sample review workflow", definition.Description);
        Assert.Equal("admin-001", definition.CreatedByUserId);
        Assert.Equal(1, definition.Version);
        Assert.Equal(WorkflowDefinitionStatus.Draft, definition.Status);
        Assert.Equal(FixedUtc.UtcDateTime, definition.CreatedAt);
        Assert.Same(definition, repository.AddedDefinition);
    }

    [Fact]
    public async Task Handle_ShouldNormalizeCodeThroughDomain()
    {
        var repository = new FakeWorkflowDefinitionRepository();
        var handler = CreateHandler(repository);

        var id = await handler.HandleAsync(
            CreateCommand(code: " sample_review "));

        var definition = Assert.Single(repository.Definitions);

        Assert.Equal(id, definition.Id);
        Assert.Equal("SAMPLE_REVIEW", definition.Code);
    }

    [Fact]
    public async Task Handle_ShouldPassCommandCodeAndVersionToRepository()
    {
        var repository = new FakeWorkflowDefinitionRepository();
        var handler = CreateHandler(repository);

        await handler.HandleAsync(
            CreateCommand(code: "EXPERIMENT_REVIEW", version: 3));

        Assert.Equal("EXPERIMENT_REVIEW", repository.LastQueriedCode);
        Assert.Equal(3, repository.LastQueriedVersion);
    }

    [Fact]
    public async Task Handle_ShouldThrowWhenDefinitionAlreadyExists()
    {
        var existing = WorkflowDefinition.Create(
            "SAMPLE_REVIEW",
            "Existing Workflow",
            null,
            "admin-001",
            1,
            FixedUtc.UtcDateTime);

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(existing);

        var unitOfWork = new FakeUnitOfWork();
        var handler = CreateHandler(
            repository,
            unitOfWork: unitOfWork);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.HandleAsync(CreateCommand()));

        Assert.Contains("already exists", exception.Message);
        Assert.Equal(0, repository.AddCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_ShouldAllowSameCodeWithDifferentVersion()
    {
        var existing = WorkflowDefinition.Create(
            "SAMPLE_REVIEW",
            "Existing Workflow",
            null,
            "admin-001",
            1,
            FixedUtc.UtcDateTime);

        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(existing);

        var unitOfWork = new FakeUnitOfWork();
        var handler = CreateHandler(
            repository,
            unitOfWork: unitOfWork);

        var id = await handler.HandleAsync(
            CreateCommand(version: 2));

        Assert.NotEqual(Guid.Empty, id);
        Assert.Equal(2, repository.Definitions.Count);
        Assert.Equal(1, repository.AddCallCount);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_ShouldThrowWhenUserIsNotAuthenticated()
    {
        var repository = new FakeWorkflowDefinitionRepository();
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
            () => handler.HandleAsync(CreateCommand()));

        Assert.Equal(0, repository.AddCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_ShouldThrowWhenUserIdIsMissing()
    {
        var repository = new FakeWorkflowDefinitionRepository();
        var unitOfWork = new FakeUnitOfWork();

        var currentUser = new FakeCurrentUser
        {
            UserId = null,
            IsAuthenticated = true,
            Roles = ["Admin"],
            Permissions = ["Laboratory.Workflows.Manage"]
        };

        var handler = CreateHandler(
            repository,
            currentUser,
            unitOfWork);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(CreateCommand()));

        Assert.Equal(0, repository.AddCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_ShouldThrowWhenUserIsNotAdmin()
    {
        var repository = new FakeWorkflowDefinitionRepository();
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
            () => handler.HandleAsync(CreateCommand()));

        Assert.Equal(0, repository.AddCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_ShouldThrowWhenPermissionIsMissing()
    {
        var repository = new FakeWorkflowDefinitionRepository();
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
            () => handler.HandleAsync(CreateCommand()));

        Assert.Equal(0, repository.AddCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_ShouldRejectPermissionWithDifferentCase()
    {
        var repository = new FakeWorkflowDefinitionRepository();
        var unitOfWork = new FakeUnitOfWork();

        var currentUser = new FakeCurrentUser
        {
            UserId = "admin-001",
            IsAuthenticated = true,
            Roles = ["Admin"],
            Permissions = ["laboratory.workflows.manage"]
        };

        var handler = CreateHandler(
            repository,
            currentUser,
            unitOfWork);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(CreateCommand()));

        Assert.Equal(0, repository.AddCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Theory]
    [InlineData("", "Workflow Name", 1)]
    [InlineData("INVALID CODE", "Workflow Name", 1)]
    [InlineData("VALID_CODE", "", 1)]
    [InlineData("VALID_CODE", "Workflow Name", 0)]
    public async Task Handle_ShouldThrowWhenDomainValidationFails(
    string code,
    string name,
    int version)
    {
        var repository = new FakeWorkflowDefinitionRepository();
        var unitOfWork = new FakeUnitOfWork();

        var handler = CreateHandler(
            repository,
            unitOfWork: unitOfWork);

        await Assert.ThrowsAsync<WorkflowDomainException>(
            () => handler.HandleAsync(
                CreateCommand(
                    code: code,
                    name: name,
                    version: version)));

        Assert.Equal(0, repository.AddCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_ShouldPassCancellationTokenToRepositoryAndUnitOfWork()
    {
        var repository = new FakeWorkflowDefinitionRepository();
        var unitOfWork = new FakeUnitOfWork();
        var handler = CreateHandler(
            repository,
            unitOfWork: unitOfWork);

        using var cancellationSource = new CancellationTokenSource();
        var cancellationToken = cancellationSource.Token;

        await handler.HandleAsync(
            CreateCommand(),
            cancellationToken);

        Assert.Equal(cancellationToken, repository.LastCancellationToken);
        Assert.Equal(cancellationToken, unitOfWork.LastCancellationToken);
    }
}

internal sealed class FakeWorkflowDefinitionRepository
    : IWorkflowDefinitionRepository
{
    private readonly List<WorkflowDefinition> _definitions = [];

    public IReadOnlyCollection<WorkflowDefinition> Definitions =>
        _definitions.AsReadOnly();

    public WorkflowDefinition? AddedDefinition { get; private set; }

    public int AddCallCount { get; private set; }

    public string? LastQueriedCode { get; private set; }

    public int LastQueriedVersion { get; private set; }

    public CancellationToken LastCancellationToken { get; private set; }

    public int UpdateCallCount { get; private set; }

    public void Seed(WorkflowDefinition definition)
    {
        _definitions.Add(definition);
    }

    public Task AddAsync(
        WorkflowDefinition entity,
        CancellationToken cancellationToken = default)
    {
        AddCallCount++;
        AddedDefinition = entity;
        LastCancellationToken = cancellationToken;
        _definitions.Add(entity);

        return Task.CompletedTask;
    }

    public void Update(WorkflowDefinition entity)
    {
        UpdateCallCount++;

        var index = _definitions.FindIndex(x => x.Id == entity.Id);

        if (index >= 0)
            _definitions[index] = entity;
    }

    public void Remove(WorkflowDefinition entity)
    {
        _definitions.Remove(entity);
    }

    public Task<WorkflowDefinition?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(
            _definitions.FirstOrDefault(x => x.Id == id));
    }

    public Task<WorkflowDefinition?> GetWithDetailsAsync(
      Guid workflowDefinitionId,
      CancellationToken cancellationToken = default)
    {
        LastCancellationToken = cancellationToken;

        return Task.FromResult(
            _definitions.FirstOrDefault(x => x.Id == workflowDefinitionId));
    }

    public Task<WorkflowDefinition?> GetByCodeAndVersionAsync(
        string code,
        int version,
        CancellationToken cancellationToken = default)
    {
        LastQueriedCode = code;
        LastQueriedVersion = version;
        LastCancellationToken = cancellationToken;

        return Task.FromResult(
            _definitions.FirstOrDefault(x =>
                string.Equals(
                    x.Code,
                    code,
                    StringComparison.OrdinalIgnoreCase) &&
                x.Version == version));
    }

    public Task<IReadOnlyCollection<WorkflowDefinition>> GetByStatusAsync(
        WorkflowDefinitionStatus status,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyCollection<WorkflowDefinition> result =
            _definitions.Where(x => x.Status == status).ToArray();

        return Task.FromResult(result);
    }

    public Task<IReadOnlyCollection<WorkflowDefinition>> GetAllActiveAsync(
        CancellationToken cancellationToken = default)
    {
        IReadOnlyCollection<WorkflowDefinition> result =
            _definitions
                .Where(x => x.Status == WorkflowDefinitionStatus.Active)
                .ToArray();

        return Task.FromResult(result);
    }
}

internal sealed class FakeCurrentUser : ICurrentUser
{
    public string? UserId { get; set; }

    public string? UserName { get; set; }

    public string? Email { get; set; }

    public bool IsAuthenticated { get; set; }

    public IReadOnlyCollection<string> Roles { get; set; } = [];

    public IReadOnlyCollection<string> Permissions { get; set; } = [];
}

internal sealed class FakeDateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow { get; set; }
}

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveChangesCallCount { get; private set; }

    public CancellationToken LastCancellationToken { get; private set; }

    public Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        SaveChangesCallCount++;
        LastCancellationToken = cancellationToken;

        return Task.FromResult(1);
    }
}
