namespace BepCoSan.Services;

// Tìm lịch ngắn nhất: đặt từ bước cuối (giờ ăn) lùi về bước đầu, vướng thì gỡ ra thử chỗ khác (quay lui).
// Đã có một lịch rồi thì chỉ tìm lịch ngắn hơn, nhánh nào chắc chắn dài hơn thì bỏ luôn (nhánh cận).
internal sealed class ScheduleSearch
{
    private const int MaxTries = 1_200_000;   // giới hạn số lần thử để API không bị treo
    private static readonly int[] EarlyFinish = [0, 1, 2, 3, 4, 5, 6, 8, 10, 12, 15, 20, 30];   // món xong sớm hơn giờ ăn mấy phút

    private sealed class Node
    {
        public required PlanStep Step;
        public required int Dish;
        public required int Before;   // ít nhất bao nhiêu phút nữa mới tới được bước này
        public Node? Next;   // bước liền sau của món
        public List<Node> Followers = [];   // các bước phải đợi bước này xong
        public bool IsPrep;
        public int Early;   // bước cuối của món xong sớm mấy phút
    }

    private readonly List<List<Node>> _dishes = [];
    private readonly int _burners, _rest, _cooks, _offset, _shortest;
    private readonly bool _prepFirst;
    private readonly CancellationToken _cancel;
    private readonly int[] _burnerLoad;   // mỗi phút có mấy nồi trên bếp
    private readonly int[,] _hands;   // mỗi phút từng người đang làm món nào, 0 = rảnh
    private List<Node> _order = [];
    private List<PlanStep>? _best;
    private int _bestLength, _tries, _limit;
    private bool _everyMinute;   // lượt 2: món được xong sớm bao nhiêu phút cũng được, miễn chưa quá hạn để

    public ScheduleSearch(IReadOnlyList<List<PlanStep>> dishes, int burners, bool prepFirst, int rest, int cooks, CancellationToken cancel)
    {
        (_burners, _prepFirst, _rest, _cooks, _cancel) = (burners, prepFirst, rest, cooks, cancel);
        for (var d = 0; d < dishes.Count; d++) _dishes.Add(Link(dishes[d], d + 1));

        var all = _dishes.SelectMany(d => d).ToList();
        _offset = all.Sum(n => n.Step.Active + n.Step.Wait + rest) + Math.Max(EarlyFinish[^1], _dishes.Max(d => d[^1].Step.Hold));
        _bestLength = _offset;
        _burnerLoad = new int[_offset + rest + 1];
        _hands = new int[cooks, _offset + rest + 1];
        // Không lịch nào ngắn hơn số này: món dài nhất, hoặc tổng việc chia đều cho mọi người
        _shortest = Math.Max(all.Max(n => n.Before + n.Step.Active + n.Step.Wait),
            (all.Sum(n => n.Step.Active) + cooks - 1) / cooks);
    }

    // Trả: lịch ngắn nhất tìm được trong số lần thử cho phép, null nếu không có
    public List<PlanStep>? Run()
    {
        // Mỗi cách chọn thứ tự món và giờ xong món được chia số lần thử bằng nhau, để không kẹt mãi ở một cách dở
        var choices = (from order in Permutations([.. Enumerable.Range(0, _dishes.Count)])
                       from early in EarlyChoices(order, 0)
                       where early.Min() == 0   // phải có món xong đúng giờ ăn
                       orderby early.Sum()
                       select (order, early)).ToList();
        foreach (var (order, early) in choices)
        {
            if (_best is not null && _bestLength <= _shortest) break;
            for (var i = 0; i < order.Length; i++) _dishes[order[i]][^1].Early = early[i];
            Search(order, MaxTries / choices.Count);
        }
        if (_best is not null || _dishes.Count == 1) return _best;

        // Lượt 1 chỉ thử các mốc trong EarlyFinish cho nhanh. Chưa có lịch thì thử lại từng phút một để không bỏ sót
        _everyMinute = true;
        var orders = Permutations([.. Enumerable.Range(0, _dishes.Count)]).ToList();
        foreach (var order in orders) Search(order, MaxTries / orders.Count);
        return _best;
    }

    // Thử xếp theo một thứ tự món. tries: được thử thêm bao nhiêu lần
    private void Search(int[] order, int tries)
    {
        _limit = _tries + tries;
        _order = [.. order.SelectMany(d => _dishes[d].Where(n => !n.IsPrep).Reverse()),
            .. order.SelectMany(d => _dishes[d].Where(n => n.IsPrep).Reverse())];
        Place(0, 0, null);
    }

    // Đặt bước thứ index, rồi tới các bước còn lại. first: phút sớm nhất đã dùng. prepDeadline: giờ phải sơ chế xong
    private void Place(int index, int first, int? prepDeadline)
    {
        if (index == _order.Count)
        {
            _bestLength = -first;
            _best = _order.Select(n => CookingScheduler.Copy(n.Step)).ToList();
            return;
        }
        var node = _order[index];
        var step = node.Step;
        if (_prepFirst && node.IsPrep) prepDeadline ??= first;

        var isLast = node.Followers.Count == 0;
        var latest = !isLast ? node.Followers.Min(f => f.Step.Start) : _everyMinute ? 0 : -node.Early;
        var earliest = isLast && !_everyMinute ? latest : latest - step.Hold;
        for (var end = latest; end >= earliest; end--)
        {
            step.Start = end - step.Active - step.Wait;
            if (node.Before - step.Start >= _bestLength) return;   // lùi nữa chỉ dài hơn lịch đang có
            if (++_tries > _limit) return;
            if (_tries % 1024 == 0) _cancel.ThrowIfCancellationRequested();   // app ngắt kết nối thì dừng luôn
            if (prepDeadline is not null && step.HandsEnd > prepDeadline) continue;

            var burnerEnd = step.Heat > 0 && node.Next is { Step.UsesBurner: true } next ? Math.Max(next.Step.Start, step.End) : step.End;
            if (step.UsesBurner && !BurnerFree(step.Start, burnerEnd)) continue;

            foreach (var cook in CooksFor(node, index))
            {
                if (!HandsFree(cook, step, node.Dish)) continue;
                step.Cook = cook + 1;
                Mark(step, cook, node.Dish, burnerEnd, 1);
                Place(index + 1, Math.Min(first, step.Start), prepDeadline);
                Mark(step, cook, 0, burnerEnd, -1);
                if (_tries > _limit || _bestLength <= _shortest) return;
            }
        }
    }

    // Người được giao bước này. Ưu tiên người đang làm món đó cho đỡ rối
    private IEnumerable<int> CooksFor(Node node, int index)
    {
        var same = node.Next is null ? 0 : node.Next.Step.Cook - 1;
        yield return same;
        var cannotLeave = node.Next is not null && node.Step.Wait == 0 && node.Step.Hold == 0;   // đang đứng chảo thì làm luôn bước sau
        if (index == 0 || cannotLeave) yield break;
        for (var cook = 0; cook < _cooks; cook++) if (cook != same) yield return cook;
    }

    private bool HandsFree(int cook, PlanStep step, int dish)
    {
        for (var m = step.Start - _rest; m < step.HandsEnd + _rest; m++)
        {
            if (m + _offset < 0) continue;
            var busy = _hands[cook, m + _offset];
            if (busy != 0 && (busy != dish || m >= step.Start && m < step.HandsEnd)) return false;
        }
        return true;
    }

    private bool BurnerFree(int start, int end)
    {
        for (var m = start; m < end; m++) if (_burnerLoad[m + _offset] >= _burners) return false;
        return true;
    }

    private void Mark(PlanStep step, int cook, int dish, int burnerEnd, int change)
    {
        for (var m = step.Start; m < step.HandsEnd; m++) _hands[cook, m + _offset] = dish;
        if (step.UsesBurner) for (var m = step.Start; m < burnerEnd; m++) _burnerLoad[m + _offset] += change;
    }

    // Nối các bước của một món: bước nào phải đợi bước nào
    private static List<Node> Link(List<PlanStep> steps, int dish)
    {
        var nodes = new List<Node>();
        for (var i = 0; i < steps.Count; i++)
        {
            var k = i;
            while (k > 0 && steps[k].CanOverlapPrevious && steps[k - 1].StepOrder == steps[k].StepOrder - 1) k--;   // bước ở giữa đã bỏ thì không làm chồng nữa
            var before = nodes.Take(k).ToList();
            var node = new Node
            {
                Step = CookingScheduler.Copy(steps[i]), Dish = dish, IsPrep = steps.Take(i + 1).All(s => !s.UsesBurner),
                Before = before.Select(b => b.Before + b.Step.Active + b.Step.Wait).DefaultIfEmpty(0).Max()
            };
            foreach (var b in before) b.Followers.Add(node);
            if (i > 0) nodes[i - 1].Next = node;
            nodes.Add(node);
        }
        return nodes;
    }

    // Các món được xong sớm hơn giờ ăn, nhưng không quá giờ để được của món
    private IEnumerable<int[]> EarlyChoices(int[] order, int index)
    {
        if (index == order.Length) { yield return []; yield break; }
        foreach (var rest in EarlyChoices(order, index + 1))
        foreach (var minute in EarlyFinish.Where(m => m <= _dishes[order[index]][^1].Step.Hold))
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
