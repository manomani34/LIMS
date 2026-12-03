using LIMS.Application.Abstractions.Validation;
using LIMS.Application.Approvals.Commands;

namespace LIMS.Application.Approvals.Validators;

public sealed class AddApprovalReviewerCommandValidator
    : AbstractValidator<AddApprovalReviewerCommand>
{
    public AddApprovalReviewerCommandValidator()
    {
        RuleFor(x => x.ApprovalId)
            .NotEmpty()
            .WithMessage("Approval ID is required.");

        RuleFor(x => x.ReviewerUserId)
            .NotEmpty()
            .WithMessage("Reviewer user ID is required.")
            .MaximumLength(150)
            .WithMessage("Reviewer user ID cannot exceed 150 characters.");

        RuleFor(x => x.Sequence)
            .Must(value => value > 0)
            .WithMessage("Reviewer sequence must be greater than zero.");
    }
}
