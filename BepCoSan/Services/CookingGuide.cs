namespace BepCoSan.Services;

// Một việc trong lịch, kèm giờ dự kiến và giờ đã làm xong
public sealed record GuideTask(int TaskOrder, string RecipeId, int StepOrder, bool CanOverlapPrevious,
    DateTimeOffset PlannedStart, int Active, int Wait, int Hold, int? Heat, int? Burner, DateTimeOffset? DoneAt, int Cook = 1);

// Một nồi đang trên bếp. State: cooking, ready, overdue, turn_off
public sealed record Pot(int Burner, string RecipeId, int Heat, DateTimeOffset ReadyAt, DateTimeOffset DeadlineAt,
    int? NextTaskOrder, string State);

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

        var next = waiting.FirstOrDefault(t => StepsBefore(tasks, t).All(b => b.DoneAt is not null));
        if (next is null)   // mọi việc của mình đều phải đợi người kia
            return new(null, waiting[0].TaskOrder, null, pots, StepsBefore(tasks, waiting[0]).First(b => b.DoneAt is null).TaskOrder);
        var startAt = CanStartAt(tasks, next, pots);

        var handsBusyUntil = Later(startAt, now).AddMinutes(MinutesWithoutBreak(tasks, next) * SafetyMargin);
        // Chống cháy: làm việc này xong mà có nồi khác quá hạn thì làm nồi đó trước, miễn là các bước trước của nồi đó đã xong
        var danger = pots
            .Where(p => p.NextTaskOrder != next.TaskOrder && waiting.Any(t => t.TaskOrder == p.NextTaskOrder && StepsBefore(tasks, t).All(b => b.DoneAt is not null)) && p.DeadlineAt < handsBusyUntil)
            .OrderBy(p => p.DeadlineAt).FirstOrDefault();
        if (danger is not null)
        {
            next = tasks.Single(t => t.TaskOrder == danger.NextTaskOrder);
            startAt = CanStartAt(tasks, next, pots);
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
        foreach (var task in tasks.Where(t => t.DoneAt is not null && t.Heat > 0 && t.Burner is not null))
        {
            var next = tasks.Where(t => t.RecipeId == task.RecipeId && t.StepOrder > task.StepOrder)
                .OrderBy(t => t.StepOrder).FirstOrDefault();
            if (next?.DoneAt is not null) continue;

            var readyAt = task.DoneAt!.Value.AddMinutes(task.Wait);
            var deadline = readyAt.AddMinutes(task.Hold);
            var state = busyUntil is not null && deadline < busyUntil ? "turn_off"
                : now > deadline.AddMinutes(1) ? "overdue"
                : now >= readyAt ? "ready" : "cooking";
            pots.Add(new(task.Burner!.Value, task.RecipeId, task.Heat!.Value, readyAt, deadline, next?.TaskOrder, state));
        }
        return pots.OrderBy(p => p.DeadlineAt).ToList();
    }

    // Trả giờ sớm nhất làm được việc này
    private static DateTimeOffset CanStartAt(IReadOnlyList<GuideTask> tasks, GuideTask task, List<Pot> pots)
    {
        var ready = StepsBefore(tasks, task).Select(b => b.DoneAt!.Value.AddMinutes(b.Wait))
            .DefaultIfEmpty(DateTimeOffset.MinValue).Max();
        var pot = pots.FirstOrDefault(p => p.NextTaskOrder == task.TaskOrder);
        if (pot is not null && pot.DeadlineAt <= task.PlannedStart) return ready;
        return Later(ready, task.PlannedStart);
    }

    // Trả số phút tay phải làm liền, không dừng được
    private static int MinutesWithoutBreak(IReadOnlyList<GuideTask> tasks, GuideTask task)
    {
        var minutes = task.Active;
        while (task.Wait == 0 && task.Hold == 0)
        {
            var next = tasks.Where(t => t.RecipeId == task.RecipeId && t.StepOrder > task.StepOrder).MinBy(t => t.StepOrder);
            if (next is null || next.DoneAt is not null) break;
            minutes += next.Active;
            task = next;
        }
        return minutes;
    }

    private static GuideTask? FollowingTask(List<GuideTask> waiting, GuideTask current) =>
        waiting.FirstOrDefault(t => t.TaskOrder != current.TaskOrder);

    private static DateTimeOffset Later(DateTimeOffset a, DateTimeOffset b) => a > b ? a : b;
}
