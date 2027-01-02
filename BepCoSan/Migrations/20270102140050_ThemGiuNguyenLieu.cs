using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BepCoSan.Migrations
{
    /// <inheritdoc />
    public partial class ThemGiuNguyenLieu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "HeldExpiryDate",
                table: "CookingSessionIngredients",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "HeldQuantity",
                table: "CookingSessionIngredients",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            // Buổi đang nấu theo cách cũ chưa lấy đồ khỏi tủ, nên hủy để không nấu xong mà tủ không bị trừ
            migrationBuilder.Sql("UPDATE CookingSessions SET Status = N'cancelled', FinishedAt = SYSDATETIMEOFFSET() WHERE Status = N'cooking'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HeldExpiryDate",
                table: "CookingSessionIngredients");

            migrationBuilder.DropColumn(
                name: "HeldQuantity",
                table: "CookingSessionIngredients");
        }
    }
}
