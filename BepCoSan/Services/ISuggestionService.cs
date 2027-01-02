using BepCoSan.Dtos;

namespace BepCoSan.Services;

public interface ISuggestionService
{
    Task<List<RecipeSuggestionDto>> GetAsync(Guid userId, int? servings, CancellationToken cancellationToken);
}
