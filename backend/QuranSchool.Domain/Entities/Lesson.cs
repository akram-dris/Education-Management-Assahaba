using QuranSchool.Domain.Abstractions;
using QuranSchool.Domain.Errors;

namespace QuranSchool.Domain.Entities;

/// <summary>A lesson that takes place every week.</summary>
public class Lesson : Entity
{
    private Lesson(Guid allocationId, DayOfWeek day, TimeOnly startTime, TimeOnly endTime)
    {
        AllocationId = allocationId;
        Day = day;
        StartTime = startTime;
        EndTime = endTime;
    }

    private Lesson()
    {
    }

    public Guid AllocationId { get; private set; }
    public DayOfWeek Day { get; private set; }
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }

    public Allocation? Allocation { get; set; }

    public static Result<Lesson> Create(Guid allocationId, DayOfWeek day, TimeOnly startTime, TimeOnly endTime)
    {
        if (allocationId == Guid.Empty)
        {
            return Result<Lesson>.Failure(DomainErrors.Lesson.EmptyAllocationId);
        }

        if (endTime <= startTime)
        {
            return Result<Lesson>.Failure(DomainErrors.Lesson.InvalidTime);
        }

        return new Lesson(allocationId, day, startTime, endTime);
    }

    public Result Update(Guid allocationId, DayOfWeek day, TimeOnly startTime, TimeOnly endTime)
    {
        var result = Create(allocationId, day, startTime, endTime);
        if (result.IsFailure)
        {
            return Result.Failure(result.Error);
        }

        AllocationId = allocationId;
        Day = day;
        StartTime = startTime;
        EndTime = endTime;
        return Result.Success();
    }
}
