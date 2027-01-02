using BepCoSan.Data;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Services;

// Usable: số dùng được. Expired: số đã hết hạn, không tính là có
public sealed record StockItem(string IngredientId, string Name, decimal Usable, decimal Expired, DateOnly? ExpiryDate);

public static class FridgeStock
{
    // Ngày hôm nay theo giờ Việt Nam
    public static DateOnly Today(TimeProvider clock) =>
        DateOnly.FromDateTime(clock.GetUtcNow().ToOffset(TimeSpan.FromHours(7)).DateTime);

    public static bool IsExpired(DateOnly? expiry, DateOnly today) => expiry < today;

    // Đọc tủ của một tài khoản. Trả: mã nguyên liệu -> số dùng được và số hết hạn
    public static async Task<Dictionary<string, StockItem>> LoadAsync(AppDbContext db, Guid userId, DateOnly today, CancellationToken cancellationToken)
    {
        var rows = await db.FridgeItems.AsNoTracking().Where(f => f.UserId == userId)
            .Select(f => new { f.IngredientId, f.Ingredient.Name, f.Quantity, f.NearestExpiryDate }).ToListAsync(cancellationToken);
        return rows.ToDictionary(r => r.IngredientId, r => IsExpired(r.NearestExpiryDate, today)
            ? new StockItem(r.IngredientId, r.Name, 0, r.Quantity, r.NearestExpiryDate)
            : new StockItem(r.IngredientId, r.Name, r.Quantity, 0, r.NearestExpiryDate), StringComparer.OrdinalIgnoreCase);
    }

    public static decimal Usable(this Dictionary<string, StockItem> stock, string ingredientId) =>
        stock.TryGetValue(ingredientId, out var item) ? item.Usable : 0;

    public static decimal Expired(this Dictionary<string, StockItem> stock, string ingredientId) =>
        stock.TryGetValue(ingredientId, out var item) ? item.Expired : 0;
}
