namespace BetterAstralParty;

// Background Frame Limit's decisions without the game (self-test BackgroundFrameLimitCheck).
internal static class BackgroundFrameLimitPlan
{
    // The lowest rate the game itself offers.
    internal const int Frames = 30;

    // What the frame rate is set to while another window is in use: a limit that is lower already stays.
    internal static int Held(int target) => target > 0 ? Math.Min(target, Frames) : Frames;

    // V-Sync and the frame rate to put back, from what they are now. Once held, a value that is not the held one was written by the game.
    internal static (int VSync, int Target) Keep((int VSync, int Target)? kept, int vSync, int target) => kept is not { } old ? (vSync, target)
        : (vSync != 0 ? vSync : old.VSync, target != Held(old.Target) ? target : old.Target);
}
