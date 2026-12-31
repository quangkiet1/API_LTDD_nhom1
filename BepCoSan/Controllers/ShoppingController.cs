using BepCoSan.Authentication;
using BepCoSan.Dtos;
using BepCoSan.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BepCoSan.Controllers;

[ApiController, Authorize, Route("api/shopping")]
[ProducesResponseType(401)]
[ProducesResponseType(503)]
public class ShoppingController(IShoppingService shopping) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<ShoppingItemResponse>>(200)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var id = User.GetUserId();
        if (id is null) return Unauthorized();
        return Ok(await shopping.GetAsync(id.Value, cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType<ShoppingItemResponse>(201)]
    [ProducesResponseType<ShoppingItemResponse>(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> Add(ShoppingItemRequest request, CancellationToken cancellationToken)
    {
        var id = User.GetUserId();
        if (id is null) return Unauthorized();
        var result = await shopping.UpsertAsync(id.Value, request, cancellationToken);
        return StatusCode(result.Created ? 201 : 200, result.Item);
    }

    [HttpPut("{ingredientId}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> Update(string ingredientId, QuantityRequest request, CancellationToken cancellationToken)
    {
        var id = User.GetUserId();
        if (id is null) return Unauthorized();
        await shopping.UpdateAsync(id.Value, ingredientId, request.Quantity, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{ingredientId}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> Delete(string ingredientId, CancellationToken cancellationToken)
    {
        var id = User.GetUserId();
        if (id is null) return Unauthorized();
        await shopping.DeleteAsync(id.Value, ingredientId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{ingredientId}/bought")]
    [ProducesResponseType<BoughtShoppingItemResponse>(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Bought(string ingredientId, QuantityRequest request, CancellationToken cancellationToken)
    {
        var id = User.GetUserId();
        if (id is null) return Unauthorized();
        return Ok(await shopping.BoughtAsync(id.Value, ingredientId, request.Quantity, cancellationToken));
    }
}
