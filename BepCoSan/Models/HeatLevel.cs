using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BepCoSan.Models;

// Quy chuẩn mức lửa: 0 tắt, 1 nhỏ, 2 vừa, 3 lớn
public class HeatLevel
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int Level { get; set; }

    [Required]
    [MaxLength(30)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string WaterSign { get; set; } = string.Empty;   // nhìn nồi nước để nhận ra mức lửa

    [MaxLength(100)]
    public string? ImageAsset { get; set; }
}
