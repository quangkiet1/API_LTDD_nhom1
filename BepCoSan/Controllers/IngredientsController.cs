using BepCoSan.Data;
using BepCoSan.Dtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Controllers;

[ApiController]
[Route("api/ingredients")]
public class IngredientsController : ControllerBase
{
    private readonly AppDbContext _db;

    public IngredientsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<IngredientDto>>> GetAll()
    {
        return await _db.Ingredients
            .AsNoTracking()
            .Select(i => new IngredientDto(i.IngredientId, i.Name, i.Group, i.Unit,
                _db.IngredientMeasures.Where(m => m.IngredientId == i.IngredientId).OrderBy(m => m.BaseQuantity)
                    .Select(m => new IngredientMeasureDto(m.MeasureId, m.Measure.Name, m.BaseQuantity, m.Measure.Step)).ToList()))
            .ToListAsync();
    }
}