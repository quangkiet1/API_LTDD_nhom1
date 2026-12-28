using BepCoSan.Data;
using BepCoSan.Models;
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
    public async Task<ActionResult<List<Ingredient>>> GetAll()
    {
        return await _db.Ingredients
            .AsNoTracking()
            .ToListAsync();
    }
}