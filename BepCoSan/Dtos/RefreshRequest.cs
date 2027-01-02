using System.ComponentModel.DataAnnotations;

namespace BepCoSan.Dtos;

public sealed record RefreshRequest
{
    [Required, StringLength(128)]
    public string RefreshToken { get; init; } = string.Empty;
}
