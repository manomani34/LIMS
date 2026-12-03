namespace LIMS.Contracts.Workflows;

public sealed record WorkflowDefinitionDetailsResponse(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    string CreatedByUserId,
    WorkflowDefinitionStatusContract Status,
    int Version,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    DateTime? ActivatedAt,
    DateTime? DeprecatedAt,
    DateTime? ArchivedAt,
    IReadOnlyCollection<WorkflowStepDefinitionResponse> Steps);
