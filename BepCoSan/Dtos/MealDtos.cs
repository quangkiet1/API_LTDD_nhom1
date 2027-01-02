using System.ComponentModel.DataAnnotations;

namespace BepCoSan.Dtos;

public sealed record MealRecipeRequest
{
    [Required, StringLength(80)]
    public string RecipeId { get; init; } = string.Empty;

    [Range(1, 20)]
    public int Servings { get; init; }

    public List<string>? SkipIngredientIds { get; init; }   // nguyên liệu người ăn không dùng được
}

public sealed record MealRequest
{
    [Required, MinLength(1), MaxLength(3)]
    public List<MealRecipeRequest> Recipes { get; init; } = [];
}

public sealed record SubstituteDto(string IngredientId, string Name, string Unit,
    decimal RequiredQuantity, decimal AvailableQuantity, bool IsEnough, string? Note);

public sealed record MealIngredientDto(string IngredientId, string Name, string Unit,
    decimal RequiredQuantity, decimal AvailableQuantity, decimal MissingQuantity, bool IsEnough,
    bool IsOptional, decimal ExpiredQuantity, List<string> UsedInRecipes, List<SubstituteDto> Substitutes);

// CanCook: chỉ thiếu đồ tùy chọn. EnoughForPercent: tủ đủ cho bao nhiêu % khẩu phần
public sealed record MealCheckResponse(bool IsEnough, bool CanCook, int EnoughForPercent, List<MealIngredientDto> Ingredients,
    List<string> Warnings);   // nhắc khi bỏ thành phần chính
