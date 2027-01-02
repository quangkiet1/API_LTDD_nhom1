using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Models;

// Bảng nối nhiều - nhiều: tài khoản nào thích món nào
[PrimaryKey(nameof(UserId), nameof(RecipeId))]
public class FavoriteRecipe
{
    public Guid UserId { get; set; }

    [MaxLength(80)]
    public string RecipeId { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public User User { get; set; } = null!;
    public Recipe Recipe { get; set; } = null!;
}
