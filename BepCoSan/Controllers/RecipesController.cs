using System.ComponentModel.DataAnnotations;
using BepCoSan.Dtos;
using BepCoSan.Models;
using BepCoSan.Repositories;
using BepCoSan.Authentication;
using BepCoSan.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BepCoSan.Controllers;

[ApiController]
[Route("api/recipes")]
public class RecipesController : ControllerBase
{
    private readonly IRecipeRepository _recipes;
    private readonly IRecipeStockService _stock;
    private readonly IRecipeCookingService _cooking;

    public RecipesController(IRecipeRepository recipes, IRecipeStockService stock, IRecipeCookingService cooking)
    {
        _recipes = recipes;
        _stock = stock;
        _cooking = cooking;
    }

    [HttpGet]
    public async Task<ActionResult<List<RecipeListItemDto>>> GetAll()
    {
        var recipes = await _recipes.GetAllAsync(User.GetUserId());
        return Ok(recipes);
    }

    [HttpGet("suggestions")]
    [Authorize]
    [EndpointSummary("Gợi ý món nấu được từ đồ trong tủ")]
    [ProducesResponseType<List<RecipeSuggestionDto>>(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> Suggest([Range(1, 20)] int? servings, [FromQuery, MaxLength(20)] string[]? exclude, [FromServices] ISuggestionService suggestions, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();
        return Ok(await suggestions.GetAsync(userId.Value, servings, exclude, cancellationToken));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<RecipeDetailDto>> GetById(string id)
    {
        var recipe = await _recipes.GetByIdAsync(id, User.GetUserId());

        if (recipe is null)
        {
            return NotFound();
        }

        return Ok(recipe);
    }

    [HttpGet("{id}/check")]
    [Authorize]
    [EndpointSummary("Đối chiếu nguyên liệu với tủ của tài khoản hiện tại")]
    [ProducesResponseType<RecipeCheckResponse>(200)]
    [ProducesResponseType<RecipeCheckResponse>(409)]
    [ProducesResponseType(401)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<RecipeCheckResponse>> Check(string id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();
        var result = await _stock.CheckAsync(userId.Value, id, cancellationToken);
        if (result is null) return NotFound();
        return result.Code is null ? Ok(result) : Conflict(result);
    }

    [HttpPost("check-many")]
    [Authorize]
    [EndpointSummary("So tủ cho cả mâm: cộng nhu cầu các món rồi mới so")]
    [ProducesResponseType<MealCheckResponse>(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> CheckMany(MealRequest request, [FromServices] IMealService meals, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();
        return Ok(await meals.CheckAsync(userId.Value, request, cancellationToken));
    }

    [HttpPost("{id}/cooked")]
    [Authorize]
    [EndpointSummary("Xác nhận đã nấu, trừ tồn đúng một lần theo requestId")]
    [ProducesResponseType<CookedResponse>(200)]
    [ProducesResponseType<CookingConflictResponse>(409)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> Cooked(string id, CookRecipeRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();
        var result = await _cooking.CookAsync(userId.Value, id, request.RequestId, request.SkipIngredientIds, cancellationToken);
        if (result.Confirmation is not null) return Ok(result.Confirmation);
        var check = result.Check!;
        return Conflict(new CookingConflictResponse(check.Code ?? "insufficient_ingredients",
            check.Message ?? "Tủ không đủ nguyên liệu; chưa trừ tồn.", check));
    }
}
