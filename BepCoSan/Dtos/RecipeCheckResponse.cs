namespace BepCoSan.Dtos;

/// <summary>Định lượng cần, có và thiếu theo đơn vị của danh mục nguyên liệu.</summary>
public sealed record IngredientCheckResponse(string IngredientId, string Name, string Unit,
    decimal RequiredQuantity, decimal AvailableQuantity, decimal MissingQuantity, bool IsEnough, bool IsOptional, decimal ExpiredQuantity);

/// <summary>Kết quả đối chiếu tủ hiện tại; không giữ chỗ hoặc trừ tồn.</summary>
public sealed record RecipeCheckResponse(string RecipeId, bool HasIngredientData, bool IsEnough,
    List<IngredientCheckResponse> Ingredients, string? Code = null, string? Message = null)
{
    // Chỉ thiếu thành phần phụ, bỏ ra là nấu được
    public bool CanCook => HasIngredientData && Code is null && Ingredients.All(i => i.IsEnough || i.IsOptional);
}
