using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AceBookApp.Migrations
{
    /// <inheritdoc />
    public partial class changedloogedemailtologgedUserIdinadditionaldetailsmodel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Loggedemail",
                table: "additionAccountDetails",
                newName: "LoggedUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "LoggedUserId",
                table: "additionAccountDetails",
                newName: "Loggedemail");
        }
    }
}
