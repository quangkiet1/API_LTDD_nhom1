namespace BepCoSan.Services;

public sealed class InventoryException(int status, string code, string message) : Exception(message)
{
    public int Status { get; } = status;
    public string Code { get; } = code;
}

public static class QuantityRules
{
    public const decimal Maximum = 99999999.99m;
    public static void RequirePositive(decimal quantity)
    {
        if (quantity <= 0 || quantity > Maximum || decimal.Round(quantity, 2) != quantity)
            throw new InventoryException(400, "invalid_quantity", "Số lượng phải >0, <=99999999.99 và có tối đa 2 chữ số thập phân.");
    }
}
