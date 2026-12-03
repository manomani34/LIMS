namespace LIMS.Contracts.Workflows;

public sealed record StartWorkflowInstanceRequest(
    string ReferenceType,
    Guid ReferenceId);
