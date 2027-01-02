using BepCoSan.Dtos;

namespace BepCoSan.Services;

public interface IAuthService
{
    Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    Task<LoginResponse?> RefreshAsync(string refreshToken, CancellationToken cancellationToken);
    Task LogoutAsync(string refreshToken, CancellationToken cancellationToken);
    Task<RegisterResponse?> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken);
}
