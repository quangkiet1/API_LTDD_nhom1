using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Models;

// Bảng nối nhiều - nhiều: bước nào dùng kỹ thuật nào, cho nguyên liệu nào
[PrimaryKey(nameof(RecipeId), nameof(StepOrder), nameof(SortOrder))]
public class RecipeStepTechnique
{
    [MaxLength(80)]
    public string RecipeId { get; set; } = string.Empty;

    public int StepOrder { get; set; }

    public int SortOrder { get; set; }   // thứ tự làm trong bước

    [MaxLength(64)]
    public string TechniqueId { get; set; } = string.Empty;

    [MaxLength(64)]
    public string? IngredientId { get; set; }   // làm với nguyên liệu nào, null = cả bước

    [MaxLength(50)]
    public string? Size { get; set; }   // cỡ cắt riêng, null = theo cỡ chuẩn của kỹ thuật

    [MaxLength(100)]
    public string? EasySize { get; set; }

    [MaxLength(100)]
    public string? ImageAsset { get; set; }   // hình riêng cho cỡ cắt riêng

    [ForeignKey($"{nameof(RecipeId)},{nameof(StepOrder)}")]
    public RecipeStep Step { get; set; } = null!;

    [ForeignKey(nameof(TechniqueId))]
    public Technique Technique { get; set; } = null!;

    [ForeignKey(nameof(IngredientId))]
    public Ingredient? Ingredient { get; set; }
}
