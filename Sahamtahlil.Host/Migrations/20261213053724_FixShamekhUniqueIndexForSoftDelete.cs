using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sahamtahlil.Host.Migrations
{
    /// <inheritdoc />
    public partial class FixShamekhUniqueIndexForSoftDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ShamekhReports_PeriodYear_PeriodMonth",
                table: "ShamekhReports");

            migrationBuilder.CreateIndex(
                name: "IX_ShamekhReports_PeriodYear_PeriodMonth",
                table: "ShamekhReports",
                columns: new[] { "PeriodYear", "PeriodMonth" },
                unique: true,
                filter: "[IsDeleted] = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ShamekhReports_PeriodYear_PeriodMonth",
                table: "ShamekhReports");

            migrationBuilder.CreateIndex(
                name: "IX_ShamekhReports_PeriodYear_PeriodMonth",
                table: "ShamekhReports",
                columns: new[] { "PeriodYear", "PeriodMonth" },
                unique: true);
        }
    }
}
