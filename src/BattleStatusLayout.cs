namespace BetterAstralParty;

internal static class BattleStatusLayout
{
    // 0: below the hand's window in the card step (3), so that a card pointed at or dragged lies over the row (user-settled 2026-12-23).
    // 1: over the window's parts from the dice on, but for the played cards (BattleStatusUi.Row.UpdateInputOrder).
    internal static int RowInputOrder(int step) => step is >= 4 and <= 6 ? 1 : 0;

    // Short delay in game time after DEFENSE appears, shared by local and spectator views.
    internal static bool CounterReady(bool visible, float now, ref float visibleSince)
    {
        if (!visible) { visibleSince = -1; return false; }
        if (visibleSince < 0) visibleSince = now;
        return now - visibleSince >= 0.75f;
    }

    // One counter sound at a time (user-requested 2026-11-15): icons that pop together, such as both fight actors holding
    // a counter, all play their motion, and a pop within this gap of the last sounded one plays it silently.
    internal const float CounterSoundGap = 1.5f;
    internal static bool CounterSoundFree(float now, float lastSound) => now - lastSound >= CounterSoundGap;

    // Every effect is in sight (user-settled 2026-12-23, draft 다-4): places in lines that grow downwards, the hand count on the
    // first two. More than three lines would reach the hand, so then more places a line and the whole row smaller.
    internal const int Places = 5, MorePlaces = 7, MostLines = 3, HandPlaces = 2;
    internal const float CardWidth = 80, IconStep = 48, Height = 52, Smaller = .75f;
    // Square buff art needs clearance from the capsule's curved ends, not just its rectangular bounds.
    // The largest row as it stands on the screen, inside its outline: the size of the ground's picture (CheckerGround).
    internal const int GroundWidth = 280, GroundHeight = 148;
    internal const float EdgePadding = 20, IconSize = 44, IconInset = (IconStep - IconSize) / 2;
    // The hand-count cell is optional (Combat Status > Hand Count).
    internal static (int Places, int Lines, float Width, float Height, float Scale) Grid(int count, bool hand)
    {
        var used = count + (hand ? HandPlaces : 0);
        int LinesOf(int places) => Math.Max(1, (used + places - 1) / places);
        var more = LinesOf(Places) > MostLines;
        var places = more ? MorePlaces : Places;
        var lines = LinesOf(places);
        var first = Math.Min(used, places) * IconStep - (hand ? HandPlaces * IconStep - CardWidth : 0);
        var others = Math.Clamp(used - places, 0, places) * IconStep;
        return (places, lines, 2 * EdgePadding + Math.Max(first, others), Height + (lines - 1) * IconStep, more ? Smaller : 1);
    }
    // The left top of an effect's place; the attacker's row is mirrored.
    internal static (float X, float Y) Cell(int index, int places, float width, bool attacker, bool hand)
    {
        var place = index + (hand ? HandPlaces : 0);
        var x = EdgePadding + place % places * IconStep - (hand && place < places ? HandPlaces * IconStep - CardWidth : 0);
        return (attacker ? width - x - IconStep : x, place / places * IconStep);
    }
    // The tooltip stands beside the HP plate and above the row, on the row's outer side, so it covers neither (2026-12-24, as in the chosen drafts).
    // The corner nearest the HP plate, in the fight window's units: the left one on the defender's side, the right one on the attacker's.
    internal const float TipWidth = 390;
    internal static (float X, float Y) TipCorner(float rowX, float rowY, float rowWidth, bool attacker) =>
        (attacker ? rowX + rowWidth - 145 : rowX + 145, rowY - 10);
    // On the screen, which it never leaves.
    internal static (float X, float Y, float Scale) Tip(float cornerX, float cornerY, float height, float rootWidth, float rootHeight, bool attacker)
    {
        var scale = Math.Min(1f, Math.Min((rootWidth - 24) / TipWidth, (rootHeight - 24) / height));
        var x = attacker ? cornerX - TipWidth * scale : cornerX;
        return (Math.Clamp(x, 12, Math.Max(12, rootWidth - TipWidth * scale - 12)),
            Math.Clamp(cornerY - height * scale, 12, Math.Max(12, rootHeight - height * scale - 12)), scale);
    }
    // UI Scale enlarges the defender's row only up to the cost capsule and the Ready button (337 from the right), which lie over it.
    internal const float RightEdge = 345;
    internal static float RowScale(float desired, float hpX, float width, float areaWidth, bool attacker) =>
        attacker || desired <= 1 ? desired : Math.Clamp((areaWidth - RightEdge - hpX) / width, 1, desired);
    // The row pops out of its corner beside the HP plate and shrinks back into it (user-chosen 2026-12-24, draft 3 of
    // artifacts/cc/buff-motion-drafts).
    internal const float ComeTime = .28f, LeaveTime = .16f;
    internal static (float Scale, float Alpha) Motion(float time, bool leaving)
    {
        var t = Math.Clamp(time / (leaving ? LeaveTime : ComeTime), 0, 1);
        if (leaving) return (1 - .22f * t * t, 1 - t * t);
        var left = t - 1;
        return (1 + .45f * left * left * (3.4f * left + 2.4f), Math.Clamp(time / .09f, 0, 1));
    }
    // Centre lies just inside the header's top-right corner (the attacker's mirrored top-left); most of the icon overlaps it.
    internal static (float X, float Y) CounterAnchor(float x, float y, float width, float size, bool attacker = false) =>
        (attacker ? x - size * 0.35f : x + width - size * 0.65f, y - size * 0.35f);
    // Keep the attacker unchanged; align the defender to the native heart, not the padded HP background.
    internal static float HpEdgeX(bool attacker, float textX, float textWidth, float heartX) =>
        attacker ? textWidth : heartX - textX;
    internal static (float X, float Y, float Scale)? BelowHp(float hpX, float hpBottom, float width, float height, float desiredScale,
        float areaWidth, float areaHeight, bool attacker)
    {
        if (!float.IsFinite(hpX + hpBottom + width + height + desiredScale + areaWidth + areaHeight)
            || width <= 0 || height <= 0 || desiredScale <= 0 || hpBottom < 0) return null;
        var space = attacker ? hpX - 8 : areaWidth - hpX - 8;
        var scale = Math.Min(desiredScale, Math.Min(space / width, (areaHeight - hpBottom - 16) / height));
        if (hpX < 8 || hpX > areaWidth - 8 || scale <= 0) return null;
        return (attacker ? hpX - width * scale : hpX, hpBottom + 8, scale);
    }
    // Camera viewport is bottom-up; FairyGUI root is top-down. Reject offscreen/behind-camera anchors.
    internal static (float X, float Y)? Project(float x, float y, float depth,
        float rectX, float rectY, float rectWidth, float rectHeight, float rootWidth, float rootHeight)
    {
        if (!float.IsFinite(x + y + depth + rectX + rectY + rectWidth + rectHeight + rootWidth + rootHeight)
            || depth <= 0 || x < 0 || x > 1 || y < 0 || y > 1
            || rectWidth <= 0 || rectHeight <= 0 || rootWidth <= 0 || rootHeight <= 0) return null;
        return ((rectX + x * rectWidth) * rootWidth, (1 - rectY - y * rectHeight) * rootHeight);
    }
    internal static bool Allowed(bool enabled, int map, int step) =>
        // Prepare from encounter through results; actual visibility follows each world-space HP label.
        enabled && VisibleCombatAdvisor.IsPve(map) && step is >= 1 and <= 6;
    internal static string Counters(int progress, int rounds, bool property) =>
        ModText.Text((progress > 0 ? (property ? $"현재 수치 {progress}" : $"중첩·진행 {progress}") : "")
        + (rounds > 0 ? (progress > 0 ? " · " : "") + $"남은 턴 {rounds}" : ""));
}

// When a Battle Status row comes and goes (user-settled 2026-12-24).
internal sealed class RowShow
{
    private float _since;
    private bool _pops;
    internal bool Shown { get; private set; }
    internal bool Leaving { get; private set; }
    // What this step began, for the log.
    internal string? Began { get; private set; }

    // placed: it has a place in sight; struck: the fight's attack has begun, and what plays then the row must not cover, even when the
    // place is gone meanwhile. The row's scale and alpha, or null while it is away.
    internal (float Scale, float Alpha)? Step(bool placed, bool struck, float now)
    {
        Began = null;
        if (struck && Shown && !Leaving) (Leaving, _since, Began) = (true, now, "leaves");
        if (struck ? !Shown || now - _since >= BattleStatusLayout.LeaveTime : !placed)
        {
            Shown = Leaving = false;
            _pops = true;
            return null;
        }
        // A row made while its place is in sight already, after the settings or another window, stands there at once.
        if (!struck && (!Shown || Leaving))
            (Shown, Leaving, _since, Began) = (true, false, _pops ? now : now - BattleStatusLayout.ComeTime, _pops ? "pops" : "stands");
        return BattleStatusLayout.Motion(now - _since, Leaving);
    }
}
