
using LIMS.Application.Approvals.DTOs;
using LIMS.Domain.Approvals;

namespace LIMS.Application.Approvals.Handlers;

internal static class ApprovalMapping
{
    public static ApprovalDto ToDto(this Approval approval)
    {
        return new ApprovalDto(
            approval.Id,
            approval.SubjectType,
            approval.SubjectId,
            approval.RequestedByUserId,
            approval.Title,
            approval.Description,
            approval.Status,
            approval.RequiredApprovalCount,
            approval.CreatedAt,
            approval.ReviewStartedAt,
            approval.CompletedAt,
            approval.CancelledAt,
            approval.CancellationReason);
    }

    public static ApprovalDetailsDto ToDetailsDto(this Approval approval)
    {
        return new ApprovalDetailsDto(
            approval.Id,
            approval.SubjectType,
            approval.SubjectId,
            approval.RequestedByUserId,
            approval.Title,
            approval.Description,
            approval.Status,
            approval.RequiredApprovalCount,
            approval.CreatedAt,
            approval.ReviewStartedAt,
            approval.CompletedAt,
            approval.CancelledAt,
            approval.CancellationReason,
            approval.Reviewers
                .OrderBy(x => x.Sequence)
                .Select(x => new ApprovalReviewerDto(
                    x.Id,
                    x.UserId,
                    x.Sequence,
                    x.IsRequired,
                    x.HasActed,
                    x.AssignedAt,
                    x.ActedAt))
                .ToArray(),
            approval.Decisions
                .OrderBy(x => x.DecidedAt)
                .Select(x => new ApprovalDecisionDto(
                    x.Id,
                    x.ReviewerUserId,
                    x.Decision,
                    x.Comments,
                    x.DecidedAt))
                .ToArray());
    }
}
