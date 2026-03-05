using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoBuddy.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddBillPayer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BillPayer",
                table: "Statements",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BillPayer",
                table: "Statements");
        }
    }
}
