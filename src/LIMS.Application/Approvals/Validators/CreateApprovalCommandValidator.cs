using LIMS.Application.Abstractions.Validation;
using LIMS.Application.Approvals.Commands;
using LIMS.Domain.Approvals.Enums;

namespace LIMS.Application.Approvals.Validators;

public sealed class CreateApprovalCommandValidator
    : AbstractValidator<CreateApprovalCommand>
{
    public CreateApprovalCommandValidator()
    {
        RuleFor(x => x.SubjectType)
            .Must(value => Enum.IsDefined(typeof(ApprovalSubjectType), value))
            .WithMessage("Approval subject type is invalid.");

        RuleFor(x => x.SubjectId)
            .NotEmpty()
            .WithMessage("Subject ID is required.");

        RuleFor(x => x.Title)
            .MaximumLength(200)
            .WithMessage("Title cannot exceed 200 characters.");

        RuleFor(x => x.Description)
            .MaximumLength(4000)
            .WithMessage("Description cannot exceed 4000 characters.");

        RuleFor(x => x.RequiredApprovalCount)
            .Must(value => value > 0)
            .WithMessage("Required approval count must be greater than zero.");
    }
}
