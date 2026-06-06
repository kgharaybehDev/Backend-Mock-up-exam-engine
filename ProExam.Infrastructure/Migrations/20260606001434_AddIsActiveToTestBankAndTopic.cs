using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProExam.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddIsActiveToTestBankAndTopic : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "is_active",
                table: "topic",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_active",
                table: "test_bank",
                type: "boolean",
                nullable: false,
                defaultValue: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "is_active",
                table: "topic");

            migrationBuilder.DropColumn(
                name: "is_active",
                table: "test_bank");
        }
    }
}
