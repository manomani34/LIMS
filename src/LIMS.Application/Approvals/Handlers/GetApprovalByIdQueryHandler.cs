
using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Approvals.Abstractions;
using LIMS.Application.Approvals.DTOs;
using LIMS.Application.Approvals.Queries;
using LIMS.Application.Approvals.Services;

namespace LIMS.Application.Approvals.Handlers;

public sealed class GetApprovalByIdQueryHandler
    : IQueryHandler<GetApprovalByIdQuery, ApprovalDetailsDto?>
{
    private readonly IApprovalRepository _approvalRepository;
    private readonly ApprovalSubjectAccess _subjectAccess;
    private readonly ICurrentUser _currentUser;

    public GetApprovalByIdQueryHandler(
        IApprovalRepository approvalRepository,
        ApprovalSubjectAccess subjectAccess,
        ICurrentUser currentUser)
    {
        _approvalRepository = approvalRepository;
        _subjectAccess = subjectAccess;
        _currentUser = currentUser;
    }

    public async Task<ApprovalDetailsDto?> HandleAsync(
        GetApprovalByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAuthenticated ||
            string.IsNullOrWhiteSpace(_currentUser.UserId))
        {
            return null;
        }

        var approval = await _approvalRepository.GetWithDetailsAsync(
            query.ApprovalId,
            cancellationToken);

        if (approval is null)
            return null;

        var userId = _currentUser.UserId;

        var isRequester = string.Equals(
            approval.RequestedByUserId,
            userId,
            StringComparison.OrdinalIgnoreCase);

        var isReviewer = approval.Reviewers.Any(x =>
            string.Equals(
                x.UserId,
                userId,
                StringComparison.OrdinalIgnoreCase));

        var hasReviewPermission = _currentUser.Permissions.Contains(
            "Laboratory.Approvals.Review",
            StringComparer.Ordinal);

        var canViewAll = _currentUser.Roles.Contains(
                             "Admin",
                             StringComparer.OrdinalIgnoreCase)
                         && _currentUser.Permissions.Contains(
                             "Laboratory.Approvals.ViewAll",
                             StringComparer.Ordinal);

        var canAccessSubject = await _subjectAccess.CanAccessAsync(
            approval.SubjectType,
            approval.SubjectId,
            cancellationToken);

        if (!isRequester &&
            !(isReviewer && hasReviewPermission) &&
            !canViewAll &&
            !canAccessSubject)
        {
            return null;
        }

        return approval.ToDetailsDto();
    }
}
