using LIMS.Domain.Workflows.Enums;

namespace LIMS.Application.Workflows.DTOs;

public sealed record WorkflowDefinitionDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    WorkflowDefinitionStatus Status,
    int Version,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    DateTime? ActivatedAt,
    int StepCount);
