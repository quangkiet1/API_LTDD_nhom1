using BepCoSan.Dtos;

namespace BepCoSan.Services;

public interface ICookingSessionService
{
    Task<CookingSessionResponse> CreateAsync(Guid userId, CreateCookingSessionRequest request, CancellationToken cancellationToken);
    Task<CookingSessionResponse> GetAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken);
    Task<CookingSessionResponse> GetCurrentAsync(Guid userId, CancellationToken cancellationToken);
    Task<CookingSessionResponse> UpdateIngredientAsync(Guid userId, Guid sessionId, string recipeId, string ingredientId,
        UpdateSessionIngredientRequest request, CancellationToken cancellationToken);
    Task<CookingSessionResponse> StartAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken);
    Task<CookingSessionResponse> CompleteTaskAsync(Guid userId, Guid sessionId, int taskOrder, int minutesAgo, CancellationToken cancellationToken);
    Task<CookingSessionResponse> MoreTimeAsync(Guid userId, Guid sessionId, int taskOrder, int minutes, CancellationToken cancellationToken);
    Task<CookingSessionResponse> BusyAsync(Guid userId, Guid sessionId, int minutes, int? cook, CancellationToken cancellationToken);
    Task<CookingSessionResponse> BackAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken);
    Task<CookingSessionResponse> CancelAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken);
}
