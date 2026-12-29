using MediatR;
using QuranSchool.Domain.Abstractions;
using QuranSchool.Domain.Enums;

namespace QuranSchool.Application.Features.Users.Register;

/// <param name="FullName">Not used for a student: the name is the one the parent agreed for.</param>
/// <param name="AgreementId">Needed for a student: the agreement of a parent for this child.</param>
public record RegisterUserCommand(
    string Username,
    string Password,
    string FullName,
    UserRole Role,
    Guid? AgreementId = null) : IRequest<Result<Guid>>;
