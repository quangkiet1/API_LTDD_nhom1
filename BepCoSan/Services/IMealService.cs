using BepCoSan.Dtos;

namespace BepCoSan.Services;

public sealed record MealNeed(string RecipeId, string RecipeName, string IngredientId, string Name, string Unit,
    decimal Quantity, bool IsOptional, bool IsSkipped);

public interface IMealService
{
    Task<List<MealNeed>> GetNeedsAsync(Guid userId, List<MealRecipeRequest> recipes, CancellationToken cancellationToken);
    Task<MealCheckResponse> CheckAsync(Guid userId, MealRequest request, CancellationToken cancellationToken);
    Task<List<ShoppingItemResponse>> AddMissingToShoppingAsync(Guid userId, MealRequest request, CancellationToken cancellationToken);
}
