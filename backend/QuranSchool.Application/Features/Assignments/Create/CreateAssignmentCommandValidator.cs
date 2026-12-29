using FluentValidation;
using QuranSchool.Application.Common;

namespace QuranSchool.Application.Features.Assignments.Create;

public class CreateAssignmentCommandValidator : AbstractValidator<CreateAssignmentCommand>
{
    public CreateAssignmentCommandValidator()
    {
        RuleFor(x => x.AllocationId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MustBeWrittenText();
        RuleFor(x => x.DescriptionFormat).MustBeTextFormat();
        RuleFor(x => x.FileIds).MustNotHaveTooManyFiles();
        RuleFor(x => x.DueDate).NotEmpty().GreaterThanOrEqualTo(_ => SchoolDate.Today);
    }
}
