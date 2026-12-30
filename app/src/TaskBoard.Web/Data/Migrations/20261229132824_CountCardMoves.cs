using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaskBoard.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class CountCardMoves : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MoveCount",
                table: "Cards",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MoveCount",
                table: "Cards");
        }
    }
}
