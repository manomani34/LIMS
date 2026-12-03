using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Experiments.Abstractions;
using LIMS.Application.Experiments.DTOs;
using LIMS.Application.Experiments.Queries;
using LIMS.Application.Laboratories.Interfaces;
using LIMS.Application.Laboratories.Services;
using LIMS.Application.Samples.Interfaces;

namespace LIMS.Application.Experiments.Handlers;

public sealed class GetExperimentsBySampleIdQueryHandler
    : IQueryHandler<
        GetExperimentsBySampleIdQuery,
        IReadOnlyCollection<ExperimentDto>>
{
    private const string ViewAllPermission =
        "Laboratory.Experiments.ViewAll";

    private readonly IExperimentRepository _repository;
    private readonly ISampleRepository _sampleRepository;
    private readonly ILaboratoryRepository _laboratoryRepository;
    private readonly ICurrentUser _currentUser;

    public GetExperimentsBySampleIdQueryHandler(
        IExperimentRepository repository,
        ISampleRepository sampleRepository,
        ILaboratoryRepository laboratoryRepository,
        ICurrentUser currentUser)
    {
        _repository = repository;
        _sampleRepository = sampleRepository;
        _laboratoryRepository = laboratoryRepository;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyCollection<ExperimentDto>> HandleAsync(
        GetExperimentsBySampleIdQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var sample = await _sampleRepository.GetByIdAsync(
            query.SampleId,
            cancellationToken);

        if (sample is null)
            return [];

        var hasAccess = await LaboratoryReadAccess.CanViewLaboratoryAsync(
            _currentUser,
            _laboratoryRepository,
            sample.LaboratoryId,
            ViewAllPermission,
            cancellationToken);

        if (!hasAccess)
            return [];

        var experiments = await _repository.GetBySampleIdAsync(
            query.SampleId,
            cancellationToken);

        return experiments.Select(x => x.ToDto()).ToArray();
    }
}
