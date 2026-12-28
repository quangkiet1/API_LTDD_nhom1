namespace BepCoSan.Dtos;

public record RecipeDetailDto(
    string RecipeId,
    string Name,
    string Category,
    int CookTimeMinutes,
    int Servings,
    string? Difficulty,
    string? Description,
    string? ImageAsset,
    List<RecipeIngredientDto> Ingredients,
    List<RecipeStepDto> Steps
);

public record RecipeIngredientDto(
    string IngredientId,
    string Name,
    decimal Quantity,
    string Unit
);

public record RecipeStepDto(
    int StepOrder,
    string Content
);