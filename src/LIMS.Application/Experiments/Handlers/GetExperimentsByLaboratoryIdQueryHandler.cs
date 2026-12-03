using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Experiments.Abstractions;
using LIMS.Application.Experiments.DTOs;
using LIMS.Application.Experiments.Queries;
using LIMS.Application.Laboratories.Interfaces;
using LIMS.Application.Laboratories.Services;

namespace LIMS.Application.Experiments.Handlers;

public sealed class GetExperimentsByLaboratoryIdQueryHandler
    : IQueryHandler<
        GetExperimentsByLaboratoryIdQuery,
        IReadOnlyCollection<ExperimentDto>>
{
    private const string ViewAllPermission =
        "Laboratory.Experiments.ViewAll";

    private readonly IExperimentRepository _repository;
    private readonly ILaboratoryRepository _laboratoryRepository;
    private readonly ICurrentUser _currentUser;

    public GetExperimentsByLaboratoryIdQueryHandler(
        IExperimentRepository repository,
        ILaboratoryRepository laboratoryRepository,
        ICurrentUser currentUser)
    {
        _repository = repository;
        _laboratoryRepository = laboratoryRepository;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyCollection<ExperimentDto>> HandleAsync(
        GetExperimentsByLaboratoryIdQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var hasAccess = await LaboratoryReadAccess.CanViewLaboratoryAsync(
            _currentUser,
            _laboratoryRepository,
            query.LaboratoryId,
            ViewAllPermission,
            cancellationToken);

        if (!hasAccess)
            return [];

        var experiments = await _repository.GetByLaboratoryIdAsync(
            query.LaboratoryId,
            cancellationToken);

        return experiments.Select(x => x.ToDto()).ToArray();
    }
}
