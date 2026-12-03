using LIMS.Application.Abstractions.Validation;
using LIMS.Application.Approvals.Commands;
using LIMS.Domain.Approvals.Enums;

namespace LIMS.Application.Approvals.Validators;

public sealed class RecordApprovalDecisionCommandValidator
    : AbstractValidator<RecordApprovalDecisionCommand>
{
    public RecordApprovalDecisionCommandValidator()
    {
        RuleFor(x => x.ApprovalId)
            .NotEmpty()
            .WithMessage("Approval ID is required.");

        RuleFor(x => x.Decision)
            .Must(value => Enum.IsDefined(typeof(ApprovalDecision), value))
            .WithMessage("Approval decision is invalid.");

        RuleFor(x => x.Comments)
            .MaximumLength(4000)
            .WithMessage("Comments cannot exceed 4000 characters.");

        RuleFor(x => x.Comments)
            .Must((command, comments) =>
                command.Decision is not (
                    ApprovalDecision.Reject or
                    ApprovalDecision.ReturnForRevision)
                || !string.IsNullOrWhiteSpace(comments))
            .WithMessage(
                "Comments are required for rejection or return for revision.");
    }
}
