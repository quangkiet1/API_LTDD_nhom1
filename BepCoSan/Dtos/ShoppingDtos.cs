using System.ComponentModel.DataAnnotations;

namespace BepCoSan.Dtos;

/// <summary>Số cần mua mong muốn; gửi lại sẽ thay thế, không cộng dồn.</summary>
public sealed record ShoppingItemRequest
{
    [Required, StringLength(64)]
    public string IngredientId { get; init; } = string.Empty;
    public decimal Quantity { get; init; }
}

/// <summary>Số lượng mới hoặc số thực mua, cùng đơn vị với danh mục.</summary>
public sealed record QuantityRequest
{
    public decimal Quantity { get; init; }
}

// KeepRemaining = true: mua chưa đủ thì giữ lại phần còn thiếu
public sealed record BoughtRequest
{
    public decimal Quantity { get; init; }
    public bool KeepRemaining { get; init; }
    public DateOnly? ExpiryDate { get; init; }   // hạn dùng của đồ vừa mua
}

/// <summary>Một mục đi chợ của tài khoản hiện tại.</summary>
public sealed record ShoppingItemResponse(string IngredientId, string Name, string Unit, decimal Quantity);

/// <summary>Kết quả mua hàng đã cộng tồn và xóa mục đi chợ trong cùng giao dịch.</summary>
public sealed record BoughtShoppingItemResponse(string IngredientId, decimal PurchasedQuantity,
    decimal AvailableQuantity, bool ShoppingItemRemoved, decimal RemainingQuantity,
    decimal DiscardedQuantity);   // số đồ cũ hết hạn đã bỏ khỏi tủ
