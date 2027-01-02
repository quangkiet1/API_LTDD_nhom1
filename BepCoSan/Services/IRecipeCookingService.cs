using BepCoSan.Dtos;

namespace BepCoSan.Services;

public sealed record CookingResult(CookedResponse? Confirmation, RecipeCheckResponse? Check);

public interface IRecipeCookingService
{
    Task<CookingResult> CookAsync(Guid userId, string recipeId, Guid requestId, List<string>? skip, CancellationToken cancellationToken);
}
