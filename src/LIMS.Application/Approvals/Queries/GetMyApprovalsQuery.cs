
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Approvals.DTOs;

namespace LIMS.Application.Approvals.Queries;

public sealed record GetMyApprovalsQuery
    : IQuery<IReadOnlyCollection<ApprovalDto>>;
