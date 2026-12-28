using System.ComponentModel.DataAnnotations;

namespace BepCoSan.Models;

public class Ingredient
{
    [Key]
    [MaxLength(64)]
    public string IngredientId { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string Group { get; set; } = string.Empty;

    [Required]
    [MaxLength(10)]
    public string Unit { get; set; } = string.Empty;
}