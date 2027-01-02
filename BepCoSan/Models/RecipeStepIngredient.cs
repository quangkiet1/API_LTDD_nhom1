using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Models;

// Bước nào dùng nguyên liệu nào, bao nhiêu phần
[PrimaryKey(nameof(RecipeId), nameof(StepOrder), nameof(IngredientId))]
public class RecipeStepIngredient
{
    [MaxLength(80)]
    public string RecipeId { get; set; } = string.Empty;

    public int StepOrder { get; set; }

    [MaxLength(64)]
    public string IngredientId { get; set; } = string.Empty;

    [Range(1, 100)]
    public int Percent { get; set; } = 100;   // bước này dùng bao nhiêu % định lượng của món

    public RecipeStep Step { get; set; } = null!;
    public RecipeIngredient RecipeIngredient { get; set; } = null!;
}
