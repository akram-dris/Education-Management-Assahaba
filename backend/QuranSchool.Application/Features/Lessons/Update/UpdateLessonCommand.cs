using MediatR;
using QuranSchool.Domain.Abstractions;

namespace QuranSchool.Application.Features.Lessons.Update;

public record UpdateLessonCommand(
    Guid LessonId,
    Guid AllocationId,
    DayOfWeek Day,
    TimeOnly StartTime,
    TimeOnly EndTime) : IRequest<Result>;
