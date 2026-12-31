using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Models;

[PrimaryKey(nameof(UserId), nameof(IngredientId))]
public class FridgeItem
{
    public Guid UserId { get; set; }
    public string IngredientId { get; set; } = string.Empty;

    [Precision(10, 2)]
    public decimal Quantity { get; set; }

    public DateOnly? NearestExpiryDate { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public User User { get; set; } = null!;
    public Ingredient Ingredient { get; set; } = null!;
}
