using BepCoSan.Data;
using BepCoSan.Models;
using Microsoft.EntityFrameworkCore;
using BepCoSan.Dtos;
namespace BepCoSan.Repositories;

public class RecipeRepository : IRecipeRepository
{
    private readonly AppDbContext _db;

    public RecipeRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<RecipeListItemDto>> GetAllAsync()
    {
        return await _db.Recipes
            .AsNoTracking()
            .OrderBy(recipe => recipe.Name)
            .Select(r => new RecipeListItemDto(r.RecipeId, r.Name, r.Category, r.CookTimeMinutes, r.Servings,
                r.Difficulty, r.Description, r.ImageAsset,
                _db.RecipeSteps.Any(s => s.RecipeId == r.RecipeId) &&
                !_db.RecipeSteps.Any(s => s.RecipeId == r.RecipeId &&
                    (s.ActiveFast == null || s.ActiveSlow == null || s.WaitMinutes == null || s.HoldMinutes == null))))
            .ToListAsync();
    }
    public async Task<RecipeDetailDto?> GetByIdAsync(string recipeId)
    {
        var recipe = await _db.Recipes
            .AsNoTracking()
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
                ri.IsOptional))
            .ToListAsync();

        var steps = await _db.RecipeSteps
            .AsNoTracking()
            .Where(s => s.RecipeId == recipeId)
            .OrderBy(s => s.StepOrder)
            .Select(s => new RecipeStepDto(
                s.StepOrder,
                s.Content,
                s.ActiveFast,
                s.ActiveSlow,
                s.WaitMinutes,
                s.HoldMinutes,
                s.Heat == null ? null : new HeatLevelDto(s.Heat.Level, s.Heat.Name, s.Heat.WaterSign, s.Heat.ImageAsset),
                s.DoneSign,
                s.CanOverlapPrevious,
                s.Techniques.OrderBy(t => t.Technique.Name)
                    .Select(t => new TechniqueDto(t.TechniqueId, t.Technique.Name, t.Technique.Group, t.Technique.Size,
                        t.Technique.Description, t.Technique.ImageAsset)).ToList()))
            .ToListAsync();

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
                && s.WaitMinutes is not null && s.HoldMinutes is not null));
    }
}