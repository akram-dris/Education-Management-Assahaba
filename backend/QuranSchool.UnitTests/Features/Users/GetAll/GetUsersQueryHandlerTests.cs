using FluentAssertions;
using NSubstitute;
using Xunit;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Application.Features.Users.GetAll;
using QuranSchool.Domain.Entities;
using QuranSchool.Domain.Abstractions;
using QuranSchool.Domain.Enums;

namespace QuranSchool.UnitTests.Features.Users.GetAll;

public class GetUsersQueryHandlerTests
{
    private readonly IUserRepository _userRepositoryMock;
    private readonly IAdminReadRepository _adminRepositoryMock;
    private readonly GetUsersQueryHandler _handler;

    public GetUsersQueryHandlerTests()
    {
        _userRepositoryMock = Substitute.For<IUserRepository>();
        _adminRepositoryMock = Substitute.For<IAdminReadRepository>();
        _handler = new GetUsersQueryHandler(_userRepositoryMock, _adminRepositoryMock);
    }

    [Fact]
    public async Task Handle_ShouldReturnPagedList()
    {
        var query = new GetUsersQuery(Page: 1, PageSize: 10);
        var users = new List<User> { User.Create("u", "p", "f", UserRole.Student).Value };
        var pagedList = new PagedList<User>(users, 1, 1, 10);
        
        _userRepositoryMock.GetPagedAsync(query.SearchTerm, query.Role, query.Page, query.PageSize, Arg.Any<CancellationToken>())
            .Returns(pagedList);
        _adminRepositoryMock.GetUserListItemsAsync(users, Arg.Any<CancellationToken>())
            .Returns([new UserListItemResponse(users[0].Id, "u", "f", "Student", ["Class A"], [], 0)]);

        var result = await _handler.Handle(query, default);

        result.IsSuccess.Should().BeTrue();
        result.Value.Items.Should().HaveCount(1);
    }
}
