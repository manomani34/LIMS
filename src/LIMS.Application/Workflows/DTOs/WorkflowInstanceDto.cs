using LIMS.Domain.Workflows.Enums;

namespace LIMS.Application.Workflows.DTOs;

public sealed record WorkflowInstanceDto(
    Guid Id,
    Guid WorkflowDefinitionId,
    int WorkflowDefinitionVersion,
    string WorkflowName,
    string ReferenceType,
    Guid ReferenceId,
    string StartedByUserId,
    WorkflowInstanceStatus Status,
    DateTime StartedAt,
    DateTime? CompletedAt,
    DateTime? CancelledAt,
    string? CancellationReason,
    int TaskCount);
