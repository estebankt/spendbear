using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StatementImport.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ParseStatementsInBackground : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LeftOutRows",
                schema: "statement_import",
                table: "StatementUploads",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "NextParseAt",
                schema: "statement_import",
                table: "StatementUploads",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ParseAttempts",
                schema: "statement_import",
                table: "StatementUploads",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "StatementText",
                schema: "statement_import",
                table: "StatementUploads",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsIncluded",
                schema: "statement_import",
                table: "ParsedTransactions",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "NeedsCheck",
                schema: "statement_import",
                table: "ParsedTransactions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_StatementUploads_NextParseAt",
                schema: "statement_import",
                table: "StatementUploads",
                column: "NextParseAt",
                filter: "\"Status\" = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_StatementUploads_NextParseAt",
                schema: "statement_import",
                table: "StatementUploads");

            migrationBuilder.DropColumn(
                name: "LeftOutRows",
                schema: "statement_import",
                table: "StatementUploads");

            migrationBuilder.DropColumn(
                name: "NextParseAt",
                schema: "statement_import",
                table: "StatementUploads");

            migrationBuilder.DropColumn(
                name: "ParseAttempts",
                schema: "statement_import",
                table: "StatementUploads");

            migrationBuilder.DropColumn(
                name: "StatementText",
                schema: "statement_import",
                table: "StatementUploads");

            migrationBuilder.DropColumn(
                name: "IsIncluded",
                schema: "statement_import",
                table: "ParsedTransactions");

            migrationBuilder.DropColumn(
                name: "NeedsCheck",
                schema: "statement_import",
                table: "ParsedTransactions");
        }
    }
}
