using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Laboratories.Services;
using LIMS.Application.Laboratories.Interfaces;
using LIMS.Application.Results.DTOs;
using LIMS.Application.Results.Mapping;
using LIMS.Application.Results.Queries;
using LIMS.Application.Results.Repositories;

namespace LIMS.Application.Results.Handlers.Queries;

public sealed class GetAnalysisResultByIdQueryHandler
    : IQueryHandler<GetAnalysisResultByIdQuery, AnalysisResultDetailsDto?>
{
    private const string ViewAllPermission = "Laboratory.Results.ViewAll";

    private readonly IAnalysisResultRepository _repository;
    private readonly ILaboratoryRepository _laboratoryRepository;
    private readonly ICurrentUser _currentUser;

    public GetAnalysisResultByIdQueryHandler(
        IAnalysisResultRepository repository,
        ILaboratoryRepository laboratoryRepository,
        ICurrentUser currentUser)
    {
        _repository = repository;
        _laboratoryRepository = laboratoryRepository;
        _currentUser = currentUser;
    }

    public async Task<AnalysisResultDetailsDto?> HandleAsync(
        GetAnalysisResultByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        var result = await _repository.GetWithDetailsAsync(
            query.ResultId,
            cancellationToken);

        if (result is null)
            return null;

        var canView = await LaboratoryReadAccess.CanViewLaboratoryAsync(
            _currentUser,
            _laboratoryRepository,
            result.LaboratoryId,
            ViewAllPermission,
            cancellationToken);

        if (!canView)
            return null;

        return AnalysisResultMapping.ToDetailsDto(result);
    }
}
