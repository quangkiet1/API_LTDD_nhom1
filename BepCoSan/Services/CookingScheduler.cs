namespace BepCoSan.Services;

// Một bước nấu đưa vào xếp lịch
public sealed class PlanStep
{
    public required string RecipeId { get; init; }
    public required int StepOrder { get; init; }
    public required int Active { get; init; }   // phút tay bận
    public required int Wait { get; init; }   // phút chờ chín
    public required int Hold { get; init; }   // chín rồi để thêm được bao lâu
    public required int? Heat { get; init; }   // null = không dùng bếp, 0 = tắt bếp
    public bool CanOverlapPrevious { get; init; }

    public int Start { get; set; }
    public int? Burner { get; set; }

    public int HandsEnd => Start + Active;
    public int End => Start + Active + Wait;
    public bool UsesBurner => Heat is not null;
}

// Xếp lịch nấu theo 3 luật: tay làm một việc mỗi lúc, không quá số bếp, không để món quá hạn
public static class CookingScheduler
{
    private const int MaxTries = 1_500_000;   // giới hạn số lần thử để API không bị treo

    private static readonly int[] EarlyFinish = [0, 1, 2, 3, 4, 5, 6, 8, 10, 12, 15, 20, 30];   // món xong sớm hơn giờ ăn mấy phút

    // Xếp nhiều món xen kẽ, các món xong gần nhau.
    // Nhận: các món, số bếp, có sơ chế hết trước không, số phút nghỉ khi đổi món.
    // Trả: lịch ngắn nhất tìm được, null nếu không xếp được.
    public static List<PlanStep>? Together(IReadOnlyList<List<PlanStep>> dishes, int burners, bool prepFirst, int rest)
    {
        List<PlanStep>? best = null;
        var bestLength = int.MaxValue;
        var tries = 0;

        foreach (var early in EarlyFinishChoices(dishes, 0))
        foreach (var order in Permutations([.. Enumerable.Range(0, dishes.Count)]))
        {
            if (tries > MaxTries) break;
            var placed = TryPlace(dishes, order, early, burners, prepFirst, rest, ref tries);
            if (placed is null) continue;
            var length = -placed.Min(s => s.Start);
            if (length >= bestLength) continue;
            bestLength = length;
            best = placed.Select(Copy).ToList();
        }

        return best is null ? null : Finish(best, burners);
    }

    // Xếp từng món, xong món này mới tới món kia.
    // Nhận: các món, số bếp, có được làm chồng bước trong cùng món không.
    // Trả: lịch của tất cả món nối tiếp nhau.
    public static List<PlanStep> OneByOne(IReadOnlyList<List<PlanStep>> dishes, int burners, bool overlapInsideDish)
    {
        var result = new List<PlanStep>();
        var time = 0;
        foreach (var dish in dishes.OrderByDescending(d => d[^1].Hold))
        {
            var plan = (overlapInsideDish ? Together([dish], burners, false, 0) : null) ?? StepByStep(dish);
            foreach (var step in plan) step.Start += time;
            time = plan.Max(s => s.End);
            result.AddRange(plan);
        }
        return Finish(result, burners);
    }

    private static List<PlanStep> StepByStep(List<PlanStep> dish)
    {
        var time = 0;
        var plan = dish.Select(Copy).ToList();
        foreach (var step in plan)
        {
            step.Start = time;
            time = step.End;
        }
        return plan;
    }

    // Thử xếp theo một thứ tự món. Trả null nếu vướng.
    private static List<PlanStep>? TryPlace(IReadOnlyList<List<PlanStep>> dishes, int[] order, int[] early,
        int burners, bool prepFirst, int rest, ref int tries)
    {
        var placed = new List<PlanStep>();
        foreach (var d in order)
            if (!Place(dishes[d], CookingSteps(dishes[d]), early[d], placed, null, burners, rest, ref tries)) return null;

        int? prepDeadline = prepFirst ? placed.Min(s => s.Start) : null;
        foreach (var d in order)
            if (!Place(dishes[d], PrepSteps(dishes[d]), early[d], placed, prepDeadline, burners, rest, ref tries)) return null;
        return placed;
    }

    // Đặt bước cuối sát giờ ăn rồi lùi dần về bước đầu (quay lui).
    // Nhận: các bước còn phải đặt (steps) và các bước đã đặt (placed).
    // Trả: true nếu đặt được hết.
    private static bool Place(List<PlanStep> dish, List<PlanStep> steps, int early, List<PlanStep> placed,
        int? prepDeadline, int burners, int rest, ref int tries)
    {
        if (steps.Count == 0) return true;
        var step = steps[^1];
        var others = steps[..^1];

        var followers = placed.Where(p => p.RecipeId == step.RecipeId && MustWaitFor(dish, p, step)).ToList();
        var latestEnd = followers.Count == 0 ? -early : followers.Min(f => f.Start);
        var earliestEnd = followers.Count == 0 ? latestEnd : latestEnd - step.Hold;

        for (var end = latestEnd; end >= earliestEnd; end--)
        {
            if (++tries > MaxTries) return false;
            step.Start = end - step.Active - step.Wait;
            if (prepDeadline is not null && step.HandsEnd > prepDeadline) continue;
            if (!HandsFree(step, placed, rest) || !BurnerFree(step, dish, placed, burners)) continue;

            // Đặt thử bước này, bước trước không đặt được thì gỡ ra và dời sớm hơn 1 phút
            placed.Add(step);
            if (Place(dish, others, early, placed, prepDeadline, burners, rest, ref tries)) return true;
            placed.Remove(step);
        }
        return false;
    }

    // Trả true nếu bước later phải đợi bước step xong
    private static bool MustWaitFor(List<PlanStep> dish, PlanStep later, PlanStep step)
    {
        var i = dish.IndexOf(later);
        while (i > 0 && dish[i].CanOverlapPrevious) i--;
        return dish.IndexOf(step) < i;
    }

    // Luật 1: trả true nếu lúc đó tay đang rảnh
    private static bool HandsFree(PlanStep step, List<PlanStep> placed, int rest) => placed.All(p =>
    {
        var gap = p.RecipeId == step.RecipeId ? 0 : rest;
        return step.HandsEnd + gap <= p.Start || p.HandsEnd + gap <= step.Start;
    });

    // Luật 2: trả true nếu còn bếp trống
    private static bool BurnerFree(PlanStep step, List<PlanStep> dish, List<PlanStep> placed, int burners)
    {
        if (!step.UsesBurner) return true;
        var all = placed.Append(step).ToList();
        for (var minute = step.Start; minute < BurnerEnd(step, all); minute++)
            if (all.Count(p => p.UsesBurner && p.Start <= minute && minute < BurnerEnd(p, all)) > burners) return false;
        return true;
    }

    // Trả về phút mà nồi rời khỏi bếp
    public static int BurnerEnd(PlanStep step, IEnumerable<PlanStep> all)
    {
        if (step.Heat == 0) return step.End;
        var next = all.FirstOrDefault(p => p.RecipeId == step.RecipeId && p.StepOrder == step.StepOrder + 1);
        return next is not null && next.UsesBurner ? Math.Max(next.Start, step.End) : step.End;
    }

    private static List<PlanStep> PrepSteps(List<PlanStep> dish) => dish.TakeWhile(s => !s.UsesBurner).ToList();
    private static List<PlanStep> CookingSteps(List<PlanStep> dish) => dish.SkipWhile(s => !s.UsesBurner).ToList();

    // Đổi giờ về mốc 0, sắp theo thời gian và gán số bếp
    private static List<PlanStep> Finish(List<PlanStep> plan, int burners)
    {
        var first = plan.Min(s => s.Start);
        foreach (var step in plan) step.Start -= first;
        var sorted = plan.OrderBy(s => s.Start).ThenBy(s => s.StepOrder).ToList();

        var freeAt = new int[burners];
        foreach (var step in sorted.Where(s => s.UsesBurner))
        {
            var previous = sorted.FirstOrDefault(p => p.RecipeId == step.RecipeId && p.StepOrder == step.StepOrder - 1
                && p.UsesBurner && p.Heat != 0);
            var burner = previous?.Burner - 1 ?? Array.FindIndex(freeAt, free => free <= step.Start);
            step.Burner = burner + 1;
            freeAt[burner] = BurnerEnd(step, sorted);
        }
        return sorted;
    }

    private static PlanStep Copy(PlanStep s) => new()
    {
        RecipeId = s.RecipeId, StepOrder = s.StepOrder, Active = s.Active, Wait = s.Wait, Hold = s.Hold,
        Heat = s.Heat, CanOverlapPrevious = s.CanOverlapPrevious, Start = s.Start
    };

    private static IEnumerable<int[]> EarlyFinishChoices(IReadOnlyList<List<PlanStep>> dishes, int index)
    {
        if (index == dishes.Count) { yield return []; yield break; }
        foreach (var rest in EarlyFinishChoices(dishes, index + 1))
        foreach (var minute in EarlyFinish.Where(m => m <= dishes[index][^1].Hold))
            yield return [minute, .. rest];
    }

    private static IEnumerable<int[]> Permutations(int[] items)
    {
        if (items.Length < 2) { yield return items; yield break; }
        foreach (var first in items)
        foreach (var rest in Permutations([.. items.Where(i => i != first)]))
            yield return [first, .. rest];
    }
}
