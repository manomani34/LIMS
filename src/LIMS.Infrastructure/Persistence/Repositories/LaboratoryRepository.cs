using LIMS.Application.Laboratories.Interfaces;
using LIMS.Domain.Laboratories;
using LIMS.Domain.Laboratories.Entities;
using Microsoft.EntityFrameworkCore;

namespace LIMS.Infrastructure.Persistence.Repositories;

public sealed class LaboratoryRepository
    : GenericRepository<Laboratory, Guid>, ILaboratoryRepository
{
    private readonly LimsDbContext _context;

    public LaboratoryRepository(LimsDbContext context)
        : base(context)
    {
        _context = context;
    }

    public Task<bool> ExistsByCodeAsync(
        string code,
        CancellationToken cancellationToken = default)
        => DbSet.AnyAsync(
            x => x.Code == code,
            cancellationToken);

    public Task<Laboratory?> GetByCodeAsync(
        string code,
        CancellationToken cancellationToken = default)
        => DbSet.FirstOrDefaultAsync(
            x => x.Code == code,
            cancellationToken);

    public Task<Laboratory?> GetWithMembersAsync(
        Guid laboratoryId,
        CancellationToken cancellationToken = default)
        => DbSet
            .Include(x => x.Members)
            .FirstOrDefaultAsync(
                x => x.Id == laboratoryId,
                cancellationToken);

    public async Task<IReadOnlyCollection<Laboratory>>
        GetByUserIdAsync(
            string userId,
            CancellationToken cancellationToken = default)
        => await DbSet
            .Where(x => x.Members.Any(
                member => member.UserId == userId))
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyCollection<Laboratory>>
        GetAllAsync(
            CancellationToken cancellationToken = default)
        => await DbSet
            .Include(x => x.Members)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

    public void AddMember(LaboratoryMember member)
    {
        ArgumentNullException.ThrowIfNull(member);

        _context.Set<LaboratoryMember>().Add(member);
    }
}
