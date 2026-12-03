
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Approvals.DTOs;

namespace LIMS.Application.Approvals.Queries;

public sealed record GetPendingApprovalsQuery
    : IQuery<IReadOnlyCollection<ApprovalDto>>;
