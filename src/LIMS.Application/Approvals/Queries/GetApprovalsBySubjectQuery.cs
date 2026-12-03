
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Approvals.DTOs;
using LIMS.Domain.Approvals.Enums;

namespace LIMS.Application.Approvals.Queries;

public sealed record GetApprovalsBySubjectQuery(
    ApprovalSubjectType SubjectType,
    Guid SubjectId) : IQuery<IReadOnlyCollection<ApprovalDto>>;
