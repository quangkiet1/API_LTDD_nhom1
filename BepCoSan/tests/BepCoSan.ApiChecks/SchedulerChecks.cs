using System.Diagnostics;
using BepCoSan.Services;

namespace BepCoSan.ApiChecks;

// Kiểm tra thuật toán xếp lịch, không cần API hay database
internal static class SchedulerChecks
{
    // Mỗi bước: tay nhanh, tay chậm, chờ, lửa, để thêm được, làm chồng
    private static readonly (int, int, int, int?, int, bool)[] Soup =
    [
        (8, 12, 0, null, 60, false), (12, 18, 0, null, 120, true), (2, 2, 0, 2, 0, false), (1, 2, 8, 3, 10, false),
        (3, 5, 0, 1, 5, false), (1, 2, 3, 2, 2, false), (1, 2, 7, 2, 3, false), (1, 2, 3, 2, 1, false),
        (2, 3, 0, 2, 2, false), (1, 2, 0, 0, 15, false)
    ];
    private static readonly (int, int, int, int?, int, bool)[] Greens =
    [
        (10, 16, 0, null, 120, false), (1, 1, 10, 3, 10, true), (1, 1, 0, 3, 0, false), (1, 2, 0, 0, 60, false),
        (2, 2, 0, 2, 0, false), (2, 2, 0, 3, 0, false), (1, 1, 0, 0, 5, false)
    ];
    private static readonly (int, int, int, int?, int, bool)[] Pork =
    [
        (10, 15, 0, null, 120, false), (3, 5, 20, null, 60, false), (2, 3, 10, 3, 5, true), (4, 6, 0, 0, 60, false),
        (6, 9, 0, 2, 0, false), (5, 8, 40, 1, 10, false), (1, 2, 15, 1, 10, false), (1, 1, 0, 0, 60, false)
    ];

    public static void Run()
    {
        DemoMeal();
        ModesAndServings();
        RandomMeals();
        NothingMissed();
        Cancelled();
        SafetyGate();
        TwoCooksGuide();
        SlowCook(1);
        SlowCook(2);
        Console.WriteLine("PASS: LICH scheduler checks completed.");
    }

    private static void DemoMeal()
    {
        foreach (var burners in new[] { 1, 2 })
        {
            Expect("nhanh, xen kẽ", CookingScheduler.Together([Dish("canh", Soup, false), Dish("rau", Greens, false)], burners, false, 0), burners, 0);
            Expect("chậm, xen kẽ", CookingScheduler.Together([Dish("canh", Soup, true), Dish("rau", Greens, true)], burners, true, 1), burners, 1);
            Expect("nhanh, từng món", CookingScheduler.OneByOne([Dish("canh", Soup, false), Dish("rau", Greens, false)], burners, true), burners, 0, true);
            Expect("chậm, từng món", CookingScheduler.OneByOne([Dish("canh", Soup, true), Dish("rau", Greens, true)], burners, false), burners, 0, true);
        }
        Expect("nhanh, 3 món", CookingScheduler.Together([Dish("canh", Soup, false), Dish("rau", Greens, false), Dish("thit", Pork, false)], 2, false, 0), 2, 0);
        var watch = Stopwatch.StartNew();
        var slow = CookingScheduler.Together([Dish("canh", Soup, true), Dish("rau", Greens, true), Dish("thit", Pork, true)], 2, true, 1);
        Console.WriteLine($"INFO: chậm, 3 món xen kẽ: {(slow is null ? "không xếp được" : Length(slow) + " phút")} ({watch.ElapsedMilliseconds} ms)");
        if (slow is not null) Validate(slow, 2, 1, false);
    }

    // Nhiều người ăn hơn thì không được nhanh hơn, xen kẽ không lâu hơn từng món, hai người không lâu hơn một người
    private static void ModesAndServings()
    {
        foreach (var slow in new[] { false, true })
        foreach (var burners in new[] { 1, 2 })
        {
            int[] before = [0, 0];
            foreach (var servings in new[] { 1, 2, 3, 4, 5, 6, 8 })
            {
                List<PlanStep>[] dishes = [Dish("canh", Soup, slow, 60 + 10 * servings, [1, 2, 4]), Dish("rau", Greens, slow, 70 + 10 * servings, [1])];
                var lengths = new int[2];
                foreach (var cooks in new[] { 1, 2 })
                {
                    var mixed = CookingScheduler.Plan(dishes, true, burners, cooks, slow, slow ? 1 : 0);
                    var oneByOne = CookingScheduler.Plan(dishes, false, burners, cooks, slow, slow ? 1 : 0)!;
                    Check(mixed is not null, $"{servings} người, {burners} bếp: không xếp được.");
                    Validate(mixed!, burners, 0, false, cooks);
                    Validate(oneByOne, burners, 0, true, cooks);
                    Check(Length(mixed!) <= Length(oneByOne), $"{servings} người, {burners} bếp, {cooks} người nấu: xen kẽ lâu hơn từng món.");
                    Check(Length(mixed!) >= before[cooks - 1], $"{servings} người ăn lại nhanh hơn ít người ăn ({burners} bếp, {cooks} người nấu).");
                    lengths[cooks - 1] = before[cooks - 1] = Length(mixed!);
                }
                Check(lengths[1] < lengths[0], "Hai người nấu phải nhanh hơn một người.");
            }
            Console.WriteLine($"PASS: {(slow ? "chậm" : "nhanh")}, {burners} bếp, 1–8 người ăn: lâu dần theo số người, 8 người ăn cần {before[0]} phút, hai người nấu {before[1]} phút");
        }
    }

    private static void TwoCooksGuide()
    {
        var now = DateTimeOffset.UnixEpoch.AddHours(1);
        List<GuideTask> tasks = [new(1, "rau", 1, false, now, 8, 0, 60, null, null, null, 1), new(2, "rau", 2, false, now.AddMinutes(8), 2, 0, 0, 3, 1, null, 2)];
        var second = CookingGuide.Choose(tasks, now, null, 2);
        Check(CookingGuide.Choose(tasks, now, null, 1).CurrentTaskOrder == 1 && second.CurrentTaskOrder is null && second.WaitingFor == 1, "Người 2 phải đợi người 1 làm xong rau.");
        tasks[0] = tasks[0] with { DoneAt = now.AddMinutes(8) };
        Check(CookingGuide.Choose(tasks, now.AddMinutes(8), null, 2).CurrentTaskOrder == 2, "Người 1 xong thì người 2 được làm.");
        // Nước đã sôi lâu nhưng người 1 chưa sơ chế xong rau: không được giao việc chần rau
        List<GuideTask> boiling = [new(1, "rau", 1, false, now, 30, 0, 60, null, null, null, 1), new(2, "rau", 2, true, now, 1, 2, 1, 3, 1, now.AddMinutes(1), 2),
            new(3, "rau", 3, false, now.AddMinutes(30), 1, 0, 0, 3, 1, null, 2), new(4, "canh", 1, false, now, 10, 0, 60, null, null, null, 2)];
        Check(CookingGuide.Choose(boiling, now.AddMinutes(5), null, 2).CurrentTaskOrder == 4, "Bước trước của nồi chưa xong thì làm việc khác.");
        Console.WriteLine("PASS: hai người nấu: bước trước chưa xong thì người kia phải đợi");
    }

    private static void Expect(string name, List<PlanStep>? plan, int burners, int rest, bool oneByOne = false)
    {
        var watch = Stopwatch.StartNew();
        Check(plan is not null, $"{name}, {burners} bếp: không xếp được lịch.");
        Validate(plan!, burners, rest, oneByOne);
        Console.WriteLine($"PASS: {name}, {burners} bếp -> {Length(plan!)} phút");
    }

    private static void RandomMeals()
    {
        var random = new Random(2027);
        int found = 0, none = 0;
        long slowest = 0;
        for (var n = 0; n < 150; n++)
        {
            var dishes = Enumerable.Range(0, random.Next(1, 4)).Select(d => RandomDish($"mon{d}", random)).ToList();
            var burners = random.Next(1, 3);
            var watch = Stopwatch.StartNew();
            var plan = CookingScheduler.Together(dishes, burners, random.Next(2) == 0, 0);
            slowest = Math.Max(slowest, watch.ElapsedMilliseconds);
            if (plan is null) none++; else { found++; Validate(plan, burners, 0, false); }
            Validate(CookingScheduler.OneByOne(dishes, burners, random.Next(2) == 0), burners, 0, true);
            if (CookingScheduler.Together(dishes, burners, false, 1, 2) is { } pair) Validate(pair, burners, 1, false, 2);
        }
        Check(found > 50, $"Chỉ xếp được {found}/150 mâm ngẫu nhiên.");
        Console.WriteLine($"PASS: 150 mâm ngẫu nhiên: {found} có lịch đúng luật, {none} không xếp được, lâu nhất {slowest} ms");
    }

    // So với cách thử hết mọi khả năng trên mâm nhỏ: có lịch thì phải tìm ra
    private static void NothingMissed()
    {
        var random = new Random(11);
        int possible = 0, gap = 0;
        for (var n = 0; n < 600; n++)
        {
            var burners = random.Next(1, 3);
            List<PlanStep>[] dishes = [Small("a", random), Small("b", random)];
            var shortest = ShortestByHand(dishes, burners);
            var plan = CookingScheduler.Together(dishes, burners, false, 0);
            Check(plan is null == shortest is null, $"Mâm nhỏ {n}: thử hết thì {(shortest is null ? "không có" : "có")} lịch, thuật toán nói ngược lại.");
            if (plan is null) continue;
            Validate(plan, burners, 0, false);
            possible++;
            if (Length(plan) > shortest) gap++;
        }
        Check(possible is > 100 and < 600, $"Bộ mâm nhỏ không đủ đa dạng: {possible}/600 có lịch.");
        Console.WriteLine($"PASS: 600 mâm nhỏ, {possible} mâm có lịch đều tìm ra, không sót. {gap} mâm có lịch dài hơn mức ngắn nhất");

        static List<PlanStep> Small(string id, Random r) => Enumerable.Range(1, 3).Select(i => new PlanStep
        {
            RecipeId = id, StepOrder = i, Active = r.Next(1, 6), Wait = i == 3 ? 0 : r.Next(0, 2) * r.Next(1, 8), Hold = i == 3 ? r.Next(0, 26) : r.Next(0, 3), Heat = r.Next(0, 5) == 0 ? null : 2
        }).ToList();
    }

    // Thử mọi giờ của mọi bước trong mâm 2 món. Trả: số phút ngắn nhất, null nếu không có lịch nào
    private static int? ShortestByHand(List<PlanStep>[] dishes, int burners)
    {
        List<int[]> Starts(List<PlanStep> d)   // giờ bắt đầu của 3 bước, món kết thúc ở phút 0
        {
            var all = new List<int[]>();
            for (var x = 0; x <= d[0].Hold; x++)
            for (var y = 0; y <= d[1].Hold; y++)
            {
                var c = -d[2].Active - d[2].Wait;
                var b = c - y - d[1].Active - d[1].Wait;
                all.Add([b - x - d[0].Active - d[0].Wait, b, c]);
            }
            return all;
        }
        int? best = null;
        var second = Starts(dishes[1]);
        foreach (var a in Starts(dishes[0]))
        foreach (var b in second)
        for (var shift = -dishes[1][2].Hold; shift <= dishes[0][2].Hold; shift++)   // món hai xong sau món một bao nhiêu phút
        {
            var length = Math.Max(0, shift) - Math.Min(a[0], b[0] + shift);
            if (length >= best) continue;
            var fits = true;
            for (var i = 0; i < 3 && fits; i++)
            for (var j = 0; j < 3 && fits; j++)
            {
                var (p, q, s, t) = (dishes[0][i], dishes[1][j], a[i], b[j] + shift);
                fits = !(s < t + q.Active && t < s + p.Active);
                if (!fits || burners == 2 || !p.UsesBurner || !q.UsesBurner) continue;
                var end1 = i < 2 && dishes[0][i + 1].UsesBurner ? a[i + 1] : s + p.Active + p.Wait;   // nồi nằm trên bếp tới bước sau
                var end2 = j < 2 && dishes[1][j + 1].UsesBurner ? b[j + 1] + shift : t + q.Active + q.Wait;
                fits = !(s < end2 && t < end1);
            }
            if (fits) best = length;
        }
        return best;
    }

    // App ngắt kết nối thì dừng xếp lịch, không chạy tiếp cho hết
    private static void Cancelled()
    {
        List<PlanStep>[] dishes = [Dish("canh", Soup, true), Dish("rau", Greens, true), Dish("thit", Pork, true)];
        using var stop = new CancellationTokenSource();
        stop.Cancel();
        var watch = Stopwatch.StartNew();
        try { CookingScheduler.Plan(dishes, true, 1, 1, true, 1, stop.Token); }
        catch (OperationCanceledException)
        {
            Console.WriteLine($"PASS: hủy giữa chừng thì dừng sau {watch.ElapsedMilliseconds} ms");
            return;
        }
        Check(false, "Đã hủy mà vẫn xếp lịch tiếp.");
    }

    private static List<PlanStep> RandomDish(string id, Random random)
    {
        var steps = new List<PlanStep>();
        for (var i = 0; i < random.Next(1, 3); i++) Add(null, 0, 120);
        for (var i = 0; i < random.Next(1, 5); i++) Add(random.Next(1, 4), random.Next(2) * random.Next(3, 20), random.Next(0, 8));
        Add(0, 0, random.Next(5, 30));
        return steps;
        void Add(int? heat, int wait, int hold) => steps.Add(new()
        {
            RecipeId = id, StepOrder = steps.Count + 1, Active = random.Next(1, 8), Wait = wait, Hold = hold, Heat = heat
        });
    }

    private static void SafetyGate()
    {
        var now = DateTimeOffset.UnixEpoch.AddHours(1);
        List<GuideTask> tasks =
        [
            new(1, "canh", 1, false, now.AddMinutes(-10), 1, 7, 3, 2, 1, now.AddMinutes(-7)),
            new(2, "rau", 1, false, now.AddMinutes(-1), 8, 0, 120, null, null, null),
            new(3, "canh", 2, false, now.AddMinutes(7), 1, 0, 15, 0, 1, null)
        ];
        var choice = CookingGuide.Choose(tasks, now, null);
        Check(choice.CurrentTaskOrder == 3, "Cổng an toàn không ưu tiên nồi sắp cháy.");
        Check(choice.Pots.Single().State == "ready", "Nồi đã chín phải ở trạng thái ready.");
        Check(CookingGuide.Choose(tasks, now.AddMinutes(5), null).Pots.Single().State == "overdue", "Nồi quá hạn không được báo.");

        var busy = CookingGuide.Choose(tasks, now, now.AddMinutes(10));
        Check(busy.CurrentTaskOrder is null && busy.Pots.Single().State == "turn_off", "Bận 10 phút thì phải báo tắt bếp.");
        Console.WriteLine("PASS: cổng an toàn chọn nồi sắp cháy, báo quá hạn, báo tắt bếp khi bận");
    }

    private static void SlowCook(int cooks)
    {
        var random = new Random(7);
        int meals = 500, late = 0;
        double worst = 0;
        var lateSteps = new SortedDictionary<string, int>();
        var plan = CookingScheduler.Together([Dish("canh", Soup, false), Dish("rau", Greens, false)], 2, false, 0, cooks)!;
        var hold = Dish("canh", Soup, false).Concat(Dish("rau", Greens, false)).ToDictionary(s => (s.RecipeId, s.StepOrder));
        for (var n = 0; n < meals; n++)
        {
            var start = DateTimeOffset.UnixEpoch;
            var free = new DateTimeOffset[cooks];   // mỗi người rảnh lúc nào
            Array.Fill(free, start);
            double delay = 0, mealWorst = 0;
            var done = new Dictionary<int, DateTimeOffset>();
            var guard = 0;
            while (done.Count < plan.Count)
            {
                Check(++guard < 2000, "Hướng dẫn bị kẹt, không nấu xong được.");
                var who = Array.IndexOf(free, free.Min());
                var now = free[who];
                // Việc người kia đang làm dở thì coi như chưa xong
                var tasks = plan.Select((s, i) => new GuideTask(i + 1, s.RecipeId, s.StepOrder, hold[(s.RecipeId, s.StepOrder)].CanOverlapPrevious,
                    start.AddMinutes(s.Start + delay), s.Active, s.Wait, s.Hold, s.Heat, s.Burner,
                    done.TryGetValue(i + 1, out var at) && at <= now ? at : null, s.Cook)).ToList();
                var guide = CookingGuide.Choose(tasks, now, null, who + 1);
                if (guide.CurrentTaskOrder is not { } order)
                {
                    Check(guide.NextAt > now || cooks == 2, "Bảo chờ nhưng không có giờ làm tiếp.");
                    var other = cooks == 2 && free[1 - who] > now && free[1 - who] < DateTimeOffset.MaxValue ? free[1 - who] : now.AddMinutes(1);
                    free[who] = guide.NextTaskOrder is null ? DateTimeOffset.MaxValue : guide.NextAt is { } at2 && (cooks == 1 || at2 < other) ? at2 : other;
                    continue;
                }
                var task = tasks[order - 1];
                var pot = guide.Pots.FirstOrDefault(p => p.NextTaskOrder == order);
                if (pot is not null && (now - pot.DeadlineAt).TotalMinutes > 1)
                {
                    var key = $"{task.RecipeId} bước {task.StepOrder}";
                    lateSteps[key] = lateSteps.GetValueOrDefault(key) + 1;
                }
                if (pot is not null) mealWorst = Math.Max(mealWorst, (now - pot.DeadlineAt).TotalMinutes);
                now = free[who] = now.AddMinutes(task.Active * (1 + random.NextDouble() * 0.5));
                done[order] = now;
                delay += Math.Max(0, Math.Ceiling((now - task.PlannedStart.AddMinutes(task.Active)).TotalMinutes));
            }
            if (mealWorst > 1) late++;
            worst = Math.Max(worst, mealWorst);
        }
        Console.WriteLine($"INFO: {cooks} người, {meals} lần nấu chậm tới 50%: {late} lần có nồi quá hạn hơn 1 phút, trễ nhất {worst:0.0} phút {string.Join(", ", lateSteps)}");
        Check(late <= meals / 20, "Quá nhiều lần có nồi quá hạn.");
    }

    // percent: nhiều người ăn thì các bước trong scaled lâu hơn bấy nhiêu phần trăm
    private static List<PlanStep> Dish(string id, (int Fast, int Slow, int Wait, int? Heat, int Hold, bool Overlap)[] steps, bool slow, int percent = 100, int[]? scaled = null)
    {
        int Scale(int i, int minutes) => scaled?.Contains(i + 1) == true ? (int)Math.Ceiling(minutes * percent / 100.0) : minutes;
        return steps.Select((s, i) => new PlanStep
        {
            RecipeId = id, StepOrder = i + 1, Active = Scale(i, slow ? s.Slow : s.Fast), Wait = Scale(i, s.Wait), Heat = s.Heat, Hold = s.Hold,
            CanOverlapPrevious = s.Overlap
        }).ToList();
    }

    private static int Length(List<PlanStep> plan) => plan.Max(s => s.End);

    // Báo lỗi nếu lịch vi phạm một trong 3 luật
    private static void Validate(List<PlanStep> plan, int burners, int rest, bool oneByOne, int cooks = 1)
    {
        Check(plan.Min(s => s.Start) == 0, "Lịch phải bắt đầu từ phút 0.");
        for (var minute = 0; minute < Length(plan); minute++)
        {
            var hands = plan.Where(s => s.Start <= minute && minute < s.HandsEnd).Select(s => s.Cook).ToList();
            Check(hands.Distinct().Count() == hands.Count && hands.All(h => h >= 1 && h <= cooks), $"Phút {minute}: một người phải làm hai việc.");
            var on = plan.Where(s => s.UsesBurner && s.Start <= minute && minute < s.End).ToList();
            Check(on.Count <= burners, $"Phút {minute}: dùng quá số bếp.");
            Check(on.Select(s => s.Burner).Distinct().Count() == on.Count, $"Phút {minute}: hai nồi chung một bếp.");
        }
        Check(plan.All(s => s.UsesBurner == s.Burner is not null && s.Burner is null or >= 1 && (s.Burner ?? 1) <= burners), "Số bếp không hợp lệ.");
        foreach (var dish in plan.GroupBy(s => s.RecipeId))
        {
            var steps = dish.OrderBy(s => s.StepOrder).ToList();
            for (var i = 1; i < steps.Count; i++)
            {
                var k = i;
                while (k > 0 && steps[k].CanOverlapPrevious) k--;
                foreach (var before in steps.Take(k)) Check(before.End <= steps[i].Start, $"{dish.Key} bước {steps[i].StepOrder} làm trước khi bước {before.StepOrder} xong.");
            }
            if (oneByOne) continue;
            for (var i = 0; i < steps.Count - 1; i++)
            {
                var followers = steps.Skip(i + 1).Where((_, n) => { var k = i + 1 + n; while (k > 0 && steps[k].CanOverlapPrevious) k--; return i < k; }).ToList();
                Check(followers.Min(f => f.Start) - steps[i].End <= steps[i].Hold, $"{dish.Key} bước {steps[i].StepOrder} bị để quá hạn.");
            }
        }
        if (rest > 0)
        {
            foreach (var sorted in plan.GroupBy(s => s.Cook).Select(g => g.OrderBy(s => s.Start).ToList()))
            for (var i = 1; i < sorted.Count; i++)
                if (sorted[i].RecipeId != sorted[i - 1].RecipeId) Check(sorted[i].Start - sorted[i - 1].HandsEnd >= rest, "Không đủ phút nghỉ khi đổi món.");
        }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
