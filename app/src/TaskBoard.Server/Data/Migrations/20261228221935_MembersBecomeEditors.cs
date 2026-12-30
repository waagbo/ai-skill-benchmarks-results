using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaskBoard.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class MembersBecomeEditors : Migration
    {
        // The role stored as Member is now called Editor, and may do what it could before. The column is as it was.
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(
            """UPDATE "Memberships" SET "Role" = 'Editor' WHERE "Role" = 'Member';""");

        /// <summary>The earlier version has no Viewers, so they too become Members.</summary>
        protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(
            """UPDATE "Memberships" SET "Role" = 'Member' WHERE "Role" IN ('Editor', 'Viewer');""");
    }
}
