
using LIMS.Application.Workflows.Abstractions;
using LIMS.Domain.Workflows;
using LIMS.Domain.Workflows.Enums;
using Microsoft.EntityFrameworkCore;

namespace LIMS.Infrastructure.Persistence.Repositories;

public sealed class WorkflowDefinitionRepository
    : GenericRepository<WorkflowDefinition, Guid>,
      IWorkflowDefinitionRepository
{
    public WorkflowDefinitionRepository(LimsDbContext context)
        : base(context)
    {
    }

    public async Task<WorkflowDefinition?> GetWithDetailsAsync(
        Guid workflowDefinitionId,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(x => x.Steps)
            .FirstOrDefaultAsync(
                x => x.Id == workflowDefinitionId,
                cancellationToken);
    }

    public async Task<WorkflowDefinition?> GetByCodeAndVersionAsync(
        string code,
        int version,
        CancellationToken cancellationToken = default)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();

        return await DbSet
            .AsNoTracking()
            .Include(x => x.Steps)
            .FirstOrDefaultAsync(
                x => x.Code == normalizedCode &&
                     x.Version == version,
                cancellationToken);
    }

    public async Task<IReadOnlyCollection<WorkflowDefinition>> GetByStatusAsync(
        WorkflowDefinitionStatus status,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Where(x => x.Status == status)
            .OrderBy(x => x.Code)
            .ThenByDescending(x => x.Version)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<WorkflowDefinition>> GetAllActiveAsync(
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Where(x => x.Status == WorkflowDefinitionStatus.Active)
            .OrderBy(x => x.Code)
            .ThenByDescending(x => x.Version)
            .ToListAsync(cancellationToken);
    }
}
