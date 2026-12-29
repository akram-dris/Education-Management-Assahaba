using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using QuranSchool.API.Controllers;
using QuranSchool.Application.Abstractions.Authentication;
using QuranSchool.Application.Features.Assignments.Create;
using QuranSchool.Application.Features.Assignments.GetMy;
using QuranSchool.Application.Features.Assignments.GetTeaching;
using QuranSchool.Application.Features.Auth.Login;
using QuranSchool.Application.Features.Files;
using QuranSchool.Domain.Entities;
using QuranSchool.Domain.Enums;
using QuranSchool.Infrastructure.Persistence;
using QuranSchool.IntegrationTests.Abstractions;
using Xunit;

namespace QuranSchool.IntegrationTests.Features.Teachers;

/// <summary>Homework that a teacher gives, with its files.</summary>
public class TeacherAssignmentsTests : FunctionalTest
{
    private const string Password = "River123!";
    private const string Format = """{"runs":[]}""";
    private static readonly DateOnly DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7));

    private Guid _groupId;

    private async Task LoginAsync(string username)
    {
        var response = await HttpClient.PostAsJsonAsync("api/auth/login", new LoginCommand(username, Password));
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        HttpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.Token);
    }

    /// <summary>teacher1 has the child of parent1. teacher2, student2 and parent2 have nothing to do with them.</summary>
    private async Task ArrangeAsync()
    {
        using var scope = ServiceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var hash = scope.ServiceProvider.GetRequiredService<IPasswordHasher>().Hash(Password);
        User AddUser(string name, UserRole role)
        {
            var user = User.Create(name, hash, name, role).Value;
            context.Add(user);
            return user;
        }

        var teacher = AddUser("teacher1", UserRole.Teacher);
        var student = AddUser("student1", UserRole.Student);
        var parent = AddUser("parent1", UserRole.Parent);
        AddUser("teacher2", UserRole.Teacher);
        AddUser("student2", UserRole.Student);
        AddUser("parent2", UserRole.Parent);
        var schoolClass = Class.Create("Class A").Value;
        var subject = Subject.Create("Tajweed").Value;
        var group = Allocation.Create(teacher.Id, schoolClass.Id, subject.Id).Value;
        context.AddRange(
            schoolClass, subject, group,
            Enrollment.Create(student.Id, schoolClass.Id).Value,
            ParentStudent.Create(parent.Id, student.Id).Value);
        await context.SaveChangesAsync();
        _groupId = group.Id;
    }

    [Fact]
    public async Task Files_ShouldBeSeenByTheGroupAndItsParents_AndBeReplacedByAnUpdate()
    {
        await ArrangeAsync();
        await LoginAsync("teacher1");
        var (first, second) = (await UploadAsync(), await UploadAsync());
        var created = await CreateAsync(first, second);
        created.StatusCode.Should().Be(HttpStatusCode.OK);
        (await CreateAsync(first)).StatusCode.Should().Be(HttpStatusCode.BadRequest, "the file is used already");

        var given = await GetTeachingAsync();
        (given.ClassName, given.SubjectName, given.Title, given.Description, given.DescriptionFormat, given.DueDate)
            .Should().Be(("Class A", "Tajweed", "Homework", "Read", Format, DueDate));
        given.Files.Select(f => f.Id).Should().Equal(first, second);

        await LoginAsync("student1");
        var received = (await HttpClient.GetFromJsonAsync<List<AssignmentResponse>>("api/assignments/my"))!.Single();
        received.DescriptionFormat.Should().Be(Format);
        received.Files!.Select(f => f.Id).Should().Equal(first, second);

        foreach (var (user, status) in new[]
        {
            ("student1", HttpStatusCode.OK), ("parent1", HttpStatusCode.OK),
            ("student2", HttpStatusCode.Forbidden), ("parent2", HttpStatusCode.Forbidden),
            ("teacher2", HttpStatusCode.Forbidden)
        })
        {
            await LoginAsync(user);
            (await HttpClient.GetAsync($"api/files/{first}")).StatusCode.Should().Be(status, user);
        }

        await LoginAsync("teacher1");
        var third = await UploadAsync();
        (await UpdateAsync(given.Id, new("New", null, DueDate, null, [second, third]))).Should().Be(HttpStatusCode.OK);
        var updated = await GetTeachingAsync();
        (updated.Title, updated.DescriptionFormat).Should().Be(("New", null));
        updated.Files.Select(f => f.Id).Should().Equal(second, third);

        (await UpdateAsync(given.Id, new("Newer", null, DueDate))).Should().Be(HttpStatusCode.OK);
        (await GetTeachingAsync()).Files.Should().HaveCount(2, "files that are not mentioned stay");
        await LoginAsync("student1");
        (await HttpClient.GetAsync($"api/files/{first}")).StatusCode.Should().Be(HttpStatusCode.Forbidden, "it was removed");
    }

    [Fact]
    public async Task Assignments_ShouldBeManagedOnlyByTheTeacherOfTheGroup()
    {
        await ArrangeAsync();
        await LoginAsync("teacher1");
        var id = await (await CreateAsync()).Content.ReadFromJsonAsync<Guid>();

        await LoginAsync("teacher2");
        (await CreateAsync()).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await UpdateAsync(id, new("Mine", null, DueDate))).Should().Be(HttpStatusCode.Forbidden);
        (await HttpClient.DeleteAsync($"api/assignments/{id}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await HttpClient.GetFromJsonAsync<List<TeachingAssignmentResponse>>("api/assignments/teaching")).Should().BeEmpty();
        await LoginAsync("student1");
        (await HttpClient.GetAsync("api/assignments/teaching")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        await LoginAsync("teacher1");
        (await UpdateAsync(id, new("", null, DueDate))).Should().Be(HttpStatusCode.BadRequest);
        (await HttpClient.DeleteAsync($"api/assignments/{id}")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await HttpClient.GetFromJsonAsync<List<TeachingAssignmentResponse>>("api/assignments/teaching")).Should().BeEmpty();
    }

    private Task<HttpResponseMessage> CreateAsync(params Guid[] fileIds) => HttpClient.PostAsJsonAsync(
        "api/assignments",
        new CreateAssignmentCommand(_groupId, "Homework", "Read", DueDate, Format, [.. fileIds]));

    private async Task<HttpStatusCode> UpdateAsync(Guid id, UpdateAssignmentRequest request) =>
        (await HttpClient.PutAsJsonAsync($"api/assignments/{id}", request)).StatusCode;

    private async Task<TeachingAssignmentResponse> GetTeachingAsync() =>
        (await HttpClient.GetFromJsonAsync<List<TeachingAssignmentResponse>>("api/assignments/teaching"))!.Single();

    private async Task<Guid> UploadAsync()
    {
        using var form = new MultipartFormDataContent
        {
            { new ByteArrayContent("%PDF-1.7 test"u8.ToArray()), "file", "lesson.pdf" }
        };
        var response = await HttpClient.PostAsync("api/files/upload", form);
        return (await response.Content.ReadFromJsonAsync<StoredFileResponse>())!.Id;
    }
}
