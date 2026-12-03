
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Approvals.DTOs;

namespace LIMS.Application.Approvals.Queries;

public sealed record GetApprovalByIdQuery(
    Guid ApprovalId) : IQuery<ApprovalDetailsDto?>;
