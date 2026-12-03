
using LIMS.Application.Abstractions.Persistence;
using LIMS.Domain.Approvals;
using LIMS.Domain.Approvals.Enums;

namespace LIMS.Application.Approvals.Abstractions;

public interface IApprovalRepository : IRepository<Approval, Guid>
{
    Task<Approval?> GetWithDetailsAsync(
        Guid approvalId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Approval>> GetBySubjectAsync(
        ApprovalSubjectType subjectType,
        Guid subjectId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Approval>> GetByRequesterAsync(
        string requestedByUserId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Approval>> GetByStatusAsync(
        ApprovalStatus status,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Approval>> GetPendingByReviewerAsync(
        string reviewerUserId,
        CancellationToken cancellationToken = default);
}
