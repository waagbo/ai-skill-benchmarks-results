using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaskBoard.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class CardLabelOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CardLabel_Labels_LabelsId",
                table: "CardLabel");

            migrationBuilder.RenameColumn(
                name: "LabelsId",
                table: "CardLabel",
                newName: "LabelId");

            migrationBuilder.RenameIndex(
                name: "IX_CardLabel_LabelsId",
                table: "CardLabel",
                newName: "IX_CardLabel_LabelId");

            migrationBuilder.AddColumn<int>(
                name: "Position",
                table: "CardLabel",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddForeignKey(
                name: "FK_CardLabel_Labels_LabelId",
                table: "CardLabel",
                column: "LabelId",
                principalTable: "Labels",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CardLabel_Labels_LabelId",
                table: "CardLabel");

            migrationBuilder.DropColumn(
                name: "Position",
                table: "CardLabel");

            migrationBuilder.RenameColumn(
                name: "LabelId",
                table: "CardLabel",
                newName: "LabelsId");

            migrationBuilder.RenameIndex(
                name: "IX_CardLabel_LabelId",
                table: "CardLabel",
                newName: "IX_CardLabel_LabelsId");

            migrationBuilder.AddForeignKey(
                name: "FK_CardLabel_Labels_LabelsId",
                table: "CardLabel",
                column: "LabelsId",
                principalTable: "Labels",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
