using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Models;

[PrimaryKey(nameof(RecipeId), nameof(IngredientId))]
public class RecipeIngredient
{
    [MaxLength(80)]
    public string RecipeId { get; set; } = string.Empty;

    [MaxLength(64)]
    public string IngredientId { get; set; } = string.Empty;

    [Precision(10, 2)]
    public decimal Quantity { get; set; }

    public bool IsOptional { get; set; }   // false = thành phần chính, true = thành phần phụ, bỏ được

    [MaxLength(32)]
    public string? MeasureId { get; set; }   // người nhập chọn muỗng hay vá, null = ghi bằng g, ml, quả

    [ForeignKey(nameof(RecipeId))]
    public Recipe Recipe { get; set; } = null!;

    [ForeignKey(nameof(IngredientId))]
    public Ingredient Ingredient { get; set; } = null!;
}