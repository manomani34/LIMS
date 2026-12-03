namespace LIMS.Contracts.Workflows;

public sealed record UpdateWorkflowDefinitionRequest(
    string Name,
    string? Description);
