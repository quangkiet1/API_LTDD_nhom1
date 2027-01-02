using System.ComponentModel.DataAnnotations;

namespace BepCoSan.Models;

// Chỉ số của nấu nhanh và nấu chậm. Sửa trong database là đổi cách tính giờ, không phải sửa code
public class CookingModeSetting
{
    [Key]
    [MaxLength(10)]
    public string Mode { get; set; } = string.Empty;   // fast hoặc slow

    [Required]
    [MaxLength(30)]
    public string Name { get; set; } = string.Empty;

    public int PercentPerServing { get; set; }   // thêm 1 người thì cộng bao nhiêu %, bớt 1 người thì trừ
    public int MinPercent { get; set; }          // trừ tối đa còn bao nhiêu %
    public bool PrepFirst { get; set; }          // sơ chế hết rồi mới bật bếp
    public int RestMinutes { get; set; }         // nghỉ mấy phút khi đổi món
}
