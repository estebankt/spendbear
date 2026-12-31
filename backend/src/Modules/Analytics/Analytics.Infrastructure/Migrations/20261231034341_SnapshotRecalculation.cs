using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Analytics.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SnapshotRecalculation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CalculatedAt",
                schema: "analytics",
                table: "analytic_snapshots",
                type: "timestamp with time zone",
                nullable: true);

            // The RowVersion property maps to xmin, a column every PostgreSQL table already has.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CalculatedAt",
                schema: "analytics",
                table: "analytic_snapshots");
        }
    }
}
