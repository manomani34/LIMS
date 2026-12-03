
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Abstractions.Persistence;
using LIMS.Application.Abstractions.Time;
using LIMS.Application.Requests.Commands;
using LIMS.Application.Requests.Repositories;
using LIMS.Application.Samples.Interfaces;
using LIMS.Domain.Samples.Enums;

namespace LIMS.Application.Requests.Handlers;

public sealed class FulfillSampleRequestCommandHandler
    : ICommandHandler<FulfillSampleRequestCommand, bool>
{
    private readonly ISampleRequestRepository _requestRepository;
    private readonly ISampleRepository _sampleRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public FulfillSampleRequestCommandHandler(
        ISampleRequestRepository requestRepository,
        ISampleRepository sampleRepository,
        IUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        _requestRepository = requestRepository;
        _sampleRepository = sampleRepository;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<bool> HandleAsync(
        FulfillSampleRequestCommand command,
        CancellationToken cancellationToken = default)
    {
        var request = await _requestRepository.GetWithDetailsAsync(
            command.RequestId,
            cancellationToken);

        if (request is null)
            return false;

        var sample = await _sampleRepository.GetByIdAsync(
            command.SampleId,
            cancellationToken);

        if (sample is null)
            return false;

        if (!request.LaboratoryId.HasValue ||
            sample.LaboratoryId != request.LaboratoryId.Value)
        {
            return false;
        }

        if (sample.Status is SampleStatus.Archived or SampleStatus.Rejected)
            return false;

        request.Fulfill(
            command.SampleId,
            _dateTimeProvider.UtcNow.UtcDateTime);

        _requestRepository.Update(request);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }
}
