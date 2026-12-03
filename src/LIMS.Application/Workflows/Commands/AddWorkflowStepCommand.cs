using LIMS.Application.Abstractions.Messaging;
using LIMS.Domain.Workflows.Enums;

namespace LIMS.Application.Workflows.Commands;

public sealed record AddWorkflowStepCommand(
    Guid WorkflowDefinitionId,
    int Sequence,
    string Code,
    string Name,
    string? Description,
    WorkflowStepType Type,
    bool IsRequired,
    bool AllowReassignment,
    int? DueAfterHours,
    string? RequiredRole) : ICommand<Guid>;
