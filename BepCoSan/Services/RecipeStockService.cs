using BepCoSan.Data;
using BepCoSan.Dtos;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Services;

public sealed class RecipeStockService(AppDbContext db) : IRecipeStockService
{
    public async Task<RecipeCheckResponse?> CheckAsync(Guid userId, string recipeId, CancellationToken cancellationToken)
    {
        recipeId = recipeId.Trim();
        var canonicalId = await db.Recipes.Where(r => r.RecipeId == recipeId)
            .Select(r => r.RecipeId).SingleOrDefaultAsync(cancellationToken);
        if (canonicalId is null) return null;

        var required = await db.RecipeIngredients.AsNoTracking().Where(r => r.RecipeId == canonicalId)
            .OrderBy(r => r.IngredientId)
            .Select(r => new { r.IngredientId, r.Ingredient.Name, r.Ingredient.Unit, r.Quantity })
            .ToListAsync(cancellationToken);
        if (required.Count == 0)
            return new(canonicalId, false, false, [], "recipe_ingredients_missing", "Công thức chưa có dữ liệu nguyên liệu.");

        var ids = required.Select(r => r.IngredientId).ToList();
        var available = await db.FridgeItems.AsNoTracking()
            .Where(f => f.UserId == userId && ids.Contains(f.IngredientId))
            .ToDictionaryAsync(f => f.IngredientId, f => f.Quantity, StringComparer.OrdinalIgnoreCase, cancellationToken);
        var items = required.Select(r =>
        {
            var quantity = available.GetValueOrDefault(r.IngredientId);
            return new IngredientCheckResponse(r.IngredientId, r.Name, r.Unit, r.Quantity, quantity,
                Math.Max(0, r.Quantity - quantity), r.Quantity > 0 && quantity >= r.Quantity);
        }).ToList();
        if (required.Any(r => r.Quantity <= 0))
            return new(canonicalId, true, false, items, "recipe_ingredients_invalid", "Định lượng công thức không hợp lệ.");
        return new(canonicalId, true, items.All(i => i.IsEnough), items);
    }
}
