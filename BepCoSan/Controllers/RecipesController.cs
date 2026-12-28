using BepCoSan.Dtos;
using BepCoSan.Models;
using BepCoSan.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace BepCoSan.Controllers;

[ApiController]
[Route("api/recipes")]
public class RecipesController : ControllerBase
{
    private readonly IRecipeRepository _recipes;

    public RecipesController(IRecipeRepository recipes)
    {
        _recipes = recipes;
    }

    [HttpGet]
    public async Task<ActionResult<List<Recipe>>> GetAll()
    {
        var recipes = await _recipes.GetAllAsync();
        return Ok(recipes);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<RecipeDetailDto>> GetById(string id)
    {
        var recipe = await _recipes.GetByIdAsync(id);

        if (recipe is null)
        {
            return NotFound();
        }

        return Ok(recipe);
    }
}