using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Laboratories.Services;
using LIMS.Application.Laboratories.Interfaces;
using LIMS.Application.Results.DTOs;
using LIMS.Application.Results.Mapping;
using LIMS.Application.Results.Queries;
using LIMS.Application.Results.Repositories;

namespace LIMS.Application.Results.Handlers.Queries;

public sealed class GetAnalysisResultByCodeQueryHandler
    : IQueryHandler<GetAnalysisResultByCodeQuery, AnalysisResultDto?>
{
    private const string ViewAllPermission = "Laboratory.Results.ViewAll";

    private readonly IAnalysisResultRepository _repository;
    private readonly ILaboratoryRepository _laboratoryRepository;
    private readonly ICurrentUser _currentUser;

    public GetAnalysisResultByCodeQueryHandler(
        IAnalysisResultRepository repository,
        ILaboratoryRepository laboratoryRepository,
        ICurrentUser currentUser)
    {
        _repository = repository;
        _laboratoryRepository = laboratoryRepository;
        _currentUser = currentUser;
    }

    public async Task<AnalysisResultDto?> HandleAsync(
        GetAnalysisResultByCodeQuery query,
        CancellationToken cancellationToken = default)
    {
        var canView = await LaboratoryReadAccess.CanViewLaboratoryAsync(
            _currentUser,
            _laboratoryRepository,
            query.LaboratoryId,
            ViewAllPermission,
            cancellationToken);

        if (!canView)
            return null;

        var result = await _repository.GetByCodeAsync(
            query.LaboratoryId,
            query.ResultCode,
            cancellationToken);

        return result is null
            ? null
            : AnalysisResultMapping.ToDto(result);
    }
}
