using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Laboratories.Interfaces;

namespace LIMS.Application.Laboratories.Services;

public static class LaboratoryReadAccess
{
    public static bool CanViewAll(
        ICurrentUser currentUser,
        string permission)
    {
        return currentUser.IsAuthenticated
            && currentUser.Roles.Contains(
                "Admin",
                StringComparer.OrdinalIgnoreCase)
            && currentUser.Permissions.Contains(
                permission,
                StringComparer.Ordinal);
    }

    public static async Task<bool> CanViewLaboratoryAsync(
    ICurrentUser currentUser,
    ILaboratoryRepository laboratoryRepository,
    Guid laboratoryId,
    string permission,
    CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated)
            return false;

        if (CanViewAll(currentUser, permission))
            return true;

        if (string.IsNullOrWhiteSpace(currentUser.UserId))
            return false;

        var laboratory = await laboratoryRepository.GetWithMembersAsync(
            laboratoryId,
            cancellationToken);

        return laboratory?.Members.Any(member =>
            string.Equals(
                member.UserId,
                currentUser.UserId,
                StringComparison.OrdinalIgnoreCase)) == true;
    }
}
