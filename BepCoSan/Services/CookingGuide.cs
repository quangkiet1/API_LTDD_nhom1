namespace BepCoSan.Services;

// Một việc trong lịch, kèm giờ dự kiến và giờ đã làm xong
public sealed record GuideTask(int TaskOrder, string RecipeId, int StepOrder, bool CanOverlapPrevious,
    DateTimeOffset PlannedStart, int Active, int Wait, int Hold, int? Heat, int? Burner, DateTimeOffset? DoneAt, int Cook = 1,
    DateTimeOffset? StartedAt = null, DateTimeOffset? ReadyAt = null, DateTimeOffset? HeatOffAt = null)
{
    public bool OnStove => Heat > 0 && Burner is not null;
    public DateTimeOffset Ready => ReadyAt ?? DoneAt!.Value.AddMinutes(Wait);   // giờ chín của việc đã bấm Xong
}

// Một nồi đang trên bếp. State:
// cooking: đang nấu; ready: tới giờ làm bước tiếp; overdue: quá giờ; confirm: có thể đã quên bấm Xong;
// turn_off: phải tắt bếp trước khi đi; off: bếp đang tắt, chờ người nấu về bật lại.
// NotPressed: bước này đã giao mà chưa bấm Xong. RemainingMinutes: bật lại bếp thì nấu thêm mấy phút
public sealed record Pot(int Burner, string RecipeId, int Heat, DateTimeOffset ReadyAt, DateTimeOffset DeadlineAt,
    int? NextTaskOrder, string State, int TaskOrder = 0, bool NotPressed = false, int? RemainingMinutes = null);

// CurrentTaskOrder: việc làm ngay, null = đang chờ. NextAt: giờ làm việc tiếp theo. WaitingFor: đợi người kia xong việc này
public sealed record Guidance(int? CurrentTaskOrder, int? NextTaskOrder, DateTimeOffset? NextAt, List<Pot> Pots, int? WaitingFor = null);

// Chọn việc cần làm ngay và canh nồi không bị cháy
public static class CookingGuide
{
    private const double SafetyMargin = 1.5;   // tính dư 50% vì người mới nấu hay chậm

    // Nhận: các việc trong lịch, giờ hiện tại, giờ hết bận, đang hỏi cho người số mấy.
    // Trả: việc làm ngay, việc tiếp theo và các nồi đang trên bếp.
    public static Guidance Choose(IReadOnlyList<GuideTask> tasks, DateTimeOffset now, DateTimeOffset? busyUntil, int cook = 1)
    {
        var busy = busyUntil > now;
        var pots = FindPots(tasks, now, busy ? busyUntil : null);
        var waiting = tasks.Where(t => t.DoneAt is null && t.Cook == cook).OrderBy(t => t.PlannedStart).ThenBy(t => t.TaskOrder).ToList();
        if (waiting.Count == 0) return new(null, null, null, pots);
        if (busy) return new(null, waiting[0].TaskOrder, busyUntil, pots);
        if (pots.Any(p => p.State == "off")) return new(null, waiting[0].TaskOrder, null, pots);   // chưa bật lại bếp thì chưa giao việc mới

        var next = waiting.FirstOrDefault(t => StepsBefore(tasks, t).All(b => b.DoneAt is not null));
        if (next is null)   // mọi việc của mình đều phải đợi người kia
            return new(null, waiting[0].TaskOrder, null, pots, StepsBefore(tasks, waiting[0]).First(b => b.DoneAt is null).TaskOrder);
        var startAt = CanStartAt(tasks, next, pots, now);

        var handsBusyUntil = Later(startAt, now).AddMinutes(MinutesWithoutBreak(tasks, next) * SafetyMargin);
        // Chống cháy: làm việc này xong mà có nồi khác quá hạn thì làm nồi đó trước, miễn là các bước trước của nồi đó đã xong
        var danger = pots
            .Where(p => p.NextTaskOrder != next.TaskOrder && waiting.Any(t => t.TaskOrder == p.NextTaskOrder && StepsBefore(tasks, t).All(b => b.DoneAt is not null)) && p.DeadlineAt < handsBusyUntil)
            .OrderBy(p => p.DeadlineAt).FirstOrDefault();
        if (danger is not null)
        {
            next = tasks.Single(t => t.TaskOrder == danger.NextTaskOrder);
            startAt = CanStartAt(tasks, next, pots, now);
        }

        return startAt <= now
            ? new(next.TaskOrder, FollowingTask(waiting, next)?.TaskOrder, null, pots)
            : new(null, next.TaskOrder, startAt, pots);
    }

    // Trả các bước cùng món phải xong trước bước này
    public static IEnumerable<GuideTask> StepsBefore(IReadOnlyList<GuideTask> tasks, GuideTask task)
    {
        var dish = tasks.Where(t => t.RecipeId == task.RecipeId).OrderBy(t => t.StepOrder).ToList();
        var i = dish.FindIndex(t => t.TaskOrder == task.TaskOrder);
        while (i > 0 && dish[i].CanOverlapPrevious && dish[i - 1].StepOrder == dish[i].StepOrder - 1) i--;
        return dish.Take(i);
    }

    // Trả các nồi đang trên bếp, nồi gấp nhất đứng đầu
    private static List<Pot> FindPots(IReadOnlyList<GuideTask> tasks, DateTimeOffset now, DateTimeOffset? busyUntil)
    {
        var pots = new List<Pot>();
        foreach (var task in tasks.Where(t => t.DoneAt is not null && t.OnStove))
        {
            var next = NextStep(tasks, task);
            if (next?.DoneAt is not null) continue;

            var stopped = now - (task.HeatOffAt ?? now);   // bếp tắt bao lâu thì giờ chín lùi bấy lâu
            var readyAt = task.Ready + stopped;
            var deadline = readyAt.AddMinutes(task.Hold);
            var nextGiven = next?.StartedAt <= now;
            var doingNext = nextGiven && next!.OnStove;   // đang làm bước sau trên cùng nồi
            if (nextGiven)   // đang làm đúng nhịp thì không báo quá giờ. Bước sau là tắt bếp thì không cho thêm phần dư
                deadline = busyUntil is not null ? Earlier(deadline, LatestEnd(next!))
                    : Later(deadline, doingNext ? HandsFreeAt(next!) : next!.StartedAt!.Value.AddMinutes(next.Active));
            var state = task.HeatOffAt is not null ? busyUntil is null ? "off" : "turn_off"
                : deadline < busyUntil ? "turn_off"
                : now > deadline.AddMinutes(1) ? "overdue"
                : now >= readyAt ? "ready" : "cooking";
            pots.Add(new(task.Burner!.Value, task.RecipeId, task.Heat!.Value, readyAt, deadline, next?.TaskOrder, state, task.TaskOrder, doingNext,
                task.HeatOffAt is { } off ? Math.Max(0, (int)Math.Ceiling((task.Ready - off).TotalMinutes)) : null));
        }

        // Bước bật bếp đầu tiên đã giao mà chưa bấm Xong: vẫn phải canh, vì có thể người nấu quên bấm
        foreach (var task in tasks.Where(t => t.DoneAt is null && t.OnStove && (t.StartedAt <= now || t.HeatOffAt is not null)))
        {
            var previous = tasks.Where(t => t.RecipeId == task.RecipeId && t.StepOrder < task.StepOrder).MaxBy(t => t.StepOrder);
            if (previous is { OnStove: true, DoneAt: not null }) continue;   // đã canh ở trên

            var deadline = LatestEnd(task with { StartedAt = task.StartedAt ?? now });
            var state = task.HeatOffAt is not null ? busyUntil is null ? "off" : "turn_off"
                : deadline < busyUntil ? "turn_off"
                : now > deadline.AddMinutes(1) ? "overdue"
                : now > HandsFreeAt(task) ? "confirm" : null;
            if (state is not null)
                pots.Add(new(task.Burner!.Value, task.RecipeId, task.Heat!.Value, deadline.AddMinutes(-task.Hold), deadline, task.TaskOrder, state,
                    task.TaskOrder, true, task.HeatOffAt is null ? null : 0));
        }
        return pots.OrderBy(p => p.DeadlineAt).ToList();
    }

    public static GuideTask? NextStep(IReadOnlyList<GuideTask> tasks, GuideTask task) =>
        tasks.Where(t => t.RecipeId == task.RecipeId && t.StepOrder > task.StepOrder).MinBy(t => t.StepOrder);

    // Giờ đáng lẽ tay đã làm xong, tính dư 50%
    private static DateTimeOffset HandsFreeAt(GuideTask task) => task.StartedAt!.Value.AddMinutes(Math.Max(task.Active + 1, task.Active * SafetyMargin));

    // Giờ muộn nhất nồi chịu được, nếu người nấu làm đúng giờ mà quên bấm Xong
    private static DateTimeOffset LatestEnd(GuideTask task) => task.StartedAt!.Value.AddMinutes(task.Active + task.Wait + task.Hold);

    // Trả giờ sớm nhất làm được việc này
    private static DateTimeOffset CanStartAt(IReadOnlyList<GuideTask> tasks, GuideTask task, List<Pot> pots, DateTimeOffset now)
    {
        if (task.StartedAt <= now) return task.StartedAt.Value;   // đã giao rồi thì không bắt chờ nữa
        var ready = StepsBefore(tasks, task).Select(b => b.Ready)
            .DefaultIfEmpty(DateTimeOffset.MinValue).Max();
        var pot = pots.FirstOrDefault(p => p.NextTaskOrder == task.TaskOrder);
        if (pot is not null && pot.DeadlineAt <= task.PlannedStart) return ready;
        // Nấu nhanh hơn lịch: nồi chín là làm luôn, trừ khi lịch cố ý chừa khoảng chờ để các món xong cùng lúc
        var before = pot is null ? null : tasks.Single(t => t.TaskOrder == pot.TaskOrder);
        if (before is not null && before.TaskOrder != task.TaskOrder &&
            task.PlannedStart < before.PlannedStart.AddMinutes(before.Active + before.Wait + 1)) return ready;
        return task.PlannedStart < ready.AddMinutes(1) ? ready : task.PlannedStart;   // lịch làm tròn phút, lệch dưới 1 phút thì làm luôn
    }

    // Trả số phút tay phải làm liền, không dừng được
    private static int MinutesWithoutBreak(IReadOnlyList<GuideTask> tasks, GuideTask task)
    {
        var minutes = task.Active;
        while (task.Wait == 0 && task.Hold == 0)
        {
            var next = NextStep(tasks, task);
            if (next is null || next.DoneAt is not null) break;
            minutes += next.Active;
            task = next;
        }
        return minutes;
    }

    private static GuideTask? FollowingTask(List<GuideTask> waiting, GuideTask current) =>
        waiting.FirstOrDefault(t => t.TaskOrder != current.TaskOrder);

    public static DateTimeOffset Later(DateTimeOffset a, DateTimeOffset b) => a > b ? a : b;
    private static DateTimeOffset Earlier(DateTimeOffset a, DateTimeOffset b) => a < b ? a : b;
}
