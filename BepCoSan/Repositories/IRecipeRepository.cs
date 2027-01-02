using BepCoSan.Dtos;
using BepCoSan.Models;

namespace BepCoSan.Repositories;

public interface IRecipeRepository
{
    Task<List<RecipeListItemDto>> GetAllAsync(Guid? userId);
    Task<RecipeDetailDto?> GetByIdAsync(string recipeId, Guid? userId);
}