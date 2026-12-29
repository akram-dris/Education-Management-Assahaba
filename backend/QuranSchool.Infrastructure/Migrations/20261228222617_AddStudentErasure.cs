using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuranSchool.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddStudentErasure : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt",
                table: "Users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "StudentId",
                table: "Activity",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Activity_StudentId",
                table: "Activity",
                column: "StudentId");

            // Accounts that were deleted before get the full 30 days from now.
            migrationBuilder.Sql("""UPDATE "Users" SET "DeletedAt" = now() WHERE "IsDeleted";""");

            // Whose name is in the old lines of the log. A removed parent link is no longer in the database, so its
            // student is found by the name after the dot, when only one student has that name.
            migrationBuilder.Sql("""
                UPDATE "Activity" a SET "StudentId" = u."Id" FROM "Users" u
                    WHERE a."Kind" = 'Person' AND a."ItemId" = u."Id" AND u."Role" = 'Student';
                UPDATE "Activity" a SET "StudentId" = e."StudentId" FROM "Enrollments" e
                    WHERE a."Kind" = 'Enrollment' AND a."ItemId" = e."Id";
                UPDATE "Activity" a SET "StudentId" = s."StudentId" FROM "Submissions" s
                    WHERE a."Kind" = 'Answer' AND a."ItemId" = s."Id";
                UPDATE "Activity" a SET "StudentId" = l."StudentId" FROM "ParentStudents" l
                    WHERE a."Kind" = 'ParentLink' AND a."ItemId" = l."Id";
                UPDATE "Activity" a SET "StudentId" = u."Id" FROM "Users" u
                    WHERE a."Kind" = 'ParentLink' AND a."StudentId" IS NULL AND u."Role" = 'Student'
                        AND right(a."Name", length(u."FullName") + 3) = ' · ' || u."FullName"
                        AND NOT EXISTS (SELECT 1 FROM "Users" o
                            WHERE o."Role" = 'Student' AND o."FullName" = u."FullName" AND o."Id" <> u."Id");
                -- Nobody can say whose name is in the others, so it could never be erased later. The line itself stays.
                UPDATE "Activity" SET "Name" = '' WHERE "Kind" = 'ParentLink' AND "StudentId" IS NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Activity_StudentId",
                table: "Activity");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "StudentId",
                table: "Activity");
        }
    }
}
