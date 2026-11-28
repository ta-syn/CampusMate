using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusMate.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddNotePinning : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsPinned",
                table: "Notes",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_Notes_IsPinned_UpdatedAt",
                table: "Notes",
                columns: new[] { "IsPinned", "UpdatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Notes_IsPinned_UpdatedAt",
                table: "Notes");

            migrationBuilder.DropColumn(
                name: "IsPinned",
                table: "Notes");
        }
    }
}
