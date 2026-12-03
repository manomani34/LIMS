
using LIMS.Domain.Approvals.Enums;

namespace LIMS.Application.Approvals.DTOs;

public sealed record ApprovalDto(
    Guid Id,
    ApprovalSubjectType SubjectType,
    Guid SubjectId,
    string RequestedByUserId,
    string? Title,
    string? Description,
    ApprovalStatus Status,
    int RequiredApprovalCount,
    DateTime CreatedAt,
    DateTime? ReviewStartedAt,
    DateTime? CompletedAt,
    DateTime? CancelledAt,
    string? CancellationReason);
