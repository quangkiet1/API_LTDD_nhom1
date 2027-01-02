using BepCoSan.Dtos;

namespace BepCoSan.Services;

public interface IShoppingService
{
    Task<List<ShoppingItemResponse>> GetAsync(Guid userId, CancellationToken cancellationToken);
    Task<(ShoppingItemResponse Item, bool Created)> UpsertAsync(Guid userId, ShoppingItemRequest request, CancellationToken cancellationToken);
    Task UpdateAsync(Guid userId, string ingredientId, decimal quantity, CancellationToken cancellationToken);
    Task DeleteAsync(Guid userId, string ingredientId, CancellationToken cancellationToken);
    Task<BoughtShoppingItemResponse> BoughtAsync(Guid userId, string ingredientId, decimal quantity, bool keepRemaining, CancellationToken cancellationToken);
}
