
using LIMS.Application.Abstractions.Persistence;
using LIMS.Domain.Workflows;
using LIMS.Domain.Workflows.Enums;

namespace LIMS.Application.Workflows.Abstractions;

public interface IWorkflowInstanceRepository
    : IRepository<WorkflowInstance, Guid>
{
    Task<WorkflowInstance?> GetWithDetailsAsync(
        Guid workflowInstanceId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<WorkflowInstance>> GetByReferenceAsync(
        string referenceType,
        Guid referenceId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<WorkflowInstance>> GetByDefinitionIdAsync(
        Guid workflowDefinitionId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<WorkflowInstance>> GetByStatusAsync(
        WorkflowInstanceStatus status,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<WorkflowInstance>> GetByStartedByUserIdAsync(
        string userId,
        CancellationToken cancellationToken = default);
}
