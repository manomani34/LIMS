namespace LIMS.Contracts.Workflows;

public sealed record WorkflowStepDefinitionResponse(
    Guid Id,
    Guid WorkflowDefinitionId,
    int Sequence,
    string Code,
    string Name,
    string? Description,
    WorkflowStepTypeContract Type,
    bool IsRequired,
    bool AllowReassignment,
    int? DueAfterHours,
    string? RequiredRole);
