using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace BepCoSan.Migrations
{
    /// <inheritdoc />
    public partial class ThemNauNhieuMon : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ActiveFast",
                table: "RecipeSteps",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ActiveSlow",
                table: "RecipeSteps",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "CanOverlapPrevious",
                table: "RecipeSteps",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "DoneSign",
                table: "RecipeSteps",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "HeatLevel",
                table: "RecipeSteps",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "HoldMinutes",
                table: "RecipeSteps",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ScalesWithServings",
                table: "RecipeSteps",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "WaitMinutes",
                table: "RecipeSteps",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DeletedAt",
                table: "Recipes",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "OwnerId",
                table: "Recipes",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsOptional",
                table: "RecipeIngredients",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "CookingModeSettings",
                columns: table => new
                {
                    Mode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    PercentPerServing = table.Column<int>(type: "int", nullable: false),
                    MinPercent = table.Column<int>(type: "int", nullable: false),
                    PrepFirst = table.Column<bool>(type: "bit", nullable: false),
                    RestMinutes = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CookingModeSettings", x => x.Mode);
                });

            migrationBuilder.CreateTable(
                name: "CookingSessions",
                columns: table => new
                {
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Together = table.Column<bool>(type: "bit", nullable: false),
                    Mode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Burners = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TotalMinutes = table.Column<int>(type: "int", nullable: false),
                    DelayMinutes = table.Column<int>(type: "int", nullable: false),
                    BusyUntil = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    FinishedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CookingSessions", x => x.SessionId);
                    table.ForeignKey(
                        name: "FK_CookingSessions_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FavoriteRecipes",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecipeId = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FavoriteRecipes", x => new { x.UserId, x.RecipeId });
                    table.ForeignKey(
                        name: "FK_FavoriteRecipes_Recipes_RecipeId",
                        column: x => x.RecipeId,
                        principalTable: "Recipes",
                        principalColumn: "RecipeId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FavoriteRecipes_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "HeatLevels",
                columns: table => new
                {
                    Level = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    WaterSign = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ImageAsset = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HeatLevels", x => x.Level);
                });

            migrationBuilder.CreateTable(
                name: "IngredientSubstitutes",
                columns: table => new
                {
                    IngredientId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    SubstituteId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Ratio = table.Column<decimal>(type: "decimal(10,4)", precision: 10, scale: 4, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IngredientSubstitutes", x => new { x.IngredientId, x.SubstituteId });
                    table.ForeignKey(
                        name: "FK_IngredientSubstitutes_Ingredients_IngredientId",
                        column: x => x.IngredientId,
                        principalTable: "Ingredients",
                        principalColumn: "IngredientId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_IngredientSubstitutes_Ingredients_SubstituteId",
                        column: x => x.SubstituteId,
                        principalTable: "Ingredients",
                        principalColumn: "IngredientId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RecipeStepIngredients",
                columns: table => new
                {
                    RecipeId = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    StepOrder = table.Column<int>(type: "int", nullable: false),
                    IngredientId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Percent = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecipeStepIngredients", x => new { x.RecipeId, x.StepOrder, x.IngredientId });
                    table.ForeignKey(
                        name: "FK_RecipeStepIngredients_RecipeIngredients_RecipeId_IngredientId",
                        columns: x => new { x.RecipeId, x.IngredientId },
                        principalTable: "RecipeIngredients",
                        principalColumns: new[] { "RecipeId", "IngredientId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RecipeStepIngredients_RecipeSteps_RecipeId_StepOrder",
                        columns: x => new { x.RecipeId, x.StepOrder },
                        principalTable: "RecipeSteps",
                        principalColumns: new[] { "RecipeId", "StepOrder" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RefreshTokens",
                columns: table => new
                {
                    TokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RefreshTokens", x => x.TokenHash);
                    table.ForeignKey(
                        name: "FK_RefreshTokens_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Techniques",
                columns: table => new
                {
                    TechniqueId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Group = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Size = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ImageAsset = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Techniques", x => x.TechniqueId);
                });

            migrationBuilder.CreateTable(
                name: "CookingSessionIngredients",
                columns: table => new
                {
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecipeId = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    IngredientId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    UsedIngredientId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    IsSkipped = table.Column<bool>(type: "bit", nullable: false),
                    IsPrepared = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CookingSessionIngredients", x => new { x.SessionId, x.RecipeId, x.IngredientId });
                    table.ForeignKey(
                        name: "FK_CookingSessionIngredients_CookingSessions_SessionId",
                        column: x => x.SessionId,
                        principalTable: "CookingSessions",
                        principalColumn: "SessionId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CookingSessionIngredients_Ingredients_IngredientId",
                        column: x => x.IngredientId,
                        principalTable: "Ingredients",
                        principalColumn: "IngredientId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CookingSessionIngredients_Ingredients_UsedIngredientId",
                        column: x => x.UsedIngredientId,
                        principalTable: "Ingredients",
                        principalColumn: "IngredientId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CookingSessionRecipes",
                columns: table => new
                {
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecipeId = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Servings = table.Column<int>(type: "int", nullable: false),
                    FinishedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CookingSessionRecipes", x => new { x.SessionId, x.RecipeId });
                    table.ForeignKey(
                        name: "FK_CookingSessionRecipes_CookingSessions_SessionId",
                        column: x => x.SessionId,
                        principalTable: "CookingSessions",
                        principalColumn: "SessionId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CookingSessionRecipes_Recipes_RecipeId",
                        column: x => x.RecipeId,
                        principalTable: "Recipes",
                        principalColumn: "RecipeId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CookingTasks",
                columns: table => new
                {
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TaskOrder = table.Column<int>(type: "int", nullable: false),
                    RecipeId = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    StepOrder = table.Column<int>(type: "int", nullable: false),
                    StartMinute = table.Column<int>(type: "int", nullable: false),
                    ActiveMinutes = table.Column<int>(type: "int", nullable: false),
                    WaitMinutes = table.Column<int>(type: "int", nullable: false),
                    Burner = table.Column<int>(type: "int", nullable: true),
                    DoneAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CookingTasks", x => new { x.SessionId, x.TaskOrder });
                    table.ForeignKey(
                        name: "FK_CookingTasks_CookingSessions_SessionId",
                        column: x => x.SessionId,
                        principalTable: "CookingSessions",
                        principalColumn: "SessionId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CookingTasks_RecipeSteps_RecipeId_StepOrder",
                        columns: x => new { x.RecipeId, x.StepOrder },
                        principalTable: "RecipeSteps",
                        principalColumns: new[] { "RecipeId", "StepOrder" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RecipeStepTechniques",
                columns: table => new
                {
                    RecipeId = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    StepOrder = table.Column<int>(type: "int", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    TechniqueId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    IngredientId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    Size = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecipeStepTechniques", x => new { x.RecipeId, x.StepOrder, x.SortOrder });
                    table.ForeignKey(
                        name: "FK_RecipeStepTechniques_Ingredients_IngredientId",
                        column: x => x.IngredientId,
                        principalTable: "Ingredients",
                        principalColumn: "IngredientId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RecipeStepTechniques_RecipeSteps_RecipeId_StepOrder",
                        columns: x => new { x.RecipeId, x.StepOrder },
                        principalTable: "RecipeSteps",
                        principalColumns: new[] { "RecipeId", "StepOrder" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RecipeStepTechniques_Techniques_TechniqueId",
                        column: x => x.TechniqueId,
                        principalTable: "Techniques",
                        principalColumn: "TechniqueId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "CookingModeSettings",
                columns: new[] { "Mode", "MinPercent", "Name", "PercentPerServing", "PrepFirst", "RestMinutes" },
                values: new object[,]
                {
                    { "fast", 50, "Nấu nhanh", 10, false, 0 },
                    { "slow", 50, "Nấu chậm", 15, true, 1 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_RecipeSteps_HeatLevel",
                table: "RecipeSteps",
                column: "HeatLevel");

            migrationBuilder.CreateIndex(
                name: "IX_Recipes_OwnerId",
                table: "Recipes",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_CookingSessionIngredients_IngredientId",
                table: "CookingSessionIngredients",
                column: "IngredientId");

            migrationBuilder.CreateIndex(
                name: "IX_CookingSessionIngredients_UsedIngredientId",
                table: "CookingSessionIngredients",
                column: "UsedIngredientId");

            migrationBuilder.CreateIndex(
                name: "IX_CookingSessionRecipes_RecipeId",
                table: "CookingSessionRecipes",
                column: "RecipeId");

            migrationBuilder.CreateIndex(
                name: "IX_CookingSessions_UserId_Status",
                table: "CookingSessions",
                columns: new[] { "UserId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_CookingTasks_RecipeId_StepOrder",
                table: "CookingTasks",
                columns: new[] { "RecipeId", "StepOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_FavoriteRecipes_RecipeId",
                table: "FavoriteRecipes",
                column: "RecipeId");

            migrationBuilder.CreateIndex(
                name: "IX_IngredientSubstitutes_SubstituteId",
                table: "IngredientSubstitutes",
                column: "SubstituteId");

            migrationBuilder.CreateIndex(
                name: "IX_RecipeStepIngredients_RecipeId_IngredientId",
                table: "RecipeStepIngredients",
                columns: new[] { "RecipeId", "IngredientId" });

            migrationBuilder.CreateIndex(
                name: "IX_RecipeStepTechniques_IngredientId",
                table: "RecipeStepTechniques",
                column: "IngredientId");

            migrationBuilder.CreateIndex(
                name: "IX_RecipeStepTechniques_TechniqueId",
                table: "RecipeStepTechniques",
                column: "TechniqueId");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_UserId",
                table: "RefreshTokens",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Recipes_Users_OwnerId",
                table: "Recipes",
                column: "OwnerId",
                principalTable: "Users",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RecipeSteps_HeatLevels_HeatLevel",
                table: "RecipeSteps",
                column: "HeatLevel",
                principalTable: "HeatLevels",
                principalColumn: "Level",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Recipes_Users_OwnerId",
                table: "Recipes");

            migrationBuilder.DropForeignKey(
                name: "FK_RecipeSteps_HeatLevels_HeatLevel",
                table: "RecipeSteps");

            migrationBuilder.DropTable(
                name: "CookingModeSettings");

            migrationBuilder.DropTable(
                name: "CookingSessionIngredients");

            migrationBuilder.DropTable(
                name: "CookingSessionRecipes");

            migrationBuilder.DropTable(
                name: "CookingTasks");

            migrationBuilder.DropTable(
                name: "FavoriteRecipes");

            migrationBuilder.DropTable(
                name: "HeatLevels");

            migrationBuilder.DropTable(
                name: "IngredientSubstitutes");

            migrationBuilder.DropTable(
                name: "RecipeStepIngredients");

            migrationBuilder.DropTable(
                name: "RecipeStepTechniques");

            migrationBuilder.DropTable(
                name: "RefreshTokens");

            migrationBuilder.DropTable(
                name: "CookingSessions");

            migrationBuilder.DropTable(
                name: "Techniques");

            migrationBuilder.DropIndex(
                name: "IX_RecipeSteps_HeatLevel",
                table: "RecipeSteps");

            migrationBuilder.DropIndex(
                name: "IX_Recipes_OwnerId",
                table: "Recipes");

            migrationBuilder.DropColumn(
                name: "ActiveFast",
                table: "RecipeSteps");

            migrationBuilder.DropColumn(
                name: "ActiveSlow",
                table: "RecipeSteps");

            migrationBuilder.DropColumn(
                name: "CanOverlapPrevious",
                table: "RecipeSteps");

            migrationBuilder.DropColumn(
                name: "DoneSign",
                table: "RecipeSteps");

            migrationBuilder.DropColumn(
                name: "HeatLevel",
                table: "RecipeSteps");

            migrationBuilder.DropColumn(
                name: "HoldMinutes",
                table: "RecipeSteps");

            migrationBuilder.DropColumn(
                name: "ScalesWithServings",
                table: "RecipeSteps");

            migrationBuilder.DropColumn(
                name: "WaitMinutes",
                table: "RecipeSteps");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "Recipes");

            migrationBuilder.DropColumn(
                name: "OwnerId",
                table: "Recipes");

            migrationBuilder.DropColumn(
                name: "IsOptional",
                table: "RecipeIngredients");
        }
    }
}
