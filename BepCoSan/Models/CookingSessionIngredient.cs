using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Models;

// Nguyên liệu phải soạn cho buổi nấu
[PrimaryKey(nameof(SessionId), nameof(RecipeId), nameof(IngredientId))]
public class CookingSessionIngredient
{
    public Guid SessionId { get; set; }

    [MaxLength(80)]
    public string RecipeId { get; set; } = string.Empty;

    [MaxLength(64)]
    public string IngredientId { get; set; } = string.Empty;   // theo công thức

    [MaxLength(64)]
    public string UsedIngredientId { get; set; } = string.Empty;   // dùng thật, khác IngredientId khi thay thế

    [Precision(10, 2)]
    public decimal Quantity { get; set; }   // đã nhân theo số người

    public bool IsSkipped { get; set; }
    public bool IsUnused { get; set; }   // không bỏ, nhưng việc dùng nó đã mất theo đồ khác. Ví dụ bỏ cá thì không cần muối chà cá
    public bool IsPrepared { get; set; }

    [Precision(10, 2)]
    public decimal HeldQuantity { get; set; }   // đã lấy khỏi tủ để dành cho món này. Nấu xong hoặc hủy thì về 0

    public DateOnly? HeldExpiryDate { get; set; }   // hạn của phần đang giữ, để lúc hủy trả lại đúng hạn

    [NotMapped]
    public bool IsNeeded => !IsSkipped && !IsUnused;

    public CookingSession Session { get; set; } = null!;
    public Ingredient Ingredient { get; set; } = null!;
    public Ingredient UsedIngredient { get; set; } = null!;
}
