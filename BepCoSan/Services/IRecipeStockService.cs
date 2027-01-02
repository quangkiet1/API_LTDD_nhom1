using BepCoSan.Dtos;

namespace BepCoSan.Services;

public interface IRecipeStockService
{
    Task<RecipeCheckResponse?> CheckAsync(Guid userId, string recipeId, CancellationToken cancellationToken, List<string>? skip = null);
}
