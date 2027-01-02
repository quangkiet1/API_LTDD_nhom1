namespace BepCoSan.Dtos;

/// <summary>Access token và thời điểm hết hạn theo UTC.</summary>
public sealed record LoginResponse(string AccessToken, DateTimeOffset ExpiresAt,
    string RefreshToken, DateTimeOffset RefreshExpiresAt);
