using System.ComponentModel.DataAnnotations;

namespace BepCoSan.Dtos;

/// <summary>Định danh một lần xác nhận nấu; dùng lại cùng ID khi gửi lại.</summary>
public sealed record CookRecipeRequest
{
    [Required]
    public Guid RequestId { get; init; }

    public List<string>? SkipIngredientIds { get; init; }   // nguyên liệu không dùng, không trừ tủ
}

/// <summary>Xác nhận thành công hoặc bản phát lại của lần xác nhận đã lưu. NotUsed: đồ phụ tủ không đủ nên không trừ.</summary>
public sealed record CookedResponse(Guid RequestId, string RecipeId, DateTimeOffset CookedAt, bool IsReplay, List<string> NotUsed);

/// <summary>Lỗi nấu có kết quả đối chiếu đầy đủ, bao gồm định lượng còn thiếu.</summary>
public sealed record CookingConflictResponse(string Code, string Message, RecipeCheckResponse Check);
