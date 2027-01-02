using System.ComponentModel.DataAnnotations;

namespace BepCoSan.Models;

// Phiên đăng nhập lâu dài của một máy. Chỉ lưu mã băm, không lưu token gốc
public class RefreshToken
{
    [Key]
    [MaxLength(64)]
    public string TokenHash { get; set; } = string.Empty;

    public Guid UserId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }   // mỗi lần mở app được dời thêm

    public User User { get; set; } = null!;
}
