using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Experiments.Abstractions;
using LIMS.Application.Laboratories.Services;
using LIMS.Application.Laboratories.Interfaces;
using LIMS.Application.Results.DTOs;
using LIMS.Application.Results.Mapping;
using LIMS.Application.Results.Queries;
using LIMS.Application.Results.Repositories;

namespace LIMS.Application.Results.Handlers.Queries;

public sealed class GetAnalysisResultsByExperimentIdQueryHandler
    : IQueryHandler<
        GetAnalysisResultsByExperimentIdQuery,
        IReadOnlyCollection<AnalysisResultDto>>
{
    private const string ViewAllPermission = "Laboratory.Results.ViewAll";

    private readonly IAnalysisResultRepository _repository;
    private readonly IExperimentRepository _experimentRepository;
    private readonly ILaboratoryRepository _laboratoryRepository;
    private readonly ICurrentUser _currentUser;

    public GetAnalysisResultsByExperimentIdQueryHandler(
        IAnalysisResultRepository repository,
        IExperimentRepository experimentRepository,
        ILaboratoryRepository laboratoryRepository,
        ICurrentUser currentUser)
    {
        _repository = repository;
        _experimentRepository = experimentRepository;
        _laboratoryRepository = laboratoryRepository;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyCollection<AnalysisResultDto>> HandleAsync(
        GetAnalysisResultsByExperimentIdQuery query,
        CancellationToken cancellationToken = default)
    {
        var experiment = await _experimentRepository.GetWithDetailsAsync(
            query.ExperimentId,
            cancellationToken);

        if (experiment is null)
            return [];

        var canView = await LaboratoryReadAccess.CanViewLaboratoryAsync(
            _currentUser,
            _laboratoryRepository,
            experiment.LaboratoryId,
            ViewAllPermission,
            cancellationToken);

        if (!canView)
            return [];

        var results = await _repository.GetByExperimentIdAsync(
            query.ExperimentId,
            cancellationToken);

        return results
            .Select(AnalysisResultMapping.ToDto)
            .ToArray();
    }
}
