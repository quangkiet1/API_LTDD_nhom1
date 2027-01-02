using BepCoSan.Data;
using BepCoSan.Models;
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

    // Cộng thêm đồ vào một dòng trong tủ. Đồ cũ đã hết hạn thì bỏ, còn lại giữ hạn gần nhất.
    // Trả: số lượng đồ cũ đã bỏ.
    public static decimal Add(FridgeItem item, decimal quantity, DateOnly? expiry, DateOnly today)
    {
        var discarded = IsExpired(item.NearestExpiryDate, today) ? item.Quantity : 0;
        item.Quantity -= discarded;
        if (item.Quantity == 0) item.NearestExpiryDate = expiry;
        else if (expiry is not null && !(item.NearestExpiryDate < expiry)) item.NearestExpiryDate = expiry;
        if (item.Quantity + quantity > QuantityRules.Maximum)
            throw new InventoryException(409, "quantity_limit", "Tổng tồn vượt giới hạn số lượng.");
        item.Quantity += quantity;
        item.UpdatedAt = DateTimeOffset.UtcNow;
        return discarded;
    }

    public static decimal Usable(this Dictionary<string, StockItem> stock, string ingredientId) =>
        stock.TryGetValue(ingredientId, out var item) ? item.Usable : 0;

    public static decimal Expired(this Dictionary<string, StockItem> stock, string ingredientId) =>
        stock.TryGetValue(ingredientId, out var item) ? item.Expired : 0;
}
