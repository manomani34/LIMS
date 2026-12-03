
using LIMS.Application.Abstractions.Validation;
using LIMS.Application.Approvals.Commands;

namespace LIMS.Application.Approvals.Validators;

public sealed class CancelApprovalCommandValidator
    : AbstractValidator<CancelApprovalCommand>
{
    public CancelApprovalCommandValidator()
    {
        RuleFor(x => x.ApprovalId)
            .NotEmpty()
            .WithMessage("Approval ID is required.");

        RuleFor(x => x.Reason)
            .MaximumLength(2000)
            .WithMessage("Cancellation reason cannot exceed 2000 characters.");
    }
}
