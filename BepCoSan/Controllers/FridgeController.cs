using System.Security.Claims;
using BepCoSan.Data;
using BepCoSan.Dtos;
using BepCoSan.Models;
using BepCoSan.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Controllers;

[ApiController]
[Authorize]
[Route("api/fridge")]
public class FridgeController : ControllerBase
{
    private const string InvalidQuantityMessage =
        "Số lượng phải lớn hơn 0, không vượt quá 99999999.99 và có tối đa 2 chữ số thập phân.";

    private readonly AppDbContext _db;

    public FridgeController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var items = await _db.FridgeItems
            .AsNoTracking()
            .Where(item => item.UserId == userId)
            .OrderBy(item => item.Ingredient.Name)
            .Select(item => new
            {
                item.IngredientId,
                Name = item.Ingredient.Name,
                Unit = item.Ingredient.Unit,
                item.Quantity,
                item.NearestExpiryDate,
                // Phần đã lấy ra cho buổi nấu đang dở, không nằm trong Quantity
                HeldQuantity = _db.CookingSessionIngredients
                    .Where(h => h.Session.UserId == userId && h.UsedIngredientId == item.IngredientId).Sum(h => h.HeldQuantity)
            })
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    [HttpPost]
    public async Task<IActionResult> Add(
        AddFridgeItemRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        if (!IsValidQuantity(request.Quantity))
        {
            return BadRequest(new { message = InvalidQuantityMessage });
        }

        var ingredientId = request.IngredientId.Trim();
        var ingredient = await _db.Ingredients
            .AsNoTracking()
            .SingleOrDefaultAsync(i => i.IngredientId == ingredientId, cancellationToken);

        if (ingredient is null)
        {
            return NotFound(new { message = "Nguyên liệu không có trong danh mục." });
        }

        await using var transaction = await InventoryTransaction.BeginAsync(_db, userId, cancellationToken);
        // Đồ đã dùng hết (còn 0) thì ghi đè, không báo trùng
        var item = await _db.FridgeItems.SingleOrDefaultAsync(
            f => f.UserId == userId && f.IngredientId == ingredient.IngredientId && f.Quantity == 0, cancellationToken);
        if (item is null)
        {
            item = new FridgeItem { UserId = userId, IngredientId = ingredient.IngredientId };
            _db.FridgeItems.Add(item);
        }
        item.Quantity = request.Quantity;
        item.NearestExpiryDate = request.NearestExpiryDate;
        item.UpdatedAt = DateTimeOffset.UtcNow;

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Conflict(new { message = "Nguyên liệu này đã có trong tủ." });
        }

        return StatusCode(201, new
        {
            item.IngredientId,
            Name = ingredient.Name,
            Unit = ingredient.Unit,
            item.Quantity,
            item.NearestExpiryDate
        });
    }

    [HttpPut("{ingredientId}")]
    public async Task<IActionResult> Update(
        string ingredientId,
        UpdateFridgeItemRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        if (!IsValidQuantity(request.Quantity))
        {
            return BadRequest(new { message = InvalidQuantityMessage });
        }

        await using var transaction = await InventoryTransaction.BeginAsync(_db, userId, cancellationToken);
        var item = await _db.FridgeItems.SingleOrDefaultAsync(
            item => item.UserId == userId && item.IngredientId == ingredientId,
            cancellationToken);

        if (item is null)
        {
            return NotFound(new { message = "Nguyên liệu chưa có trong tủ lạnh." });
        }

        item.Quantity = request.Quantity;
        item.NearestExpiryDate = request.NearestExpiryDate;
        item.UpdatedAt = DateTimeOffset.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("{ingredientId}")]
    public async Task<IActionResult> Delete(
    string ingredientId,
    CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        await using var transaction = await InventoryTransaction.BeginAsync(_db, userId, cancellationToken);
        var item = await _db.FridgeItems.SingleOrDefaultAsync(
            item => item.UserId == userId && item.IngredientId == ingredientId,
            cancellationToken);

        if (item is null)
        {
            return NotFound(new { message = "Nguyên liệu chưa có trong tủ lạnh." });
        }

        _db.FridgeItems.Remove(item);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return NoContent();
    }

    private bool TryGetUserId(out Guid userId)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        return Guid.TryParse(userIdValue, out userId) && userId != Guid.Empty;
    }

    private static bool IsValidQuantity(decimal quantity)
    {
        return quantity > 0
            && quantity <= 99999999.99m
            && decimal.Round(quantity, 2) == quantity;
    }
}
