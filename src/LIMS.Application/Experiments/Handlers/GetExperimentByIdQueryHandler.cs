using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Experiments.Abstractions;
using LIMS.Application.Experiments.DTOs;
using LIMS.Application.Experiments.Queries;
using LIMS.Application.Laboratories.Interfaces;
using LIMS.Application.Laboratories.Services;

namespace LIMS.Application.Experiments.Handlers;

public sealed class GetExperimentByIdQueryHandler
    : IQueryHandler<GetExperimentByIdQuery, ExperimentDetailsDto?>
{
    private const string ViewAllPermission =
        "Laboratory.Experiments.ViewAll";

    private readonly IExperimentRepository _repository;
    private readonly ILaboratoryRepository _laboratoryRepository;
    private readonly ICurrentUser _currentUser;

    public GetExperimentByIdQueryHandler(
        IExperimentRepository repository,
        ILaboratoryRepository laboratoryRepository,
        ICurrentUser currentUser)
    {
        _repository = repository;
        _laboratoryRepository = laboratoryRepository;
        _currentUser = currentUser;
    }

    public async Task<ExperimentDetailsDto?> HandleAsync(
        GetExperimentByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var experiment = await _repository.GetWithDetailsAsync(
            query.ExperimentId,
            cancellationToken);

        if (experiment is null)
            return null;

        var hasAccess = await LaboratoryReadAccess.CanViewLaboratoryAsync(
            _currentUser,
            _laboratoryRepository,
            experiment.LaboratoryId,
            ViewAllPermission,
            cancellationToken);

        if (!hasAccess)
            return null;

        return experiment.ToDetailsDto();
    }
}
