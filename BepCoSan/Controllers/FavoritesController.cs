using BepCoSan.Authentication;
using BepCoSan.Data;
using BepCoSan.Dtos;
using BepCoSan.Models;
using BepCoSan.Repositories;
using BepCoSan.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Controllers;

[ApiController, Authorize, Route("api/favorites")]
[ProducesResponseType(401)]
public class FavoritesController(AppDbContext db, IRecipeRepository recipes, TimeProvider clock) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Các món yêu thích")]
    [ProducesResponseType<List<RecipeListItemDto>>(200)]
    public async Task<IActionResult> Get()
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();
        return Ok((await recipes.GetAllAsync(userId)).Where(r => r.IsFavorite));
    }

    [HttpPut("{recipeId}")]
    [EndpointSummary("Thêm vào yêu thích, gọi lại nhiều lần vẫn vậy")]
    [ProducesResponseType(204)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> Add(string recipeId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();
        await using var transaction = await InventoryTransaction.BeginAsync(db, userId.Value, cancellationToken);
        var id = await db.Recipes.VisibleTo(userId).Where(r => r.RecipeId == recipeId.Trim())
            .Select(r => r.RecipeId).SingleOrDefaultAsync(cancellationToken)
            ?? throw new InventoryException(404, "recipe_not_found", "Món không tồn tại.");
        if (!await db.FavoriteRecipes.AnyAsync(f => f.UserId == userId && f.RecipeId == id, cancellationToken))
        {
            db.FavoriteRecipes.Add(new FavoriteRecipe { UserId = userId.Value, RecipeId = id, CreatedAt = clock.GetUtcNow() });
            await db.SaveChangesAsync(cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("{recipeId}")]
    [EndpointSummary("Bỏ yêu thích, gọi lại nhiều lần vẫn vậy")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Remove(string recipeId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();
        await db.FavoriteRecipes.Where(f => f.UserId == userId && f.RecipeId == recipeId.Trim()).ExecuteDeleteAsync(cancellationToken);
        return NoContent();
    }
}
