using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.ApiChecks;

// CN: canh nồi. Quên bấm Xong, tắt bếp để đi, nhắc lật, nấu thêm. Muốn "đợi" thì lùi mọi mốc giờ của buổi nấu trong database
internal sealed partial class ApiChecks
{
    private async Task PassAsync(JsonElement session, double minutes)
    {
        var id = session.GetProperty("sessionId").GetGuid();
        var s = -(int)(minutes * 60);
        await _db.Database.ExecuteSqlAsync($"UPDATE CookingSessions SET StartedAt=DATEADD(second,{s},StartedAt), BusyUntil=DATEADD(second,{s},BusyUntil) WHERE SessionId={id}");
        await _db.Database.ExecuteSqlAsync($"UPDATE CookingTasks SET StartedAt=DATEADD(second,{s},StartedAt), DoneAt=DATEADD(second,{s},DoneAt), WaitFrom=DATEADD(second,{s},WaitFrom), ReadyAt=DATEADD(second,{s},ReadyAt), HeatOffAt=DATEADD(second,{s},HeatOffAt) WHERE SessionId={id}");
    }

    private static object Braise(int wait = 18, int? every = 9, string? text = "Lật cá một lần.") => new
    {
        name = "Cá kho thử", category = "Món kho", cookTimeMinutes = 30, servings = 2, ingredients = new[] { new { ingredientId = "ca_loc", quantity = 300 } },
        steps = new object[]
        {
            new { content = "Cắt cá.", activeFast = 2 },
            new { content = "Kho cá lửa nhỏ.", activeFast = 2, waitMinutes = wait, heatLevel = 1, holdMinutes = 8, remindEvery = every, remindText = text },
            new { content = "Tắt bếp.", activeFast = 1, heatLevel = 0 }
        }
    };

    private static string Near(DateTimeOffset at, JsonElement session) => Math.Round((at - session.GetProperty("serverTime").GetDateTimeOffset()).TotalMinutes, 1).ToString("0.#");
    private static JsonElement? Pot(JsonElement session) => Items(session.GetProperty("guide"), "pots") is [var pot, ..] ? pot : null;
    private static string State(JsonElement session) => Pot(session) is { } pot ? Text(pot, "state")! : "không có nồi";
    private static string Ready(JsonElement session) => Near(Pot(session)!.Value.GetProperty("readyAt").GetDateTimeOffset(), session);
    private static int? Current(JsonElement session) => session.GetProperty("guide").GetProperty("currentTaskOrder") is { ValueKind: JsonValueKind.Number } n ? n.GetInt32() : null;

    private async Task PotCasesAsync(Session u, Session other)
    {
        await SendAsync(HttpMethod.Post, "/api/fridge", new { ingredientId = "ca_loc", quantity = 50000 }, u);
        var dish = Text((await SendAsync(HttpMethod.Post, "/api/recipes", Braise(), u)).Body, "recipeId")!;

        // Mỗi ca nấu một buổi riêng: đã cắt cá xong, việc 2 là kho cá. Xong ca thì hủy
        async Task<(bool, string)> CookAsync(string recipe, Func<JsonElement, string, Task<(bool, string)>> run)
        {
            var s = (await SendAsync(HttpMethod.Post, "/api/cooking-sessions", SessionBody(recipe, 2, "fast", false, 1), u)).Body;
            var url = $"/api/cooking-sessions/{Text(s, "sessionId")}";
            await SendAsync(HttpMethod.Put, $"{url}/recipes/{recipe}/ingredients/ca_loc", new { isPrepared = true }, u);
            await SendAsync(HttpMethod.Post, url + "/start", null, u);
            await PassAsync(s, 2);   // cắt cá mất 2 phút
            s = (await SendAsync(HttpMethod.Put, url + "/tasks/1/done", null, u)).Body;
            try { return await run(s, url); }
            finally { await CancelAsync(u, s); }
        }
        async Task<JsonElement> DoAsync(string path, object? body = null, bool put = false) => (await SendAsync(put ? HttpMethod.Put : HttpMethod.Post, path, body, u)).Body;

        await CaseAsync("CN01", "Kho cá (2 phút tay, 18 phút chờ) mà quên bấm Xong", "Sau 5 phút hỏi lại, sau 60 phút báo quá giờ", () => CookAsync(dish, async (s, url) =>
        {
            await PassAsync(s, 1);
            var early = State(await GetAsync(url, u));
            await PassAsync(s, 4);
            var ask = State(await GetAsync(url, u));
            await PassAsync(s, 55);
            var late = await GetAsync(url, u);
            return (early == "không có nồi" && ask == "confirm" && State(late) == "overdue" && Text(Pot(late)!.Value, "message")!.Contains("chưa bấm Xong"), $"1 phút: {early}, 5 phút: {ask}, 60 phút: {State(late)}");
        }));
        await CaseAsync("CN02", "Nhớ ra, bấm Xong kèm \"xong từ 10 phút trước\"", "Còn 8 phút, không phải đợi lại 18 phút", () => CookAsync(dish, async (s, url) =>
        {
            await PassAsync(s, 12);
            s = await DoAsync(url + "/tasks/2/done?minutesAgo=10", null, true);
            return (Ready(s) == "8" && State(s) == "cooking", $"Còn {Ready(s)} phút");
        }));
        await CaseAsync("CN03", "Khai xong từ 200 phút trước, trong khi việc mới giao 12 phút. Khai số âm", "Tính từ lúc giao việc, còn 6 phút. Số âm: HTTP 400", () => CookAsync(dish, async (s, url) =>
        {
            await PassAsync(s, 12);
            var bad = (await SendAsync(HttpMethod.Put, url + "/tasks/2/done?minutesAgo=-5", null, u)).Status;
            s = await DoAsync(url + "/tasks/2/done?minutesAgo=200", null, true);
            return (Ready(s) == "6" && bad == 400, $"Còn {Ready(s)} phút, HTTP {bad}");
        }));
        await CaseAsync("CN04", "Kho được 2 phút thì bận 30 phút, về trễ 1 phút", "Báo tắt bếp. Về thì bật lại, nấu thêm 16 phút, chưa giao việc tắt bếp", () => CookAsync(dish, async (s, url) =>
        {
            await DoAsync(url + "/tasks/2/done", null, true);
            await PassAsync(s, 2);
            var busy = State(await DoAsync(url + "/busy", new { minutes = 30 }));
            await PassAsync(s, 31);
            var home = await GetAsync(url, u);
            var back = await DoAsync(url + "/back");
            await PassAsync(s, 16.1);
            var ready = await GetAsync(url, u);
            var left = Pot(home)!.Value.GetProperty("remainingMinutes").GetInt32();
            return (busy == "turn_off" && State(home) == "off" && left == 16 && Current(home) is null && Flag(home.GetProperty("guide"), "needsReturn")
                && Ready(back) == "16" && Current(back) is null && !Flag(back.GetProperty("guide"), "needsReturn") && State(ready) == "ready" && Current(ready) == 3,
                $"{busy}, về: {State(home)} thiếu {left} phút, bật lại: còn {Ready(back)} phút, đủ giờ: việc {Current(ready)}");
        }));
        await CaseAsync("CN05", "Báo bận 30 phút nhưng 5 phút sau đã về", "Nấu thêm 16 phút, lịch lùi ít hơn lúc báo bận", () => CookAsync(dish, async (s, url) =>
        {
            await DoAsync(url + "/tasks/2/done", null, true);
            await PassAsync(s, 2);
            var busy = await DoAsync(url + "/busy", new { minutes = 30 });
            await PassAsync(s, 5);
            var back = await DoAsync(url + "/back");
            return (Ready(back) == "16" && Num(back, "delayMinutes") < Num(busy, "delayMinutes"), $"Còn {Ready(back)} phút, trễ {Num(busy, "delayMinutes")} → {Num(back, "delayMinutes")} phút");
        }));
        await CaseAsync("CN06", "Bận 5 phút, nồi còn chịu được", "Không phải tắt bếp, hết giờ bận thì tự chạy tiếp", () => CookAsync(dish, async (s, url) =>
        {
            await DoAsync(url + "/tasks/2/done", null, true);
            var busy = await DoAsync(url + "/busy", new { minutes = 5 });
            await PassAsync(s, 18.1);
            var later = await GetAsync(url, u);
            return (State(busy) == "cooking" && State(later) == "ready" && Current(later) == 3, $"{State(busy)}, sau 18 phút: {State(later)}, việc {Current(later)}");
        }));
        await CaseAsync("CN07", "Đang bật bếp dở, chưa bấm Xong, thì bận 40 phút", "Vẫn báo tắt bếp. Về thì giao lại đúng việc đó, không báo nhầm là quá giờ", () => CookAsync(dish, async (s, url) =>
        {
            await PassAsync(s, 1);
            var busy = State(await DoAsync(url + "/busy", new { minutes = 40 }));
            await PassAsync(s, 41);
            var home = State(await GetAsync(url, u));
            var back = await DoAsync(url + "/back");
            return (busy == "turn_off" && home == "off" && Current(back) == 2 && State(back) == "không có nồi", $"{busy}, {home}, về: việc {Current(back)}, {State(back)}");
        }));
        await CaseAsync("CN08", "Đủ 18 phút mà cá còn hồng, bấm nấu thêm 3 phút", "Đếm lại 3 phút, giờ ăn lùi theo, hết 3 phút mới giao việc tắt bếp", () => CookAsync(dish, async (s, url) =>
        {
            await DoAsync(url + "/tasks/2/done", null, true);
            await PassAsync(s, 20);
            var before = await GetAsync(url, u);
            var more = await DoAsync(url + "/tasks/2/more-time", new { minutes = 3 });
            await PassAsync(s, 3.1);
            var after = await GetAsync(url, u);
            return (Current(before) == 3 && Ready(more) == "3" && State(more) == "cooking" && Current(more) is null && Num(more, "delayMinutes") > Num(before, "delayMinutes") && State(after) == "ready" && Current(after) == 3,
                $"Còn {Ready(more)} phút, trễ {Num(before, "delayMinutes")} → {Num(more, "delayMinutes")} phút, sau đó: {State(after)}");
        }));
        await CaseAsync("CN09", "Nấu thêm sai cách: 0 phút, việc không trên bếp, việc chưa bấm Xong, việc không có, bếp đang tắt, người khác bấm", "400, 409, 409, 404, 409, 404", () => CookAsync(dish, async (s, url) =>
        {
            async Task<int> More(int task, int minutes, Session who) => (await SendAsync(HttpMethod.Post, $"{url}/tasks/{task}/more-time", new { minutes }, who)).Status;
            var codes = new List<int> { await More(2, 0, u), await More(1, 3, u), await More(2, 3, u), await More(9, 3, u) };
            await DoAsync(url + "/tasks/2/done", null, true);
            await DoAsync(url + "/busy", new { minutes = 50 });
            codes.Add(await More(2, 3, u));
            codes.Add(await More(2, 3, other));
            var text = string.Join(", ", codes);
            return (text == "400, 409, 409, 404, 409, 404", text);
        }));
        await CaseAsync("CN10", "Kho 18 phút, lật cá một lần", "Nhắc đúng 1 lần ở phút 9, có chữ \"Lật cá một lần.\"", () => CookAsync(dish, async (s, url) =>
        {
            s = await DoAsync(url + "/tasks/2/done", null, true);
            var list = Items(s.GetProperty("guide"), "reminders");
            await PassAsync(s, 11);
            var later = Items((await GetAsync(url, u)).GetProperty("guide"), "reminders").Count;
            return (list.Count == 1 && Near(list[0].GetProperty("at").GetDateTimeOffset(), s) == "9" && Text(list[0], "text") == "Lật cá một lần." && later == 0,
                $"{list.Count} lần, phút {Near(list[0].GetProperty("at").GetDateTimeOffset(), s)}, sau đó còn {later}");
        }));
        await CaseAsync("CN11", "Tắt bếp 20 phút rồi bật lại, giờ nhắc lật cá", "Đang tắt thì không nhắc. Bật lại thì nhắc sau 7 phút", () => CookAsync(dish, async (s, url) =>
        {
            await DoAsync(url + "/tasks/2/done", null, true);
            await PassAsync(s, 2);
            var busy = Items((await DoAsync(url + "/busy", new { minutes = 30 })).GetProperty("guide"), "reminders").Count;
            await PassAsync(s, 20);
            var back = await DoAsync(url + "/back");
            var at = Near(Items(back.GetProperty("guide"), "reminders")[0].GetProperty("at").GetDateTimeOffset(), back);
            return (busy == 0 && at == "7", $"Đang tắt: {busy} lời nhắc, bật lại: phút {at}");
        }));
        var stew = Text((await SendAsync(HttpMethod.Post, "/api/recipes", Braise(65, 15, "Hớt bọt."), u)).Body, "recipeId")!;
        await CaseAsync("CN12", "Ninh 65 phút, hớt bọt mỗi 15 phút", "Nhắc 4 lần: phút 15, 30, 45, 60", () => CookAsync(stew, async (s, url) =>
        {
            s = await DoAsync(url + "/tasks/2/done", null, true);
            var text = string.Join(", ", Items(s.GetProperty("guide"), "reminders").Select(r => Near(r.GetProperty("at").GetDateTimeOffset(), s)));
            return (text == "15, 30, 45, 60", "Phút " + text);
        }));
        await CaseAsync("CN13", "Thêm món: nhắc muộn hơn giờ chờ, có số phút mà không ghi nhắc gì, có chữ mà không có số phút", "Cả ba HTTP 400", async () =>
        {
            var codes = new List<int>();
            foreach (var body in new[] { Braise(18, 18), Braise(18, 9, null), Braise(18, null) }) codes.Add((await SendAsync(HttpMethod.Post, "/api/recipes", body, u)).Status);
            return (codes.All(c => c == 400), string.Join(", ", codes));
        });
        await CaseAsync("CN14", "Nấu mâm 2 món đúng theo hướng dẫn từ đầu tới cuối, xem từng phút", "Xong, không lần nào báo quá giờ hay hỏi lại", async () =>
        {
            await FillFridgeAsync(u, Canh, 3);
            await FillFridgeAsync(u, Rau, 3);
            foreach (var id in new[] { "dau_an", "nuoc_mam", "toi", "muoi" }) await SendAsync(HttpMethod.Put, $"/api/fridge/{id}", new { quantity = 500 }, u);
            var s = await DoAsync("/api/cooking-sessions", new { mode = "fast", together = true, burners = 2, recipes = new[] { new { recipeId = Canh, servings = 4 }, new { recipeId = Rau, servings = 3 } } });
            var url = $"/api/cooking-sessions/{Text(s, "sessionId")}";
            foreach (var i in Items(s, "ingredients")) await DoAsync($"{url}/recipes/{Text(i, "recipeId")}/ingredients/{Text(i, "ingredientId")}", new { isPrepared = true }, true);
            s = await DoAsync(url + "/start");
            var (minutes, alarms) = (0, new List<string>());
            while (Text(s, "status") == "cooking" && minutes < 200)
            {
                var order = Current(s);
                var wait = order is null ? 1 : Items(s, "tasks").Single(t => t.GetProperty("taskOrder").GetInt32() == order).GetProperty("activeMinutes").GetInt32();
                for (var i = 0; i < wait; i++, minutes++)
                {
                    await PassAsync(s, 1);
                    s = await GetAsync(url, u);
                    alarms.AddRange(Items(s.GetProperty("guide"), "pots").Where(p => Text(p, "state") is "overdue" or "confirm").Select(p => $"phút {minutes + 1} {Text(p, "message")}"));
                }
                if (order is not null) s = await DoAsync($"{url}/tasks/{order}/done", null, true);
            }
            if (Text(s, "status") != "done") await CancelAsync(u, s);
            return (Text(s, "status") == "done" && alarms.Count == 0, $"{Text(s, "status")} sau {minutes} phút, báo nhầm {alarms.Count} lần {alarms.FirstOrDefault()}");
        });
    }
}
