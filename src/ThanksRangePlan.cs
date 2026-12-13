namespace BetterAstralParty;

// Auto Thanks' Delay Range (user-chosen 2026-12-13, drafts in artifacts/cc/thanks-range-drafts): two grips on one bar in
// 0.1 s steps from 0 to 4.8 s, and the help box's time line where a paper plane flies from the 0 s line to a random
// point inside it. Pure, so the self-test runs it; ModUi draws it and AutoThanksUi.Range guards the saved values.
internal static class ThanksRangePlan
{
    // 4.8 s in tenths (AutoThanksUi.MaxWait); the defaults are 0.8 and 3.0 s.
    internal const int Steps = 48, DefaultLo = 8, DefaultHi = 30;

    // The grip a press takes: the one on the press's side of the middle. Two grips on one point (or a press exactly halfway)
    // wait for the pointer to move and take the one on its side (Follow), so grips stacked at 0 or 4.8 still come apart.
    internal static int? Grip(float at, int lo, int hi, float near)
    {
        if (lo == hi) return Math.Abs(at - lo) <= near ? null : at < lo ? 0 : 1;
        var middle = (lo + hi) / 2f;
        return at < middle ? 0 : at > middle ? 1 : null;
    }

    internal static int Follow(float move) => move < 0 ? 0 : 1;

    // A press near its grip drags it from where it is; one further away first jumps it to the press, like the game's bar.
    internal static float Start(int? grip, float at, int lo, int hi, float near)
    {
        var value = grip == 1 ? hi : lo;
        return grip == null || Math.Abs(at - value) <= near ? value : at;
    }

    // The grip at `value` steps: the nearest step, or its default within `snap` steps; never past the other grip or the bar.
    internal static (int Lo, int Hi) Move(int grip, float value, int lo, int hi, float snap)
    {
        var fallback = grip == 0 ? DefaultLo : DefaultHi;
        var step = Math.Abs(value - fallback) <= snap ? fallback : (int)MathF.Round(value);
        return grip == 0 ? (Math.Clamp(step, 0, hi), hi) : (lo, Math.Clamp(step, lo, Steps));
    }

    // An arrow key moves the grip on the pointer's side one step; with both on one point, left moves the lower one.
    internal static (int Lo, int Hi) Nudge(float at, int lo, int hi, float near, bool left)
    {
        var grip = Grip(at, lo, hi, near) ?? (left ? 0 : 1);
        return Move(grip, (grip == 0 ? lo : hi) + (left ? -1 : 1), lo, hi, 0f);
    }

    // The plane's flight, as the chosen draft (r5-파.gif): 0.75 s gliding one arc from the 0 s line to its landing,
    // its nose along the path (FairyGUI rotation, clockwise, at most 40 degrees), then 0.55 s resting with a small pop on
    // landing and 0.2 s fading. Lift is up from the lane (negative y).
    internal const float Travel = 0.75f, Hold = 0.55f, Fade = 0.2f, Cycle = Travel + Hold + Fade, Arc = 22f, MarkFade = 0.2f;
    internal readonly record struct Plane(float X, float Lift, float Rotation, float Scale, float Alpha);
    internal static Plane Fly(float u, float from, float to)
    {
        if (u < Travel)
        {
            var k = 1 - (1 - u / Travel) * (1 - u / Travel); // Ease out.
            var climb = MathF.Atan2(Arc * MathF.PI * MathF.Cos(MathF.PI * k), Math.Max(1f, to - from)) * 180f / MathF.PI;
            return new(from + (to - from) * k, -Arc * MathF.Sin(MathF.PI * k), -Math.Clamp(climb, -40f, 40f), 1f, 1f);
        }
        var v = u - Travel;
        return new(to, 0f, 0f, 1f + 0.18f * MathF.Sin(MathF.PI * Math.Min(1f, v / 0.18f)), v < Hold ? 1f : Math.Max(0f, 1f - (v - Hold) / Fade));
    }

    // Where the last send fell: the new mark once the plane lands, the previous one fading as the next flight starts.
    internal static (bool Current, float Alpha) Mark(float u) => u >= Travel ? (true, 1f) : (false, Math.Max(0f, 1f - u / MarkFade));

    // Seconds to the help box's time line: 0 at `start`, 5 s (the recommendation's life) at `end`.
    internal static float At(float seconds, float start, float end) => start + seconds / 5f * (end - start);
}
