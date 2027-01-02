using BepCoSan.Data;
using BepCoSan.Dtos;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Services;

public sealed class SuggestionService(AppDbContext db, TimeProvider clock) : ISuggestionService
{
    private const int SoonDays = 3;   // còn từ 3 ngày trở xuống là sắp hết hạn

    // Gợi ý món từ đồ trong tủ. Nhận: tài khoản, số người (trống = khẩu phần gốc), nguyên liệu không ăn được (exclude).
    // Trả: món nấu được đứng trước, rồi tới món thiếu ít, ưu tiên món dùng đồ sắp hết hạn.
    public async Task<List<RecipeSuggestionDto>> GetAsync(Guid userId, int? servings, string[]? exclude, CancellationToken cancellationToken)
    {
        var today = FridgeStock.Today(clock);
        var stock = await FridgeStock.LoadAsync(db, userId, today, cancellationToken);
        var soon = stock.Values.Where(s => s.Usable > 0 && s.ExpiryDate <= today.AddDays(SoonDays))
            .Select(s => s.IngredientId).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var recipes = await db.Recipes.AsNoTracking().VisibleTo(userId).Select(r => new
        {
            Recipe = r,
            HasTiming = db.RecipeSteps.Any(s => s.RecipeId == r.RecipeId) && !db.RecipeSteps.Any(s => s.RecipeId == r.RecipeId &&
                (s.ActiveFast == null || s.ActiveSlow == null || s.WaitMinutes == null || s.HoldMinutes == null)),
            IsFavorite = db.FavoriteRecipes.Any(f => f.UserId == userId && f.RecipeId == r.RecipeId)
        }).ToListAsync(cancellationToken);
        var ids = recipes.Select(r => r.Recipe.RecipeId).ToList();
        var ingredients = (await db.RecipeIngredients.AsNoTracking().Where(i => ids.Contains(i.RecipeId) && i.Quantity > 0)
            .Select(i => new { i.RecipeId, i.IngredientId, i.Ingredient.Name, i.Ingredient.Unit, i.Quantity, i.IsOptional })
            .ToListAsync(cancellationToken)).ToLookup(i => i.RecipeId, StringComparer.OrdinalIgnoreCase);

        bool Avoid(string id) => exclude?.Any(e => string.Equals(e?.Trim(), id, StringComparison.OrdinalIgnoreCase)) == true;
        // Không ăn được thành phần chính thì bỏ hẳn món đó, chỉ là đồ phụ thì vẫn gợi ý
        return recipes.Where(r => ingredients[r.Recipe.RecipeId].Any(i => !Avoid(i.IngredientId)) &&
            !ingredients[r.Recipe.RecipeId].Any(i => !i.IsOptional && Avoid(i.IngredientId))).Select(r =>
        {
            var people = servings ?? r.Recipe.Servings;
            var needs = ingredients[r.Recipe.RecipeId].Where(i => !Avoid(i.IngredientId)).ToList();
            var missing = needs.Select(i => new MissingIngredientDto(i.IngredientId, i.Name, i.Unit,
                    MealService.Scale(i.Quantity, (decimal)people / r.Recipe.Servings) - stock.Usable(i.IngredientId), i.IsOptional))
                .Where(m => m.MissingQuantity > 0).OrderBy(m => m.IsOptional).ThenBy(m => m.Name).ToList();
            return new RecipeSuggestionDto(r.Recipe.RecipeId, r.Recipe.Name, r.Recipe.Category, r.Recipe.CookTimeMinutes, people,
                r.Recipe.ImageAsset, r.HasTiming, r.IsFavorite, missing.Count == 0, missing.All(m => m.IsOptional),
                (needs.Count - missing.Count) * 100 / needs.Count, missing,
                needs.Where(i => soon.Contains(i.IngredientId)).Select(i => i.Name).ToList(),
                ingredients[r.Recipe.RecipeId].Where(i => Avoid(i.IngredientId)).Select(i => i.IngredientId)
                    .Concat(missing.Where(m => m.IsOptional).Select(m => m.IngredientId)).ToList());
        })
        .OrderByDescending(s => s.CanCook).ThenBy(s => s.Missing.Count(m => !m.IsOptional))
        .ThenByDescending(s => s.ExpiringSoon.Count).ThenBy(s => s.Missing.Count).ThenBy(s => s.Name).ToList();
    }
}
