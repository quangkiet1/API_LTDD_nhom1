using BepCoSan.Authentication;
using BepCoSan.Dtos;
using BepCoSan.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BepCoSan.Controllers;

[ApiController, Authorize, Route("api/cooking-sessions")]
[ProducesResponseType<CookingSessionResponse>(200)]
[ProducesResponseType(401)]
[ProducesResponseType(404)]
public class CookingSessionsController(ICookingSessionService sessions) : ControllerBase
{
    [HttpPost]
    [EndpointSummary("Tạo buổi nấu: backend xếp lịch nhanh/chậm, một hay nhiều món, rồi lưu")]
    [ProducesResponseType<CookingSessionResponse>(201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Create(CreateCookingSessionRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();
        var session = await sessions.CreateAsync(userId.Value, request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = session.SessionId }, session);
    }

    [HttpGet("current")]
    [EndpointSummary("Buổi nấu đang dở, dùng khi mở lại app")]
    public async Task<IActionResult> GetCurrent(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();
        return Ok(await sessions.GetCurrentAsync(userId.Value, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [EndpointSummary("Xem buổi nấu và việc cần làm ngay")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();
        return Ok(await sessions.GetAsync(userId.Value, id, cancellationToken));
    }

    [HttpPut("{id:guid}/recipes/{recipeId}/ingredients/{ingredientId}")]
    [EndpointSummary("Đánh dấu đã soạn, bỏ qua hoặc thay thế một nguyên liệu")]
    [ProducesResponseType(409)]
    public async Task<IActionResult> UpdateIngredient(Guid id, string recipeId, string ingredientId,
        UpdateSessionIngredientRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();
        return Ok(await sessions.UpdateIngredientAsync(userId.Value, id, recipeId, ingredientId, request, cancellationToken));
    }

    [HttpPost("{id:guid}/start")]
    [EndpointSummary("Bật bếp: lấy đồ khỏi tủ, chia cho từng món. Chỉ được khi đã soạn đủ")]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Start(Guid id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();
        return Ok(await sessions.StartAsync(userId.Value, id, cancellationToken));
    }

    [HttpPut("{id:guid}/tasks/{taskOrder:int}/done")]
    [EndpointSummary("Xong một việc. Xong việc cuối của món thì phần đồ giữ cho món đó coi như đã dùng")]
    [ProducesResponseType(409)]
    public async Task<IActionResult> CompleteTask(Guid id, int taskOrder, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();
        return Ok(await sessions.CompleteTaskAsync(userId.Value, id, taskOrder, cancellationToken));
    }

    [HttpPost("{id:guid}/busy")]
    [EndpointSummary("Tôi đang bận: lùi lịch và báo nồi nào phải tắt bếp")]
    [ProducesResponseType(400)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Busy(Guid id, BusyRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();
        return Ok(await sessions.BusyAsync(userId.Value, id, request.Minutes, request.Cook, cancellationToken));
    }

    [HttpPost("{id:guid}/cancel")]
    [EndpointSummary("Hủy buổi nấu. Món chưa xong thì trả đồ lại tủ")]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();
        return Ok(await sessions.CancelAsync(userId.Value, id, cancellationToken));
    }
}
