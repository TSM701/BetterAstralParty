using BetterAstralParty;

// Auto Thanks' Delay Range (2026-12-13): presses take the grip on their side, stacked grips come apart by the way the pointer
// moves, a grip never passes the other or the bar and snaps to its default, and the help box's plane lands where it aimed.
static class ThanksRangeCheck
{
    internal static void Run()
    {
        void Check(bool value, string name) { if (!value) throw new Exception("Delay Range regression: " + name); }
        const int top = ThanksRangePlan.Steps;

        Check(ThanksRangePlan.Grip(5f, 8, 30, 1f) == 0 && ThanksRangePlan.Grip(25f, 8, 30, 1f) == 1 && ThanksRangePlan.Grip(19f, 8, 30, 1f) == null, "the grip on the press's side");
        foreach (var at in new[] { 0, top })
        {
            Check(ThanksRangePlan.Grip(at, at, at, 1f) == null, "stacked grips wait for the pointer: " + at);
            var (lo, hi) = ThanksRangePlan.Move(ThanksRangePlan.Follow(-3f), at - 5f, at, at, 0f);
            var (lo2, hi2) = ThanksRangePlan.Move(ThanksRangePlan.Follow(3f), at + 5f, at, at, 0f);
            Check(at == 0 ? (lo, hi) == (0, 0) && (lo2, hi2) == (0, 5) : (lo, hi) == (top - 5, top) && (lo2, hi2) == (top, top), "stacked grips come apart at " + at);
        }
        Check(ThanksRangePlan.Grip(20f, 10, 10, 1f) == 1 && ThanksRangePlan.Grip(2f, 10, 10, 1f) == 0, "a press beside stacked grips takes that side's");

        Check(ThanksRangePlan.Start(0, 8.4f, 8, 30, 1f) == 8f && ThanksRangePlan.Start(0, 3f, 8, 30, 1f) == 3f && ThanksRangePlan.Start(null, 9f, 9, 9, 1f) == 9f,
            "a press on a grip drags it from where it is, a press elsewhere jumps it");
        Check(ThanksRangePlan.Move(0, 40f, 8, 30, 0f) == (30, 30) && ThanksRangePlan.Move(1, 2f, 8, 30, 0f) == (8, 8), "no grip passes the other");
        Check(ThanksRangePlan.Move(0, -4f, 8, 30, 0f) == (0, 30) && ThanksRangePlan.Move(1, 99f, 8, 30, 0f) == (8, top), "the bar's ends hold");
        Check(ThanksRangePlan.Move(0, 9.2f, 5, 30, 1.5f) == (ThanksRangePlan.DefaultLo, 30) && ThanksRangePlan.Move(1, 28.7f, 8, 40, 1.5f) == (8, ThanksRangePlan.DefaultHi)
            && ThanksRangePlan.Move(1, 28.4f, 8, 40, 1.5f) == (8, 28), "a grip snaps to its default within the snap only");
        Check(ThanksRangePlan.Nudge(5f, 8, 30, 1f, true) == (7, 30) && ThanksRangePlan.Nudge(25f, 8, 30, 1f, false) == (8, 31)
            && ThanksRangePlan.Nudge(10f, 10, 10, 1f, true) == (9, 10) && ThanksRangePlan.Nudge(10f, 10, 10, 1f, false) == (10, 11)
            && ThanksRangePlan.Nudge(0f, 0, 30, 1f, true) == (0, 30) && ThanksRangePlan.Nudge(47f, 8, top, 1f, false) == (8, top), "arrow keys step the grip on the pointer's side");

        // The plane: from the start, one arc up and down, landing on its aim; the nose follows the path within 40 degrees.
        foreach (var (from, to) in new[] { (125f, 200f), (125f, 125f), (125f, 330f) })
        {
            var first = ThanksRangePlan.Fly(0f, from, to);
            Check(first.X == from && Math.Abs(first.Lift) < 0.01f && first.Alpha == 1f, "the plane leaves the 0 s line");
            Check(ThanksRangePlan.Fly(ThanksRangePlan.Travel / 3f, from, to).Lift < -5f, "the plane flies above the lane");
            for (var u = 0f; u < ThanksRangePlan.Cycle; u += 0.01f)
            {
                var plane = ThanksRangePlan.Fly(u, from, to);
                Check(plane.X >= from - 0.01f && plane.X <= to + 0.01f && Math.Abs(plane.Rotation) <= 40f && plane.Lift <= 0.01f && plane.Lift >= -ThanksRangePlan.Arc - 0.01f,
                    $"the plane stays between its start and its aim ({from}->{to}, {u:0.00})");
            }
            var landed = ThanksRangePlan.Fly(ThanksRangePlan.Travel + 0.3f, from, to);
            Check(landed.X == to && landed.Lift == 0f && landed.Rotation == 0f && Math.Abs(landed.Scale - 1f) < 1e-4f, "the plane rests on its aim");
            Check(ThanksRangePlan.Fly(ThanksRangePlan.Cycle - 0.001f, from, to).Alpha < 0.02f, "the plane is gone before the next flight");
        }
        Check(ThanksRangePlan.Fly(0.05f, 125f, 300f).Rotation < 0f && ThanksRangePlan.Fly(ThanksRangePlan.Travel - 0.05f, 125f, 300f).Rotation > 0f, "the nose climbs, then dives");
        Check(ThanksRangePlan.Mark(0f) == (false, 1f) && ThanksRangePlan.Mark(ThanksRangePlan.MarkFade) == (false, 0f) && ThanksRangePlan.Mark(ThanksRangePlan.Travel) == (true, 1f),
            "the last mark fades as the next flight starts and the new one shows on landing");
        Check(ThanksRangePlan.At(0f, 125f, 330f) == 125f && ThanksRangePlan.At(5f, 125f, 330f) == 330f, "the time line runs 0 to 5 s");
    }
}
