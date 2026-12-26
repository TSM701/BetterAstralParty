using BetterAstralParty;

// Name plates at rest (2026-12-25): a plate rests only once nothing in it changed for a moment, is given back in the frame of a change, and the plates of a crowd that
// came to rest together are walked in turn, each often enough.
static class PlateRestPlanCheck
{
    internal static void Run()
    {
        void Check(bool value, string name) { if (!value) throw new Exception("Plate rest regression: " + name); }
        var plan = new PlateRestPlan<string>();
        List<PlateRestPlan<string>.Plate> leave = new(), walk = new();
        var now = 10f;
        void Frame(int plates, float seconds, int changed = -1, bool on = true, bool everyWalk = false)
        {
            now += seconds;
            for (var i = 0; i < plates; i++) plan.Shown((IntPtr)(i + 1), "plate" + i, i == changed, now);
            plan.End(on, everyWalk, now, seconds, leave, walk);
        }

        Frame(14, 0.003f);
        Check(walk.Count == 0, "a plate just shown does not rest");
        for (var i = 0; i < 60; i++) Frame(14, 0.003f);
        Check(walk.Count == 0, "nor before it was unchanged long enough");
        var walked = new List<string>();
        for (var i = 0; i < 40; i++) { Frame(14, 0.003f); Check(walk.Count <= 1 && leave.Count == 0, "one plate a frame at a high frame rate"); walked.AddRange(walk.Select(plate => plate.Ui)); }
        Check(walked.Take(14).Distinct().Count() == 14, "every plate comes to rest in turn");

        // The longest a resting plate goes unwalked, at a high, a common and a low frame rate.
        foreach (var seconds in new[] { 0.003f, 1f / 60, 1f / 30 })
        {
            var last = Enumerable.Range(0, 14).ToDictionary(i => "plate" + i, _ => now);
            for (var i = 0; i < 200; i++)
            {
                Frame(14, seconds);
                foreach (var plate in walk) { Check(now - last[plate.Ui] < PlateRestPlan<string>.WalkSeconds + 2 * seconds, "walked in time at " + seconds); last[plate.Ui] = now; }
            }
            Check(last.Values.All(at => now - at < PlateRestPlan<string>.WalkSeconds + 2 * seconds), "none is forgotten at " + seconds);
        }

        Frame(14, 0.003f, everyWalk: true);
        Check(walk.Count == 14, "a rebuilt font walks them all");
        Frame(14, 0.003f, changed: 3);
        Check(leave.Count == 1 && leave[0].Ui == "plate3" && walk.All(plate => plate.Ui != "plate3"), "a plate that changes is the game's in the same frame");
        Frame(13, 0.003f);
        Check(leave.Count == 1 && leave[0].Ui == "plate13", "so is one that is not shown");
        Frame(13, 0.003f, on: false);
        Check(leave.Count == 12 && walk.Count == 0, "and all of them when off");
        Frame(13, 0.003f);
        Check(leave.Count == 0 && walk.Count == 1, "they rest again afterwards, one by one");
    }
}
