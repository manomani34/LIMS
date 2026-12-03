
using LIMS.Application.Abstractions.Persistence;
using LIMS.Domain.Workflows;
using LIMS.Domain.Workflows.Enums;

namespace LIMS.Application.Workflows.Abstractions;

public interface IWorkflowDefinitionRepository
    : IRepository<WorkflowDefinition, Guid>
{
    Task<WorkflowDefinition?> GetWithDetailsAsync(
        Guid workflowDefinitionId,
        CancellationToken cancellationToken = default);

    Task<WorkflowDefinition?> GetByCodeAndVersionAsync(
        string code,
        int version,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<WorkflowDefinition>> GetByStatusAsync(
        WorkflowDefinitionStatus status,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<WorkflowDefinition>> GetAllActiveAsync(
        CancellationToken cancellationToken = default);
}
