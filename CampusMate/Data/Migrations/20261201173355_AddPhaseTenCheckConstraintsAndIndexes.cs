using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusMate.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPhaseTenCheckConstraintsAndIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "CK_StudyTasks_EstimatedMinutes",
                table: "StudyTasks",
                sql: "\"EstimatedMinutes\" IS NULL OR (\"EstimatedMinutes\" >= 1 AND \"EstimatedMinutes\" <= 1440)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StudyTasks_LoggedFocusMinutes",
                table: "StudyTasks",
                sql: "\"LoggedFocusMinutes\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Students_FailedLoginCount",
                table: "Students",
                sql: "\"FailedLoginCount\" >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_Notes_CourseId_UpdatedAt",
                table: "Notes",
                columns: new[] { "CourseId", "UpdatedAt" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Exams_DurationMinutes",
                table: "Exams",
                sql: "\"DurationMinutes\" IS NULL OR (\"DurationMinutes\" >= 5 AND \"DurationMinutes\" <= 720)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Exams_MaxMarks",
                table: "Exams",
                sql: "\"MaxMarks\" IS NULL OR \"MaxMarks\" > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Exams_ObtainedMarks",
                table: "Exams",
                sql: "\"ObtainedMarks\" IS NULL OR \"ObtainedMarks\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Exams_WeightPercentage",
                table: "Exams",
                sql: "\"WeightPercentage\" IS NULL OR (\"WeightPercentage\" >= 0 AND \"WeightPercentage\" <= 100)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Courses_FinalNumericScore",
                table: "Courses",
                sql: "\"FinalNumericScore\" IS NULL OR (\"FinalNumericScore\" >= 0 AND \"FinalNumericScore\" <= 100)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Courses_TargetAttendancePercent",
                table: "Courses",
                sql: "\"TargetAttendancePercent\" IS NULL OR (\"TargetAttendancePercent\" >= 1 AND \"TargetAttendancePercent\" <= 100)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Assignments_MaxMarks",
                table: "Assignments",
                sql: "\"MaxMarks\" IS NULL OR \"MaxMarks\" > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Assignments_ObtainedMarks",
                table: "Assignments",
                sql: "\"ObtainedMarks\" IS NULL OR \"ObtainedMarks\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Assignments_WeightPercentage",
                table: "Assignments",
                sql: "\"WeightPercentage\" IS NULL OR (\"WeightPercentage\" >= 0 AND \"WeightPercentage\" <= 100)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_StudyTasks_EstimatedMinutes",
                table: "StudyTasks");

            migrationBuilder.DropCheckConstraint(
                name: "CK_StudyTasks_LoggedFocusMinutes",
                table: "StudyTasks");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Students_FailedLoginCount",
                table: "Students");

            migrationBuilder.DropIndex(
                name: "IX_Notes_CourseId_UpdatedAt",
                table: "Notes");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Exams_DurationMinutes",
                table: "Exams");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Exams_MaxMarks",
                table: "Exams");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Exams_ObtainedMarks",
                table: "Exams");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Exams_WeightPercentage",
                table: "Exams");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Courses_FinalNumericScore",
                table: "Courses");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Courses_TargetAttendancePercent",
                table: "Courses");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Assignments_MaxMarks",
                table: "Assignments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Assignments_ObtainedMarks",
                table: "Assignments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Assignments_WeightPercentage",
                table: "Assignments");
        }
    }
}
