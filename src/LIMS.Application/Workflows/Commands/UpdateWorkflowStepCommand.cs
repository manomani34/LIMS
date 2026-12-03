using LIMS.Application.Abstractions.Messaging;
using LIMS.Domain.Workflows.Enums;

namespace LIMS.Application.Workflows.Commands;

public sealed record UpdateWorkflowStepCommand(
    Guid WorkflowDefinitionId,
    Guid StepId,
    int Sequence,
    string Code,
    string Name,
    string? Description,
    WorkflowStepType Type,
    bool IsRequired,
    bool AllowReassignment,
    int? DueAfterHours,
    string? RequiredRole) : ICommand<bool>;
