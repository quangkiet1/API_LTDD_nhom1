using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BepCoSan.Data;
using BepCoSan.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace BepCoSan.ApiChecks;

internal sealed partial class ApiChecks : IAsyncDisposable
{
    private readonly AppDbContext _db;
    private readonly HttpClient _http;
    private readonly List<Guid> _users = [];
    private readonly string _prefix = "chk_" + Guid.NewGuid().ToString("N");
    private string Rice => _prefix + "_rice";
    private string Water => _prefix + "_water";
    private string Recipe => _prefix + "_recipe";
    private string EmptyRecipe => _prefix + "_empty";
    private sealed record Session(Guid Id, string Token);
    private sealed record Reply(int Status, JsonElement Body);

    public ApiChecks(string baseUrl)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "BepCoSan.csproj")))
            directory = directory.Parent;
        if (directory is null) throw new InvalidOperationException("Cannot locate BepCoSan project.");
        var config = new ConfigurationBuilder().SetBasePath(directory.FullName)
            .AddJsonFile("appsettings.json")
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddUserSecrets(typeof(User).Assembly, optional: true)
            .AddEnvironmentVariables().Build();
        _db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(config.GetConnectionString("DefaultConnection")).Options);
        _http = new HttpClient(new HttpClientHandler { UseProxy = false })
        {
            BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/"),
            Timeout = TimeSpan.FromSeconds(45)
        };
    }

    public async Task InitializeAsync()
    {
        _db.Ingredients.AddRange(
            new Ingredient { IngredientId = Rice, Name = "Test rice", Group = "Test", Unit = "g" },
            new Ingredient { IngredientId = Water, Name = "Test water", Group = "Test", Unit = "ml" });
        _db.Recipes.AddRange(
            new Recipe { RecipeId = Recipe, Name = "Test recipe", Category = "Test", CookTimeMinutes = 10, Servings = 1 },
            new Recipe { RecipeId = EmptyRecipe, Name = "Test empty recipe", Category = "Test", CookTimeMinutes = 10, Servings = 1 });
        _db.RecipeIngredients.AddRange(
            new RecipeIngredient { RecipeId = Recipe, IngredientId = Rice, Quantity = 300 },
            new RecipeIngredient { RecipeId = Recipe, IngredientId = Water, Quantity = 100 });
        await _db.SaveChangesAsync();
    }

    private async Task<Reply> SendAsync(HttpMethod method, string path, object? body = null, Session? session = null)
    {
        using var request = new HttpRequestMessage(method, path.TrimStart('/'));
        if (body is not null) request.Content = JsonContent.Create(body);
        if (session is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);
        using var response = await _http.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        var json = default(JsonElement);
        if (text.Length > 0 && response.Content.Headers.ContentType?.MediaType?.Contains("json") == true)
        {
            using var document = JsonDocument.Parse(text);
            json = document.RootElement.Clone();
        }
        return new Reply((int)response.StatusCode, json);
    }

    private async Task<JsonElement> ExpectAsync(string name, int expected, HttpMethod method, string path,
        object? body = null, Session? session = null)
    {
        var reply = await SendAsync(method, path, body, session);
        Check(reply.Status == expected, $"{name}: expected HTTP {expected}, received {reply.Status}.");
        Console.WriteLine($"PASS: {name} -> HTTP {reply.Status}");
        return reply.Body;
    }

    private async Task<Session> RegisterAsync()
    {
        var email = $"{_prefix}.{Guid.NewGuid():N}@example.invalid";
        var password = Guid.NewGuid().ToString("N");
        var created = await ExpectAsync("register isolated test account", 201, HttpMethod.Post, "/api/auth/register",
            new { displayName = "Backend API checks", email, password });
        var id = created.GetProperty("userId").GetGuid();
        _users.Add(id);
        var login = await ExpectAsync("login (credentials hidden)", 200, HttpMethod.Post, "/api/auth/login", new { email, password });
        return new Session(id, login.GetProperty("accessToken").GetString()!);
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private async Task<decimal> StockAsync(Session user, string ingredient)
    {
        var items = await ExpectAsync("read current inventory", 200, HttpMethod.Get, "/api/fridge", session: user);
        var item = items.EnumerateArray().FirstOrDefault(i => i.GetProperty("ingredientId").GetString() == ingredient);
        return item.ValueKind == JsonValueKind.Undefined ? 0 : item.GetProperty("quantity").GetDecimal();
    }

    public async Task FridgeAsync()
    {
        await ExpectAsync("fridge requires Bearer", 401, HttpMethod.Get, "/api/fridge");
        await ExpectAsync("recipe check requires Bearer", 401, HttpMethod.Get, $"/api/recipes/{Recipe}/check");
        var a = await RegisterAsync();
        var b = await RegisterAsync();
        await ExpectAsync("add 200 g rice", 201, HttpMethod.Post, "/api/fridge",
            new { ingredientId = Rice, quantity = 200, nearestExpiryDate = "2030-01-10" }, a);
        await ExpectAsync("duplicate fridge add", 409, HttpMethod.Post, "/api/fridge",
            new { ingredientId = Rice, quantity = 999 }, a);
        Check(await StockAsync(a, Rice) == 200, "Duplicate POST changed inventory.");
        await ExpectAsync("other user's water", 201, HttpMethod.Post, "/api/fridge", new { ingredientId = Water, quantity = 50 }, b);
        await ExpectAsync("cannot update another user's item", 404, HttpMethod.Put, $"/api/fridge/{Water}", new { quantity = 2 }, a);
        await ExpectAsync("cannot delete another user's item", 404, HttpMethod.Delete, $"/api/fridge/{Water}", session: a);
        Check(await StockAsync(b, Water) == 50, "Another user's inventory changed.");
        var missing = await ExpectAsync("recipe check with shortages", 200, HttpMethod.Get, $"/api/recipes/{Recipe}/check", session: a);
        Check(!missing.GetProperty("isEnough").GetBoolean(), "A missing ingredient was reported sufficient.");
        var rice = missing.GetProperty("ingredients").EnumerateArray().Single(i => i.GetProperty("ingredientId").GetString() == Rice);
        Check(rice.GetProperty("requiredQuantity").GetDecimal() == 300 && rice.GetProperty("availableQuantity").GetDecimal() == 200 &&
            rice.GetProperty("missingQuantity").GetDecimal() == 100 && rice.GetProperty("unit").GetString() == "g", "300 g - 200 g must be 100 g missing.");
        var water = missing.GetProperty("ingredients").EnumerateArray().Single(i => i.GetProperty("ingredientId").GetString() == Water);
        Check(water.GetProperty("availableQuantity").GetDecimal() == 0 && water.GetProperty("missingQuantity").GetDecimal() == 100,
            "Absent inventory must be zero, without leaking another user's inventory.");
        await ExpectAsync("PUT fridge", 204, HttpMethod.Put, $"/api/fridge/{Rice}", new { quantity = 300, nearestExpiryDate = (string?)null }, a);
        await ExpectAsync("add missing water", 201, HttpMethod.Post, "/api/fridge", new { ingredientId = Water, quantity = 100 }, a);
        var enough = await ExpectAsync("recipe check sufficient", 200, HttpMethod.Get, $"/api/recipes/{Recipe}/check", session: a);
        Check(enough.GetProperty("isEnough").GetBoolean(), "Sufficient inventory was not recognized.");
        foreach (var quantity in new[] { 0m, -1m, 1.001m, 100000000m })
            await ExpectAsync("reject invalid fridge quantity", 400, HttpMethod.Put, $"/api/fridge/{Rice}", new { quantity }, a);
        var empty = await ExpectAsync("empty recipe is explicit conflict", 409, HttpMethod.Get, $"/api/recipes/{EmptyRecipe}/check", session: a);
        Check(!empty.GetProperty("hasIngredientData").GetBoolean() && !empty.GetProperty("isEnough").GetBoolean(), "Empty recipe was treated as enough.");
        await ExpectAsync("unknown recipe", 404, HttpMethod.Get, "/api/recipes/no_such_recipe/check", session: a);
        await ExpectAsync("DELETE fridge", 204, HttpMethod.Delete, $"/api/fridge/{Water}", session: a);
        await ExpectAsync("DELETE absent item", 404, HttpMethod.Delete, $"/api/fridge/{Water}", session: a);
        Check(await StockAsync(b, Water) == 50, "Deleting own item modified another account.");
        await ExpectAsync("recipe catalog remains public", 200, HttpMethod.Get, "/api/recipes");
        await ExpectAsync("ingredient catalog remains public", 200, HttpMethod.Get, "/api/ingredients");
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            // Only delete exact keys created by this run. Never touch existing accounts/catalog entries.
            // Xóa buổi nấu và lần xác nhận trước, vì chúng giữ không cho xóa món của khách
            await _db.CookingSessions.Where(s => _users.Contains(s.UserId)).ExecuteDeleteAsync();
            await _db.CookingConfirmations.Where(c => _users.Contains(c.UserId)).ExecuteDeleteAsync();
            await _db.Recipes.Where(r => r.OwnerId != null && _users.Contains(r.OwnerId.Value)).ExecuteDeleteAsync();
            if (_users.Count > 0) await _db.Users.Where(u => _users.Contains(u.UserId)).ExecuteDeleteAsync();
            await RemoveMealFixturesAsync();
            await _db.Recipes.Where(r => r.RecipeId == Recipe || r.RecipeId == EmptyRecipe).ExecuteDeleteAsync();
            await _db.Ingredients.Where(i => i.IngredientId == Rice || i.IngredientId == Water).ExecuteDeleteAsync();
            Console.WriteLine("Cleaned up only this run's isolated test fixtures.");
        }
        finally { await _db.DisposeAsync(); _http.Dispose(); }
    }
}
