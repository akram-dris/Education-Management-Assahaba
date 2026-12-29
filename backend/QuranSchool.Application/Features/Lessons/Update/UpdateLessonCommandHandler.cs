using MediatR;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Domain.Abstractions;
using QuranSchool.Domain.Errors;

namespace QuranSchool.Application.Features.Lessons.Update;

public sealed class UpdateLessonCommandHandler : IRequestHandler<UpdateLessonCommand, Result>
{
    private readonly ILessonRepository _lessonRepository;
    private readonly IAllocationRepository _allocationRepository;

    public UpdateLessonCommandHandler(ILessonRepository lessonRepository, IAllocationRepository allocationRepository)
    {
        _lessonRepository = lessonRepository;
        _allocationRepository = allocationRepository;
    }

    public async Task<Result> Handle(UpdateLessonCommand request, CancellationToken cancellationToken)
    {
        var lesson = await _lessonRepository.GetByIdAsync(request.LessonId, cancellationToken);
        if (lesson is null)
        {
            return Result.Failure(DomainErrors.Lesson.NotFound);
        }

        if (await _allocationRepository.GetByIdAsync(request.AllocationId, cancellationToken) is null)
        {
            return Result.Failure(DomainErrors.Allocation.NotFound);
        }

        var result = lesson.Update(request.AllocationId, request.Day, request.StartTime, request.EndTime);
        if (result.IsFailure)
        {
            return result;
        }

        await _lessonRepository.UpdateAsync(lesson, cancellationToken);

        return Result.Success();
    }
}
