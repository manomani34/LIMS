
using LIMS.Domain.Approvals.Enums;

namespace LIMS.Application.Approvals.DTOs;

public sealed record ApprovalDecisionDto(
    Guid Id,
    string ReviewerUserId,
    ApprovalDecision Decision,
    string? Comments,
    DateTime DecidedAt);
