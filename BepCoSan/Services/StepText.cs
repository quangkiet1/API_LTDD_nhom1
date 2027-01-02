using System.Text.RegularExpressions;
using BepCoSan.Dtos;
using BepCoSan.Models;

namespace BepCoSan.Services;

// Viết câu hướng dẫn theo nguyên liệu đang dùng thật. Chỉ đọc công thức gốc, không sửa
public static partial class StepText
{
    [GeneratedRegex(@"\{([^}]+)\}")]
    private static partial Regex Placeholder();

    // Nhận: các việc nhỏ của bước, hàm đổi mã nguyên liệu ra tên đang dùng (null = đã bỏ).
    // Trả: các việc còn phải làm, đã điền tên. Việc nào hết nguyên liệu thì không có trong kết quả.
    public static List<StepActionDto> Write(IEnumerable<RecipeStepAction> actions, Func<string, string?> nameOf) =>
        Visible(actions, nameOf).Select((a, i) => new StepActionDto(i + 1, Fill(a.Content, nameOf), a.DoneSign is null ? null : Fill(a.DoneSign, nameOf))).ToList();

    // Ghép dấu hiệu xong của các việc nhỏ thành một câu
    public static string? JoinSigns(List<StepActionDto> actions)
    {
        var signs = actions.Where(a => a.DoneSign is not null).Select(a => a.DoneSign!).ToList();
        return signs.Count == 0 ? null : string.Join(". ", signs) + ".";
    }

    // Trả mã các nguyên liệu còn được nhắc tới trong bước
    public static IEnumerable<string> Used(IEnumerable<RecipeStepAction> actions, Func<string, string?> nameOf) =>
        Visible(actions, nameOf).SelectMany(a => Groups(a.Content)).SelectMany(g => g).Where(id => nameOf(id) is not null);

    // Trả các bước còn phải làm. Bước không chia việc nhỏ (món khách tự viết) thì luôn giữ, vì app không hiểu câu chữ
    public static List<RecipeStep> KeepNeeded(IReadOnlyList<RecipeStep> steps, Func<string, string?> nameOf)
    {
        var kept = new List<RecipeStep>();
        foreach (var step in steps)
        {
            var mustTurnOff = step.HeatLevel == 0 && kept.LastOrDefault()?.HeatLevel > 0;   // còn nồi trên bếp thì không được mất bước tắt bếp
            if (step.Actions.Count == 0 || mustTurnOff || Visible(step.Actions, nameOf).Any()) kept.Add(step);
        }
        return kept.Count == 0 ? [.. steps] : kept;
    }

    private static IEnumerable<RecipeStepAction> Visible(IEnumerable<RecipeStepAction> actions, Func<string, string?> nameOf) =>
        actions.OrderBy(a => a.SortOrder).Where(a => (a.NeedsIngredientId is null || nameOf(a.NeedsIngredientId) is not null)
            && Groups(a.Content).All(g => g.Any(id => nameOf(id) is not null)));

    private static IEnumerable<string[]> Groups(string text) => Placeholder().Matches(text)
        .Select(m => m.Groups[1].Value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));

    // "Cho {thom, ca_chua} vào nồi" thành "Cho thơm và cà chua vào nồi"
    private static string Fill(string text, Func<string, string?> nameOf)
    {
        var result = Placeholder().Replace(text, m =>
        {
            var names = Groups(m.Value).Single().Select(nameOf).Where(n => n is not null).Select(n => char.ToLower(n![0]) + n[1..]).Distinct().ToList();
            return names.Count < 2 ? names.SingleOrDefault() ?? "" : string.Join(", ", names.SkipLast(1)) + " và " + names[^1];
        });
        return char.ToUpper(result[0]) + result[1..];
    }
}
