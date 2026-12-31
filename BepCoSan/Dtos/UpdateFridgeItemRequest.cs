namespace BepCoSan.Dtos;

public class UpdateFridgeItemRequest
{
    public decimal Quantity { get; set; }
    public DateOnly? NearestExpiryDate { get; set; }
}