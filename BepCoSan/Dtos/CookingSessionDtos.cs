using System.ComponentModel.DataAnnotations;

namespace BepCoSan.Dtos;

public sealed record CreateCookingSessionRequest
{
    [Required, MinLength(1), MaxLength(3)]
    public List<MealRecipeRequest> Recipes { get; init; } = [];

    [Required, RegularExpression("^(fast|slow)$", ErrorMessage = "mode phải là fast hoặc slow.")]
    public string Mode { get; init; } = string.Empty;   // fast hoặc slow

    public bool Together { get; init; }

    [Range(1, 2)]
    public int Burners { get; init; }
}

public sealed record UpdateSessionIngredientRequest
{
    public bool? IsPrepared { get; init; }

    public bool? IsSkipped { get; init; }

    [StringLength(64)]
    public string? UseIngredientId { get; init; }
}

public sealed record BusyRequest
{
    [Range(1, 60)]
    public int Minutes { get; init; }
}

public sealed record SessionRecipeDto(string RecipeId, string Name, string? ImageAsset, int Servings, DateTimeOffset? FinishedAt);

public sealed record SessionIngredientDto(string RecipeId, string IngredientId, string UsedIngredientId, string Name,
    string Unit, decimal Quantity, bool IsOptional, bool IsSkipped, bool IsPrepared, bool IsEnough, EasyAmountDto EasyAmount);

public sealed record SessionTaskDto(int TaskOrder, string RecipeId, string RecipeName, int StepOrder, string Content,
    int StartMinute, int ActiveMinutes, int WaitMinutes, int? Burner, HeatLevelDto? Heat, string? DoneSign,
    List<StepTechniqueDto> Techniques, List<StepIngredientDto> Ingredients, bool CanSkip,
    DateTimeOffset? StartAt, DateTimeOffset? DoneAt);   // CanSkip: bước chỉ dùng nguyên liệu đã bỏ

public sealed record PotDto(int Burner, string RecipeId, string RecipeName, int HeatLevel, DateTimeOffset ReadyAt,
    DateTimeOffset DeadlineAt, int? NextTaskOrder, string State, string Message);

public sealed record SessionGuideDto(int? CurrentTaskOrder, int? NextTaskOrder, DateTimeOffset? NextAt,
    string Message, List<PotDto> Pots);

public sealed record CookingSessionResponse(Guid SessionId, string Status, string Mode, bool Together, int Burners,
    int TotalMinutes, int DelayMinutes, DateTimeOffset ServerTime, DateTimeOffset? StartedAt, DateTimeOffset? ExpectedFinishAt,
    DateTimeOffset? FinishedAt, List<SessionRecipeDto> Recipes, List<SessionIngredientDto> Ingredients,
    List<SessionTaskDto> Tasks, List<string> Warnings, SessionGuideDto? Guide);
