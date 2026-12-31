using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Budgets.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class BudgetRenewal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "AnchorDate",
                schema: "budgets",
                table: "Budgets",
                type: "timestamptz",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<bool>(
                name: "IsLatestPeriod",
                schema: "budgets",
                table: "Budgets",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "SeriesId",
                schema: "budgets",
                table: "Budgets",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<DateTime>(
                name: "SpentCalculatedAt",
                schema: "budgets",
                table: "Budgets",
                type: "timestamptz",
                nullable: true);

            // The RowVersion property maps to xmin, a column every PostgreSQL table already has.

            // Existing budgets each become a series of their own. SpentCalculatedAt stays null,
            // which makes the app work out their spending the first time it runs.
            migrationBuilder.Sql("""
                UPDATE budgets."Budgets"
                SET "SeriesId" = "Id",
                    "AnchorDate" = "StartDate",
                    "EndDate" = CASE
                        WHEN date_trunc('second', "EndDate") = "EndDate"
                        THEN "EndDate" + interval '999999 microseconds'
                        ELSE "EndDate"
                    END;
                """);

            // Budgets never renewed until now, so people may have added each month by hand.
            // Only renew a budget if there isn't already a later one just like it.
            migrationBuilder.Sql("""
                UPDATE budgets."Budgets" b
                SET "IsLatestPeriod" = NOT EXISTS (
                    SELECT 1 FROM budgets."Budgets" later
                    WHERE later."UserId" = b."UserId"
                      AND later."CategoryId" IS NOT DISTINCT FROM b."CategoryId"
                      AND later."Currency" = b."Currency"
                      AND later."Period" = b."Period"
                      AND later."StartDate" > b."EndDate");
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Budgets_DueForRenewal",
                schema: "budgets",
                table: "Budgets",
                column: "EndDate",
                filter: "\"IsLatestPeriod\"");

            migrationBuilder.CreateIndex(
                name: "IX_Budgets_SeriesId_StartDate",
                schema: "budgets",
                table: "Budgets",
                columns: new[] { "SeriesId", "StartDate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Budgets_DueForRenewal",
                schema: "budgets",
                table: "Budgets");

            migrationBuilder.DropIndex(
                name: "IX_Budgets_SeriesId_StartDate",
                schema: "budgets",
                table: "Budgets");

            migrationBuilder.DropColumn(
                name: "AnchorDate",
                schema: "budgets",
                table: "Budgets");

            migrationBuilder.DropColumn(
                name: "IsLatestPeriod",
                schema: "budgets",
                table: "Budgets");

            migrationBuilder.DropColumn(
                name: "SeriesId",
                schema: "budgets",
                table: "Budgets");

            migrationBuilder.DropColumn(
                name: "SpentCalculatedAt",
                schema: "budgets",
                table: "Budgets");
        }
    }
}
