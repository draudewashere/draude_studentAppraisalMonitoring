using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudentAppraisalMonitoring.Migrations
{
    /// <inheritdoc />
    public partial class AddStudentYearLevel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "YearLevel",
                table: "Students",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "YearLevel",
                table: "Students");
        }
    }
}
