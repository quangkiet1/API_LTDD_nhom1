using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using BepCoSan.Dtos;
using BepCoSan.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BepCoSan.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IRegistrationService _registration;
    private readonly IAuthService _auth;

    public AuthController(IRegistrationService registration, IAuthService auth)
    {
        _registration = registration;
        _auth = auth;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    [EndpointSummary("Đăng ký tài khoản")]
    [EndpointDescription("Tạo tài khoản bằng tên hiển thị, email và mật khẩu từ 8 đến 128 ký tự.")]
    [ProducesResponseType<RegisterResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RegisterResponse>> Register(
        RegisterRequest request, CancellationToken cancellationToken)
    {
        var user = await _registration.RegisterAsync(request, cancellationToken);
        if (user is null)
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Email đã được sử dụng."
            });
        }

        return StatusCode(StatusCodes.Status201Created, user);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EndpointSummary("Đăng nhập tài khoản")]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponse>> Login(
        LoginRequest request, CancellationToken cancellationToken)
    {
        var credentials = await _auth.LoginAsync(request, cancellationToken);
        if (credentials is null)
        {
            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Email hoặc mật khẩu không đúng."
            });
        }

        return Ok(credentials);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EndpointSummary("Tự đăng nhập bằng refresh token khi mở app hoặc khi access token hết hạn")]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponse>> Refresh(RefreshRequest request, CancellationToken cancellationToken)
    {
        var credentials = await _auth.RefreshAsync(request.RefreshToken, cancellationToken);
        if (credentials is null)
        {
            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Phiên đăng nhập đã hết hạn. Hãy đăng nhập lại."
            });
        }

        return Ok(credentials);
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    [EndpointSummary("Đăng xuất máy này")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(RefreshRequest request, CancellationToken cancellationToken)
    {
        await _auth.LogoutAsync(request.RefreshToken, cancellationToken);
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    [EndpointSummary("Xem tài khoản đang đăng nhập")]
    [ProducesResponseType<RegisterResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<RegisterResponse>> Me(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var userId))
        {
            return Unauthorized();
        }

        var user = await _auth.GetCurrentUserAsync(userId, cancellationToken);
        if (user is null)
        {
            return Unauthorized();
        }

        return Ok(user);
    }
}
