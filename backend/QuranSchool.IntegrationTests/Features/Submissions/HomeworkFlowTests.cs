using QuranSchool.Application.Features.Files;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuranSchool.API.Controllers;
using QuranSchool.Application.Abstractions.Authentication;
using QuranSchool.Application.Features.Assignments.GetMy;
using QuranSchool.Application.Features.Auth.Login;
using QuranSchool.Application.Features.Submissions;
using QuranSchool.Domain.Entities;
using QuranSchool.Domain.Enums;
using QuranSchool.Infrastructure.Persistence;
using QuranSchool.IntegrationTests.Abstractions;
using Xunit;

namespace QuranSchool.IntegrationTests.Features.Submissions;

/// <summary>
/// Follows homework from the student to the teacher and back, through the real API and database.
/// </summary>
public class HomeworkFlowTests : FunctionalTest
{
    private const string Password = "River123!";
    private static readonly byte[] Pdf = "%PDF-1.7 homework"u8.ToArray();
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

    private Guid _teacherId, _studentId, _assignmentId;

    private async Task LoginAsync(string username, string password = Password)
    {
        var response = await HttpClient.PostAsJsonAsync("api/auth/login", new LoginCommand(username, password));
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        HttpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.Token);
    }

    /// <summary>Saved directly, because the API only allows 10 requests in 10 seconds.</summary>
    private async Task ArrangeAsync()
    {
        using var scope = ServiceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var hash = scope.ServiceProvider.GetRequiredService<IPasswordHasher>().Hash(Password);

        User AddUser(string username, UserRole role)
        {
            var user = User.Create(username, hash, $"Name of {username}", role).Value;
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
        var allocation = Allocation.Create(teacher.Id, schoolClass.Id, subject.Id).Value;
        var assignment = Assignment.Create(
            allocation.Id, "Homework 1", "Read", DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2))).Value;
        context.AddRange(
            schoolClass,
            subject,
            allocation,
            Enrollment.Create(student.Id, schoolClass.Id).Value,
            ParentStudent.Create(parent.Id, student.Id).Value);
        await context.SaveChangesAsync();

        // Sent after the student joined the class.
        context.Add(assignment);
        await context.SaveChangesAsync();

        (_teacherId, _studentId, _assignmentId) = (teacher.Id, student.Id, assignment.Id);
    }

    private async Task<HttpResponseMessage> UploadAsync(byte[] bytes, string name)
    {
        using var content = new MultipartFormDataContent();
        content.Add(new ByteArrayContent(bytes), "file", name);
        return await HttpClient.PostAsync("api/files/upload", content);
    }

    private async Task<StoredFileResponse> UploadOkAsync(byte[] bytes, string name)
    {
        var response = await UploadAsync(bytes, name);
        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<StoredFileResponse>())!;
    }

    private Task<HttpResponseMessage> SubmitAsync(params Guid[] fileIds) =>
        HttpClient.PostAsJsonAsync("api/submissions", new CreateSubmissionRequest(
            _assignmentId, "My title", "My answer", """[{"start":0,"bold":true}]""", [.. fileIds]));

    private async Task<AssignmentResponse> GetMyAssignmentAsync() =>
        (await HttpClient.GetFromJsonAsync<List<AssignmentResponse>>("api/assignments/my"))!.Single();

    private async Task<HttpStatusCode> OpenAsync(StoredFileResponse file) =>
        (await HttpClient.GetAsync(file.FileUrl)).StatusCode;

    [Fact]
    public async Task Homework_ShouldReachTheTeacher_AndComeBackGraded()
    {
        await ArrangeAsync();

        // Before sending: joined names, and no submission.
        await LoginAsync("student1");
        var pending = await GetMyAssignmentAsync();
        pending.SubjectName.Should().Be("Tajweed");
        pending.ClassName.Should().Be("Class A");
        pending.TeacherName.Should().Be("Name of teacher1");
        pending.Submission.Should().BeNull();

        // Send text, a PDF and a photo.
        var pdf = await UploadOkAsync(Pdf, "../../Homework.pdf");
        var photo = await UploadOkAsync(Png, "photo.png");
        pdf.FileName.Should().Be("Homework.pdf");
        pdf.SizeInBytes.Should().Be(Pdf.Length);
        (await SubmitAsync(pdf.Id, photo.Id)).StatusCode.Should().Be(HttpStatusCode.OK);

        var submitted = (await GetMyAssignmentAsync()).Submission!;
        submitted.AnswerTitle.Should().Be("My title");
        submitted.AnswerText.Should().Be("My answer");
        submitted.AnswerFormat.Should().Contain("bold");
        submitted.Files.Select(f => f.FileName).Should().Equal("Homework.pdf", "photo.png");
        submitted.Grade.Should().BeNull();

        // The teacher reads and grades it.
        await LoginAsync("teacher1");
        var received = (await HttpClient.GetFromJsonAsync<List<AssignmentSubmissionResponse>>(
            $"api/submissions/assignment/{_assignmentId}"))!.Single();
        received.StudentName.Should().Be("Name of student1");
        received.Files.Should().HaveCount(2);
        (await HttpClient.GetByteArrayAsync(received.Files[0].FileUrl)).Should().Equal(Pdf);
        (await HttpClient.PostAsJsonAsync($"api/submissions/{received.Id}/grade", new GradeSubmissionRequest(85, "Good")))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        await LoginAsync("student1");
        var graded = (await GetMyAssignmentAsync()).Submission!;
        graded.Grade.Should().Be(85);
        graded.Remarks.Should().Be("Good");
    }

    [Fact]
    public async Task Files_ShouldOnlyOpenForPeopleOfTheSubmission()
    {
        await ArrangeAsync();
        await LoginAsync("student1");
        var file = await UploadOkAsync(Pdf, "a.pdf");

        // Not sent yet, so the teacher cannot open it.
        await LoginAsync("teacher1");
        (await OpenAsync(file)).Should().Be(HttpStatusCode.Forbidden);
        await LoginAsync("student1");
        (await SubmitAsync(file.Id)).StatusCode.Should().Be(HttpStatusCode.OK);

        (await OpenAsync(file)).Should().Be(HttpStatusCode.OK);
        foreach (var (user, expected) in new[]
        {
            ("teacher1", HttpStatusCode.OK),
            ("parent1", HttpStatusCode.OK),
            ("teacher2", HttpStatusCode.Forbidden),
            ("student2", HttpStatusCode.Forbidden),
            ("parent2", HttpStatusCode.Forbidden)
        })
        {
            await LoginAsync(user);
            (await OpenAsync(file)).Should().Be(expected, user);
        }

        // A new window of the request limit.
        await Task.Delay(TimeSpan.FromSeconds(10));
        await LoginAsync("admin", "admin123");
        (await OpenAsync(file)).Should().Be(HttpStatusCode.OK);
        (await HttpClient.GetAsync($"api/files/{Guid.NewGuid()}")).StatusCode.Should().Be(HttpStatusCode.NotFound);

        HttpClient.DefaultRequestHeaders.Authorization = null;
        (await OpenAsync(file)).Should().Be(HttpStatusCode.Unauthorized);

        // Other people's submissions and grades stay private too.
        await LoginAsync("teacher2");
        (await HttpClient.GetAsync($"api/submissions/assignment/{_assignmentId}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        await LoginAsync("parent2");
        (await HttpClient.GetFromJsonAsync<List<AssignmentResponse>>($"api/parents/children/{_studentId}/assignments"))
            .Should().BeEmpty();
        await LoginAsync("parent1");
        (await HttpClient.GetFromJsonAsync<List<AssignmentResponse>>($"api/parents/children/{_studentId}/assignments"))
            .Should().ContainSingle(a => a.Submission != null);
    }

    [Fact]
    public async Task Submit_ShouldBeRefused_WhenItBreaksARule()
    {
        await ArrangeAsync();

        // Not in the class.
        await LoginAsync("student2");
        var foreignFile = await UploadOkAsync(Pdf, "other.pdf");
        (await SubmitAsync()).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // A file of another student, then nothing at all.
        await LoginAsync("student1");
        (await SubmitAsync(foreignFile.Id)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await HttpClient.PostAsJsonAsync("api/submissions", new CreateSubmissionRequest(_assignmentId, "Only a title")))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Twice, and with a file that was already sent.
        var file = await UploadOkAsync(Pdf, "a.pdf");
        var first = await SubmitAsync(file.Id);
        first.StatusCode.Should().Be(HttpStatusCode.OK);
        (await SubmitAsync()).StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Deleting allows sending again, but not with the old file.
        var id = await first.Content.ReadFromJsonAsync<Guid>();
        (await HttpClient.DeleteAsync($"api/submissions/{id}")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await SubmitAsync(file.Id)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await SubmitAsync()).StatusCode.Should().Be(HttpStatusCode.OK);
        (await GetMyAssignmentAsync()).Submission!.Files.Should().BeEmpty();
    }

    [Fact]
    public async Task Delete_ShouldOnlyBeAllowed_ForPeopleOfTheAnswer()
    {
        await ArrangeAsync();
        await LoginAsync("student1");
        var id = await (await SubmitAsync()).Content.ReadFromJsonAsync<Guid>();
        Task<HttpResponseMessage> DeleteAsync() => HttpClient.DeleteAsync($"api/submissions/{id}");

        // The student's own parent too: they only follow the homework.
        foreach (var other in new[] { "student2", "parent1", "parent2", "teacher2" })
        {
            await LoginAsync(other);
            (await DeleteAsync()).StatusCode.Should().Be(HttpStatusCode.Forbidden, other);
        }

        // The teacher of the group can grade and delete it, the student not after the grade.
        await LoginAsync("teacher1");
        await HttpClient.PostAsJsonAsync($"api/submissions/{id}/grade", new GradeSubmissionRequest(20, null));
        await LoginAsync("student1");
        (await DeleteAsync()).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await GetMyAssignmentAsync()).Submission!.Grade.Should().Be(20);
        await LoginAsync("teacher1");
        (await DeleteAsync()).StatusCode.Should().Be(HttpStatusCode.OK);

        await LoginAsync("student1");
        id = await (await SubmitAsync()).Content.ReadFromJsonAsync<Guid>();
        await LoginAsync("admin", "admin123");
        (await DeleteAsync()).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetMy_ShouldHideHomeworkFromBeforeTheStudentJoined()
    {
        await ArrangeAsync();
        using var scope = ServiceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var first = await context.Assignments.Include(a => a.Allocation).SingleAsync(a => a.Id == _assignmentId);
        var classId = first.Allocation!.ClassId;
        var newStudent = await context.Users.SingleAsync(u => u.Username == "student2");
        var newParent = await context.Users.SingleAsync(u => u.Username == "parent2");
        context.AddRange(
            Enrollment.Create(newStudent.Id, classId).Value,
            ParentStudent.Create(newParent.Id, newStudent.Id).Value);
        await context.SaveChangesAsync();

        await LoginAsync("student2");
        (await HttpClient.GetFromJsonAsync<List<AssignmentResponse>>("api/assignments/my")).Should().BeEmpty();

        // Homework sent from now on reaches the new student and their parent.
        context.Add(Assignment.Create(
            first.AllocationId, "Homework 2", "Read", DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2))).Value);
        await context.SaveChangesAsync();
        (await GetMyAssignmentAsync()).Title.Should().Be("Homework 2");
        await LoginAsync("parent2");
        (await HttpClient.GetFromJsonAsync<List<AssignmentResponse>>($"api/parents/children/{newStudent.Id}/assignments"))
            .Should().ContainSingle().Which.Title.Should().Be("Homework 2");

        // The student who was already there has both.
        await LoginAsync("student1");
        (await HttpClient.GetFromJsonAsync<List<AssignmentResponse>>("api/assignments/my")).Should().HaveCount(2);
    }

    [Fact]
    public async Task GetMy_ShouldKeepAnsweredHomework_WhenTheStudentLeavesAndComesBack()
    {
        await ArrangeAsync();
        await LoginAsync("student1");
        (await SubmitAsync()).StatusCode.Should().Be(HttpStatusCode.OK);

        using (var scope = ServiceProvider.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var enrollment = await context.Enrollments.SingleAsync(e => e.StudentId == _studentId);
            context.Remove(enrollment);
            await context.SaveChangesAsync();
            context.Add(Enrollment.Create(_studentId, enrollment.ClassId).Value);
            await context.SaveChangesAsync();
        }

        (await GetMyAssignmentAsync()).Submission.Should().NotBeNull();
    }

    [Fact]
    public async Task GetMy_ShouldKeepAssignments_WhenTheTeacherIsDeleted()
    {
        await ArrangeAsync();
        using (var scope = ServiceProvider.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            context.Users.Remove(await context.Users.SingleAsync(u => u.Id == _teacherId));
            await context.SaveChangesAsync();
        }

        await LoginAsync("student1");

        (await GetMyAssignmentAsync()).TeacherName.Should().Be("Name of teacher1");
    }

    [Fact]
    public async Task Upload_ShouldCheckTypeAndSize()
    {
        await LoginAsync("admin", "admin123");

        // The content decides, not the name.
        (await UploadAsync("MZ program"u8.ToArray(), "homework.pdf")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await UploadAsync([.. Pdf, .. new byte[10 * 1024 * 1024]], "big.pdf")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var renamed = await UploadOkAsync(Png, "photo.exe");
        renamed.FileName.Should().Be("photo.png");
        renamed.ContentType.Should().Be("image/png");
    }
}
