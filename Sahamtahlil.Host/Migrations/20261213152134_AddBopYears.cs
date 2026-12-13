using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Sahamtahlil.Host.Financials.Data;

#nullable disable

namespace Sahamtahlil.Host.Migrations
{
    /// <inheritdoc />
    public partial class AddBopYears : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BopYears",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Year = table.Column<int>(type: "int", nullable: false),
                    GoodsExports = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    GoodsImports = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    ServicesExports = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    ServicesImports = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    OilGasExports = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    NonOilExports = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    NetCapitalInflow = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BopYears", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BopYears_IsDeleted",
                table: "BopYears",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_BopYears_Year",
                table: "BopYears",
                column: "Year",
                unique: true,
                filter: "[IsDeleted] = 0");

            // داده‌های اولیهٔ سال‌های ۱۳۸۰ تا ۱۴۰۳ از فایل «حساب-جاری-تجارت-سرمایه»؛
            // منبع مشترک این migration و تست‌های صحت، کلاس BopSeedData است
            foreach (var row in BopSeedData.Rows)
            {
                migrationBuilder.InsertData(
                    table: "BopYears",
                    columns: new[]
                    {
                        "Id", "Year", "GoodsExports", "GoodsImports", "ServicesExports", "ServicesImports",
                        "OilGasExports", "NonOilExports", "NetCapitalInflow", "CreatedByUserId", "CreatedAt", "IsDeleted"
                    },
                    values: new object[]
                    {
                        row.Id, row.Year, row.GoodsExports, row.GoodsImports, row.ServicesExports, row.ServicesImports,
                        row.OilGasExports, row.NonOilExports, row.NetCapitalInflow,
                        "", new DateTime(2026, 12, 13, 0, 0, 0, DateTimeKind.Utc), false
                    });
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BopYears");
        }
    }
}
