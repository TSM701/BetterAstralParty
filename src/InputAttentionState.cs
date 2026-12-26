namespace BetterAstralParty;

internal enum InputAlert { None, Wait, End }

internal static class InputAttentionState
{
    internal static string Normalize(string? mode) => mode switch
    {
        "Windows" => "Windows",
        "Off" or "false" or "False" => "Off",
        _ => "Taskbar"
    };
    internal static string Next(string mode) => Normalize(mode) switch
    { "Taskbar" => "Windows", "Windows" => "Off", _ => "Taskbar" };
    internal static string Label(string mode) => Normalize(mode) switch
    { "Taskbar" => "작업 표시줄", "Windows" => "Windows 알림", _ => "OFF" };
    // Native action-entry dialogs; deliberately exclude settings, chat and information windows.
    internal static bool InputWindow(string type) => type is "RelicWindow" or "LoseCardWindow"
        or "ChooseRoundCardWindow" or "AssistVoteWindow" or "AssistVoteS7Window"
        or "BattleSelectMonsterWindow" or "CardWindow" or "LandBatteryWindow"
        or "LandDivinationWindow" or "LandEventWindow" or "LandFillingStationWindow"
        or "LandGambleWindow" or "LandHospitalWindow" or "LandLotteryWindow"
        or "LandPursuitWindow" or "LandRelicWindow" or "LandVendorWindow" or "LandShopWindow"
        // Plant Building Shop (2026-11-12): a buy/cancel choice. LandBuildingMissionWindow only shows progress.
        or "LandBuildShopWindow";
    internal static bool ShouldFlash(bool enabled, bool focused, bool running, bool participant,
        bool replay, bool pve, int pending) => enabled && !focused && running && participant
        && !replay && pve && pending > 0;
    // A wait already on screen when the player left was seen: it gets no alert, however often the focus comes and goes
    // (2026-12-05: twelve alerts in 25 s while EZ2ON and the game passed the focus back and forth). It ends with the wait.
    internal static bool Seen(bool seen, bool leaving, bool waiting) => waiting && (seen || leaving);
    // A match over (SETTLEMENT, 5) that was seen running (4) since the player left. Own PvE matches only: a room disposed after a
    // replay keeps state 5, and so does a result screen the player has already been to, whose return forgot `watched`.
    internal static bool Ended(ref bool watched, bool match, int state) => (watched |= match && state == 4) && match && state == 5;
    // What to alert of, given what is shown. `ended`: a match that ran while the player was away is over. That alert stays
    // until the player is back, whatever becomes of the room, unless a new match needs them.
    internal static InputAlert Alert(InputAlert shown, bool waiting, bool ended) =>
        waiting ? InputAlert.Wait : ended || shown == InputAlert.End ? InputAlert.End : InputAlert.None;
}

// HomeEscQuit: an Esc asks only on a home that was idle the frame before it and still is the frame after it, so an Esc that
// closes a window never asks and a window opened for that Esc wins. A skipped frame forgets both.
internal sealed class HomeEscape
{
    private int _frame = -2;
    private bool _idle, _pending;

    internal bool Step(int frame, bool idle, bool escape)
    {
        if (frame != _frame + 1) _idle = _pending = false;
        _frame = frame;
        var ask = _pending && idle;
        _pending = !_pending && _idle && idle && escape;
        _idle = idle;
        return ask;
    }
}
