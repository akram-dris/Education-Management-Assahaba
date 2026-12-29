using QuranSchool.Application.Features.Files;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using QuranSchool.Application.Abstractions.Authentication;
using QuranSchool.Application.Features.Auth.Login;
using QuranSchool.Application.Features.Classes.GetMy;
using QuranSchool.Application.Features.Lessons.Create;
using QuranSchool.Application.Features.Lessons.GetMy;
using QuranSchool.Application.Features.News.Create;
using QuranSchool.Application.Features.News.GetAll;
using QuranSchool.Application.Features.Submissions;
using QuranSchool.Domain.Entities;
using QuranSchool.Domain.Enums;
using QuranSchool.Infrastructure.Persistence;
using QuranSchool.IntegrationTests.Abstractions;
using Xunit;

namespace QuranSchool.IntegrationTests.Features.Students;

/// <summary>What a student sees of the school: classes, lessons and news.</summary>
public class StudentSchoolTests : FunctionalTest
{
    private const string Password = "River123!";
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

    private Guid _allocationId, _otherAllocationId;

    private async Task LoginAsync(string username, string password = Password)
    {
        var response = await HttpClient.PostAsJsonAsync("api/auth/login", new LoginCommand(username, password));
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        HttpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.Token);
    }

    /// <summary>student1 is in Class A only. Saved directly, because the API limits requests.</summary>
    private async Task ArrangeAsync()
    {
        using var scope = ServiceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var hash = scope.ServiceProvider.GetRequiredService<IPasswordHasher>().Hash(Password);

        var teacher = User.Create("teacher1", hash, "Teacher One", UserRole.Teacher).Value;
        var student = User.Create("student1", hash, "Student One", UserRole.Student).Value;
        var classA = Class.Create("Class A").Value;
        var classB = Class.Create("Class B").Value;
        var subject = Subject.Create("Tajweed", "How to recite.").Value;
        var allocation = Allocation.Create(teacher.Id, classA.Id, subject.Id).Value;
        var otherAllocation = Allocation.Create(teacher.Id, classB.Id, subject.Id).Value;
        context.AddRange(teacher, student, classA, classB, subject, allocation, otherAllocation);
        context.Add(Enrollment.Create(student.Id, classA.Id).Value);
        context.Add(Lesson.Create(otherAllocation.Id, DayOfWeek.Monday, new(8, 0), new(9, 0)).Value);
        await context.SaveChangesAsync();
        _allocationId = allocation.Id;
        _otherAllocationId = otherAllocation.Id;
    }

    [Fact]
    public async Task Student_ShouldSeeOnlyTheirClassesAndLessons()
    {
        await ArrangeAsync();
        await LoginAsync("admin", "admin123");
        foreach (var lesson in new CreateLessonCommand[]
        {
            new(_allocationId, DayOfWeek.Wednesday, new(9, 0), new(10, 0)),
            new(_allocationId, DayOfWeek.Monday, new(11, 0), new(12, 0)),
            new(_allocationId, DayOfWeek.Monday, new(9, 0), new(10, 30))
        })
        {
            (await HttpClient.PostAsJsonAsync("api/lessons", lesson)).StatusCode.Should().Be(HttpStatusCode.OK);
        }

        await LoginAsync("student1");

        var classes = await HttpClient.GetFromJsonAsync<List<StudentClassResponse>>("api/classes/my");
        var myClass = classes.Should().ContainSingle().Subject;
        myClass.Name.Should().Be("Class A");
        myClass.Courses.Should().Equal(new CourseResponse(_allocationId, "Tajweed", "How to recite.", "Teacher One", null));

        var lessons = await HttpClient.GetFromJsonAsync<List<LessonResponse>>("api/lessons/my");
        lessons!.Select(l => (l.Day, l.StartTime)).Should().Equal(
            (DayOfWeek.Monday, new TimeOnly(9, 0)),
            (DayOfWeek.Monday, new TimeOnly(11, 0)),
            (DayOfWeek.Wednesday, new TimeOnly(9, 0)));
        lessons!.Should().OnlyContain(l => l.ClassName == "Class A" && l.TeacherName == "Teacher One");

        (await HttpClient.PostAsJsonAsync(
            "api/lessons",
            new CreateLessonCommand(_otherAllocationId, DayOfWeek.Friday, new(9, 0), new(10, 0))))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Lesson_ShouldBeDeletable_AndEndAfterItStarts()
    {
        await ArrangeAsync();
        await LoginAsync("admin", "admin123");

        (await HttpClient.PostAsJsonAsync(
            "api/lessons",
            new CreateLessonCommand(_allocationId, DayOfWeek.Friday, new(10, 0), new(9, 0))))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var created = await HttpClient.PostAsJsonAsync(
            "api/lessons",
            new CreateLessonCommand(_allocationId, DayOfWeek.Friday, new(9, 0), new(10, 0)));
        var id = await created.Content.ReadFromJsonAsync<Guid>();
        (await HttpClient.DeleteAsync($"api/lessons/{id}")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await HttpClient.DeleteAsync($"api/lessons/{id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Student_ShouldReadNews_AndOpenOnlyItsImage()
    {
        await ArrangeAsync();
        await LoginAsync("admin", "admin123");
        var imageId = await UploadAsync();
        var privateId = await UploadAsync();
        var created = await HttpClient.PostAsJsonAsync("api/news", new CreateNewsCommand("Title", "Content", imageId));
        created.StatusCode.Should().Be(HttpStatusCode.OK);
        (await HttpClient.PostAsJsonAsync("api/news", new CreateNewsCommand("Title", "Content", Guid.NewGuid())))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);

        await LoginAsync("student1");

        var news = await HttpClient.GetFromJsonAsync<List<NewsResponse>>("api/news");
        var item = news.Should().ContainSingle().Subject;
        item.Title.Should().Be("Title");
        item.ImageId.Should().Be(imageId);
        (await HttpClient.GetAsync($"api/files/{imageId}")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await HttpClient.GetAsync($"api/files/{privateId}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await HttpClient.DeleteAsync($"api/news/{item.Id}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private async Task<Guid> UploadAsync()
    {
        using var form = new MultipartFormDataContent { { new ByteArrayContent(Png), "file", "news.png" } };
        var response = await HttpClient.PostAsync("api/files/upload", form);
        return (await response.Content.ReadFromJsonAsync<StoredFileResponse>())!.Id;
    }
}
