using System.ComponentModel.DataAnnotations;

namespace BepCoSan.Dtos;

/// <summary>Email và mật khẩu dùng để đăng nhập.</summary>
public sealed record LoginRequest
{
    private string _email = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập email.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(254)]
    public string Email
    {
        get => _email;
        init => _email = value?.Trim() ?? string.Empty;
    }

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    [StringLength(128)]
    public string Password { get; init; } = string.Empty;
}
