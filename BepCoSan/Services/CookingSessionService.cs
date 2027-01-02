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
        await using var transaction = await InventoryTransaction.BeginAsync(db, userId, cancellationToken);
        var needs = await meals.GetNeedsAsync(userId, request.Recipes, cancellationToken);
        var recipeIds = needs.Select(n => n.RecipeId).Distinct().ToList();
        var servings = recipeIds.ToDictionary(id => id, id => request.Recipes.Single(r => Same(r.RecipeId.Trim(), id)).Servings);
        var setting = await db.CookingModeSettings.AsNoTracking().SingleAsync(m => m.Mode == request.Mode, cancellationToken);
        var dishes = await LoadDishesAsync(servings, setting, cancellationToken);

        // Nhanh hay chậm khác nhau thế nào là do bảng CookingModeSettings quyết định
        var plan = request.Together
            ? CookingScheduler.Together(dishes, request.Burners, setting.PrepFirst, setting.RestMinutes)
            : CookingScheduler.OneByOne(dishes, request.Burners, overlapInsideDish: !setting.PrepFirst);
        if (plan is null)
            throw new InventoryException(409, "schedule_not_found",
                "Không xếp được lịch để các món xong cùng lúc. Hãy chọn nấu từng món, thêm bếp hoặc bớt món.");

        if (await db.CookingSessions.AnyAsync(s => s.UserId == userId &&
                (s.Status == SessionStatus.Preparing || s.Status == SessionStatus.Cooking), cancellationToken))
            throw new InventoryException(409, "session_active", "Bạn đang có một buổi nấu chưa xong. Hãy tiếp tục hoặc hủy buổi đó.");

        var session = new CookingSession
        {
            UserId = userId, Mode = request.Mode, Together = request.Together, Burners = request.Burners,
            TotalMinutes = plan.Max(s => s.End), CreatedAt = clock.GetUtcNow(),
            Recipes = recipeIds.Select(id => new CookingSessionRecipe
            {
                RecipeId = id,
                Servings = servings[id]
            }).ToList(),
            Ingredients = needs.Select(n => new CookingSessionIngredient
            {
                RecipeId = n.RecipeId, IngredientId = n.IngredientId, UsedIngredientId = n.IngredientId, Quantity = n.Quantity,
                IsSkipped = n.IsSkipped
            }).ToList(),
            Tasks = plan.Select((s, i) => new CookingTask
            {
                TaskOrder = i + 1, RecipeId = s.RecipeId, StepOrder = s.StepOrder, StartMinute = s.Start,
                ActiveMinutes = s.Active, WaitMinutes = s.Wait, Burner = s.Burner
            }).ToList()
        };
        db.CookingSessions.Add(session);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetAsync(userId, session.SessionId, cancellationToken);
    }

    // Đọc các bước từ database, tính số phút theo chế độ nhanh/chậm và số người
    private async Task<List<List<PlanStep>>> LoadDishesAsync(Dictionary<string, int> servings, CookingModeSetting setting, CancellationToken cancellationToken)
    {
        var recipeIds = servings.Keys.ToList();
        var slow = setting.Mode == CookingModes.Slow;
        var steps = await db.RecipeSteps.AsNoTracking().Include(s => s.Recipe).Where(s => recipeIds.Contains(s.RecipeId))
            .OrderBy(s => s.StepOrder).ToListAsync(cancellationToken);
        return recipeIds.Select(id =>
        {
            var own = steps.Where(s => s.RecipeId == id).ToList();
            if (own.Count == 0 || own.Any(s => s.ActiveFast is null || s.ActiveSlow is null || s.WaitMinutes is null || s.HoldMinutes is null))
                throw new InventoryException(409, "recipe_timing_missing",
                    $"Món {own.FirstOrDefault()?.Recipe.Name ?? id} chưa có số liệu thời gian nên chưa xếp lịch được.");
            int Minutes(RecipeStep s, int minutes) => s.ScalesWithServings
                ? CookingTime.Scale(minutes, servings[id], s.Recipe.Servings, setting) : minutes;
            return own.Select(s => new PlanStep
            {
                RecipeId = s.RecipeId, StepOrder = s.StepOrder, Active = Minutes(s, slow ? s.ActiveSlow!.Value : s.ActiveFast!.Value),
                Wait = Minutes(s, s.WaitMinutes!.Value), Hold = s.HoldMinutes!.Value, Heat = s.HeatLevel, CanOverlapPrevious = s.CanOverlapPrevious
            }).ToList();
        }).ToList();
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
        await using var transaction = await InventoryTransaction.BeginAsync(db, userId, cancellationToken);
        var session = await FindAsync(userId, sessionId, SessionStatus.Preparing, cancellationToken);
        var item = session.Ingredients.SingleOrDefault(i => Same(i.RecipeId, recipeId.Trim()) && Same(i.IngredientId, ingredientId.Trim()))
            ?? throw new InventoryException(404, "session_ingredient_not_found", "Nguyên liệu không có trong buổi nấu này.");

        if (request.UseIngredientId is not null)
            await ChangeUsedIngredientAsync(session, item, request.UseIngredientId.Trim(), cancellationToken);

        // Bỏ được cả thành phần chính, phần trả về sẽ kèm lời nhắc
        item.IsSkipped = request.IsSkipped ?? item.IsSkipped;
        if (session.Ingredients.Where(i => i.RecipeId == item.RecipeId).All(i => i.IsSkipped))
            throw new InventoryException(409, "all_ingredients_skipped", "Không thể bỏ hết nguyên liệu của món.");
        item.IsPrepared = request.IsPrepared ?? item.IsPrepared;

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetAsync(userId, sessionId, cancellationToken);
    }

    // Đổi sang nguyên liệu thay thế và tính lại số lượng
    private async Task ChangeUsedIngredientAsync(CookingSession session, CookingSessionIngredient item, string useId, CancellationToken cancellationToken)
    {
        var ratio = 1m;
        if (!Same(useId, item.IngredientId))
        {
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

    // Bật bếp. Báo lỗi nếu chưa soạn đủ hoặc tủ không đủ.
    public async Task<CookingSessionResponse> StartAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken)
    {
        await using var transaction = await InventoryTransaction.BeginAsync(db, userId, cancellationToken);
        var session = await FindAsync(userId, sessionId, SessionStatus.Preparing, cancellationToken);

        var notReady = session.Ingredients.Count(i => !i.IsSkipped && !i.IsPrepared);
        if (notReady > 0)
            throw new InventoryException(409, "not_prepared", $"Còn {notReady} nguyên liệu chưa soạn. Soạn đủ rồi mới bật bếp.");
        var missing = await FindMissingAsync(userId, session.Ingredients, cancellationToken);
        if (missing.Count > 0)
            throw new InventoryException(409, "insufficient_ingredients", $"Tủ không đủ: {string.Join(", ", missing.Values)}.");

        session.Status = SessionStatus.Cooking;
        session.StartedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetAsync(userId, sessionId, cancellationToken);
    }

    // Xong một việc. Nhận: số thứ tự việc. Trả: buổi nấu kèm việc làm tiếp theo.
    public async Task<CookingSessionResponse> CompleteTaskAsync(Guid userId, Guid sessionId, int taskOrder, CancellationToken cancellationToken)
    {
        await using var transaction = await InventoryTransaction.BeginAsync(db, userId, cancellationToken);
        var session = await LoadAsync(userId, sessionId, cancellationToken);
        var task = session.Tasks.SingleOrDefault(t => t.TaskOrder == taskOrder)
            ?? throw new InventoryException(404, "task_not_found", "Việc này không có trong lịch.");
        if (task.DoneAt is null)   // đã xong rồi thì bấm lại không trừ tủ lần nữa
        {
            RequireStatus(session, SessionStatus.Cooking);
            if (CookingGuide.StepsBefore(ToGuideTasks(session), ToGuideTasks(session).Single(t => t.TaskOrder == taskOrder)).Any(t => t.DoneAt is null))
                throw new InventoryException(409, "step_out_of_order", "Món này còn bước trước chưa làm.");

            var now = clock.GetUtcNow();
            ShiftPlan(session, task, now);
            task.DoneAt = now;
            session.BusyUntil = null;
            if (session.Tasks.Where(t => t.RecipeId == task.RecipeId).All(t => t.DoneAt is not null))
                await FinishRecipeAsync(session, task.RecipeId, now, cancellationToken);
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
        else if (!burnerUsed) session.DelayMinutes += (int)Math.Ceiling(late);
    }

    // Món xong thì trừ nguyên liệu trong tủ, thấp nhất là 0
    private async Task FinishRecipeAsync(CookingSession session, string recipeId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var used = session.Ingredients.Where(i => i.RecipeId == recipeId && !i.IsSkipped)
            .GroupBy(i => i.UsedIngredientId).ToDictionary(g => g.Key, g => g.Sum(i => i.Quantity));
        var ids = used.Keys.ToList();
        var items = await db.FridgeItems.Where(f => f.UserId == session.UserId && ids.Contains(f.IngredientId)).ToListAsync(cancellationToken);
        foreach (var item in items)
        {
            item.Quantity = Math.Max(0, item.Quantity - used[item.IngredientId]);
            item.UpdatedAt = now;
        }
        session.Recipes.Single(r => r.RecipeId == recipeId).FinishedAt = now;
    }

    // Người nấu báo bận. Nhận: số phút bận. Trả: buổi nấu kèm nồi nào phải tắt bếp.
    public async Task<CookingSessionResponse> BusyAsync(Guid userId, Guid sessionId, int minutes, CancellationToken cancellationToken)
    {
        await using var transaction = await InventoryTransaction.BeginAsync(db, userId, cancellationToken);
        var session = await FindAsync(userId, sessionId, SessionStatus.Cooking, cancellationToken);
        session.BusyUntil = clock.GetUtcNow().AddMinutes(minutes);
        var next = session.Tasks.Where(t => t.DoneAt is null).Min(t => t.StartMinute);
        var late = (session.BusyUntil.Value - session.StartedAt!.Value.AddMinutes(session.DelayMinutes + next)).TotalMinutes;
        if (late > 0) session.DelayMinutes += (int)Math.Ceiling(late);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetAsync(userId, sessionId, cancellationToken);
    }

    // Hủy buổi nấu
    public async Task<CookingSessionResponse> CancelAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken)
    {
        await using var transaction = await InventoryTransaction.BeginAsync(db, userId, cancellationToken);
        var session = await LoadAsync(userId, sessionId, cancellationToken);
        if (session.Status == SessionStatus.Done)
            throw new InventoryException(409, "session_status", "Buổi nấu đã xong, không hủy được.");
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
            .SingleOrDefaultAsync(s => s.SessionId == sessionId && s.UserId == userId, cancellationToken)
        ?? throw new InventoryException(404, "session_not_found", "Buổi nấu không tồn tại.");

    // Trả các nguyên liệu mà tủ không đủ (mã, tên)
    private async Task<Dictionary<string, string>> FindMissingAsync(Guid userId, List<CookingSessionIngredient> ingredients, CancellationToken cancellationToken)
    {
        var fridge = await FridgeStock.LoadAsync(db, userId, FridgeStock.Today(clock), cancellationToken);
        return ingredients.Where(i => !i.IsSkipped).GroupBy(i => i.UsedIngredientId)
            .Where(g => fridge.Usable(g.Key) < g.Sum(i => i.Quantity))
            .ToDictionary(g => g.Key, g => g.First().UsedIngredient.Name);
    }

    // Đổi dữ liệu database sang dạng CookingGuide dùng
    private static List<GuideTask> ToGuideTasks(CookingSession session) => session.Tasks.OrderBy(t => t.TaskOrder)
        .Select(t => new GuideTask(t.TaskOrder, t.RecipeId, t.StepOrder, t.Step.CanOverlapPrevious,
            session.StartedAt!.Value.AddMinutes(session.DelayMinutes + t.StartMinute),
            t.ActiveMinutes, t.WaitMinutes, t.Step.HoldMinutes ?? 0, t.Step.HeatLevel, t.Burner, t.DoneAt)).ToList();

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

        var open = session.Ingredients.Where(i => session.Recipes.Single(r => r.RecipeId == i.RecipeId).FinishedAt is null).ToList();
        var missing = await FindMissingAsync(userId, open, cancellationToken);

        return new(session.SessionId, session.Status, session.Mode, session.Together, session.Burners, session.TotalMinutes,
            session.DelayMinutes, now, session.StartedAt, session.StartedAt?.AddMinutes(session.TotalMinutes + session.DelayMinutes), session.FinishedAt,
            session.Recipes.OrderBy(r => r.Recipe.Name)
                .Select(r => new SessionRecipeDto(r.RecipeId, r.Recipe.Name, r.Recipe.ImageAsset, r.Servings, r.FinishedAt)).ToList(),
            session.Ingredients.OrderBy(i => i.RecipeId).ThenBy(i => i.UsedIngredient.Name)
                .Select(i => new SessionIngredientDto(i.RecipeId, i.IngredientId, i.UsedIngredientId, i.UsedIngredient.Name, i.UsedIngredient.Unit,
                    i.Quantity, optional.Contains((i.RecipeId, i.IngredientId)), i.IsSkipped, i.IsPrepared,
                    !open.Contains(i) || !missing.ContainsKey(i.UsedIngredientId), Easy(i, i.Quantity))).ToList(),
            session.Tasks.OrderBy(t => t.TaskOrder).Select(t => new SessionTaskDto(t.TaskOrder, t.RecipeId, names[t.RecipeId], t.StepOrder,
                t.Step.Content, t.StartMinute, t.ActiveMinutes, t.WaitMinutes, t.Burner,
                t.Step.Heat is { } h ? new HeatLevelDto(h.Level, h.Name, h.WaterSign, h.FlameSign, h.UseFor, h.ImageAsset) : null, t.Step.DoneSign,
                t.Step.Techniques.Where(x => x.IngredientId is null || !IsSkipped(session, t.RecipeId, x.IngredientId)).OrderBy(x => x.SortOrder)
                    .Select(x => new StepTechniqueDto(x.TechniqueId, x.Technique.Name, x.Technique.Group, x.Size ?? x.Technique.Size,
                        x.EasySize ?? (x.Size is null ? x.Technique.EasySize : null), x.Technique.Description,
                        x.ImageAsset ?? (x.Size is null || x.Size == x.Technique.Size ? x.Technique.ImageAsset : null), x.IngredientId, x.Ingredient?.Name)).ToList(),
                StepIngredients(session, t, Easy), CanSkip(session, t),
                session.StartedAt?.AddMinutes(session.DelayMinutes + t.StartMinute), t.DoneAt)).ToList(),
            session.Ingredients.Where(i => i.IsSkipped && !optional.Contains((i.RecipeId, i.IngredientId)))
                .Select(i => MealService.SkipWarning(i.Ingredient.Name, names[i.RecipeId])).ToList(),
            session.Status == SessionStatus.Cooking ? BuildGuide(session, names, now) : null);
    }

    // Lượng từng nguyên liệu trong một việc, đã tính số người, thay thế và bỏ qua
    private static List<StepIngredientDto> StepIngredients(CookingSession session, CookingTask task,
        Func<CookingSessionIngredient, decimal, EasyAmountDto> easy) => task.Step.Ingredients
        .Select(i => (Part: i, Item: session.Ingredients.SingleOrDefault(x => x.RecipeId == task.RecipeId && Same(x.IngredientId, i.IngredientId))))
        .Where(x => x.Item is not null).OrderBy(x => x.Item!.UsedIngredient.Name)
        .Select(x => new StepIngredientDto(x.Item!.UsedIngredientId, x.Item.UsedIngredient.Name, x.Item.UsedIngredient.Unit,
            MealService.Part(x.Item.Quantity, x.Part.Percent), x.Part.Percent, x.Item.IsSkipped,
            easy(x.Item, MealService.Part(x.Item.Quantity, x.Part.Percent)))).ToList();

    private static bool IsSkipped(CookingSession session, string recipeId, string ingredientId) =>
        session.Ingredients.Any(i => i.RecipeId == recipeId && Same(i.IngredientId, ingredientId) && i.IsSkipped);

    // Trả true nếu mọi nguyên liệu của việc này đều đã bỏ
    private static bool CanSkip(CookingSession session, CookingTask task) =>
        task.Step.Ingredients.Count > 0 && task.Step.Ingredients.All(i => IsSkipped(session, task.RecipeId, i.IngredientId));

    // Tạo câu hướng dẫn và lời nhắc cho từng nồi
    private static SessionGuideDto BuildGuide(CookingSession session, Dictionary<string, string> names, DateTimeOffset now)
    {
        var guide = CookingGuide.Choose(ToGuideTasks(session), now, session.BusyUntil);
        var shown = session.Tasks.FirstOrDefault(t => t.TaskOrder == (guide.CurrentTaskOrder ?? guide.NextTaskOrder));
        var message = shown is null ? "Đã làm hết các việc."
            : guide.CurrentTaskOrder is not null ? $"Làm ngay - {names[shown.RecipeId]}: {shown.Step.Content}"
            : $"Chờ. Việc tiếp theo - {names[shown.RecipeId]}: {shown.Step.Content}";
        if (shown is not null && CanSkip(session, shown)) message += " (Bước này chỉ dùng nguyên liệu đã bỏ, bấm Xong để qua.)";
        return new(guide.CurrentTaskOrder, guide.NextTaskOrder, guide.NextAt, message,
            guide.Pots.Select(p => new PotDto(p.Burner, p.RecipeId, names[p.RecipeId], p.Heat, p.ReadyAt, p.DeadlineAt, p.NextTaskOrder, p.State,
                $"Bếp {p.Burner} - {names[p.RecipeId]}: " + p.State switch
                {
                    "overdue" => "quá giờ, tắt bếp ngay rồi kiểm tra.",
                    "turn_off" => "tắt bếp trước khi rời đi.",
                    "ready" => "tới lúc làm bước tiếp.",
                    _ => "đang nấu."
                })).ToList());
    }

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
