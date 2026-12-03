using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Workflows.DTOs;
using LIMS.Domain.Workflows.Enums;

namespace LIMS.Application.Workflows.Queries;

public sealed record GetWorkflowInstanceByIdQuery(
    Guid WorkflowInstanceId)
    : IQuery<WorkflowInstanceDetailsDto?>;

public sealed record GetWorkflowInstancesByReferenceQuery(
    string ReferenceType,
    Guid ReferenceId)
    : IQuery<IReadOnlyCollection<WorkflowInstanceDto>>;

public sealed record GetWorkflowInstancesByDefinitionIdQuery(
    Guid WorkflowDefinitionId)
    : IQuery<IReadOnlyCollection<WorkflowInstanceDto>>;

public sealed record GetWorkflowInstancesByStatusQuery(
    WorkflowInstanceStatus Status)
    : IQuery<IReadOnlyCollection<WorkflowInstanceDto>>;

public sealed record GetWorkflowInstancesByStartedByUserIdQuery(
    string UserId)
    : IQuery<IReadOnlyCollection<WorkflowInstanceDto>>;
