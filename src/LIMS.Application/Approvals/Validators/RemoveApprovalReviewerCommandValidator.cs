
using LIMS.Application.Abstractions.Validation;
using LIMS.Application.Approvals.Commands;

namespace LIMS.Application.Approvals.Validators;

public sealed class RemoveApprovalReviewerCommandValidator
    : AbstractValidator<RemoveApprovalReviewerCommand>
{
    public RemoveApprovalReviewerCommandValidator()
    {
        RuleFor(x => x.ApprovalId)
            .NotEmpty()
            .WithMessage("Approval ID is required.");

        RuleFor(x => x.ReviewerId)
            .NotEmpty()
            .WithMessage("Reviewer ID is required.");
    }
}
