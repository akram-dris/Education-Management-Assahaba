using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using QuranSchool.API.Controllers;
using QuranSchool.Application.Features.Auth.Login;
using QuranSchool.Application.Features.Auth.Logout;
using QuranSchool.Application.Features.Auth.Refresh;
using QuranSchool.Application.Features.Users.Register;
using QuranSchool.Domain.Enums;
using QuranSchool.IntegrationTests.Abstractions;
using Xunit;

namespace QuranSchool.IntegrationTests.Features.Security;

public class SessionTests : FunctionalTest
{
    private const string Password = "River123!";

    [Fact]
    public async Task DeletedUser_ShouldLoseAccessAtOnce()
    {
        var admin = await LoginAsync("admin", "admin123");
        var id = await AddStudentAsync(admin);
        var student = await LoginAsync("student", Password, true);
        (await GetProfileAsync(student.Token)).Should().Be(HttpStatusCode.OK);

        Use(admin.Token);
        (await HttpClient.DeleteAsync($"api/users/{id}")).EnsureSuccessStatusCode();

        (await GetProfileAsync(student.Token)).Should().Be(HttpStatusCode.Unauthorized);
        (await RefreshAsync(student.RefreshToken!)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task NewPassword_ShouldEndAllOtherSessions()
    {
        var admin = await LoginAsync("admin", "admin123");
        var id = await AddStudentAsync(admin);
        var stolen = await LoginAsync("student", Password, true);
        var own = await LoginAsync("student", Password, true);

        Use(own.Token);
        var response = await HttpClient.PutAsJsonAsync(
            "api/profile/password", new ChangePasswordRequest(Password, "Changed123!", true));
        var next = (await response.Content.ReadFromJsonAsync<LoginResponse>())!;

        foreach (var ended in new[] { stolen, own })
        {
            (await GetProfileAsync(ended.Token)).Should().Be(HttpStatusCode.Unauthorized);
            (await RefreshAsync(ended.RefreshToken!)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        (await GetProfileAsync(next.Token)).Should().Be(HttpStatusCode.OK);
        (await RefreshAsync(next.RefreshToken!)).StatusCode.Should().Be(HttpStatusCode.OK);

        // A name change keeps the session, a password that the admin sets ends it.
        Use(admin.Token);
        (await HttpClient.PutAsJsonAsync($"api/users/{id}", new UpdateUserRequest("New Name", null))).EnsureSuccessStatusCode();
        (await GetProfileAsync(next.Token)).Should().Be(HttpStatusCode.OK);
        Use(admin.Token);
        (await HttpClient.PutAsJsonAsync($"api/users/{id}", new UpdateUserRequest("New Name", "Another123!"))).EnsureSuccessStatusCode();
        (await GetProfileAsync(next.Token)).Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Phone_ShouldStayLoggedIn_UntilTheLogout()
    {
        await AddStudentAsync(await LoginAsync("admin", "admin123"));
        var phone = await LoginAsync("student", Password, true);
        var other = await LoginAsync("student", Password, true);

        // Twice: the first answer can get lost.
        for (var i = 0; i < 2; i++)
        {
            var renewed = await (await RefreshAsync(phone.RefreshToken!)).Content.ReadFromJsonAsync<LoginResponse>();
            renewed!.RefreshToken.Should().Be(phone.RefreshToken);
            (await GetProfileAsync(renewed.Token)).Should().Be(HttpStatusCode.OK);
        }

        (await HttpClient.PostAsJsonAsync("api/auth/logout", new LogoutCommand(phone.RefreshToken!))).EnsureSuccessStatusCode();
        (await RefreshAsync(phone.RefreshToken!)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await RefreshAsync(other.RefreshToken!)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await RefreshAsync("made up")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Guessing_ShouldStop_WithoutBlockingOthers()
    {
        await AddStudentAsync(await LoginAsync("admin", "admin123"));
        for (var i = 0; i < 5; i++)
        {
            (await SendLoginAsync("student", $"wrong {i}")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        var blocked = await SendLoginAsync("student", Password);
        blocked.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        (await blocked.Content.ReadAsStringAsync()).Should().Contain("Auth.TooManyAttempts");
        await LoginAsync("admin", "admin123");
    }

    private Task<HttpResponseMessage> SendLoginAsync(string username, string password, bool stay = false) =>
        HttpClient.PostAsJsonAsync("api/auth/login", new LoginCommand(username, password, stay));

    private async Task<LoginResponse> LoginAsync(string username, string password, bool stay = false)
    {
        var response = await SendLoginAsync(username, password, stay);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<LoginResponse>())!;
    }

    private async Task<Guid> AddStudentAsync(LoginResponse admin)
    {
        Use(admin.Token);
        var response = await RegisterStudentAsync("student", Password, "Student");
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Guid>();
    }

    private Task<HttpResponseMessage> RefreshAsync(string token) =>
        HttpClient.PostAsJsonAsync("api/auth/refresh", new RefreshSessionCommand(token));

    private void Use(string token) =>
        HttpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

    private async Task<HttpStatusCode> GetProfileAsync(string token)
    {
        Use(token);
        return (await HttpClient.GetAsync("api/profile")).StatusCode;
    }
}
