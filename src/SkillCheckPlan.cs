namespace BetterAstralParty;

// Skill Check Before Moving: when 이동 waits (issue #27, user-decided 2026-12-16). A turn is asked about once; after the asking
// press 이동 stays held for Guard seconds and until nothing is pressed, so a double-click or a held key does not roll by
// itself. Pure, so self-test covers it.
internal sealed class SkillCheckPlan
{
    internal const float Guard = .4f;
    private (IntPtr Panel, int Round) _turn;
    private float _askedAt;

    internal bool Asked { get; private set; }
    internal bool Free { get; private set; } // The next press on 이동 is the game's own.

    // One frame of the player's turn with 이동 and the skill both usable: press is a press on 이동 that ends in this frame,
    // pressing that the mouse or 이동's key is still in use. True for the press that asks.
    internal bool Step(float now, (IntPtr Panel, int Round) turn, bool press, bool pressing)
    {
        if (turn != _turn) { _turn = turn; Asked = Free = false; }
        var asks = press && !Asked;
        if (asks) { Asked = true; _askedAt = now; }
        if (Asked && !pressing && now >= _askedAt + Guard) Free = true;
        return asks;
    }

    // Rolled: should the same round give 이동 back (a refused roll, another move), it is asked about afresh.
    internal void Forget() => Asked = Free = false;
}
