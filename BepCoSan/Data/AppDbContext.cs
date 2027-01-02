using BepCoSan.Models;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Ingredient> Ingredients => Set<Ingredient>();
    public DbSet<Recipe> Recipes => Set<Recipe>();
    public DbSet<RecipeIngredient> RecipeIngredients => Set<RecipeIngredient>();
    public DbSet<RecipeStep> RecipeSteps => Set<RecipeStep>();
    public DbSet<User> Users => Set<User>();
    public DbSet<FridgeItem> FridgeItems => Set<FridgeItem>();
    public DbSet<ShoppingItem> ShoppingItems => Set<ShoppingItem>();
    public DbSet<CookingConfirmation> CookingConfirmations => Set<CookingConfirmation>();
    public DbSet<HeatLevel> HeatLevels => Set<HeatLevel>();
    public DbSet<Technique> Techniques => Set<Technique>();
    public DbSet<RecipeStepAction> RecipeStepActions => Set<RecipeStepAction>();
    public DbSet<RecipeStepTechnique> RecipeStepTechniques => Set<RecipeStepTechnique>();
    public DbSet<IngredientSubstitute> IngredientSubstitutes => Set<IngredientSubstitute>();
    public DbSet<CookingSession> CookingSessions => Set<CookingSession>();
    public DbSet<CookingSessionRecipe> CookingSessionRecipes => Set<CookingSessionRecipe>();
    public DbSet<CookingSessionIngredient> CookingSessionIngredients => Set<CookingSessionIngredient>();
    public DbSet<CookingTask> CookingTasks => Set<CookingTask>();
    public DbSet<RecipeStepIngredient> RecipeStepIngredients => Set<RecipeStepIngredient>();
    public DbSet<CookingModeSetting> CookingModeSettings => Set<CookingModeSetting>();
    public DbSet<FavoriteRecipe> FavoriteRecipes => Set<FavoriteRecipe>();
    public DbSet<Measure> Measures => Set<Measure>();
    public DbSet<IngredientMeasure> IngredientMeasures => Set<IngredientMeasure>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<CookingConfirmation>()
            .HasOne(c => c.Recipe).WithMany().HasForeignKey(c => c.RecipeId)
            .OnDelete(DeleteBehavior.Restrict);

        // Restrict = còn chỗ đang dùng thì không cho xóa. Cascade = xóa cha thì xóa luôn con
        modelBuilder.Entity<RecipeStep>()
            .HasOne(s => s.Heat).WithMany().HasForeignKey(s => s.HeatLevel)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<RecipeStepTechnique>()
            .HasOne(t => t.Technique).WithMany().HasForeignKey(t => t.TechniqueId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<RecipeStepTechnique>()
            .HasOne(t => t.Step).WithMany(s => s.Techniques).HasForeignKey(t => new { t.RecipeId, t.StepOrder })
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<RecipeStepTechnique>()
            .HasOne(t => t.Ingredient).WithMany().HasForeignKey(t => t.IngredientId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<RecipeStepAction>()
            .HasOne(a => a.Step).WithMany(s => s.Actions).HasForeignKey(a => new { a.RecipeId, a.StepOrder })
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<RecipeStepAction>()
            .HasOne(a => a.NeedsIngredient).WithMany().HasForeignKey(a => new { a.RecipeId, a.NeedsIngredientId })
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<RecipeStepIngredient>()
            .HasOne(i => i.Step).WithMany(s => s.Ingredients).HasForeignKey(i => new { i.RecipeId, i.StepOrder })
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<RecipeStepIngredient>()
            .HasOne(i => i.RecipeIngredient).WithMany().HasForeignKey(i => new { i.RecipeId, i.IngredientId })
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<IngredientMeasure>()
            .HasOne(m => m.Ingredient).WithMany().HasForeignKey(m => m.IngredientId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<IngredientMeasure>()
            .HasOne(m => m.Measure).WithMany().HasForeignKey(m => m.MeasureId)
            .OnDelete(DeleteBehavior.Restrict);
        // Chỉ chọn được đơn vị đã có trong bảng quy đổi của đúng nguyên liệu đó
        modelBuilder.Entity<RecipeIngredient>()
            .HasOne<IngredientMeasure>().WithMany().HasForeignKey(i => new { i.IngredientId, i.MeasureId })
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Recipe>()
            .HasOne(r => r.Owner).WithMany().HasForeignKey(r => r.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<FavoriteRecipe>()
            .HasOne(f => f.Recipe).WithMany().HasForeignKey(f => f.RecipeId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<CookingModeSetting>().HasData(
            new CookingModeSetting { Mode = CookingModes.Fast, Name = "Nấu nhanh", PercentPerServing = 10, MinPercent = 50, PrepFirst = false, RestMinutes = 0 },
            new CookingModeSetting { Mode = CookingModes.Slow, Name = "Nấu chậm", PercentPerServing = 15, MinPercent = 50, PrepFirst = true, RestMinutes = 1 });

        modelBuilder.Entity<IngredientSubstitute>()
            .HasOne(s => s.Ingredient).WithMany().HasForeignKey(s => s.IngredientId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<IngredientSubstitute>()
            .HasOne(s => s.Substitute).WithMany().HasForeignKey(s => s.SubstituteId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<CookingSession>().Property(s => s.Cooks).HasDefaultValue(1);
        modelBuilder.Entity<CookingTask>().Property(t => t.Cook).HasDefaultValue(1);
        modelBuilder.Entity<CookingSession>().HasIndex(s => new { s.UserId, s.Status });
        modelBuilder.Entity<CookingSessionRecipe>()
            .HasOne(r => r.Recipe).WithMany().HasForeignKey(r => r.RecipeId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<CookingSessionIngredient>()
            .HasOne(i => i.Ingredient).WithMany().HasForeignKey(i => i.IngredientId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<CookingSessionIngredient>()
            .HasOne(i => i.UsedIngredient).WithMany().HasForeignKey(i => i.UsedIngredientId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<CookingTask>()
            .HasOne(t => t.Step).WithMany().HasForeignKey(t => new { t.RecipeId, t.StepOrder })
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<User>()
            .Property(user => user.NormalizedEmail)
            .UseCollation("Latin1_General_100_CI_AS");

        modelBuilder.Entity<User>()
            .HasIndex(user => user.NormalizedEmail)
            .IsUnique();
    }
}
