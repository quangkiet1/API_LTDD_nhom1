using System.ComponentModel.DataAnnotations;

namespace BepCoSan.Models;

// Từ điển kỹ thuật: băm, thái lát, phi thơm, nêm nếm...
public class Technique
{
    [Key]
    [MaxLength(64)]
    public string TechniqueId { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(30)]
    public string Group { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? Size { get; set; }   // kích thước chuẩn, ví dụ "dày 3 mm"

    [MaxLength(100)]
    public string? EasySize { get; set; }   // so với vật quen thuộc, ví dụ "2 đốt ngón tay"

    [Required]
    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? ImageAsset { get; set; }
}
