using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Laboratories.DTOs;
using LIMS.Application.Laboratories.Interfaces;
using LIMS.Application.Laboratories.Queries;
using LIMS.Application.Laboratories.Services;

namespace LIMS.Application.Laboratories.Handlers;

public sealed class GetLaboratoryByCodeQueryHandler
    : IQueryHandler<GetLaboratoryByCodeQuery, LaboratoryDto?>
{
    private readonly ILaboratoryRepository _laboratoryRepository;
    private readonly ICurrentUser _currentUser;

    public GetLaboratoryByCodeQueryHandler(
        ILaboratoryRepository laboratoryRepository,
        ICurrentUser currentUser)
    {
        _laboratoryRepository = laboratoryRepository;
        _currentUser = currentUser;
    }

    public async Task<LaboratoryDto?> HandleAsync(
        GetLaboratoryByCodeQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (string.IsNullOrWhiteSpace(query.Code))
            throw new ArgumentException("Laboratory code is required.");

        var laboratory = await _laboratoryRepository.GetByCodeAsync(
            query.Code.Trim(),
            cancellationToken);

        if (laboratory is null)
            return null;

        var hasAccess = await LaboratoryReadAccess.CanViewLaboratoryAsync(
            _currentUser,
            _laboratoryRepository,
            laboratory.Id,
            "Laboratory.Laboratories.ViewAll",
            cancellationToken);

        if (!hasAccess)
            return null;

        var laboratoryWithMembers =
            await _laboratoryRepository.GetWithMembersAsync(
                laboratory.Id,
                cancellationToken);

        if (laboratoryWithMembers is null)
            return null;

        return new LaboratoryDto(
            laboratoryWithMembers.Id,
            laboratoryWithMembers.Name,
            laboratoryWithMembers.Code,
            laboratoryWithMembers.Description,
            laboratoryWithMembers.Status,
            laboratoryWithMembers.CreatedAt,
            laboratoryWithMembers.UpdatedAt,
            laboratoryWithMembers.Members.Count);
    }
}
