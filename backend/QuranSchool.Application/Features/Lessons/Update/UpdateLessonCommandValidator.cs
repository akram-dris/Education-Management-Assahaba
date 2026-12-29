using FluentValidation;

namespace QuranSchool.Application.Features.Lessons.Update;

public class UpdateLessonCommandValidator : AbstractValidator<UpdateLessonCommand>
{
    public UpdateLessonCommandValidator()
    {
        RuleFor(x => x.AllocationId).NotEmpty();
        RuleFor(x => x.Day).IsInEnum();
        RuleFor(x => x.EndTime).GreaterThan(x => x.StartTime);
    }
}
