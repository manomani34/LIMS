using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Experiments.Abstractions;
using LIMS.Application.Experiments.DTOs;
using LIMS.Application.Experiments.Queries;
using LIMS.Application.Laboratories.Interfaces;
using LIMS.Application.Laboratories.Services;

namespace LIMS.Application.Experiments.Handlers;

public sealed class GetExperimentByCodeQueryHandler
    : IQueryHandler<GetExperimentByCodeQuery, ExperimentDto?>
{
    private const string ViewAllPermission =
        "Laboratory.Experiments.ViewAll";

    private readonly IExperimentRepository _repository;
    private readonly ILaboratoryRepository _laboratoryRepository;
    private readonly ICurrentUser _currentUser;

    public GetExperimentByCodeQueryHandler(
        IExperimentRepository repository,
        ILaboratoryRepository laboratoryRepository,
        ICurrentUser currentUser)
    {
        _repository = repository;
        _laboratoryRepository = laboratoryRepository;
        _currentUser = currentUser;
    }

    public async Task<ExperimentDto?> HandleAsync(
        GetExperimentByCodeQuery query,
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
            return null;

        var experiment = await _repository.GetByCodeAsync(
            query.LaboratoryId,
            query.ExperimentCode,
            cancellationToken);

        return experiment?.ToDto();
    }
}
