using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Workflows.DTOs;
using LIMS.Domain.Workflows.Enums;

namespace LIMS.Application.Workflows.Queries;

public sealed record GetWorkflowDefinitionByIdQuery(
    Guid WorkflowDefinitionId)
    : IQuery<WorkflowDefinitionDetailsDto?>;

public sealed record GetWorkflowDefinitionByCodeAndVersionQuery(
    string Code,
    int Version)
    : IQuery<WorkflowDefinitionDetailsDto?>;

public sealed record GetWorkflowDefinitionsByStatusQuery(
    WorkflowDefinitionStatus Status)
    : IQuery<IReadOnlyCollection<WorkflowDefinitionDto>>;

public sealed record GetActiveWorkflowDefinitionsQuery()
    : IQuery<IReadOnlyCollection<WorkflowDefinitionDto>>;
