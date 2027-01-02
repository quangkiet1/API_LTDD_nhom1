using BepCoSan.Dtos;

namespace BepCoSan.Services;

public interface IUserRecipeService
{
    Task<string> CreateAsync(Guid userId, SaveRecipeRequest request, CancellationToken cancellationToken);
    Task UpdateAsync(Guid userId, string recipeId, SaveRecipeRequest request, CancellationToken cancellationToken);
    Task DeleteAsync(Guid userId, string recipeId, CancellationToken cancellationToken);
}
