using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Laboratories.Interfaces;
using LIMS.Application.Laboratories.Services;
using LIMS.Application.Samples.DTOs;
using LIMS.Application.Samples.Interfaces;
using LIMS.Application.Samples.Queries;

namespace LIMS.Application.Samples.Handlers;

public sealed class GetSampleByIdQueryHandler
    : IQueryHandler<GetSampleByIdQuery, SampleDetailsDto?>
{
    private readonly ISampleRepository _sampleRepository;
    private readonly ILaboratoryRepository _laboratoryRepository;
    private readonly ICurrentUser _currentUser;

    public GetSampleByIdQueryHandler(
        ISampleRepository sampleRepository,
        ILaboratoryRepository laboratoryRepository,
        ICurrentUser currentUser)
    {
        _sampleRepository = sampleRepository;
        _laboratoryRepository = laboratoryRepository;
        _currentUser = currentUser;
    }

    public async Task<SampleDetailsDto?> HandleAsync(
        GetSampleByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var sample = await _sampleRepository.GetWithDetailsAsync(
            query.SampleId,
            cancellationToken);

        if (sample is null)
            return null;

        var hasAccess = await LaboratoryReadAccess.CanViewLaboratoryAsync(
            _currentUser,
            _laboratoryRepository,
            sample.LaboratoryId,
            "Laboratory.Samples.ViewAll",
            cancellationToken);

        if (!hasAccess)
            return null;

        return new SampleDetailsDto(
            sample.Id,
            sample.LaboratoryId,
            sample.SampleCode,
            sample.Name,
            sample.Description,
            sample.RejectionReason,
            sample.Type,
            sample.Status,
            sample.Priority,
            sample.Source,
            sample.AssignedToUserId,
            sample.RegisteredByUserId,
            sample.RegisteredAt,
            sample.ReceivedAt,
            sample.UpdatedAt,
            sample.ArchivedAt);
    }
}
