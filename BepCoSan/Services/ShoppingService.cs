using BepCoSan.Data;
using BepCoSan.Dtos;
using BepCoSan.Models;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Services;

public sealed class ShoppingService(AppDbContext db, TimeProvider clock) : IShoppingService
{
    public Task<List<ShoppingItemResponse>> GetAsync(Guid userId, CancellationToken cancellationToken) =>
        db.ShoppingItems.AsNoTracking().Where(s => s.UserId == userId).OrderBy(s => s.Ingredient.Name)
            .Select(s => new ShoppingItemResponse(s.IngredientId, s.Ingredient.Name, s.Ingredient.Unit, s.Quantity))
            .ToListAsync(cancellationToken);

    public async Task<(ShoppingItemResponse Item, bool Created)> UpsertAsync(Guid userId, ShoppingItemRequest request, CancellationToken cancellationToken)
    {
        QuantityRules.RequirePositive(request.Quantity);
        var ingredientId = request.IngredientId.Trim();
        await using var transaction = await InventoryTransaction.BeginAsync(db, userId, cancellationToken);
        var ingredient = await db.Ingredients.AsNoTracking().SingleOrDefaultAsync(i => i.IngredientId == ingredientId, cancellationToken)
            ?? throw new InventoryException(404, "ingredient_not_found", "Nguyên liệu không có trong danh mục.");
        var item = await db.ShoppingItems.SingleOrDefaultAsync(s => s.UserId == userId && s.IngredientId == ingredient.IngredientId, cancellationToken);
        var created = item is null;
        if (item is null)
        {
            item = new ShoppingItem { UserId = userId, IngredientId = ingredient.IngredientId };
            db.ShoppingItems.Add(item);
        }
        item.Quantity = request.Quantity;
        item.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (new(item.IngredientId, ingredient.Name, ingredient.Unit, item.Quantity), created);
    }

    private async Task<ShoppingItem> FindAsync(Guid userId, string ingredientId, CancellationToken cancellationToken) =>
        await db.ShoppingItems.SingleOrDefaultAsync(s => s.UserId == userId && s.IngredientId == ingredientId.Trim(), cancellationToken)
        ?? throw new InventoryException(404, "shopping_item_not_found", "Mục đi chợ không tồn tại hoặc đã được xác nhận mua.");

    public async Task UpdateAsync(Guid userId, string ingredientId, decimal quantity, CancellationToken cancellationToken)
    {
        QuantityRules.RequirePositive(quantity);
        await using var transaction = await InventoryTransaction.BeginAsync(db, userId, cancellationToken);
        var item = await FindAsync(userId, ingredientId, cancellationToken);
        item.Quantity = quantity;
        item.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid userId, string ingredientId, CancellationToken cancellationToken)
    {
        await using var transaction = await InventoryTransaction.BeginAsync(db, userId, cancellationToken);
        db.ShoppingItems.Remove(await FindAsync(userId, ingredientId, cancellationToken));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<BoughtShoppingItemResponse> BoughtAsync(Guid userId, string ingredientId, BoughtRequest request, CancellationToken cancellationToken)
    {
        var quantity = request.Quantity;
        QuantityRules.RequirePositive(quantity);
        await using var transaction = await InventoryTransaction.BeginAsync(db, userId, cancellationToken);
        var shopping = await FindAsync(userId, ingredientId, cancellationToken);
        var fridge = await db.FridgeItems.SingleOrDefaultAsync(f => f.UserId == userId && f.IngredientId == shopping.IngredientId, cancellationToken);
        if (fridge is null)
        {
            fridge = new FridgeItem { UserId = userId, IngredientId = shopping.IngredientId };
            db.FridgeItems.Add(fridge);
        }
        // Đồ cũ đã hết hạn thì bỏ, không cộng chung với đồ mới mua
        var discarded = FridgeStock.IsExpired(fridge.NearestExpiryDate, FridgeStock.Today(clock)) ? fridge.Quantity : 0;
        fridge.Quantity -= discarded;
        if (fridge.Quantity == 0) fridge.NearestExpiryDate = request.ExpiryDate;
        else if (request.ExpiryDate is not null && !(fridge.NearestExpiryDate < request.ExpiryDate)) fridge.NearestExpiryDate = request.ExpiryDate;
        if (fridge.Quantity + quantity > QuantityRules.Maximum)
            throw new InventoryException(409, "quantity_limit", "Tổng tồn vượt giới hạn số lượng.");
        fridge.Quantity += quantity;
        fridge.UpdatedAt = DateTimeOffset.UtcNow;
        // Mua chưa đủ thì giữ lại phần còn thiếu
        var remaining = request.KeepRemaining ? Math.Max(0, shopping.Quantity - quantity) : 0;
        if (remaining > 0)
        {
            shopping.Quantity = remaining;
            shopping.UpdatedAt = DateTimeOffset.UtcNow;
        }
        else db.ShoppingItems.Remove(shopping);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(fridge.IngredientId, quantity, fridge.Quantity, remaining == 0, remaining, discarded);
    }
}
