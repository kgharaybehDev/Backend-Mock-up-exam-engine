using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProExam.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTimeSpentSecondsToCandidateAnswer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "time_spent_seconds",
                table: "candidate_answer",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "time_spent_seconds",
                table: "candidate_answer");
        }
    }
}
