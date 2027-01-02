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

    public int? ActiveFast { get; set; }    // phút tay bận khi nấu nhanh
    public int? ActiveSlow { get; set; }    // phút tay bận khi nấu chậm
    public int? WaitMinutes { get; set; }   // phút chờ chín
    public int? HeatLevel { get; set; }     // null = không dùng bếp, 0 = tắt bếp
    public int? HoldMinutes { get; set; }   // chín rồi để thêm được bao lâu

    [MaxLength(200)]
    public string? DoneSign { get; set; }

    public int? RemindEvery { get; set; }   // trong lúc chờ, cứ mấy phút thì nhắc một lần. Kho 18 phút, nhắc mỗi 9 phút là nhắc 1 lần
    [MaxLength(200)]
    public string? RemindText { get; set; }   // nhắc làm gì, ví dụ "Lật cá một lần thật nhẹ."

    public bool CanOverlapPrevious { get; set; }   // true = không cần đợi bước trước xong
    public bool ScalesWithServings { get; set; }   // true = nhiều người ăn thì bước này lâu hơn

    [ForeignKey(nameof(HeatLevel))]
    public HeatLevel? Heat { get; set; }

    public List<RecipeStepTechnique> Techniques { get; set; } = [];
    public List<RecipeStepAction> Actions { get; set; } = [];   // có thì Content là tên bước, không có thì Content là cả câu hướng dẫn
    public List<RecipeStepIngredient> Ingredients { get; set; } = [];

    [ForeignKey(nameof(RecipeId))]
    public Recipe Recipe { get; set; } = null!;
}