using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Sahamtahlil.Host.Financials.Data;

#nullable disable

namespace Sahamtahlil.Host.Migrations
{
    /// <inheritdoc />
    public partial class AddLiquidityMonths : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LiquidityMonths",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Year = table.Column<int>(type: "int", nullable: false),
                    Month = table.Column<int>(type: "int", nullable: false),
                    Money = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    QuasiMoney = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    Liquidity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    MarketFx = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LiquidityMonths", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LiquidityMonths_IsDeleted",
                table: "LiquidityMonths",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_LiquidityMonths_Year_Month",
                table: "LiquidityMonths",
                columns: new[] { "Year", "Month" },
                unique: true,
                filter: "[IsDeleted] = 0");

            // داده‌های اولیه از فایل «نقدینگی و دلار ماهانه از ۱۳۸۰ تا ۱۴۰۲»
            foreach (var row in LiquiditySeedData.Rows)
            {
                migrationBuilder.InsertData(
                    table: "LiquidityMonths",
                    columns: new[]
                    {
                        "Year", "Month", "Money", "QuasiMoney", "Liquidity", "MarketFx",
                        "CreatedByUserId", "CreatedAt", "IsDeleted"
                    },
                    values: new object[]
                    {
                        row.Year, row.Month, row.Money, row.QuasiMoney, row.Liquidity, row.MarketFx,
                        "", new DateTime(2026, 12, 18, 0, 0, 0, DateTimeKind.Utc), false
                    });
            }

            // نرخ ارز بازار پایان سال (اسفند) برای مقایسهٔ نرخ مدل با بازار در صفحهٔ تورم؛
            // سال‌های قبل از ۱۳۸۰ در فایل مرجع نیستند و خالی می‌مانند
            foreach (var (year, fx) in LiquiditySeedData.EsfandMarketFx)
            {
                migrationBuilder.UpdateData(
                    table: "InflationYears",
                    keyColumn: "Year",
                    keyValue: year,
                    column: "MarketFx",
                    value: fx);
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LiquidityMonths");

            foreach (var year in LiquiditySeedData.EsfandMarketFx.Keys)
            {
                migrationBuilder.UpdateData(
                    table: "InflationYears",
                    keyColumn: "Year",
                    keyValue: year,
                    column: "MarketFx",
                    value: null);
            }
        }
    }
}
