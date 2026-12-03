using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Laboratories.Interfaces;
using LIMS.Application.Laboratories.Services;
using LIMS.Application.Samples.DTOs;
using LIMS.Application.Samples.Interfaces;
using LIMS.Application.Samples.Queries;

namespace LIMS.Application.Samples.Handlers;

public sealed class GetSamplesByLaboratoryIdQueryHandler
    : IQueryHandler<GetSamplesByLaboratoryIdQuery, IReadOnlyCollection<SampleDto>>
{
    private readonly ISampleRepository _sampleRepository;
    private readonly ILaboratoryRepository _laboratoryRepository;
    private readonly ICurrentUser _currentUser;

    public GetSamplesByLaboratoryIdQueryHandler(
        ISampleRepository sampleRepository,
        ILaboratoryRepository laboratoryRepository,
        ICurrentUser currentUser)
    {
        _sampleRepository = sampleRepository;
        _laboratoryRepository = laboratoryRepository;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyCollection<SampleDto>> HandleAsync(
        GetSamplesByLaboratoryIdQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var hasAccess = await LaboratoryReadAccess.CanViewLaboratoryAsync(
            _currentUser,
            _laboratoryRepository,
            query.LaboratoryId,
            "Laboratory.Samples.ViewAll",
            cancellationToken);

        if (!hasAccess)
            return [];

        var samples = await _sampleRepository.GetByLaboratoryIdAsync(
            query.LaboratoryId,
            cancellationToken);

        return samples.Select(sample => new SampleDto(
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
            sample.ArchivedAt)).ToArray();
    }
}
