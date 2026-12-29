using MediatR;
using QuranSchool.Domain.Abstractions;

namespace QuranSchool.Application.Features.Enrollments.GetAll;

public record EnrollmentResponse(Guid Id, Guid ClassId, Guid StudentId, string Username, string FullName);

public record GetAllEnrollmentsQuery : IRequest<Result<List<EnrollmentResponse>>>;
