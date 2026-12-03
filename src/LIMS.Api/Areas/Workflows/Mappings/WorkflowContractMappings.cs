
using LIMS.Application.Workflows.DTOs;
using LIMS.Contracts.Workflows;
using LIMS.Domain.Workflows.Enums;

namespace LIMS.Api.Areas.Workflows.Mappings;

public static class WorkflowContractMappings
{
    public static WorkflowDefinitionStatusContract ToContract(
        this WorkflowDefinitionStatus value)
    {
        if (!Enum.IsDefined(value))
            throw new ArgumentOutOfRangeException(nameof(value), value, null);

        return (WorkflowDefinitionStatusContract)value;
    }

    public static WorkflowInstanceStatusContract ToContract(
        this WorkflowInstanceStatus value)
    {
        if (!Enum.IsDefined(value))
            throw new ArgumentOutOfRangeException(nameof(value), value, null);

        return (WorkflowInstanceStatusContract)value;
    }

    public static WorkflowStepTypeContract ToContract(
        this WorkflowStepType value)
    {
        if (!Enum.IsDefined(value))
            throw new ArgumentOutOfRangeException(nameof(value), value, null);

        return (WorkflowStepTypeContract)value;
    }

    public static WorkflowTaskStatusContract ToContract(
        this WorkflowTaskStatus value)
    {
        if (!Enum.IsDefined(value))
            throw new ArgumentOutOfRangeException(nameof(value), value, null);

        return (WorkflowTaskStatusContract)value;
    }

    public static WorkflowDefinitionStatus ToDomain(
        this WorkflowDefinitionStatusContract value)
    {
        if (!Enum.IsDefined(value))
            throw new ArgumentOutOfRangeException(nameof(value), value, null);

        return (WorkflowDefinitionStatus)value;
    }

    public static WorkflowStepType ToDomain(
        this WorkflowStepTypeContract value)
    {
        if (!Enum.IsDefined(value))
            throw new ArgumentOutOfRangeException(nameof(value), value, null);

        return (WorkflowStepType)value;
    }

    public static WorkflowStepDefinitionResponse ToResponse(
        this WorkflowStepDefinitionDto dto)
    {
        return new WorkflowStepDefinitionResponse(
            dto.Id,
            dto.WorkflowDefinitionId,
            dto.Sequence,
            dto.Code,
            dto.Name,
            dto.Description,
            dto.Type.ToContract(),
            dto.IsRequired,
            dto.AllowReassignment,
            dto.DueAfterHours,
            dto.RequiredRole);
    }

    public static WorkflowDefinitionResponse ToResponse(
        this WorkflowDefinitionDto dto)
    {
        return new WorkflowDefinitionResponse(
            dto.Id,
            dto.Code,
            dto.Name,
            dto.Description,
            dto.Status.ToContract(),
            dto.Version,
            dto.CreatedAt,
            dto.UpdatedAt,
            dto.ActivatedAt,
            dto.StepCount);
    }

    public static WorkflowDefinitionDetailsResponse ToDetailsResponse(
        this WorkflowDefinitionDetailsDto dto)
    {
        return new WorkflowDefinitionDetailsResponse(
            dto.Id,
            dto.Code,
            dto.Name,
            dto.Description,
            dto.CreatedByUserId,
            dto.Status.ToContract(),
            dto.Version,
            dto.CreatedAt,
            dto.UpdatedAt,
            dto.ActivatedAt,
            dto.DeprecatedAt,
            dto.ArchivedAt,
            dto.Steps
                .Select(x => x.ToResponse())
                .ToArray());
    }

    public static WorkflowTaskResponse ToResponse(
        this WorkflowTaskDto dto)
    {
        return new WorkflowTaskResponse(
            dto.Id,
            dto.WorkflowInstanceId,
            dto.WorkflowStepDefinitionId,
            dto.Sequence,
            dto.Code,
            dto.Name,
            dto.Type.ToContract(),
            dto.IsRequired,
            dto.AllowReassignment,
            dto.RequiredRole,
            dto.Status.ToContract(),
            dto.AssignedToUserId,
            dto.CompletedByUserId,
            dto.RejectionReason,
            dto.CompletionComments,
            dto.CreatedAt,
            dto.AssignedAt,
            dto.StartedAt,
            dto.CompletedAt,
            dto.DueAt);
    }

    public static WorkflowInstanceResponse ToResponse(
        this WorkflowInstanceDto dto)
    {
        return new WorkflowInstanceResponse(
            dto.Id,
            dto.WorkflowDefinitionId,
            dto.WorkflowDefinitionVersion,
            dto.WorkflowName,
            dto.ReferenceType,
            dto.ReferenceId,
            dto.StartedByUserId,
            dto.Status.ToContract(),
            dto.StartedAt,
            dto.CompletedAt,
            dto.CancelledAt,
            dto.CancellationReason,
            dto.TaskCount);
    }

    public static WorkflowInstanceDetailsResponse ToDetailsResponse(
        this WorkflowInstanceDetailsDto dto)
    {
        return new WorkflowInstanceDetailsResponse(
            dto.Id,
            dto.WorkflowDefinitionId,
            dto.WorkflowDefinitionVersion,
            dto.WorkflowName,
            dto.ReferenceType,
            dto.ReferenceId,
            dto.StartedByUserId,
            dto.Status.ToContract(),
            dto.StartedAt,
            dto.CompletedAt,
            dto.CancelledAt,
            dto.CancellationReason,
            dto.Tasks
                .Select(x => x.ToResponse())
                .ToArray());
    }
}
