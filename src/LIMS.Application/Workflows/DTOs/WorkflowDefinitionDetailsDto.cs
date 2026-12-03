using LIMS.Domain.Workflows.Enums;

namespace LIMS.Application.Workflows.DTOs;

public sealed record WorkflowDefinitionDetailsDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    string CreatedByUserId,
    WorkflowDefinitionStatus Status,
    int Version,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    DateTime? ActivatedAt,
    DateTime? DeprecatedAt,
    DateTime? ArchivedAt,
    IReadOnlyCollection<WorkflowStepDefinitionDto> Steps);
