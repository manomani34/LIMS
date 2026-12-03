using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Laboratories.DTOs;
using LIMS.Application.Laboratories.Interfaces;
using LIMS.Application.Laboratories.Queries;
using LIMS.Application.Laboratories.Services;

namespace LIMS.Application.Laboratories.Handlers;

public sealed class GetLaboratoryByIdQueryHandler
    : IQueryHandler<GetLaboratoryByIdQuery, LaboratoryDetailsDto?>
{
    private readonly ILaboratoryRepository _laboratoryRepository;
    private readonly ICurrentUser _currentUser;

    public GetLaboratoryByIdQueryHandler(
        ILaboratoryRepository laboratoryRepository,
        ICurrentUser currentUser)
    {
        _laboratoryRepository = laboratoryRepository;
        _currentUser = currentUser;
    }

    public async Task<LaboratoryDetailsDto?> HandleAsync(
        GetLaboratoryByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.LaboratoryId == Guid.Empty)
            throw new ArgumentException("Laboratory identifier is required.");

        var laboratory = await _laboratoryRepository.GetWithMembersAsync(
            query.LaboratoryId,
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

        var members = laboratory.Members
            .Select(member => new LaboratoryMemberDto(
                member.Id,
                member.UserId,
                member.Role,
                member.JoinedAt))
            .ToArray();

        return new LaboratoryDetailsDto(
            laboratory.Id,
            laboratory.Name,
            laboratory.Code,
            laboratory.Description,
            laboratory.Status,
            laboratory.CreatedAt,
            laboratory.UpdatedAt,
            members);
    }
}
