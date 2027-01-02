using BepCoSan.Data;
using BepCoSan.Dtos;
using BepCoSan.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Controllers;

[ApiController]
[Route("api")]
public class CookingStandardsController : ControllerBase
{
    private readonly AppDbContext _db;

    public CookingStandardsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("heat-levels")]
    [EndpointSummary("Bốn mức lửa, dấu hiệu nhận biết và hình")]
    public async Task<ActionResult<List<HeatLevelDto>>> GetHeatLevels(CancellationToken cancellationToken)
    {
        return await _db.HeatLevels.AsNoTracking().OrderBy(h => h.Level)
            .Select(h => new HeatLevelDto(h.Level, h.Name, h.WaterSign, h.ImageAsset))
            .ToListAsync(cancellationToken);
    }

    [HttpGet("cooking-modes")]
    [EndpointSummary("Chỉ số của nấu nhanh và nấu chậm")]
    public async Task<ActionResult<List<CookingModeSetting>>> GetCookingModes(CancellationToken cancellationToken)
    {
        return await _db.CookingModeSettings.AsNoTracking().OrderBy(m => m.Mode).ToListAsync(cancellationToken);
    }

    [HttpGet("techniques")]
    [EndpointSummary("Từ điển kỹ thuật: cắt thái, nấu, nêm")]
    public async Task<ActionResult<List<TechniqueDto>>> GetTechniques(CancellationToken cancellationToken)
    {
        return await _db.Techniques.AsNoTracking().OrderBy(t => t.Group).ThenBy(t => t.Name)
            .Select(t => new TechniqueDto(t.TechniqueId, t.Name, t.Group, t.Size, t.Description, t.ImageAsset))
            .ToListAsync(cancellationToken);
    }
}
