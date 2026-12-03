
namespace LIMS.Application.Approvals.DTOs;

public sealed record ApprovalReviewerDto(
    Guid Id,
    string UserId,
    int Sequence,
    bool IsRequired,
    bool HasActed,
    DateTime AssignedAt,
    DateTime? ActedAt);
