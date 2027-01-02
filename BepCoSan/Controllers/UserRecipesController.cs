using BepCoSan.Authentication;
using BepCoSan.Dtos;
using BepCoSan.Repositories;
using BepCoSan.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BepCoSan.Controllers;

[ApiController, Authorize, Route("api/recipes")]
[ProducesResponseType(401)]
public class UserRecipesController(IUserRecipeService service, IRecipeRepository recipes) : ControllerBase
{
    [HttpPost]
    [EndpointSummary("Khách tự thêm món, chỉ mình thấy")]
    [ProducesResponseType<RecipeDetailDto>(201)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> Create(SaveRecipeRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();
        var id = await service.CreateAsync(userId.Value, request, cancellationToken);
        return StatusCode(201, await recipes.GetByIdAsync(id, userId));
    }

    [HttpPut("{id}")]
    [EndpointSummary("Sửa món của mình")]
    [ProducesResponseType<RecipeDetailDto>(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Update(string id, SaveRecipeRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();
        await service.UpdateAsync(userId.Value, id, request, cancellationToken);
        return Ok(await recipes.GetByIdAsync(id, userId));
    }

    [HttpDelete("{id}")]
    [EndpointSummary("Xóa món của mình")]
    [ProducesResponseType(204)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();
        await service.DeleteAsync(userId.Value, id, cancellationToken);
        return NoContent();
    }
}
