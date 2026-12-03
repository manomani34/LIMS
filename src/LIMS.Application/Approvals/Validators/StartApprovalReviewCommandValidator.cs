
using LIMS.Application.Abstractions.Validation;
using LIMS.Application.Approvals.Commands;

namespace LIMS.Application.Approvals.Validators;

public sealed class StartApprovalReviewCommandValidator
    : AbstractValidator<StartApprovalReviewCommand>
{
    public StartApprovalReviewCommandValidator()
    {
        RuleFor(x => x.ApprovalId)
            .NotEmpty()
            .WithMessage("Approval ID is required.");
    }
}
