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

// OptionalInRecipeIds: nguyên liệu này là đồ phụ ở những món nào, tức là bỏ hoặc thay được ở món đó.
// Substitutes: số lượng chỉ tính cho phần đồ phụ
public sealed record SubstituteDto(string IngredientId, string Name, string Unit,
    decimal RequiredQuantity, decimal AvailableQuantity, bool IsEnough, string? Note);

public sealed record MealIngredientDto(string IngredientId, string Name, string Unit,
    decimal RequiredQuantity, decimal AvailableQuantity, decimal MissingQuantity, bool IsEnough,
    bool IsOptional, decimal ExpiredQuantity, List<string> UsedInRecipes, List<string> OptionalInRecipeIds, List<SubstituteDto> Substitutes);

// CanCook: tủ đủ mọi thành phần chính, chỉ thiếu đồ phụ. EnoughForPercent: thành phần chính đủ cho bao nhiêu % khẩu phần
public sealed record MealCheckResponse(bool IsEnough, bool CanCook, int EnoughForPercent, List<MealIngredientDto> Ingredients);
