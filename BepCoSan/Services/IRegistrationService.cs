using BepCoSan.Dtos;

namespace BepCoSan.Services;

public interface IRegistrationService
{
    // Null means the normalized email is already registered.
    Task<RegisterResponse?> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);
}
