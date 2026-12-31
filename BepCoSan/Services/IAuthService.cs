using BepCoSan.Dtos;

namespace BepCoSan.Services;

public interface IAuthService
{
    Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    Task<RegisterResponse?> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken);
}
