
using LIMS.Application.Workflows.Abstractions;
using LIMS.Application.Approvals.Services;
using LIMS.Domain.Laboratories;
using LIMS.Domain.Laboratories.Enums;
using LIMS.Domain.Samples;
using LIMS.Domain.Samples.Enums;
using LIMS.UnitTests.Application.Access.Fakes;
using LIMS.Application.Workflows.Handlers;
using LIMS.Application.Workflows.Queries;
using LIMS.Domain.Workflows;
using LIMS.Domain.Workflows.Enums;
using Xunit;

namespace LIMS.UnitTests.Application.Workflows;

public sealed class WorkflowInstanceQueryHandlerTests
{
    private static readonly DateTime FixedUtc =
        new(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc);

    private const string AdminId = "admin-001";
    private const string ResearcherId = "researcher-001";

    private static FakeCurrentUser CreateAdmin()
    {
        return new FakeCurrentUser
        {
            UserId = AdminId,
            IsAuthenticated = true,
            Roles = ["Admin"],
            Permissions = ["Laboratory.Workflows.Manage"]
        };
    }

    private static FakeCurrentUser CreateResearcher(
        string userId = ResearcherId)
    {
        return new FakeCurrentUser
        {
            UserId = userId,
            IsAuthenticated = true,
            Roles = ["Researcher"],
            Permissions = []
        };
    }

    private static WorkflowDefinition CreateActiveDefinition()
    {
        var definition = WorkflowDefinition.Create(
            "INSTANCE_TEST",
            "Instance Test Workflow",
            null,
            AdminId,
            1,
            FixedUtc);

        definition.AddStep(
            1,
            "REVIEW",
            "Review",
            null,
            WorkflowStepType.Review,
            true,
            false,
            24,
            "Reviewer",
            FixedUtc.AddMinutes(1));

        definition.Activate(FixedUtc.AddMinutes(2));

        return definition;
    }

    private static WorkflowInstance CreateInstance(
    string startedByUserId = ResearcherId,
    string referenceType = "Sample",
    Guid? referenceId = null,
    WorkflowDefinition? definition = null)
    {
        return WorkflowInstance.Start(
            definition ?? CreateActiveDefinition(),
            referenceType,
            referenceId ?? Guid.NewGuid(),
            startedByUserId,
            FixedUtc.AddMinutes(3));
    }

    private static WorkflowInstanceQueryHandlerDependencies CreateDependencies(
        FakeWorkflowInstanceRepository repository,
        FakeCurrentUser? user = null,
        Laboratory? accessibleLaboratory = null,
        Sample? accessibleSample = null)
    {
        var currentUser = user ?? CreateAdmin();

        var laboratoryRepository = new FakeLaboratoryRepository();
        var sampleRepository = new FakeSampleRepository();

        if (accessibleLaboratory is not null)
            laboratoryRepository.Seed(accessibleLaboratory);

        if (accessibleSample is not null)
            sampleRepository.Seed(accessibleSample);

        var subjectAccess = new ApprovalSubjectAccess(
            currentUser,
            laboratoryRepository,
            sampleRepository,
            new FakeSampleRepository.FakeExperimentRepository(),
            new FakeProtocolRepository(),
            new FakeAnalysisResultRepository(),
            null!,
            repository);

        return new WorkflowInstanceQueryHandlerDependencies(
            repository,
            subjectAccess,
            currentUser);
    }

    [Fact]
    public async Task GetById_ShouldReturnInstanceDetails_ForWorkflowManager()
    {
        var instance = CreateInstance();

        var repository = new FakeWorkflowInstanceRepository();
        repository.Seed(instance);

        var dependencies = CreateDependencies(repository);

        var handler = new GetWorkflowInstanceByIdQueryHandler(
            dependencies.Repository,
            dependencies.SubjectAccess,
            dependencies.CurrentUser);

        var result = await handler.HandleAsync(
            new GetWorkflowInstanceByIdQuery(instance.Id));

        Assert.NotNull(result);
        Assert.Equal(instance.Id, result.Id);
        Assert.Equal(instance.WorkflowDefinitionId, result.WorkflowDefinitionId);
        Assert.Equal(instance.ReferenceType, result.ReferenceType);
        Assert.Equal(instance.ReferenceId, result.ReferenceId);
        Assert.Equal(instance.StartedByUserId, result.StartedByUserId);
        Assert.Single(result.Tasks);
    }

    [Fact]
    public async Task GetById_ShouldReturnNull_WhenInstanceDoesNotExist()
    {
        var repository = new FakeWorkflowInstanceRepository();
        var dependencies = CreateDependencies(repository);

        var handler = new GetWorkflowInstanceByIdQueryHandler(
            dependencies.Repository,
            dependencies.SubjectAccess,
            dependencies.CurrentUser);

        var result = await handler.HandleAsync(
            new GetWorkflowInstanceByIdQuery(Guid.NewGuid()));

        Assert.Null(result);
    }

    [Fact]
    public async Task GetByReference_ShouldReturnMatchingInstances()
    {
        var referenceId = Guid.NewGuid();

        var matching = CreateInstance(
            referenceType: "Sample",
            referenceId: referenceId);

        var unrelated = CreateInstance(
            referenceType: "Experiment");

        var repository = new FakeWorkflowInstanceRepository();
        repository.Seed(matching);
        repository.Seed(unrelated);

        var dependencies = CreateDependencies(repository);

        var handler = new GetWorkflowInstancesByReferenceQueryHandler(
            dependencies.Repository,
            dependencies.SubjectAccess,
            dependencies.CurrentUser);

        var result = await handler.HandleAsync(
            new GetWorkflowInstancesByReferenceQuery(
                "Sample",
                referenceId));

        var item = Assert.Single(result);
        Assert.Equal(matching.Id, item.Id);
        Assert.Equal(referenceId, item.ReferenceId);
    }

    [Fact]
    public async Task GetByDefinitionId_ShouldReturnMatchingInstances()
    {
        var definition = CreateActiveDefinition();

        var first = CreateInstance(definition: definition);
        var second = CreateInstance(
            startedByUserId: "researcher-002",
            definition: definition);

        var repository = new FakeWorkflowInstanceRepository();
        repository.Seed(first);
        repository.Seed(second);

        var dependencies = CreateDependencies(repository);

        var handler = new GetWorkflowInstancesByDefinitionIdQueryHandler(
            dependencies.Repository,
            dependencies.SubjectAccess,
            dependencies.CurrentUser);

        var result = await handler.HandleAsync(
            new GetWorkflowInstancesByDefinitionIdQuery(
                definition.Id));

        Assert.Equal(2, result.Count);

        Assert.All(
            result,
            item => Assert.Equal(
                definition.Id,
                item.WorkflowDefinitionId));
    }

    [Fact]
    public async Task GetByStatus_ShouldReturnOnlyMatchingInstances()
    {
        var inProgress = CreateInstance();
        var cancelled = CreateInstance();

        cancelled.Cancel(
     "admin-001",
     "Test cancellation",
     FixedUtc.AddMinutes(10));

        var repository = new FakeWorkflowInstanceRepository();
        repository.Seed(inProgress);
        repository.Seed(cancelled);

        var dependencies = CreateDependencies(repository);

        var handler = new GetWorkflowInstancesByStatusQueryHandler(
            dependencies.Repository,
            dependencies.SubjectAccess,
            dependencies.CurrentUser);

        var result = await handler.HandleAsync(
            new GetWorkflowInstancesByStatusQuery(
                WorkflowInstanceStatus.InProgress));

        Assert.Single(result);
        Assert.Equal(inProgress.Id, result.Single().Id);
    }

    [Fact]
    public async Task GetByStartedByUserId_ShouldReturnInstancesForRequestedUser_WhenManager()
    {
        var first = CreateInstance(startedByUserId: ResearcherId);
        var second = CreateInstance(startedByUserId: "researcher-002");

        var repository = new FakeWorkflowInstanceRepository();
        repository.Seed(first);
        repository.Seed(second);

        var dependencies = CreateDependencies(repository);

        var handler = new GetWorkflowInstancesByStartedByUserIdQueryHandler(
            dependencies.Repository,
            dependencies.SubjectAccess,
            dependencies.CurrentUser);

        var result = await handler.HandleAsync(
            new GetWorkflowInstancesByStartedByUserIdQuery(
                ResearcherId));

        var item = Assert.Single(result);
        Assert.Equal(first.Id, item.Id);
        Assert.Equal(ResearcherId, item.StartedByUserId);
    }

    [Fact]
    public async Task GetByStartedByUserId_ShouldReturnOwnInstances_ForRegularUser()
    {
        var currentUser = CreateResearcher();

        var laboratory = Laboratory.Create(
            "Workflow Test Laboratory",
            $"LAB-{Guid.NewGuid():N}"[..12],
            null,
            new DateTimeOffset(FixedUtc));

        laboratory.AddMember(
            currentUser.UserId!,
            LaboratoryMemberRole.Member,
            new DateTimeOffset(FixedUtc));

        var sample = Sample.Register(
            laboratory.Id,
            $"SMP-{Guid.NewGuid():N}"[..12],
            "Workflow query test sample",
            SampleType.Solid,
            SamplePriority.Normal,
            null,
            null,
            currentUser.UserId!,
            new DateTimeOffset(FixedUtc));

        var ownInstance = CreateInstance(
            startedByUserId: ResearcherId,
            referenceId: sample.Id);

        var repository = new FakeWorkflowInstanceRepository();
        repository.Seed(ownInstance);

        var dependencies = CreateDependencies(
            repository,
            currentUser,
            laboratory,
            sample);

        var handler = new GetWorkflowInstancesByStartedByUserIdQueryHandler(
            dependencies.Repository,
            dependencies.SubjectAccess,
            dependencies.CurrentUser);

        var result = await handler.HandleAsync(
            new GetWorkflowInstancesByStartedByUserIdQuery(
                ResearcherId));

        var item = Assert.Single(result);
        Assert.Equal(ownInstance.Id, item.Id);
    }

    [Fact]
    public async Task GetByStartedByUserId_ShouldReturnEmpty_WhenRequestingAnotherUser()
    {
        var repository = new FakeWorkflowInstanceRepository();

        var dependencies = CreateDependencies(
            repository,
            CreateResearcher());

        var handler = new GetWorkflowInstancesByStartedByUserIdQueryHandler(
            dependencies.Repository,
            dependencies.SubjectAccess,
            dependencies.CurrentUser);

        var result = await handler.HandleAsync(
            new GetWorkflowInstancesByStartedByUserIdQuery(
                "another-user"));

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetById_ShouldAllowUserWithAccessToReferencedSample()
    {
        var currentUser = CreateResearcher();

        var laboratory = Laboratory.Create(
            "Workflow Test Laboratory",
            $"LAB-{Guid.NewGuid():N}"[..12],
            null,
            new DateTimeOffset(FixedUtc));

        laboratory.AddMember(
            currentUser.UserId!,
            LaboratoryMemberRole.Member,
            new DateTimeOffset(FixedUtc));

        var sample = Sample.Register(
            laboratory.Id,
            $"SMP-{Guid.NewGuid():N}"[..12],
            "Workflow query test sample",
            SampleType.Solid,
            SamplePriority.Normal,
            null,
            null,
            currentUser.UserId!,
            new DateTimeOffset(FixedUtc));

        var instance = CreateInstance(
            startedByUserId: ResearcherId,
            referenceId: sample.Id);

        var repository = new FakeWorkflowInstanceRepository();
        repository.Seed(instance);

        var dependencies = CreateDependencies(
            repository,
            currentUser,
            laboratory,
            sample);

        var handler = new GetWorkflowInstanceByIdQueryHandler(
            dependencies.Repository,
            dependencies.SubjectAccess,
            dependencies.CurrentUser);

        var result = await handler.HandleAsync(
            new GetWorkflowInstanceByIdQuery(instance.Id));

        Assert.NotNull(result);
        Assert.Equal(instance.Id, result.Id);
    }

    [Fact]
    public async Task GetById_ShouldReturnNull_WhenUserIsNotMemberOfReferencedSampleLaboratory()
    {
        var currentUser = CreateResearcher();

        var laboratory = Laboratory.Create(
            "Restricted Workflow Laboratory",
            $"LAB-{Guid.NewGuid():N}"[..12],
            null,
            new DateTimeOffset(FixedUtc));

        var sample = Sample.Register(
            laboratory.Id,
            $"SMP-{Guid.NewGuid():N}"[..12],
            "Restricted sample",
            SampleType.Solid,
            SamplePriority.Normal,
            null,
            null,
            currentUser.UserId!,
            new DateTimeOffset(FixedUtc));

        var instance = CreateInstance(
            startedByUserId: ResearcherId,
            referenceId: sample.Id);

        var repository = new FakeWorkflowInstanceRepository();
        repository.Seed(instance);

        var dependencies = CreateDependencies(
            repository,
            currentUser,
            laboratory,
            sample);

        var handler = new GetWorkflowInstanceByIdQueryHandler(
            dependencies.Repository,
            dependencies.SubjectAccess,
            dependencies.CurrentUser);

        var result = await handler.HandleAsync(
            new GetWorkflowInstanceByIdQuery(instance.Id));

        Assert.Null(result);
    }
    [Theory]
    [InlineData("Document")]
    [InlineData("Workflow")]
    public async Task GetById_ShouldReturnNull_ForUnsupportedReferenceTypes(
        string referenceType)
    {
        var currentUser = CreateResearcher();

        var instance = CreateInstance(
            startedByUserId: ResearcherId,
            referenceType: referenceType);

        var repository = new FakeWorkflowInstanceRepository();
        repository.Seed(instance);

        var dependencies = CreateDependencies(
            repository,
            currentUser);

        var handler = new GetWorkflowInstanceByIdQueryHandler(
            dependencies.Repository,
            dependencies.SubjectAccess,
            dependencies.CurrentUser);

        var result = await handler.HandleAsync(
            new GetWorkflowInstanceByIdQuery(instance.Id));

        Assert.Null(result);
    }
    private sealed record WorkflowInstanceQueryHandlerDependencies(
        IWorkflowInstanceRepository Repository,
        LIMS.Application.Approvals.Services.ApprovalSubjectAccess SubjectAccess,
        FakeCurrentUser CurrentUser);

    private sealed class FakeWorkflowInstanceRepository
        : IWorkflowInstanceRepository
    {
        private readonly List<WorkflowInstance> _instances = [];

        public void Seed(WorkflowInstance instance)
        {
            _instances.Add(instance);
        }

        public Task AddAsync(
            WorkflowInstance entity,
            CancellationToken cancellationToken = default)
        {
            _instances.Add(entity);
            return Task.CompletedTask;
        }

        public Task<WorkflowInstance?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                _instances.FirstOrDefault(x => x.Id == id));
        }

        public Task<WorkflowInstance?> GetWithDetailsAsync(
            Guid workflowInstanceId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                _instances.FirstOrDefault(x => x.Id == workflowInstanceId));
        }

        public Task<IReadOnlyCollection<WorkflowInstance>> GetByReferenceAsync(
            string referenceType,
            Guid referenceId,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyCollection<WorkflowInstance> result = _instances
                .Where(x =>
                    x.ReferenceId == referenceId &&
                    string.Equals(
                        x.ReferenceType,
                        referenceType,
                        StringComparison.OrdinalIgnoreCase))
                .ToArray();

            return Task.FromResult(result);
        }

        public Task<IReadOnlyCollection<WorkflowInstance>> GetByDefinitionIdAsync(
            Guid workflowDefinitionId,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyCollection<WorkflowInstance> result = _instances
                .Where(x => x.WorkflowDefinitionId == workflowDefinitionId)
                .ToArray();

            return Task.FromResult(result);
        }

        public Task<IReadOnlyCollection<WorkflowInstance>> GetByStatusAsync(
            WorkflowInstanceStatus status,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyCollection<WorkflowInstance> result = _instances
                .Where(x => x.Status == status)
                .ToArray();

            return Task.FromResult(result);
        }

        public Task<IReadOnlyCollection<WorkflowInstance>> GetByStartedByUserIdAsync(
            string userId,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyCollection<WorkflowInstance> result = _instances
                .Where(x => x.StartedByUserId == userId)
                .ToArray();

            return Task.FromResult(result);
        }

        public void Update(WorkflowInstance entity)
        {
            var index = _instances.FindIndex(x => x.Id == entity.Id);

            if (index >= 0)
                _instances[index] = entity;
        }

        public void Remove(WorkflowInstance entity)
        {
            _instances.Remove(entity);
        }
    }
}






