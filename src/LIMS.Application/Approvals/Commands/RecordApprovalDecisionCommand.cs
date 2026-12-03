
using LIMS.Application.Abstractions.Messaging;
using LIMS.Domain.Approvals.Enums;

namespace LIMS.Application.Approvals.Commands;

public sealed record RecordApprovalDecisionCommand(
    Guid ApprovalId,
    ApprovalDecision Decision,
    string? Comments) : ICommand<bool>;
