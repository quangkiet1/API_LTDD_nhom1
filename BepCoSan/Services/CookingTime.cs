using BepCoSan.Models;

namespace BepCoSan.Services;

public static class CookingTime
{
    // Đổi số phút theo số người, dùng chỉ số của chế độ nhanh hoặc chậm trong database.
    // Ví dụ 10%/người, món gốc 4 người: nấu 6 người là 120%, nấu 2 người là 80%.
    public static int Scale(int minutes, int servings, int baseServings, CookingModeSetting setting)
    {
        if (minutes == 0) return 0;
        var percent = Math.Max(setting.MinPercent, 100 + setting.PercentPerServing * (servings - baseServings));
        return Math.Max(1, (int)Math.Ceiling(minutes * percent / 100.0));
    }
}
