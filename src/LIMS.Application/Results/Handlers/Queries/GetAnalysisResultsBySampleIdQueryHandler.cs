using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Laboratories.Services;
using LIMS.Application.Laboratories.Interfaces;
using LIMS.Application.Results.DTOs;
using LIMS.Application.Results.Mapping;
using LIMS.Application.Results.Queries;
using LIMS.Application.Results.Repositories;
using LIMS.Application.Samples.Interfaces;

namespace LIMS.Application.Results.Handlers.Queries;

public sealed class GetAnalysisResultsBySampleIdQueryHandler
    : IQueryHandler<
        GetAnalysisResultsBySampleIdQuery,
        IReadOnlyCollection<AnalysisResultDto>>
{
    private const string ViewAllPermission = "Laboratory.Results.ViewAll";

    private readonly IAnalysisResultRepository _repository;
    private readonly ISampleRepository _sampleRepository;
    private readonly ILaboratoryRepository _laboratoryRepository;
    private readonly ICurrentUser _currentUser;

    public GetAnalysisResultsBySampleIdQueryHandler(
        IAnalysisResultRepository repository,
        ISampleRepository sampleRepository,
        ILaboratoryRepository laboratoryRepository,
        ICurrentUser currentUser)
    {
        _repository = repository;
        _sampleRepository = sampleRepository;
        _laboratoryRepository = laboratoryRepository;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyCollection<AnalysisResultDto>> HandleAsync(
        GetAnalysisResultsBySampleIdQuery query,
        CancellationToken cancellationToken = default)
    {
        var sample = await _sampleRepository.GetWithDetailsAsync(
            query.SampleId,
            cancellationToken);

        if (sample is null)
            return [];

        var canView = await LaboratoryReadAccess.CanViewLaboratoryAsync(
            _currentUser,
            _laboratoryRepository,
            sample.LaboratoryId,
            ViewAllPermission,
            cancellationToken);

        if (!canView)
            return [];

        var results = await _repository.GetBySampleIdAsync(
            query.SampleId,
            cancellationToken);

        return results
            .Select(AnalysisResultMapping.ToDto)
            .ToArray();
    }
}
