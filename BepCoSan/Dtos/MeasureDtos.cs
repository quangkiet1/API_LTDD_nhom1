namespace BepCoSan.Dtos;

public sealed record MeasureDto(string MeasureId, string Name, string Description, decimal Step, string? ImageAsset);

// BaseQuantity: 1 đơn vị này bằng bao nhiêu g, ml hoặc quả
public sealed record IngredientMeasureDto(string MeasureId, string Name, decimal BaseQuantity, decimal Step);

public sealed record IngredientDto(string IngredientId, string Name, string Group, string Unit, List<IngredientMeasureDto> Measures);

// Lượng viết cho dễ hiểu. Text để hiện chữ, Parts để vẽ hình muỗng, vá
public sealed record EasyAmountDto(string Text, bool IsApproximate, List<EasyPartDto> Parts);

public sealed record EasyPartDto(string MeasureId, string Name, decimal Quantity, string? ImageAsset);
