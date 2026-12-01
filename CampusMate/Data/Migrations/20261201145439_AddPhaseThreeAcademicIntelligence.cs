using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusMate.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPhaseThreeAcademicIntelligence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Courses_CourseCode",
                table: "Courses");

            migrationBuilder.DropIndex(
                name: "IX_Attendances_CourseId_ClassDate",
                table: "Attendances");

            migrationBuilder.AddColumn<int>(
                name: "AssignmentId",
                table: "StudyTasks",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CourseId",
                table: "StudyTasks",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "EstimatedMinutes",
                table: "StudyTasks",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ExamId",
                table: "StudyTasks",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LoggedFocusMinutes",
                table: "StudyTasks",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "RecurrenceRule",
                table: "StudyTasks",
                type: "TEXT",
                maxLength: 16,
                nullable: false,
                defaultValue: "None");

            migrationBuilder.AddColumn<double>(
                name: "MaxMarks",
                table: "Exams",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "ObtainedMarks",
                table: "Exams",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "WeightPercentage",
                table: "Exams",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FinalLetterGrade",
                table: "Courses",
                type: "TEXT",
                maxLength: 8,
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "FinalNumericScore",
                table: "Courses",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SemesterId",
                table: "Courses",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "TargetAttendancePercent",
                table: "Courses",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SessionType",
                table: "Attendances",
                type: "TEXT",
                maxLength: 16,
                nullable: false,
                defaultValue: "Regular");

            migrationBuilder.AddColumn<double>(
                name: "MaxMarks",
                table: "Assignments",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "ObtainedMarks",
                table: "Assignments",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "WeightPercentage",
                table: "Assignments",
                type: "REAL",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Semesters",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false, collation: "NOCASE"),
                    StartDate = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    EndDate = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    IsCurrent = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    IsArchived = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Semesters", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StudyTasks_AssignmentId",
                table: "StudyTasks",
                column: "AssignmentId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyTasks_CourseId",
                table: "StudyTasks",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyTasks_ExamId",
                table: "StudyTasks",
                column: "ExamId");

            migrationBuilder.CreateIndex(
                name: "IX_Courses_CourseCode",
                table: "Courses",
                column: "CourseCode");

            migrationBuilder.CreateIndex(
                name: "IX_Courses_SemesterId_CourseCode",
                table: "Courses",
                columns: new[] { "SemesterId", "CourseCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_CourseId_ClassDate_SessionType",
                table: "Attendances",
                columns: new[] { "CourseId", "ClassDate", "SessionType" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Semesters_IsCurrent_IsArchived",
                table: "Semesters",
                columns: new[] { "IsCurrent", "IsArchived" });

            migrationBuilder.CreateIndex(
                name: "IX_Semesters_Name",
                table: "Semesters",
                column: "Name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Courses_Semesters_SemesterId",
                table: "Courses",
                column: "SemesterId",
                principalTable: "Semesters",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_StudyTasks_Assignments_AssignmentId",
                table: "StudyTasks",
                column: "AssignmentId",
                principalTable: "Assignments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_StudyTasks_Courses_CourseId",
                table: "StudyTasks",
                column: "CourseId",
                principalTable: "Courses",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_StudyTasks_Exams_ExamId",
                table: "StudyTasks",
                column: "ExamId",
                principalTable: "Exams",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            // Auto-migrate existing student semester text into a first-class current Semester
            // and link any pre-existing Courses without clobbering brand-new empty test DBs.
            migrationBuilder.Sql("""
                INSERT INTO "Semesters" ("Name", "IsCurrent", "IsArchived", "CreatedAt", "UpdatedAt")
                SELECT TRIM("Semester"), 1, 0, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP
                FROM "Students"
                WHERE TRIM(COALESCE("Semester", '')) <> ''
                  AND NOT EXISTS (SELECT 1 FROM "Semesters")
                LIMIT 1;

                UPDATE "Courses"
                SET "SemesterId" = (SELECT "Id" FROM "Semesters" ORDER BY "IsCurrent" DESC, "Id" ASC LIMIT 1)
                WHERE "SemesterId" IS NULL
                  AND EXISTS (SELECT 1 FROM "Semesters");
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Courses_Semesters_SemesterId",
                table: "Courses");

            migrationBuilder.DropForeignKey(
                name: "FK_StudyTasks_Assignments_AssignmentId",
                table: "StudyTasks");

            migrationBuilder.DropForeignKey(
                name: "FK_StudyTasks_Courses_CourseId",
                table: "StudyTasks");

            migrationBuilder.DropForeignKey(
                name: "FK_StudyTasks_Exams_ExamId",
                table: "StudyTasks");

            migrationBuilder.DropTable(
                name: "Semesters");

            migrationBuilder.DropIndex(
                name: "IX_StudyTasks_AssignmentId",
                table: "StudyTasks");

            migrationBuilder.DropIndex(
                name: "IX_StudyTasks_CourseId",
                table: "StudyTasks");

            migrationBuilder.DropIndex(
                name: "IX_StudyTasks_ExamId",
                table: "StudyTasks");

            migrationBuilder.DropIndex(
                name: "IX_Courses_CourseCode",
                table: "Courses");

            migrationBuilder.DropIndex(
                name: "IX_Courses_SemesterId_CourseCode",
                table: "Courses");

            migrationBuilder.DropIndex(
                name: "IX_Attendances_CourseId_ClassDate_SessionType",
                table: "Attendances");

            migrationBuilder.DropColumn(
                name: "AssignmentId",
                table: "StudyTasks");

            migrationBuilder.DropColumn(
                name: "CourseId",
                table: "StudyTasks");

            migrationBuilder.DropColumn(
                name: "EstimatedMinutes",
                table: "StudyTasks");

            migrationBuilder.DropColumn(
                name: "ExamId",
                table: "StudyTasks");

            migrationBuilder.DropColumn(
                name: "LoggedFocusMinutes",
                table: "StudyTasks");

            migrationBuilder.DropColumn(
                name: "RecurrenceRule",
                table: "StudyTasks");

            migrationBuilder.DropColumn(
                name: "MaxMarks",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "ObtainedMarks",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "WeightPercentage",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "FinalLetterGrade",
                table: "Courses");

            migrationBuilder.DropColumn(
                name: "FinalNumericScore",
                table: "Courses");

            migrationBuilder.DropColumn(
                name: "SemesterId",
                table: "Courses");

            migrationBuilder.DropColumn(
                name: "TargetAttendancePercent",
                table: "Courses");

            migrationBuilder.DropColumn(
                name: "SessionType",
                table: "Attendances");

            migrationBuilder.DropColumn(
                name: "MaxMarks",
                table: "Assignments");

            migrationBuilder.DropColumn(
                name: "ObtainedMarks",
                table: "Assignments");

            migrationBuilder.DropColumn(
                name: "WeightPercentage",
                table: "Assignments");

            migrationBuilder.CreateIndex(
                name: "IX_Courses_CourseCode",
                table: "Courses",
                column: "CourseCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_CourseId_ClassDate",
                table: "Attendances",
                columns: new[] { "CourseId", "ClassDate" },
                unique: true);
        }
    }
}
