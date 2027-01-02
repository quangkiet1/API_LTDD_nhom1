using System.Globalization;
using BepCoSan.Data;
using BepCoSan.Dtos;
using BepCoSan.Models;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Services;

// Đổi qua lại giữa g, ml và muỗng, vá, chén, tép
public static class KitchenMeasure
{
    private const decimal GoodError = 0.10m;   // lệch tới 10% vẫn coi là đúng
    private const decimal MaxError = 0.25m;    // lệch quá 25% thì thà ghi g, ml

    // Đọc bảng quy đổi của các nguyên liệu
    public static async Task<ILookup<string, IngredientMeasure>> LoadAsync(AppDbContext db, IEnumerable<string> ingredientIds, CancellationToken cancellationToken = default)
    {
        var ids = ingredientIds.Distinct().ToList();
        return (await db.IngredientMeasures.AsNoTracking().Include(m => m.Measure).Where(m => ids.Contains(m.IngredientId))
            .ToListAsync(cancellationToken)).ToLookup(m => m.IngredientId, StringComparer.OrdinalIgnoreCase);
    }

    // Từ muỗng, vá sang đơn vị gốc. Ví dụ 2 muỗng canh đường = 24 g
    public static decimal ToBase(decimal quantity, IngredientMeasure measure) =>
        Math.Round(quantity * measure.BaseQuantity, 2, MidpointRounding.AwayFromZero);

    // Từ đơn vị gốc sang cách nói dễ hiểu. Ví dụ 20 ml = 1 muỗng canh và 1 muỗng cà phê.
    // Nhận: lượng, đơn vị gốc, bảng quy đổi, đơn vị người nhập đã chọn (nếu có).
    public static EasyAmountDto Describe(decimal quantity, string unit, IEnumerable<IngredientMeasure> measures, string? preferred = null)
    {
        var list = measures.OrderByDescending(m => m.BaseQuantity).ToList();
        var options = new List<List<(IngredientMeasure M, decimal N)>>();
        foreach (var m in list)
        {
            options.Add([(m, Nearest(quantity, m))]);
            var whole = Math.Floor(quantity / m.BaseQuantity);
            if (whole < 1) continue;
            foreach (var small in list.Where(s => s.BaseQuantity < m.BaseQuantity))   // đơn vị lớn + phần lẻ bằng đơn vị nhỏ
                options.Add([(m, whole), (small, Nearest(quantity - whole * m.BaseQuantity, small))]);
        }

        decimal Error(List<(IngredientMeasure M, decimal N)> o) => Math.Abs(o.Sum(p => p.N * p.M.BaseQuantity) - quantity) / quantity;
        // Cách dễ đong nhất: ít muỗng, ít số lẻ, ít loại muỗng, ít lệch
        decimal Cost(List<(IngredientMeasure M, decimal N)> o) =>
            o.Sum(p => p.N + (p.N % 1 == 0 ? 0 : 2)) + o.Count - 1 + Error(o) * 40;

        var usable = options.Where(o => o.All(p => p.N > 0 && p.N <= p.M.Measure.MaxCount)).ToList();
        var best = usable.FirstOrDefault(o => o.Count == 1 && preferred is not null && Error(o) <= 0.05m &&
                string.Equals(o[0].M.MeasureId, preferred, StringComparison.OrdinalIgnoreCase))
            ?? usable.Where(o => Error(o) <= GoodError).MinBy(Cost)
            ?? usable.Where(o => Error(o) <= MaxError).MinBy(Error);
        if (best is null) return new($"{Number(quantity)} {unit}", false, []);

        var approximate = Error(best) > 0.05m;
        var text = string.Join(" và ", best.Select(p => $"{Number(p.N)} {p.M.Measure.Name.ToLowerInvariant()}"));
        return new(approximate ? "khoảng " + text : text, approximate,
            best.Select(p => new EasyPartDto(p.M.MeasureId, p.M.Measure.Name, p.N, p.M.Measure.ImageAsset)).ToList());
    }

    private static decimal Nearest(decimal quantity, IngredientMeasure m) =>
        Math.Round(quantity / m.BaseQuantity / m.Measure.Step, 0, MidpointRounding.AwayFromZero) * m.Measure.Step;

    // 0.5 thành ½, 2.5 thành 2½
    private static string Number(decimal n)
    {
        var whole = Math.Floor(n);
        var part = (n - whole) switch { 0.25m => "¼", 0.5m => "½", 0.75m => "¾", _ => null };
        if (part is null) return n.ToString("0.##", CultureInfo.GetCultureInfo("vi-VN"));
        return whole == 0 ? part : $"{whole:0}{part}";
    }
}
