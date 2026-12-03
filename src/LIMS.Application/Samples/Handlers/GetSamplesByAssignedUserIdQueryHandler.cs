
using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Laboratories.Interfaces;
using LIMS.Application.Laboratories.Services;
using LIMS.Application.Samples.DTOs;
using LIMS.Application.Samples.Interfaces;
using LIMS.Application.Samples.Queries;

namespace LIMS.Application.Samples.Handlers;

public sealed class GetSamplesByAssignedUserIdQueryHandler
    : IQueryHandler<
        GetSamplesByAssignedUserIdQuery,
        IReadOnlyCollection<SampleDto>>
{
    private readonly ISampleRepository _sampleRepository;
    private readonly ILaboratoryRepository _laboratoryRepository;
    private readonly ICurrentUser _currentUser;

    public GetSamplesByAssignedUserIdQueryHandler(
        ISampleRepository sampleRepository,
        ILaboratoryRepository laboratoryRepository,
        ICurrentUser currentUser)
    {
        _sampleRepository = sampleRepository;
        _laboratoryRepository = laboratoryRepository;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyCollection<SampleDto>> HandleAsync(
        GetSamplesByAssignedUserIdQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (!_currentUser.IsAuthenticated)
            return [];

        var canViewAll = LaboratoryReadAccess.CanViewAll(
            _currentUser,
            "Laboratory.Samples.ViewAll");

        var userId = canViewAll
            ? query.UserId
            : _currentUser.UserId;

        if (string.IsNullOrWhiteSpace(userId))
            return [];

        var samples = await _sampleRepository.GetByAssignedUserIdAsync(
            userId,
            cancellationToken);

        if (canViewAll)
        {
            return samples.Select(ToDto).ToArray();
        }

        var laboratories = await _laboratoryRepository.GetByUserIdAsync(
            userId,
            cancellationToken);

        var accessibleLaboratoryIds = laboratories
            .Select(laboratory => laboratory.Id)
            .ToHashSet();

        return samples
            .Where(sample => accessibleLaboratoryIds.Contains(sample.LaboratoryId))
            .Select(ToDto)
            .ToArray();
    }

    private static SampleDto ToDto(
        LIMS.Domain.Samples.Sample sample)
    {
        return new SampleDto(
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
