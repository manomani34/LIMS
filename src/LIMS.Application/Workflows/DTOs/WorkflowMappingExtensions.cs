using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Approvals.Services;
using LIMS.Application.Workflows.Handlers;
using LIMS.Domain.Approvals.Enums;
using LIMS.Domain.Workflows;
using LIMS.Domain.Workflows.Entities;
using LIMS.Domain.Workflows.Enums;

namespace LIMS.Application.Workflows.DTOs;

public static class WorkflowMappingExtensions
{
    public static WorkflowStepDefinitionDto ToDto(
        this WorkflowStepDefinition step)
    {
        return new WorkflowStepDefinitionDto(
            step.Id,
            step.WorkflowDefinitionId,
            step.Sequence,
            step.Code,
            step.Name,
            step.Description,
            step.Type,
            step.IsRequired,
            step.AllowReassignment,
            step.DueAfterHours,
            step.RequiredRole);
    }

    public static WorkflowDefinitionDto ToDto(
        this WorkflowDefinition definition)
    {
        return new WorkflowDefinitionDto(
            definition.Id,
            definition.Code,
            definition.Name,
            definition.Description,
            definition.Status,
            definition.Version,
            definition.CreatedAt,
            definition.UpdatedAt,
            definition.ActivatedAt,
            definition.Steps.Count);
    }

    public static WorkflowDefinitionDetailsDto ToDetailsDto(
        this WorkflowDefinition definition)
    {
        return new WorkflowDefinitionDetailsDto(
            definition.Id,
            definition.Code,
            definition.Name,
            definition.Description,
            definition.CreatedByUserId,
            definition.Status,
            definition.Version,
            definition.CreatedAt,
            definition.UpdatedAt,
            definition.ActivatedAt,
            definition.DeprecatedAt,
            definition.ArchivedAt,
            definition.Steps
                .OrderBy(x => x.Sequence)
                .Select(x => x.ToDto())
                .ToArray());
    }

    public static WorkflowTaskDto ToDto(
        this WorkflowTask task)
    {
        return new WorkflowTaskDto(
            task.Id,
            task.WorkflowInstanceId,
            task.WorkflowStepDefinitionId,
            task.Sequence,
            task.Code,
            task.Name,
            task.Type,
            task.IsRequired,
            task.AllowReassignment,
            task.RequiredRole,
            task.Status,
            task.AssignedToUserId,
            task.CompletedByUserId,
            task.RejectionReason,
            task.CompletionComments,
            task.CreatedAt,
            task.AssignedAt,
            task.StartedAt,
            task.CompletedAt,
            task.DueAt);
    }

    public static WorkflowInstanceDto ToDto(
        this WorkflowInstance instance)
    {
        return new WorkflowInstanceDto(
            instance.Id,
            instance.WorkflowDefinitionId,
            instance.WorkflowDefinitionVersion,
            instance.WorkflowName,
            instance.ReferenceType,
            instance.ReferenceId,
            instance.StartedByUserId,
            instance.Status,
            instance.StartedAt,
            instance.CompletedAt,
            instance.CancelledAt,
            instance.CancellationReason,
            instance.Tasks.Count);
    }

    public static WorkflowInstanceDetailsDto ToDetailsDto(
        this WorkflowInstance instance)
    {
        return new WorkflowInstanceDetailsDto(
            instance.Id,
            instance.WorkflowDefinitionId,
            instance.WorkflowDefinitionVersion,
            instance.WorkflowName,
            instance.ReferenceType,
            instance.ReferenceId,
            instance.StartedByUserId,
            instance.Status,
            instance.StartedAt,
            instance.CompletedAt,
            instance.CancelledAt,
            instance.CancellationReason,
            instance.Tasks
                .OrderBy(x => x.Sequence)
                .Select(x => x.ToDto())
                .ToArray());
    }
}

internal static class WorkflowReadAccess
{
    public static bool IsWorkflowManager(ICurrentUser currentUser)
    {
        return currentUser.IsAuthenticated
               && !string.IsNullOrWhiteSpace(currentUser.UserId)
               && currentUser.Roles.Contains(
                   "Admin",
                   StringComparer.OrdinalIgnoreCase)
               && currentUser.Permissions.Contains(
                   "Laboratory.Workflows.Manage",
                   StringComparer.Ordinal);
    }

    public static async Task<bool> CanViewInstanceAsync(
     WorkflowInstance instance,
     ICurrentUser currentUser,
     ApprovalSubjectAccess subjectAccess,
     CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated ||
            string.IsNullOrWhiteSpace(currentUser.UserId))
        {
            return false;
        }

        // Workflow managers can view all workflow instances.
        if (IsWorkflowManager(currentUser))
            return true;

        // Non-managers must have access to the underlying subject.
        // Being the starter or an assigned task user is not sufficient.
        if (!Enum.TryParse<ApprovalSubjectType>(
                instance.ReferenceType,
                true,
                out var subjectType))
        {
            return false;
        }

        if (subjectType is ApprovalSubjectType.Workflow
            or ApprovalSubjectType.Document)
        {
            return false;
        }

        return await subjectAccess.CanAccessAsync(
            subjectType,
            instance.ReferenceId,
            cancellationToken);
    }
}
