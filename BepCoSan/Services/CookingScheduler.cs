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
    public int Cook { get; set; } = 1;   // người số mấy làm

    public int HandsEnd => Start + Active;
    public int End => Start + Active + Wait;
    public bool UsesBurner => Heat is not null;
}

// Xếp lịch nấu theo 4 luật: mỗi người làm một việc mỗi lúc, không quá số bếp,
// bước trước xong mới tới bước sau, không để món quá hạn
public static class CookingScheduler
{
    // Xếp lịch theo lựa chọn của người dùng.
    // Nhận: các món, xen kẽ hay từng món, số bếp, số người nấu, có sơ chế hết trước không, số phút nghỉ khi đổi món.
    // Trả: lịch nấu, null nếu không xếp được.
    public static List<PlanStep>? Plan(IReadOnlyList<List<PlanStep>> dishes, bool together, int burners, int cooks, bool prepFirst, int rest,
        CancellationToken cancellationToken = default)
    {
        var oneByOne = OneByOne(dishes, burners, !prepFirst, cooks, cancellationToken);
        if (!together) return oneByOne;
        var plan = Together(dishes, burners, prepFirst, rest, cooks, cancellationToken);
        // Nấu xen kẽ không được lâu hơn nấu từng món. Lâu hơn thì bỏ phút nghỉ khi đổi món
        if (rest > 0 && (plan is null || plan.Max(s => s.End) > oneByOne.Max(s => s.End)))
            plan = Together(dishes, burners, prepFirst, 0, cooks, cancellationToken) ?? plan;
        return plan;
    }

    // Xếp nhiều món xen kẽ, các món xong gần nhau.
    // Nhận: các món, số bếp, có sơ chế hết trước không, số phút nghỉ khi đổi món, số người nấu.
    // Trả: lịch ngắn nhất tìm được, null nếu không xếp được.
    public static List<PlanStep>? Together(IReadOnlyList<List<PlanStep>> dishes, int burners, bool prepFirst, int rest, int cooks = 1,
        CancellationToken cancellationToken = default)
    {
        var plan = new ScheduleSearch(dishes, burners, prepFirst, rest, cooks, cancellationToken).Run();
        return plan is null ? null : Finish(plan, burners);
    }

    // Xếp từng món, xong món này mới tới món kia.
    // Nhận: các món, số bếp, có được làm chồng bước trong cùng món không, số người nấu.
    // Trả: lịch của tất cả món nối tiếp nhau.
    public static List<PlanStep> OneByOne(IReadOnlyList<List<PlanStep>> dishes, int burners, bool overlapInsideDish, int cooks = 1,
        CancellationToken cancellationToken = default)
    {
        var result = new List<PlanStep>();
        var time = 0;
        foreach (var dish in dishes.OrderByDescending(d => d[^1].Hold))
        {
            // Hai người mà làm lần lượt từng bước thì một người đứng không, nên cho làm chồng
            var plan = (overlapInsideDish || cooks > 1 ? Together([dish], burners, !overlapInsideDish, 0, cooks, cancellationToken) : null) ?? StepByStep(dish);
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

    // Trả về phút mà nồi rời khỏi bếp
    public static int BurnerEnd(PlanStep step, IEnumerable<PlanStep> all)
    {
        if (step.Heat == 0) return step.End;
        var next = all.Where(p => p.RecipeId == step.RecipeId && p.StepOrder > step.StepOrder).MinBy(p => p.StepOrder);
        return next is not null && next.UsesBurner ? Math.Max(next.Start, step.End) : step.End;
    }

    // Đổi giờ về mốc 0, sắp theo thời gian và gán số bếp
    private static List<PlanStep> Finish(List<PlanStep> plan, int burners)
    {
        var first = plan.Min(s => s.Start);
        foreach (var step in plan) step.Start -= first;
        var sorted = plan.OrderBy(s => s.Start).ThenBy(s => s.StepOrder).ToList();

        PlanStep? Previous(PlanStep step) => sorted.Where(p => p.RecipeId == step.RecipeId && p.StepOrder < step.StepOrder).MaxBy(p => p.StepOrder);
        var freeAt = new int[burners];
        // Cùng một phút thì nồi đang trên bếp giữ chỗ trước, rồi mới tới nồi mới
        foreach (var step in sorted.Where(s => s.UsesBurner).OrderBy(s => s.Start).ThenByDescending(s => Previous(s) is { Heat: > 0 }))
        {
            var burner = Previous(step) is { Heat: > 0 } pot ? pot.Burner!.Value - 1 : Array.FindIndex(freeAt, free => free <= step.Start);
            step.Burner = burner + 1;
            freeAt[burner] = BurnerEnd(step, sorted);
        }
        return sorted;
    }

    internal static PlanStep Copy(PlanStep s) => new()
    {
        RecipeId = s.RecipeId, StepOrder = s.StepOrder, Active = s.Active, Wait = s.Wait, Hold = s.Hold,
        Heat = s.Heat, CanOverlapPrevious = s.CanOverlapPrevious, Start = s.Start, Cook = s.Cook
    };
}
