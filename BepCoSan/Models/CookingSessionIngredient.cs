using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Models;

// Nguyên liệu phải soạn cho buổi nấu
[PrimaryKey(nameof(SessionId), nameof(RecipeId), nameof(IngredientId))]
public class CookingSessionIngredient
{
    public Guid SessionId { get; set; }

    [MaxLength(80)]
    public string RecipeId { get; set; } = string.Empty;

    [MaxLength(64)]
    public string IngredientId { get; set; } = string.Empty;   // theo công thức

    [MaxLength(64)]
    public string UsedIngredientId { get; set; } = string.Empty;   // dùng thật, khác IngredientId khi thay thế

    [Precision(10, 2)]
    public decimal Quantity { get; set; }   // đã nhân theo số người

    public bool IsSkipped { get; set; }
    public bool IsPrepared { get; set; }

    public CookingSession Session { get; set; } = null!;
    public Ingredient Ingredient { get; set; } = null!;
    public Ingredient UsedIngredient { get; set; } = null!;
}
