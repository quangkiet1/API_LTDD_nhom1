using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Models;

// Một việc trong lịch nấu, ứng với một bước của công thức
[PrimaryKey(nameof(SessionId), nameof(TaskOrder))]
public class CookingTask
{
    public Guid SessionId { get; set; }
    public int TaskOrder { get; set; }

    [MaxLength(80)]
    public string RecipeId { get; set; } = string.Empty;
    public int StepOrder { get; set; }

    public int StartMinute { get; set; }   // phút thứ mấy kể từ lúc bắt đầu nấu

    public int ActiveMinutes { get; set; }   // phút tay bận
    public int WaitMinutes { get; set; }   // phút chờ chín

    public int? Burner { get; set; }   // bếp số mấy, null = không dùng bếp

    public int Cook { get; set; } = 1;   // giao cho người số mấy
    public DateTimeOffset? DoneAt { get; set; }   // giờ bấm "Xong"

    public CookingSession Session { get; set; } = null!;
    public RecipeStep Step { get; set; } = null!;
}
