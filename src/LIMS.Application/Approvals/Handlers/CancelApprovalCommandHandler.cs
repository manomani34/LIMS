
using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Abstractions.Persistence;
using LIMS.Application.Abstractions.Time;
using LIMS.Application.Approvals.Abstractions;
using LIMS.Application.Approvals.Commands;

namespace LIMS.Application.Approvals.Handlers;

public sealed class CancelApprovalCommandHandler
    : ICommandHandler<CancelApprovalCommand, bool>
{
    private readonly IApprovalRepository _approvalRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public CancelApprovalCommandHandler(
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

    public async Task<bool> HandleAsync(
        CancelApprovalCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAuthenticated ||
            string.IsNullOrWhiteSpace(_currentUser.UserId))
        {
            throw new UnauthorizedAccessException(
                "Authentication is required.");
        }

        var approval = await _approvalRepository.GetWithDetailsAsync(
            command.ApprovalId,
            cancellationToken);

        if (approval is null)
            throw new KeyNotFoundException("Approval was not found.");

        approval.Cancel(
            _currentUser.UserId,
            command.Reason,
            _dateTimeProvider.UtcNow.UtcDateTime);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }
}
