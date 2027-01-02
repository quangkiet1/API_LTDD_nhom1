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
    [Range(1, 2)]
    public int Cooks { get; init; } = 1;   // mấy người nấu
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
    [Range(1, 2)]
    public int? Cook { get; init; }   // hai người nấu: ai bận. Trống = tất cả cùng bận
}

public sealed record SessionRecipeDto(string RecipeId, string Name, string? ImageAsset, int Servings, DateTimeOffset? FinishedAt);

public sealed record SessionIngredientDto(string RecipeId, string IngredientId, string UsedIngredientId, string Name,
    string Unit, decimal Quantity, bool IsOptional, bool IsSkipped, bool IsUnused, bool IsPrepared, bool IsEnough, decimal HeldQuantity, EasyAmountDto EasyAmount);   // HeldQuantity: đã lấy khỏi tủ để dành cho món này

public sealed record SessionTaskDto(int TaskOrder, string RecipeId, string RecipeName, int StepOrder,
    string? Title, string Content, List<StepActionDto> Actions, int Cook,
    int StartMinute, int ActiveMinutes, int WaitMinutes, int? Burner, HeatLevelDto? Heat, string? DoneSign,
    List<StepTechniqueDto> Techniques, List<StepIngredientDto> Ingredients,
    DateTimeOffset? StartAt, DateTimeOffset? DoneAt);

public sealed record MoreTimeRequest
{
    [Range(1, 60)]
    public int Minutes { get; init; }
}

// TaskOrder: việc đang nằm trên bếp này, dùng khi bấm "Nấu thêm". NextTaskOrder: việc sẽ bấm "Xong" tiếp theo.
// RemainingMinutes: chỉ có khi bếp đang tắt, bật lại thì nấu thêm mấy phút
public sealed record PotDto(int TaskOrder, int? RemainingMinutes, int Burner, string RecipeId, string RecipeName, int HeatLevel, DateTimeOffset ReadyAt,
    DateTimeOffset DeadlineAt, int? NextTaskOrder, string State, string Message);

// Lời nhắc trong lúc chờ. App đặt chuông ở giờ At
public sealed record ReminderDto(int TaskOrder, string RecipeName, int? Burner, DateTimeOffset At, string Text);

public sealed record SessionGuideDto(int? CurrentTaskOrder, int? NextTaskOrder, DateTimeOffset? NextAt,
    string Message, List<PotDto> Pots, List<CookGuideDto> Cooks, List<ReminderDto> Reminders, bool NeedsReturn);   // các trường đầu là của người số 1

// Việc của từng người. WaitingForTaskOrder: phải đợi người kia làm xong việc này
public sealed record CookGuideDto(int Cook, int? CurrentTaskOrder, int? NextTaskOrder, DateTimeOffset? NextAt,
    int? WaitingForTaskOrder, string Message);

public sealed record CookingSessionResponse(Guid SessionId, string Status, string Mode, bool Together, int Burners, int Cooks,
    int TotalMinutes, int DelayMinutes, DateTimeOffset ServerTime, DateTimeOffset? StartedAt, DateTimeOffset? ExpectedFinishAt,
    DateTimeOffset? FinishedAt, List<SessionRecipeDto> Recipes, List<SessionIngredientDto> Ingredients,
    List<SessionTaskDto> Tasks, SessionGuideDto? Guide);
