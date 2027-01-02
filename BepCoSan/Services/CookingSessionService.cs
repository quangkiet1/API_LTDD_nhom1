using BepCoSan.Data;
using BepCoSan.Dtos;
using BepCoSan.Models;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Services;

public sealed class CookingSessionService(AppDbContext db, IMealService meals, TimeProvider clock) : ICookingSessionService
{
    // Tạo buổi nấu. Nhận: các món, nhanh/chậm, xen kẽ hay từng món, số bếp. Trả: buổi nấu đã xếp lịch.
    public async Task<CookingSessionResponse> CreateAsync(Guid userId, CreateCookingSessionRequest request, CancellationToken cancellationToken)
    {
        await using var transaction = await InventoryTransaction.BeginSessionAsync(db, userId, withFridge: false, cancellationToken);
        if (await db.CookingSessions.AnyAsync(s => s.UserId == userId &&
                (s.Status == SessionStatus.Preparing || s.Status == SessionStatus.Cooking), cancellationToken))
            throw new InventoryException(409, "session_active", "Bạn đang có một buổi nấu chưa xong. Hãy tiếp tục hoặc hủy buổi đó.");

        var needs = await meals.GetNeedsAsync(userId, request.Recipes, cancellationToken);
        var recipeIds = needs.Select(n => n.RecipeId).Distinct().ToList();
        var session = new CookingSession
        {
            UserId = userId, Mode = request.Mode, Together = request.Together, Burners = request.Burners, Cooks = request.Cooks,
            CreatedAt = clock.GetUtcNow(),
            Recipes = recipeIds.Select(id => new CookingSessionRecipe
            {
                RecipeId = id,
                Servings = request.Recipes.Single(r => Same(r.RecipeId.Trim(), id)).Servings
            }).ToList(),
            Ingredients = needs.Select(n => new CookingSessionIngredient
            {
                RecipeId = n.RecipeId, IngredientId = n.IngredientId, UsedIngredientId = n.IngredientId, Quantity = n.Quantity,
                IsSkipped = n.IsSkipped
            }).ToList()
        };
        session.Tasks = await PlanAsync(session, cancellationToken);

        db.CookingSessions.Add(session);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetAsync(userId, session.SessionId, cancellationToken);
    }

    // Xếp lịch cho buổi nấu theo nguyên liệu đang dùng. Chỉ đọc công thức, kết quả ghi vào buổi nấu.
    // Trả: các việc đã xếp giờ. Cập nhật luôn tổng số phút và nguyên liệu không còn cần tới.
    private async Task<List<CookingTask>> PlanAsync(CookingSession session, CancellationToken cancellationToken)
    {
        var setting = await db.CookingModeSettings.AsNoTracking().SingleAsync(m => m.Mode == session.Mode, cancellationToken);
        var recipeIds = session.Recipes.Select(r => r.RecipeId).ToList();
        var steps = await db.RecipeSteps.AsNoTracking().AsSplitQuery().Include(s => s.Recipe).Include(s => s.Actions).Include(s => s.Ingredients)
            .Where(s => recipeIds.Contains(s.RecipeId)).OrderBy(s => s.StepOrder).ToListAsync(cancellationToken);

        var dishes = new List<List<PlanStep>>();
        foreach (var recipe in session.Recipes)
        {
            var own = steps.Where(s => s.RecipeId == recipe.RecipeId).ToList();
            if (own.Count == 0 || own.Any(s => s.ActiveFast is null || s.ActiveSlow is null || s.WaitMinutes is null || s.HoldMinutes is null))
                throw new InventoryException(409, "recipe_timing_missing",
                    $"Món {own.FirstOrDefault()?.Recipe.Name ?? recipe.RecipeId} chưa có số liệu thời gian nên chưa xếp lịch được.");

            var items = session.Ingredients.Where(i => i.RecipeId == recipe.RecipeId).ToList();
            string? NameOf(string id) => items.SingleOrDefault(i => Same(i.IngredientId, id)) is { IsSkipped: false } item ? item.IngredientId : null;
            var kept = StepText.KeepNeeded(own, NameOf);
            var used = kept.SelectMany(s => s.Actions.Count == 0 ? s.Ingredients.Select(i => i.IngredientId) : StepText.Used(s.Actions, NameOf))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var item in items)
                item.IsUnused = !item.IsSkipped && !used.Contains(item.IngredientId) && own.Any(s => s.Ingredients.Any(i => Same(i.IngredientId, item.IngredientId)));

            dishes.Add(kept.Select(s => ToPlanStep(s, recipe.Servings, setting)).ToList());
        }

        // Nhanh hay chậm khác nhau thế nào là do bảng CookingModeSettings quyết định
        var plan = CookingScheduler.Plan(dishes, session.Together, session.Burners, session.Cooks, setting.PrepFirst, setting.RestMinutes, cancellationToken)
            ?? throw new InventoryException(409, "schedule_not_found",
                "Không xếp được lịch để các món xong cùng lúc. Hãy chọn nấu từng món, thêm bếp hoặc bớt món.");
        session.TotalMinutes = plan.Max(s => s.End);
        return plan.Select((s, i) => new CookingTask
        {
            SessionId = session.SessionId, TaskOrder = i + 1, RecipeId = s.RecipeId, StepOrder = s.StepOrder, StartMinute = s.Start,
            ActiveMinutes = s.Active, WaitMinutes = s.Wait, Burner = s.Burner, Cook = s.Cook
        }).ToList();
    }

    // Tính số phút của một bước theo chế độ nhanh/chậm và số người ăn
    private static PlanStep ToPlanStep(RecipeStep s, int servings, CookingModeSetting setting)
    {
        int Minutes(int minutes) => s.ScalesWithServings ? CookingTime.Scale(minutes, servings, s.Recipe.Servings, setting) : minutes;
        return new()
        {
            RecipeId = s.RecipeId, StepOrder = s.StepOrder, Heat = s.HeatLevel, Hold = s.HoldMinutes!.Value, CanOverlapPrevious = s.CanOverlapPrevious,
            Active = Minutes(setting.Mode == CookingModes.Slow ? s.ActiveSlow!.Value : s.ActiveFast!.Value), Wait = Minutes(s.WaitMinutes!.Value)
        };
    }

    // Trả buổi nấu đang dở, dùng khi mở lại app
    public async Task<CookingSessionResponse> GetCurrentAsync(Guid userId, CancellationToken cancellationToken)
    {
        var id = await db.CookingSessions.Where(s => s.UserId == userId &&
                (s.Status == SessionStatus.Preparing || s.Status == SessionStatus.Cooking))
            .Select(s => (Guid?)s.SessionId).FirstOrDefaultAsync(cancellationToken)
            ?? throw new InventoryException(404, "no_active_session", "Bạn chưa có buổi nấu nào đang dở.");
        return await GetAsync(userId, id, cancellationToken);
    }

    // Đánh dấu đã soạn, bỏ qua hoặc thay thế một nguyên liệu. Trả buổi nấu sau khi sửa.
    public async Task<CookingSessionResponse> UpdateIngredientAsync(Guid userId, Guid sessionId, string recipeId, string ingredientId,
        UpdateSessionIngredientRequest request, CancellationToken cancellationToken)
    {
        await using var transaction = await InventoryTransaction.BeginSessionAsync(db, userId, withFridge: false, cancellationToken);
        var session = await FindAsync(userId, sessionId, SessionStatus.Preparing, cancellationToken);
        var item = session.Ingredients.SingleOrDefault(i => Same(i.RecipeId, recipeId.Trim()) && Same(i.IngredientId, ingredientId.Trim()))
            ?? throw new InventoryException(404, "session_ingredient_not_found", "Nguyên liệu không có trong buổi nấu này.");

        if (request.UseIngredientId is not null)
            await ChangeUsedIngredientAsync(session, item, request.UseIngredientId.Trim(), cancellationToken);

        if (request.IsSkipped == true && !await IsOptionalAsync(item, cancellationToken))
            throw MealService.MainRequired(item.Ingredient.Name, session.Recipes.Single(r => r.RecipeId == item.RecipeId).Recipe.Name);
        var skipChanged = request.IsSkipped is not null && request.IsSkipped != item.IsSkipped;
        item.IsSkipped = request.IsSkipped ?? item.IsSkipped;
        if (session.Ingredients.Where(i => i.RecipeId == item.RecipeId).All(i => i.IsSkipped))
            throw new InventoryException(409, "all_ingredients_skipped", "Không thể bỏ hết nguyên liệu của món.");
        item.IsPrepared = request.IsPrepared ?? item.IsPrepared;
        if (skipChanged) await ReplaceTasksAsync(session, cancellationToken);

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetAsync(userId, sessionId, cancellationToken);
    }

    // Bỏ hoặc lấy lại nguyên liệu thì có bước mất đi hoặc hiện lại, nên xếp lịch lại từ đầu
    private async Task ReplaceTasksAsync(CookingSession session, CancellationToken cancellationToken)
    {
        var tasks = await PlanAsync(session, cancellationToken);
        await db.CookingTasks.Where(t => t.SessionId == session.SessionId).ExecuteDeleteAsync(cancellationToken);
        foreach (var task in session.Tasks.ToList()) db.Entry(task).State = EntityState.Detached;
        db.CookingTasks.AddRange(tasks);
    }

    private Task<bool> IsOptionalAsync(CookingSessionIngredient item, CancellationToken cancellationToken) =>
        db.RecipeIngredients.AnyAsync(i => i.RecipeId == item.RecipeId && i.IngredientId == item.IngredientId && i.IsOptional, cancellationToken);

    // Đổi sang nguyên liệu thay thế và tính lại số lượng. Chỉ thay được thành phần phụ
    private async Task ChangeUsedIngredientAsync(CookingSession session, CookingSessionIngredient item, string useId, CancellationToken cancellationToken)
    {
        var ratio = 1m;
        if (!Same(useId, item.IngredientId))
        {
            if (!await IsOptionalAsync(item, cancellationToken))
                throw new InventoryException(409, "substitute_not_allowed",
                    $"{item.Ingredient.Name} là thành phần chính, thay thứ khác là thành món khác. Hãy đi chợ hoặc đổi món.");
            var substitute = await db.IngredientSubstitutes.AsNoTracking()
                .SingleOrDefaultAsync(s => s.IngredientId == item.IngredientId && s.SubstituteId == useId, cancellationToken)
                ?? throw new InventoryException(409, "substitute_not_allowed", "Nguyên liệu này không nằm trong danh sách thay thế.");
            ratio = substitute.Ratio;
            useId = substitute.SubstituteId;
        }
        else useId = item.IngredientId;

        var servings = session.Recipes.Single(r => r.RecipeId == item.RecipeId).Servings;
        var needs = await meals.GetNeedsAsync(session.UserId, [new() { RecipeId = item.RecipeId, Servings = servings }], cancellationToken);
        item.Quantity = MealService.Scale(needs.Single(n => n.IngredientId == item.IngredientId).Quantity, ratio);
        item.UsedIngredientId = useId;
        item.IsPrepared = false;
    }

    // Bật bếp: lấy đồ khỏi tủ, chia cho từng món. Báo lỗi nếu chưa soạn đủ hoặc tủ không đủ.
    public async Task<CookingSessionResponse> StartAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken)
    {
        await using var transaction = await InventoryTransaction.BeginSessionAsync(db, userId, withFridge: true, cancellationToken);
        var session = await FindAsync(userId, sessionId, SessionStatus.Preparing, cancellationToken);

        var notReady = session.Ingredients.Count(i => i.IsNeeded && !i.IsPrepared);
        if (notReady > 0)
            throw new InventoryException(409, "not_prepared", $"Còn {notReady} nguyên liệu chưa soạn. Soạn đủ rồi mới bật bếp.");
        var missing = await FindMissingAsync(userId, session.Ingredients, cancellationToken);
        if (missing.Count > 0)
            throw new InventoryException(409, "insufficient_ingredients", $"Tủ không đủ: {string.Join(", ", missing.Values)}.");

        await HoldAsync(session, cancellationToken);
        session.Status = SessionStatus.Cooking;
        session.StartedAt = clock.GetUtcNow();
        GiveTasks(session, session.StartedAt.Value);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetAsync(userId, sessionId, cancellationToken);
    }

    // Lấy đồ khỏi tủ và ghi vào từng món. Nhờ vậy việc khác dùng tủ trong lúc nấu cũng không đụng tới phần này
    private async Task HoldAsync(CookingSession session, CancellationToken cancellationToken)
    {
        var fridge = await FridgeRowsAsync(session, cancellationToken);
        foreach (var item in session.Ingredients.Where(i => i.IsNeeded))
        {
            var row = fridge[item.UsedIngredientId];
            row.Quantity -= item.Quantity;
            row.UpdatedAt = clock.GetUtcNow();
            item.HeldQuantity = item.Quantity;
            item.HeldExpiryDate = row.NearestExpiryDate;
        }
    }

    // Trả phần đang giữ của các món chưa xong về tủ
    private async Task ReturnHeldAsync(CookingSession session, CancellationToken cancellationToken)
    {
        var today = FridgeStock.Today(clock);
        var fridge = await FridgeRowsAsync(session, cancellationToken);
        foreach (var item in session.Ingredients.Where(i => i.HeldQuantity > 0))
        {
            if (!fridge.TryGetValue(item.UsedIngredientId, out var row))
            {
                row = new FridgeItem { UserId = session.UserId, IngredientId = item.UsedIngredientId };
                db.FridgeItems.Add(fridge[item.UsedIngredientId] = row);
            }
            // Phần giữ đã hết hạn mà tủ có đồ mới thì không trộn vào
            if (row.Quantity == 0 || !FridgeStock.IsExpired(item.HeldExpiryDate, today))
                FridgeStock.Add(row, Math.Min(item.HeldQuantity, QuantityRules.Maximum - row.Quantity), item.HeldExpiryDate, today);
            item.HeldQuantity = 0;
        }
    }

    private async Task<Dictionary<string, FridgeItem>> FridgeRowsAsync(CookingSession session, CancellationToken cancellationToken)
    {
        var ids = session.Ingredients.Select(i => i.UsedIngredientId).Distinct().ToList();
        return await db.FridgeItems.Where(f => f.UserId == session.UserId && ids.Contains(f.IngredientId))
            .ToDictionaryAsync(f => f.IngredientId, StringComparer.OrdinalIgnoreCase, cancellationToken);
    }

    // Xong một việc. Nhận: số thứ tự việc, đã xong từ mấy phút trước (0 = vừa xong). Trả: buổi nấu kèm việc làm tiếp theo.
    public async Task<CookingSessionResponse> CompleteTaskAsync(Guid userId, Guid sessionId, int taskOrder, int minutesAgo, CancellationToken cancellationToken)
    {
        await using var transaction = await InventoryTransaction.BeginSessionAsync(db, userId, withFridge: false, cancellationToken);
        var session = await LoadAsync(userId, sessionId, cancellationToken);
        var task = session.Tasks.SingleOrDefault(t => t.TaskOrder == taskOrder)
            ?? throw new InventoryException(404, "task_not_found", "Việc này không có trong lịch.");
        if (task.DoneAt is null)   // đã xong rồi thì bấm lại không tính lần nữa
        {
            RequireStatus(session, SessionStatus.Cooking);
            if (CookingGuide.StepsBefore(ToGuideTasks(session), ToGuideTasks(session).Single(t => t.TaskOrder == taskOrder)).Any(t => t.DoneAt is null))
                throw new InventoryException(409, "step_out_of_order", "Món này còn bước trước chưa làm.");

            var now = clock.GetUtcNow();
            // Quên bấm thì tính giờ từ lúc làm xong thật, nhưng không sớm hơn lúc được giao việc
            var doneAt = minutesAgo == 0 || task.StartedAt is null || task.StartedAt > now ? now
                : CookingGuide.Later(now.AddMinutes(-minutesAgo), task.StartedAt.Value);
            ShiftPlan(session, task, doneAt);
            task.DoneAt = task.WaitFrom = doneAt;
            task.ReadyAt = doneAt.AddMinutes(task.WaitMinutes);
            task.HeatOffAt = null;
            session.BusyUntil = null;
            session.BusyDelay = 0;
            GiveTasks(session, now);
            if (session.Tasks.Where(t => t.RecipeId == task.RecipeId).All(t => t.DoneAt is not null))
                FinishRecipe(session, task.RecipeId, now);
            if (session.Recipes.All(r => r.FinishedAt is not null))
            {
                session.Status = SessionStatus.Done;
                session.FinishedAt = now;
            }
            await db.SaveChangesAsync(cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
        return await GetAsync(userId, sessionId, cancellationToken);
    }

    // Làm trễ thì lùi lịch. Làm sớm thì chỉ kéo lịch lên khi chưa bật bếp
    private static void ShiftPlan(CookingSession session, CookingTask task, DateTimeOffset now)
    {
        var plannedEnd = session.StartedAt!.Value.AddMinutes(session.DelayMinutes + task.StartMinute + task.ActiveMinutes);
        var late = (now - plannedEnd).TotalMinutes;
        var burnerUsed = task.Burner is not null || session.Tasks.Any(t => t.Burner is not null && t.DoneAt is not null);
        if (late > 0) session.DelayMinutes += (int)Math.Ceiling(late);
        else if (!burnerUsed && session.Cooks == 1) session.DelayMinutes += (int)Math.Ceiling(late);
    }

    // Ghi giờ giao việc tiếp theo cho từng người. Nhờ giờ này mà quên bấm "Xong" app vẫn biết
    private static void GiveTasks(CookingSession session, DateTimeOffset now)
    {
        foreach (var task in session.Tasks.Where(t => t.DoneAt is null && t.StartedAt > now)) task.StartedAt = null;   // chưa tới giờ thì tính lại
        var from = CookingGuide.Later(now, session.BusyUntil ?? now);
        foreach (var cook in Enumerable.Range(1, session.Cooks))
        {
            var guide = CookingGuide.Choose(ToGuideTasks(session), from, null, cook);
            if ((guide.CurrentTaskOrder ?? (guide.NextAt is null ? null : guide.NextTaskOrder)) is { } order)
                session.Tasks.Single(t => t.TaskOrder == order).StartedAt ??= guide.NextAt ?? from;
        }
    }

    // Giờ chín bị lùi thì bước sau của món đó cũng lùi
    private static void WaitForPot(CookingSession session, CookingTask task)
    {
        var next = session.Tasks.Where(t => t.RecipeId == task.RecipeId && t.StepOrder > task.StepOrder).MinBy(t => t.StepOrder);
        if (next is null || next.DoneAt is not null) return;
        next.StartedAt = null;
        var late = (task.ReadyAt!.Value - session.StartedAt!.Value.AddMinutes(session.DelayMinutes + next.StartMinute)).TotalMinutes;
        if (late > 0) session.DelayMinutes += (int)Math.Ceiling(late);
    }

    // Chưa chín thì nấu thêm. Nhận: việc đang trên bếp, số phút. Trả: buổi nấu đã lùi giờ chín.
    public async Task<CookingSessionResponse> MoreTimeAsync(Guid userId, Guid sessionId, int taskOrder, int minutes, CancellationToken cancellationToken)
    {
        await using var transaction = await InventoryTransaction.BeginSessionAsync(db, userId, withFridge: false, cancellationToken);
        var session = await FindAsync(userId, sessionId, SessionStatus.Cooking, cancellationToken);
        var now = clock.GetUtcNow();
        var task = session.Tasks.SingleOrDefault(t => t.TaskOrder == taskOrder)
            ?? throw new InventoryException(404, "task_not_found", "Việc này không có trong lịch.");
        if (task.DoneAt is null || task.HeatOffAt is not null || CookingGuide.Choose(ToGuideTasks(session), now, null).Pots.All(p => p.TaskOrder != taskOrder))
            throw new InventoryException(409, "pot_not_cooking", "Việc này không có nồi nào đang nấu trên bếp.");

        task.ReadyAt = CookingGuide.Later(now, task.ReadyAt ?? task.DoneAt.Value.AddMinutes(task.WaitMinutes)).AddMinutes(minutes);
        WaitForPot(session, task);
        GiveTasks(session, now);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetAsync(userId, sessionId, cancellationToken);
    }

    // Món xong thì phần đang giữ cho món đó coi như đã dùng hết
    private static void FinishRecipe(CookingSession session, string recipeId, DateTimeOffset now)
    {
        foreach (var item in session.Ingredients.Where(i => i.RecipeId == recipeId)) item.HeldQuantity = 0;
        session.Recipes.Single(r => r.RecipeId == recipeId).FinishedAt = now;
    }

    // Người nấu báo bận. Nhận: số phút bận, ai bận (null = tất cả). Trả: buổi nấu kèm nồi nào phải tắt bếp.
    public async Task<CookingSessionResponse> BusyAsync(Guid userId, Guid sessionId, int minutes, int? cook, CancellationToken cancellationToken)
    {
        await using var transaction = await InventoryTransaction.BeginSessionAsync(db, userId, withFridge: false, cancellationToken);
        var session = await FindAsync(userId, sessionId, SessionStatus.Cooking, cancellationToken);
        if (cook > session.Cooks)
            throw new InventoryException(400, "cook_not_found", "Buổi nấu này chỉ có một người nấu.");
        if (cook is not null && session.Cooks == 2)
        {
            // Một người bận thì người kia làm thay các việc rơi vào lúc đó, không phải tắt bếp
            var until = (clock.GetUtcNow().AddMinutes(minutes) - session.StartedAt!.Value).TotalMinutes - session.DelayMinutes;
            foreach (var task in session.Tasks.Where(t => t.DoneAt is null && t.Cook == cook && t.StartMinute < until)) task.Cook = 3 - cook.Value;
            GiveTasks(session, clock.GetUtcNow());
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return await GetAsync(userId, sessionId, cancellationToken);
        }
        var now = clock.GetUtcNow();
        if (session.BusyUntil is null || session.BusyUntil <= now) session.BusyDelay = 0;
        session.BusyUntil = now.AddMinutes(minutes);
        // Ghi lại nồi nào phải tắt và tắt lúc nào, để lúc về biết còn thiếu mấy phút
        foreach (var pot in CookingGuide.Choose(ToGuideTasks(session), now, session.BusyUntil).Pots.Where(p => p.State == "turn_off"))
            session.Tasks.Single(t => t.TaskOrder == pot.TaskOrder).HeatOffAt ??= now;
        foreach (var task in session.Tasks.Where(t => t.DoneAt is null && !(t.Step.HeatLevel > 0 && t.HeatOffAt is null))) task.StartedAt = null;
        var next = session.Tasks.Where(t => t.DoneAt is null).Min(t => t.StartMinute);
        var late = (session.BusyUntil.Value - session.StartedAt!.Value.AddMinutes(session.DelayMinutes + next)).TotalMinutes;
        if (late > 0)
        {
            session.DelayMinutes += (int)Math.Ceiling(late);
            session.BusyDelay += (int)Math.Ceiling(late);
        }
        GiveTasks(session, now);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetAsync(userId, sessionId, cancellationToken);
    }

    // Người nấu về và đã bật lại bếp: đồng hồ các nồi chạy tiếp từ chỗ đã dừng. Về sớm thì kéo lịch lại.
    public async Task<CookingSessionResponse> BackAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken)
    {
        await using var transaction = await InventoryTransaction.BeginSessionAsync(db, userId, withFridge: false, cancellationToken);
        var session = await FindAsync(userId, sessionId, SessionStatus.Cooking, cancellationToken);
        var now = clock.GetUtcNow();
        if (session.BusyUntil > now)
            session.DelayMinutes -= Math.Min(session.BusyDelay, (int)(session.BusyUntil.Value - now).TotalMinutes);
        session.BusyUntil = null;
        session.BusyDelay = 0;
        foreach (var task in session.Tasks.Where(t => t.HeatOffAt is not null))
        {
            var stopped = now - task.HeatOffAt!.Value;
            task.HeatOffAt = null;
            if (task.DoneAt is null) continue;
            task.ReadyAt = (task.ReadyAt ?? task.DoneAt.Value.AddMinutes(task.WaitMinutes)) + stopped;
            task.WaitFrom = (task.WaitFrom ?? task.DoneAt) + stopped;
            WaitForPot(session, task);
        }
        GiveTasks(session, now);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetAsync(userId, sessionId, cancellationToken);
    }

    // Hủy buổi nấu. Món đã xong thì thôi, món chưa xong thì trả đồ lại tủ
    public async Task<CookingSessionResponse> CancelAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken)
    {
        await using var transaction = await InventoryTransaction.BeginSessionAsync(db, userId, withFridge: true, cancellationToken);
        var session = await LoadAsync(userId, sessionId, cancellationToken);
        if (session.Status == SessionStatus.Done)
            throw new InventoryException(409, "session_status", "Buổi nấu đã xong, không hủy được.");
        await ReturnHeldAsync(session, cancellationToken);
        session.Status = SessionStatus.Cancelled;
        session.FinishedAt ??= clock.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetAsync(userId, sessionId, cancellationToken);
    }

    private async Task<CookingSession> FindAsync(Guid userId, Guid sessionId, string status, CancellationToken cancellationToken)
    {
        var session = await LoadAsync(userId, sessionId, cancellationToken);
        RequireStatus(session, status);
        return session;
    }

    private static void RequireStatus(CookingSession session, string status)
    {
        if (session.Status != status)
            throw new InventoryException(409, "session_status", $"Buổi nấu đang ở trạng thái {session.Status}, không làm được việc này.");
    }

    // Đọc buổi nấu từ database, chỉ lấy của đúng tài khoản này
    private async Task<CookingSession> LoadAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken) =>
        await db.CookingSessions.AsSplitQuery()
            .Include(s => s.Recipes).ThenInclude(r => r.Recipe)
            .Include(s => s.Ingredients).ThenInclude(i => i.UsedIngredient)
            .Include(s => s.Ingredients).ThenInclude(i => i.Ingredient)
            .Include(s => s.Tasks).ThenInclude(t => t.Step).ThenInclude(s => s.Heat)
            .Include(s => s.Tasks).ThenInclude(t => t.Step).ThenInclude(s => s.Techniques).ThenInclude(t => t.Technique)
            .Include(s => s.Tasks).ThenInclude(t => t.Step).ThenInclude(s => s.Techniques).ThenInclude(t => t.Ingredient)
            .Include(s => s.Tasks).ThenInclude(t => t.Step).ThenInclude(s => s.Ingredients)
            .Include(s => s.Tasks).ThenInclude(t => t.Step).ThenInclude(s => s.Actions)
            .SingleOrDefaultAsync(s => s.SessionId == sessionId && s.UserId == userId, cancellationToken)
        ?? throw new InventoryException(404, "session_not_found", "Buổi nấu không tồn tại.");

    // Trả các nguyên liệu mà tủ không đủ (mã, câu báo thiếu bao nhiêu)
    private async Task<Dictionary<string, string>> FindMissingAsync(Guid userId, List<CookingSessionIngredient> ingredients, CancellationToken cancellationToken)
    {
        var fridge = await FridgeStock.LoadAsync(db, userId, FridgeStock.Today(clock), cancellationToken);
        return ingredients.Where(i => i.IsNeeded).GroupBy(i => i.UsedIngredientId)
            .Select(g => (Item: g.First().UsedIngredient, Missing: g.Sum(i => i.Quantity) - fridge.Usable(g.Key)))
            .Where(g => g.Missing > 0)
            .ToDictionary(g => g.Item.IngredientId, g => $"{g.Item.Name} thiếu {g.Missing:0.##} {g.Item.Unit}");
    }

    // Đổi dữ liệu database sang dạng CookingGuide dùng
    private static List<GuideTask> ToGuideTasks(CookingSession session) => session.Tasks.OrderBy(t => t.TaskOrder)
        .Select(t => new GuideTask(t.TaskOrder, t.RecipeId, t.StepOrder, t.Step.CanOverlapPrevious,
            session.StartedAt!.Value.AddMinutes(session.DelayMinutes + t.StartMinute),
            t.ActiveMinutes, t.WaitMinutes, t.Step.HoldMinutes ?? 0, t.Step.HeatLevel, t.Burner, t.DoneAt, t.Cook,
            t.StartedAt, t.ReadyAt, t.HeatOffAt)).ToList();

    // Trả toàn bộ buổi nấu để app hiển thị
    public async Task<CookingSessionResponse> GetAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken)
    {
        db.ChangeTracker.Clear();
        var session = await LoadAsync(userId, sessionId, cancellationToken);
        var now = clock.GetUtcNow();
        var names = session.Recipes.ToDictionary(r => r.RecipeId, r => r.Recipe.Name);
        var details = await db.RecipeIngredients.AsNoTracking().Where(r => names.Keys.Contains(r.RecipeId))
            .Select(r => new { r.RecipeId, r.IngredientId, r.IsOptional, r.MeasureId }).ToListAsync(cancellationToken);
        var optional = details.Where(r => r.IsOptional).Select(r => (r.RecipeId, r.IngredientId)).ToHashSet();
        var measures = await KitchenMeasure.LoadAsync(db, session.Ingredients.Select(i => i.UsedIngredientId), cancellationToken);

        // Viết lượng dễ hiểu. Đã thay nguyên liệu khác thì không dùng đơn vị người nhập chọn nữa
        EasyAmountDto Easy(CookingSessionIngredient i, decimal quantity) => KitchenMeasure.Describe(quantity, i.UsedIngredient.Unit,
            measures[i.UsedIngredientId], Same(i.UsedIngredientId, i.IngredientId)
                ? details.FirstOrDefault(d => d.RecipeId == i.RecipeId && Same(d.IngredientId, i.IngredientId))?.MeasureId : null);

        // Bật bếp rồi thì đồ đã được giữ riêng, không cần so với tủ nữa
        var missing = session.Status == SessionStatus.Preparing ? await FindMissingAsync(userId, session.Ingredients, cancellationToken) : [];

        var texts = session.Tasks.ToDictionary(t => t.TaskOrder, t => WriteStep(session, t));

        return new(session.SessionId, session.Status, session.Mode, session.Together, session.Burners, session.Cooks, session.TotalMinutes,
            session.DelayMinutes, now, session.StartedAt, session.StartedAt?.AddMinutes(session.TotalMinutes + session.DelayMinutes), session.FinishedAt,
            session.Recipes.OrderBy(r => r.Recipe.Name)
                .Select(r => new SessionRecipeDto(r.RecipeId, r.Recipe.Name, r.Recipe.ImageAsset, r.Servings, r.FinishedAt)).ToList(),
            session.Ingredients.OrderBy(i => i.RecipeId).ThenBy(i => i.UsedIngredient.Name)
                .Select(i => new SessionIngredientDto(i.RecipeId, i.IngredientId, i.UsedIngredientId, i.UsedIngredient.Name, i.UsedIngredient.Unit,
                    i.Quantity, optional.Contains((i.RecipeId, i.IngredientId)), i.IsSkipped, i.IsUnused, i.IsPrepared,
                    !i.IsNeeded || !missing.ContainsKey(i.UsedIngredientId), i.HeldQuantity, Easy(i, i.Quantity))).ToList(),
            session.Tasks.OrderBy(t => t.TaskOrder).Select(t => new SessionTaskDto(t.TaskOrder, t.RecipeId, names[t.RecipeId], t.StepOrder,
                texts[t.TaskOrder].Title, texts[t.TaskOrder].Content, texts[t.TaskOrder].Actions, t.Cook, t.StartMinute, t.ActiveMinutes, t.WaitMinutes, t.Burner,
                t.Step.Heat is { } h ? new HeatLevelDto(h.Level, h.Name, h.WaterSign, h.FlameSign, h.UseFor, h.ImageAsset) : null,
                texts[t.TaskOrder].DoneSign,
                t.Step.Techniques.Where(x => x.IngredientId is null || !IsSkipped(session, t.RecipeId, x.IngredientId)).OrderBy(x => x.SortOrder)
                    .Select(x => new StepTechniqueDto(x.TechniqueId, x.Technique.Name, x.Technique.Group, x.Size ?? x.Technique.Size,
                        x.EasySize ?? (x.Size is null ? x.Technique.EasySize : null), x.Technique.Description,
                        x.ImageAsset ?? (x.Size is null || x.Size == x.Technique.Size ? x.Technique.ImageAsset : null), x.IngredientId,
                        x.IngredientId is null ? null : FindItem(session, t.RecipeId, x.IngredientId)?.UsedIngredient.Name ?? x.Ingredient?.Name)).ToList(),
                StepIngredients(session, t, Easy),
                session.StartedAt?.AddMinutes(session.DelayMinutes + t.StartMinute), t.DoneAt)).ToList(),
            session.Status == SessionStatus.Cooking ? BuildGuide(session, names, texts, now) : null);
    }

    // Lượng từng nguyên liệu trong một việc, đã tính số người, thay thế và bỏ qua
    private static List<StepIngredientDto> StepIngredients(CookingSession session, CookingTask task,
        Func<CookingSessionIngredient, decimal, EasyAmountDto> easy) => task.Step.Ingredients
        .Select(i => (Part: i, Item: FindItem(session, task.RecipeId, i.IngredientId)))
        .Where(x => x.Item is not null)
        .GroupBy(x => (x.Item!.UsedIngredientId, x.Item.IsNeeded))   // thay dầu hào bằng nước mắm thì gộp với nước mắm sẵn có
        .OrderBy(g => g.First().Item!.UsedIngredient.Name)
        .Select(g =>
        {
            var (part, item) = g.First();
            var quantity = g.Sum(x => MealService.Part(x.Item!.Quantity, x.Part.Percent));
            return new StepIngredientDto(item!.UsedIngredientId, item.UsedIngredient.Name, item.UsedIngredient.Unit, quantity, part.Percent,
                !item.IsNeeded, easy(item, quantity));
        }).ToList();

    private static CookingSessionIngredient? FindItem(CookingSession session, string recipeId, string ingredientId) =>
        session.Ingredients.SingleOrDefault(i => i.RecipeId == recipeId && Same(i.IngredientId, ingredientId));

    private static bool IsSkipped(CookingSession session, string recipeId, string ingredientId) =>
        FindItem(session, recipeId, ingredientId) is { IsNeeded: false };

    private sealed record StepWords(string? Title, string Content, List<StepActionDto> Actions, string? DoneSign);

    // Viết câu hướng dẫn của một việc theo đồ đang dùng thật. Công thức gốc giữ nguyên
    private static StepWords WriteStep(CookingSession session, CookingTask task)
    {
        var step = task.Step;
        if (step.Actions.Count > 0)
        {
            var actions = StepText.Write(step.Actions, id => FindItem(session, task.RecipeId, id) is { IsSkipped: false } i ? i.UsedIngredient.Name : null);
            if (actions.Count == 0) actions = [new(1, "Tắt bếp.", null)];
            return new(step.Content, string.Join(" ", actions.Select(a => a.Content)), actions, step.DoneSign ?? StepText.JoinSigns(actions));
        }
        // Món khách tự viết: giữ nguyên câu, ghi thêm đã bỏ hay thay thứ gì
        var changed = step.Ingredients.Select(i => FindItem(session, task.RecipeId, i.IngredientId))
            .Where(i => i is not null && (i.IsSkipped || !Same(i.UsedIngredientId, i.IngredientId)))
            .Select(i => i!.IsSkipped ? $" (Đã bỏ {i.Ingredient.Name}, bỏ qua phần này.)" : $" (Dùng {i.UsedIngredient.Name} thay {i.Ingredient.Name}.)");
        return new(null, step.Content + string.Concat(changed), [], step.DoneSign);
    }

    // Tạo câu hướng dẫn cho từng người và lời nhắc cho từng nồi
    private static SessionGuideDto BuildGuide(CookingSession session, Dictionary<string, string> names, Dictionary<int, StepWords> texts, DateTimeOffset now)
    {
        var tasks = ToGuideTasks(session);
        string Say(int order) => $"{names[tasks.Single(t => t.TaskOrder == order).RecipeId]}: {texts[order].Title ?? texts[order].Content}";
        var guides = Enumerable.Range(1, session.Cooks).Select(cook => CookingGuide.Choose(tasks, now, session.BusyUntil, cook)).ToList();
        var away = guides[0].Pots.Any(p => p.State == "off");
        var cooks = guides.Select((g, i) => new CookGuideDto(i + 1, g.CurrentTaskOrder, g.NextTaskOrder, g.NextAt, g.WaitingFor,
            away ? "Bật lại bếp như hướng dẫn ở từng nồi, rồi bấm \"Tôi về rồi\"."
            : g.CurrentTaskOrder is { } current ? "Làm ngay - " + Say(current)
            : g.WaitingFor is { } other ? $"Đợi người {2 - i} xong - {Say(other)}"
            : g.NextTaskOrder is { } next ? "Chờ. Việc tiếp theo - " + Say(next)
            : "Đã làm hết các việc.")).ToList();
        var (guide, message) = (guides[0], cooks[0].Message);
        return new(guide.CurrentTaskOrder, guide.NextTaskOrder, guide.NextAt, message,
            guide.Pots.Select(p => new PotDto(p.TaskOrder, p.RemainingMinutes, p.Burner, p.RecipeId, names[p.RecipeId], p.Heat, p.ReadyAt, p.DeadlineAt, p.NextTaskOrder, p.State,
                $"Bếp {p.Burner} - {names[p.RecipeId]}: " + p.State switch
                {
                    "overdue" when p.NotPressed => "quá giờ mà chưa bấm Xong. Nhìn nồi ngay: làm xong rồi thì bấm Xong, chưa làm thì tắt bếp.",
                    "confirm" => "làm xong bước này chưa? Xong thì bấm Xong để app canh giờ.",
                    "off" when p.RemainingMinutes > 0 => $"bật lại bếp, nấu thêm {p.RemainingMinutes} phút.",
                    "off" when p.NextTaskOrder is { } order && tasks.Single(t => t.TaskOrder == order).OnStove => "bật lại bếp rồi làm bước tiếp.",
                    "off" => "đã đủ giờ, không cần bật lại.",
                    "overdue" => "quá giờ, tắt bếp ngay rồi kiểm tra.",
                    "turn_off" => "tắt bếp trước khi rời đi.",
                    "ready" => "tới lúc làm bước tiếp.",
                    _ => "đang nấu."
                })).ToList(), cooks, Reminders(session, names, now), away || session.BusyUntil > now);
    }

    // Các lời nhắc lật, đảo, hớt bọt còn phải làm trong lúc chờ. App đặt chuông theo giờ này
    private static List<ReminderDto> Reminders(CookingSession session, Dictionary<string, string> names, DateTimeOffset now)
    {
        var list = new List<ReminderDto>();
        foreach (var task in session.Tasks.Where(t => t.DoneAt is not null && t.HeatOffAt is null && t.Step.RemindEvery > 0 && t.Step.WaitMinutes > 0))
        {
            if (session.Tasks.Where(t => t.RecipeId == task.RecipeId && t.StepOrder > task.StepOrder).MinBy(t => t.StepOrder)?.DoneAt is not null) continue;
            // Nấu cho nhiều người mà chờ lâu hơn thì khoảng nhắc cũng dài theo
            var every = Math.Max(1, (int)Math.Round(task.Step.RemindEvery!.Value * task.WaitMinutes / (double)task.Step.WaitMinutes!.Value));
            for (var minute = every; minute < task.WaitMinutes; minute += every)
            {
                var at = (task.WaitFrom ?? task.DoneAt!.Value).AddMinutes(minute);
                if (at >= now.AddMinutes(-1)) list.Add(new(task.TaskOrder, names[task.RecipeId], task.Burner, at, task.Step.RemindText ?? "Đảo nhẹ."));
            }
        }
        return list.OrderBy(r => r.At).ToList();
    }

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
