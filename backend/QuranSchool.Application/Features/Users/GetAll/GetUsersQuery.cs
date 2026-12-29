using MediatR;
using QuranSchool.Domain.Abstractions;
using QuranSchool.Domain.Enums;

namespace QuranSchool.Application.Features.Users.GetAll;

public record UserResponse(Guid Id, string Username, string FullName, string Role);

/// <param name="Classes">The classes of a student.</param>
/// <param name="Subjects">The subjects a teacher gives.</param>
/// <param name="ChildrenCount">How many students a parent follows.</param>
public record UserListItemResponse(
    Guid Id,
    string Username,
    string FullName,
    string Role,
    List<string> Classes,
    List<string> Subjects,
    int ChildrenCount);

public record GetUsersQuery(
    UserRole? Role = null, 
    string? SearchTerm = null, 
    int Page = 1, 
    int PageSize = 10) : IRequest<Result<PagedList<UserListItemResponse>>>;
