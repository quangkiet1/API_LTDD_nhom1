using BepCoSan.Dtos;

namespace BepCoSan.Services;

public interface ISuggestionService
{
    Task<List<RecipeSuggestionDto>> GetAsync(Guid userId, int? servings, string[]? exclude, CancellationToken cancellationToken);
}
