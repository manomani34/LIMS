using LIMS.Domain.Workflows.Enums;

namespace LIMS.Application.Workflows.DTOs;

public sealed record WorkflowStepDefinitionDto(
    Guid Id,
    Guid WorkflowDefinitionId,
    int Sequence,
    string Code,
    string Name,
    string? Description,
    WorkflowStepType Type,
    bool IsRequired,
    bool AllowReassignment,
    int? DueAfterHours,
    string? RequiredRole);
