using LIMS.Domain.Workflows.Enums;

namespace LIMS.Application.Workflows.DTOs;

public sealed record WorkflowInstanceDetailsDto(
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
    IReadOnlyCollection<WorkflowTaskDto> Tasks);
