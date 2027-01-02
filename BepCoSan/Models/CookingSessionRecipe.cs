using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Models;

// Món có trong buổi nấu
[PrimaryKey(nameof(SessionId), nameof(RecipeId))]
public class CookingSessionRecipe
{
    public Guid SessionId { get; set; }

    [MaxLength(80)]
    public string RecipeId { get; set; } = string.Empty;

    public int Servings { get; set; }

    public DateTimeOffset? FinishedAt { get; set; }   // khác null = đã xong và đã trừ tủ

    public CookingSession Session { get; set; } = null!;
    public Recipe Recipe { get; set; } = null!;
}
