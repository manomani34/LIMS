
using LIMS.Application.Abstractions.Persistence;
using LIMS.Application.Abstractions.Time;
using LIMS.Application.Requests.Commands;
using LIMS.Application.Requests.Handlers;
using LIMS.Application.Requests.Repositories;
using LIMS.Application.Samples.Interfaces;
using LIMS.Domain.Requests;
using LIMS.Domain.Requests.Enums;
using LIMS.Domain.Samples;
using LIMS.Domain.Samples.Enums;

namespace LIMS.UnitTests.Application.Requests;

public sealed class FulfillSampleRequestCommandHandlerTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 11, 6, 12, 0, 0, TimeSpan.Zero);

    private static readonly Guid LaboratoryId =
        Guid.NewGuid();

    [Fact]
    public async Task HandleAsync_ShouldFulfillRequest_WhenSampleIsValid()
    {
        var request = CreateApprovedRequest(LaboratoryId);
        var sample = CreateSample(LaboratoryId);

        var requestRepository = new FakeSampleRequestRepository(request);
        var sampleRepository = new FakeSampleRepository(sample);
        var unitOfWork = new FakeUnitOfWork();

        var handler = CreateHandler(
            requestRepository,
            sampleRepository,
            unitOfWork);

        var result = await handler.HandleAsync(
            new FulfillSampleRequestCommand(request.Id, sample.Id));

        Assert.True(result);
        Assert.Equal(SampleRequestStatus.Fulfilled, request.Status);
        Assert.Equal(sample.Id, request.CreatedSampleId);
        Assert.True(requestRepository.UpdateCalled);
        Assert.Equal(1, unitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task HandleAsync_ShouldReturnFalse_WhenRequestDoesNotExist()
    {
        var requestRepository = new FakeSampleRequestRepository(null);
        var sampleRepository = new FakeSampleRepository(null);
        var unitOfWork = new FakeUnitOfWork();

        var handler = CreateHandler(
            requestRepository,
            sampleRepository,
            unitOfWork);

        var result = await handler.HandleAsync(
            new FulfillSampleRequestCommand(Guid.NewGuid(), Guid.NewGuid()));

        Assert.False(result);
        Assert.False(requestRepository.UpdateCalled);
        Assert.Equal(0, unitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task HandleAsync_ShouldReturnFalse_WhenSampleDoesNotExist()
    {
        var request = CreateApprovedRequest(LaboratoryId);

        var requestRepository = new FakeSampleRequestRepository(request);
        var sampleRepository = new FakeSampleRepository(null);
        var unitOfWork = new FakeUnitOfWork();

        var handler = CreateHandler(
            requestRepository,
            sampleRepository,
            unitOfWork);

        var result = await handler.HandleAsync(
            new FulfillSampleRequestCommand(request.Id, Guid.NewGuid()));

        Assert.False(result);
        Assert.False(requestRepository.UpdateCalled);
        Assert.Equal(0, unitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task HandleAsync_ShouldReturnFalse_WhenSampleBelongsToAnotherLaboratory()
    {
        var request = CreateApprovedRequest(LaboratoryId);
        var sample = CreateSample(Guid.NewGuid());

        var requestRepository = new FakeSampleRequestRepository(request);
        var sampleRepository = new FakeSampleRepository(sample);
        var unitOfWork = new FakeUnitOfWork();

        var handler = CreateHandler(
            requestRepository,
            sampleRepository,
            unitOfWork);

        var result = await handler.HandleAsync(
            new FulfillSampleRequestCommand(request.Id, sample.Id));

        Assert.False(result);
        Assert.Equal(SampleRequestStatus.Approved, request.Status);
        Assert.False(requestRepository.UpdateCalled);
        Assert.Equal(0, unitOfWork.SaveChangesCalls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HandleAsync_ShouldReturnFalse_WhenSampleIsRejectedOrArchived(
        bool archiveSample)
    {
        var request = CreateApprovedRequest(LaboratoryId);
        var sample = CreateSample(LaboratoryId);

        sample.Reject("Rejected for testing.", Now);

        if (archiveSample)
            sample.Archive(Now.AddMinutes(1));

        var requestRepository = new FakeSampleRequestRepository(request);
        var sampleRepository = new FakeSampleRepository(sample);
        var unitOfWork = new FakeUnitOfWork();

        var handler = CreateHandler(
            requestRepository,
            sampleRepository,
            unitOfWork);

        var result = await handler.HandleAsync(
            new FulfillSampleRequestCommand(request.Id, sample.Id));

        Assert.False(result);
        Assert.Equal(SampleRequestStatus.Approved, request.Status);
        Assert.False(requestRepository.UpdateCalled);
        Assert.Equal(0, unitOfWork.SaveChangesCalls);
    }

    private static FulfillSampleRequestCommandHandler CreateHandler(
        ISampleRequestRepository requestRepository,
        ISampleRepository sampleRepository,
        IUnitOfWork unitOfWork)
    {
        return new FulfillSampleRequestCommandHandler(
            requestRepository,
            sampleRepository,
            unitOfWork,
            new FakeDateTimeProvider());
    }

    private static SampleRequest CreateApprovedRequest(Guid laboratoryId)
    {
        var request = SampleRequest.Create(
            "REQ-FULFILL-001",
            "NMR Analysis",
            null,
            "Saffron",
            null,
            SampleType.Powder,
            "Farm A",
            "requester-001",
            SampleRequestPriority.High,
            Now.UtcDateTime);

        request.Submit("requester-001", Now.UtcDateTime.AddMinutes(1));

        request.StartReview("reviewer-001", Now.UtcDateTime.AddMinutes(2));

        request.Approve(
            "reviewer-001",
            laboratoryId,
            "Approved",
            Now.UtcDateTime.AddMinutes(3));

        return request;
    }

    private static Sample CreateSample(Guid laboratoryId)
    {
        return Sample.Register(
            laboratoryId,
            "SMP-FULFILL-001",
            "Test Sample",
            SampleType.Solid,
            SamplePriority.Normal,
            null,
            null,
            "user-001",
            Now);
    }

    private sealed class FakeDateTimeProvider : IDateTimeProvider
    {
        public DateTimeOffset UtcNow => Now;
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int SaveChangesCalls { get; private set; }

        public Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default)
        {
            SaveChangesCalls++;
            return Task.FromResult(1);
        }
    }

    private sealed class FakeSampleRequestRepository
        : ISampleRequestRepository
    {
        private readonly SampleRequest? _request;

        public FakeSampleRequestRepository(SampleRequest? request)
        {
            _request = request;
        }

        public bool UpdateCalled { get; private set; }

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

        public void Update(SampleRequest entity)
        {
            UpdateCalled = true;
        }

        public Task AddAsync(
            SampleRequest entity,
            CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public void Remove(SampleRequest entity)
        {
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
            => Task.FromResult<IReadOnlyCollection<SampleRequest>>(
                Array.Empty<SampleRequest>());

        public Task<IReadOnlyCollection<SampleRequest>> GetByLaboratoryIdAsync(
            Guid laboratoryId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyCollection<SampleRequest>>(
                Array.Empty<SampleRequest>());

        public Task<IReadOnlyCollection<SampleRequest>> GetByStatusAsync(
            SampleRequestStatus status,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyCollection<SampleRequest>>(
                Array.Empty<SampleRequest>());

        public Task<IReadOnlyCollection<SampleRequest>> GetPendingReviewAsync(
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyCollection<SampleRequest>>(
                Array.Empty<SampleRequest>());
    }

    private sealed class FakeSampleRepository : ISampleRepository
    {
        private readonly Sample? _sample;

        public FakeSampleRepository(Sample? sample)
        {
            _sample = sample;
        }

        public Task<Sample?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                _sample?.Id == id ? _sample : null);
        }

        public Task<Sample?> GetWithDetailsAsync(
            Guid sampleId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                _sample?.Id == sampleId ? _sample : null);
        }

        public void Update(Sample entity)
        {
        }

        public Task AddAsync(
            Sample entity,
            CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public void Remove(Sample entity)
        {
        }

        public Task<bool> ExistsByCodeAsync(
            Guid laboratoryId,
            string sampleCode,
            CancellationToken cancellationToken = default)
            => Task.FromResult(false);

        public Task<Sample?> GetByCodeAsync(
            Guid laboratoryId,
            string sampleCode,
            CancellationToken cancellationToken = default)
            => Task.FromResult<Sample?>(null);

        public Task<IReadOnlyCollection<Sample>> GetByLaboratoryIdAsync(
            Guid laboratoryId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyCollection<Sample>>(
                Array.Empty<Sample>());

        public Task<IReadOnlyCollection<Sample>> GetByAssignedUserIdAsync(
            string userId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyCollection<Sample>>(
                Array.Empty<Sample>());
    }
}
