
using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Laboratories.DTOs;
using LIMS.Application.Laboratories.Interfaces;
using LIMS.Application.Laboratories.Queries;
using LIMS.Application.Laboratories.Services;

namespace LIMS.Application.Laboratories.Handlers;

public sealed class GetAllLaboratoriesQueryHandler
    : IQueryHandler<
        GetAllLaboratoriesQuery,
        IReadOnlyCollection<LaboratoryDto>>
{
    private const string ViewAllPermission =
        "Laboratory.Laboratories.ViewAll";

    private readonly ILaboratoryRepository _laboratoryRepository;
    private readonly ICurrentUser _currentUser;

    public GetAllLaboratoriesQueryHandler(
        ILaboratoryRepository laboratoryRepository,
        ICurrentUser currentUser)
    {
        _laboratoryRepository = laboratoryRepository;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyCollection<LaboratoryDto>> HandleAsync(
        GetAllLaboratoriesQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (!_currentUser.IsAuthenticated)
            return [];

        if (!_currentUser.Permissions.Contains(
                ViewAllPermission,
                StringComparer.Ordinal))
        {
            return [];
        }

        IReadOnlyCollection<Domain.Laboratories.Laboratory> laboratories;

        if (LaboratoryReadAccess.CanViewAll(
                _currentUser,
                ViewAllPermission))
        {
            laboratories = await _laboratoryRepository.GetAllAsync(
                cancellationToken);
        }
        else
        {
            if (string.IsNullOrWhiteSpace(_currentUser.UserId))
                return [];

            laboratories = await _laboratoryRepository.GetByUserIdAsync(
                _currentUser.UserId,
                cancellationToken);
        }

        return laboratories
            .Select(laboratory => new LaboratoryDto(
                laboratory.Id,
                laboratory.Name,
                laboratory.Code,
                laboratory.Description,
                laboratory.Status,
                laboratory.CreatedAt,
                laboratory.UpdatedAt,
                laboratory.Members.Count))
            .ToArray();
    }
}
