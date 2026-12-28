using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Models;

[PrimaryKey(nameof(RecipeId), nameof(StepOrder))]
public class RecipeStep
{
    [MaxLength(80)]
    public string RecipeId { get; set; } = string.Empty;

    public int StepOrder { get; set; }

    [Required]
    [MaxLength(2000)]
    public string Content { get; set; } = string.Empty;

    [ForeignKey(nameof(RecipeId))]
    public Recipe Recipe { get; set; } = null!;
}