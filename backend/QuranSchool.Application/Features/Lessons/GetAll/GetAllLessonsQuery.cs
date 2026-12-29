using MediatR;
using QuranSchool.Domain.Abstractions;

namespace QuranSchool.Application.Features.Lessons.GetAll;

/// <param name="Day">0 is Sunday, 6 is Saturday.</param>
public record SchoolLessonResponse(
    Guid Id,
    Guid AllocationId,
    DayOfWeek Day,
    TimeOnly StartTime,
    TimeOnly EndTime,
    Guid ClassId,
    string ClassName,
    string SubjectName,
    string TeacherName);

public record GetAllLessonsQuery : IRequest<Result<List<SchoolLessonResponse>>>;
