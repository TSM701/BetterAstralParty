using UnityEngine;

namespace BetterAstralParty;

// 이동 전 스킬 확인 / Skill Check Before Moving (편의 기능; default OFF; issue #27, rules in .agents/skills/bap-guide/references/rules/skill-check.md).
// The first press on 이동 in the local player's turn, its button or its key, does not roll while the skill can still be used:
// the skill button lights up under an arrow and one half of a rim around 이동 fills (SkillCheckArt). The next press rolls, and
// it is the game's own: until then the button's click listener is held with FairyGUI's lock, which the button and the key
// both go through, and the mod never presses anything.
internal static class SkillCheckUi
{
    internal const string Feature = "SkillCheck"; // The settings row's action, so a tripped breaker grays it.
    private static readonly SkillCheckPlan Plan = new();
    private static IntPtr _logicClass, _settingsClass;
    private static RuntimeObject? _logic, _room, _ui, _move, _skill, _skillButton, _moveLock, _skillLock;
    private static long _self;
    private static float _scanAt, _shownAt, _hiddenAt;
    private static bool _held, _pressed, _shown, _fading, _rolled;

    internal static void Tick()
    {
        if (!Compatibility.Allowed(Feature)) return;
        try { Update(); }
        catch (Exception ex) { Compatibility.Block(Feature, ex, Clear); }
    }

    private static void Update()
    {
        var root = GameUi.Root;
        if (!Plugin.SkillCheck.Value || root == null) { Clear(); return; }
        var now = Time.unscaledTime;
        if (now >= _scanAt) { _scanAt = now + .2f; Scan(root); }
        if (_ui?.Get<bool>("isDisposed") == true) Clear(); // The match can end between two scans.
        if (_ui == null) return;

        var ready = Ready();
        if (ready)
        {
            var press = Press(root);
            // Round is read here, not in the scan: the turn can open within the scan's 0.2 s.
            var round = _room!.Get<int>("Round");
            if (Plan.Step(now, (_ui.Pointer, round), press != null, Plan.Asked && !Plan.Free && Pressing()))
                Plugin.Diagnostics.Write($"skillCheck.ask by={press}; round={round}");
        }
        Hold(ready && !Plan.Free);
        Show(ready && Plan.Asked, now);
    }

    private static void Scan(RuntimeObject root)
    {
        if (_logicClass == IntPtr.Zero) _logicClass = RuntimeObject.FindClass("GameLogic", "GameLogicManager");
        _logic = RuntimeObject.StaticField(_logicClass, "_inst");
        _room = _logic?.Get("room")?.Get("curRoomInfo");
        _self = _logic?.Get("account")?.Call("GetPlayerID")?.Value<long>() ?? 0;
        var map = _room?.Field("info")?.Get<int>("MapType") ?? 0;
        // 2 and 10 are the guided match and the tutorial, which point at what to press themselves.
        var ui = _self != 0 && map is not (2 or 10) && RuntimeObject.IsPve(map) && _logic?.Get("watch")?.Call("PlayerIsWatcher")?.Value<bool>() == false
            ? GameUi.Find(root, "UIHandCardPanel", maxDepth: 1) : null;
        if (ui?.Pointer == _ui?.Pointer) return;
        Clear();
        if (ui == null) return;
        _move = ui.Field("btn_Move")!; _skill = ui.Field("com_Skill")!; _skillButton = _skill.Field("btn_Skill")!;
        _moveLock = _move.Get("onClick")!.Field("_bridge")!; _skillLock = _skillButton.Get("onClick")!.Field("_bridge")!;
        _ui = ui;
    }

    // The game leaves the skill button touchable only while the skill can be used (Skill.SkillUsable), and locks both buttons
    // while a card or the skill is being used (ForbidOperate). Gray goes with untouchable everywhere but before a match's first
    // turn opens, when both buttons are gray yet touchable and the game ignores a press on them (user-reported 2026-12-16).
    // The cheap reads first: off the player's turn they decide.
    private static bool Ready() =>
        _move!.Get<bool>("touchable") && !_move.Get<bool>("grayed") && _skillButton!.Get<bool>("touchable") && !_skillButton.Get<bool>("grayed")
        && !_skillLock!.Field<bool>("_isLocking")
        && _logic?.Get("battle")?.Get<long>("curPlayerId") == _self && _room != null
        && GameUi.Visible(_move) && GameUi.Visible(_skillButton) && !GameUi.FightOn(_logic);

    // A press on 이동 that the lock keeps from the game, ending in this frame. FairyGUI gives a click to the button the press
    // began on, so the release is taken wherever it happens: one this misses would leave 이동 dead.
    private static string? Press(RuntimeObject root)
    {
        if (Input.GetMouseButtonDown(0)) _pressed = GameUi.PointerPath(refresh: true).Any(item => item.Pointer == _move!.Pointer);
        if (Input.GetMouseButtonUp(0))
        {
            var pressed = _pressed;
            _pressed = false;
            if (pressed) return "click";
        }
        return Input.anyKeyDown && !ModUi.IsOpen && MoveKey() is var key and not KeyCode.None && Input.GetKeyDown(key)
            && root.Get("focus")?.Get("asTextInput")?.Get<bool>("focused") != true ? "key" : null;
    }

    // The release's own frame counts: the game handles its click, and a held key's last repeat, after this tick.
    private static bool Pressing() => Input.GetMouseButton(0) || Input.GetMouseButtonUp(0)
        || MoveKey() is var key and not KeyCode.None && (Input.GetKey(key) || Input.GetKeyUp(key));

    private static KeyCode MoveKey()
    {
        if (_settingsClass == IntPtr.Zero) _settingsClass = RuntimeObject.FindClass("Core", "GameSettings");
        return (KeyCode)(RuntimeObject.StaticCall(_settingsClass, "GetShortcutKey", RuntimeObject.EnumValue("", "KeyboardType", "Move"))?.Value<int>() ?? 0);
    }

    // Every frame while held, since the game's own steps unlock the button (DealUseEffectCard, ResetCardList).
    private static void Hold(bool on)
    {
        if (on)
        {
            _held = true;
            if (!_moveLock!.Field<bool>("_isLocking")) _moveLock.Call("Retain");
            return;
        }
        if (!_held) return;
        _held = _pressed = false;
        // With the skill locked too the lock is the game's (ForbidOperate), which takes it off itself.
        if (!_skillLock!.Field<bool>("_isLocking") && _moveLock!.Field<bool>("_isLocking")) _moveLock.Call("Release");
    }

    private static void Show(bool show, float now)
    {
        if (show != _shown)
        {
            _shown = show;
            if (show) _shownAt = now;
            else
            {
                // 이동 takes no press from the moment it rolls; the skill or a card leaves it as it is.
                _hiddenAt = now; _fading = true; _rolled = !_move!.Get<bool>("touchable");
                if (_rolled) Plan.Forget();
                Plugin.Diagnostics.Write(FormattableString.Invariant($"skillCheck.end rolled={_rolled}; seconds={now - _shownAt:F1}"));
            }
        }
        if (show) SkillCheckArt.Draw(_ui!, _move!, _skill!, now - _shownAt, -1f, false);
        else if (_fading)
        {
            _fading = now - _hiddenAt < SkillCheckArt.Out(_rolled);
            if (_fading) SkillCheckArt.Draw(_ui!, _move!, _skill!, now - _shownAt, now - _hiddenAt, _rolled);
            else SkillCheckArt.Clear();
        }
    }

    internal static void Clear()
    {
        if (_ui == null) return;
        try { Hold(false); }
        finally
        {
            _ui = _move = _skill = _skillButton = _moveLock = _skillLock = null;
            _held = _pressed = _shown = _fading = false;
            SkillCheckArt.Clear();
        }
    }
}
