using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BepCoSan.Migrations
{
    /// <inheritdoc />
    public partial class ThemDonViVaMoTa : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RecipeIngredients_IngredientId",
                table: "RecipeIngredients");

            migrationBuilder.AddColumn<string>(
                name: "EasySize",
                table: "Techniques",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EasySize",
                table: "RecipeStepTechniques",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImageAsset",
                table: "RecipeStepTechniques",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MeasureId",
                table: "RecipeIngredients",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FlameSign",
                table: "HeatLevels",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "UseFor",
                table: "HeatLevels",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "Measures",
                columns: table => new
                {
                    MeasureId = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Step = table.Column<decimal>(type: "decimal(4,2)", precision: 4, scale: 2, nullable: false),
                    MaxCount = table.Column<int>(type: "int", nullable: false),
                    ImageAsset = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Measures", x => x.MeasureId);
                });

            migrationBuilder.CreateTable(
                name: "IngredientMeasures",
                columns: table => new
                {
                    IngredientId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    MeasureId = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    BaseQuantity = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IngredientMeasures", x => new { x.IngredientId, x.MeasureId });
                    table.ForeignKey(
                        name: "FK_IngredientMeasures_Ingredients_IngredientId",
                        column: x => x.IngredientId,
                        principalTable: "Ingredients",
                        principalColumn: "IngredientId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_IngredientMeasures_Measures_MeasureId",
                        column: x => x.MeasureId,
                        principalTable: "Measures",
                        principalColumn: "MeasureId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RecipeIngredients_IngredientId_MeasureId",
                table: "RecipeIngredients",
                columns: new[] { "IngredientId", "MeasureId" });

            migrationBuilder.CreateIndex(
                name: "IX_IngredientMeasures_MeasureId",
                table: "IngredientMeasures",
                column: "MeasureId");

            migrationBuilder.AddForeignKey(
                name: "FK_RecipeIngredients_IngredientMeasures_IngredientId_MeasureId",
                table: "RecipeIngredients",
                columns: new[] { "IngredientId", "MeasureId" },
                principalTable: "IngredientMeasures",
                principalColumns: new[] { "IngredientId", "MeasureId" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RecipeIngredients_IngredientMeasures_IngredientId_MeasureId",
                table: "RecipeIngredients");

            migrationBuilder.DropTable(
                name: "IngredientMeasures");

            migrationBuilder.DropTable(
                name: "Measures");

            migrationBuilder.DropIndex(
                name: "IX_RecipeIngredients_IngredientId_MeasureId",
                table: "RecipeIngredients");

            migrationBuilder.DropColumn(
                name: "EasySize",
                table: "Techniques");

            migrationBuilder.DropColumn(
                name: "EasySize",
                table: "RecipeStepTechniques");

            migrationBuilder.DropColumn(
                name: "ImageAsset",
                table: "RecipeStepTechniques");

            migrationBuilder.DropColumn(
                name: "MeasureId",
                table: "RecipeIngredients");

            migrationBuilder.DropColumn(
                name: "FlameSign",
                table: "HeatLevels");

            migrationBuilder.DropColumn(
                name: "UseFor",
                table: "HeatLevels");

            migrationBuilder.CreateIndex(
                name: "IX_RecipeIngredients_IngredientId",
                table: "RecipeIngredients",
                column: "IngredientId");
        }
    }
}
