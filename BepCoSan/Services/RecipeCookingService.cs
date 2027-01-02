using BepCoSan.Data;
using BepCoSan.Dtos;
using BepCoSan.Models;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Services;

public sealed class RecipeCookingService(AppDbContext db, IRecipeStockService stock) : IRecipeCookingService
{
    public async Task<CookingResult> CookAsync(Guid userId, string recipeId, Guid requestId, List<string>? skip, CancellationToken cancellationToken)
    {
        recipeId = recipeId.Trim();
        if (requestId == Guid.Empty)
            throw new InventoryException(400, "invalid_request_id", "requestId phải là Guid khác rỗng.");

        await using var transaction = await InventoryTransaction.BeginAsync(db, userId, cancellationToken);
        var previous = await db.CookingConfirmations.AsNoTracking()
            .SingleOrDefaultAsync(c => c.UserId == userId && c.RequestId == requestId, cancellationToken);
        if (previous is not null)
        {
            if (!string.Equals(previous.RecipeId, recipeId, StringComparison.OrdinalIgnoreCase))
                throw new InventoryException(409, "request_id_conflict", "requestId đã được dùng cho một công thức khác.");
            await transaction.CommitAsync(cancellationToken);
            return new(new(previous.RequestId, previous.RecipeId, previous.CookedAt, true, []), null);
        }

        // Recompute inside the inventory write transaction; never trust a prior client check.
        var check = await stock.CheckAsync(userId, recipeId, cancellationToken, skip)
            ?? throw new InventoryException(404, "recipe_not_found", "Công thức không tồn tại.");
        // Thiếu đồ phụ thì coi như không dùng, giống canCook của phần gợi ý. Thiếu thành phần chính thì báo lỗi
        var used = check.Ingredients.Where(i => i.IsEnough).ToList();
        if (!check.CanCook || used.Count == 0)
            return new(null, check);

        var ids = used.Select(i => i.IngredientId).ToList();
        var items = await db.FridgeItems.Where(f => f.UserId == userId && ids.Contains(f.IngredientId))
            .ToDictionaryAsync(f => f.IngredientId, StringComparer.OrdinalIgnoreCase, cancellationToken);
        var now = DateTimeOffset.UtcNow;
        foreach (var required in used)
        {
            var item = items[required.IngredientId];
            item.Quantity -= required.RequiredQuantity;
            item.UpdatedAt = now;
        }

        var confirmation = new CookingConfirmation
        {
            UserId = userId, RequestId = requestId, RecipeId = check.RecipeId, CookedAt = now
        };
        db.CookingConfirmations.Add(confirmation);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(new(requestId, check.RecipeId, now, false, check.Ingredients.Except(used).Select(i => i.Name).ToList()), null);
    }
}
