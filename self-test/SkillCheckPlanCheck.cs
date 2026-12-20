using BetterAstralParty;

// Skill Check Before Moving (issue #27, 2026-12-16): a turn is asked about once, and neither a double-click nor a held key
// turns the asking press into the one that moves.
static class SkillCheckPlanCheck
{
    internal static void Run()
    {
        void Check(bool value, string name) { if (!value) throw new Exception("Skill check regression: " + name); }
        (IntPtr, int) Turn(int round) => ((IntPtr)1, round);
        var plan = new SkillCheckPlan();
        Check(!plan.Step(0, Turn(1), false, false) && !plan.Asked && !plan.Free, "이동 is held before any press");
        Check(plan.Step(1, Turn(1), true, true) && plan.Asked && !plan.Free, "the first press asks");
        Check(!plan.Step(1.2f, Turn(1), true, true) && !plan.Free, "a double-click's second press is not the one that moves");
        plan.Step(1.5f, Turn(1), false, true);
        Check(!plan.Free, "a press or a key still held keeps it");
        plan.Step(1.6f, Turn(1), false, false);
        Check(plan.Free && plan.Asked, "then the next press is the game's");
        Check(!plan.Step(9, Turn(1), true, true) && plan.Free, "the same turn is not asked about again");
        Check(!plan.Step(10, Turn(2), false, false) && !plan.Asked && !plan.Free, "the next turn is");
        plan.Forget();
        Check(plan.Step(10.5f, Turn(2), true, false), "a turn given back after its roll asks afresh");
        plan.Forget();
        Check(plan.Step(11, Turn(2), true, true) && !plan.Step(20, ((IntPtr)2, 2), false, false) && !plan.Asked, "and so is another match's");
    }
}
