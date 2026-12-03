using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Laboratories.Services;
using LIMS.Application.Laboratories.Interfaces;
using LIMS.Application.Results.DTOs;
using LIMS.Application.Results.Mapping;
using LIMS.Application.Results.Queries;
using LIMS.Application.Results.Repositories;

namespace LIMS.Application.Results.Handlers.Queries;

public sealed class GetAnalysisResultsByStatusQueryHandler
    : IQueryHandler<
        GetAnalysisResultsByStatusQuery,
        IReadOnlyCollection<AnalysisResultDto>>
{
    private const string ViewAllPermission = "Laboratory.Results.ViewAll";

    private readonly IAnalysisResultRepository _repository;
    private readonly ILaboratoryRepository _laboratoryRepository;
    private readonly ICurrentUser _currentUser;

    public GetAnalysisResultsByStatusQueryHandler(
        IAnalysisResultRepository repository,
        ILaboratoryRepository laboratoryRepository,
        ICurrentUser currentUser)
    {
        _repository = repository;
        _laboratoryRepository = laboratoryRepository;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyCollection<AnalysisResultDto>> HandleAsync(
        GetAnalysisResultsByStatusQuery query,
        CancellationToken cancellationToken = default)
    {
        var canView = await LaboratoryReadAccess.CanViewLaboratoryAsync(
            _currentUser,
            _laboratoryRepository,
            query.LaboratoryId,
            ViewAllPermission,
            cancellationToken);

        if (!canView)
            return [];

        var results = await _repository.GetByStatusAsync(
            query.LaboratoryId,
            query.Status,
            cancellationToken);

        return results
            .Select(AnalysisResultMapping.ToDto)
            .ToArray();
    }
}
