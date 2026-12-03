using LIMS.Domain.Workflows.Enums;

namespace LIMS.Application.Workflows.DTOs;

public sealed record WorkflowTaskDto(
    Guid Id,
    Guid WorkflowInstanceId,
    Guid WorkflowStepDefinitionId,
    int Sequence,
    string Code,
    string Name,
    WorkflowStepType Type,
    bool IsRequired,
    bool AllowReassignment,
    string? RequiredRole,
    WorkflowTaskStatus Status,
    string? AssignedToUserId,
    string? CompletedByUserId,
    string? RejectionReason,
    string? CompletionComments,
    DateTime CreatedAt,
    DateTime? AssignedAt,
    DateTime? StartedAt,
    DateTime? CompletedAt,
    DateTime? DueAt);
