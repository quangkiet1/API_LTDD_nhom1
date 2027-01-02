namespace BepCoSan.Dtos;

// IsAvailable = false: món đã bị xóa, không nấu lại được
public sealed record HistoryRecipeDto(string RecipeId, string Name, string? ImageAsset, int Servings, bool IsAvailable);

// Source: session = nấu theo hướng dẫn, quick = bấm "đã nấu"
public sealed record HistoryItemDto(Guid Id, string Source, DateTimeOffset CookedAt, string? Mode, int? Minutes,
    List<HistoryRecipeDto> Recipes);

public sealed record HistoryPageDto(int Page, int PageSize, int Total, List<HistoryItemDto> Items);
