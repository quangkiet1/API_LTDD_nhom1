using System.ComponentModel.DataAnnotations;

namespace BepCoSan.Models;

public class Recipe
{
    [Key]
    [MaxLength(80)]
    public string RecipeId { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string Category { get; set; } = string.Empty;

    [Range(1, 600)]
    public int CookTimeMinutes { get; set; }

    [Range(1, 20)]
    public int Servings { get; set; }

    [MaxLength(20)]
    public string? Difficulty { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }

    [MaxLength(100)]
    public string? ImageAsset { get; set; }

    public Guid? OwnerId { get; set; }   // null = món có sẵn, khác null = món do khách thêm
    public DateTimeOffset? DeletedAt { get; set; }   // xóa mềm, để lịch sử nấu vẫn còn tên món

    public User? Owner { get; set; }
}