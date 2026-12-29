using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuranSchool.Application.Features.Activity.Get;
using QuranSchool.Application.Features.Auth.Login;
using QuranSchool.Application.Features.Users.Register;
using QuranSchool.Domain.Abstractions;
using QuranSchool.Domain.Enums;
using QuranSchool.Infrastructure.Persistence;
using QuranSchool.IntegrationTests.Abstractions;
using Xunit;

namespace QuranSchool.IntegrationTests.Features.Security;

public class ActivityTests : FunctionalTest
{
    private const string Password = "blue river 7";

    private async Task LoginAsync(string username, string password)
    {
        HttpClient.DefaultRequestHeaders.Authorization = null;
        var response = await HttpClient.PostAsJsonAsync("api/auth/login", new LoginCommand(username, password));
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        HttpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.Token);
    }

    private async Task<Guid> PostAsync(string path, object body)
    {
        var response = await HttpClient.PostAsJsonAsync(path, body);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return await response.Content.ReadFromJsonAsync<Guid>();
    }

    private Task<Guid> RegisterAsync(string username, string fullName, UserRole role) =>
        PostAsync("api/users/register", new RegisterUserCommand(username, Password, fullName, role));

    private async Task<PagedList<ActivityResponse>> ReadAsync(string query = "") =>
        (await HttpClient.GetFromJsonAsync<PagedList<ActivityResponse>>("api/activity" + query))!;

    private static string Line(ActivityResponse e) => $"{e.Action} {e.Kind}: {e.Name} [{string.Join(',', e.Fields)}]";

    [Fact]
    public async Task Changes_ShouldBeRecorded_WithTheirNames()
    {
        await LoginAsync("admin", "admin123");
        var student = await (await RegisterStudentAsync("amine", Password, "Amine Haddad")).Content.ReadFromJsonAsync<Guid>();
        var parent = await RegisterAsync("nadia", "Nadia Haddad", UserRole.Parent);
        var teacher = await RegisterAsync("karim", "Karim Mansouri", UserRole.Teacher);
        var schoolClass = await PostAsync("api/classes", new { name = "Class A" });
        var subject = await PostAsync("api/subjects", new { name = "Tajweed" });
        var group = await PostAsync("api/allocations", new { teacherId = teacher, classId = schoolClass, subjectId = subject });
        await PostAsync("api/lessons", new { allocationId = group, day = 0, startTime = "08:00:00", endTime = "09:00:00" });
        await PostAsync("api/enrollments", new { studentId = student, classId = schoolClass });
        await HttpClient.PostAsJsonAsync($"api/users/{parent}/students", student);
        await HttpClient.DeleteAsync($"api/users/{parent}/students/{student}");
        var path = $"api/users/{student}";
        await HttpClient.PutAsJsonAsync(path, new { fullName = "Amine H", password = "green river 8", phoneNumber = "+1 555" });
        // Nothing changes, so nothing is recorded.
        await HttpClient.PutAsJsonAsync(path, new { fullName = "Amine H" });
        await HttpClient.DeleteAsync(path);

        var activity = await ReadAsync();
        activity.Items.Select(Line).Reverse().Should().Equal(
            "Added Person: Amine Haddad []",
            "Added ParentLink: Parent Sample · Amine Haddad []",
            "Added Person: Nadia Haddad []",
            "Added Person: Karim Mansouri []",
            "Added Class: Class A []",
            "Added Subject: Tajweed []",
            "Added Group: Tajweed · Class A · Karim Mansouri []",
            "Added Lesson: Tajweed · Class A []",
            "Added Enrollment: Amine Haddad · Class A []",
            "Added ParentLink: Nadia Haddad · Amine Haddad []",
            "Deleted ParentLink: Nadia Haddad · Amine Haddad []",
            "Changed Person: Amine H [FullName,Password,PhoneNumber]",
            "Deleted Person: Amine H []");
        activity.Items.Should().OnlyContain(e => e.AdminName == "System Administrator");
        activity.Items[0].ItemId.Should().Be(student);
        activity.Items[0].At.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));

        var page = await ReadAsync("?page=2&pageSize=5");
        page.TotalCount.Should().Be(13);
        page.Items.Select(e => e.Kind).Should().Equal("Lesson", "Group", "Subject", "Class", "Person");
        (await HttpClient.GetAsync("api/activity?pageSize=101")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await HttpClient.GetAsync("api/activity?page=0")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task RefusedChanges_AndOtherPeople_ShouldNotBeRecorded()
    {
        await LoginAsync("admin", "admin123");
        await RegisterAsync("karim", "Karim Mansouri", UserRole.Teacher);
        (await HttpClient.PostAsJsonAsync("api/users/register", new RegisterUserCommand("karim", Password, "Other", UserRole.Teacher)))
            .StatusCode.Should().Be(HttpStatusCode.Conflict);

        await LoginAsync("karim", Password);
        (await HttpClient.PutAsJsonAsync("api/profile", new { phoneNumber = "+1 555" })).StatusCode.Should().Be(HttpStatusCode.OK);
        (await HttpClient.GetAsync("api/activity")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        await LoginAsync("admin", "admin123");
        (await ReadAsync()).Items.Select(Line).Should().Equal("Added Person: Karim Mansouri []");
    }

    [Fact]
    public async Task OldActivity_ShouldBeRemoved_AfterAYear()
    {
        await LoginAsync("admin", "admin123");
        await PostAsync("api/classes", new { name = "Old" });
        await PostAsync("api/classes", new { name = "Recent" });
        using (var scope = ServiceProvider.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var (old, recent) = (DateTime.UtcNow.AddDays(-366), DateTime.UtcNow.AddDays(-364));
            await context.Activity.Where(e => e.Name == "Old").ExecuteUpdateAsync(e => e.SetProperty(x => x.At, old));
            await context.Activity.Where(e => e.Name == "Recent").ExecuteUpdateAsync(e => e.SetProperty(x => x.At, recent));
        }

        await PostAsync("api/classes", new { name = "New" });

        (await ReadAsync()).Items.Select(e => e.Name).Should().Equal("New", "Recent");
    }

    [Fact]
    public async Task WeakPasswords_ShouldBeRefused_WithTheReason()
    {
        await LoginAsync("admin", "admin123");
        async Task<string> RefusedAsync(string username, string password, UserRole role)
        {
            var response = role == UserRole.Student
                ? await RegisterStudentAsync(username, password, "Name")
                : await HttpClient.PostAsJsonAsync("api/users/register", new RegisterUserCommand(username, password, "Name", role));
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            return await response.Content.ReadAsStringAsync();
        }

        (await RefusedAsync("omar", "river 7", UserRole.Student)).Should().Contain("at least 8 characters");
        (await RefusedAsync("salma", "blue river7", UserRole.Admin)).Should().Contain("at least 12 characters");
        (await RefusedAsync("amine", "amine2026", UserRole.Student)).Should().Contain("too easy to guess");
    }
}
