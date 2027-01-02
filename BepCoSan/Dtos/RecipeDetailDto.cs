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
    List<RecipeStepDto> Steps,
    bool HasTiming
);

// HasTiming: món đã đủ số liệu thời gian để xếp lịch
public record RecipeListItemDto(
    string RecipeId,
    string Name,
    string Category,
    int CookTimeMinutes,
    int Servings,
    string? Difficulty,
    string? Description,
    string? ImageAsset,
    bool HasTiming
);

public record RecipeIngredientDto(
    string IngredientId,
    string Name,
    decimal Quantity,
    string Unit,
    bool IsOptional
);

public record RecipeStepDto(
    int StepOrder,
    string Content,
    int? ActiveFast,
    int? ActiveSlow,
    int? WaitMinutes,
    int? HoldMinutes,
    HeatLevelDto? Heat,
    string? DoneSign,
    bool CanOverlapPrevious,
    List<TechniqueDto> Techniques
);