namespace BepCoSan.Dtos;

public sealed record MissingIngredientDto(string IngredientId, string Name, string Unit, decimal MissingQuantity, bool IsOptional);

// CanCook: chỉ thiếu thành phần phụ. ExpiringSoon: đồ trong tủ sắp hết hạn mà món này dùng được
public sealed record RecipeSuggestionDto(string RecipeId, string Name, string Category, int CookTimeMinutes, int Servings,
    string? ImageAsset, bool HasTiming, bool IsFavorite, bool IsEnough, bool CanCook, int MatchPercent,
    List<MissingIngredientDto> Missing, List<string> ExpiringSoon,
    List<string> SkipIngredientIds);   // đồ phụ cần bỏ, gửi nguyên danh sách này khi so tủ hoặc tạo buổi nấu
