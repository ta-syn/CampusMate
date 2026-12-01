using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusMate.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPhaseTwoPerfAndSecurity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Courses_CreditHours",
                table: "Courses");

            migrationBuilder.AlterColumn<string>(
                name: "StudentId",
                table: "Students",
                type: "TEXT",
                maxLength: 40,
                nullable: false,
                collation: "NOCASE",
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldMaxLength: 40);

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                table: "Students",
                type: "TEXT",
                maxLength: 160,
                nullable: false,
                collation: "NOCASE",
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldMaxLength: 160);

            migrationBuilder.AddColumn<int>(
                name: "FailedLoginCount",
                table: "Students",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "LockoutUntilUtc",
                table: "Students",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RecoveryKeyHash",
                table: "Students",
                type: "TEXT",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RecoveryKeySalt",
                table: "Students",
                type: "TEXT",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CourseCode",
                table: "Courses",
                type: "TEXT",
                maxLength: 24,
                nullable: false,
                collation: "NOCASE",
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldMaxLength: 24);

            migrationBuilder.CreateIndex(
                name: "IX_Exams_ExamDate",
                table: "Exams",
                column: "ExamDate");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Courses_CreditHours",
                table: "Courses",
                sql: "\"CreditHours\" >= 0 AND \"CreditHours\" <= 10");

            migrationBuilder.CreateIndex(
                name: "IX_ClassSchedules_DayOfWeek_StartTime",
                table: "ClassSchedules",
                columns: new[] { "DayOfWeek", "StartTime" });

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_ClassDate",
                table: "Attendances",
                column: "ClassDate");

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_DueDate",
                table: "Assignments",
                column: "DueDate");

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_Status_DueDate",
                table: "Assignments",
                columns: new[] { "Status", "DueDate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Exams_ExamDate",
                table: "Exams");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Courses_CreditHours",
                table: "Courses");

            migrationBuilder.DropIndex(
                name: "IX_ClassSchedules_DayOfWeek_StartTime",
                table: "ClassSchedules");

            migrationBuilder.DropIndex(
                name: "IX_Attendances_ClassDate",
                table: "Attendances");

            migrationBuilder.DropIndex(
                name: "IX_Assignments_DueDate",
                table: "Assignments");

            migrationBuilder.DropIndex(
                name: "IX_Assignments_Status_DueDate",
                table: "Assignments");

            migrationBuilder.DropColumn(
                name: "FailedLoginCount",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "LockoutUntilUtc",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "RecoveryKeyHash",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "RecoveryKeySalt",
                table: "Students");

            migrationBuilder.AlterColumn<string>(
                name: "StudentId",
                table: "Students",
                type: "TEXT",
                maxLength: 40,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldMaxLength: 40,
                oldCollation: "NOCASE");

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                table: "Students",
                type: "TEXT",
                maxLength: 160,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldMaxLength: 160,
                oldCollation: "NOCASE");

            migrationBuilder.AlterColumn<string>(
                name: "CourseCode",
                table: "Courses",
                type: "TEXT",
                maxLength: 24,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldMaxLength: 24,
                oldCollation: "NOCASE");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Courses_CreditHours",
                table: "Courses",
                sql: "\"CreditHours\" > 0 AND \"CreditHours\" <= 10");
        }
    }
}
