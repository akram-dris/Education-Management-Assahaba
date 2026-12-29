using MediatR;
using QuranSchool.Application.Features.Users.GetById;
using QuranSchool.Domain.Abstractions;

namespace QuranSchool.Application.Features.Dashboard.Get;

/// <summary>A subject of a class whose teacher no longer has an account.</summary>
public record GroupWithoutTeacherResponse(
    Guid AllocationId,
    Guid ClassId,
    string ClassName,
    Guid SubjectId,
    string SubjectName);

/// <summary>The size of the school, and what an admin still has to set up.</summary>
/// <param name="BlockedStudents">Students who cannot log in, because a parent refused or withdrew the agreement.</param>
public record DashboardResponse(
    int Students,
    int Teachers,
    int Parents,
    int Admins,
    int Classes,
    int Subjects,
    int Lessons,
    int DeletionRequests,
    int BlockedStudents,
    List<PersonResponse> StudentsWithoutClass,
    List<PersonResponse> ParentsWithoutChildren,
    List<GroupWithoutTeacherResponse> GroupsWithoutTeacher);

public record GetDashboardQuery : IRequest<Result<DashboardResponse>>;
