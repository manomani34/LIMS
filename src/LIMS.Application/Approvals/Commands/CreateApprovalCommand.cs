
using LIMS.Application.Abstractions.Messaging;
using LIMS.Domain.Approvals.Enums;

namespace LIMS.Application.Approvals.Commands;

public sealed record CreateApprovalCommand(
    ApprovalSubjectType SubjectType,
    Guid SubjectId,
    string? Title,
    string? Description,
    int RequiredApprovalCount) : ICommand<Guid>;
