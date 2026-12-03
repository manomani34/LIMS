namespace LIMS.Contracts.Workflows;

public sealed record CreateWorkflowDefinitionRequest(
    string Code,
    string Name,
    string? Description,
    int Version);
