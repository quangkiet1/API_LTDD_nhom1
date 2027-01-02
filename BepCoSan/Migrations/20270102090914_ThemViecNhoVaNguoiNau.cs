using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BepCoSan.Migrations
{
    /// <inheritdoc />
    public partial class ThemViecNhoVaNguoiNau : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Cook",
                table: "CookingTasks",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "Cooks",
                table: "CookingSessions",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<bool>(
                name: "IsUnused",
                table: "CookingSessionIngredients",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "RecipeStepActions",
                columns: table => new
                {
                    RecipeId = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    StepOrder = table.Column<int>(type: "int", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    Content = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    DoneSign = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    NeedsIngredientId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecipeStepActions", x => new { x.RecipeId, x.StepOrder, x.SortOrder });
                    table.ForeignKey(
                        name: "FK_RecipeStepActions_RecipeIngredients_RecipeId_NeedsIngredientId",
                        columns: x => new { x.RecipeId, x.NeedsIngredientId },
                        principalTable: "RecipeIngredients",
                        principalColumns: new[] { "RecipeId", "IngredientId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RecipeStepActions_RecipeSteps_RecipeId_StepOrder",
                        columns: x => new { x.RecipeId, x.StepOrder },
                        principalTable: "RecipeSteps",
                        principalColumns: new[] { "RecipeId", "StepOrder" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RecipeStepActions_RecipeId_NeedsIngredientId",
                table: "RecipeStepActions",
                columns: new[] { "RecipeId", "NeedsIngredientId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RecipeStepActions");

            migrationBuilder.DropColumn(
                name: "Cook",
                table: "CookingTasks");

            migrationBuilder.DropColumn(
                name: "Cooks",
                table: "CookingSessions");

            migrationBuilder.DropColumn(
                name: "IsUnused",
                table: "CookingSessionIngredients");
        }
    }
}
