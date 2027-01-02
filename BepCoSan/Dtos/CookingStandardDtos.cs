namespace BepCoSan.Dtos;

public sealed record HeatLevelDto(int Level, string Name, string WaterSign, string? ImageAsset);

public sealed record TechniqueDto(string TechniqueId, string Name, string Group, string? Size,
    string Description, string? ImageAsset);
