using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using QuranSchool.Application.Features.Allocations.Create;
using QuranSchool.Application.Features.Assignments.GetMy;
using QuranSchool.Application.Features.Attendance.GetMy;
using QuranSchool.Application.Features.Attendance.Mark;
using QuranSchool.Application.Features.Auth.Login;
using QuranSchool.Application.Features.Classes.Create;
using QuranSchool.Application.Features.Enrollments.Create;
using QuranSchool.Application.Features.Parents.GetChildren;
using QuranSchool.Application.Features.Subjects.Create;
using QuranSchool.Application.Features.Users.GetAll;
using QuranSchool.Application.Features.Users.LinkParent;
using QuranSchool.Application.Features.Users.Register;
using QuranSchool.Domain.Enums;
using QuranSchool.IntegrationTests.Abstractions;
using Xunit;

namespace QuranSchool.IntegrationTests.Features.Parents;

public class ParentsControllerTests : FunctionalTest
{
    private async Task<string> AuthenticateAsync(string username, string password)
    {
        var loginCommand = new LoginCommand(username, password);
        var response = await HttpClient.PostAsJsonAsync("api/auth/login", loginCommand);
        var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
        return result!.Token;
    }

    private void SetAuthToken(string token)
    {
        HttpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    [Fact]
    public async Task GetChildren_ShouldReturnUnauthorized_WhenNotAuthenticated()
    {
        // Act
        var response = await HttpClient.GetAsync("api/parents/children");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetChildren_ShouldReturnForbidden_WhenUserIsStudent()
    {
        // Arrange
        var adminToken = await AuthenticateAsync("admin", "admin123");
        SetAuthToken(adminToken);
        await RegisterStudentAsync("s_p_fob", "River123!", "S");

        SetAuthToken(await AuthenticateAsync("s_p_fob", "River123!"));

        // Act
        var response = await HttpClient.GetAsync("api/parents/children");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetChildren_ShouldReturnChildren_WhenLinked()
    {
        // Arrange
        var adminToken = await AuthenticateAsync("admin", "admin123");
        SetAuthToken(adminToken);

        var parentId = await (await HttpClient.PostAsJsonAsync("api/users/register", new RegisterUserCommand("p_test", "River123!", "P", UserRole.Parent))).Content.ReadFromJsonAsync<Guid>();
        var studentId = await (await RegisterStudentAsync("s_test", "River123!", "S")).Content.ReadFromJsonAsync<Guid>();
        
        await HttpClient.PostAsJsonAsync($"api/users/{parentId}/students", studentId);

        var parentToken = await AuthenticateAsync("p_test", "River123!");
        SetAuthToken(parentToken);

        // Act
        var response = await HttpClient.GetAsync("api/parents/children");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<List<UserResponse>>();
        result.Should().Contain(c => c.Id == studentId);
    }

    [Fact]
    public async Task GetChildAssignments_ShouldReturnEmptyList_WhenChildDoesNotExist()
    {
        // Arrange
        var adminToken = await AuthenticateAsync("admin", "admin123");
        SetAuthToken(adminToken);
        await HttpClient.PostAsJsonAsync("api/users/register", new RegisterUserCommand("p_notfound", "River123!", "P", UserRole.Parent));
        SetAuthToken(await AuthenticateAsync("p_notfound", "River123!"));

        // Act: Use a random GUID for studentId
        var response = await HttpClient.GetAsync($"api/parents/children/{Guid.NewGuid()}/assignments");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<List<AssignmentResponse>>();
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetChildAssignments_ShouldReturnOk()
    {
        // Arrange
        var adminToken = await AuthenticateAsync("admin", "admin123");
        SetAuthToken(adminToken);
        var parentToken = await AuthenticateAsync("p_test", "River123!"); // Reuse from previous if possible or re-create
        
        // Ensure student exists
        var studentId = await (await RegisterStudentAsync("s_asg_p", "River123!", "S")).Content.ReadFromJsonAsync<Guid>();
        var parentId = await (await HttpClient.PostAsJsonAsync("api/users/register", new RegisterUserCommand("p_asg_p", "River123!", "P", UserRole.Parent))).Content.ReadFromJsonAsync<Guid>();
        await HttpClient.PostAsJsonAsync($"api/users/{parentId}/students", studentId);

        SetAuthToken(await AuthenticateAsync("p_asg_p", "River123!"));

        // Act
        var response = await HttpClient.GetAsync($"api/parents/children/{studentId}/assignments");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<List<AssignmentResponse>>();
        result.Should().NotBeNull();
    }

    [Fact]
    public async Task GetChildAssignments_ShouldReturnUnauthorized_WhenNotAuthenticated()
    {
        // Act
        var response = await HttpClient.GetAsync($"api/parents/children/{Guid.NewGuid()}/assignments");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetChildAttendance_ShouldReturnEmptyList_WhenChildDoesNotExist()
    {
        // Arrange
        var adminToken = await AuthenticateAsync("admin", "admin123");
        SetAuthToken(adminToken);
        await HttpClient.PostAsJsonAsync("api/users/register", new RegisterUserCommand("p_att_nf", "River123!", "P", UserRole.Parent));
        SetAuthToken(await AuthenticateAsync("p_att_nf", "River123!"));

        // Act
        var response = await HttpClient.GetAsync($"api/parents/children/{Guid.NewGuid()}/attendance");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<List<AttendanceResponse>>();
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetChildAttendance_ShouldReturnOk()
    {
        // Arrange
        var adminToken = await AuthenticateAsync("admin", "admin123");
        SetAuthToken(adminToken);
        
        var studentId = await (await RegisterStudentAsync("s_att_p2", "River123!", "S")).Content.ReadFromJsonAsync<Guid>();
        var parentId = await (await HttpClient.PostAsJsonAsync("api/users/register", new RegisterUserCommand("p_att_p2", "River123!", "P", UserRole.Parent))).Content.ReadFromJsonAsync<Guid>();
        await HttpClient.PostAsJsonAsync($"api/users/{parentId}/students", studentId);

        SetAuthToken(await AuthenticateAsync("p_att_p2", "River123!"));

        // Act
        var response = await HttpClient.GetAsync($"api/parents/children/{studentId}/attendance");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<List<AttendanceResponse>>();
        result.Should().NotBeNull();
    }

    [Fact]
    public async Task GetChildAttendance_ShouldOnlyShowTheClassesOfTheirOwnChild()
    {
        // Arrange
        async Task<Guid> PostAsync<T>(string path, T body) =>
            await (await HttpClient.PostAsJsonAsync(path, body)).Content.ReadFromJsonAsync<Guid>();

        SetAuthToken(await AuthenticateAsync("admin", "admin123"));
        var teacherId = await PostAsync("api/users/register", new RegisterUserCommand("t_att_own", "River123!", "T", UserRole.Teacher));
        var studentId = await (await RegisterStudentAsync("s_att_own", "River123!", "S")).Content.ReadFromJsonAsync<Guid>();
        var parentId = await PostAsync("api/users/register", new RegisterUserCommand("p_att_own", "River123!", "P", UserRole.Parent));
        await PostAsync("api/users/register", new RegisterUserCommand("p_att_other", "River123!", "P", UserRole.Parent));
        var classId = await PostAsync("api/classes", new CreateClassCommand("C_Att_Own"));
        var subjectId = await PostAsync("api/subjects", new CreateSubjectCommand("S_Att_Own"));
        var allocationId = await PostAsync("api/allocations", new CreateAllocationCommand(teacherId, classId, subjectId));
        await HttpClient.PostAsJsonAsync("api/enrollments", new CreateEnrollmentCommand(studentId, classId));
        await HttpClient.PostAsJsonAsync($"api/users/{parentId}/students", studentId);

        SetAuthToken(await AuthenticateAsync("t_att_own", "River123!"));
        var marked = await HttpClient.PostAsJsonAsync("api/attendance/mark", new MarkAttendanceCommand(
            allocationId,
            DateOnly.FromDateTime(DateTime.UtcNow),
            [new AttendanceRecordDto(studentId, AttendanceStatus.Present)]));
        marked.StatusCode.Should().Be(HttpStatusCode.OK);

        // Act
        async Task<List<AttendanceResponse>?> ReadAsync(string parent)
        {
            SetAuthToken(await AuthenticateAsync(parent, "River123!"));
            return await HttpClient.GetFromJsonAsync<List<AttendanceResponse>>($"api/parents/children/{studentId}/attendance");
        }

        // Assert
        (await ReadAsync("p_att_own")).Should().ContainSingle();
        (await ReadAsync("p_att_other")).Should().BeEmpty();
    }

    [Fact]
    public async Task GetChildAttendance_ShouldReturnUnauthorized_WhenNotAuthenticated()
    {
        // Act
        var response = await HttpClient.GetAsync($"api/parents/children/{Guid.NewGuid()}/attendance");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
