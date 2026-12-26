using BetterAstralParty;

// Background Frame Limit (2026-12-25): the player's own V-Sync and frame rate come back whatever the game wrote while it was held.
static class BackgroundFrameLimitCheck
{
    internal static void Run()
    {
        void Check(bool value, string name) { if (!value) throw new Exception("Background Frame Limit regression: " + name); }
        // The frames away: what the game wrote before each (null for nothing), then the two values that come back.
        (int VSync, int Target) Away(int vSync, int target, params (int? VSync, int? Target)[] writes)
        {
            (int VSync, int Target)? kept = null;
            foreach (var write in writes.Prepend((null, null)))
            {
                vSync = write.VSync ?? vSync; target = write.Target ?? target;
                kept = BackgroundFrameLimitPlan.Keep(kept, vSync, target);
                vSync = 0; target = BackgroundFrameLimitPlan.Held(kept.Value.Target);
                Check(target is > 0 and <= 30, "held at 30 or less");
            }
            return kept!.Value;
        }

        Check(BackgroundFrameLimitPlan.Held(320) == 30 && BackgroundFrameLimitPlan.Held(30) == 30 && BackgroundFrameLimitPlan.Held(-1) == 30 && BackgroundFrameLimitPlan.Held(0) == 30, "30 for a higher or no limit");
        Check(BackgroundFrameLimitPlan.Held(20) == 20, "a lower limit stays");
        Check(Away(0, 320, (null, null), (null, null)) == (0, 320), "a custom frame rate comes back");
        Check(Away(1, 60, (null, null)) == (1, 60), "V-Sync comes back");
        Check(Away(0, -1, (null, null)) == (0, -1) && Away(0, 20, (null, null)) == (0, 20), "no limit and a lower one come back");
        // A screen change writes both, the game's list the frame rate alone and its V-Sync switch V-Sync alone.
        Check(Away(0, 320, (1, 60), (null, null)) == (1, 60), "both written by the game");
        Check(Away(1, 320, (null, 120), (null, null)) == (1, 120) && Away(0, 320, (1, null), (null, null)) == (1, 320), "one written by the game");
        Check(Away(0, 320, (null, 20), (null, 90)) == (0, 90), "the last of several");
        // Coming back looks once more: a rate chosen by the click that brought the game back stays.
        Check(BackgroundFrameLimitPlan.Keep((1, 320), 0, 30) == (1, 320) && BackgroundFrameLimitPlan.Keep((0, 320), 0, 120) == (0, 120) && BackgroundFrameLimitPlan.Keep((0, 320), 1, 30) == (1, 320), "the return itself");
    }
}
