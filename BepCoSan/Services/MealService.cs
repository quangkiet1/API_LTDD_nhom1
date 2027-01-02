using BepCoSan.Data;
using BepCoSan.Dtos;
using BepCoSan.Models;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Services;

public sealed class MealService(AppDbContext db) : IMealService
{
    // Nhận: các món và số người. Trả: nguyên liệu từng món, đã nhân theo số người.
    public async Task<List<MealNeed>> GetNeedsAsync(List<MealRecipeRequest> recipes, CancellationToken cancellationToken)
    {
        var servings = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in recipes)
            if (!servings.TryAdd(item.RecipeId.Trim(), item.Servings))
                throw new InventoryException(400, "duplicate_recipe", "Mỗi món chỉ chọn một lần, muốn nấu nhiều hơn thì tăng số người.");

        var ids = servings.Keys.ToList();
        var found = await db.Recipes.AsNoTracking().Where(r => ids.Contains(r.RecipeId))
            .ToDictionaryAsync(r => r.RecipeId, StringComparer.OrdinalIgnoreCase, cancellationToken);
        if (found.Count != ids.Count)
            throw new InventoryException(404, "recipe_not_found", "Có món không tồn tại.");

        var rows = await db.RecipeIngredients.AsNoTracking().Where(i => ids.Contains(i.RecipeId))
            .OrderBy(i => i.Ingredient.Name)
            .Select(i => new { i.RecipeId, i.IngredientId, i.Ingredient.Name, i.Ingredient.Unit, i.Quantity, i.IsOptional })
            .ToListAsync(cancellationToken);
        foreach (var recipe in found.Values)
        {
            var own = rows.Where(r => Same(r.RecipeId, recipe.RecipeId)).ToList();
            if (own.Count == 0)
                throw new InventoryException(409, "recipe_ingredients_missing", $"Món {recipe.Name} chưa có dữ liệu nguyên liệu.");
            if (own.Any(r => r.Quantity <= 0))
                throw new InventoryException(409, "recipe_ingredients_invalid", $"Định lượng của món {recipe.Name} không hợp lệ.");
        }

        return rows.Select(r => new MealNeed(r.RecipeId, found[r.RecipeId].Name, r.IngredientId, r.Name, r.Unit,
            Scale(r.Quantity, (decimal)servings[r.RecipeId] / found[r.RecipeId].Servings), r.IsOptional)).ToList();
    }

    // So tủ cho cả mâm: cộng nhu cầu các món rồi mới so với tủ.
    // Nhận: tài khoản, các món. Trả: đủ hay thiếu, thiếu bao nhiêu, thay được bằng gì.
    public async Task<MealCheckResponse> CheckAsync(Guid userId, MealRequest request, CancellationToken cancellationToken)
    {
        var needs = await GetNeedsAsync(request.Recipes, cancellationToken);
        var fridge = await db.FridgeItems.AsNoTracking().Where(f => f.UserId == userId)
            .ToDictionaryAsync(f => f.IngredientId, f => f.Quantity, StringComparer.OrdinalIgnoreCase, cancellationToken);
        var ids = needs.Select(n => n.IngredientId).Distinct().ToList();
        var substitutes = await db.IngredientSubstitutes.AsNoTracking().Where(s => ids.Contains(s.IngredientId))
            .Select(s => new { s.IngredientId, s.SubstituteId, s.Substitute.Name, s.Substitute.Unit, s.Ratio, s.Note })
            .ToListAsync(cancellationToken);

        var items = needs.GroupBy(n => n.IngredientId, StringComparer.OrdinalIgnoreCase).Select(group =>
        {
            var required = group.Sum(n => n.Quantity);
            var available = fridge.GetValueOrDefault(group.Key);
            return new MealIngredientDto(group.Key, group.First().Name, group.First().Unit, required, available,
                Math.Max(0, required - available), available >= required,
                group.All(n => n.IsOptional),
                group.Select(n => n.RecipeName).ToList(),
                substitutes.Where(s => Same(s.IngredientId, group.Key)).Select(s =>
                {
                    var need = Scale(required, s.Ratio);
                    var have = fridge.GetValueOrDefault(s.SubstituteId);
                    return new SubstituteDto(s.SubstituteId, s.Name, s.Unit, need, have, have >= need, s.Note);
                }).ToList());
        }).ToList();

        var mustHave = items.Where(i => !i.IsOptional).ToList();
        var percent = mustHave.Count == 0 ? 100
            : (int)Math.Floor(Math.Min(1, mustHave.Min(i => i.AvailableQuantity / i.RequiredQuantity)) * 100);
        return new(items.All(i => i.IsEnough), mustHave.All(i => i.IsEnough), percent, items);
    }

    // Thêm phần thiếu của cả mâm vào danh sách đi chợ. Trả các mục vừa thêm.
    public async Task<List<ShoppingItemResponse>> AddMissingToShoppingAsync(Guid userId, MealRequest request, CancellationToken cancellationToken)
    {
        await using var transaction = await InventoryTransaction.BeginAsync(db, userId, cancellationToken);
        var check = await CheckAsync(userId, request, cancellationToken);
        var missing = check.Ingredients.Where(i => i.MissingQuantity > 0).ToList();
        var ids = missing.Select(i => i.IngredientId).ToList();
        var existing = await db.ShoppingItems.Where(s => s.UserId == userId && ids.Contains(s.IngredientId))
            .ToDictionaryAsync(s => s.IngredientId, StringComparer.OrdinalIgnoreCase, cancellationToken);
        var result = new List<ShoppingItemResponse>();
        foreach (var need in missing)
        {
            if (!existing.TryGetValue(need.IngredientId, out var item))
            {
                item = new ShoppingItem { UserId = userId, IngredientId = need.IngredientId };
                db.ShoppingItems.Add(item);
            }
            // Giữ số lớn hơn để bấm hai lần không bị cộng đôi
            item.Quantity = Math.Max(item.Quantity, need.MissingQuantity);
            item.UpdatedAt = DateTimeOffset.UtcNow;
            result.Add(new(need.IngredientId, need.Name, need.Unit, item.Quantity));
        }
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    // Nhân định lượng theo tỉ lệ, làm tròn 2 số lẻ
    public static decimal Scale(decimal quantity, decimal ratio) =>
        Math.Max(0.01m, Math.Round(quantity * ratio, 2, MidpointRounding.AwayFromZero));

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
