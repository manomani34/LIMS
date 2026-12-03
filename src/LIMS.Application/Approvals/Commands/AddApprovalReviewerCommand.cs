
using LIMS.Application.Abstractions.Messaging;

namespace LIMS.Application.Approvals.Commands;

public sealed record AddApprovalReviewerCommand(
    Guid ApprovalId,
    string ReviewerUserId,
    int Sequence,
    bool IsRequired) : ICommand<Guid>;
