using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Experiments.Abstractions;
using LIMS.Application.Experiments.DTOs;
using LIMS.Application.Experiments.Queries;
using LIMS.Application.Laboratories.Interfaces;
using LIMS.Application.Laboratories.Services;

namespace LIMS.Application.Experiments.Handlers;

public sealed class GetExperimentsByAssignedUserIdQueryHandler
    : IQueryHandler<
        GetExperimentsByAssignedUserIdQuery,
        IReadOnlyCollection<ExperimentDto>>
{
    private const string ViewAllPermission =
        "Laboratory.Experiments.ViewAll";

    private readonly IExperimentRepository _repository;
    private readonly ILaboratoryRepository _laboratoryRepository;
    private readonly ICurrentUser _currentUser;

    public GetExperimentsByAssignedUserIdQueryHandler(
        IExperimentRepository repository,
        ILaboratoryRepository laboratoryRepository,
        ICurrentUser currentUser)
    {
        _repository = repository;
        _laboratoryRepository = laboratoryRepository;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyCollection<ExperimentDto>> HandleAsync(
        GetExperimentsByAssignedUserIdQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (!_currentUser.IsAuthenticated ||
            string.IsNullOrWhiteSpace(_currentUser.UserId))
        {
            return [];
        }

        var canViewAll = LaboratoryReadAccess.CanViewAll(
            _currentUser,
            ViewAllPermission);

        var targetUserId = canViewAll
            ? query.UserId
            : _currentUser.UserId;

        if (string.IsNullOrWhiteSpace(targetUserId))
            return [];

        var experiments = await _repository.GetByAssignedUserIdAsync(
            targetUserId,
            cancellationToken);

        if (canViewAll)
            return experiments.Select(x => x.ToDto()).ToArray();

        var laboratories = await _laboratoryRepository.GetByUserIdAsync(
            _currentUser.UserId,
            cancellationToken);

        var accessibleLaboratoryIds = laboratories
            .Select(x => x.Id)
            .ToHashSet();

        return experiments
            .Where(x => accessibleLaboratoryIds.Contains(x.LaboratoryId))
            .Select(x => x.ToDto())
            .ToArray();
    }
}
