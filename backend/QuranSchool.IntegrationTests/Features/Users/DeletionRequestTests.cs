using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using QuranSchool.Application.Abstractions.Authentication;
using QuranSchool.Application.Features.Auth.Login;
using QuranSchool.Application.Features.Profile.Get;
using QuranSchool.Application.Features.Users.GetDeletionRequests;
using QuranSchool.Domain.Entities;
using QuranSchool.Domain.Enums;
using QuranSchool.Infrastructure.Persistence;
using QuranSchool.IntegrationTests.Abstractions;
using Xunit;

namespace QuranSchool.IntegrationTests.Features.Users;

public class DeletionRequestTests : FunctionalTest
{
    private const string Password = "River123!";
    private const string MyRequest = "api/profile/deletion-request";

    private AuthenticationHeaderValue? _admin, _student;
    private Guid _studentId;

    private async Task<HttpResponseMessage> LoginAsync(string username, string password)
    {
        HttpClient.DefaultRequestHeaders.Authorization = null;
        return await HttpClient.PostAsJsonAsync("api/auth/login", new LoginCommand(username, password));
    }

    private async Task<AuthenticationHeaderValue> GetTokenAsync(string username, string password)
    {
        var response = await LoginAsync(username, password);
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        return new AuthenticationHeaderValue("Bearer", login!.Token);
    }

    private async Task ArrangeAsync()
    {
        using var scope = ServiceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var hash = scope.ServiceProvider.GetRequiredService<IPasswordHasher>().Hash(Password);
        var student = User.Create("student1", hash, "Student One", UserRole.Student).Value;
        context.Add(student);
        await context.SaveChangesAsync();
        _studentId = student.Id;
        _admin = await GetTokenAsync("admin", "admin123");
        _student = await GetTokenAsync("student1", Password);
    }

    private async Task<HttpStatusCode> SendAsync(AuthenticationHeaderValue? user, HttpMethod method, string path)
    {
        HttpClient.DefaultRequestHeaders.Authorization = user;
        return (await HttpClient.SendAsync(new HttpRequestMessage(method, path))).StatusCode;
    }

    [Fact]
    public async Task Account_ShouldOnlyBeDeleted_WhenAnAdminAccepts()
    {
        await ArrangeAsync();
        var accept = $"api/users/{_studentId}/deletion-request/accept";

        (await SendAsync(_admin, HttpMethod.Post, accept)).Should().Be(HttpStatusCode.NotFound);
        (await SendAsync(_student, HttpMethod.Post, MyRequest)).Should().Be(HttpStatusCode.OK);
        (await SendAsync(_student, HttpMethod.Post, accept)).Should().Be(HttpStatusCode.Forbidden);
        (await HttpClient.GetFromJsonAsync<ProfileResponse>("api/profile"))!.DeletionRequestedAt.Should().NotBeNull();

        HttpClient.DefaultRequestHeaders.Authorization = _admin;
        var requests = await HttpClient.GetFromJsonAsync<List<DeletionRequestResponse>>("api/users/deletion-requests");
        requests.Should().ContainSingle().Which.UserId.Should().Be(_studentId);

        (await SendAsync(_admin, HttpMethod.Post, accept)).Should().Be(HttpStatusCode.OK);
        (await LoginAsync("student1", Password)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Parent_ShouldBeDeletedOnRequest_AndKeepTheirChild()
    {
        await ArrangeAsync();
        Guid parentId;
        using (var scope = ServiceProvider.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var hash = scope.ServiceProvider.GetRequiredService<IPasswordHasher>().Hash(Password);
            var parent = User.Create("parent1", hash, "Parent One", UserRole.Parent).Value;
            context.Add(parent);
            await context.SaveChangesAsync();
            parentId = parent.Id;
        }

        HttpClient.DefaultRequestHeaders.Authorization = _admin;
        (await HttpClient.PostAsJsonAsync($"api/users/{parentId}/students", _studentId))
            .IsSuccessStatusCode.Should().BeTrue();
        var parentToken = await GetTokenAsync("parent1", Password);

        (await SendAsync(parentToken, HttpMethod.Post, MyRequest)).Should().Be(HttpStatusCode.OK);
        (await SendAsync(parentToken, HttpMethod.Delete, MyRequest)).Should().Be(HttpStatusCode.OK);
        (await SendAsync(parentToken, HttpMethod.Post, MyRequest)).Should().Be(HttpStatusCode.OK);
        (await SendAsync(_admin, HttpMethod.Post, $"api/users/{parentId}/deletion-request/accept"))
            .Should().Be(HttpStatusCode.OK);

        (await LoginAsync("parent1", Password)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await LoginAsync("student1", Password)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Request_ShouldBeRemoved_WhenRejectedOrCancelled()
    {
        await ArrangeAsync();

        await SendAsync(_student, HttpMethod.Post, MyRequest);
        (await SendAsync(_admin, HttpMethod.Post, $"api/users/{_studentId}/deletion-request/reject"))
            .Should().Be(HttpStatusCode.OK);
        await AssertNoRequestAsync();

        await SendAsync(_student, HttpMethod.Post, MyRequest);
        (await SendAsync(_student, HttpMethod.Delete, MyRequest)).Should().Be(HttpStatusCode.OK);
        await AssertNoRequestAsync();
    }

    private async Task AssertNoRequestAsync()
    {
        HttpClient.DefaultRequestHeaders.Authorization = _student;
        (await HttpClient.GetFromJsonAsync<ProfileResponse>("api/profile"))!.DeletionRequestedAt.Should().BeNull();
    }
}
