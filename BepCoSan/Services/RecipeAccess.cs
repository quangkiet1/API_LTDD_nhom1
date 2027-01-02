using BepCoSan.Models;

namespace BepCoSan.Services;

public static class RecipeAccess
{
    // Chỉ lấy món có sẵn và món của chính người này, bỏ món đã xóa
    public static IQueryable<Recipe> VisibleTo(this IQueryable<Recipe> recipes, Guid? userId) =>
        recipes.Where(r => r.DeletedAt == null && (r.OwnerId == null || r.OwnerId == userId));
}
