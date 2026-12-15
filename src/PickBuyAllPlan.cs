namespace BetterAstralParty;

// Pick & Buy All's remembered presets (issue #26, user-decided 2026-12-15: "보이는 그대로"). When 구매 is pressed and whenever
// the basket card closes, however it closes (취소, the close disc, a press outside, a window on top, leaving the shop), each
// preset with goods that day is remembered as it shows: on while every one of its goods is ticked. A preset with nothing
// to tick that day (no 50 % sale, free goods already claimed, badges sold out) keeps what it had. The presets overlap (전부
// holds everything, a badge can be free), so one that turns yellow only through another's goods is not added: a preset
// becomes remembered only when it was pressed on this card, and one already remembered stays while it shows on (user-approved
// 2026-12-15, after "무료" alone on a free-only shelf would have saved 전부 and ticked every paid goods the next day). The
// next card opens with the remembered presets' goods ticked; only 구매 spends Star Coins. Pure, so self-test covers it.
internal static class PickBuyAllPlan
{
    internal const int Free = 1, Badges = 2, Half = 3, All = 4;

    // The setting's text: the remembered tiers, ascending and comma-separated ("1,2"); anything else is left out.
    internal static int[] Read(string? value) => (value ?? "").Split(',')
        .Select(part => int.TryParse(part.Trim(), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var tier) ? tier : 0)
        .Where(tier => tier is >= Free and <= All).Distinct().OrderBy(tier => tier).ToArray();
    internal static string Write(IEnumerable<int> tiers) => string.Join(",", tiers.Where(tier => tier is >= Free and <= All).Distinct().OrderBy(tier => tier));

    // usable: the presets with goods that day; shown: those of them showing on; pressed: those pressed on this card.
    internal static int[] Remember(IEnumerable<int> remembered, IEnumerable<int> usable, IEnumerable<int> shown, IEnumerable<int> pressed)
    {
        var today = usable.ToHashSet(); var kept = remembered.ToHashSet(); var chosen = pressed.ToHashSet();
        return kept.Where(tier => !today.Contains(tier))
            .Concat(shown.Where(tier => today.Contains(tier) && (kept.Contains(tier) || chosen.Contains(tier))))
            .Distinct().OrderBy(tier => tier).ToArray();
    }

    // The basket card's rows stay full height and shrink only when the card, with the mascot rising above it, would not fit
    // the panel (user-decided 2026-12-15, 가안): other is the card's height without rows, rise the mascot above its top.
    internal static float RowHeight(int count, float panel, float full, float other, float rise, float margin) =>
        count <= 0 ? full : Math.Max(1f, Math.Min(full, (float)Math.Floor((panel - 2 * margin - rise - other) / count)));

    // Centred in the panel, never so high that the mascot leaves it.
    internal static float CardTop(float height, float panel, float rise, float margin) => Math.Max(margin + rise, (panel - height) / 2);

    // A row's N% OFF, as the shelf shows it: a free goods with a price before is 100 % off.
    internal static int Off(int price, int original) =>
        original > 0 && original > price ? (int)Math.Round((original - price) * 100.0 / original) : 0;
}
