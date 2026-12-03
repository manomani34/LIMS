namespace LIMS.Contracts.Workflows;

public sealed record WorkflowInstanceDetailsResponse(
    Guid Id,
    Guid WorkflowDefinitionId,
    int WorkflowDefinitionVersion,
    string WorkflowName,
    string ReferenceType,
    Guid ReferenceId,
    string StartedByUserId,
    WorkflowInstanceStatusContract Status,
    DateTime StartedAt,
    DateTime? CompletedAt,
    DateTime? CancelledAt,
    string? CancellationReason,
    IReadOnlyCollection<WorkflowTaskResponse> Tasks);
