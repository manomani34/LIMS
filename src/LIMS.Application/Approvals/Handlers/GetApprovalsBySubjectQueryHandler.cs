
using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Approvals.Abstractions;
using LIMS.Application.Approvals.DTOs;
using LIMS.Application.Approvals.Queries;
using LIMS.Application.Approvals.Services;

namespace LIMS.Application.Approvals.Handlers;

public sealed class GetApprovalsBySubjectQueryHandler
    : IQueryHandler<
        GetApprovalsBySubjectQuery,
        IReadOnlyCollection<ApprovalDto>>
{
    private readonly IApprovalRepository _approvalRepository;
    private readonly ApprovalSubjectAccess _subjectAccess;
    private readonly ICurrentUser _currentUser;

    public GetApprovalsBySubjectQueryHandler(
        IApprovalRepository approvalRepository,
        ApprovalSubjectAccess subjectAccess,
        ICurrentUser currentUser)
    {
        _approvalRepository = approvalRepository;
        _subjectAccess = subjectAccess;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyCollection<ApprovalDto>> HandleAsync(
        GetApprovalsBySubjectQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAuthenticated ||
            string.IsNullOrWhiteSpace(_currentUser.UserId))
        {
            return Array.Empty<ApprovalDto>();
        }

        var canAccess = await _subjectAccess.CanAccessAsync(
            query.SubjectType,
            query.SubjectId,
            cancellationToken);

        if (!canAccess)
            return Array.Empty<ApprovalDto>();

        var approvals = await _approvalRepository.GetBySubjectAsync(
            query.SubjectType,
            query.SubjectId,
            cancellationToken);

        return approvals
            .Select(x => x.ToDto())
            .ToArray();
    }
}
