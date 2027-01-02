using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Models;

// Bảng nối nhiều - nhiều: bước nào dùng kỹ thuật nào
[PrimaryKey(nameof(RecipeId), nameof(StepOrder), nameof(TechniqueId))]
public class RecipeStepTechnique
{
    [MaxLength(80)]
    public string RecipeId { get; set; } = string.Empty;

    public int StepOrder { get; set; }

    [MaxLength(64)]
    public string TechniqueId { get; set; } = string.Empty;

    [ForeignKey($"{nameof(RecipeId)},{nameof(StepOrder)}")]
    public RecipeStep Step { get; set; } = null!;

    [ForeignKey(nameof(TechniqueId))]
    public Technique Technique { get; set; } = null!;
}
