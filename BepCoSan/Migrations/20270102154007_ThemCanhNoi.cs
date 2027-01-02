using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BepCoSan.Migrations
{
    /// <inheritdoc />
    public partial class ThemCanhNoi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "RemindEvery",
                table: "RecipeSteps",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RemindText",
                table: "RecipeSteps",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "HeatOffAt",
                table: "CookingTasks",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ReadyAt",
                table: "CookingTasks",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "StartedAt",
                table: "CookingTasks",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "WaitFrom",
                table: "CookingTasks",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BusyDelay",
                table: "CookingSessions",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RemindEvery",
                table: "RecipeSteps");

            migrationBuilder.DropColumn(
                name: "RemindText",
                table: "RecipeSteps");

            migrationBuilder.DropColumn(
                name: "HeatOffAt",
                table: "CookingTasks");

            migrationBuilder.DropColumn(
                name: "ReadyAt",
                table: "CookingTasks");

            migrationBuilder.DropColumn(
                name: "StartedAt",
                table: "CookingTasks");

            migrationBuilder.DropColumn(
                name: "WaitFrom",
                table: "CookingTasks");

            migrationBuilder.DropColumn(
                name: "BusyDelay",
                table: "CookingSessions");
        }
    }
}
