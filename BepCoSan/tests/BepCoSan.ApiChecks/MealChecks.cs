using System.Text.Json;
using BepCoSan.Models;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.ApiChecks;

// MAM: so tủ cả mâm. BUOINAU: buổi nấu từ đầu tới cuối
internal sealed partial class ApiChecks
{
    private string Soup => _prefix + "_soup";
    private string NoTiming => _prefix + "_notime";
    private string Chili => _prefix + "_chili";
    private string Broth => _prefix + "_broth";

    private async Task AddMealFixturesAsync()
    {
        Check(await _db.HeatLevels.CountAsync() == 4, "Chưa có 4 mức lửa. Chạy DuLieu/3_quy_chuan.sql trước.");
        _db.Ingredients.AddRange(
            new Ingredient { IngredientId = Chili, Name = "Test chili", Group = "Test", Unit = "quả" },
            new Ingredient { IngredientId = Broth, Name = "Test broth", Group = "Test", Unit = "ml" });
        _db.IngredientSubstitutes.Add(new() { IngredientId = Water, SubstituteId = Broth, Ratio = 0.5m, Note = "test" });
        _db.Recipes.AddRange(
            new Recipe { RecipeId = Soup, Name = "Test soup", Category = "Test", CookTimeMinutes = 10, Servings = 2 },
            new Recipe { RecipeId = NoTiming, Name = "Test no timing", Category = "Test", CookTimeMinutes = 10, Servings = 1 });
        _db.RecipeIngredients.AddRange(
            new RecipeIngredient { RecipeId = Soup, IngredientId = Water, Quantity = 80, IsOptional = true },
            new RecipeIngredient { RecipeId = Soup, IngredientId = Chili, Quantity = 1, IsOptional = true },
            new RecipeIngredient { RecipeId = NoTiming, IngredientId = Water, Quantity = 10 });
        RecipeStep Step(string recipe, int order, int fast, int slow, int wait, int? heat, int hold) => new()
        {
            RecipeId = recipe, StepOrder = order, Content = $"Step {order}", ActiveFast = fast, ActiveSlow = slow,
            WaitMinutes = wait, HeatLevel = heat, HoldMinutes = hold, DoneSign = "ok"
        };
        _db.RecipeSteps.AddRange(
            Step(Recipe, 1, 3, 5, 0, null, 60), Step(Recipe, 2, 1, 2, 10, 3, 5), Step(Recipe, 3, 1, 1, 0, 0, 20),
            Step(Soup, 1, 2, 4, 0, null, 60), Step(Soup, 2, 1, 1, 6, 2, 5), Step(Soup, 3, 1, 1, 0, 0, 20),
            new RecipeStep { RecipeId = NoTiming, StepOrder = 1, Content = "Step 1" });
        await _db.SaveChangesAsync();
    }

    private async Task RemoveMealFixturesAsync()
    {
        string[] recipes = [Soup, NoTiming];
        string[] ingredients = [Chili, Broth];
        await _db.IngredientSubstitutes.Where(s => s.SubstituteId == Broth).ExecuteDeleteAsync();
        await _db.Recipes.Where(r => recipes.Contains(r.RecipeId)).ExecuteDeleteAsync();
        await _db.Ingredients.Where(i => ingredients.Contains(i.IngredientId)).ExecuteDeleteAsync();
    }

    private object Meal(int riceServings = 1, int soupServings = 2) =>
        new { recipes = new[] { new { recipeId = Recipe, servings = riceServings }, new { recipeId = Soup, servings = soupServings } } };

    private static JsonElement Find(JsonElement list, string property, string value) =>
        list.EnumerateArray().Single(i => i.GetProperty(property).GetString() == value);

    public async Task MealAsync()
    {
        await AddMealFixturesAsync();
        await ExpectAsync("check-many requires Bearer", 401, HttpMethod.Post, "/api/recipes/check-many", Meal());
        var a = await RegisterAsync();
        await SetStockAsync(a, Rice, 300);
        await SetStockAsync(a, Water, 100);

        var single = await ExpectAsync("single check says enough", 200, HttpMethod.Get, $"/api/recipes/{Recipe}/check", session: a);
        Check(single.GetProperty("isEnough").GetBoolean(), "Single recipe should be enough.");
        var check = await ExpectAsync("combined check", 200, HttpMethod.Post, "/api/recipes/check-many", Meal(), a);
        var water = Find(check.GetProperty("ingredients"), "ingredientId", Water);
        Check(water.GetProperty("requiredQuantity").GetDecimal() == 180 && water.GetProperty("missingQuantity").GetDecimal() == 80,
            "Shared water must be 100 + 80 = 180, missing 80.");
        Check(water.GetProperty("usedInRecipes").GetArrayLength() == 2, "Water is used in two recipes.");
        Check(check.GetProperty("canCook").GetBoolean() && check.GetProperty("enoughForPercent").GetInt32() == 100, "The fridge covers the 100 ml main need.");
        var broth = water.GetProperty("substitutes")[0];
        Check(broth.GetProperty("requiredQuantity").GetDecimal() == 40 && !broth.GetProperty("isEnough").GetBoolean(), "Only the optional 80 ml can be replaced by 40 ml broth.");
        await SetStockAsync(a, Water, 50);
        var half50 = await ExpectAsync("main ingredient is short", 200, HttpMethod.Post, "/api/recipes/check-many", Meal(), a);
        Check(!half50.GetProperty("canCook").GetBoolean() && half50.GetProperty("enoughForPercent").GetInt32() == 50, "50/100 = 50%.");
        await SetStockAsync(a, Water, 100);
        Check(Find(check.GetProperty("ingredients"), "ingredientId", Chili).GetProperty("isOptional").GetBoolean(), "Chili is optional.");

        await ExpectAsync("add missing to shopping", 200, HttpMethod.Post, "/api/shopping/from-meal", Meal(), a);
        await ExpectAsync("add missing again", 200, HttpMethod.Post, "/api/shopping/from-meal", Meal(), a);
        var shopping = await ExpectAsync("shopping list", 200, HttpMethod.Get, "/api/shopping", session: a);
        Check(Find(shopping, "ingredientId", Water).GetProperty("quantity").GetDecimal() == 80, "Shopping must contain 80, not 160.");
        var partly = await ExpectAsync("buy 30 of 80, keep the rest", 200, HttpMethod.Post, $"/api/shopping/{Water}/bought", new { quantity = 30, keepRemaining = true }, a);
        Check(partly.GetProperty("remainingQuantity").GetDecimal() == 50 && !partly.GetProperty("shoppingItemRemoved").GetBoolean(), "50 must remain.");
        var rest = await ExpectAsync("buy the other 50", 200, HttpMethod.Post, $"/api/shopping/{Water}/bought", new { quantity = 50, keepRemaining = true }, a);
        Check(rest.GetProperty("shoppingItemRemoved").GetBoolean() && await StockAsync(a, Water) == 180, "Fully bought item must be removed.");

        check = await ExpectAsync("only optional chili is missing", 200, HttpMethod.Post, "/api/recipes/check-many", Meal(), a);
        Check(!check.GetProperty("isEnough").GetBoolean() && check.GetProperty("canCook").GetBoolean(), "Missing chili must not block cooking.");
        var half = await ExpectAsync("half servings", 200, HttpMethod.Post, "/api/recipes/check-many", Meal(soupServings: 1), a);
        Check(Find(half.GetProperty("ingredients"), "ingredientId", Water).GetProperty("requiredQuantity").GetDecimal() == 140, "100 + 80/2 = 140.");

        await ExpectAsync("same recipe twice", 400, HttpMethod.Post, "/api/recipes/check-many",
            new { recipes = new[] { new { recipeId = Recipe, servings = 1 }, new { recipeId = Recipe, servings = 1 } } }, a);
        await ExpectAsync("zero servings", 400, HttpMethod.Post, "/api/recipes/check-many", Meal(0), a);
        await ExpectAsync("empty meal", 400, HttpMethod.Post, "/api/recipes/check-many", new { recipes = Array.Empty<object>() }, a);
        await ExpectAsync("unknown recipe", 404, HttpMethod.Post, "/api/recipes/check-many", new { recipes = new[] { new { recipeId = "no_such", servings = 1 } } }, a);
        await ExpectAsync("recipe without ingredients", 409, HttpMethod.Post, "/api/recipes/check-many", new { recipes = new[] { new { recipeId = EmptyRecipe, servings = 1 } } }, a);

        var heat = await ExpectAsync("heat levels are public", 200, HttpMethod.Get, "/api/heat-levels");
        Check(heat.GetArrayLength() == 4, "There must be 4 heat levels.");
        var techniques = await ExpectAsync("techniques are public", 200, HttpMethod.Get, "/api/techniques");
        foreach (var image in heat.EnumerateArray().Concat(techniques.EnumerateArray()).Select(i => i.GetProperty("imageAsset").GetString()).Where(i => i is not null))
            Check((await SendAsync(HttpMethod.Get, image!)).Status == 200, $"Image {image} is not served.");
        Console.WriteLine("PASS: every standard image is served by the backend");
        var recipes = await ExpectAsync("recipe list", 200, HttpMethod.Get, "/api/recipes");
        Check(Find(recipes, "recipeId", Recipe).GetProperty("hasTiming").GetBoolean() && !Find(recipes, "recipeId", NoTiming).GetProperty("hasTiming").GetBoolean(), "hasTiming is wrong.");
        var detail = await ExpectAsync("recipe detail", 200, HttpMethod.Get, $"/api/recipes/{Recipe}");
        Check(detail.GetProperty("steps")[1].GetProperty("heat").GetProperty("level").GetInt32() == 3 && detail.GetProperty("hasTiming").GetBoolean(), "Step must carry its heat level.");
    }

    public async Task CookingSessionAsync()
    {
        await AddMealFixturesAsync();
        object Body(string mode = "fast", bool together = true, int burners = 2, string? only = null) => new
        {
            mode, together, burners,
            recipes = new[] { new { recipeId = Recipe, servings = 1 }, new { recipeId = Soup, servings = 2 } }.Where(r => only is null || r.recipeId == only)
        };
        await ExpectAsync("session requires Bearer", 401, HttpMethod.Post, "/api/cooking-sessions", Body());
        var a = await RegisterAsync();
        var b = await RegisterAsync();
        await ExpectAsync("no active session yet", 404, HttpMethod.Get, "/api/cooking-sessions/current", session: a);
        await ExpectAsync("invalid mode", 400, HttpMethod.Post, "/api/cooking-sessions", Body("turbo"), a);
        await ExpectAsync("three burners", 400, HttpMethod.Post, "/api/cooking-sessions", Body(burners: 3), a);
        var noTiming = await ExpectAsync("recipe without timing", 409, HttpMethod.Post, "/api/cooking-sessions",
            new { mode = "fast", together = true, burners = 2, recipes = new[] { new { recipeId = NoTiming, servings = 1 } } }, a);
        Check(noTiming.GetProperty("code").GetString() == "recipe_timing_missing", "Missing timing must have its own code.");

        var minutes = new Dictionary<string, int>();
        foreach (var mode in new[] { "fast", "slow" })
        foreach (var together in new[] { true, false })
        {
            var made = await ExpectAsync($"create {mode}, together={together}", 201, HttpMethod.Post, "/api/cooking-sessions", Body(mode, together), a);
            minutes[$"{mode}-{together}"] = made.GetProperty("totalMinutes").GetInt32();
            Check(made.GetProperty("tasks").GetArrayLength() == 6 && made.GetProperty("guide").ValueKind == JsonValueKind.Null, "6 tasks, no guide before start.");
            await ExpectAsync("cancel", 200, HttpMethod.Post, $"/api/cooking-sessions/{made.GetProperty("sessionId").GetGuid()}/cancel", session: a);
        }
        Console.WriteLine($"INFO: {string.Join(", ", minutes)}");
        Check(minutes["fast-True"] < minutes["fast-False"] && minutes["slow-True"] < minutes["slow-False"] && minutes["fast-True"] < minutes["slow-True"], "Modes are not ordered as expected.");

        await SetStockAsync(a, Rice, 300);
        await SetStockAsync(a, Water, 100);
        await SetStockAsync(a, Broth, 500);
        var session = await ExpectAsync("create session", 201, HttpMethod.Post, "/api/cooking-sessions", Body(), a);
        var id = session.GetProperty("sessionId").GetGuid();
        var url = $"/api/cooking-sessions/{id}";
        await ExpectAsync("only one active session", 409, HttpMethod.Post, "/api/cooking-sessions", Body(), a);
        foreach (var (method, path) in new[] { (HttpMethod.Get, url), (HttpMethod.Post, url + "/start"), (HttpMethod.Post, url + "/cancel"), (HttpMethod.Put, url + "/tasks/1/done") })
            await ExpectAsync("another account sees nothing", 404, method, path, session: b);

        string Item(string recipe, string ingredient) => $"{url}/recipes/{recipe}/ingredients/{ingredient}";
        await ExpectAsync("cannot start unprepared", 409, HttpMethod.Post, url + "/start", session: a);
        await ExpectAsync("cannot finish a task before start", 409, HttpMethod.Put, url + "/tasks/1/done", session: a);
        var noRice = await ExpectAsync("cannot skip a main ingredient", 409, HttpMethod.Put, Item(Recipe, Rice), new { isSkipped = true }, a);
        Check(noRice.GetProperty("code").GetString() == "main_ingredient_required", "Skipping a main ingredient must have its own code.");
        await ExpectAsync("skip optional chili", 200, HttpMethod.Put, Item(Soup, Chili), new { isSkipped = true }, a);
        await ExpectAsync("unknown substitute", 409, HttpMethod.Put, Item(Recipe, Rice), new { useIngredientId = Broth }, a);
        await ExpectAsync("unknown session ingredient", 404, HttpMethod.Put, Item(Recipe, Chili), new { isPrepared = true }, a);
        await ExpectAsync("prepare rice", 200, HttpMethod.Put, Item(Recipe, Rice), new { isPrepared = true }, a);
        await ExpectAsync("prepare water", 200, HttpMethod.Put, Item(Recipe, Water), new { isPrepared = true }, a);
        await ExpectAsync("prepare soup water", 200, HttpMethod.Put, Item(Soup, Water), new { isPrepared = true }, a);
        var shortage = await ExpectAsync("water is short for both dishes", 409, HttpMethod.Post, url + "/start", session: a);
        Check(shortage.GetProperty("code").GetString() == "insufficient_ingredients", "Shortage must have a stable code.");
        var swapped = await ExpectAsync("use broth for the soup", 200, HttpMethod.Put, Item(Soup, Water), new { useIngredientId = Broth }, a);
        var used = swapped.GetProperty("ingredients").EnumerateArray().Single(i => i.GetProperty("recipeId").GetString() == Soup && i.GetProperty("ingredientId").GetString() == Water);
        Check(used.GetProperty("usedIngredientId").GetString() == Broth && used.GetProperty("quantity").GetDecimal() == 40 && !used.GetProperty("isPrepared").GetBoolean(),
            "80 ml water becomes 40 ml broth and must be prepared again.");
        await ExpectAsync("prepare broth", 200, HttpMethod.Put, Item(Soup, Water), new { isPrepared = true }, a);

        var cooking = await ExpectAsync("start cooking", 200, HttpMethod.Post, url + "/start", session: a);
        Check(cooking.GetProperty("guide").GetProperty("currentTaskOrder").GetInt32() == 1, "First task must be current right after start.");
        await ExpectAsync("cannot start twice", 409, HttpMethod.Post, url + "/start", session: a);
        await ExpectAsync("cannot change ingredients while cooking", 409, HttpMethod.Put, Item(Soup, Water), new { isPrepared = false }, a);
        await ExpectAsync("unknown task", 404, HttpMethod.Put, url + "/tasks/99/done", session: a);
        var tasks = cooking.GetProperty("tasks").EnumerateArray().ToList();
        var last = tasks.Last(t => t.GetProperty("recipeId").GetString() == Recipe).GetProperty("taskOrder").GetInt32();
        await ExpectAsync("cannot skip steps", 409, HttpMethod.Put, $"{url}/tasks/{last}/done", session: a);

        var resumed = await ExpectAsync("resume current session", 200, HttpMethod.Get, "/api/cooking-sessions/current", session: a);
        Check(resumed.GetProperty("sessionId").GetGuid() == id, "Resume returned another session.");

        Check(await StockAsync(a, Rice) == 0 && await StockAsync(a, Water) == 0 && await StockAsync(a, Broth) == 460, "Starting must take the ingredients out of the fridge.");
        foreach (var task in tasks)
        {
            var order = task.GetProperty("taskOrder").GetInt32();
            var state = await ExpectAsync($"finish task {order}", 200, HttpMethod.Put, $"{url}/tasks/{order}/done", session: a);
            if (task.GetProperty("heat").ValueKind != JsonValueKind.Null && task.GetProperty("waitMinutes").GetInt32() > 0)
            {
                var pot = Find(state.GetProperty("guide").GetProperty("pots"), "recipeId", task.GetProperty("recipeId").GetString()!);
                Check(pot.GetProperty("state").GetString() == "cooking" && pot.GetProperty("readyAt").GetDateTimeOffset() > state.GetProperty("serverTime").GetDateTimeOffset(), "A new pot must be counting down.");
                var busy = await ExpectAsync("busy for 60 minutes", 200, HttpMethod.Post, url + "/busy", new { minutes = 60 }, a);
                Check(busy.GetProperty("guide").GetProperty("currentTaskOrder").ValueKind == JsonValueKind.Null &&
                    Find(busy.GetProperty("guide").GetProperty("pots"), "recipeId", task.GetProperty("recipeId").GetString()!).GetProperty("state").GetString() == "turn_off", "Busy must warn to turn off the pot.");
            }
            await ExpectAsync($"repeat task {order}", 200, HttpMethod.Put, $"{url}/tasks/{order}/done", session: a);
            if (order == last)
            {
                Check(await StockAsync(a, Rice) == 0 && await StockAsync(a, Water) == 0, "Finishing a dish must not deduct twice.");
            }
        }
        Check(await StockAsync(a, Broth) == 460, "Soup must deduct 40 ml of broth, exactly once.");
        var done = await ExpectAsync("session is done", 200, HttpMethod.Get, url, session: a);
        Check(done.GetProperty("status").GetString() == "done" && done.GetProperty("guide").ValueKind == JsonValueKind.Null, "Session must be done.");
        await ExpectAsync("cannot cancel a finished session", 409, HttpMethod.Post, url + "/cancel", session: a);

        var race = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => SendAsync(HttpMethod.Post, "/api/cooking-sessions", Body(only: Soup), a)));
        Check(race.Count(r => r.Status == 201) == 1 && race.Count(r => r.Status == 409) == 3, "Concurrent creation must create exactly one session.");
        Console.WriteLine("PASS: concurrent creation -> one 201, three 409");
    }
}
