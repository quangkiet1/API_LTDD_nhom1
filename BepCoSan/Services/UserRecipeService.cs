using BepCoSan.Data;
using BepCoSan.Dtos;
using BepCoSan.Models;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Services;

// Món do khách tự thêm, chỉ chủ món nhìn thấy
public sealed class UserRecipeService(AppDbContext db, TimeProvider clock) : IUserRecipeService
{
    // Thêm món. Trả: mã món mới
    public async Task<string> CreateAsync(Guid userId, SaveRecipeRequest request, CancellationToken cancellationToken)
    {
        await ValidateAsync(request, cancellationToken);
        var recipe = new Recipe { RecipeId = "user_" + Guid.NewGuid().ToString("N"), OwnerId = userId };
        Fill(recipe, request);
        db.Recipes.Add(recipe);
        AddDetails(recipe.RecipeId, request);
        await db.SaveChangesAsync(cancellationToken);
        return recipe.RecipeId;
    }

    // Sửa món: thay toàn bộ nguyên liệu và bước nấu
    public async Task UpdateAsync(Guid userId, string recipeId, SaveRecipeRequest request, CancellationToken cancellationToken)
    {
        await ValidateAsync(request, cancellationToken);
        await using var transaction = await InventoryTransaction.BeginAsync(db, userId, cancellationToken);
        var recipe = await FindOwnAsync(userId, recipeId, cancellationToken);
        var id = recipe.RecipeId;

        // Lịch từng việc của các buổi đã xong trỏ tới bước cũ nên phải xóa. Lịch sử nấu không dùng tới phần này
        await db.CookingTasks.Where(t => t.RecipeId == id).ExecuteDeleteAsync(cancellationToken);
        await db.RecipeSteps.Where(s => s.RecipeId == id).ExecuteDeleteAsync(cancellationToken);
        await db.RecipeIngredients.Where(i => i.RecipeId == id).ExecuteDeleteAsync(cancellationToken);

        Fill(recipe, request);
        AddDetails(id, request);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    // Xóa mềm: ẩn khỏi danh sách nhưng lịch sử nấu vẫn còn tên món
    public async Task DeleteAsync(Guid userId, string recipeId, CancellationToken cancellationToken)
    {
        await using var transaction = await InventoryTransaction.BeginAsync(db, userId, cancellationToken);
        var recipe = await FindOwnAsync(userId, recipeId, cancellationToken);
        recipe.DeletedAt = clock.GetUtcNow();
        await db.FavoriteRecipes.Where(f => f.RecipeId == recipe.RecipeId).ExecuteDeleteAsync(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    // Tìm món của chính người này. Báo lỗi nếu là món có sẵn hoặc đang nấu dở
    private async Task<Recipe> FindOwnAsync(Guid userId, string recipeId, CancellationToken cancellationToken)
    {
        var recipe = await db.Recipes.VisibleTo(userId).SingleOrDefaultAsync(r => r.RecipeId == recipeId.Trim(), cancellationToken)
            ?? throw new InventoryException(404, "recipe_not_found", "Món không tồn tại.");
        if (recipe.OwnerId is null)
            throw new InventoryException(403, "recipe_read_only", "Đây là món có sẵn của app, không sửa hay xóa được.");
        if (await db.CookingSessionRecipes.AnyAsync(r => r.RecipeId == recipe.RecipeId &&
                (r.Session.Status == SessionStatus.Preparing || r.Session.Status == SessionStatus.Cooking), cancellationToken))
            throw new InventoryException(409, "recipe_in_use", "Món này đang được nấu. Hãy nấu xong hoặc hủy buổi nấu trước.");
        return recipe;
    }

    private static void Fill(Recipe recipe, SaveRecipeRequest request)
    {
        recipe.Name = request.Name.Trim();
        recipe.Category = request.Category.Trim();
        recipe.CookTimeMinutes = request.CookTimeMinutes;
        recipe.Servings = request.Servings;
        recipe.Difficulty = request.Difficulty?.Trim();
        recipe.Description = request.Description?.Trim();
    }

    private void AddDetails(string id, SaveRecipeRequest request)
    {
        db.RecipeIngredients.AddRange(request.Ingredients.Select(i => new RecipeIngredient
        {
            RecipeId = id, IngredientId = i.IngredientId.Trim(), Quantity = i.Quantity, IsOptional = i.IsOptional
        }));
        db.RecipeSteps.AddRange(request.Steps.Select((s, index) => ToStep(id, index + 1, s)));
    }

    // Có ActiveFast thì điền nốt số còn trống: chậm = gấp rưỡi nhanh, chờ 0, trên bếp để được 5 phút, không thì 60 phút
    private static RecipeStep ToStep(string id, int order, SaveStepRequest s)
    {
        var timed = s.ActiveFast is not null;
        return new RecipeStep
        {
            RecipeId = id, StepOrder = order, Content = s.Content.Trim(), DoneSign = s.DoneSign?.Trim(), HeatLevel = s.HeatLevel,
            ActiveFast = s.ActiveFast,
            ActiveSlow = s.ActiveSlow ?? (timed ? (int)Math.Ceiling(s.ActiveFast!.Value * 1.5) : null),
            WaitMinutes = s.WaitMinutes ?? (timed ? 0 : null),
            HoldMinutes = s.HoldMinutes ?? (timed ? (s.HeatLevel > 0 ? 5 : 60) : null),
            CanOverlapPrevious = order > 1 && s.CanOverlapPrevious, ScalesWithServings = s.ScalesWithServings,
            Techniques = (s.Techniques ?? []).Select((t, i) => new RecipeStepTechnique
            {
                SortOrder = i + 1, TechniqueId = t.TechniqueId.Trim(), IngredientId = t.IngredientId?.Trim(), Size = t.Size?.Trim()
            }).ToList(),
            Ingredients = (s.Ingredients ?? []).Select(i => new RecipeStepIngredient
            {
                IngredientId = i.IngredientId.Trim(), Percent = i.Percent
            }).ToList()
        };
    }

    // Kiểm tra dữ liệu khách nhập, sai thì báo lỗi 400 kèm lý do
    private async Task ValidateAsync(SaveRecipeRequest request, CancellationToken cancellationToken)
    {
        static InventoryException Invalid(string message) => new(400, "recipe_invalid", message);

        if (request.Ingredients.Any(i => i is null) ||
            request.Steps.Any(s => s is null || s.Techniques?.Any(t => t is null) == true || s.Ingredients?.Any(i => i is null) == true))
            throw Invalid("Danh sách có phần tử rỗng.");
        foreach (var item in request.Ingredients) QuantityRules.RequirePositive(item.Quantity);

        var ids = request.Ingredients.Select(i => i.IngredientId.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (ids.Count != request.Ingredients.Count) throw Invalid("Mỗi nguyên liệu chỉ ghi một lần.");
        if (await db.Ingredients.CountAsync(i => ids.Contains(i.IngredientId), cancellationToken) != ids.Count)
            throw Invalid("Có nguyên liệu không nằm trong danh mục.");

        var techniques = request.Steps.SelectMany(s => s.Techniques ?? []).ToList();
        var techniqueIds = techniques.Select(t => t.TechniqueId.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (await db.Techniques.CountAsync(t => techniqueIds.Contains(t.TechniqueId), cancellationToken) != techniqueIds.Count)
            throw Invalid("Có kỹ thuật không nằm trong từ điển.");

        var stepIngredients = request.Steps.SelectMany(s => s.Ingredients ?? []).ToList();
        if (stepIngredients.Select(i => i.IngredientId).Concat(techniques.Where(t => t.IngredientId is not null).Select(t => t.IngredientId!))
            .Any(id => !ids.Contains(id.Trim())))
            throw Invalid("Bước nấu dùng nguyên liệu chưa khai báo trong món.");
        if (request.Steps.Any(s => (s.Ingredients ?? []).GroupBy(i => i.IngredientId.Trim(), StringComparer.OrdinalIgnoreCase).Any(g => g.Count() > 1)))
            throw Invalid("Trong một bước, mỗi nguyên liệu chỉ ghi một lần.");
        if (request.Steps.Any(s => s.ActiveSlow < s.ActiveFast))
            throw Invalid("Thời gian nấu chậm không được ít hơn nấu nhanh.");
    }
}
