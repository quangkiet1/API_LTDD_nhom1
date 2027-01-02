using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Models;

// Nguyên liệu thay thế
[PrimaryKey(nameof(IngredientId), nameof(SubstituteId))]
public class IngredientSubstitute
{
    [MaxLength(64)]
    public string IngredientId { get; set; } = string.Empty;

    [MaxLength(64)]
    public string SubstituteId { get; set; } = string.Empty;

    [Precision(10, 4)]
    public decimal Ratio { get; set; } = 1;   // 1 đơn vị gốc = Ratio đơn vị thay

    [MaxLength(200)]
    public string? Note { get; set; }

    public Ingredient Ingredient { get; set; } = null!;
    public Ingredient Substitute { get; set; } = null!;
}
