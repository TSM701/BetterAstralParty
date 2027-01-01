using System;
using UnityEngine;

namespace BetterAstralParty;

// Development builds only (user-chosen 2026-12-15, when the Ctrl+Shift+F keys ran out): Ctrl+` shows and hides a list, at
// the top left, of the debug actions this screen can run (DevMenuPlan); while it shows, each digit runs one, so an action
// pressed several times needs no reopening (user-requested after dev.7). The list is a translucent black panel without a
// border, in white Malgun Gothic (user-requested after dev.9, whose cream panel left the light text unreadable),
// and an on/off action says its new state in a 2 s capsule at the top centre (Note; user-requested after dev.8, for this
// menu only, against the native look the player-facing UI keeps). Esc is left alone: the home's quit question, the
// settings and the shop card read it too. The list takes no pointer, so an action that reads what is under the pointer sees
// what it did without the list, and it hides for the click measure's screenshots. A picked action's own code takes it in the
// next frame through Pressed, as it took its key before; a pick nothing took logs a miss. A failure turns the menu off for
// the session with one log line.
internal static class DevMenu
{
    private static readonly bool DevelopmentBuild = Plugin.Version.Contains("-dev.", StringComparison.Ordinal);
    private const float Width = 560f, Line = 32f, Pad = 14f, Left = 20f, Top = 20f;
    private const float NoteWidth = 700f, NoteHeight = 44f, NoteTop = 92f, NoteSeconds = 2f;
    private static readonly Color Shade = new(0f, 0f, 0f, 0.65f);
    // Above the mod settings (30000) and the update notice (29900); at 0 the home's own panels covered it in dev.6.
    internal const int Order = 30100;
    private static RuntimeObject? _box, _note;
    private static DevMenuPlan.Item[] _shown = Array.Empty<DevMenuPlan.Item>();
    private static DevMenuPlan.Where _where;
    private static string? _picked;
    private static int _pickFrame, _shotFrame = -1;
    private static float _checkAt, _noteUntil;
    private static bool _taken, _off;
    private static IntPtr _logicClass;

    internal static bool IsOpen => _box != null;

    // The picked item in the frame after the pick, without taking it: for a site whose own checks cost more than this one.
    internal static bool Waiting(string id) => _picked == id && Time.frameCount == _pickFrame;

    // The picked item, taken: put it last in a site's checks, so a pick its screen cannot run is logged as a miss.
    internal static bool Pressed(string id)
    {
        if (!Waiting(id)) return false;
        _taken = true;
        return true;
    }

    internal static void Tick()
    {
        if (!DevelopmentBuild) return;
        try
        {
            if (_note != null && Time.unscaledTime >= _noteUntil) HideNote(); // also once the menu is off: the click measure uses it
            if (_off) return;
            if (_picked != null && Time.frameCount > _pickFrame)
            {
                if (!_taken) { Plugin.Diagnostics.Write("devMenu miss=" + _picked + "; its action did not run here"); Note(ModText.DevMenuMiss(_picked)); }
                _picked = null;
            }
            var toggle = Input.GetKeyDown(KeyCode.BackQuote) && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
                && !Input.GetKey(KeyCode.LeftShift) && !Input.GetKey(KeyCode.RightShift) && !Input.GetKey(KeyCode.LeftAlt) && !Input.GetKey(KeyCode.RightAlt);
            if (_box == null)
            {
                if (!toggle) return;
                if (PvpSafety.Suspended) { Plugin.Diagnostics.Write("devMenu closed; pvp"); return; }
                Open();
                return;
            }
            if (PvpSafety.Suspended) { Close("pvp"); return; }
            if (toggle) { Close("key"); return; }
            if (GameUi.Root == null) { Close("screen"); return; }
            // The list may stay up for a whole match, so the screen is read four times a second, not every frame.
            if (Time.unscaledTime >= _checkAt)
            {
                _checkAt = Time.unscaledTime + 0.25f;
                var now = Now();
                if (_box.Get<bool>("isDisposed") || _box.Get("parent")?.Pointer != GameUi.Root.Pointer || now != _where)
                {
                    Draw(now);
                    Plugin.Diagnostics.Write("devMenu where=" + now + "; items=" + Items());
                }
            }
            if (_shotFrame >= 0 && Time.frameCount > _shotFrame + 1) { _box!.Set("visible", true); _shotFrame = -1; }
            if (Digit() is not { } digit) return;
            if (DevMenuPlan.Pick(_shown, digit) is not { } id) { Plugin.Diagnostics.Write("devMenu key=" + digit + " none"); return; }
            _picked = id; _pickFrame = Time.frameCount + 1; _taken = false;
            Plugin.Diagnostics.Write("devMenu pick=" + digit + " " + id);
        }
        catch (Exception ex)
        {
            _off = true;
            Plugin.Diagnostics.Write("devMenu off: " + ex.GetType().Name + ": " + ex.Message);
            try { Dispose(); } catch { }
        }
    }

    // PvP and cleanup.
    internal static void Clear()
    {
        HideNote();
        if (_box != null) Close("cleared");
    }

    // An on/off action's new state, for the actions that show nothing themselves.
    internal static void Toggled(string id, bool on) => Note(ModText.DevMenuToggled(id, on));

    // A 2 s capsule at the top centre, the list's look. It runs inside the actions' own ticks, so it never throws into them.
    internal static void Note(string text)
    {
        try
        {
            HideNote();
            var root = GameUi.Root;
            if (root == null) return;
            var box = _note = NativeUi.Component(root, NoteWidth, NoteHeight);
            box.Set("touchable", false);
            box.Set("sortingOrder", Order);
            SmoothShape.Create(box, 0f, 0f, NoteWidth, NoteHeight, Shade, NoteHeight / 2f, NoteHeight / 2f, NoteHeight / 2f, NoteHeight / 2f);
            var label = NativeUi.Label(box, text, 0, 0, NoteWidth, NoteHeight, 22, dark: true);
            label.Set("verticalAlign", 1);
            Plain(label);
            box.Call("SetXY", (root.Get<float>("width") - NoteWidth) / 2f, NoteTop);
            _noteUntil = Time.unscaledTime + NoteSeconds;
        }
        catch (Exception ex)
        {
            Plugin.Diagnostics.Write("devMenu note failed: " + ex.GetType().Name + ": " + ex.Message);
            try { HideNote(); } catch { }
        }
    }

    private static void HideNote()
    {
        GameUi.Dispose(_note);
        _note = null;
    }

    // The click measure's screenshot is taken at the end of this frame; the list comes back two frames later.
    internal static void HideForShot()
    {
        HideNote();
        if (_box == null) return;
        _box.Set("visible", false);
        _shotFrame = Time.frameCount;
    }

    private static void Open()
    {
        if (GameUi.Root == null) { Plugin.Diagnostics.Write("devMenu closed; no UI root yet"); return; }
        _checkAt = Time.unscaledTime + 0.25f;
        Draw(Now());
        Plugin.Diagnostics.Write("devMenu open where=" + _where + "; items=" + Items());
    }

    private static string Items() => string.Join(",", _shown.Select((item, index) => DevMenuPlan.Digit(index) + ":" + item.Id));

    private static void Draw(DevMenuPlan.Where now)
    {
        Dispose();
        var root = GameUi.Root!;
        _where = now;
        _shown = DevMenuPlan.Shown(now);
        var height = Pad * 2 + Line * (_shown.Length + 1);
        var box = _box = NativeUi.Component(root, Width, height);
        box.Set("touchable", false);
        box.Set("sortingOrder", Order);
        SmoothShape.Create(box, 0f, 0f, Width, height, Shade, 18f, 18f, 18f, 18f);
        Row(box, 0, ModText.DevMenuTitle);
        for (var i = 0; i < _shown.Length; i++) Row(box, i + 1, DevMenuPlan.Digit(i) + "   " + ModText.DevMenuItem(_shown[i].Id));
        box.Call("SetXY", Left, Top);
    }

    private static void Row(RuntimeObject box, int index, string text)
    {
        var label = NativeUi.Label(box, text, Pad + 10f, Pad + index * Line, Width - Pad * 2 - 10f, Line, 22, dark: true);
        label.Set("align", 0);
        label.Set("verticalAlign", 1);
        Plain(label);
    }

    private static void Plain(RuntimeObject label)
    {
        ModFont.Gothic(label);
        label.Set("color", Color.white);
    }

    private static void Close(string why)
    {
        Dispose();
        Plugin.Diagnostics.Write("devMenu closed; " + why);
    }

    private static void Dispose()
    {
        GameUi.Dispose(_box);
        _box = null;
        _shotFrame = -1;
    }

    // Where the items' actions can run: the home, a match (its field showing, or a fight, which may cover the field), the open
    // settings, BOT Marker on and a solo practice room with Fight PiP on. A pick whose site still declines, as settingUnavailable
    // and botMarker do without the pointer over their target, says why in the capsule.
    private static DevMenuPlan.Where Now()
    {
        var now = DevMenuPlan.Where.Anywhere;
        if (GameUi.HomeAvailable) now |= DevMenuPlan.Where.Home;
        else
        {
            if (_logicClass == IntPtr.Zero) _logicClass = RuntimeObject.FindClass("GameLogic", "GameLogicManager");
            var logic = _logicClass == IntPtr.Zero ? null : RuntimeObject.StaticField(_logicClass, "_inst");
            if (logic?.Get("fight")?.Field<bool>("fightStatus") == true) now |= DevMenuPlan.Where.Match | DevMenuPlan.Where.Fight;
            else if (GameUi.Visible(logic?.Get("battle")?.Field("battleInfo")?.Get("ui"))) now |= DevMenuPlan.Where.Match;
            else if (InviteGuardUi.CanTest()) now |= DevMenuPlan.Where.Lobby;
            if (FightPip.SoloRoom(logic)) now |= DevMenuPlan.Where.SoloPip;
        }
        if (Plugin.BotMarker.Value) now |= DevMenuPlan.Where.BotMarker;
        if (ModUi.IsOpen) now |= DevMenuPlan.Where.Settings;
        return now;
    }

    private static int? Digit()
    {
        for (var digit = 0; digit <= 9; digit++)
            if (Input.GetKeyDown(KeyCode.Alpha0 + digit) || Input.GetKeyDown(KeyCode.Keypad0 + digit)) return digit;
        return null;
    }
}
