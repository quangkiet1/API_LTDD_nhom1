using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Models;

// Đơn vị dễ hiểu trong bếp: muỗng cà phê, muỗng canh, vá, chén, nhúm, tép, củ...
public class Measure
{
    [Key]
    [MaxLength(32)]
    public string MeasureId { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string Description { get; set; } = string.Empty;

    [Precision(4, 2)]
    public decimal Step { get; set; } = 1;   // chia nhỏ được tới đâu: 0.5 = nửa muỗng

    public int MaxCount { get; set; } = 20;   // nhiều hơn số này thì đổi sang đơn vị lớn hơn

    [MaxLength(100)]
    public string? ImageAsset { get; set; }
}

// Bảng quy đổi: 1 muỗng canh đường = 12 g, 1 muỗng canh nước mắm = 15 ml
[PrimaryKey(nameof(IngredientId), nameof(MeasureId))]
public class IngredientMeasure
{
    [MaxLength(64)]
    public string IngredientId { get; set; } = string.Empty;

    [MaxLength(32)]
    public string MeasureId { get; set; } = string.Empty;

    [Precision(10, 2)]
    public decimal BaseQuantity { get; set; }   // tính theo đơn vị gốc của nguyên liệu (g, ml, quả)

    public Ingredient Ingredient { get; set; } = null!;
    public Measure Measure { get; set; } = null!;
}
