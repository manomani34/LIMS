using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Laboratories.DTOs;
using LIMS.Application.Laboratories.Interfaces;
using LIMS.Application.Laboratories.Queries;
using LIMS.Application.Laboratories.Services;

namespace LIMS.Application.Laboratories.Handlers;

public sealed class GetLaboratoriesByUserIdQueryHandler
    : IQueryHandler<
        GetLaboratoriesByUserIdQuery,
        IReadOnlyCollection<LaboratoryDto>>
{
    private const string ViewPermission =
        "Laboratory.Laboratories.View";

    private const string ViewAllPermission =
        "Laboratory.Laboratories.ViewAll";

    private readonly ILaboratoryRepository _laboratoryRepository;
    private readonly ICurrentUser _currentUser;

    public GetLaboratoriesByUserIdQueryHandler(
        ILaboratoryRepository laboratoryRepository,
        ICurrentUser currentUser)
    {
        _laboratoryRepository = laboratoryRepository;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyCollection<LaboratoryDto>> HandleAsync(
        GetLaboratoriesByUserIdQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (!_currentUser.IsAuthenticated)
            return [];

        if (!_currentUser.Permissions.Contains(
                ViewPermission,
                StringComparer.Ordinal))
        {
            return [];
        }

        if (string.IsNullOrWhiteSpace(query.UserId))
            throw new ArgumentException(
                "User identifier is required.");

        var canViewAll = LaboratoryReadAccess.CanViewAll(
            _currentUser,
            ViewAllPermission);

        var userId = canViewAll
            ? query.UserId.Trim()
            : _currentUser.UserId;

        if (string.IsNullOrWhiteSpace(userId))
            return [];

        var laboratories = await _laboratoryRepository.GetByUserIdAsync(
            userId,
            cancellationToken);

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
