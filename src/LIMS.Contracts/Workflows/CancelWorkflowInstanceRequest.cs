namespace LIMS.Contracts.Workflows;

public sealed record CancelWorkflowInstanceRequest(
    string? Reason);
