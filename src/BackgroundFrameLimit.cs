using UnityEngine;

namespace BetterAstralParty;

// 백그라운드 프레임 제한 / Limit FPS in Background (user-chosen 2026-12-25, a switch in 성능; rules in .agents/skills/bap-guide/references/rules/frame-rate.md).
// The game goes on drawing at its full limit while another window is in use (318 to 320 fps measured, 2026-12-25). Then V-Sync,
// which ignores the frame rate, goes off and the frame rate to 30; both come back as they were with the focus. Nothing the game
// saves is written. It works in PvP too, a display setting with no game information, so it runs before the PvP gate.
internal static class BackgroundFrameLimit
{
    internal const string Feature = "BackgroundFrameLimit";
    private static (int VSync, int Target)? _kept;

    // V-Sync and the frame rate are this feature's now: who else reads or writes them waits.
    internal static bool Holds => _kept != null;

    internal static void Apply()
    {
        try
        {
            // Past the login, so that the start loads at full speed and the game has set both by then. The development frame test
            // holds both itself while it measures.
            if (Application.isFocused || !Plugin.BackgroundFrameLimit.Value || !GameUi.PastLogin || FrameProbe.HoldsFrameRate
                || !Compatibility.Allowed(Feature)) { Restore(); return; }
            int vSync = QualitySettings.vSyncCount, target = Application.targetFrameRate;
            var kept = BackgroundFrameLimitPlan.Keep(_kept, vSync, target);
            var changed = _kept != kept;
            _kept = kept;
            if (vSync != 0) QualitySettings.vSyncCount = 0;
            var held = BackgroundFrameLimitPlan.Held(kept.Target);
            if (target != held) Application.targetFrameRate = held;
            if (changed) Plugin.Diagnostics.State("backgroundFrames", FormattableString.Invariant($"held {held}; vSync={kept.VSync}; limit={kept.Target}"));
        }
        catch (Exception ex) { Compatibility.Block(Feature, ex, Restore); }
    }

    internal static void Restore()
    {
        if (_kept is not { } held) return;
        _kept = null;
        // The click that brings the game back may have chosen another rate in its settings in this very frame.
        var kept = BackgroundFrameLimitPlan.Keep(held, QualitySettings.vSyncCount, Application.targetFrameRate);
        QualitySettings.vSyncCount = kept.VSync;
        Application.targetFrameRate = kept.Target;
        Plugin.Diagnostics.State("backgroundFrames", "restored");
    }
}
