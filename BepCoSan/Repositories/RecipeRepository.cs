using BepCoSan.Data;
using BepCoSan.Models;
using Microsoft.EntityFrameworkCore;
using BepCoSan.Dtos;
using BepCoSan.Services;
namespace BepCoSan.Repositories;

public class RecipeRepository : IRecipeRepository
{
    private readonly AppDbContext _db;

    public RecipeRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<RecipeListItemDto>> GetAllAsync(Guid? userId)
    {
        return await _db.Recipes
            .AsNoTracking()
            .VisibleTo(userId)
            .OrderBy(recipe => recipe.Name)
            .Select(r => new RecipeListItemDto(r.RecipeId, r.Name, r.Category, r.CookTimeMinutes, r.Servings,
                r.Difficulty, r.Description, r.ImageAsset,
                _db.RecipeSteps.Any(s => s.RecipeId == r.RecipeId) &&
                !_db.RecipeSteps.Any(s => s.RecipeId == r.RecipeId &&
                    (s.ActiveFast == null || s.ActiveSlow == null || s.WaitMinutes == null || s.HoldMinutes == null)),
                r.OwnerId != null, _db.FavoriteRecipes.Any(f => f.UserId == userId && f.RecipeId == r.RecipeId)))
            .ToListAsync();
    }
    public async Task<RecipeDetailDto?> GetByIdAsync(string recipeId, Guid? userId)
    {
        var recipe = await _db.Recipes
            .AsNoTracking()
            .VisibleTo(userId)
            .SingleOrDefaultAsync(r => r.RecipeId == recipeId);

        if (recipe is null)
        {
            return null;
        }

        var ingredients = await _db.RecipeIngredients
            .AsNoTracking()
            .Where(ri => ri.RecipeId == recipeId)
            .OrderBy(ri => ri.Ingredient.Name)
            .Select(ri => new RecipeIngredientDto(
                ri.IngredientId,
                ri.Ingredient.Name,
                ri.Quantity,
                ri.Ingredient.Unit,
                ri.IsOptional,
                ri.MeasureId,
                null,
                null))
            .ToListAsync();

        var steps = await _db.RecipeSteps
            .AsNoTracking()
            .Where(s => s.RecipeId == recipeId)
            .OrderBy(s => s.StepOrder)
            .Select(s => new RecipeStepDto(
                s.StepOrder,
                null,
                s.Content,
                new List<StepActionDto>(),
                s.ActiveFast,
                s.ActiveSlow,
                s.WaitMinutes,
                s.HoldMinutes,
                s.Heat == null ? null : new HeatLevelDto(s.Heat.Level, s.Heat.Name, s.Heat.WaterSign, s.Heat.FlameSign, s.Heat.UseFor, s.Heat.ImageAsset),
                s.DoneSign,
                s.RemindEvery,
                s.RemindText,
                s.CanOverlapPrevious,
                s.ScalesWithServings,
                s.Techniques.OrderBy(t => t.SortOrder)
                    .Select(t => new StepTechniqueDto(t.TechniqueId, t.Technique.Name, t.Technique.Group, t.Size ?? t.Technique.Size,
                        t.EasySize ?? (t.Size == null ? t.Technique.EasySize : null), t.Technique.Description,
                        // Cỡ cắt riêng mà chưa có hình riêng thì không trả hình chuẩn, vì số đo trong hình sẽ sai
                        t.ImageAsset ?? (t.Size == null || t.Size == t.Technique.Size ? t.Technique.ImageAsset : null), t.IngredientId, t.Ingredient!.Name)).ToList(),
                s.Ingredients.OrderBy(i => i.RecipeIngredient.Ingredient.Name)
                    .Select(i => new StepIngredientDto(i.IngredientId, i.RecipeIngredient.Ingredient.Name, i.RecipeIngredient.Ingredient.Unit,
                        MealService.Part(i.RecipeIngredient.Quantity, i.Percent), i.Percent, false, null)).ToList()))
            .ToListAsync();

        // Viết thêm lượng dễ hiểu: muỗng, vá, tép...
        var measures = await KitchenMeasure.LoadAsync(_db, ingredients.Select(i => i.IngredientId));
        var chosen = ingredients.ToDictionary(i => i.IngredientId, i => i.MeasureId, StringComparer.OrdinalIgnoreCase);
        ingredients = ingredients.Select(i => i with
        {
            MeasureQuantity = i.MeasureId is null ? null
                : Math.Round(i.Quantity / measures[i.IngredientId].Single(m => m.MeasureId == i.MeasureId).BaseQuantity, 2),
            EasyAmount = KitchenMeasure.Describe(i.Quantity, i.Unit, measures[i.IngredientId], i.MeasureId)
        }).ToList();
        // Món có chia việc nhỏ thì ghép các việc thành câu hướng dẫn
        var names = ingredients.ToDictionary(i => i.IngredientId, i => i.Name, StringComparer.OrdinalIgnoreCase);
        var actions = (await _db.RecipeStepActions.AsNoTracking().Where(a => a.RecipeId == recipeId).ToListAsync()).ToLookup(a => a.StepOrder);
        steps = steps.Select(s =>
        {
            var list = StepText.Write(actions[s.StepOrder], id => names.GetValueOrDefault(id));
            return list.Count == 0 ? s : s with
            {
                Title = s.Content, Content = string.Join(" ", list.Select(a => a.Content)), Actions = list, DoneSign = s.DoneSign ?? StepText.JoinSigns(list)
            };
        }).ToList();
        steps = steps.Select(s => s with
        {
            Ingredients = s.Ingredients.Select(i => i with
            {
                EasyAmount = KitchenMeasure.Describe(i.Quantity, i.Unit, measures[i.IngredientId], chosen[i.IngredientId])
            }).ToList()
        }).ToList();

        return new RecipeDetailDto(
            recipe.RecipeId,
            recipe.Name,
            recipe.Category,
            recipe.CookTimeMinutes,
            recipe.Servings,
            recipe.Difficulty,
            recipe.Description,
            recipe.ImageAsset,
            ingredients,
            steps,
            steps.Count > 0 && steps.All(s => s.ActiveFast is not null && s.ActiveSlow is not null
                && s.WaitMinutes is not null && s.HoldMinutes is not null),
            recipe.OwnerId is not null,
            userId is not null && await _db.FavoriteRecipes.AnyAsync(f => f.UserId == userId && f.RecipeId == recipe.RecipeId));
    }
}