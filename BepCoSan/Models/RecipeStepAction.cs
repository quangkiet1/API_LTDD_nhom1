using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Models;

// Việc nhỏ trong một bước. Ví dụ bước "Sơ chế rau" có: nhặt, rửa 3 lần nước, cắt khúc
[PrimaryKey(nameof(RecipeId), nameof(StepOrder), nameof(SortOrder))]
public class RecipeStepAction
{
    [MaxLength(80)]
    public string RecipeId { get; set; } = string.Empty;
    public int StepOrder { get; set; }
    public int SortOrder { get; set; }
    [Required]
    [MaxLength(500)]
    public string Content { get; set; } = string.Empty;   // {ca_chua, thom} = tên nguyên liệu, bỏ thứ nào thì mất tên thứ đó
    [MaxLength(200)]
    public string? DoneSign { get; set; }
    [MaxLength(64)]
    public string? NeedsIngredientId { get; set; }   // bỏ nguyên liệu này thì việc này cũng mất

    public RecipeStep Step { get; set; } = null!;
    public RecipeIngredient? NeedsIngredient { get; set; }
}
