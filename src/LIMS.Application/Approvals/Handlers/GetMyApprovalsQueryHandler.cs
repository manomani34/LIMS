
using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Approvals.Abstractions;
using LIMS.Application.Approvals.DTOs;
using LIMS.Application.Approvals.Queries;

namespace LIMS.Application.Approvals.Handlers;

public sealed class GetMyApprovalsQueryHandler
    : IQueryHandler<
        GetMyApprovalsQuery,
        IReadOnlyCollection<ApprovalDto>>
{
    private readonly IApprovalRepository _approvalRepository;
    private readonly ICurrentUser _currentUser;

    public GetMyApprovalsQueryHandler(
        IApprovalRepository approvalRepository,
        ICurrentUser currentUser)
    {
        _approvalRepository = approvalRepository;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyCollection<ApprovalDto>> HandleAsync(
        GetMyApprovalsQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAuthenticated ||
            string.IsNullOrWhiteSpace(_currentUser.UserId))
        {
            return Array.Empty<ApprovalDto>();
        }

        var approvals = await _approvalRepository.GetByRequesterAsync(
            _currentUser.UserId,
            cancellationToken);

        return approvals
            .Select(x => x.ToDto())
            .ToArray();
    }
}
