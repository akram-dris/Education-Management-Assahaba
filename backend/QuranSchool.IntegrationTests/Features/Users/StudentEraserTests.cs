using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using QuranSchool.Application.Abstractions.Storage;
using QuranSchool.Application.Features.Activity.Get;
using QuranSchool.Application.Features.Agreements;
using QuranSchool.Application.Features.Auth.Login;
using QuranSchool.Domain.Abstractions;
using QuranSchool.Domain.Entities;
using QuranSchool.Domain.Enums;
using QuranSchool.Infrastructure.Erasure;
using QuranSchool.Infrastructure.Persistence;
using QuranSchool.IntegrationTests.Abstractions;
using Xunit;

namespace QuranSchool.IntegrationTests.Features.Users;

/// <summary>Everything about a student goes 30 days after the account was deleted. All of the people are invented.</summary>
public class StudentEraserTests : FunctionalTest
{
    private sealed record Child(Guid Id, string Name, List<string> Files);

    private Guid _parent, _teacher, _group, _homework, _attendance;

    private async Task<T> InDatabaseAsync<T>(Func<ApplicationDbContext, IServiceProvider, Task<T>> action)
    {
        using var scope = ServiceProvider.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(), scope.ServiceProvider);
    }

    private Task<int> SaveAsync(params object[] items) => InDatabaseAsync((context, _) =>
    {
        context.AddRange(items);
        return context.SaveChangesAsync();
    });

    private async Task ArrangeSchoolAsync()
    {
        var parent = User.Create("karim", "hash", "Karim Bensalem", UserRole.Parent).Value;
        var teacher = User.Create("teacher", "hash", "Omar Teacher", UserRole.Teacher).Value;
        var schoolClass = Class.Create("Class A").Value;
        var subject = Subject.Create("Tajweed").Value;
        var group = Allocation.Create(teacher.Id, schoolClass.Id, subject.Id).Value;
        var homework = Assignment.Create(group.Id, "Read page 3", null, new DateOnly(2026, 12, 20)).Value;
        var attendance = AttendanceSession.Create(group.Id, new DateOnly(2026, 12, 15)).Value;
        await SaveAsync(parent, teacher, schoolClass, subject);
        await SaveAsync(group);
        await SaveAsync(homework, attendance);
        (_parent, _teacher, _group, _homework, _attendance) = (parent.Id, teacher.Id, group.Id, homework.Id, attendance.Id);

        var login = await (await HttpClient.PostAsJsonAsync("api/auth/login", new LoginCommand("admin", "admin123")))
            .Content.ReadFromJsonAsync<LoginResponse>();
        HttpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.Token);
    }

    /// <summary>A student with something in every table that can have a student.</summary>
    private async Task<Child> AddChildAsync(string username, string name)
    {
        var agreement = ChildAgreement.ForNewChild(_parent, name);
        await SaveAsync(agreement, new AgreementDecision(agreement.Id, _parent, AgreementAnswer.Agreed, 1, "fr"));
        var response = await HttpClient.PostAsJsonAsync(
            "api/users/register", new { username, password = "blue river 7", fullName = "", role = 2, agreementId = agreement.Id });
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var id = await response.Content.ReadFromJsonAsync<Guid>();

        return await InDatabaseAsync(async (context, services) =>
        {
            var storage = services.GetRequiredService<IFileStorage>();
            var files = new List<StoredFile>();
            foreach (var fileName in new[] { "photo", "answer", "old answer", "never sent" })
            {
                var storageName = await storage.SaveFileAsync(new MemoryStream([1, 2, 3]), ".pdf");
                files.Add(StoredFile.Create(id, $"{fileName} of {name}", storageName, "application/pdf", 3).Value);
            }

            context.AddRange(files);
            await context.SaveChangesAsync();
            (await context.Users.SingleAsync(u => u.Id == id)).SetPhoto(files[0].Id);
            // The student sent the homework twice. The first answer is only hidden.
            var old = Submission.Create(_homework, id, null, "Old answer", files: [files[2]]).Value;
            old.IsDeleted = true;
            var schoolClass = await context.Allocations.Where(a => a.Id == _group).Select(a => a.ClassId).SingleAsync();
            context.AddRange(
                old,
                Submission.Create(_homework, id, null, "My answer", files: [files[1]]).Value,
                Enrollment.Create(id, schoolClass).Value,
                AttendanceRecord.Create(_attendance, id, AttendanceStatus.Present).Value,
                new RefreshToken($"token of {username}", id, 0));
            await context.SaveChangesAsync();
            return new Child(id, name, files.ConvertAll(f => f.StorageName));
        });
    }

    private async Task DeleteAsync(Guid userId, int daysAgo)
    {
        (await HttpClient.DeleteAsync($"api/users/{userId}")).IsSuccessStatusCode.Should().BeTrue();
        await InDatabaseAsync((context, _) => context.Users.IgnoreQueryFilters()
            .Where(u => u.Id == userId && u.DeletedAt != null)
            .ExecuteUpdateAsync(u => u.SetProperty(x => x.DeletedAt, DateTime.UtcNow.AddDays(-daysAgo).AddMinutes(-1))));
    }

    private Task<int> EraseAsync() => InDatabaseAsync((_, services) => services.GetRequiredService<StudentEraser>().EraseAsync());

    /// <summary>Every table that still has the ID or the name of the child, whatever the table is.</summary>
    private Task<List<string>> FindTracesAsync(Child child) => InDatabaseAsync(async (context, _) =>
    {
        var tables = await context.Database.SqlQuery<string>(
            $"SELECT table_name::text AS \"Value\" FROM information_schema.tables WHERE table_schema = 'public'").ToListAsync();
        tables.Should().HaveCountGreaterThan(10);
        var found = new List<string>();
        foreach (var table in tables)
        {
            var id = $"%{child.Id}%";
            var name = $"%{child.Name}%";
#pragma warning disable EF1002 // The table names come from the database itself.
            var rows = await context.Database.SqlQueryRaw<int>(
                $"SELECT count(*)::int AS \"Value\" FROM \"{table}\" t WHERE t::text LIKE {{0}} OR t::text LIKE {{1}}", id, name).SingleAsync();
#pragma warning restore EF1002
            if (rows > 0)
            {
                found.Add(table);
            }
        }

        return found;
    });

    private Task<int> CountFilesAsync(Child child) => InDatabaseAsync((_, services) =>
    {
        var storage = services.GetRequiredService<IFileStorage>();
        return Task.FromResult(child.Files.Count(name =>
        {
            using var file = storage.OpenFile(name);
            return file is not null;
        }));
    });

    [Fact]
    public async Task Student_ShouldLeaveNoTrace_30DaysAfterTheAccountWasDeleted()
    {
        await ArrangeSchoolAsync();
        var sara = await AddChildAsync("sara", "Sara Bensalem");
        var amine = await AddChildAsync("amine", "Amine Bensalem");
        var yanis = await AddChildAsync("yanis", "Yanis Bensalem");
        // The link is really removed, but its line in the log still has the name.
        (await HttpClient.DeleteAsync($"api/users/{_parent}/students/{sara.Id}")).IsSuccessStatusCode.Should().BeTrue();
        await DeleteAsync(sara.Id, daysAgo: 30);
        await DeleteAsync(amine.Id, daysAgo: 29);
        var before = await FindTracesAsync(sara);
        before.Should().Contain(["Users", "Submissions", "StoredFiles", "Enrollments", "AttendanceRecords", "RefreshTokens", "Activity", "ChildAgreements"]);
        var amineBefore = await FindTracesAsync(amine);
        var yanisBefore = await FindTracesAsync(yanis);

        (await EraseAsync()).Should().Be(1);

        (await FindTracesAsync(sara)).Should().BeEmpty();
        (await CountFilesAsync(sara)).Should().Be(0);

        // One day too early, and a student who is still at the school.
        (await FindTracesAsync(amine)).Should().Equal(amineBefore);
        (await FindTracesAsync(yanis)).Should().Equal(yanisBefore);
        (await CountFilesAsync(amine)).Should().Be(4);
        (await CountFilesAsync(yanis)).Should().Be(4);

        // What belongs to the school and to the parent stays.
        await InDatabaseAsync(async (context, _) =>
        {
            (await context.Assignments.AnyAsync(a => a.Id == _homework)).Should().BeTrue();
            (await context.AttendanceSessions.AnyAsync(a => a.Id == _attendance)).Should().BeTrue();
            (await context.Users.AnyAsync(u => u.Id == _parent)).Should().BeTrue();
            (await context.AgreementDecisions.CountAsync()).Should().Be(3);
            return true;
        });
        var agreements = await HttpClient.GetFromJsonAsync<List<ChildAgreementResponse>>("api/agreements");
        agreements!.Select(a => a.ChildName).Should().Equal("Yanis Bensalem");
        var activity = await HttpClient.GetFromJsonAsync<PagedList<ActivityResponse>>("api/activity?page=1&pageSize=50");
        activity!.Items.Should().Contain(e => e.Name == "" && e.Kind == "Person" && e.Action == "Deleted");

        (await EraseAsync()).Should().Be(0);
    }

    [Fact]
    public async Task OtherPeople_ShouldNotBeErased()
    {
        await ArrangeSchoolAsync();
        var sara = await AddChildAsync("sara", "Sara Bensalem");
        await DeleteAsync(_teacher, daysAgo: 400);
        await DeleteAsync(_parent, daysAgo: 400);

        (await EraseAsync()).Should().Be(0);

        // The homework of a teacher who left still belongs to the students.
        await InDatabaseAsync(async (context, _) =>
        {
            (await context.Assignments.AnyAsync(a => a.Id == _homework)).Should().BeTrue();
            (await context.Submissions.CountAsync(s => s.StudentId == sara.Id)).Should().Be(1);
            return true;
        });
    }

    [Fact]
    public async Task ErasedAgreement_ShouldNotOpenAnotherAccount()
    {
        await ArrangeSchoolAsync();
        var sara = await AddChildAsync("sara", "Sara Bensalem");
        var agreementId = await InDatabaseAsync((context, _) =>
            context.ChildAgreements.Where(a => a.StudentId == sara.Id).Select(a => a.Id).SingleAsync());
        await DeleteAsync(sara.Id, daysAgo: 31);
        await EraseAsync();

        var response = await HttpClient.PostAsJsonAsync(
            "api/users/register", new { username = "sara2", password = "blue river 7", fullName = "Sara", role = 2, agreementId });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Contain("Agreement.Required");
    }

    [Fact]
    public async Task FailedStudent_ShouldBeTriedAgain_WithoutStoppingTheOthers()
    {
        await ArrangeSchoolAsync();
        var sara = await AddChildAsync("sara", "Sara Bensalem");
        var amine = await AddChildAsync("amine", "Amine Bensalem");
        await DeleteAsync(sara.Id, daysAgo: 31);
        await DeleteAsync(amine.Id, daysAgo: 31);

        var erased = await InDatabaseAsync((context, services) => new StudentEraser(
            context, new BrokenStorage(services.GetRequiredService<IFileStorage>(), sara.Files[1]), NullLogger<StudentEraser>.Instance).EraseAsync());

        erased.Should().Be(1);
        (await FindTracesAsync(amine)).Should().BeEmpty();
        (await FindTracesAsync(sara)).Should().Contain(["Users", "StoredFiles"]);

        (await EraseAsync()).Should().Be(1);
        (await FindTracesAsync(sara)).Should().BeEmpty();
        (await CountFilesAsync(sara)).Should().Be(0);
    }

    /// <summary>Cannot delete one of the files.</summary>
    private sealed class BrokenStorage(IFileStorage storage, string brokenFile) : IFileStorage
    {
        public Task<string> SaveFileAsync(Stream fileStream, string extension, CancellationToken cancellationToken = default) =>
            storage.SaveFileAsync(fileStream, extension, cancellationToken);

        public bool HasRoomFor(long sizeInBytes) => storage.HasRoomFor(sizeInBytes);

        public Stream? OpenFile(string storageName) => storage.OpenFile(storageName);

        public void DeleteFile(string storageName)
        {
            if (storageName == brokenFile)
            {
                throw new IOException("The disk does not answer.");
            }

            storage.DeleteFile(storageName);
        }
    }
}
