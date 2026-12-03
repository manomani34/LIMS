
using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Abstractions.Persistence;
using LIMS.Application.Abstractions.Time;
using LIMS.Application.Approvals.Abstractions;
using LIMS.Application.Approvals.Commands;
using LIMS.Domain.Approvals;

namespace LIMS.Application.Approvals.Handlers;

public sealed class AddApprovalReviewerCommandHandler
    : ICommandHandler<AddApprovalReviewerCommand, Guid>
{
    private readonly IApprovalRepository _approvalRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public AddApprovalReviewerCommandHandler(
        IApprovalRepository approvalRepository,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        _approvalRepository = approvalRepository;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Guid> HandleAsync(
        AddApprovalReviewerCommand command,
        CancellationToken cancellationToken = default)
    {
        var userId = RequireUser();

        var approval = await _approvalRepository.GetWithDetailsAsync(
            command.ApprovalId,
            cancellationToken);

        if (approval is null)
            throw new KeyNotFoundException("Approval was not found.");

        EnsureCanManage(approval.RequestedByUserId, userId);

        var reviewerId = approval.AddReviewer(
            command.ReviewerUserId,
            command.Sequence,
            command.IsRequired,
            _dateTimeProvider.UtcNow.UtcDateTime);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return reviewerId;
    }

    private string RequireUser()
    {
        if (!_currentUser.IsAuthenticated ||
            string.IsNullOrWhiteSpace(_currentUser.UserId))
        {
            throw new UnauthorizedAccessException(
                "Authentication is required.");
        }

        return _currentUser.UserId;
    }

    private void EnsureCanManage(string requesterUserId, string userId)
    {
        var isRequester = string.Equals(
            requesterUserId,
            userId,
            StringComparison.OrdinalIgnoreCase);

        var hasCreatePermission = _currentUser.Permissions.Contains(
            "Laboratory.Approvals.Create",
            StringComparer.Ordinal);

        var isAdmin = _currentUser.Roles.Contains(
                          "Admin",
                          StringComparer.OrdinalIgnoreCase)
                      && _currentUser.Permissions.Contains(
                          "Laboratory.Approvals.Manage",
                          StringComparer.Ordinal);

        if (!(isRequester && hasCreatePermission) && !isAdmin)
        {
            throw new UnauthorizedAccessException(
                "You cannot manage this approval.");
        }
    }
}
