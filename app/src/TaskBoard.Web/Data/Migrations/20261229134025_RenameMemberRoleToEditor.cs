using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaskBoard.Web.Data.Migrations
{
    /// <summary>Roles are stored by name: V1's members are the editors of this version.</summary>
    public partial class RenameMemberRoleToEditor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) =>
            migrationBuilder.Sql("""UPDATE "BoardMembers" SET "Role" = 'Editor' WHERE "Role" = 'Member';""");

        /// <summary>
    /// Viewers keep their role, which beats letting them write. The V1 app cannot read it: it fails to open a
    /// board that has a viewer until that membership is removed.
    /// </summary>
        protected override void Down(MigrationBuilder migrationBuilder) =>
            migrationBuilder.Sql("""UPDATE "BoardMembers" SET "Role" = 'Member' WHERE "Role" = 'Editor';""");
    }
}
