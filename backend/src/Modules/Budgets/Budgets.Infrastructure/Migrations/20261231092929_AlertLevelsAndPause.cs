using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Budgets.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AlertLevelsAndPause : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<List<decimal>>(
                name: "AlertLevels",
                schema: "budgets",
                table: "Budgets",
                type: "numeric[]",
                nullable: false,
                defaultValueSql: "'{}'");

            migrationBuilder.AddColumn<decimal>(
                name: "AlertedLevel",
                schema: "budgets",
                table: "Budgets",
                type: "numeric(5,2)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsPaused",
                schema: "budgets",
                table: "Budgets",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // Their alert has been sent, so it isn't sent again
            migrationBuilder.Sql("""
                UPDATE budgets."Budgets" SET "AlertedLevel" = "WarningThreshold" WHERE "WarningTriggered";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AlertLevels",
                schema: "budgets",
                table: "Budgets");

            migrationBuilder.DropColumn(
                name: "AlertedLevel",
                schema: "budgets",
                table: "Budgets");

            migrationBuilder.DropColumn(
                name: "IsPaused",
                schema: "budgets",
                table: "Budgets");
        }
    }
}
