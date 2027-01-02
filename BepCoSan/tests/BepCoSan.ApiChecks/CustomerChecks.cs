using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.ApiChecks;

// KHACH: các chức năng của khách. Mỗi ca có mã, chạy hết rồi mới báo, và ghi kết quả ra tests/TEST_CASE.md
// Cần nạp đủ DuLieu 1 đến 4 trước khi chạy.
internal sealed partial class ApiChecks
{
    private sealed record CaseResult(string Code, string Title, string Expected, string Actual, bool Passed);

    private readonly List<CaseResult> _cases = [];
    private const string Canh = "canh_chua_ca_loc";
    private const string Rau = "rau_muong_xao_toi";

    // Chạy một ca. Nhận: mã, việc kiểm tra, kết quả mong đợi, hàm trả về (đạt hay không, kết quả thật)
    private async Task CaseAsync(string code, string title, string expected, Func<Task<(bool, string)>> run)
    {
        (bool Passed, string Actual) result;
        try { result = await run(); }
        catch (Exception e) { result = (false, $"{e.GetType().Name}: {e.Message}"); }
        _cases.Add(new(code, title, expected, result.Actual, result.Passed));
        Console.WriteLine($"{(result.Passed ? "PASS" : "FAIL")}: {code} {title} -> {result.Actual}");
    }

    // Ca chỉ cần đúng mã HTTP (và mã lỗi nếu có)
    private Task StatusAsync(string code, string title, int status, HttpMethod method, string path, object? body = null, Session? user = null, string? error = null) =>
        CaseAsync(code, title, error is null ? $"HTTP {status}" : $"HTTP {status}, {error}", async () =>
        {
            var reply = await SendAsync(method, path, body, user);
            var actual = error is null ? null : Text(reply.Body, "code");
            return (reply.Status == status && actual == error, actual is null ? $"HTTP {reply.Status}" : $"HTTP {reply.Status}, {actual}");
        });

    private static string? Text(JsonElement e, string name) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    private static bool Flag(JsonElement e, string name) => e.GetProperty(name).GetBoolean();
    private static decimal Num(JsonElement e, string name) => e.GetProperty(name).GetDecimal();
    private static List<JsonElement> Items(JsonElement e, string? name = null) => [.. (name is null ? e : e.GetProperty(name)).EnumerateArray()];
    private async Task<JsonElement> GetAsync(string path, Session? user = null) => (await SendAsync(HttpMethod.Get, path, null, user)).Body;

    // Đổ tủ: đủ nguyên liệu của một món nhân với số lần, trừ các mã trong without
    private async Task FillFridgeAsync(Session user, string recipe, int times = 1, string[]? without = null, string? expiry = null)
    {
        foreach (var i in Items(await GetAsync($"/api/recipes/{recipe}"), "ingredients"))
        {
            var id = Text(i, "ingredientId")!;
            if (without?.Contains(id) == true) continue;
            var body = new { ingredientId = id, quantity = Num(i, "quantity") * times, nearestExpiryDate = expiry };
            if ((await SendAsync(HttpMethod.Post, "/api/fridge", body, user)).Status == 409)
                await SendAsync(HttpMethod.Put, $"/api/fridge/{id}", new { body.quantity, body.nearestExpiryDate }, user);
        }
    }

    private static object One(string recipe, int servings, params string[] skip) =>
        new { recipes = new[] { new { recipeId = recipe, servings, skipIngredientIds = skip } } };

    private static object SessionBody(string recipe, int servings, string mode = "fast", bool together = true, int burners = 2, params string[] skip) =>
        new { mode, together, burners, recipes = new[] { new { recipeId = recipe, servings, skipIngredientIds = skip } } };

    private async Task CancelAsync(Session user, JsonElement session) =>
        await SendAsync(HttpMethod.Post, $"/api/cooking-sessions/{Text(session, "sessionId")}/cancel", null, user);

    // Soạn đủ, bật bếp, bấm xong hết các việc. Trả: buổi nấu sau cùng
    private async Task<JsonElement> CookAllAsync(Session user, JsonElement session)
    {
        var url = $"/api/cooking-sessions/{Text(session, "sessionId")}";
        foreach (var i in Items(session, "ingredients").Where(i => !Flag(i, "isSkipped")))
            await SendAsync(HttpMethod.Put, $"{url}/recipes/{Text(i, "recipeId")}/ingredients/{Text(i, "ingredientId")}", new { isPrepared = true }, user);
        var started = await SendAsync(HttpMethod.Post, url + "/start", null, user);
        Check(started.Status == 200, $"Không bật bếp được: {started.Body}");
        var last = started.Body;
        foreach (var t in Items(session, "tasks")) last = (await SendAsync(HttpMethod.Put, $"{url}/tasks/{t.GetProperty("taskOrder").GetInt32()}/done", null, user)).Body;
        return last;
    }

    private static object NewRecipe(string name = "Trứng xào cà chua", string ingredient = "trung_ga", decimal quantity = 3, object? steps = null, bool tomatoOptional = false) => new
    {
        name, category = "Món xào", cookTimeMinutes = 15, servings = 2,
        ingredients = new object[] { new { ingredientId = ingredient, quantity, isOptional = false }, new { ingredientId = "ca_chua", quantity = 2, isOptional = tomatoOptional }, new { ingredientId = "hanh_la", quantity = 10, isOptional = true } },
        steps = steps ?? new object[]
        {
            new { content = "Cắt múi cà chua, đập trứng ra tô.", activeFast = 4, techniques = new[] { new { techniqueId = "cat_mui", ingredientId = "ca_chua" } }, ingredients = new[] { new { ingredientId = "ca_chua" } } },
            new { content = "Xào cà chua rồi đổ trứng vào.", activeFast = 5, heatLevel = 2, doneSign = "Trứng vừa đông" },
            new { content = "Tắt bếp, rắc hành lá.", activeFast = 1, heatLevel = 0 }
        }
    };

    public async Task CustomerAsync()
    {
        Check(await _db.RecipeStepIngredients.AnyAsync(i => i.RecipeId == Canh), "Chưa nạp dữ liệu mẫu. Chạy DuLieu 1 đến 4 trước.");
        await AccountCasesAsync();
        var a = await RegisterAsync();
        var b = await RegisterAsync();
        await PermissionCasesAsync(a, b);
        await FridgeCasesAsync(await RegisterAsync());
        await RecipeCasesAsync(a, b);
        await SuggestionCasesAsync(await RegisterAsync());
        await SkipCasesAsync(await RegisterAsync());
        await HoldCasesAsync(await RegisterAsync());
        await OptionalCasesAsync(await RegisterAsync());
        await TwoCookCasesAsync(await RegisterAsync());
        await PotCasesAsync(await RegisterAsync(), b);
        await MeasureCasesAsync(a);
        await TimeCasesAsync(await RegisterAsync());
        await HistoryCasesAsync(await RegisterAsync());
        WriteReport();
        var failed = _cases.Count(c => !c.Passed);
        Check(failed == 0, $"{failed}/{_cases.Count} ca không đạt.");
    }

    private async Task AccountCasesAsync()
    {
        var email = $"{_prefix}.tk@example.invalid";
        var password = Guid.NewGuid().ToString("N");
        object Account(string mail, string pass, string name = "Khách") => new { displayName = name, email = mail, password = pass };
        const string register = "/api/auth/register", login = "/api/auth/login", refresh = "/api/auth/refresh";

        await CaseAsync("TK01", "Đăng ký tài khoản mới", "HTTP 201, không trả mật khẩu", async () =>
        {
            var r = await SendAsync(HttpMethod.Post, register, Account(email, password));
            if (r.Status == 201) _users.Add(r.Body.GetProperty("userId").GetGuid());
            return (r.Status == 201 && !r.Body.GetRawText().Contains("assword"), $"HTTP {r.Status}");
        });
        await StatusAsync("TK02", "Đăng ký email đã có, viết hoa", 409, HttpMethod.Post, register, Account(email.ToUpperInvariant(), password));
        await StatusAsync("TK03", "Đăng ký email sai dạng", 400, HttpMethod.Post, register, Account("khong-phai-email", password));
        await StatusAsync("TK04", "Đăng ký mật khẩu 7 ký tự", 400, HttpMethod.Post, register, Account("x" + email, "1234567"));
        await StatusAsync("TK05", "Đăng ký tên toàn khoảng trắng", 400, HttpMethod.Post, register, Account("x" + email, password, "   "));
        await CaseAsync("TK06", "Đăng nhập sai mật khẩu và đăng nhập email lạ", "Cùng HTTP 401, cùng câu báo lỗi", async () =>
        {
            var wrong = await SendAsync(HttpMethod.Post, login, new { email, password = password + "x" });
            var unknown = await SendAsync(HttpMethod.Post, login, new { email = "la" + email, password });
            return (wrong.Status == 401 && unknown.Status == 401 && Text(wrong.Body, "title") == Text(unknown.Body, "title"), $"HTTP {wrong.Status} và {unknown.Status}");
        });
        var phone = (await SendAsync(HttpMethod.Post, login, new { email, password })).Body;
        var tablet = (await SendAsync(HttpMethod.Post, login, new { email, password })).Body;
        await CaseAsync("TK07", "Access token hỏng hoặc không có token", "HTTP 401", async () =>
        {
            var none = await SendAsync(HttpMethod.Get, "/api/auth/me");
            var bad = await SendAsync(HttpMethod.Get, "/api/auth/me", null, new Session(Guid.Empty, Text(phone, "accessToken")![..^4] + "abcd"));
            return (none.Status == 401 && bad.Status == 401, $"HTTP {none.Status} và {bad.Status}");
        });
        await CaseAsync("TK08", "Mở lại app, tự đăng nhập bằng refresh token", "HTTP 200, token mới dùng được, hạn dời thêm 90 ngày", async () =>
        {
            var r = await SendAsync(HttpMethod.Post, refresh, new { refreshToken = Text(phone, "refreshToken") });
            var me = await SendAsync(HttpMethod.Get, "/api/auth/me", null, new Session(Guid.Empty, Text(r.Body, "accessToken")!));
            var days = (r.Body.GetProperty("refreshExpiresAt").GetDateTimeOffset() - DateTimeOffset.UtcNow).TotalDays;
            return (r.Status == 200 && me.Status == 200 && days is > 89.9 and < 90.1, $"HTTP {r.Status}, hạn còn {days:0} ngày");
        });
        await StatusAsync("TK09", "Refresh token bịa", 401, HttpMethod.Post, refresh, new { refreshToken = new string('A', 64) });
        await CaseAsync("TK10", "Database chỉ lưu mã băm của refresh token", "Không tìm thấy token gốc", async () =>
        {
            var raw = Text(phone, "refreshToken");
            var found = await _db.RefreshTokens.AnyAsync(t => t.TokenHash == raw);
            return (!found, found ? "Lưu token gốc" : "Chỉ có mã băm");
        });
        await CaseAsync("TK11", "Đăng xuất điện thoại, máy tính bảng vẫn dùng được", "Điện thoại 401, máy tính bảng 200", async () =>
        {
            await SendAsync(HttpMethod.Post, "/api/auth/logout", new { refreshToken = Text(phone, "refreshToken") });
            var p = await SendAsync(HttpMethod.Post, refresh, new { refreshToken = Text(phone, "refreshToken") });
            var t = await SendAsync(HttpMethod.Post, refresh, new { refreshToken = Text(tablet, "refreshToken") });
            return (p.Status == 401 && t.Status == 200, $"{p.Status} và {t.Status}");
        });
        await CaseAsync("TK12", "Quá 90 ngày không mở app", "HTTP 401, phải đăng nhập lại", async () =>
        {
            var id = _users[^1];
            await _db.RefreshTokens.Where(t => t.UserId == id).ExecuteUpdateAsync(s => s.SetProperty(t => t.ExpiresAt, DateTimeOffset.UtcNow.AddSeconds(-1)));
            var r = await SendAsync(HttpMethod.Post, refresh, new { refreshToken = Text(tablet, "refreshToken") });
            return (r.Status == 401, $"HTTP {r.Status}");
        });
    }

    private async Task PermissionCasesAsync(Session a, Session b)
    {
        await CaseAsync("PQ01", "Gọi mọi API cá nhân mà không đăng nhập", "Tất cả HTTP 401", async () =>
        {
            var id = Guid.NewGuid();
            (HttpMethod, string)[] apis =
            [
                (HttpMethod.Get, "/api/auth/me"), (HttpMethod.Get, "/api/fridge"), (HttpMethod.Post, "/api/fridge"), (HttpMethod.Put, "/api/fridge/toi"), (HttpMethod.Delete, "/api/fridge/toi"),
                (HttpMethod.Get, "/api/shopping"), (HttpMethod.Post, "/api/shopping"), (HttpMethod.Put, "/api/shopping/toi"), (HttpMethod.Delete, "/api/shopping/toi"), (HttpMethod.Post, "/api/shopping/toi/bought"), (HttpMethod.Post, "/api/shopping/from-meal"),
                (HttpMethod.Get, $"/api/recipes/{Canh}/check"), (HttpMethod.Post, "/api/recipes/check-many"), (HttpMethod.Post, $"/api/recipes/{Canh}/cooked"), (HttpMethod.Get, "/api/recipes/suggestions"),
                (HttpMethod.Post, "/api/recipes"), (HttpMethod.Put, $"/api/recipes/{Canh}"), (HttpMethod.Delete, $"/api/recipes/{Canh}"),
                (HttpMethod.Get, "/api/favorites"), (HttpMethod.Put, $"/api/favorites/{Canh}"), (HttpMethod.Delete, $"/api/favorites/{Canh}"), (HttpMethod.Get, "/api/cooking-history"),
                (HttpMethod.Post, "/api/cooking-sessions"), (HttpMethod.Get, "/api/cooking-sessions/current"), (HttpMethod.Get, $"/api/cooking-sessions/{id}"), (HttpMethod.Post, $"/api/cooking-sessions/{id}/start"),
                (HttpMethod.Put, $"/api/cooking-sessions/{id}/tasks/1/done"), (HttpMethod.Post, $"/api/cooking-sessions/{id}/busy"), (HttpMethod.Post, $"/api/cooking-sessions/{id}/cancel"), (HttpMethod.Put, $"/api/cooking-sessions/{id}/recipes/{Canh}/ingredients/me")
            ];
            var open = new List<string>();
            foreach (var (method, path) in apis)
                if ((await SendAsync(method, path, method == HttpMethod.Get || method == HttpMethod.Delete ? null : new { })).Status != 401) open.Add($"{method} {path}");
            return (open.Count == 0, open.Count == 0 ? $"{apis.Length}/{apis.Length} API trả 401" : string.Join(", ", open));
        });
        var mine = Text((await SendAsync(HttpMethod.Post, "/api/recipes", NewRecipe(), a)).Body, "recipeId")!;
        await CaseAsync("PQ02", "Người khác xem, sửa, xóa, so tủ, nấu, thích món riêng của mình", "Tất cả HTTP 404", async () =>
        {
            var codes = new List<int>
            {
                (await SendAsync(HttpMethod.Get, $"/api/recipes/{mine}")).Status, (await SendAsync(HttpMethod.Get, $"/api/recipes/{mine}", null, b)).Status,
                (await SendAsync(HttpMethod.Put, $"/api/recipes/{mine}", NewRecipe(), b)).Status, (await SendAsync(HttpMethod.Delete, $"/api/recipes/{mine}", null, b)).Status,
                (await SendAsync(HttpMethod.Get, $"/api/recipes/{mine}/check", null, b)).Status, (await SendAsync(HttpMethod.Post, "/api/recipes/check-many", One(mine, 2), b)).Status,
                (await SendAsync(HttpMethod.Post, $"/api/recipes/{mine}/cooked", new { requestId = Guid.NewGuid() }, b)).Status,
                (await SendAsync(HttpMethod.Post, "/api/cooking-sessions", SessionBody(mine, 2), b)).Status, (await SendAsync(HttpMethod.Put, $"/api/favorites/{mine}", null, b)).Status
            };
            return (codes.All(c => c == 404), string.Join(", ", codes));
        });
        await CaseAsync("PQ03", "Món riêng có lẫn vào danh sách, gợi ý của người khác không", "Chỉ chủ món thấy", async () =>
        {
            bool Has(JsonElement list) => Items(list).Any(r => Text(r, "recipeId") == mine);
            var own = Has(await GetAsync("/api/recipes", a));
            var leak = Has(await GetAsync("/api/recipes", b)) || Has(await GetAsync("/api/recipes")) || Has(await GetAsync("/api/recipes/suggestions", b));
            return (own && !leak, $"Chủ thấy: {own}, lộ ra ngoài: {leak}");
        });
        await StatusAsync("PQ04", "Khách sửa món có sẵn của app", 403, HttpMethod.Put, $"/api/recipes/{Canh}", NewRecipe(), a, "recipe_read_only");
        await StatusAsync("PQ05", "Khách xóa món có sẵn của app", 403, HttpMethod.Delete, $"/api/recipes/{Canh}", null, a, "recipe_read_only");
    }

    private async Task FridgeCasesAsync(Session u)
    {
        await CaseAsync("TL01", "Thêm số lượng 0, âm, 3 số lẻ, quá lớn", "Tất cả HTTP 400", async () =>
        {
            var codes = new List<int>();
            foreach (var quantity in new[] { 0m, -5m, 1.234m, 100000000m })
                codes.Add((await SendAsync(HttpMethod.Post, "/api/fridge", new { ingredientId = "toi", quantity }, u)).Status);
            return (codes.All(c => c == 400), string.Join(", ", codes));
        });
        await StatusAsync("TL02", "Thêm nguyên liệu không có trong danh mục", 404, HttpMethod.Post, "/api/fridge", new { ingredientId = "khong_co", quantity = 1 }, u);
        await StatusAsync("TL03", "Thêm tỏi lần đầu", 201, HttpMethod.Post, "/api/fridge", new { ingredientId = "toi", quantity = 50 }, u);
        await StatusAsync("TL04", "Thêm tỏi khi tủ đang còn tỏi", 409, HttpMethod.Post, "/api/fridge", new { ingredientId = "toi", quantity = 10 }, u);
        await CaseAsync("TL05", "Nấu hết rồi thêm lại đồ đang còn 0", "HTTP 201, số mới là 20", async () =>
        {
            await FillFridgeAsync(u, Rau);
            await SendAsync(HttpMethod.Put, "/api/fridge/rau_muong", new { quantity = 500 }, u);
            var cooked = await SendAsync(HttpMethod.Post, $"/api/recipes/{Rau}/cooked", new { requestId = Guid.NewGuid() }, u);
            var before = await StockAsync(u, "rau_muong");
            var r = await SendAsync(HttpMethod.Post, "/api/fridge", new { ingredientId = "rau_muong", quantity = 20 }, u);
            return (cooked.Status == 200 && before == 0 && r.Status == 201 && await StockAsync(u, "rau_muong") == 20, $"HTTP {r.Status}, từ {before:0} thành {await StockAsync(u, "rau_muong"):0}");
        });
        await CaseAsync("TL06", "Đồ đã hết hạn có được tính là đủ không", "Không tính, báo riêng số đã hết hạn", async () =>
        {
            await FillFridgeAsync(u, Rau, expiry: "2020-01-01");
            var check = await GetAsync($"/api/recipes/{Rau}/check", u);
            var item = Find(check.GetProperty("ingredients"), "ingredientId", "rau_muong");
            return (!Flag(check, "isEnough") && Num(item, "availableQuantity") == 0 && Num(item, "expiredQuantity") == 500, $"Có {Num(item, "availableQuantity"):0} g, hết hạn {Num(item, "expiredQuantity"):0} g");
        });
        await CaseAsync("TL07", "Mua rau mới khi rau cũ đã hết hạn", "Bỏ 500 g cũ, tủ còn 300 g với hạn mới", async () =>
        {
            await SendAsync(HttpMethod.Post, "/api/shopping", new { ingredientId = "rau_muong", quantity = 300 }, u);
            var r = (await SendAsync(HttpMethod.Post, "/api/shopping/rau_muong/bought", new { quantity = 300, expiryDate = "2099-05-01" }, u)).Body;
            var item = Find(await GetAsync("/api/fridge", u), "ingredientId", "rau_muong");
            return (Num(r, "discardedQuantity") == 500 && Num(item, "quantity") == 300 && Text(item, "nearestExpiryDate") == "2099-05-01", $"Bỏ {Num(r, "discardedQuantity"):0} g, còn {Num(item, "quantity"):0} g, hạn {Text(item, "nearestExpiryDate")}");
        });
        await CaseAsync("TL08", "Mua thêm rau có hạn xa hơn rau đang có", "Giữ hạn gần nhất", async () =>
        {
            await SendAsync(HttpMethod.Post, "/api/shopping", new { ingredientId = "rau_muong", quantity = 100 }, u);
            await SendAsync(HttpMethod.Post, "/api/shopping/rau_muong/bought", new { quantity = 100, expiryDate = "2099-09-09" }, u);
            var item = Find(await GetAsync("/api/fridge", u), "ingredientId", "rau_muong");
            return (Num(item, "quantity") == 400 && Text(item, "nearestExpiryDate") == "2099-05-01", $"{Num(item, "quantity"):0} g, hạn {Text(item, "nearestExpiryDate")}");
        });
    }

    private async Task RecipeCasesAsync(Session a, Session b)
    {
        var canh = await GetAsync($"/api/recipes/{Canh}");
        var steps = Items(canh, "steps");
        await CaseAsync("MA01", "Kỹ thuật trong bước 1 canh chua đúng thứ tự làm", "Làm sạch cá, Cắt khúc", async () =>
        {
            await Task.CompletedTask;
            var names = string.Join(", ", Items(steps[0], "techniques").Select(t => Text(t, "name")));
            return (names == "Làm sạch cá, Cắt khúc", names);
        });
        await CaseAsync("MA02", "Cỡ cắt theo đúng nguyên liệu", "Cá dày 3 cm, thơm dày 1 cm, ớt dày 3 mm", async () =>
        {
            await Task.CompletedTask;
            string? Size(int step, string id) => Text(Items(steps[step], "techniques").Last(t => Text(t, "ingredientId") == id), "size");
            var text = $"Cá {Size(0, "ca_loc")}, thơm {Size(1, "thom")}, ớt {Size(1, "ot")}";
            return (text == "Cá dày 3 cm, thơm dày 1 cm, ớt dày 3 mm", text);
        });
        await CaseAsync("MA03", "Bước nêm ghi rõ lượng", "Nước mắm 30 ml, đường 20 g", async () =>
        {
            await Task.CompletedTask;
            var list = Items(steps[8], "ingredients");
            var fish = list.Single(i => Text(i, "ingredientId") == "nuoc_mam");
            var sugar = list.Single(i => Text(i, "ingredientId") == "duong");
            return (Num(fish, "quantity") == 30 && Num(sugar, "quantity") == 20, $"Nước mắm {Num(fish, "quantity"):0} ml, đường {Num(sugar, "quantity"):0} g");
        });
        var id = "";
        await CaseAsync("MA04", "Khách thêm món, chỉ nhập số phút nhanh", "HTTP 201, tự điền số còn lại, xếp lịch được", async () =>
        {
            var r = await SendAsync(HttpMethod.Post, "/api/recipes", NewRecipe(), a);
            id = Text(r.Body, "recipeId")!;
            var first = Items(r.Body, "steps")[0];
            return (r.Status == 201 && Flag(r.Body, "isMine") && Flag(r.Body, "hasTiming") && Num(first, "activeSlow") == 6, $"HTTP {r.Status}, nhanh 4 phút, chậm {Num(first, "activeSlow")} phút");
        });
        await CaseAsync("MA05", "Thêm món với dữ liệu sai (9 kiểu)", "Tất cả HTTP 400", async () =>
        {
            object Steps(object step) => new[] { step };
            object[] bad =
            [
                NewRecipe(name: " "), NewRecipe(quantity: 0), NewRecipe(ingredient: "khong_co"), NewRecipe(ingredient: "ca_chua"), NewRecipe(steps: Array.Empty<object>()),
                NewRecipe(steps: new object?[] { null }), NewRecipe(steps: Steps(new { content = "x", techniques = new[] { new { techniqueId = "khong_co" } } })),
                NewRecipe(steps: Steps(new { content = "x", ingredients = new[] { new { ingredientId = "toi" } } })), NewRecipe(steps: Steps(new { content = "x", activeFast = 5, activeSlow = 2 }))
            ];
            var codes = new List<int>();
            foreach (var body in bad) codes.Add((await SendAsync(HttpMethod.Post, "/api/recipes", body, a)).Status);
            return (codes.All(c => c == 400), string.Join(", ", codes));
        });
        await CaseAsync("MA06", "Khách sửa món của mình", "HTTP 200, giữ mã, đổi tên và số bước", async () =>
        {
            var r = await SendAsync(HttpMethod.Put, $"/api/recipes/{id}", NewRecipe("Trứng xào mới", steps: new[] { new { content = "Xào hết lên.", activeFast = 5, heatLevel = 2 } }), a);
            return (r.Status == 200 && Text(r.Body, "recipeId") == id && Text(r.Body, "name") == "Trứng xào mới" && Items(r.Body, "steps").Count == 1, $"HTTP {r.Status}, {Text(r.Body, "name")}, {Items(r.Body, "steps").Count} bước");
        });
        await CaseAsync("MA07", "Sửa, xóa món đang nấu dở", "Cùng HTTP 409", async () =>
        {
            var s = (await SendAsync(HttpMethod.Post, "/api/cooking-sessions", SessionBody(id, 2), a)).Body;
            var put = await SendAsync(HttpMethod.Put, $"/api/recipes/{id}", NewRecipe(), a);
            var delete = await SendAsync(HttpMethod.Delete, $"/api/recipes/{id}", null, a);
            await CancelAsync(a, s);
            return (put.Status == 409 && delete.Status == 409, $"HTTP {put.Status} và {delete.Status}");
        });
        await CaseAsync("MA08", "Nấu món tự thêm từ đầu tới cuối, rồi sửa món", "Buổi nấu done, sửa được HTTP 200", async () =>
        {
            await FillFridgeAsyncFor(a, id);
            var s = await CookAllAsync(a, (await SendAsync(HttpMethod.Post, "/api/cooking-sessions", SessionBody(id, 2), a)).Body);
            var put = await SendAsync(HttpMethod.Put, $"/api/recipes/{id}", NewRecipe(), a);
            return (Text(s, "status") == "done" && put.Status == 200, $"{Text(s, "status")}, HTTP {put.Status}");
        });
        await CaseAsync("MA09", "Thích một món hai lần", "HTTP 204 cả hai, danh sách chỉ có 1 dòng", async () =>
        {
            var one = await SendAsync(HttpMethod.Put, $"/api/favorites/{id}", null, a);
            var two = await SendAsync(HttpMethod.Put, $"/api/favorites/{id}", null, a);
            var list = Items(await GetAsync("/api/favorites", a));
            return (one.Status == 204 && two.Status == 204 && list.Count == 1 && Flag(await GetAsync($"/api/recipes/{id}", a), "isFavorite"), $"HTTP {one.Status}, {two.Status}, {list.Count} dòng");
        });
        await CaseAsync("MA10", "Thích món có sẵn, người khác có bị đánh dấu theo không", "Chỉ mình thấy dấu thích", async () =>
        {
            await SendAsync(HttpMethod.Put, $"/api/favorites/{Canh}", null, a);
            var mine = Flag(await GetAsync($"/api/recipes/{Canh}", a), "isFavorite");
            var other = Flag(await GetAsync($"/api/recipes/{Canh}", b), "isFavorite");
            await SendAsync(HttpMethod.Delete, $"/api/favorites/{Canh}", null, a);
            var after = Flag(await GetAsync($"/api/recipes/{Canh}", a), "isFavorite");
            return (mine && !other && !after, $"Mình: {mine}, người khác: {other}, sau khi bỏ: {after}");
        });
        await StatusAsync("MA11", "Thích món không tồn tại", 404, HttpMethod.Put, "/api/favorites/khong_co", null, a, "recipe_not_found");
        await CaseAsync("MA12", "Xóa món đã từng nấu", "HTTP 204, mất khỏi danh sách và yêu thích, lịch sử vẫn còn tên", async () =>
        {
            var r = await SendAsync(HttpMethod.Delete, $"/api/recipes/{id}", null, a);
            var gone = (await SendAsync(HttpMethod.Get, $"/api/recipes/{id}", null, a)).Status == 404 && Items(await GetAsync("/api/favorites", a)).Count == 0;
            var old = Items(Items(await GetAsync("/api/cooking-history", a), "items")[0], "recipes")[0];
            return (r.Status == 204 && gone && Text(old, "recipeId") == id && !Flag(old, "isAvailable"), $"HTTP {r.Status}, đã ẩn: {gone}, lịch sử: {Text(old, "name")}");
        });
    }

    private async Task FillFridgeAsyncFor(Session user, string recipe)
    {
        foreach (var i in Items(await GetAsync($"/api/recipes/{recipe}", user), "ingredients")) await SetStockAsync(user, Text(i, "ingredientId")!, Num(i, "quantity"));
    }

    private async Task SuggestionCasesAsync(Session u)
    {
        async Task<JsonElement> Suggest(string query = "") => await GetAsync("/api/recipes/suggestions" + query, u);
        JsonElement Of(JsonElement list, string id) => Find(list, "recipeId", id);
        await CaseAsync("GY01", "Gợi ý khi tủ trống", "Không món nào nấu được", async () =>
        {
            var list = Items(await Suggest());
            return (list.Count >= 11 && list.All(r => !Flag(r, "canCook")), $"{list.Count} món, nấu được {list.Count(r => Flag(r, "canCook"))}");
        });
        await CaseAsync("GY02", "Tủ đủ đồ xào rau muống", "Rau muống đứng đầu, đủ 100%", async () =>
        {
            await FillFridgeAsync(u, Rau);
            var first = Items(await Suggest())[0];
            return (Text(first, "recipeId") == Rau && Flag(first, "isEnough") && Num(first, "matchPercent") == 100, $"{Text(first, "name")}, {Num(first, "matchPercent")}%");
        });
        await CaseAsync("GY03", "Thiếu dầu hào (thành phần phụ)", "Vẫn báo nấu được, ghi rõ thiếu dầu hào", async () =>
        {
            await SendAsync(HttpMethod.Delete, "/api/fridge/dau_hao", null, u);
            var r = Of(await Suggest(), Rau);
            var missing = Items(r, "missing");
            return (Flag(r, "canCook") && !Flag(r, "isEnough") && missing.Count == 1 && Text(missing[0], "ingredientId") == "dau_hao", $"Nấu được: {Flag(r, "canCook")}, thiếu {string.Join(", ", missing.Select(m => Text(m, "name")))}");
        });
        await CaseAsync("GY04", "Cùng cái tủ đó nhưng nấu cho 6 người", "Không đủ, thiếu 500 g rau muống", async () =>
        {
            var r = Of(await Suggest("?servings=6"), Rau);
            var rau = Find(r.GetProperty("missing"), "ingredientId", "rau_muong");
            return (!Flag(r, "canCook") && Num(rau, "missingQuantity") == 500, $"Thiếu {Num(rau, "missingQuantity"):0} g");
        });
        await CaseAsync("GY05", "Rau muống còn 1 ngày là hết hạn", "Có tên trong mục sắp hết hạn", async () =>
        {
            await SendAsync(HttpMethod.Put, "/api/fridge/rau_muong", new { quantity = 500, nearestExpiryDate = DateTimeOffset.UtcNow.AddHours(7).AddDays(1).ToString("yyyy-MM-dd") }, u);
            var soon = Of(await Suggest(), Rau).GetProperty("expiringSoon").EnumerateArray().Select(s => s.GetString()).ToList();
            return (soon.Count == 1 && soon[0] == "Rau muống", string.Join(", ", soon));
        });
        await CaseAsync("GY06", "Rau muống đã hết hạn", "Không gợi ý là nấu được", async () =>
        {
            await SendAsync(HttpMethod.Put, "/api/fridge/rau_muong", new { quantity = 500, nearestExpiryDate = "2020-01-01" }, u);
            var ok = Flag(Of(await Suggest(), Rau), "canCook");
            return (!ok, $"Nấu được: {ok}");
        });
        await StatusAsync("GY07", "Gợi ý cho 0 người", 400, HttpMethod.Get, "/api/recipes/suggestions?servings=0", null, u);
    }

    private async Task SkipCasesAsync(Session u)
    {
        await FillFridgeAsync(u, Canh, 3, without: ["ot", "ca_loc"]);
        await CaseAsync("BO01", "Thiếu cá: so tủ một món và so tủ cả mâm", "Cùng báo không nấu được", async () =>
        {
            var one = Flag(await GetAsync($"/api/recipes/{Canh}/check", u), "canCook");
            var many = Flag((await SendAsync(HttpMethod.Post, "/api/recipes/check-many", One(Canh, 4), u)).Body, "canCook");
            return (!one && !many, $"{one} và {many}");
        });
        await StatusAsync("BO02", "Người ăn dị ứng cá, chọn bỏ cá lóc (thành phần chính)", 409, HttpMethod.Post, "/api/recipes/check-many", One(Canh, 4, "ca_loc"), u, "main_ingredient_required");
        await CaseAsync("BO03", "Chỉ thiếu ớt (thành phần phụ)", "Cả hai API cùng báo nấu được", async () =>
        {
            await SendAsync(HttpMethod.Post, "/api/fridge", new { ingredientId = "ca_loc", quantity = 1800 }, u);
            var one = Flag(await GetAsync($"/api/recipes/{Canh}/check", u), "canCook");
            var many = Flag((await SendAsync(HttpMethod.Post, "/api/recipes/check-many", One(Canh, 4), u)).Body, "canCook");
            return (one && many, $"{one} và {many}");
        });
        await CaseAsync("BO04", "Đi chợ sau khi chọn bỏ ớt", "Danh sách đi chợ không có ớt", async () =>
        {
            await SendAsync(HttpMethod.Post, "/api/shopping/from-meal", One(Canh, 4, "ot"), u);
            var count = Items(await GetAsync("/api/shopping", u)).Count;
            return (count == 0, $"{count} mục");
        });
        await StatusAsync("BO05", "Bỏ nguyên liệu món không có", 400, HttpMethod.Post, "/api/recipes/check-many", One(Canh, 4, "thit_bo"), u, "skip_ingredient_invalid");
        await CaseAsync("BO06", "Bỏ hết nguyên liệu của món", "HTTP 409, main_ingredient_required", async () =>
        {
            var all = Items(await GetAsync($"/api/recipes/{Canh}"), "ingredients").Select(i => Text(i, "ingredientId")!).ToArray();
            var r = await SendAsync(HttpMethod.Post, "/api/cooking-sessions", SessionBody(Canh, 4, skip: all), u);
            return (r.Status == 409 && Text(r.Body, "code") == "main_ingredient_required", $"HTTP {r.Status}, {Text(r.Body, "code")}");
        });
        await CaseAsync("BO07", "Gửi danh sách món có phần tử rỗng vào 3 API", "Tất cả HTTP 400", async () =>
        {
            var codes = new List<int>();
            foreach (var path in new[] { "/api/recipes/check-many", "/api/shopping/from-meal", "/api/cooking-sessions" })
                codes.Add((await SendAsync(HttpMethod.Post, path, new { recipes = new object?[] { null }, mode = "fast", together = true, burners = 2 }, u)).Status);
            return (codes.All(c => c == 400), string.Join(", ", codes));
        });
        await CaseAsync("BO08", "Nấu canh chua bỏ tỏi, dầu ăn và ớt, từ đầu tới cuối", "Mất bước phi tỏi, không câu nào nhắc ớt, không trừ tỏi trong tủ", async () =>
        {
            var s = (await SendAsync(HttpMethod.Post, "/api/cooking-sessions", SessionBody(Canh, 4, skip: ["toi", "dau_an", "ot"]), u)).Body;
            var garlic = Items(s, "tasks").Any(t => StepNo(t) == 3);
            var chili = System.Text.RegularExpressions.Regex.IsMatch(AllWords(s), @"\bớt\b");
            var before = (Garlic: await StockAsync(u, "toi"), Fish: await StockAsync(u, "ca_loc"));
            var done = await CookAllAsync(u, s);
            var after = (Garlic: await StockAsync(u, "toi"), Fish: await StockAsync(u, "ca_loc"));
            return (Text(done, "status") == "done" && !garlic && !chili && after.Garlic == before.Garlic && before.Fish - after.Fish == 600,
                $"{Text(done, "status")}, còn bước phi tỏi: {garlic}, còn nhắc ớt: {chili}, tỏi {before.Garlic:0}→{after.Garlic:0} g, cá {before.Fish:0}→{after.Fish:0} g");
        });
        await CaseAsync("BO09", "Bỏ thành phần chính ở 3 chỗ: tạo buổi nấu, đang soạn đồ, bấm \"đã nấu\"", "Cả ba HTTP 409, cùng câu báo lỗi", async () =>
        {
            var s = (await SendAsync(HttpMethod.Post, "/api/cooking-sessions", SessionBody(Canh, 4), u)).Body;
            var prepare = await SendAsync(HttpMethod.Put, $"/api/cooking-sessions/{Text(s, "sessionId")}/recipes/{Canh}/ingredients/ca_loc", new { isSkipped = true }, u);
            await CancelAsync(u, s);
            var create = await SendAsync(HttpMethod.Post, "/api/cooking-sessions", SessionBody(Canh, 4, skip: ["ca_loc"]), u);
            var cooked = await SendAsync(HttpMethod.Post, $"/api/recipes/{Canh}/cooked", new { requestId = Guid.NewGuid(), skipIngredientIds = new[] { "ca_loc" } }, u);
            Reply[] all = [create, prepare, cooked];
            var words = all.Select(r => Text(r.Body, "message")).Distinct().ToList();
            return (all.All(r => r.Status == 409 && Text(r.Body, "code") == "main_ingredient_required") && words.Count == 1, $"{string.Join(", ", all.Select(r => r.Status))}, {words[0]}");
        });
        await CaseAsync("BO10", "Hết dầu hào, thay bằng nước mắm khi xào rau", "Câu xào chỉ nhắc nước mắm, gộp thành 17,5 ml", async () =>
        {
            var s = (await SendAsync(HttpMethod.Post, "/api/cooking-sessions", SessionBody(Rau, 3), u)).Body;
            var r = await SendAsync(HttpMethod.Put, $"/api/cooking-sessions/{Text(s, "sessionId")}/recipes/{Rau}/ingredients/dau_hao", new { useIngredientId = "nuoc_mam" }, u);
            await CancelAsync(u, s);
            var step = Items(r.Body, "tasks").Single(t => StepNo(t) == 6);
            var sauce = Items(step, "ingredients").Where(i => Text(i, "name") == "Nước mắm").ToList();
            var line = Text(Items(step, "actions")[1], "content");
            return (line == "Cho nước mắm vào, đảo đều." && sauce.Count == 1 && Num(sauce[0], "quantity") == 17.5m, $"\"{line}\", {Num(sauce[0], "quantity"):0.#} ml");
        });
        await CaseAsync("BO11", "Bấm \"đã nấu\" nhanh, bỏ ớt", "HTTP 200, trừ cá 600 g", async () =>
        {
            var before = await StockAsync(u, "ca_loc");
            var r = await SendAsync(HttpMethod.Post, $"/api/recipes/{Canh}/cooked", new { requestId = Guid.NewGuid(), skipIngredientIds = new[] { "ot" } }, u);
            var used = before - await StockAsync(u, "ca_loc");
            return (r.Status == 200 && used == 600, $"HTTP {r.Status}, trừ {used:0} g");
        });
        await CaseAsync("BO12", "Thay thành phần chính (me) bằng chanh", "HTTP 409, so tủ cũng không gợi ý thay", async () =>
        {
            var s = (await SendAsync(HttpMethod.Post, "/api/cooking-sessions", SessionBody(Canh, 4), u)).Body;
            var r = await SendAsync(HttpMethod.Put, $"/api/cooking-sessions/{Text(s, "sessionId")}/recipes/{Canh}/ingredients/me", new { useIngredientId = "chanh" }, u);
            await CancelAsync(u, s);
            var check = (await SendAsync(HttpMethod.Post, "/api/recipes/check-many", One(Canh, 4), u)).Body;
            var offers = Items(Find(check.GetProperty("ingredients"), "ingredientId", "me"), "substitutes").Count;
            return (r.Status == 409 && Text(r.Body, "code") == "substitute_not_allowed" && offers == 0, $"HTTP {r.Status}, {Text(r.Body, "code")}, {offers} gợi ý");
        });
        await CaseAsync("BO13", "Nấu canh chua chỉ còn thành phần chính, bỏ hết 11 đồ phụ và gia vị", "Mất bước phi tỏi và cho rau củ, không nhắc đồ đã bỏ, nấu nhanh hơn, vẫn có bước tắt bếp", async () =>
        {
            var extras = Items(await GetAsync($"/api/recipes/{Canh}"), "ingredients").Where(i => Flag(i, "isOptional")).ToList();
            var full = (await SendAsync(HttpMethod.Post, "/api/cooking-sessions", SessionBody(Canh, 4), u)).Body;
            await CancelAsync(u, full);
            var s = (await SendAsync(HttpMethod.Post, "/api/cooking-sessions", SessionBody(Canh, 4, skip: [.. extras.Select(i => Text(i, "ingredientId")!)]), u)).Body;
            await CancelAsync(u, s);
            var left = string.Join(",", Items(s, "tasks").Select(StepNo).Order());
            var words = AllWords(s);
            var said = extras.Select(i => Text(i, "name")!.ToLower()).Where(n => System.Text.RegularExpressions.Regex.IsMatch(words, $@"\b{System.Text.RegularExpressions.Regex.Escape(n)}")).ToList();
            var (a, b) = (Num(full, "totalMinutes"), Num(s, "totalMinutes"));
            return (extras.Count == 11 && left == "1,4,5,6,7,9,10" && said.Count == 0 && b < a, $"Còn bước {left}, còn nhắc: {(said.Count == 0 ? "không" : string.Join(", ", said))}, {a} còn {b} phút");
        });
        await CaseAsync("BO14", "Bỏ tỏi, dầu ăn, ớt trong buổi nấu rồi xem lại công thức gốc", "Công thức gốc không đổi một chữ. Lấy lại nguyên liệu thì buổi nấu như ban đầu", async () =>
        {
            var before = (await GetAsync($"/api/recipes/{Canh}", u)).GetRawText();
            var s = (await SendAsync(HttpMethod.Post, "/api/cooking-sessions", SessionBody(Canh, 4), u)).Body;
            var path = $"/api/cooking-sessions/{Text(s, "sessionId")}/recipes/{Canh}/ingredients/";
            foreach (var id in new[] { "toi", "dau_an", "ot" }) await SendAsync(HttpMethod.Put, path + id, new { isSkipped = true }, u);
            var during = (await GetAsync($"/api/recipes/{Canh}", u)).GetRawText();
            JsonElement back = default;
            foreach (var id in new[] { "toi", "dau_an", "ot" }) back = (await SendAsync(HttpMethod.Put, path + id, new { isSkipped = false }, u)).Body;
            await CancelAsync(u, s);
            var same = back.GetProperty("tasks").GetRawText() == s.GetProperty("tasks").GetRawText();
            return (before == during && same, $"Công thức giữ nguyên: {before == during}, buổi nấu như ban đầu: {same}");
        });
        await CaseAsync("BO15", "Bỏ một phần trong câu có nhiều nguyên liệu", "Bỏ cà chua thì câu còn thơm, đậu bắp và ớt", async () =>
        {
            var s = (await SendAsync(HttpMethod.Post, "/api/cooking-sessions", SessionBody(Canh, 4, skip: ["ca_chua"]), u)).Body;
            await CancelAsync(u, s);
            var line = Text(Items(Items(s, "tasks").Single(t => StepNo(t) == 2), "actions")[0], "content");
            return (line == "Rửa thơm (dứa), đậu bắp và ớt dưới vòi nước." && !AllWords(s).Contains("cà chua"), line!);
        });
        await CaseAsync("BO16", "Món khách tự viết, cà chua là đồ phụ, bỏ cà chua", "Giữ nguyên câu của khách, ghi thêm là đã bỏ, vẫn còn bước tắt bếp", async () =>
        {
            var id = Text((await SendAsync(HttpMethod.Post, "/api/recipes", NewRecipe(tomatoOptional: true), u)).Body, "recipeId")!;
            var s = (await SendAsync(HttpMethod.Post, "/api/cooking-sessions", SessionBody(id, 2, skip: ["ca_chua"]), u)).Body;
            await CancelAsync(u, s);
            await SendAsync(HttpMethod.Delete, $"/api/recipes/{id}", null, u);
            var tasks = Items(s, "tasks").OrderBy(StepNo).ToList();
            var line = Text(tasks[0], "content");
            return (tasks.Count == 3 && line == "Cắt múi cà chua, đập trứng ra tô. (Đã bỏ Cà chua, bỏ qua phần này.)", $"{tasks.Count} bước, \"{line}\"");
        });
        await CaseAsync("BO17", "Hướng dẫn 2 món mẫu: rửa trước khi cắt, bước nào cũng có dấu hiệu xong", "Đúng hết, không sót dấu ngoặc {}", async () =>
        {
            var steps = new List<JsonElement>();
            foreach (var id in new[] { Canh, Rau }) steps.AddRange(Items(await GetAsync($"/api/recipes/{id}"), "steps"));
            var signs = steps.Count(x => Text(x, "doneSign") is not null);
            var wash = steps.Where(x => Text(x, "title")!.StartsWith("Sơ chế")).All(x => Text(x, "content")!.IndexOf("Rửa") is >= 0 and var w && w < Text(x, "content")!.IndexOf("ắt khúc", StringComparison.Ordinal) + (Text(x, "content")!.Contains("ắt khúc") ? 0 : 9999));
            var braces = steps.Any(x => x.GetRawText().Contains("{ca_") || Text(x, "content")!.Contains('{'));
            return (signs == steps.Count && wash && !braces, $"{signs}/{steps.Count} bước có dấu hiệu, rửa trước: {wash}, sót ngoặc: {braces}");
        });
    }

    private static int StepNo(JsonElement task) => task.GetProperty("stepOrder").GetInt32();
    // Mọi câu chữ người nấu đọc được trong buổi nấu
    private static string AllWords(JsonElement session) => string.Join(" ", Items(session, "tasks").Select(t =>
        $"{Text(t, "title")} {Text(t, "content")} {Text(t, "doneSign")} {string.Join(" ", Items(t, "techniques").Select(x => Text(x, "ingredientName")))}")).ToLower();

    private async Task TwoCookCasesAsync(Session u)
    {
        await FillFridgeAsync(u, Canh, 2);
        await FillFridgeAsync(u, Rau, 2);
        foreach (var id in new[] { "dau_an", "nuoc_mam", "toi", "muoi" })
            await SendAsync(HttpMethod.Put, $"/api/fridge/{id}", new { quantity = 500 }, u);
        object Body(int? cooks, string mode = "fast", bool together = true, int burners = 2) => new
        {
            mode, together, burners, cooks = cooks ?? 1, recipes = new[] { new { recipeId = Canh, servings = 4 }, new { recipeId = Rau, servings = 3 } }
        };
        await CaseAsync("NN01", "Mâm 2 món, so một người nấu với hai người nấu, đủ 8 cách", "Hai người luôn nhanh hơn", async () =>
        {
            var lines = new List<string>();
            var ok = true;
            foreach (var mode in new[] { "fast", "slow" })
            foreach (var together in new[] { true, false })
            foreach (var burners in new[] { 1, 2 })
            {
                var minutes = new List<decimal>();
                foreach (var cooks in new[] { 1, 2 })
                {
                    var s = (await SendAsync(HttpMethod.Post, "/api/cooking-sessions", Body(cooks, mode, together, burners), u)).Body;
                    await CancelAsync(u, s);
                    minutes.Add(Num(s, "totalMinutes"));
                }
                ok &= minutes[1] < minutes[0];
                lines.Add($"{(mode == "fast" ? "nhanh" : "chậm")} {(together ? "xen kẽ" : "từng món")} {burners} bếp {minutes[0]}→{minutes[1]}");
            }
            return (ok, string.Join("; ", lines));
        });
        await CaseAsync("NN02", "Lịch hai người: ai cũng chỉ làm một việc mỗi lúc, bước trước xong mới tới bước sau", "Không vi phạm", async () =>
        {
            var s = (await SendAsync(HttpMethod.Post, "/api/cooking-sessions", Body(2), u)).Body;
            await CancelAsync(u, s);
            var tasks = Items(s, "tasks").Select(t => (Dish: Text(t, "recipeId"), Step: StepNo(t), Cook: t.GetProperty("cook").GetInt32(), Start: t.GetProperty("startMinute").GetInt32(),
                Hands: t.GetProperty("startMinute").GetInt32() + t.GetProperty("activeMinutes").GetInt32(), End: t.GetProperty("startMinute").GetInt32() + t.GetProperty("activeMinutes").GetInt32() + t.GetProperty("waitMinutes").GetInt32())).ToList();
            var hands = tasks.Any(a => tasks.Any(b => a != b && a.Cook == b.Cook && a.Start < b.Hands && b.Start < a.Hands));
            bool Free(string dish, int step) => (dish, step) is (Canh, 2) or (Rau, 2);   // hai bước được làm chồng
            var early = tasks.Any(a => tasks.Any(b => a.Dish == b.Dish && b.Step > a.Step && !(b.Step == a.Step + 1 && Free(b.Dish!, b.Step)) && b.Start < a.End));
            return (!hands && !early && tasks.Select(t => t.Cook).Distinct().Count() == 2, $"Người 1: {tasks.Count(t => t.Cook == 1)} việc, người 2: {tasks.Count(t => t.Cook == 2)} việc, trùng tay: {hands}, sai thứ tự: {early}");
        });
        await StatusAsync("NN03", "Chọn 3 người nấu", 400, HttpMethod.Post, "/api/cooking-sessions", Body(3), u);
        await CaseAsync("NN04", "Hai người nấu từ đầu tới cuối, mỗi người bấm theo việc của mình", "Xong, người này có lúc phải đợi người kia, trừ cá 600 g", async () =>
        {
            var s = (await SendAsync(HttpMethod.Post, "/api/cooking-sessions", Body(2), u)).Body;
            var url = $"/api/cooking-sessions/{Text(s, "sessionId")}";
            foreach (var i in Items(s, "ingredients")) await SendAsync(HttpMethod.Put, $"{url}/recipes/{Text(i, "recipeId")}/ingredients/{Text(i, "ingredientId")}", new { isPrepared = true }, u);
            var before = await StockAsync(u, "ca_loc");
            s = (await SendAsync(HttpMethod.Post, url + "/start", null, u)).Body;
            var (waited, turns) = (false, 0);
            while (Text(s, "status") == "cooking" && ++turns < 60)
            {
                foreach (var cook in Items(s.GetProperty("guide"), "cooks"))
                {
                    if (cook.GetProperty("waitingForTaskOrder").ValueKind == JsonValueKind.Number) { waited = true; continue; }
                    var order = cook.GetProperty("currentTaskOrder").ValueKind == JsonValueKind.Number ? cook.GetProperty("currentTaskOrder") : cook.GetProperty("nextTaskOrder");
                    if (order.ValueKind != JsonValueKind.Number) continue;
                    var r = await SendAsync(HttpMethod.Put, $"{url}/tasks/{order.GetInt32()}/done", null, u);
                    if (r.Status != 200) return (false, $"Việc {order.GetInt32()} trả HTTP {r.Status}");
                    s = r.Body;
                    break;
                }
            }
            var used = before - await StockAsync(u, "ca_loc");
            return (Text(s, "status") == "done" && waited && used == 600, $"{Text(s, "status")}, có lúc đợi: {waited}, trừ {used:0} g");
        });
        await CaseAsync("NN05", "Hai người nấu, người 1 bận 20 phút", "Người 2 làm thay, không phải tắt bếp", async () =>
        {
            await SendAsync(HttpMethod.Put, "/api/fridge/ca_loc", new { quantity = 600 }, u);
            await FillFridgeAsync(u, Canh, 2, ["dau_an", "nuoc_mam", "toi", "muoi", "ca_loc"]);
            await FillFridgeAsync(u, Rau, 2, ["dau_an", "nuoc_mam", "toi", "muoi"]);
            var s = (await SendAsync(HttpMethod.Post, "/api/cooking-sessions", Body(2), u)).Body;
            var url = $"/api/cooking-sessions/{Text(s, "sessionId")}";
            foreach (var i in Items(s, "ingredients")) await SendAsync(HttpMethod.Put, $"{url}/recipes/{Text(i, "recipeId")}/ingredients/{Text(i, "ingredientId")}", new { isPrepared = true }, u);
            await SendAsync(HttpMethod.Post, url + "/start", null, u);
            var r = await SendAsync(HttpMethod.Post, url + "/busy", new { minutes = 20, cook = 1 }, u);
            await CancelAsync(u, s);
            var moved = Items(r.Body, "tasks").Where(t => t.GetProperty("startMinute").GetInt32() < 20).All(t => t.GetProperty("cook").GetInt32() == 2);
            var off = Items(r.Body.GetProperty("guide"), "pots").Any(p => Text(p, "state") == "turn_off");
            return (r.Status == 200 && moved && !off, $"HTTP {r.Status}, người 2 làm hết việc trong 20 phút tới: {moved}, phải tắt bếp: {off}");
        });
        await CaseAsync("NN06", "Một người nấu mà báo người số 2 bận", "HTTP 400, cook_not_found", async () =>
        {
            var s = (await SendAsync(HttpMethod.Post, "/api/cooking-sessions", SessionBody(Rau, 3), u)).Body;
            var url = $"/api/cooking-sessions/{Text(s, "sessionId")}";
            foreach (var i in Items(s, "ingredients")) await SendAsync(HttpMethod.Put, $"{url}/recipes/{Rau}/ingredients/{Text(i, "ingredientId")}", new { isPrepared = true }, u);
            await SendAsync(HttpMethod.Post, url + "/start", null, u);
            var r = await SendAsync(HttpMethod.Post, url + "/busy", new { minutes = 5, cook = 2 }, u);
            await CancelAsync(u, s);
            return (r.Status == 400 && Text(r.Body, "code") == "cook_not_found", $"HTTP {r.Status}, {Text(r.Body, "code")}");
        });
    }

    private async Task MeasureCasesAsync(Session u)
    {
        string? Easy(JsonElement item) => Text(item.GetProperty("easyAmount"), "text");
        object Soup(object[] ingredients, object? stepIngredients = null) => new
        {
            name = "Nước chấm", category = "Nước chấm", cookTimeMinutes = 5, servings = 2, ingredients,
            steps = new[] { new { content = "Khuấy đều.", activeFast = 2, ingredients = stepIngredients } }
        };
        object Fish(decimal quantity, string? measure) => new { ingredientId = "nuoc_mam", quantity, measureId = measure };
        var canh = await GetAsync($"/api/recipes/{Canh}");

        await CaseAsync("DV01", "Canh chua ghi gia vị bằng muỗng", "Mắm 3 muỗng canh, đường 2½ muỗng canh, muối 1 muỗng cà phê, tỏi 2 tép", async () =>
        {
            await Task.CompletedTask;
            string? Of(string id) => Easy(Find(canh.GetProperty("ingredients"), "ingredientId", id));
            var text = $"Mắm {Of("nuoc_mam")}, đường {Of("duong")}, muối {Of("muoi")}, tỏi {Of("toi")}";
            return (text == "Mắm 3 muỗng canh, đường 2½ muỗng canh, muối 1 muỗng cà phê, tỏi 2 tép", text);
        });
        await CaseAsync("DV02", "Bước nêm canh chua, cho trước 2 phần", "Mắm 2 muỗng canh, đường 1 muỗng canh và 2 muỗng cà phê", async () =>
        {
            await Task.CompletedTask;
            var list = Items(Items(canh, "steps")[8], "ingredients");
            string? Of(string id) => Easy(list.Single(i => Text(i, "ingredientId") == id));
            var text = $"Mắm {Of("nuoc_mam")}, đường {Of("duong")}";
            return (text == "Mắm 2 muỗng canh, đường 1 muỗng canh và 2 muỗng cà phê", text);
        });
        await CaseAsync("DV03", "Mọi lượng trong 11 món đổi sang muỗng, vá lệch bao nhiêu", "Không quá 25%, lệch quá 5% phải ghi \"khoảng\"", async () =>
        {
            var bases = Items(await GetAsync("/api/ingredients")).SelectMany(i => Items(i, "measures")
                .Select(m => (Key: (Text(i, "ingredientId"), Text(m, "measureId")), Value: Num(m, "baseQuantity")))).ToDictionary(x => x.Key, x => x.Value);
            var (count, worst, bad) = (0, 0m, new List<string>());
            foreach (var r in Items(await GetAsync("/api/recipes")).Where(r => !Text(r, "recipeId")!.StartsWith("chk")))
            foreach (var i in Items(await GetAsync($"/api/recipes/{Text(r, "recipeId")}"), "ingredients"))
            {
                var parts = Items(i.GetProperty("easyAmount"), "parts");
                if (parts.Count == 0) continue;
                count++;
                var error = Math.Abs(parts.Sum(p => Num(p, "quantity") * bases[(Text(i, "ingredientId"), Text(p, "measureId"))]) / Num(i, "quantity") - 1);
                worst = Math.Max(worst, error);
                if (error > 0.25m || error > 0.05m != Easy(i)!.StartsWith("khoảng")) bad.Add($"{Text(r, "recipeId")}/{Text(i, "ingredientId")}");
            }
            return (count > 50 && bad.Count == 0, bad.Count == 0 ? $"{count} dòng, lệch nhiều nhất {worst:P0}" : string.Join(", ", bad));
        });
        var id = "";
        await CaseAsync("DV04", "Khách thêm món, nhập 2 muỗng canh nước mắm", "Database lưu 30 ml, trả lại đúng 2 muỗng canh", async () =>
        {
            var r = await SendAsync(HttpMethod.Post, "/api/recipes", Soup([Fish(2, "muong_canh")]), u);
            id = Text(r.Body, "recipeId")!;
            var i = Items(r.Body, "ingredients")[0];
            return (r.Status == 201 && Num(i, "quantity") == 30 && Text(i, "measureId") == "muong_canh" && Num(i, "measureQuantity") == 2 && Easy(i) == "2 muỗng canh",
                $"{Num(i, "quantity"):0} {Text(i, "unit")}, {Easy(i)}");
        });
        await CaseAsync("DV05", "Nhập 4 muỗng canh thì giữ đúng chữ người nhập, không đổi thành 1 vá", "4 muỗng canh", async () =>
        {
            var r = await SendAsync(HttpMethod.Put, $"/api/recipes/{id}", Soup([Fish(4, "muong_canh")]), u);
            var text = Easy(Items(r.Body, "ingredients")[0]);
            return (text == "4 muỗng canh", text ?? "");
        });
        await CaseAsync("DV06", "Nhập thẳng 60 ml, không chọn đơn vị", "Lưu 60 ml, hiện 1 vá", async () =>
        {
            var i = Items((await SendAsync(HttpMethod.Put, $"/api/recipes/{id}", Soup([Fish(60, null)]), u)).Body, "ingredients")[0];
            return (Num(i, "quantity") == 60 && Easy(i) == "1 vá" && Text(i, "measureId") is null, $"{Num(i, "quantity"):0} ml, {Easy(i)}");
        });
        await CaseAsync("DV07", "Món 3 muỗng canh mắm, bước này dùng 1 muỗng canh", "Bước hiện 1 muỗng canh", async () =>
        {
            var r = await SendAsync(HttpMethod.Put, $"/api/recipes/{id}", Soup([Fish(3, "muong_canh")], new[] { Fish(1, "muong_canh") }), u);
            var text = Easy(Items(Items(r.Body, "steps")[0], "ingredients")[0]);
            return (text == "1 muỗng canh", text ?? "");
        });
        await CaseAsync("DV08", "Nhập sai: đong thịt bằng muỗng, đơn vị lạ, bước dùng nhiều hơn món, ghi cả % lẫn số lượng, số muỗng âm", "Tất cả HTTP 400", async () =>
        {
            object[] bad =
            [
                Soup([new { ingredientId = "thit_bo", quantity = 2, measureId = "muong_canh" }]), Soup([Fish(1, "thung")]),
                Soup([Fish(1, "muong_canh")], new[] { Fish(1, "va") }), Soup([Fish(1, "va")], new[] { new { ingredientId = "nuoc_mam", quantity = 1, measureId = "muong_canh", percent = 50 } }),
                Soup([Fish(-1, "muong_canh")])
            ];
            var codes = new List<int>();
            foreach (var body in bad) codes.Add((await SendAsync(HttpMethod.Post, "/api/recipes", body, u)).Status);
            return (codes.All(c => c == 400), string.Join(", ", codes));
        });
        await CaseAsync("DV09", "Nấu canh chua cho 8 người", "Nước mắm 1½ vá (90 ml) ở phần soạn đồ và bước nêm 1 vá", async () =>
        {
            var s = (await SendAsync(HttpMethod.Post, "/api/cooking-sessions", SessionBody(Canh, 8), u)).Body;
            await CancelAsync(u, s);
            var all = Easy(Find(s.GetProperty("ingredients"), "ingredientId", "nuoc_mam"));
            var step = Easy(Items(Items(s, "tasks").Single(t => t.GetProperty("stepOrder").GetInt32() == 9), "ingredients").Single(i => Text(i, "ingredientId") == "nuoc_mam"));
            return (all == "1½ vá" && step == "1 vá", $"Soạn {all}, nêm {step}");
        });
        await CaseAsync("DV10", "Mọi hình lửa, kỹ thuật, đơn vị tải được từ backend", "Tất cả HTTP 200", async () =>
        {
            var paths = new List<string>();
            foreach (var api in new[] { "heat-levels", "techniques", "measures" })
                paths.AddRange(Items(await GetAsync("/api/" + api)).Select(x => Text(x, "imageAsset")).OfType<string>());
            paths.AddRange(Items(canh, "steps").SelectMany(s => Items(s, "techniques")).Select(t => Text(t, "imageAsset")).OfType<string>());
            paths = paths.Distinct().ToList();
            var bad = new List<string>();
            foreach (var path in paths) if (!(await _http.GetAsync("/" + path)).IsSuccessStatusCode) bad.Add(path);
            return (paths.Count == 30 && bad.Count == 0, bad.Count == 0 ? $"{paths.Count} hình" : string.Join(", ", bad));
        });
        await CaseAsync("DV11", "Cá cắt khúc 3 cm có dùng nhầm hình 4–5 cm không", "Hình riêng cat_khuc_ca, so với 2 ngón tay khép lại", async () =>
        {
            await Task.CompletedTask;
            var t = Items(Items(canh, "steps")[0], "techniques").Single(x => Text(x, "techniqueId") == "cat_khuc");
            return (Text(t, "imageAsset") == "images/techniques/cat_khuc_ca.png" && Text(t, "easySize") == "2 ngón tay khép lại", $"{Text(t, "size")}, {Text(t, "easySize")}, {Text(t, "imageAsset")}");
        });
        await SendAsync(HttpMethod.Delete, $"/api/recipes/{id}", null, u);
    }

    private async Task TimeCasesAsync(Session u)
    {
        var modes = await GetAsync("/api/cooking-modes");
        async Task<(int Status, JsonElement Body)> Plan(int servings, string mode, bool together = true, int burners = 2, Session? user = null)
        {
            user ??= u;
            var r = await SendAsync(HttpMethod.Post, "/api/cooking-sessions", new
            {
                mode, together, burners,
                recipes = new[] { new { recipeId = Canh, servings }, new { recipeId = Rau, servings } }
            }, user);
            if (r.Status == 201) await CancelAsync(user, r.Body);
            return (r.Status, r.Body);
        }
        int Active(JsonElement s, int step) => Items(s, "tasks").Single(t => Text(t, "recipeId") == Canh && t.GetProperty("stepOrder").GetInt32() == step).GetProperty("activeMinutes").GetInt32();
        foreach (var (code, mode, minutes) in new[] { ("TG01", "fast", 8), ("TG02", "slow", 12) })
        {
            var index = Find(modes, "mode", mode).GetProperty("percentPerServing").GetInt32();
            int Want(int servings) => (int)Math.Ceiling(minutes * Math.Max(50, 100 + index * (servings - 4)) / 100.0);
            await CaseAsync(code, $"Làm cá cho 2, 4, 8 người, chế độ {mode} ({index}% mỗi người)", $"{Want(2)}, {Want(4)}, {Want(8)} phút", async () =>
            {
                var real = new[] { Active((await Plan(2, mode)).Body, 1), Active((await Plan(4, mode)).Body, 1), Active((await Plan(8, mode)).Body, 1) };
                return (real.SequenceEqual([Want(2), Want(4), Want(8)]) && real[0] < real[1] && real[1] < real[2], string.Join(", ", real) + " phút");
            });
        }
        await CaseAsync("TG03", "Phi tỏi cho 2 người và 8 người", "Cùng 2 phút, vì bước này không phụ thuộc số người", async () =>
        {
            var (few, many) = (Active((await Plan(2, "fast")).Body, 3), Active((await Plan(8, "fast")).Body, 3));
            return (few == 2 && many == 2, $"{few} và {many} phút");
        });
        int[] sizes = [1, 2, 4, 8, 12, 20];
        var users = new List<Session>();
        foreach (var _ in sizes) users.Add(await RegisterAsync());
        await CaseAsync("TG04", "Xếp lịch mâm 2 món cho 1, 2, 4, 8, 12, 20 người, đủ các chế độ và 1–2 bếp", "Xếp được hết, trừ ca TG05", async () =>
        {
            var found = await Task.WhenAll(sizes.Select(async (servings, i) =>
            {
                var results = new List<(string Name, int Status)>();
                foreach (var mode in new[] { "fast", "slow" })
                foreach (var together in new[] { true, false })
                foreach (var burners in new[] { 1, 2 })
                {
                    if (servings == 20 && mode == "slow" && together && burners == 1) continue;
                    results.Add(($"{servings} người {mode} xen kẽ={together} {burners} bếp", (await Plan(servings, mode, together, burners, users[i])).Status));
                }
                return results;
            }));
            var all = found.SelectMany(r => r).ToList();
            var failed = all.Where(r => r.Status != 201).Select(r => r.Name).ToList();
            return (failed.Count == 0, failed.Count == 0 ? $"{all.Count}/{all.Count} cách xếp được" : "Không xếp được: " + string.Join("; ", failed));
        });
        await CaseAsync("TG05", "20 người, nấu chậm xen kẽ, chỉ 1 bếp (rau chần để quá 60 phút)", "HTTP 409 schedule_not_found, nấu từng món thì HTTP 201", async () =>
        {
            var mixed = await Plan(20, "slow", true, 1);
            var oneByOne = await Plan(20, "slow", false, 1);
            return (mixed.Status == 409 && Text(mixed.Body, "code") == "schedule_not_found" && oneByOne.Status == 201, $"HTTP {mixed.Status} {Text(mixed.Body, "code")}, từng món HTTP {oneByOne.Status}");
        });
        await CaseAsync("TG06", "Mâm 2 món cho 1 tới 8 người, nấu nhanh xen kẽ 2 bếp", "Nhiều người hơn thì không nhanh hơn", async () =>
        {
            var minutes = new List<decimal>();
            foreach (var n in new[] { 1, 2, 3, 4, 5, 6, 8 }) minutes.Add(Num((await Plan(n, "fast")).Body, "totalMinutes"));
            return (minutes.SequenceEqual(minutes.Order()), string.Join(", ", minutes) + " phút");
        });
        await CaseAsync("TG07", "Nấu chậm với 1 bếp: xen kẽ so với từng món", "Xen kẽ không lâu hơn", async () =>
        {
            var (mixed, single) = (Num((await Plan(4, "slow", true, 1)).Body, "totalMinutes"), Num((await Plan(4, "slow", false, 1)).Body, "totalMinutes"));
            return (mixed <= single, $"{mixed} và {single} phút");
        });
    }

    private async Task HistoryCasesAsync(Session u)
    {
        await CaseAsync("LS01", "Lịch sử của tài khoản mới", "Trống", async () =>
        {
            var total = Num(await GetAsync("/api/cooking-history", u), "total");
            return (total == 0, $"{total} dòng");
        });
        await CaseAsync("LS02", "Nấu 1 buổi, bấm \"đã nấu\" 1 lần, hủy 1 buổi", "2 dòng, mới nhất đứng đầu, không có buổi đã hủy", async () =>
        {
            await FillFridgeAsync(u, Rau, 3);
            await CookAllAsync(u, (await SendAsync(HttpMethod.Post, "/api/cooking-sessions", SessionBody(Rau, 3), u)).Body);
            await SendAsync(HttpMethod.Post, $"/api/recipes/{Rau}/cooked", new { requestId = Guid.NewGuid() }, u);
            await CancelAsync(u, (await SendAsync(HttpMethod.Post, "/api/cooking-sessions", SessionBody(Rau, 3), u)).Body);
            var sources = string.Join(", ", Items(await GetAsync("/api/cooking-history", u), "items").Select(i => Text(i, "source")));
            return (sources == "quick, session", sources);
        });
        await CaseAsync("LS03", "Chia trang, mỗi trang 1 dòng", "Trang 1 và 2 khác nhau, trang 3 trống, tổng 2", async () =>
        {
            var pages = new List<JsonElement>();
            for (var p = 1; p <= 3; p++) pages.Add(await GetAsync($"/api/cooking-history?page={p}&pageSize=1", u));
            var ids = pages.Select(p => Items(p, "items").Select(i => Text(i, "id")).SingleOrDefault()).ToList();
            return (ids[0] is not null && ids[1] is not null && ids[0] != ids[1] && ids[2] is null && pages.All(p => Num(p, "total") == 2), $"Tổng {Num(pages[0], "total")}, trang 3 có {Items(pages[2], "items").Count} dòng");
        });
        await StatusAsync("LS04", "Số trang 0", 400, HttpMethod.Get, "/api/cooking-history?page=0", null, u);
    }

    private void WriteReport()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "BepCoSan.csproj"))) directory = directory.Parent;
        var text = new StringBuilder("# Test case các chức năng của khách\n\n");
        text.Append($"File này do chương trình kiểm thử tự ghi, chạy qua API và SQL Server thật. Lần chạy: {DateTimeOffset.Now:dd/MM/yyyy HH:mm}.\n\n");
        text.Append($"**Đạt {_cases.Count(c => c.Passed)}/{_cases.Count} ca.**\n\n");
        text.Append("Chạy lại: `dotnet run --project tests/BepCoSan.ApiChecks -- KHACH http://localhost:5080`\n\n");
        text.Append("| Mã | Kiểm tra | Mong đợi | Thực tế | Kết quả |\n|---|---|---|---|---|\n");
        foreach (var c in _cases) text.Append($"| {c.Code} | {c.Title} | {c.Expected} | {c.Actual.Replace("|", "/").ReplaceLineEndings(" ")} | {(c.Passed ? "Đạt" : "**Không đạt**")} |\n");
        File.WriteAllText(Path.Combine(directory!.FullName, "tests", "TEST_CASE.md"), text.ToString());
    }
}
