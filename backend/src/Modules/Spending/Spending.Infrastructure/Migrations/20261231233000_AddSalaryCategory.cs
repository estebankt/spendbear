using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Spending.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSalaryCategory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Customers may have their own "Salary". They keep it, see CategoryRepository
            migrationBuilder.InsertData(
                table: "categories",
                schema: "spending",
                columns: new[] { "Id", "Name", "Description", "UserId", "IsSystemCategory" },
                values: new object[] { new Guid("3555ce6b-7e73-4dc8-81ff-1166cda933dd"), "Salary", "Paychecks and wages", Guid.Empty, true });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                @"DELETE FROM spending.categories WHERE ""IsSystemCategory"" = true AND ""Name"" = 'Salary';");
        }
    }
}
