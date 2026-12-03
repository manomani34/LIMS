
using LIMS.Application.Abstractions.Messaging;

namespace LIMS.Application.Approvals.Commands;

public sealed record RemoveApprovalReviewerCommand(
    Guid ApprovalId,
    Guid ReviewerId) : ICommand<bool>;
