using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusMate.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPhaseTwelveSyncIdsAndTombstones : Migration
    {
        private static readonly string[] BackfillTables =
        [
            "StudyTasks",
            "Semesters",
            "Notes",
            "Exams",
            "Courses",
            "ClassSchedules",
            "Attendances",
            "Assignments"
        ];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "SyncId",
                table: "StudyTasks",
                type: "TEXT",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "SyncId",
                table: "Semesters",
                type: "TEXT",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "SyncId",
                table: "Notes",
                type: "TEXT",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "SyncId",
                table: "Exams",
                type: "TEXT",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "SyncId",
                table: "Courses",
                type: "TEXT",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "SyncId",
                table: "ClassSchedules",
                type: "TEXT",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "SyncId",
                table: "Attendances",
                type: "TEXT",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "SyncId",
                table: "Assignments",
                type: "TEXT",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateTable(
                name: "SyncTombstones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    EntityType = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    EntitySyncId = table.Column<Guid>(type: "TEXT", nullable: false),
                    DeletedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SyncTombstones", x => x.Id);
                });

            // Backfill unique RFC-4122 v4 UUIDs on any existing rows before applying UNIQUE SyncId indexes.
            foreach (var table in BackfillTables)
            {
                migrationBuilder.Sql(
                    $"UPDATE \"{table}\" SET \"SyncId\" = lower(" +
                    "hex(randomblob(4)) || '-' || hex(randomblob(2)) || '-4' || substr(hex(randomblob(2)), 2, 3) || '-' || " +
                    "substr('89ab', abs(random()) % 4 + 1, 1) || substr(hex(randomblob(2)), 2, 3) || '-' || hex(randomblob(6))) " +
                    "WHERE \"SyncId\" = '00000000-0000-0000-0000-000000000000' OR \"SyncId\" = '';");
            }

            migrationBuilder.CreateIndex(
                name: "IX_StudyTasks_SyncId",
                table: "StudyTasks",
                column: "SyncId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Semesters_SyncId",
                table: "Semesters",
                column: "SyncId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Notes_SyncId",
                table: "Notes",
                column: "SyncId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Exams_SyncId",
                table: "Exams",
                column: "SyncId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Courses_SyncId",
                table: "Courses",
                column: "SyncId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClassSchedules_SyncId",
                table: "ClassSchedules",
                column: "SyncId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_SyncId",
                table: "Attendances",
                column: "SyncId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_SyncId",
                table: "Assignments",
                column: "SyncId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SyncTombstones_DeletedAtUtc",
                table: "SyncTombstones",
                column: "DeletedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_SyncTombstones_EntityType_EntitySyncId",
                table: "SyncTombstones",
                columns: new[] { "EntityType", "EntitySyncId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SyncTombstones");

            migrationBuilder.DropIndex(
                name: "IX_StudyTasks_SyncId",
                table: "StudyTasks");

            migrationBuilder.DropIndex(
                name: "IX_Semesters_SyncId",
                table: "Semesters");

            migrationBuilder.DropIndex(
                name: "IX_Notes_SyncId",
                table: "Notes");

            migrationBuilder.DropIndex(
                name: "IX_Exams_SyncId",
                table: "Exams");

            migrationBuilder.DropIndex(
                name: "IX_Courses_SyncId",
                table: "Courses");

            migrationBuilder.DropIndex(
                name: "IX_ClassSchedules_SyncId",
                table: "ClassSchedules");

            migrationBuilder.DropIndex(
                name: "IX_Attendances_SyncId",
                table: "Attendances");

            migrationBuilder.DropIndex(
                name: "IX_Assignments_SyncId",
                table: "Assignments");

            migrationBuilder.DropColumn(
                name: "SyncId",
                table: "StudyTasks");

            migrationBuilder.DropColumn(
                name: "SyncId",
                table: "Semesters");

            migrationBuilder.DropColumn(
                name: "SyncId",
                table: "Notes");

            migrationBuilder.DropColumn(
                name: "SyncId",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "SyncId",
                table: "Courses");

            migrationBuilder.DropColumn(
                name: "SyncId",
                table: "ClassSchedules");

            migrationBuilder.DropColumn(
                name: "SyncId",
                table: "Attendances");

            migrationBuilder.DropColumn(
                name: "SyncId",
                table: "Assignments");
        }
    }
}
