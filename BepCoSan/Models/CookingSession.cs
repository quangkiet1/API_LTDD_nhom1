using System.ComponentModel.DataAnnotations;

namespace BepCoSan.Models;

// Một buổi nấu của một tài khoản
public class CookingSession
{
    [Key]
    public Guid SessionId { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    public bool Together { get; set; }   // true = xen kẽ nhiều món, false = từng món

    [Required]
    [MaxLength(10)]
    public string Mode { get; set; } = CookingModes.Slow;

    public int Burners { get; set; }
    public int Cooks { get; set; } = 1;   // mấy người nấu

    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = SessionStatus.Preparing;

    public int TotalMinutes { get; set; }

    public int DelayMinutes { get; set; }   // đang trễ bao nhiêu phút so với lịch

    public DateTimeOffset? BusyUntil { get; set; }   // khác null khi người nấu báo bận
    public int BusyDelay { get; set; }   // lần bận này làm lịch lùi mấy phút, để về sớm thì kéo lịch lại

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }

    public User User { get; set; } = null!;
    public List<CookingSessionRecipe> Recipes { get; set; } = [];
    public List<CookingSessionIngredient> Ingredients { get; set; } = [];
    public List<CookingTask> Tasks { get; set; } = [];
}

public static class CookingModes
{
    public const string Fast = "fast";
    public const string Slow = "slow";
}

public static class SessionStatus
{
    public const string Preparing = "preparing";
    public const string Cooking = "cooking";
    public const string Done = "done";
    public const string Cancelled = "cancelled";
}
