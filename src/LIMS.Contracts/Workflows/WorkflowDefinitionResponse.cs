namespace LIMS.Contracts.Workflows;

public sealed record WorkflowDefinitionResponse(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    WorkflowDefinitionStatusContract Status,
    int Version,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    DateTime? ActivatedAt,
    int StepCount);
