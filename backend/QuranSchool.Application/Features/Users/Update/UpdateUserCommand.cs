using MediatR;
using QuranSchool.Domain.Abstractions;

namespace QuranSchool.Application.Features.Users.Update;

/// <summary>
/// A contact detail that is null keeps its value, and an empty one is removed.
/// </summary>
public record UpdateUserCommand(
    Guid UserId,
    string FullName,
    string? Password,
    string? Email = null,
    string? PhoneNumber = null,
    string? Address = null) : IRequest<Result>;
