
using LIMS.Application.Abstractions.Messaging;

namespace LIMS.Application.Approvals.Commands;

public sealed record StartApprovalReviewCommand(
    Guid ApprovalId) : ICommand<bool>;
