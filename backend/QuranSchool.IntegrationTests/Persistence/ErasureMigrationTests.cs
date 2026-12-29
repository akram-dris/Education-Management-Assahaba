using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using QuranSchool.Infrastructure.Persistence;
using Testcontainers.PostgreSql;
using Xunit;

namespace QuranSchool.IntegrationTests.Persistence;

/// <summary>Checks what the change does with the accounts and the log from before.</summary>
public class ErasureMigrationTests : IAsyncLifetime
{
    private const string Before = "20261228213653_AddParentAgreements";

    private readonly PostgreSqlContainer _dbContainer = new PostgreSqlBuilder().WithImage("postgres:17-alpine").Build();

    public Task InitializeAsync() => _dbContainer.StartAsync();

    public Task DisposeAsync() => _dbContainer.DisposeAsync().AsTask();

    [Fact]
    public async Task Migration_ShouldStartThe30Days_AndFindTheStudentsInTheLog()
    {
        await using var context = new ApplicationDbContext(
            new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(_dbContainer.GetConnectionString()).Options);
        var migrator = context.GetService<IMigrator>();
        await migrator.MigrateAsync(Before);
        Guid parent = Guid.NewGuid(), sara = Guid.NewGuid(), amine1 = Guid.NewGuid(), amine2 = Guid.NewGuid(), gone = Guid.NewGuid();
        await context.Database.ExecuteSqlAsync($"""
            INSERT INTO "Users" ("Id","Username","PasswordHash","FullName","Role","CreatedAt","LastModifiedAt","IsDeleted","SessionVersion") VALUES
                ({parent},'karim','x','Karim B','Parent',now(),null,false,0),
                ({sara},'sara','x','Sara B','Student',now(),now() - interval '1 year',true,0),
                ({amine1},'amine1','x','Amine B','Student',now(),null,false,0),
                ({amine2},'amine2','x','Amine B','Student',now(),null,false,0);
            INSERT INTO "Activity" ("At","AdminId","AdminName","Action","Kind","ItemId","Name","Fields") VALUES
                (now(),{parent},'Admin','Deleted','Person',{sara},'Sara B',''),
                (now(),{parent},'Admin','Deleted','ParentLink',{gone},'Karim B · Sara B',''),
                (now(),{parent},'Admin','Deleted','ParentLink',{gone},'Karim B · Amine B',''),
                (now(),{parent},'Admin','Added','Person',{parent},'Karim B','');
            """);

        await migrator.MigrateAsync();

        var users = await context.Users.IgnoreQueryFilters().ToDictionaryAsync(u => u.Id);
        // Not a year ago: nobody is erased on the day of the update.
        users[sara].DeletedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        users[amine1].DeletedAt.Should().BeNull();
        // Two students are called Amine, so nobody can say which one it was, and the name goes.
        (await context.Activity.OrderBy(e => e.Id).ToListAsync()).Select(e => (e.StudentId, e.Name)).Should().Equal(
            (sara, "Sara B"), (sara, "Karim B · Sara B"), (null, ""), (null, "Karim B"));
    }
}
