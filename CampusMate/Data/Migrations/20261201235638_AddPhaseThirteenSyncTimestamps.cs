using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusMate.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPhaseThirteenSyncTimestamps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "Exams",
                type: "TEXT",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "ClassSchedules",
                type: "TEXT",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "Attendances",
                type: "TEXT",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.Sql(
                "UPDATE \"Exams\" SET \"UpdatedAt\" = \"CreatedAt\" WHERE \"UpdatedAt\" = '0001-01-01 00:00:00';");
            migrationBuilder.Sql(
                "UPDATE \"ClassSchedules\" SET \"UpdatedAt\" = \"CreatedAt\" WHERE \"UpdatedAt\" = '0001-01-01 00:00:00';");
            migrationBuilder.Sql(
                "UPDATE \"Attendances\" SET \"UpdatedAt\" = \"CreatedAt\" WHERE \"UpdatedAt\" = '0001-01-01 00:00:00';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "ClassSchedules");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "Attendances");
        }
    }
}
