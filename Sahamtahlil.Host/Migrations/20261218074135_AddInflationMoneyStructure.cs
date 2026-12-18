using Microsoft.EntityFrameworkCore.Migrations;
using Sahamtahlil.Host.Financials.Data;

#nullable disable

namespace Sahamtahlil.Host.Migrations
{
    /// <inheritdoc />
    public partial class AddInflationMoneyStructure : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "BaseMoney",
                table: "InflationYears",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Money",
                table: "InflationYears",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "QuasiMoney",
                table: "InflationYears",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            // تفکیک پول و شبه‌پول سال‌های درج‌شده در migration اولیه، از همان فایل مرجع؛
            // سال ۱۴۰۳ که نقدینگی‌اش برآوردی است خالی می‌ماند
            foreach (var row in InflationSeedData.Rows.Where(r => r.Year != 1403))
            {
                migrationBuilder.UpdateData(
                    table: "InflationYears",
                    keyColumn: "Id",
                    keyValue: row.Id,
                    columns: new[] { "Money", "QuasiMoney" },
                    values: new object[] { row.Money, row.QuasiMoney });
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BaseMoney",
                table: "InflationYears");

            migrationBuilder.DropColumn(
                name: "Money",
                table: "InflationYears");

            migrationBuilder.DropColumn(
                name: "QuasiMoney",
                table: "InflationYears");
        }
    }
}
