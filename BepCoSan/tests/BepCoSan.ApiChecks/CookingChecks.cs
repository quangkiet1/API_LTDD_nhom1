using Microsoft.EntityFrameworkCore;

namespace BepCoSan.ApiChecks;

internal sealed partial class ApiChecks
{
    private async Task SetStockAsync(Session user, string ingredient, decimal quantity)
    {
        var update = await SendAsync(HttpMethod.Put, $"/api/fridge/{ingredient}", new { quantity }, user);
        if (update.Status == 404)
            await ExpectAsync("create own test inventory", 201, HttpMethod.Post, "/api/fridge", new { ingredientId = ingredient, quantity }, user);
        else
            Check(update.Status == 204, $"Preparing own test inventory expected 204, received {update.Status}.");
    }

    private Task<int> ConfirmationCountAsync(Guid userId, Guid requestId) =>
        _db.Database.SqlQuery<int>($"SELECT COUNT(*) AS [Value] FROM dbo.CookingConfirmations WHERE UserId={userId} AND RequestId={requestId}")
            .SingleAsync();

    public async Task CookingAsync()
    {
        await ExpectAsync("cooked requires Bearer", 401, HttpMethod.Post, $"/api/recipes/{Recipe}/cooked", new { requestId = Guid.NewGuid() });
        var a = await RegisterAsync();
        var b = await RegisterAsync();
        await ExpectAsync("reject empty requestId", 400, HttpMethod.Post, $"/api/recipes/{Recipe}/cooked", new { requestId = Guid.Empty }, a);
        await ExpectAsync("reject malformed requestId", 400, HttpMethod.Post, $"/api/recipes/{Recipe}/cooked", new { requestId = "invalid" }, a);
        await ExpectAsync("cooked unknown recipe", 404, HttpMethod.Post, "/api/recipes/no_such_recipe/cooked", new { requestId = Guid.NewGuid() }, a);
        await ExpectAsync("cooked empty recipe", 409, HttpMethod.Post, $"/api/recipes/{EmptyRecipe}/cooked", new { requestId = Guid.NewGuid() }, a);
        await SetStockAsync(a, Rice, 300);
        await SetStockAsync(a, Water, 100);
        var enough = await ExpectAsync("advisory check enough before inventory changes", 200, HttpMethod.Get, $"/api/recipes/{Recipe}/check", session: a);
        Check(enough.GetProperty("isEnough").GetBoolean(), "Fixture should initially be enough.");
        await SetStockAsync(a, Water, 50);
        var requestId = Guid.NewGuid();
        var shortage = await ExpectAsync("fresh server check rejects shortage", 409, HttpMethod.Post, $"/api/recipes/{Recipe}/cooked", new { requestId }, a);
        Check(shortage.GetProperty("code").GetString() == "insufficient_ingredients", "Shortage must have a stable error code.");
        var missingWater = shortage.GetProperty("check").GetProperty("ingredients").EnumerateArray()
            .Single(i => i.GetProperty("ingredientId").GetString() == Water);
        Check(missingWater.GetProperty("missingQuantity").GetDecimal() == 50, "Shortage response must report missing quantity.");
        Check(await StockAsync(a, Rice) == 300 && await StockAsync(a, Water) == 50, "Shortage partially deducted inventory.");
        Check(await ConfirmationCountAsync(a.Id, requestId) == 0, "Failed cook created a success marker.");
        await SetStockAsync(a, Water, 100);
        var cooked = await ExpectAsync("cook after replenishment using same requestId", 200, HttpMethod.Post, $"/api/recipes/{Recipe}/cooked", new { requestId }, a);
        Check(!cooked.GetProperty("isReplay").GetBoolean(), "First successful confirmation is not a replay.");
        Check(await StockAsync(a, Rice) == 0 && await StockAsync(a, Water) == 0, "Successful cooking did not deduct all requirements.");
        var replay = await ExpectAsync("repeat confirmation with same requestId", 200, HttpMethod.Post, $"/api/recipes/{Recipe}/cooked", new { requestId }, a);
        Check(replay.GetProperty("isReplay").GetBoolean() && replay.GetProperty("cookedAt").GetDateTimeOffset() == cooked.GetProperty("cookedAt").GetDateTimeOffset(), "Replay must return the original confirmation.");
        Check(await StockAsync(a, Rice) == 0 && await ConfirmationCountAsync(a.Id, requestId) == 1, "Replay deducted twice or created duplicate markers.");
        await ExpectAsync("requestId cannot be reused for another recipe", 409, HttpMethod.Post, $"/api/recipes/{EmptyRecipe}/cooked", new { requestId }, a);
        await SetStockAsync(b, Rice, 300);
        await SetStockAsync(b, Water, 100);
        await ExpectAsync("same requestId belongs to a separate user scope", 200, HttpMethod.Post, $"/api/recipes/{Recipe}/cooked", new { requestId }, b);
        Check(await StockAsync(a, Rice) == 0, "Other account confirmation modified the first account.");
        await SetStockAsync(a, Rice, 600);
        await SetStockAsync(a, Water, 200);
        var concurrentId = Guid.NewGuid();
        var same = await Task.WhenAll(
            SendAsync(HttpMethod.Post, $"/api/recipes/{Recipe}/cooked", new { requestId = concurrentId }, a),
            SendAsync(HttpMethod.Post, $"/api/recipes/{Recipe}/cooked", new { requestId = concurrentId }, a));
        Check(same.All(r => r.Status == 200) && same.Count(r => r.Body.GetProperty("isReplay").GetBoolean()) == 1,
            "Concurrent same-ID confirmations need one original and one replay.");
        Check(await StockAsync(a, Rice) == 300 && await StockAsync(a, Water) == 100 && await ConfirmationCountAsync(a.Id, concurrentId) == 1,
            "Concurrent same-ID confirmations deducted twice.");
        Console.WriteLine("PASS: concurrent same requestId -> HTTP 200,200; one deduction and one marker");
        var competing = await Task.WhenAll(
            SendAsync(HttpMethod.Post, $"/api/recipes/{Recipe}/cooked", new { requestId = Guid.NewGuid() }, a),
            SendAsync(HttpMethod.Post, $"/api/recipes/{Recipe}/cooked", new { requestId = Guid.NewGuid() }, a));
        Check(competing.Select(r => r.Status).Order().SequenceEqual(new[] { 200, 409 }), "Only one of two competing meals may succeed.");
        Check(await StockAsync(a, Rice) == 0 && await StockAsync(a, Water) == 0, "Competing meals made stock negative or deducted inconsistently.");
        Console.WriteLine("PASS: competing requestIds -> HTTP 200,409; inventory nonnegative");
        await SetStockAsync(a, Rice, 300);
        await SetStockAsync(a, Water, 100);
        await ExpectAsync("plan purchase concurrent with cooking", 201, HttpMethod.Post, "/api/shopping", new { ingredientId = Rice, quantity = 300 }, a);
        var mixed = await Task.WhenAll(
            SendAsync(HttpMethod.Post, $"/api/recipes/{Recipe}/cooked", new { requestId = Guid.NewGuid() }, a),
            SendAsync(HttpMethod.Post, $"/api/shopping/{Rice}/bought", new { quantity = 300 }, a));
        Check(mixed.All(r => r.Status == 200), "Concurrent cooking/purchase should both complete in serialized order.");
        Check(await StockAsync(a, Rice) == 300 && await StockAsync(a, Water) == 0, "Cooking/purchase lost an inventory update.");
        Console.WriteLine("PASS: concurrent cooked+bought -> HTTP 200,200; no lost update");

        await SetStockAsync(a, Water, 100);
        var paddedId = Guid.NewGuid();
        await ExpectAsync("cook using SQL-equivalent padded recipe ID", 200, HttpMethod.Post,
            $"/api/recipes/{Recipe}%20/cooked", new { requestId = paddedId }, a);
        var paddedReplay = await ExpectAsync("identical padded-route replay", 200, HttpMethod.Post,
            $"/api/recipes/{Recipe}%20/cooked", new { requestId = paddedId }, a);
        Check(paddedReplay.GetProperty("isReplay").GetBoolean(), "A supported recipe ID alias must replay the original confirmation.");

        await SetStockAsync(a, Rice, 300);
        await SetStockAsync(a, Water, 100);
        var withPut = await Task.WhenAll(
            SendAsync(HttpMethod.Post, $"/api/recipes/{Recipe}/cooked", new { requestId = Guid.NewGuid() }, a),
            SendAsync(HttpMethod.Put, $"/api/fridge/{Rice}", new { quantity = 600 }, a));
        Check(withPut[0].Status == 200 && withPut[1].Status == 204, "Cook/PUT should complete in a serialized order.");
        var afterPut = await StockAsync(a, Rice);
        Check((afterPut == 300 || afterPut == 600) && await StockAsync(a, Water) == 0, "Cook/PUT lost a stock update.");
        Console.WriteLine("PASS: concurrent cooked+fridge PUT -> HTTP 200,204; valid serialized result");

        await SetStockAsync(a, Rice, 300);
        await SetStockAsync(a, Water, 100);
        var withDelete = await Task.WhenAll(
            SendAsync(HttpMethod.Post, $"/api/recipes/{Recipe}/cooked", new { requestId = Guid.NewGuid() }, a),
            SendAsync(HttpMethod.Delete, $"/api/fridge/{Rice}", session: a));
        Check(withDelete[1].Status == 204 && (withDelete[0].Status == 200 || withDelete[0].Status == 409), "Cook/DELETE did not serialize safely.");
        Check(await StockAsync(a, Rice) == 0 && await StockAsync(a, Water) == (withDelete[0].Status == 200 ? 0 : 100), "Cook/DELETE partially deducted stock.");
        Console.WriteLine($"PASS: concurrent cooked+fridge DELETE -> HTTP {withDelete[0].Status},204; no partial deduction");

        await _db.RecipeIngredients.Where(r => r.RecipeId == Recipe && r.IngredientId == Water)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Quantity, 0m));
        var invalid = await ExpectAsync("nonpositive recipe requirement is rejected", 409, HttpMethod.Post,
            $"/api/recipes/{Recipe}/cooked", new { requestId = Guid.NewGuid() }, a);
        Check(invalid.GetProperty("code").GetString() == "recipe_ingredients_invalid", "Invalid recipe quantity must never count as enough.");
    }
}
