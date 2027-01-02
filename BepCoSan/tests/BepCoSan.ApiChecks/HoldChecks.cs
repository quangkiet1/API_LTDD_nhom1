using System.Diagnostics;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.ApiChecks;

// Giữ nguyên liệu cho buổi nấu, đồ phụ, đồ thay thế. Chạy chung trong KHACH
internal sealed partial class ApiChecks
{
    private static string Id(JsonElement session) => Text(session, "sessionId")!;
    private static object MealBody(params (string Id, int Servings)[] recipes) =>
        new { mode = "fast", together = true, burners = 2, recipes = recipes.Select(r => new { recipeId = r.Id, servings = r.Servings }) };

    // Tạo buổi nấu, tick hết rồi bật bếp. Trả: kết quả của lần bật bếp
    private async Task<(Reply Start, string Url)> StartSessionAsync(Session u, object body)
    {
        var s = (await SendAsync(HttpMethod.Post, "/api/cooking-sessions", body, u)).Body;
        var url = $"/api/cooking-sessions/{Id(s)}";
        foreach (var i in Items(s, "ingredients"))
            await SendAsync(HttpMethod.Put, $"{url}/recipes/{Text(i, "recipeId")}/ingredients/{Text(i, "ingredientId")}", new { isPrepared = true }, u);
        return (await SendAsync(HttpMethod.Post, url + "/start", null, u), url);
    }

    // Bấm xong mọi việc của các món được chọn. Trả: buổi nấu sau cùng
    private async Task<JsonElement> FinishAsync(Session u, string url, params string[] recipes)
    {
        var last = await GetAsync(url, u);
        foreach (var t in Items(last, "tasks").Where(t => recipes.Contains(Text(t, "recipeId"))))
            last = (await SendAsync(HttpMethod.Put, $"{url}/tasks/{t.GetProperty("taskOrder").GetInt32()}/done", null, u)).Body;
        return last;
    }

    private async Task<(decimal Free, decimal Held, string? Expiry)> RowAsync(Session u, string ingredient)
    {
        var row = Items(await GetAsync("/api/fridge", u)).SingleOrDefault(i => Text(i, "ingredientId") == ingredient);
        return row.ValueKind == JsonValueKind.Undefined ? (0, 0, null) : (Num(row, "quantity"), Num(row, "heldQuantity"), Text(row, "nearestExpiryDate"));
    }

    private async Task HoldCasesAsync(Session u)
    {
        var day = DateTimeOffset.UtcNow.AddHours(7);
        string Date(int days) => day.AddDays(days).ToString("yyyy-MM-dd");
        async Task RefillAsync()
        {
            await FillFridgeAsync(u, Canh, 1, expiry: Date(5));
            await FillFridgeAsync(u, Rau, 1, expiry: Date(5));
            foreach (var (id, quantity) in new[] { ("nuoc_mam", 55m), ("toi", 35m), ("muoi", 8m), ("dau_an", 45m) })
                await SendAsync(HttpMethod.Put, $"/api/fridge/{id}", new { quantity, nearestExpiryDate = Date(5) }, u);
        }
        var meal = MealBody((Canh, 4), (Rau, 3));

        await CaseAsync("GN01", "Bật bếp mâm 2 món, tủ có đúng 55 ml nước mắm", "Tủ còn 0, giữ 55: canh 45, rau 10", async () =>
        {
            await RefillAsync();
            var (start, url) = await StartSessionAsync(u, meal);
            var row = await RowAsync(u, "nuoc_mam");
            decimal Held(string recipe) => Num(Items(start.Body, "ingredients").Single(i => Text(i, "recipeId") == recipe && Text(i, "ingredientId") == "nuoc_mam"), "heldQuantity");
            var enough = Items(start.Body, "ingredients").All(i => Flag(i, "isEnough"));
            await SendAsync(HttpMethod.Post, url + "/cancel", null, u);
            return (start.Status == 200 && row is { Free: 0, Held: 55 } && Held(Canh) == 45 && Held(Rau) == 10 && enough,
                $"Tủ {row.Free:0}, giữ {row.Held:0}: canh {Held(Canh):0}, rau {Held(Rau):0}");
        });
        await CaseAsync("GN02", "Đang nấu thì bấm \"đã nấu\" món khác, xóa cá, sửa nước mắm trong tủ", "Món khác báo thiếu. Buổi nấu vẫn xong, không đụng tới 5 ml vừa nhập", async () =>
        {
            await RefillAsync();
            var (_, url) = await StartSessionAsync(u, meal);
            var other = await SendAsync(HttpMethod.Post, $"/api/recipes/{Rau}/cooked", new { requestId = Guid.NewGuid() }, u);
            await SendAsync(HttpMethod.Delete, "/api/fridge/ca_loc", null, u);
            await SendAsync(HttpMethod.Put, "/api/fridge/nuoc_mam", new { quantity = 5 }, u);
            var done = await FinishAsync(u, url, Canh, Rau);
            var (sauce, fish) = (await RowAsync(u, "nuoc_mam"), await RowAsync(u, "ca_loc"));
            return (other.Status == 409 && Text(done, "status") == "done" && sauce is { Free: 5, Held: 0 } && fish is { Free: 0, Held: 0 },
                $"Món khác HTTP {other.Status}, buổi nấu {Text(done, "status")}, nước mắm còn {sauce.Free:0}, cá còn {fish.Free:0}");
        });
        await CaseAsync("GN03", "Xong rau rồi hủy, hủy hai lần", "Rau coi như đã dùng, đồ của canh trả lại đúng một lần, đúng hạn cũ", async () =>
        {
            await RefillAsync();
            var (_, url) = await StartSessionAsync(u, meal);
            await SendAsync(HttpMethod.Delete, "/api/fridge/ca_loc", null, u);
            await FinishAsync(u, url, Rau);
            await SendAsync(HttpMethod.Post, url + "/cancel", null, u);
            await SendAsync(HttpMethod.Post, url + "/cancel", null, u);
            var (fish, sauce, greens) = (await RowAsync(u, "ca_loc"), await RowAsync(u, "nuoc_mam"), await RowAsync(u, "rau_muong"));
            return (fish is { Free: 600, Held: 0 } && fish.Expiry == Date(5) && sauce is { Free: 45, Held: 0 } && greens is { Free: 0, Held: 0 },
                $"Cá {fish.Free:0} g hạn {(fish.Expiry == Date(5) ? "giữ nguyên" : fish.Expiry)}, nước mắm {sauce.Free:0} ml, rau muống {greens.Free:0} g");
        });
        await CaseAsync("GN04", "Đang nấu thì mua thêm cá hạn xa hơn, rồi hủy", "Cộng lại 900 g, lấy hạn gần nhất", async () =>
        {
            await RefillAsync();
            var (_, url) = await StartSessionAsync(u, meal);
            await SendAsync(HttpMethod.Post, "/api/fridge", new { ingredientId = "ca_loc", quantity = 300, nearestExpiryDate = Date(9) }, u);
            await SendAsync(HttpMethod.Post, url + "/cancel", null, u);
            var fish = await RowAsync(u, "ca_loc");
            return (fish is { Free: 900, Held: 0 } && fish.Expiry == Date(5), $"{fish.Free:0} g, hạn {(fish.Expiry == Date(5) ? "gần nhất" : fish.Expiry)}");
        });
        await CaseAsync("GN05", "Phần đang giữ hết hạn, trong tủ đã có cá mới, rồi hủy", "Chỉ còn 300 g cá mới, không trộn đồ hết hạn", async () =>
        {
            await RefillAsync();
            var (start, url) = await StartSessionAsync(u, meal);
            var id = Guid.Parse(Id(start.Body));
            await _db.CookingSessionIngredients.Where(i => i.SessionId == id && i.IngredientId == "ca_loc")
                .ExecuteUpdateAsync(x => x.SetProperty(i => i.HeldExpiryDate, DateOnly.FromDateTime(day.AddDays(-1).DateTime)));
            await SendAsync(HttpMethod.Post, "/api/fridge", new { ingredientId = "ca_loc", quantity = 300, nearestExpiryDate = Date(9) }, u);
            await SendAsync(HttpMethod.Post, url + "/cancel", null, u);
            var fish = await RowAsync(u, "ca_loc");
            return (fish is { Free: 300, Held: 0 } && fish.Expiry == Date(9), $"{fish.Free:0} g");
        });
        await CaseAsync("GN06", "Bật bếp và bấm \"đã nấu\" cùng một món cùng lúc, tủ chỉ đủ một lần", "Đúng một cái được, cá không âm và không mất", async () =>
        {
            var results = new List<string>();
            var ok = true;
            for (var n = 0; n < 5; n++)
            {
                await RefillAsync();
                var s = (await SendAsync(HttpMethod.Post, "/api/cooking-sessions", SessionBody(Canh, 4), u)).Body;
                var url = $"/api/cooking-sessions/{Id(s)}";
                foreach (var i in Items(s, "ingredients")) await SendAsync(HttpMethod.Put, $"{url}/recipes/{Canh}/ingredients/{Text(i, "ingredientId")}", new { isPrepared = true }, u);
                var race = await Task.WhenAll(SendAsync(HttpMethod.Post, url + "/start", null, u),
                    SendAsync(HttpMethod.Post, $"/api/recipes/{Canh}/cooked", new { requestId = Guid.NewGuid() }, u));
                var fish = await RowAsync(u, "ca_loc");
                ok &= race.Count(r => r.Status == 200) == 1 && race.Count(r => r.Status == 409) == 1 && fish.Free == 0 && fish.Held == (race[0].Status == 200 ? 600 : 0);
                results.Add($"{race[0].Status}/{race[1].Status}");
                await SendAsync(HttpMethod.Post, url + "/cancel", null, u);
            }
            return (ok, string.Join(", ", results));
        });
        await CaseAsync("GN07", "Cần 10 g hành lá, tủ chỉ có 4 g, tick hết rồi bật bếp", "HTTP 409, ghi rõ hành lá thiếu 6 g", async () =>
        {
            var id = Text((await SendAsync(HttpMethod.Post, "/api/recipes", NewRecipe(), u)).Body, "recipeId")!;
            foreach (var (item, quantity) in new[] { ("trung_ga", 3m), ("ca_chua", 2m), ("hanh_la", 4m) }) await SetStockAsync(u, item, quantity);
            var (start, url) = await StartSessionAsync(u, SessionBody(id, 2));
            await SendAsync(HttpMethod.Post, url + "/cancel", null, u);
            var row = await RowAsync(u, "hanh_la");
            return (start.Status == 409 && Text(start.Body, "message") == "Tủ không đủ: Hành lá thiếu 6 g." && row is { Free: 4, Held: 0 }, $"HTTP {start.Status}, {Text(start.Body, "message")}");
        });
        await CaseAsync("GN08", "Buổi nấu đang bị khóa (như lúc xếp lịch lâu) thì có sửa được tủ không. Tủ bị khóa thì có tạo được buổi nấu không", "Cả hai đều được ngay", async () =>
        {
            async Task<(int Status, long Ms)> WhileLocked(string name, Func<Task<Reply>> call)
            {
                await using var hold = await _db.Database.BeginTransactionAsync();
                var resource = $"BepCoSan:{name}:{u.Id:D}";
                await _db.Database.ExecuteSqlAsync($"EXEC sys.sp_getapplock @Resource={resource}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=5000;");
                var watch = Stopwatch.StartNew();
                var reply = await call();
                return (reply.Status, watch.ElapsedMilliseconds);
            }
            var fridge = await WhileLocked("CookingSession", () => SendAsync(HttpMethod.Put, "/api/fridge/toi", new { quantity = 50 }, u));
            var create = await WhileLocked("Inventory", () => SendAsync(HttpMethod.Post, "/api/cooking-sessions", SessionBody(Rau, 3), u));
            await CancelAsync(u, await GetAsync("/api/cooking-sessions/current", u));
            return (fridge.Status == 204 && create.Status == 201 && Math.Max(fridge.Ms, create.Ms) < 5000, $"Sửa tủ HTTP {fridge.Status}, tạo buổi nấu HTTP {create.Status}");
        });
    }

    private async Task OptionalCasesAsync(Session u)
    {
        await FillFridgeAsync(u, Rau, 1, ["dau_hao"]);
        await CaseAsync("PH01", "Gợi ý báo nấu được (thiếu dầu hào), bấm \"đã nấu\" luôn, không gửi skipIngredientIds", "HTTP 200, báo dầu hào không dùng, rau trừ về 0", async () =>
        {
            var can = Flag(Find(await GetAsync("/api/recipes/suggestions", u), "recipeId", Rau), "canCook");
            var r = await SendAsync(HttpMethod.Post, $"/api/recipes/{Rau}/cooked", new { requestId = Guid.NewGuid() }, u);
            var notUsed = r.Status == 200 ? string.Join(", ", r.Body.GetProperty("notUsed").EnumerateArray().Select(x => x.GetString())) : "";
            return (can && r.Status == 200 && notUsed == "Dầu hào" && await StockAsync(u, "rau_muong") == 0, $"canCook {can}, HTTP {r.Status}, không dùng: {notUsed}");
        });
        await CaseAsync("PH02", "Lấy skipIngredientIds của phần gợi ý để tạo buổi nấu", "Nấu được tới cuối", async () =>
        {
            await FillFridgeAsync(u, Rau, 1, ["dau_hao"]);
            var skip = Find(await GetAsync("/api/recipes/suggestions", u), "recipeId", Rau).GetProperty("skipIngredientIds").EnumerateArray().Select(x => x.GetString()!).ToArray();
            var done = await CookAllAsync(u, (await SendAsync(HttpMethod.Post, "/api/cooking-sessions", SessionBody(Rau, 3, skip: skip), u)).Body);
            return (string.Join(",", skip) == "dau_hao" && Text(done, "status") == "done", $"Bỏ {string.Join(",", skip)}, {Text(done, "status")}");
        });
        await CaseAsync("PH03", "Không ăn được cá và dầu hào, xin gợi ý món khác", "Không còn canh chua, rau muống vẫn có và tự bỏ dầu hào", async () =>
        {
            var list = Items(await GetAsync("/api/recipes/suggestions?exclude=ca_loc&exclude=dau_hao", u));
            var greens = list.Single(r => Text(r, "recipeId") == Rau);
            var skip = string.Join(",", greens.GetProperty("skipIngredientIds").EnumerateArray().Select(x => x.GetString()));
            return (list.All(r => Text(r, "recipeId") != Canh) && skip.Split(',')[0] == "dau_hao", $"Còn {list.Count} món, rau muống bỏ {skip}");
        });
        // Món này dầu hào là thành phần chính, còn ở rau muống là đồ phụ
        var beef = Text((await SendAsync(HttpMethod.Post, "/api/recipes", NewRecipe("Bò xào dầu hào", "dau_hao", 20), u)).Body, "recipeId")!;
        object Both() => new { recipes = new[] { new { recipeId = beef, servings = 2 }, new { recipeId = Rau, servings = 3 } } };
        await CaseAsync("PH04", "Dầu hào là chính ở món bò (20 ml), là phụ ở rau muống (15 ml)", "Chỉ gợi ý thay 15 ml của rau, tức 7,5 ml nước mắm", async () =>
        {
            await FillFridgeAsync(u, Rau, 1, ["dau_hao"]);
            await SetStockAsync(u, "nuoc_mam", 15);
            var item = Find((await SendAsync(HttpMethod.Post, "/api/recipes/check-many", Both(), u)).Body.GetProperty("ingredients"), "ingredientId", "dau_hao");
            var swap = Items(item, "substitutes").Single();
            var where = string.Join(",", item.GetProperty("optionalInRecipeIds").EnumerateArray().Select(x => x.GetString()));
            return (Num(swap, "requiredQuantity") == 7.5m && where == Rau && !Flag(item, "isOptional"), $"Cần thay {Num(swap, "requiredQuantity"):0.#} ml, bỏ được ở: {where}");
        });
        await CaseAsync("PH05", "Tủ có 15 ml nước mắm, rau muống đã cần 10 ml", "Chỉ còn 5 ml để thay, báo không đủ", async () =>
        {
            var item = Find((await SendAsync(HttpMethod.Post, "/api/recipes/check-many", Both(), u)).Body.GetProperty("ingredients"), "ingredientId", "dau_hao");
            var swap = Items(item, "substitutes").Single();
            return (Num(swap, "availableQuantity") == 5 && !Flag(swap, "isEnough"), $"Còn {Num(swap, "availableQuantity"):0} ml, đủ: {Flag(swap, "isEnough")}");
        });
        await CaseAsync("PH06", "Tủ có đúng 20 ml dầu hào cho món bò", "canCook = true (bỏ ở rau là nấu được), còn 19 ml thì false", async () =>
        {
            foreach (var (id, quantity) in new[] { ("ca_chua", 2m), ("hanh_la", 10m), ("dau_hao", 20m) }) await SetStockAsync(u, id, quantity);
            var yes = Flag((await SendAsync(HttpMethod.Post, "/api/recipes/check-many", Both(), u)).Body, "canCook");
            await SetStockAsync(u, "dau_hao", 19);
            var no = Flag((await SendAsync(HttpMethod.Post, "/api/recipes/check-many", Both(), u)).Body, "canCook");
            return (yes && !no, $"20 ml: {yes}, 19 ml: {no}");
        });
        await CaseAsync("PH08", "Nhà hết nước mắm, đường, muối, có đủ cá và me, xem canh chua", "Vẫn gợi ý là nấu được, bấm \"đã nấu\" được. Hết me thì không", async () =>
        {
            await FillFridgeAsync(u, Canh);
            foreach (var id in new[] { "nuoc_mam", "duong", "muoi" }) await SendAsync(HttpMethod.Delete, $"/api/fridge/{id}", null, u);
            var can = Flag(Find(await GetAsync("/api/recipes/suggestions", u), "recipeId", Canh), "canCook");
            var r = await SendAsync(HttpMethod.Post, $"/api/recipes/{Canh}/cooked", new { requestId = Guid.NewGuid() }, u);
            var notUsed = r.Status == 200 ? r.Body.GetProperty("notUsed").GetArrayLength() : 0;
            await FillFridgeAsync(u, Canh);
            await SendAsync(HttpMethod.Delete, "/api/fridge/me", null, u);
            var sour = Flag(Find(await GetAsync("/api/recipes/suggestions", u), "recipeId", Canh), "canCook");
            return (can && r.Status == 200 && notUsed == 3 && !sour, $"Hết gia vị: {can}, HTTP {r.Status}, {notUsed} thứ không dùng. Hết me: {sour}");
        });
        await CaseAsync("PH07", "Thêm món mà mọi nguyên liệu đều là đồ phụ", "HTTP 400", async () =>
        {
            var r = await SendAsync(HttpMethod.Post, "/api/recipes", new { name = "Món lạ", category = "Khác", cookTimeMinutes = 5, servings = 1,
                ingredients = new[] { new { ingredientId = "toi", quantity = 5, isOptional = true } }, steps = new[] { new { content = "Nấu." } } }, u);
            return (r.Status == 400 && Text(r.Body, "code") == "recipe_invalid", $"HTTP {r.Status}, {Text(r.Body, "message")}");
        });
    }
}
