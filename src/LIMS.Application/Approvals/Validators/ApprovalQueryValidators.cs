using LIMS.Application.Abstractions.Validation;
using LIMS.Application.Approvals.Queries;
using LIMS.Domain.Approvals.Enums;

namespace LIMS.Application.Approvals.Validators;

public sealed class GetApprovalByIdQueryValidator
    : AbstractValidator<GetApprovalByIdQuery>
{
    public GetApprovalByIdQueryValidator()
    {
        RuleFor(x => x.ApprovalId)
            .NotEmpty()
            .WithMessage("Approval ID is required.");
    }
}

public sealed class GetApprovalsBySubjectQueryValidator
    : AbstractValidator<GetApprovalsBySubjectQuery>
{
    public GetApprovalsBySubjectQueryValidator()
    {
        RuleFor(x => x.SubjectType)
            .Must(value => Enum.IsDefined(typeof(ApprovalSubjectType), value))
            .WithMessage("Approval subject type is invalid.");

        RuleFor(x => x.SubjectId)
            .NotEmpty()
            .WithMessage("Subject ID is required.");
    }
}

public sealed class GetMyApprovalsQueryValidator
    : AbstractValidator<GetMyApprovalsQuery>
{
    public GetMyApprovalsQueryValidator()
    {
    }
}

public sealed class GetPendingApprovalsQueryValidator
    : AbstractValidator<GetPendingApprovalsQuery>
{
    public GetPendingApprovalsQueryValidator()
    {
    }
}
