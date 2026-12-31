using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Models;

[PrimaryKey(nameof(UserId), nameof(IngredientId))]
public class ShoppingItem
{
    public Guid UserId { get; set; }
    [MaxLength(64)]
    public string IngredientId { get; set; } = string.Empty;
    [Precision(10, 2)]
    public decimal Quantity { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public User User { get; set; } = null!;
    public Ingredient Ingredient { get; set; } = null!;
}
