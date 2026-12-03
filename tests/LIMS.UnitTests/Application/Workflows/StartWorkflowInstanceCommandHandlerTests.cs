using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Persistence;
using LIMS.Application.Approvals.Services;
using LIMS.Application.Experiments.Abstractions;
using LIMS.Application.Laboratories.Interfaces;
using LIMS.Application.Protocols.Abstractions;
using LIMS.Application.Requests.Repositories;
using LIMS.Application.Results.Repositories;
using LIMS.Application.Samples.Interfaces;
using LIMS.Application.Workflows.Abstractions;
using LIMS.Application.Workflows.Commands;
using LIMS.Application.Workflows.Handlers;
using LIMS.Domain.Approvals.Enums;
using LIMS.Domain.Requests;
using LIMS.Domain.Requests.Enums;
using LIMS.Domain.Samples.Enums;
using LIMS.Domain.Workflows;
using LIMS.Domain.Workflows.Enums;
using LIMS.UnitTests.Application.Access.Fakes;
using Xunit;

namespace LIMS.UnitTests.Application.Workflows;

public sealed class StartWorkflowInstanceCommandHandlerTests
{
    private static readonly DateTimeOffset FixedUtc =
        new(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);

    private const string UserId = "requester-001";

    private static readonly Guid ReferenceId = Guid.NewGuid();

    private static readonly Guid DefinitionId = Guid.NewGuid();

    [Fact]
    public async Task HandleAsync_ShouldStartInstanceAndSaveChanges_WhenRequestIsValid()
    {
        var user = CreateAuthenticatedUser();
        var definition = CreateActiveDefinition();

        var definitionRepository = new FakeWorkflowDefinitionRepository();
        definitionRepository.Seed(definition);

        var instanceRepository = new FakeWorkflowInstanceRepository();
        var unitOfWork = new FakeUnitOfWork();

        var requestRepository = new FakeSampleRequestRepository(
            CreateSampleRequest(UserId));

        var handler = CreateHandler(
            definitionRepository,
            instanceRepository,
            requestRepository,
            user,
            unitOfWork);

        var command = CreateCommand(
            referenceType: "SampleRequest",
            referenceId: requestRepository.RequestId,
            workflowDefinitionId: definition.Id);

        var result = await handler.HandleAsync(command);

        Assert.NotEqual(Guid.Empty, result);

        var instance = Assert.Single(instanceRepository.Instances);

        Assert.Equal(result, instance.Id);
        Assert.Equal(definition.Id, instance.WorkflowDefinitionId);
        Assert.Equal("SampleRequest", instance.ReferenceType);
        Assert.Equal(requestRepository.RequestId, instance.ReferenceId);
        Assert.Equal(UserId, instance.StartedByUserId);
        Assert.Equal(FixedUtc.UtcDateTime, instance.StartedAt);
        Assert.Equal(1, instanceRepository.AddCallCount);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowUnauthorizedAccessException_WhenUserIsNotAuthenticated()
    {
        var user = CreateAuthenticatedUser();
        user.IsAuthenticated = false;

        var handler = CreateHandler(currentUser: user);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(CreateCommand()));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowUnauthorizedAccessException_WhenUserIdIsEmpty()
    {
        var user = CreateAuthenticatedUser();
        user.UserId = " ";

        var handler = CreateHandler(currentUser: user);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(CreateCommand()));
    }

    [Theory]
    [InlineData("")]
    [InlineData("InvalidType")]
    [InlineData("Workflow")]
    [InlineData("Document")]
    public async Task HandleAsync_ShouldThrowArgumentException_WhenReferenceTypeIsInvalid(
        string referenceType)
    {
        var handler = CreateHandler();

        var command = CreateCommand(referenceType: referenceType);

        await Assert.ThrowsAsync<ArgumentException>(
            () => handler.HandleAsync(command));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowArgumentException_WhenReferenceIdIsEmpty()
    {
        var handler = CreateHandler();

        var command = CreateCommand(referenceId: Guid.Empty);

        await Assert.ThrowsAsync<ArgumentException>(
            () => handler.HandleAsync(command));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowUnauthorizedAccessException_WhenUserCannotAccessReference()
    {
        var requestRepository = new FakeSampleRequestRepository(null);

        var handler = CreateHandler(
            requestRepository: requestRepository);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(
                CreateCommand(referenceType: "SampleRequest")));
    }

    [Fact]
    public async Task HandleAsync_ShouldThrowKeyNotFoundException_WhenDefinitionDoesNotExist()
    {
        var definitionRepository = new FakeWorkflowDefinitionRepository();

        var requestRepository = new FakeSampleRequestRepository(
            CreateSampleRequest(UserId));

        var handler = CreateHandler(
            definitionRepository: definitionRepository,
            requestRepository: requestRepository);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => handler.HandleAsync(CreateCommand(
                referenceType: "SampleRequest",
                referenceId: requestRepository.RequestId)));
    }

    [Theory]
    [InlineData(WorkflowDefinitionStatus.Draft)]
    [InlineData(WorkflowDefinitionStatus.Deprecated)]
    [InlineData(WorkflowDefinitionStatus.Archived)]
    public async Task HandleAsync_ShouldThrowInvalidOperationException_WhenDefinitionIsNotActive(
        WorkflowDefinitionStatus status)
    {
        var definition = CreateDefinitionWithStatus(status);

        var definitionRepository = new FakeWorkflowDefinitionRepository();
        definitionRepository.Seed(definition);

        var requestRepository = new FakeSampleRequestRepository(
            CreateSampleRequest(UserId));

        var handler = CreateHandler(
            definitionRepository: definitionRepository,
            requestRepository: requestRepository);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.HandleAsync(CreateCommand(
                referenceType: "SampleRequest",
                referenceId: requestRepository.RequestId,
                workflowDefinitionId: definition.Id)));
    }

    [Fact]
    public async Task HandleAsync_ShouldNotSaveChanges_WhenReferenceAccessIsDenied()
    {
        var unitOfWork = new FakeUnitOfWork();
        var instanceRepository = new FakeWorkflowInstanceRepository();

        var handler = CreateHandler(
            instanceRepository: instanceRepository,
            requestRepository: new FakeSampleRequestRepository(null),
            unitOfWork: unitOfWork);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(
                CreateCommand(referenceType: "SampleRequest")));

        Assert.Empty(instanceRepository.Instances);
        Assert.Equal(0, instanceRepository.AddCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    private static StartWorkflowInstanceCommand CreateCommand(
        string referenceType = "Sample",
        Guid? referenceId = null,
        Guid? workflowDefinitionId = null)
    {
        return new StartWorkflowInstanceCommand(
            workflowDefinitionId ?? DefinitionId,
            referenceType,
            referenceId ?? ReferenceId);
    }

    private static FakeCurrentUser CreateAuthenticatedUser()
    {
        return new FakeCurrentUser
        {
            UserId = UserId,
            IsAuthenticated = true,
            Roles = [],
            Permissions = []
        };
    }

    private static WorkflowDefinition CreateActiveDefinition()
    {
        var definition = WorkflowDefinition.Create(
            "SAMPLE_REVIEW",
            "Sample Review",
            "Sample review workflow",
            "creator-001",
            1,
            FixedUtc.UtcDateTime);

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
            FixedUtc.UtcDateTime);

        definition.AddStep(
            2,
            "FINAL_APPROVAL",
            "Final Approval",
            null,
            WorkflowStepType.Approval,
            true,
            true,
            48,
            "Admin",
            FixedUtc.UtcDateTime);

        definition.Activate(FixedUtc.UtcDateTime.AddMinutes(1));

        return definition;
    }

    private static WorkflowDefinition CreateDefinitionWithStatus(
        WorkflowDefinitionStatus status)
    {
        var definition = WorkflowDefinition.Create(
            "SAMPLE_REVIEW",
            "Sample Review",
            null,
            "creator-001",
            1,
            FixedUtc.UtcDateTime);

        if (status == WorkflowDefinitionStatus.Draft)
            return definition;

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
            FixedUtc.UtcDateTime);

        definition.Activate(FixedUtc.UtcDateTime.AddMinutes(1));

        if (status == WorkflowDefinitionStatus.Deprecated)
        {
            definition.Deprecate(FixedUtc.UtcDateTime.AddMinutes(2));
        }
        else if (status == WorkflowDefinitionStatus.Archived)
        {
            definition.Deprecate(FixedUtc.UtcDateTime.AddMinutes(2));
            definition.Archive(FixedUtc.UtcDateTime.AddMinutes(3));
        }

        return definition;
    }

    private static SampleRequest CreateSampleRequest(string requestedByUserId)
    {
        return SampleRequest.Create(
            "REQ-WORKFLOW-001",
            "NMR Analysis",
            null,
            "Saffron",
            null,
            SampleType.Powder,
            "Farm A",
            requestedByUserId,
            SampleRequestPriority.High,
            FixedUtc.UtcDateTime);
    }

    private static StartWorkflowInstanceCommandHandler CreateHandler(
        FakeWorkflowDefinitionRepository? definitionRepository = null,
        FakeWorkflowInstanceRepository? instanceRepository = null,
        FakeSampleRequestRepository? requestRepository = null,
        FakeCurrentUser? currentUser = null,
        FakeUnitOfWork? unitOfWork = null)
    {
        var user = currentUser ?? CreateAuthenticatedUser();

        var workflowInstanceRepository =
            instanceRepository ?? new FakeWorkflowInstanceRepository();

        var sampleRequestRepository =
            requestRepository ?? new FakeSampleRequestRepository(
                CreateSampleRequest(UserId));

        var laboratoryRepository = new FakeLaboratoryRepository();
        var sampleRepository = new FakeSampleRepository();

        var experimentRepository =
            new FakeSampleRepository.FakeExperimentRepository();

        var protocolRepository = new FakeProtocolRepository();
        var resultRepository = new FakeAnalysisResultRepository();

        var subjectAccess = new ApprovalSubjectAccess(
            user,
            laboratoryRepository,
            sampleRepository,
            experimentRepository,
            protocolRepository,
            resultRepository,
            sampleRequestRepository,
            workflowInstanceRepository);

        return new StartWorkflowInstanceCommandHandler(
            definitionRepository ?? CreateSeededDefinitionRepository(),
            workflowInstanceRepository,
            subjectAccess,
            user,
            unitOfWork ?? new FakeUnitOfWork(),
            new FakeDateTimeProvider { UtcNow = FixedUtc });
    }

    private static FakeWorkflowDefinitionRepository CreateSeededDefinitionRepository()
    {
        var repository = new FakeWorkflowDefinitionRepository();
        repository.Seed(CreateActiveDefinition());

        return repository;
    }

    private sealed class FakeSampleRequestRepository
        : ISampleRequestRepository
    {
        private readonly SampleRequest? _request;

        public Guid? RequestId => _request?.Id;

        public FakeSampleRequestRepository(SampleRequest? request)
        {
            _request = request;
        }

        public Task<SampleRequest?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                _request?.Id == id ? _request : null);
        }

        public Task<SampleRequest?> GetWithDetailsAsync(
            Guid requestId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                _request?.Id == requestId ? _request : null);
        }

        public Task<bool> ExistsByCodeAsync(
            string requestCode,
            CancellationToken cancellationToken = default)
            => Task.FromResult(false);

        public Task<SampleRequest?> GetByCodeAsync(
            string requestCode,
            CancellationToken cancellationToken = default)
            => Task.FromResult<SampleRequest?>(null);

        public Task<IReadOnlyCollection<SampleRequest>> GetByRequesterAsync(
            string requestedByUserId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyCollection<SampleRequest>>([]);

        public Task<IReadOnlyCollection<SampleRequest>> GetByLaboratoryIdAsync(
            Guid laboratoryId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyCollection<SampleRequest>>([]);

        public Task<IReadOnlyCollection<SampleRequest>> GetByStatusAsync(
            SampleRequestStatus status,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyCollection<SampleRequest>>([]);

        public Task<IReadOnlyCollection<SampleRequest>> GetPendingReviewAsync(
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyCollection<SampleRequest>>([]);

        public Task AddAsync(
            SampleRequest entity,
            CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public void Update(SampleRequest entity) { }

        public void Remove(SampleRequest entity) { }
    }

    private sealed class FakeWorkflowInstanceRepository
        : IWorkflowInstanceRepository
    {
        private readonly List<WorkflowInstance> _instances = [];

        public IReadOnlyCollection<WorkflowInstance> Instances =>
            _instances.AsReadOnly();

        public int AddCallCount { get; private set; }

        public Task AddAsync(
            WorkflowInstance entity,
            CancellationToken cancellationToken = default)
        {
            AddCallCount++;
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
                .Where(x => string.Equals(
                    x.StartedByUserId,
                    userId,
                    StringComparison.OrdinalIgnoreCase))
                .ToArray();

            return Task.FromResult(result);
        }

        public void Update(WorkflowInstance entity) { }

        public void Remove(WorkflowInstance entity)
        {
            _instances.Remove(entity);
        }
    }
}

