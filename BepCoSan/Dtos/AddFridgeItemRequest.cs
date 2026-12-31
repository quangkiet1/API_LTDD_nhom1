using System.ComponentModel.DataAnnotations;

namespace BepCoSan.Dtos;

public class AddFridgeItemRequest
{
    [Required]
    [StringLength(64)]
    public string IngredientId { get; set; } = string.Empty;

    public decimal Quantity { get; set; }

    public DateOnly? NearestExpiryDate { get; set; }
}