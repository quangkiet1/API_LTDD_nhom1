using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using BepCoSan.Authentication;
using BepCoSan.Data;
using BepCoSan.Dtos;
using BepCoSan.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace BepCoSan.Services;

public sealed class AuthService : IAuthService
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly JwtOptions _jwt;

    public AuthService(AppDbContext db, IPasswordHasher<User> passwordHasher, IOptions<JwtOptions> jwt)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _jwt = jwt.Value;
    }

    public async Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var user = await _db.Users.SingleOrDefaultAsync(
            user => user.NormalizedEmail == normalizedEmail, cancellationToken);

        if (user is null)
        {
            return null;
        }

        var verification = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (verification == PasswordVerificationResult.Failed)
        {
            return null;
        }

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
            await _db.SaveChangesAsync(cancellationToken);
        }

        var now = DateTimeOffset.UtcNow;
        await _db.RefreshTokens.Where(t => t.UserId == user.UserId && t.ExpiresAt <= now).ExecuteDeleteAsync(cancellationToken);
        var refreshToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var session = new RefreshToken
        {
            TokenHash = Hash(refreshToken), UserId = user.UserId, CreatedAt = now, ExpiresAt = now.AddDays(_jwt.RefreshTokenDays)
        };
        _db.RefreshTokens.Add(session);
        await _db.SaveChangesAsync(cancellationToken);
        return CreateResponse(user.UserId, refreshToken, session.ExpiresAt);
    }

    // Tự đăng nhập khi mở app. Nhận: refresh token đã lưu trên máy.
    // Trả: access token mới và dời hạn đăng nhập thêm 90 ngày, null nếu đã hết hạn hoặc đã đăng xuất.
    public async Task<LoginResponse?> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var hash = Hash(refreshToken);
        var now = DateTimeOffset.UtcNow;
        var userId = await _db.RefreshTokens.Where(t => t.TokenHash == hash && t.ExpiresAt > now)
            .Select(t => (Guid?)t.UserId).SingleOrDefaultAsync(cancellationToken);
        if (userId is null) return null;

        var expiresAt = now.AddDays(_jwt.RefreshTokenDays);
        var updated = await _db.RefreshTokens.Where(t => t.TokenHash == hash)
            .ExecuteUpdateAsync(set => set.SetProperty(t => t.ExpiresAt, expiresAt), cancellationToken);
        return updated == 0 ? null : CreateResponse(userId.Value, refreshToken, expiresAt);
    }

    // Đăng xuất: xóa phiên của máy này
    public Task LogoutAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var hash = Hash(refreshToken);
        return _db.RefreshTokens.Where(t => t.TokenHash == hash).ExecuteDeleteAsync(cancellationToken);
    }

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private LoginResponse CreateResponse(Guid userId, string refreshToken, DateTimeOffset refreshExpiresAt)
    {
        var now = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        var expiresAt = now.AddMinutes(_jwt.AccessTokenMinutes);
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.SigningKey));
        var token = new JwtSecurityToken(
            issuer: _jwt.Issuer,
            audience: _jwt.Audience,
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            ],
            notBefore: now.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256));

        return new LoginResponse(new JwtSecurityTokenHandler().WriteToken(token), expiresAt, refreshToken, refreshExpiresAt);
    }

    public async Task<RegisterResponse?> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await _db.Users
            .AsNoTracking()
            .Where(user => user.UserId == userId)
            .Select(user => new RegisterResponse(user.UserId, user.DisplayName, user.Email))
            .SingleOrDefaultAsync(cancellationToken);
    }
}
