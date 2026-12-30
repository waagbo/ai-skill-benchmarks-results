using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaskBoard.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class EditorsAndViewers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) =>
            // The role that was "Member" is now "Editor". The column, a string, stays as it is.
            migrationBuilder.Sql("""UPDATE "Memberships" SET "Role" = 'Editor' WHERE "Role" = 'Member';""");

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) =>
            // The older version knows no Viewers either.
            migrationBuilder.Sql("""UPDATE "Memberships" SET "Role" = 'Member' WHERE "Role" <> 'Owner';""");
    }
}
