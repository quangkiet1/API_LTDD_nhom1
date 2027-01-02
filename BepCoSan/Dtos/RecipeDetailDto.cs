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
    bool HasTiming,
    bool IsMine,
    bool IsFavorite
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
    bool HasTiming,
    bool IsMine,
    bool IsFavorite
);

public record RecipeIngredientDto(
    string IngredientId,
    string Name,
    decimal Quantity,
    string Unit,
    bool IsOptional,
    string? MeasureId,           // đơn vị người nhập đã chọn, null = g, ml, quả
    decimal? MeasureQuantity,    // số lượng theo đơn vị đó
    EasyAmountDto? EasyAmount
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
    bool ScalesWithServings,
    List<StepTechniqueDto> Techniques,
    List<StepIngredientDto> Ingredients
);

// Một kỹ thuật trong bước nấu. Size là cỡ cắt của đúng nguyên liệu này
public record StepTechniqueDto(string TechniqueId, string Name, string Group, string? Size, string? EasySize, string Description,
    string? ImageAsset, string? IngredientId, string? IngredientName);

// Lượng nguyên liệu dùng trong bước nấu. Percent là phần trăm của tổng định lượng
public record StepIngredientDto(string IngredientId, string Name, string Unit, decimal Quantity, int Percent, bool IsSkipped,
    EasyAmountDto? EasyAmount);