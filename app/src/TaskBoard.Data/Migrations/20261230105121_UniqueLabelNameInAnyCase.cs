using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaskBoard.Data.Migrations
{
    /// <summary>
    /// Label names are unique on a board in any case. The server checks this, but two requests at the same
    /// time both pass the check. EF cannot describe an index on an expression, so the model does not have it.
    /// </summary>
    public partial class UniqueLabelNameInAnyCase : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """CREATE UNIQUE INDEX "IX_Labels_BoardId_LowerName" ON "Labels" ("BoardId", lower("Name"));""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""DROP INDEX "IX_Labels_BoardId_LowerName";""");
        }
    }
}
