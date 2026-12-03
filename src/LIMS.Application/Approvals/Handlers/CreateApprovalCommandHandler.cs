
using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Abstractions.Persistence;
using LIMS.Application.Abstractions.Time;
using LIMS.Application.Approvals.Abstractions;
using LIMS.Application.Approvals.Commands;
using LIMS.Application.Approvals.Services;
using LIMS.Domain.Approvals;

namespace LIMS.Application.Approvals.Handlers;

public sealed class CreateApprovalCommandHandler
    : ICommandHandler<CreateApprovalCommand, Guid>
{
    private readonly IApprovalRepository _approvalRepository;
    private readonly ApprovalSubjectAccess _subjectAccess;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public CreateApprovalCommandHandler(
        IApprovalRepository approvalRepository,
        ApprovalSubjectAccess subjectAccess,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        _approvalRepository = approvalRepository;
        _subjectAccess = subjectAccess;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Guid> HandleAsync(
        CreateApprovalCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAuthenticated ||
            string.IsNullOrWhiteSpace(_currentUser.UserId))
        {
            throw new UnauthorizedAccessException(
                "Authentication is required.");
        }

        if (!_currentUser.Permissions.Contains(
                "Laboratory.Approvals.Create",
                StringComparer.Ordinal))
        {
            throw new UnauthorizedAccessException(
                "You do not have permission to create approvals.");
        }

        var canAccessSubject = await _subjectAccess.CanAccessAsync(
            command.SubjectType,
            command.SubjectId,
            cancellationToken);

        if (!canAccessSubject)
        {
            throw new UnauthorizedAccessException(
                "You cannot access the approval subject.");
        }

        var approval = Approval.Create(
            command.SubjectType,
            command.SubjectId,
            _currentUser.UserId,
            command.Title,
            command.Description,
            command.RequiredApprovalCount,
            _dateTimeProvider.UtcNow.UtcDateTime);

        await _approvalRepository.AddAsync(
            approval,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return approval.Id;
    }
}
