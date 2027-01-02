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
    public DateTimeOffset? StartedAt { get; set; }   // giờ app giao việc này, để biết người nấu có quên bấm "Xong" không
    public DateTimeOffset? DoneAt { get; set; }   // giờ bấm "Xong"

    public DateTimeOffset? WaitFrom { get; set; }   // nồi bắt đầu chờ từ lúc nào. Tắt bếp bao lâu thì dời đi bấy lâu
    public DateTimeOffset? ReadyAt { get; set; }   // giờ chín. Bấm "Nấu thêm" thì lùi giờ này
    public DateTimeOffset? HeatOffAt { get; set; }   // khác null = bếp đang tắt vì người nấu đi vắng, đồng hồ của nồi dừng lại

    public CookingSession Session { get; set; } = null!;
    public RecipeStep Step { get; set; } = null!;
}
