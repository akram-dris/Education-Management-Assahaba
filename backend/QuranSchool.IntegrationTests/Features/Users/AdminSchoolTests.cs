using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using QuranSchool.Application.Abstractions.Authentication;
using QuranSchool.Application.Features.Auth.Login;
using QuranSchool.Application.Features.Dashboard.Get;
using QuranSchool.Application.Features.Enrollments.GetAll;
using QuranSchool.Application.Features.Lessons.GetAll;
using QuranSchool.Application.Features.News.GetAll;
using QuranSchool.Application.Features.Users.GetAll;
using QuranSchool.Application.Features.Users.GetById;
using QuranSchool.Domain.Abstractions;
using QuranSchool.Domain.Entities;
using QuranSchool.Domain.Enums;
using QuranSchool.Infrastructure.Persistence;
using QuranSchool.IntegrationTests.Abstractions;
using Xunit;

namespace QuranSchool.IntegrationTests.Features.Users;

/// <summary>What the admin website reads and changes.</summary>
public class AdminSchoolTests : FunctionalTest
{
    private const string Password = "River123!";

    private User _student = default!, _newStudent = default!, _teacher = default!, _otherTeacher = default!, _parent = default!;
    private Guid _classId, _allocationId, _enrollmentId;

    private async Task LoginAsync(string username, string password)
    {
        HttpClient.DefaultRequestHeaders.Authorization = null;
        var response = await HttpClient.PostAsJsonAsync("api/auth/login", new LoginCommand(username, password));
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        HttpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.Token);
    }

    private async Task ArrangeAsync()
    {
        using var scope = ServiceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var hash = scope.ServiceProvider.GetRequiredService<IPasswordHasher>().Hash(Password);
        _student = User.Create("amine", hash, "Amine Haddad", UserRole.Student).Value;
        _student.UpdateContactDetails("amine@example.com", null, null);
        _newStudent = User.Create("ilyas", hash, "Ilyas Kadiri", UserRole.Student).Value;
        _teacher = User.Create("karim", hash, "Karim Mansouri", UserRole.Teacher).Value;
        _otherTeacher = User.Create("leila", hash, "Leila Farouk", UserRole.Teacher).Value;
        _parent = User.Create("nadia", hash, "Nadia Haddad", UserRole.Parent).Value;
        var schoolClass = Class.Create("Class A").Value;
        var subject = Subject.Create("Tajweed").Value;
        var allocation = Allocation.Create(_teacher.Id, schoolClass.Id, subject.Id).Value;
        var enrollment = Enrollment.Create(_student.Id, schoolClass.Id).Value;
        var lesson = Lesson.Create(allocation.Id, DayOfWeek.Sunday, new TimeOnly(8, 0), new TimeOnly(10, 0)).Value;
        context.AddRange(_student, _newStudent, _teacher, _otherTeacher, _parent, schoolClass, subject, allocation, enrollment, lesson);
        await context.SaveChangesAsync();
        (_classId, _allocationId, _enrollmentId) = (schoolClass.Id, allocation.Id, enrollment.Id);
        await LoginAsync("admin", "admin123");
    }

    private async Task<T> GetAsync<T>(string path) => (await HttpClient.GetFromJsonAsync<T>(path))!;

    private async Task<HttpStatusCode> DeleteAsync(string path) => (await HttpClient.DeleteAsync(path)).StatusCode;

    [Fact]
    public async Task Users_ShouldShowTheirClassSubjectOrChildren()
    {
        await ArrangeAsync();
        await HttpClient.PostAsJsonAsync($"api/users/{_parent.Id}/students", _student.Id);

        var users = (await GetAsync<PagedList<UserListItemResponse>>("api/users")).Items.ToDictionary(u => u.Username);
        users["amine"].Classes.Should().Equal("Class A");
        users["ilyas"].Classes.Should().BeEmpty();
        users["karim"].Subjects.Should().Equal("Tajweed");
        users["nadia"].ChildrenCount.Should().Be(1);

        // The search ignores upper and lower case.
        var found = await GetAsync<PagedList<UserListItemResponse>>("api/users?searchTerm=haDDad");
        found.Items.Select(u => u.Username).Should().Equal("amine", "nadia");

        var student = await GetAsync<UserDetailsResponse>($"api/users/{_student.Id}");
        student.Email.Should().Be("amine@example.com");
        student.Parents.Should().ContainSingle().Which.FullName.Should().Be("Nadia Haddad");
        var studentClass = student.Classes.Should().ContainSingle().Subject;
        studentClass.EnrollmentId.Should().Be(_enrollmentId);
        studentClass.Subjects.Should().Equal("Tajweed");

        (await GetAsync<UserDetailsResponse>($"api/users/{_teacher.Id}")).Groups.Should().ContainSingle();
        (await GetAsync<UserDetailsResponse>($"api/users/{_parent.Id}"))
            .Children.Should().ContainSingle().Which.Classes.Should().Equal("Class A");
        (await HttpClient.GetAsync($"api/users/{Guid.NewGuid()}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Password_ShouldChange_OnlyWhenLongEnough()
    {
        await ArrangeAsync();
        var path = $"api/users/{_student.Id}";

        (await HttpClient.PutAsJsonAsync(path, new { fullName = "Amine H", password = "short" }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await HttpClient.PutAsJsonAsync(path, new { fullName = "Amine H", password = "" }))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        (await HttpClient.PutAsJsonAsync(path, new { fullName = "Amine H", password = "Longer123!" }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        await LoginAsync("amine", "Longer123!");
        (await HttpClient.GetAsync("api/news")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ContactDetails_ShouldChange_OnlyWhenSent()
    {
        await ArrangeAsync();
        var path = $"api/users/{_student.Id}";

        (await HttpClient.PutAsJsonAsync(path, new { fullName = "Amine H", phoneNumber = "+1 555", address = "1 Main St" }))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        var student = await GetAsync<UserDetailsResponse>(path);
        (student.Email, student.PhoneNumber, student.Address).Should().Be(("amine@example.com", "+1 555", "1 Main St"));

        // An empty detail is removed.
        (await HttpClient.PutAsJsonAsync(path, new { fullName = "Amine H", email = "" }))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        student = await GetAsync<UserDetailsResponse>(path);
        (student.Email, student.PhoneNumber, student.Address).Should().Be((null, "+1 555", "1 Main St"));

        (await HttpClient.PutAsJsonAsync(path, new { fullName = "Amine H", email = "not an email" }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await HttpClient.PutAsJsonAsync(path, new { fullName = "Amine H", phoneNumber = new string('1', 31) }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Parent_ShouldBeLinkedAgain_AfterBeingUnlinked()
    {
        await ArrangeAsync();
        var link = $"api/users/{_parent.Id}/students";

        (await DeleteAsync($"{link}/{_student.Id}")).Should().Be(HttpStatusCode.NotFound);
        (await HttpClient.PostAsJsonAsync(link, _student.Id)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await DeleteAsync($"{link}/{_student.Id}")).Should().Be(HttpStatusCode.OK);
        (await GetAsync<UserDetailsResponse>($"api/users/{_parent.Id}")).Children.Should().BeEmpty();
        (await HttpClient.PostAsJsonAsync(link, _student.Id)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Student_ShouldJoinTheClassAgain_AfterBeingRemoved()
    {
        await ArrangeAsync();

        (await DeleteAsync($"api/enrollments/{_enrollmentId}")).Should().Be(HttpStatusCode.OK);
        (await GetAsync<List<EnrollmentResponse>>("api/enrollments")).Should().BeEmpty();
        (await HttpClient.PostAsJsonAsync("api/enrollments", new { studentId = _student.Id, classId = _classId }))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        (await GetAsync<List<EnrollmentResponse>>("api/enrollments")).Should().ContainSingle();
    }

    [Fact]
    public async Task Teacher_ShouldGetTheGroupAgain_AfterBeingRemoved()
    {
        await ArrangeAsync();
        var group = (await GetAsync<List<Application.Features.Allocations.GetAll.AllocationResponse>>("api/allocations")).Single();

        (await DeleteAsync($"api/allocations/{group.Id}")).Should().Be(HttpStatusCode.OK);
        (await HttpClient.PostAsJsonAsync("api/allocations", new { group.TeacherId, group.ClassId, group.SubjectId }))
            .StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Dashboard_ShouldShowWhatToSetUp()
    {
        await ArrangeAsync();

        var dashboard = await GetAsync<DashboardResponse>("api/dashboard");
        (dashboard.Students, dashboard.Teachers, dashboard.Parents, dashboard.Admins).Should().Be((2, 2, 1, 1));
        (dashboard.Classes, dashboard.Subjects, dashboard.Lessons, dashboard.DeletionRequests).Should().Be((1, 1, 1, 0));
        dashboard.StudentsWithoutClass.Should().ContainSingle().Which.Id.Should().Be(_newStudent.Id);
        dashboard.ParentsWithoutChildren.Should().ContainSingle().Which.Id.Should().Be(_parent.Id);
        dashboard.GroupsWithoutTeacher.Should().BeEmpty();
    }

    [Fact]
    public async Task Group_ShouldKeepItsLessons_WhenItsDeletedTeacherIsReplaced()
    {
        await ArrangeAsync();
        await DeleteAsync($"api/users/{_teacher.Id}");

        var group = (await GetAsync<DashboardResponse>("api/dashboard")).GroupsWithoutTeacher.Should().ContainSingle().Subject;
        group.AllocationId.Should().Be(_allocationId);
        (await GetAsync<List<SchoolLessonResponse>>("api/lessons")).Should().BeEmpty();

        (await HttpClient.PutAsJsonAsync($"api/allocations/{group.AllocationId}",
            new { teacherId = _otherTeacher.Id, group.ClassId, group.SubjectId })).StatusCode.Should().Be(HttpStatusCode.OK);

        (await GetAsync<DashboardResponse>("api/dashboard")).GroupsWithoutTeacher.Should().BeEmpty();
        (await GetAsync<List<SchoolLessonResponse>>("api/lessons"))
            .Should().ContainSingle().Which.TeacherName.Should().Be("Leila Farouk");
    }

    [Fact]
    public async Task Lesson_ShouldChange_OnlyWithAValidTime()
    {
        await ArrangeAsync();
        var lesson = (await GetAsync<List<SchoolLessonResponse>>("api/lessons")).Single();
        object Change(string start, string end) => new { allocationId = _allocationId, day = 2, startTime = start, endTime = end };

        (await HttpClient.PutAsJsonAsync($"api/lessons/{lesson.Id}", Change("12:00:00", "11:00:00")))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await HttpClient.PutAsJsonAsync($"api/lessons/{Guid.NewGuid()}", Change("11:00:00", "12:00:00")))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await HttpClient.PutAsJsonAsync($"api/lessons/{lesson.Id}", Change("11:00:00", "12:00:00")))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        var changed = (await GetAsync<List<SchoolLessonResponse>>("api/lessons")).Single();
        (changed.Id, changed.Day, changed.StartTime).Should().Be((lesson.Id, DayOfWeek.Tuesday, new TimeOnly(11, 0)));
    }

    [Fact]
    public async Task News_ShouldChange()
    {
        await ArrangeAsync();
        var created = await HttpClient.PostAsJsonAsync("api/news", new { title = "Old", content = "Text" });
        var newsId = await created.Content.ReadFromJsonAsync<Guid>();

        (await HttpClient.PutAsJsonAsync($"api/news/{newsId}", new { title = "", content = "Text" }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await HttpClient.PutAsJsonAsync($"api/news/{newsId}", new { title = "New", content = "Text", imageId = Guid.NewGuid() }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await HttpClient.PutAsJsonAsync($"api/news/{newsId}", new { title = "New", content = "Text" }))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        (await GetAsync<List<NewsResponse>>("api/news")).Should().ContainSingle().Which.Title.Should().Be("New");
    }

    [Fact]
    public async Task SchoolData_ShouldBeRefused_ToOtherRoles()
    {
        await ArrangeAsync();
        foreach (var username in new[] { "amine", "karim", "nadia" })
        {
            await LoginAsync(username, Password);
            foreach (var path in new[] { "dashboard", "lessons", "enrollments", $"users/{_student.Id}" })
            {
                (await HttpClient.GetAsync($"api/{path}")).StatusCode.Should().Be(HttpStatusCode.Forbidden, $"{username} is not an admin");
            }
        }
    }

    [Fact]
    public async Task RequestLimit_ShouldNotBeShared_BetweenUsers()
    {
        await ArrangeAsync();
        await LoginAsync("amine", Password);
        var responses = await Task.WhenAll(Enumerable.Range(0, 130).Select(_ => HttpClient.GetAsync("api/news")));
        responses.Should().Contain(r => r.StatusCode == HttpStatusCode.TooManyRequests);

        await LoginAsync("karim", Password);
        (await HttpClient.GetAsync("api/news")).StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
