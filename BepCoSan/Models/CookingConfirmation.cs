using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Models;

[PrimaryKey(nameof(UserId), nameof(RequestId))]
public class CookingConfirmation
{
    public Guid UserId { get; set; }
    public Guid RequestId { get; set; }
    [MaxLength(80)]
    public string RecipeId { get; set; } = string.Empty;
    public DateTimeOffset CookedAt { get; set; } = DateTimeOffset.UtcNow;
    public User User { get; set; } = null!;
    public Recipe Recipe { get; set; } = null!;
}
