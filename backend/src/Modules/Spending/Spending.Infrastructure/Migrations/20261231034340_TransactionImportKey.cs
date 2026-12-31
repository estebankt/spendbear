using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Spending.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class TransactionImportKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ImportId",
                schema: "spending",
                table: "Transactions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ImportRow",
                schema: "spending",
                table: "Transactions",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_ImportId_ImportRow",
                schema: "spending",
                table: "Transactions",
                columns: new[] { "ImportId", "ImportRow" },
                unique: true,
                filter: "\"ImportId\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Transactions_ImportId_ImportRow",
                schema: "spending",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "ImportId",
                schema: "spending",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "ImportRow",
                schema: "spending",
                table: "Transactions");
        }
    }
}
