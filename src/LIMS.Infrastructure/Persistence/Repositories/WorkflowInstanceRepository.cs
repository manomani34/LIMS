
using LIMS.Application.Workflows.Abstractions;
using LIMS.Domain.Workflows;
using LIMS.Domain.Workflows.Enums;
using Microsoft.EntityFrameworkCore;

namespace LIMS.Infrastructure.Persistence.Repositories;

public sealed class WorkflowInstanceRepository
    : GenericRepository<WorkflowInstance, Guid>,
      IWorkflowInstanceRepository
{
    public WorkflowInstanceRepository(LimsDbContext context)
        : base(context)
    {
    }

    public async Task<WorkflowInstance?> GetWithDetailsAsync(
        Guid workflowInstanceId,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(x => x.Tasks)
            .FirstOrDefaultAsync(
                x => x.Id == workflowInstanceId,
                cancellationToken);
    }

    public async Task<IReadOnlyCollection<WorkflowInstance>> GetByReferenceAsync(
        string referenceType,
        Guid referenceId,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Where(x =>
                x.ReferenceType == referenceType &&
                x.ReferenceId == referenceId)
            .OrderByDescending(x => x.StartedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<WorkflowInstance>> GetByDefinitionIdAsync(
        Guid workflowDefinitionId,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Where(x => x.WorkflowDefinitionId == workflowDefinitionId)
            .OrderByDescending(x => x.StartedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<WorkflowInstance>> GetByStatusAsync(
        WorkflowInstanceStatus status,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Where(x => x.Status == status)
            .OrderByDescending(x => x.StartedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<WorkflowInstance>> GetByStartedByUserIdAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Where(x => x.StartedByUserId == userId)
            .OrderByDescending(x => x.StartedAt)
            .ToListAsync(cancellationToken);
    }
}
