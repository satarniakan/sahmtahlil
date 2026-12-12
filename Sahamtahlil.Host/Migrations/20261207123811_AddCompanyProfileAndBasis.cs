using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sahamtahlil.Host.Migrations
{
    /// <inheritdoc />
    public partial class AddCompanyProfileAndBasis : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AnalysisBasis",
                table: "PeriodReports",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Profile",
                table: "Companies",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AnalysisBasis",
                table: "PeriodReports");

            migrationBuilder.DropColumn(
                name: "Profile",
                table: "Companies");
        }
    }
}
