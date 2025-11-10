using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace hechuyengia.Migrations
{
    /// <inheritdoc />
    public partial class AddCitizenIdToPatients : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CitizenId",
                table: "Patients",
                type: "nvarchar(12)",
                maxLength: 12,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Patients_CitizenId",
                table: "Patients",
                column: "CitizenId",
                unique: true,
                filter: "[CitizenId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Patients_CitizenId",
                table: "Patients");

            migrationBuilder.DropColumn(
                name: "CitizenId",
                table: "Patients");
        }
    }
}
