using System.ComponentModel.DataAnnotations;

namespace BepCoSan.Dtos;

// Món do khách tự thêm. Dùng chung cho thêm mới và sửa
public sealed record SaveRecipeRequest
{
    [Required(ErrorMessage = "Vui lòng nhập tên món."), StringLength(150)]
    public string Name { get; init; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập loại món."), StringLength(50)]
    public string Category { get; init; } = string.Empty;

    [Range(1, 600)]
    public int CookTimeMinutes { get; init; }

    [Range(1, 20)]
    public int Servings { get; init; }

    [StringLength(20)]
    public string? Difficulty { get; init; }

    [StringLength(500)]
    public string? Description { get; init; }

    [Required, MinLength(1, ErrorMessage = "Món phải có ít nhất 1 nguyên liệu."), MaxLength(40)]
    public List<SaveIngredientRequest> Ingredients { get; init; } = [];

    [Required, MinLength(1, ErrorMessage = "Món phải có ít nhất 1 bước nấu."), MaxLength(30)]
    public List<SaveStepRequest> Steps { get; init; } = [];
}

public sealed record SaveIngredientRequest
{
    [Required, StringLength(64)]
    public string IngredientId { get; init; } = string.Empty;
    public decimal Quantity { get; init; }

    [StringLength(32)]
    public string? MeasureId { get; init; }   // có thì Quantity là số muỗng, vá...; trống thì là g, ml, quả
    public bool IsOptional { get; init; }   // true = thành phần phụ
}

// Chỉ cần nhập ActiveFast là xếp lịch được, các số khác để trống thì backend tự điền
public sealed record SaveStepRequest
{
    [Required, StringLength(2000)]
    public string Content { get; init; } = string.Empty;

    [Range(1, 240)]
    public int? ActiveFast { get; init; }

    [Range(1, 480)]
    public int? ActiveSlow { get; init; }

    [Range(0, 600)]
    public int? WaitMinutes { get; init; }

    [Range(0, 3)]
    public int? HeatLevel { get; init; }

    [Range(0, 600)]
    public int? HoldMinutes { get; init; }

    [StringLength(200)]
    public string? DoneSign { get; init; }

    [Range(1, 240)]
    public int? RemindEvery { get; init; }   // trong lúc chờ, cứ mấy phút thì nhắc lật, đảo

    [StringLength(200)]
    public string? RemindText { get; init; }

    public bool CanOverlapPrevious { get; init; }
    public bool ScalesWithServings { get; init; }

    [MaxLength(10)]
    public List<SaveStepTechniqueRequest>? Techniques { get; init; }

    [MaxLength(40)]
    public List<SaveStepIngredientRequest>? Ingredients { get; init; }
}

public sealed record SaveStepTechniqueRequest
{
    [Required, StringLength(64)]
    public string TechniqueId { get; init; } = string.Empty;

    [StringLength(64)]
    public string? IngredientId { get; init; }

    [StringLength(50)]
    public string? Size { get; init; }

    [StringLength(100)]
    public string? EasySize { get; init; }   // ví dụ "2 đốt ngón tay"
}

// Ghi lượng của bước theo phần trăm, hoặc theo số lượng. Trống cả hai = dùng hết
public sealed record SaveStepIngredientRequest
{
    [Required, StringLength(64)]
    public string IngredientId { get; init; } = string.Empty;

    [Range(1, 100)]
    public int? Percent { get; init; }

    public decimal? Quantity { get; init; }

    [StringLength(32)]
    public string? MeasureId { get; init; }
}
