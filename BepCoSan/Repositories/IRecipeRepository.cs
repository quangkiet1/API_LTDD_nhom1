using BepCoSan.Dtos;
using BepCoSan.Models;

namespace BepCoSan.Repositories;

public interface IRecipeRepository
{
    Task<List<Recipe>> GetAllAsync();
    Task<RecipeDetailDto?> GetByIdAsync(string recipeId);
}