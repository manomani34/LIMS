
using LIMS.Application.Abstractions.Messaging;

namespace LIMS.Application.Approvals.Commands;

public sealed record CancelApprovalCommand(
    Guid ApprovalId,
    string? Reason) : ICommand<bool>;
