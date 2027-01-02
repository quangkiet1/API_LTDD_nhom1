using System.ComponentModel.DataAnnotations;
using BepCoSan.Authentication;
using BepCoSan.Data;
using BepCoSan.Dtos;
using BepCoSan.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Controllers;

[ApiController, Authorize, Route("api/cooking-history")]
[ProducesResponseType(401)]
public class CookingHistoryController(AppDbContext db) : ControllerBase
{
    // Gộp buổi nấu đã xong và các lần bấm "đã nấu", mới nhất đứng đầu
    [HttpGet]
    [EndpointSummary("Lịch sử nấu, có chia trang")]
    [ProducesResponseType<HistoryPageDto>(200)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> Get([Range(1, 1000)] int page = 1, [Range(1, 50)] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();
        var sessions = db.CookingSessions.AsNoTracking().Where(s => s.UserId == userId && s.Status == SessionStatus.Done);
        var quick = db.CookingConfirmations.AsNoTracking().Where(c => c.UserId == userId);
        var total = await sessions.CountAsync(cancellationToken) + await quick.CountAsync(cancellationToken);

        // Mỗi nguồn chỉ đọc đủ tới trang đang xem
        var take = page * pageSize;
        var fromSessions = (await sessions.OrderByDescending(s => s.FinishedAt).ThenBy(s => s.SessionId).Take(take)
            .Include(s => s.Recipes).ThenInclude(r => r.Recipe).ToListAsync(cancellationToken))
            .Select(s => new HistoryItemDto(s.SessionId, "session", s.FinishedAt!.Value, s.Mode,
                (int)Math.Round((s.FinishedAt.Value - s.StartedAt!.Value).TotalMinutes),
                s.Recipes.OrderBy(r => r.Recipe.Name).Select(r => ToDto(r.Recipe, r.Servings)).ToList()));
        var fromQuick = (await quick.OrderByDescending(c => c.CookedAt).ThenBy(c => c.RequestId).Take(take)
            .Include(c => c.Recipe).ToListAsync(cancellationToken))
            .Select(c => new HistoryItemDto(c.RequestId, "quick", c.CookedAt, null, null, [ToDto(c.Recipe, c.Recipe.Servings)]));

        return Ok(new HistoryPageDto(page, pageSize, total, fromSessions.Concat(fromQuick)
            .OrderByDescending(h => h.CookedAt).ThenBy(h => h.Id).Skip(take - pageSize).Take(pageSize).ToList()));
    }

    private static HistoryRecipeDto ToDto(Recipe recipe, int servings) =>
        new(recipe.RecipeId, recipe.Name, recipe.ImageAsset, servings, recipe.DeletedAt is null);
}
