using QuranSchool.Application.Features.Files;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using QuranSchool.API.Controllers;
using QuranSchool.Application.Abstractions.Authentication;
using QuranSchool.Application.Features.Allocations.GetMy;
using QuranSchool.Application.Features.Attendance.GetByGroup;
using QuranSchool.Application.Features.Attendance.Mark;
using QuranSchool.Application.Features.Auth.Login;
using QuranSchool.Application.Features.Classes.GetMy;
using QuranSchool.Application.Features.Lessons.GetMy;
using QuranSchool.Application.Features.Submissions;
using QuranSchool.Domain.Entities;
using QuranSchool.Domain.Enums;
using QuranSchool.Infrastructure.Persistence;
using QuranSchool.IntegrationTests.Abstractions;
using Xunit;

namespace QuranSchool.IntegrationTests.Features.Teachers;

/// <summary>What a teacher sees of the school: groups, lessons and photos.</summary>
public class TeacherSchoolTests : FunctionalTest
{
    private const string Password = "River123!";
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

    private Guid _studentId, _groupId;

    private async Task LoginAsync(string username)
    {
        var response = await HttpClient.PostAsJsonAsync("api/auth/login", new LoginCommand(username, Password));
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        HttpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.Token);
    }

    /// <summary>teacher1 has student1 in Class A. teacher2 has student2 in Class B.</summary>
    private async Task ArrangeAsync()
    {
        using var scope = ServiceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var hash = scope.ServiceProvider.GetRequiredService<IPasswordHasher>().Hash(Password);
        var subject = Subject.Create("Tajweed").Value;
        context.Add(subject);

        (User Student, Allocation Group, Assignment Homework) AddGroup(int number, string className)
        {
            var teacher = User.Create($"teacher{number}", hash, $"Teacher {number}", UserRole.Teacher).Value;
            var student = User.Create($"student{number}", hash, $"Student {number}", UserRole.Student).Value;
            var schoolClass = Class.Create(className).Value;
            var group = Allocation.Create(teacher.Id, schoolClass.Id, subject.Id).Value;
            var homework = Assignment.Create(group.Id, "Homework", null, DateOnly.MaxValue).Value;
            context.AddRange(
                teacher, student, schoolClass, group, homework,
                Enrollment.Create(student.Id, schoolClass.Id).Value,
                Lesson.Create(group.Id, DayOfWeek.Monday, new(8, 0), new(9, 0)).Value);
            return (student, group, homework);
        }

        var first = AddGroup(1, "Class A");
        AddGroup(2, "Class B");
        context.Add(Submission.Create(first.Homework.Id, first.Student.Id, null, "Answer").Value);
        await context.SaveChangesAsync();
        (_studentId, _groupId) = (first.Student.Id, first.Group.Id);
    }

    [Fact]
    public async Task Teacher_ShouldSeeOnlyTheirGroupsAndLessons()
    {
        await ArrangeAsync();
        await LoginAsync("teacher1");

        var groups = await HttpClient.GetFromJsonAsync<List<TeacherGroupResponse>>("api/allocations/my");
        var group = groups.Should().ContainSingle().Subject;
        (group.Id, group.ClassName, group.SubjectName, group.HomeworkToGrade)
            .Should().Be((_groupId, "Class A", "Tajweed", 1));
        group.Students.Should().Equal(new GroupStudentResponse(_studentId, "Student 1", null));

        var lessons = await HttpClient.GetFromJsonAsync<List<LessonResponse>>("api/lessons/my");
        lessons.Should().ContainSingle().Which.ClassName.Should().Be("Class A");

        await LoginAsync("student1");
        (await HttpClient.GetAsync("api/allocations/my")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Photos_ShouldOpenForTheStudentsOfATeacher_AndTheTeachersOfAStudent()
    {
        await ArrangeAsync();
        await LoginAsync("teacher1");
        var teacherPhoto = await SetPhotoAsync();
        var notAPhoto = await UploadAsync();

        await LoginAsync("student1");
        var studentPhoto = await SetPhotoAsync();
        var classes = await HttpClient.GetFromJsonAsync<List<StudentClassResponse>>("api/classes/my");
        classes!.Single().Courses.Single().TeacherPhotoId.Should().Be(teacherPhoto);
        (await OpenAsync(teacherPhoto)).Should().Be(HttpStatusCode.OK);
        (await OpenAsync(notAPhoto)).Should().Be(HttpStatusCode.Forbidden);

        await LoginAsync("student2");
        (await OpenAsync(studentPhoto)).Should().Be(HttpStatusCode.Forbidden);
        await LoginAsync("teacher1");
        (await OpenAsync(studentPhoto)).Should().Be(HttpStatusCode.OK);
        await LoginAsync("teacher2");
        (await OpenAsync(studentPhoto)).Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Teacher_ShouldSeeTheHomeworkOfTheirGroup_AndChangeAGrade()
    {
        await ArrangeAsync();
        await LoginAsync("teacher2");
        (await HttpClient.GetAsync($"api/submissions/group/{_groupId}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        await LoginAsync("teacher1");
        (await HttpClient.GetAsync($"api/submissions/group/{Guid.NewGuid()}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        var homework = await GetHomeworkAsync();
        (homework.AssignmentTitle, homework.StudentName, homework.AnswerText, homework.Grade)
            .Should().Be(("Homework", "Student 1", "Answer", null));

        foreach (var grade in new[] { 60, 85.5m })
        {
            (await HttpClient.PostAsJsonAsync(
                $"api/submissions/{homework.Id}/grade", new GradeSubmissionRequest(grade, "Good")))
                .StatusCode.Should().Be(HttpStatusCode.OK);
        }

        (await GetHomeworkAsync()).Grade.Should().Be(85.5m);
        var groups = await HttpClient.GetFromJsonAsync<List<TeacherGroupResponse>>("api/allocations/my");
        groups!.Single().HomeworkToGrade.Should().Be(0);
    }

    private async Task<AssignmentSubmissionResponse> GetHomeworkAsync() =>
        (await HttpClient.GetFromJsonAsync<List<AssignmentSubmissionResponse>>($"api/submissions/group/{_groupId}"))!.Single();

    [Fact]
    public async Task Teacher_ShouldMarkAndCorrectTheAttendanceOfTheirGroup()
    {
        await ArrangeAsync();
        var path = $"api/attendance/group/{_groupId}";
        await LoginAsync("teacher2");
        (await HttpClient.GetAsync(path)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var otherGroup = (await HttpClient.GetFromJsonAsync<List<TeacherGroupResponse>>("api/allocations/my"))!.Single();

        await LoginAsync("teacher1");
        (await HttpClient.GetAsync($"api/attendance/group/{Guid.NewGuid()}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        var (monday, tuesday) = (new DateOnly(2026, 3, 2), new DateOnly(2026, 3, 3));
        foreach (var (date, status) in new[]
        {
            (monday, AttendanceStatus.Absent), (tuesday, AttendanceStatus.Present), (monday, AttendanceStatus.Present),
            (tuesday, AttendanceStatus.Absent)
        })
        {
            (await MarkAsync(date, _studentId, status)).Should().Be(HttpStatusCode.OK);
        }

        (await MarkAsync(monday, otherGroup.Students.Single().Id, AttendanceStatus.Present))
            .Should().Be(HttpStatusCode.BadRequest, "the student is in another class");

        var days = await HttpClient.GetFromJsonAsync<List<GroupAttendanceResponse>>(path);
        days!.Select(d => d.Date).Should().Equal(tuesday, monday);
        days!.Select(d => d.Records.Single()).Should().Equal(
            new StudentAttendanceResponse(_studentId, "Student 1", null, AttendanceStatus.Absent),
            new StudentAttendanceResponse(_studentId, "Student 1", null, AttendanceStatus.Present));
    }

    private async Task<HttpStatusCode> MarkAsync(DateOnly date, Guid studentId, AttendanceStatus status) =>
        (await HttpClient.PostAsJsonAsync(
            "api/attendance/mark", new MarkAttendanceCommand(_groupId, date, [new(studentId, status)]))).StatusCode;

    [Fact]
    public async Task Teacher_ShouldBeAbleToAskForDeletion()
    {
        await ArrangeAsync();
        await LoginAsync("teacher1");
        (await HttpClient.PostAsync("api/profile/deletion-request", null)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await HttpClient.DeleteAsync("api/profile/deletion-request")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private async Task<HttpStatusCode> OpenAsync(Guid fileId) =>
        (await HttpClient.GetAsync($"api/files/{fileId}")).StatusCode;

    private async Task<Guid> SetPhotoAsync()
    {
        var id = await UploadAsync();
        (await HttpClient.PutAsJsonAsync("api/profile/photo", new SetPhotoRequest(id)))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        return id;
    }

    private async Task<Guid> UploadAsync()
    {
        using var form = new MultipartFormDataContent { { new ByteArrayContent(Png), "file", "photo.png" } };
        var response = await HttpClient.PostAsync("api/files/upload", form);
        return (await response.Content.ReadFromJsonAsync<StoredFileResponse>())!.Id;
    }
}
