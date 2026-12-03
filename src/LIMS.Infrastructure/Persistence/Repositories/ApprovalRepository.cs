
using LIMS.Application.Approvals.Abstractions;
using LIMS.Domain.Approvals;
using LIMS.Domain.Approvals.Enums;
using Microsoft.EntityFrameworkCore;

namespace LIMS.Infrastructure.Persistence.Repositories;

public sealed class ApprovalRepository
    : GenericRepository<Approval, Guid>, IApprovalRepository
{
    public ApprovalRepository(LimsDbContext context)
        : base(context)
    {
    }

    public async Task<Approval?> GetWithDetailsAsync(
        Guid approvalId,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(x => x.Reviewers)
            .Include(x => x.Decisions)
            .FirstOrDefaultAsync(
                x => x.Id == approvalId,
                cancellationToken);
    }

    public async Task<IReadOnlyCollection<Approval>> GetBySubjectAsync(
        ApprovalSubjectType subjectType,
        Guid subjectId,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Where(x =>
                x.SubjectType == subjectType &&
                x.SubjectId == subjectId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<Approval>> GetByRequesterAsync(
        string requestedByUserId,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Where(x => x.RequestedByUserId == requestedByUserId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<Approval>> GetByStatusAsync(
        ApprovalStatus status,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Where(x => x.Status == status)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<Approval>> GetPendingByReviewerAsync(
        string reviewerUserId,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Where(x =>
                x.Status == ApprovalStatus.InReview &&
                x.Reviewers.Any(r =>
                    r.UserId == reviewerUserId &&
                    !r.HasActed))
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }
}
