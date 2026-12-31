using System.Text.Json;
using BepCoSan.Services;

namespace BepCoSan.ApiChecks;

internal sealed partial class ApiChecks
{
    public async Task ShoppingAsync()
    {
        await ExpectAsync("shopping requires Bearer", 401, HttpMethod.Get, "/api/shopping");
        var a = await RegisterAsync();
        var b = await RegisterAsync();
        await ExpectAsync("new shopping item", 201, HttpMethod.Post, "/api/shopping", new { ingredientId = Rice, quantity = 100 }, a);
        await ExpectAsync("same add replaces, not increments", 200, HttpMethod.Post, "/api/shopping", new { ingredientId = Rice, quantity = 100 }, a);
        var items = await ExpectAsync("one shopping item after duplicate", 200, HttpMethod.Get, "/api/shopping", session: a);
        Check(items.GetArrayLength() == 1 && items[0].GetProperty("quantity").GetDecimal() == 100, "Duplicate add accumulated shopping quantity.");
        await ExpectAsync("updated desired quantity", 200, HttpMethod.Post, "/api/shopping", new { ingredientId = Rice, quantity = 150 }, a);
        await ExpectAsync("PUT shopping item", 204, HttpMethod.Put, $"/api/shopping/{Rice}", new { quantity = 200 }, a);
        await ExpectAsync("other account shopping item", 201, HttpMethod.Post, "/api/shopping", new { ingredientId = Water, quantity = 50 }, b);
        await ExpectAsync("cannot PUT another account's item", 404, HttpMethod.Put, $"/api/shopping/{Water}", new { quantity = 1 }, a);
        await ExpectAsync("cannot DELETE another account's item", 404, HttpMethod.Delete, $"/api/shopping/{Water}", session: a);
        await ExpectAsync("cannot buy another account's item", 404, HttpMethod.Post, $"/api/shopping/{Water}/bought", new { quantity = 1 }, a);
        foreach (var quantity in new[] { 0m, -1m, 1.001m, 100000000m })
        {
            await ExpectAsync("invalid shopping quantity", 400, HttpMethod.Put, $"/api/shopping/{Rice}", new { quantity }, a);
            await ExpectAsync("invalid purchased quantity", 400, HttpMethod.Post, $"/api/shopping/{Rice}/bought", new { quantity }, a);
        }
        await ExpectAsync("unknown catalog ingredient", 404, HttpMethod.Post, "/api/shopping", new { ingredientId = "no_such_ingredient", quantity = 1 }, a);
        await ExpectAsync("DELETE shopping", 204, HttpMethod.Delete, $"/api/shopping/{Rice}", session: a);
        await ExpectAsync("DELETE absent shopping", 404, HttpMethod.Delete, $"/api/shopping/{Rice}", session: a);
        await ExpectAsync("planned rice purchase", 201, HttpMethod.Post, "/api/shopping", new { ingredientId = Rice, quantity = 100 }, a);
        await ExpectAsync("initial rice inventory", 201, HttpMethod.Post, "/api/fridge", new { ingredientId = Rice, quantity = 200, nearestExpiryDate = "2030-01-10" }, a);
        await ExpectAsync("buy rice atomically", 200, HttpMethod.Post, $"/api/shopping/{Rice}/bought", new { quantity = 100 }, a);
        Check(await StockAsync(a, Rice) == 300, "Purchase must add actual quantity to existing inventory.");
        var expiry = await ExpectAsync("read existing expiry after purchase", 200, HttpMethod.Get, "/api/fridge", session: a);
        Check(expiry.EnumerateArray().Single(i => i.GetProperty("ingredientId").GetString() == Rice)
            .GetProperty("nearestExpiryDate").GetString() == "2030-01-10", "Bought overwrote an existing expiry date.");
        var empty = await ExpectAsync("shopping removed after purchase", 200, HttpMethod.Get, "/api/shopping", session: a);
        Check(empty.GetArrayLength() == 0, "Bought did not remove the shopping item.");
        await ExpectAsync("repeated bought does not add twice", 404, HttpMethod.Post, $"/api/shopping/{Rice}/bought", new { quantity = 100 }, a);
        Check(await StockAsync(a, Rice) == 300, "Repeated purchase added inventory again.");
        await ExpectAsync("plan partial purchase", 201, HttpMethod.Post, "/api/shopping", new { ingredientId = Water, quantity = 100 }, a);
        await ExpectAsync("actual partial purchase", 200, HttpMethod.Post, $"/api/shopping/{Water}/bought", new { quantity = 30 }, a);
        Check(await StockAsync(a, Water) == 30, "Bought must use actual purchased quantity, not planned quantity.");
        var newExpiry = await ExpectAsync("new purchased item has null expiry", 200, HttpMethod.Get, "/api/fridge", session: a);
        Check(newExpiry.EnumerateArray().Single(i => i.GetProperty("ingredientId").GetString() == Water)
            .GetProperty("nearestExpiryDate").ValueKind == JsonValueKind.Null, "New inventory must have null expiry.");
        var missing = await ExpectAsync("partial purchase still missing", 200, HttpMethod.Get, $"/api/recipes/{Recipe}/check", session: a);
        var water = missing.GetProperty("ingredients").EnumerateArray().Single(i => i.GetProperty("ingredientId").GetString() == Water);
        Check(water.GetProperty("missingQuantity").GetDecimal() == 70, "Partial purchase missing quantity must be recalculated.");
        await ExpectAsync("prepare concurrent buy", 201, HttpMethod.Post, "/api/shopping", new { ingredientId = Rice, quantity = 100 }, a);
        await ExpectAsync("reset own test stock", 204, HttpMethod.Put, $"/api/fridge/{Rice}", new { quantity = 200 }, a);
        var concurrent = await Task.WhenAll(
            SendAsync(HttpMethod.Post, $"/api/shopping/{Rice}/bought", new { quantity = 100 }, a),
            SendAsync(HttpMethod.Post, $"/api/shopping/{Rice}/bought", new { quantity = 100 }, a));
        Check(concurrent.Select(r => r.Status).Order().SequenceEqual(new[] { 200, 404 }), "Concurrent bought must return one 200 and one 404.");
        Check(await StockAsync(a, Rice) == 300, "Concurrent purchases added more than once.");
        Console.WriteLine("PASS: concurrent bought -> HTTP 200,404; inventory added once");
        await ExpectAsync("prepare overflow purchase", 201, HttpMethod.Post, "/api/shopping", new { ingredientId = Rice, quantity = 1 }, a);
        await ExpectAsync("set maximum allowed stock", 204, HttpMethod.Put, $"/api/fridge/{Rice}", new { quantity = 99999999.99m }, a);
        await ExpectAsync("overflow rolls back both tables", 409, HttpMethod.Post, $"/api/shopping/{Rice}/bought", new { quantity = 1 }, a);
        Check(await StockAsync(a, Rice) == 99999999.99m, "Overflow changed inventory.");
        var retained = await ExpectAsync("shopping retained after overflow", 200, HttpMethod.Get, "/api/shopping", session: a);
        Check(retained.GetArrayLength() == 1 && retained[0].GetProperty("quantity").GetDecimal() == 1, "Overflow removed the shopping item.");
        var others = await ExpectAsync("other account list unchanged", 200, HttpMethod.Get, "/api/shopping", session: b);
        Check(others.GetArrayLength() == 1 && others[0].GetProperty("quantity").GetDecimal() == 50, "Another user's shopping item changed.");

        await using (var held = await InventoryTransaction.BeginAsync(_db, a.Id, CancellationToken.None))
        {
            var busy = await ExpectAsync("inventory lock timeout", 503, HttpMethod.Post, "/api/shopping",
                new { ingredientId = Water, quantity = 1 }, a);
            Check(busy.GetProperty("code").GetString() == "inventory_busy", "Busy inventory needs a retryable error code.");
        }
        var afterBusy = await ExpectAsync("lock timeout leaves shopping unchanged", 200, HttpMethod.Get, "/api/shopping", session: a);
        Check(afterBusy.GetRawText() == retained.GetRawText(), "Lock timeout changed shopping data.");
    }
}
