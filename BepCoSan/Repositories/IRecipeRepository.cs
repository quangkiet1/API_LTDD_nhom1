using BepCoSan.Dtos;
using BepCoSan.Models;

namespace BepCoSan.Repositories;

public interface IRecipeRepository
{
    Task<List<RecipeListItemDto>> GetAllAsync();
    Task<RecipeDetailDto?> GetByIdAsync(string recipeId);
}