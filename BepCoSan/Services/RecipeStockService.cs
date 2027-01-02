using BepCoSan.Data;
using BepCoSan.Dtos;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Services;

public sealed class RecipeStockService(AppDbContext db, TimeProvider clock) : IRecipeStockService
{
    // Nhận: món, các nguyên liệu không dùng (skip). Trả: từng nguyên liệu cần, có, thiếu bao nhiêu.
    public async Task<RecipeCheckResponse?> CheckAsync(Guid userId, string recipeId, CancellationToken cancellationToken, List<string>? skip = null)
    {
        recipeId = recipeId.Trim();
        var recipe = await db.Recipes.VisibleTo(userId).Where(r => r.RecipeId == recipeId)
            .Select(r => new { r.RecipeId, r.Name }).SingleOrDefaultAsync(cancellationToken);
        if (recipe is null) return null;
        var canonicalId = recipe.RecipeId;

        var required = await db.RecipeIngredients.AsNoTracking().Where(r => r.RecipeId == canonicalId)
            .OrderBy(r => r.IngredientId)
            .Select(r => new { r.IngredientId, r.Ingredient.Name, r.Ingredient.Unit, r.Quantity, r.IsOptional })
            .ToListAsync(cancellationToken);
        if (required.Count == 0)
            return new(canonicalId, false, false, [], "recipe_ingredients_missing", "Công thức chưa có dữ liệu nguyên liệu.");

        if (skip is { Count: > 0 })
        {
            if (required.FirstOrDefault(r => !r.IsOptional && skip.Contains(r.IngredientId, StringComparer.OrdinalIgnoreCase)) is { } main)
                throw MealService.MainRequired(main.Name, recipe.Name);
            required.RemoveAll(r => skip.Contains(r.IngredientId, StringComparer.OrdinalIgnoreCase));
            if (required.Count == 0)
                throw new InventoryException(409, "all_ingredients_skipped", "Không thể bỏ hết nguyên liệu của món.");
        }

        var stock = await FridgeStock.LoadAsync(db, userId, FridgeStock.Today(clock), cancellationToken);
        var items = required.Select(r =>
        {
            var quantity = stock.Usable(r.IngredientId);
            return new IngredientCheckResponse(r.IngredientId, r.Name, r.Unit, r.Quantity, quantity,
                Math.Max(0, r.Quantity - quantity), r.Quantity > 0 && quantity >= r.Quantity,
                r.IsOptional, stock.Expired(r.IngredientId));
        }).ToList();
        if (required.Any(r => r.Quantity <= 0))
            return new(canonicalId, true, false, items, "recipe_ingredients_invalid", "Định lượng công thức không hợp lệ.");
        return new(canonicalId, true, items.All(i => i.IsEnough), items);
    }
}
