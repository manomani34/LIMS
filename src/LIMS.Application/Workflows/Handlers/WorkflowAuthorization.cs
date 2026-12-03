using LIMS.Application.Abstractions.Identity;

namespace LIMS.Application.Workflows.Handlers;

internal static class WorkflowAuthorization
{
    public static string RequireManager(ICurrentUser currentUser)
    {
        if (!currentUser.IsAuthenticated ||
            string.IsNullOrWhiteSpace(currentUser.UserId))
        {
            throw new UnauthorizedAccessException(
                "Authentication is required.");
        }

        var isAdmin = currentUser.Roles.Contains(
            "Admin",
            StringComparer.OrdinalIgnoreCase);

        var hasPermission = currentUser.Permissions.Contains(
            "Laboratory.Workflows.Manage",
            StringComparer.Ordinal);

        if (!isAdmin || !hasPermission)
        {
            throw new UnauthorizedAccessException(
                "You do not have permission to manage workflows.");
        }

        return currentUser.UserId;
    }
}
