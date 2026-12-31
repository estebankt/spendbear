using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StatementImport.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ParsingProgress : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ParsingProgress",
                schema: "statement_import",
                columns: table => new
                {
                    StatementUploadId = table.Column<Guid>(type: "uuid", nullable: false),
                    TransactionsFound = table.Column<int>(type: "integer", nullable: false),
                    Percent = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParsingProgress", x => x.StatementUploadId);
                    table.ForeignKey(
                        name: "FK_ParsingProgress_StatementUploads_StatementUploadId",
                        column: x => x.StatementUploadId,
                        principalSchema: "statement_import",
                        principalTable: "StatementUploads",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ParsingProgress",
                schema: "statement_import");
        }
    }
}
