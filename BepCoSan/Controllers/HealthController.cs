using Microsoft.AspNetCore.Mvc;

namespace BepCoSan.Controllers;

[ApiController]
[Route("api/health")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new { status = "ok", service = "BepCoSan" });
    }
}