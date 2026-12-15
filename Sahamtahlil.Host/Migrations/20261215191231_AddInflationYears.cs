using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Sahamtahlil.Host.Financials.Data;

#nullable disable

namespace Sahamtahlil.Host.Migrations
{
    /// <inheritdoc />
    public partial class AddInflationYears : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PeriodActivities_CompanyId_PeriodYear_PeriodMonth",
                table: "PeriodActivities");

            migrationBuilder.CreateTable(
                name: "InflationYears",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Year = table.Column<int>(type: "int", nullable: false),
                    Liquidity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    RealGdp = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    RealGdpGrowth = table.Column<decimal>(type: "decimal(18,9)", precision: 18, scale: 9, nullable: true),
                    MarketFx = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    IsEstimate = table.Column<bool>(type: "bit", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InflationYears", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PeriodActivities_CompanyId_PeriodYear_PeriodMonth",
                table: "PeriodActivities",
                columns: new[] { "CompanyId", "PeriodYear", "PeriodMonth" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_InflationYears_IsDeleted",
                table: "InflationYears",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_InflationYears_Year",
                table: "InflationYears",
                column: "Year",
                unique: true,
                filter: "[IsDeleted] = 0");

            // داده‌های اولیه از فایل Session 9 (نقدینگی ۱۳۵۲–۱۴۰۳ و تولید واقعی ۱۳۷۱–۱۴۰۲)
            foreach (var row in InflationSeedData.Rows)
            {
                migrationBuilder.InsertData(
                    table: "InflationYears",
                    columns: new[]
                    {
                        "Id", "Year", "Liquidity", "RealGdp", "RealGdpGrowth", "MarketFx", "IsEstimate",
                        "CreatedByUserId", "CreatedAt", "IsDeleted"
                    },
                    values: new object[]
                    {
                        row.Id, row.Year, row.Liquidity, row.RealGdp, row.RealGdpGrowth, row.MarketFx, row.IsEstimate,
                        "", new DateTime(2026, 12, 15, 0, 0, 0, DateTimeKind.Utc), false
                    });
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InflationYears");

            migrationBuilder.DropIndex(
                name: "IX_PeriodActivities_CompanyId_PeriodYear_PeriodMonth",
                table: "PeriodActivities");

            migrationBuilder.CreateIndex(
                name: "IX_PeriodActivities_CompanyId_PeriodYear_PeriodMonth",
                table: "PeriodActivities",
                columns: new[] { "CompanyId", "PeriodYear", "PeriodMonth" },
                unique: true);
        }
    }
}
