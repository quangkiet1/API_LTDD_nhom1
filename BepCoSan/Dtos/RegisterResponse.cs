namespace BepCoSan.Dtos;

/// <summary>Thông tin công khai của tài khoản vừa đăng ký.</summary>
public sealed record RegisterResponse(Guid UserId, string DisplayName, string Email);
