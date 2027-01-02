using BepCoSan.Data;
using BepCoSan.Dtos;
using BepCoSan.Models;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Services;

public sealed class MealService(AppDbContext db, TimeProvider clock) : IMealService
{
    // Nhận: các món, số người, nguyên liệu muốn bỏ. Trả: nguyên liệu từng món, đã nhân theo số người.
    public async Task<List<MealNeed>> GetNeedsAsync(Guid userId, List<MealRecipeRequest> recipes, CancellationToken cancellationToken)
    {
        if (recipes.Any(r => r is null))
            throw new InventoryException(400, "invalid_recipe", "Danh sách món có phần tử rỗng.");
        var servings = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in recipes)
            if (!servings.TryAdd(item.RecipeId.Trim(), item.Servings))
                throw new InventoryException(400, "duplicate_recipe", "Mỗi món chỉ chọn một lần, muốn nấu nhiều hơn thì tăng số người.");

        var ids = servings.Keys.ToList();
        var found = await db.Recipes.AsNoTracking().VisibleTo(userId).Where(r => ids.Contains(r.RecipeId))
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

            var skip = Skipped(recipe.RecipeId);
            if (skip.Any(id => !own.Any(r => Same(r.IngredientId, id))))
                throw new InventoryException(400, "skip_ingredient_invalid", $"Món {recipe.Name} không có nguyên liệu bạn muốn bỏ.");
            if (own.FirstOrDefault(r => !r.IsOptional && skip.Any(id => Same(id, r.IngredientId))) is { } main)
                throw MainRequired(main.Name, recipe.Name);
            if (own.All(r => skip.Any(id => Same(id, r.IngredientId))))
                throw new InventoryException(409, "all_ingredients_skipped", $"Không thể bỏ hết nguyên liệu của món {recipe.Name}.");
        }

        return rows.Select(r => new MealNeed(r.RecipeId, found[r.RecipeId].Name, r.IngredientId, r.Name, r.Unit,
            Scale(r.Quantity, (decimal)servings[r.RecipeId] / found[r.RecipeId].Servings), r.IsOptional,
            Skipped(r.RecipeId).Any(id => Same(id, r.IngredientId)))).ToList();

        List<string> Skipped(string recipeId) => recipes.Single(r => Same(r.RecipeId.Trim(), recipeId)).SkipIngredientIds?
            .Where(id => id is not null).Select(id => id.Trim()).ToList() ?? [];
    }

    // So tủ cho cả mâm: cộng nhu cầu các món rồi mới so với tủ.
    // Nhận: tài khoản, các món. Trả: đủ hay thiếu, thiếu bao nhiêu, thay được bằng gì.
    public async Task<MealCheckResponse> CheckAsync(Guid userId, MealRequest request, CancellationToken cancellationToken)
    {
        var needs = (await GetNeedsAsync(userId, request.Recipes, cancellationToken)).Where(n => !n.IsSkipped).ToList();
        var fridge = await FridgeStock.LoadAsync(db, userId, FridgeStock.Today(clock), cancellationToken);
        var ids = needs.Select(n => n.IngredientId).Distinct().ToList();
        var substitutes = await db.IngredientSubstitutes.AsNoTracking().Where(s => ids.Contains(s.IngredientId))
            .Select(s => new { s.IngredientId, s.SubstituteId, s.Substitute.Name, s.Substitute.Unit, s.Ratio, s.Note })
            .ToListAsync(cancellationToken);

        decimal NeedOf(string id) => needs.Where(n => Same(n.IngredientId, id)).Sum(n => n.Quantity);
        decimal MainNeedOf(string id) => needs.Where(n => Same(n.IngredientId, id) && !n.IsOptional).Sum(n => n.Quantity);

        var items = needs.GroupBy(n => n.IngredientId, StringComparer.OrdinalIgnoreCase).Select(group =>
        {
            var required = group.Sum(n => n.Quantity);
            var optional = group.Where(n => n.IsOptional).ToList();
            var available = fridge.Usable(group.Key);
            return new MealIngredientDto(group.Key, group.First().Name, group.First().Unit, required, available,
                Math.Max(0, required - available), available >= required,
                group.All(n => n.IsOptional), fridge.Expired(group.Key),
                group.Select(n => n.RecipeName).ToList(), optional.Select(n => n.RecipeId).ToList(),
                // Chỉ thay phần đồ phụ. Đồ thay thế mà mâm này cũng đang cần thì phải trừ phần đó ra trước
                substitutes.Where(s => optional.Count > 0 && Same(s.IngredientId, group.Key)).Select(s =>
                {
                    var need = Scale(optional.Sum(n => n.Quantity), s.Ratio);
                    var have = Math.Max(0, fridge.Usable(s.SubstituteId) - NeedOf(s.SubstituteId));
                    return new SubstituteDto(s.SubstituteId, s.Name, s.Unit, need, have, have >= need, s.Note);
                }).ToList());
        }).ToList();

        var mustHave = items.Where(i => !i.IsOptional).ToList();
        var percent = mustHave.Count == 0 ? 100
            : (int)Math.Floor(Math.Min(1, mustHave.Min(i => i.AvailableQuantity / MainNeedOf(i.IngredientId))) * 100);
        return new(items.All(i => i.IsEnough), mustHave.All(i => i.AvailableQuantity >= MainNeedOf(i.IngredientId)), percent, items);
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

    // Lỗi khi bỏ thành phần chính
    public static InventoryException MainRequired(string ingredient, string recipe) => new(409, "main_ingredient_required",
        $"{ingredient} là thành phần chính, thiếu thì không còn là {recipe}. Hãy đi chợ hoặc chọn món khác.");

    // Lượng dùng trong một bước. Lấy một phần thì làm tròn cho dễ đong, ví dụ 30,15 ml thành 30 ml
    public static decimal Part(decimal quantity, int percent)
    {
        var part = quantity * percent / 100;
        return Math.Round(part, percent < 100 && part >= 10 ? 0 : 2, MidpointRounding.AwayFromZero);
    }

    // Nhân định lượng theo tỉ lệ, làm tròn 2 số lẻ
    public static decimal Scale(decimal quantity, decimal ratio) =>
        Math.Max(0.01m, Math.Round(quantity * ratio, 2, MidpointRounding.AwayFromZero));

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
