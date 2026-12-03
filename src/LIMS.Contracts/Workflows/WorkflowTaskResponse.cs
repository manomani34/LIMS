namespace LIMS.Contracts.Workflows;

public sealed record WorkflowTaskResponse(
    Guid Id,
    Guid WorkflowInstanceId,
    Guid WorkflowStepDefinitionId,
    int Sequence,
    string Code,
    string Name,
    WorkflowStepTypeContract Type,
    bool IsRequired,
    bool AllowReassignment,
    string? RequiredRole,
    WorkflowTaskStatusContract Status,
    string? AssignedToUserId,
    string? CompletedByUserId,
    string? RejectionReason,
    string? CompletionComments,
    DateTime CreatedAt,
    DateTime? AssignedAt,
    DateTime? StartedAt,
    DateTime? CompletedAt,
    DateTime? DueAt);
