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

    public async Task<List<Recipe>> GetAllAsync()
    {
        return await _db.Recipes
            .AsNoTracking()
            .OrderBy(recipe => recipe.Name)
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
                ri.Ingredient.Unit))
            .ToListAsync();

        var steps = await _db.RecipeSteps
            .AsNoTracking()
            .Where(s => s.RecipeId == recipeId)
            .OrderBy(s => s.StepOrder)
            .Select(s => new RecipeStepDto(s.StepOrder, s.Content))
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
            steps);
    }
}