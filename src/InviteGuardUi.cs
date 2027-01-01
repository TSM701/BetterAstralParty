using UnityEngine;

namespace BetterAstralParty;

// #30. The lobby controls share the Invite button's screen position. Intercept only pointer
// presses on a sibling: the game owns the Start listener, including matchmaking cancellation.
internal static class InviteGuardUi
{
    internal const string Feature = "InviteGuard";
    private const string Pick = "inviteGuard";
    private const float Seconds = 3f;
    private static readonly bool DevelopmentBuild = Plugin.Version.Contains("-dev.", StringComparison.Ordinal);
    private static RuntimeObject? _hit, _start, _invite, _send;
    private static long _lobby;
    private static int _releaseFrame, _sentFrame, _presses;
    private static float _began, _ended, _impact, _lastOpen;
    private static bool _matching, _releasedOverStart;

    private static RuntimeObject? Manager => RuntimeObject.StaticField(RuntimeObject.FindClass("UI", "UIManager"), "_inst");
    private static bool Held(RuntimeObject button) => button.Get("onClick")!.Field("_bridge")!.Field<bool>("_isLocking");
    private static bool Enabled(RuntimeObject? button) => GameUi.Visible(button) && button!.Get<bool>("touchable") && !button.Get<bool>("grayed");

    private static RuntimeObject? Target(RuntimeObject manager, out long id, out bool matching)
    {
        id = 0;
        var panel = manager.Get("currentPanel");
        matching = panel?.TypeName == "MatchPanel";
        if (!matching && panel?.TypeName != "RoomWaitPanel") return null;
        var ui = panel!.Get("ui");
        if (!GameUi.Visible(ui)) return null;
        var logic = RuntimeObject.StaticField(RuntimeObject.FindClass("GameLogic", "GameLogicManager"), "_inst");
        var room = logic?.Get("room");
        if (room == null || room.Get<bool>("IsInRoom") == matching) return null;
        if (matching)
        {
            var team = logic!.Get("match")?.Field("matchData");
            if (team?.Get<bool>("InTeam") != true || team.Get<int>("MatchStatus") != 1 || ui!.Field("leader")!.Get<int>("selectedIndex") != 0) return null;
            id = team.Get<long>("TeamId");
        }
        else
        {
            if (ui!.Field("roomMaster")!.Get<int>("selectedIndex") != 1) return null;
            id = room.Get("curRoomInfo")?.Get<long>("Id") ?? 0;
        }
        var start = ui.Field(matching ? "btn_StartMatch" : "btn_Start");
        return id != 0 && Enabled(start) && !Held(start!) ? start : null;
    }

    // Keep the digit stable when the pointer moves. The pick still rechecks the live lobby.
    internal static bool CanTest()
    {
        if (!DevelopmentBuild || GameUi.Root == null || PvpSafety.Suspended || !Plugin.InviteGuard.Value || !Compatibility.Allowed(Feature)) return false;
        try { return Manager is { } manager && GameUi.FocusWindow() == null && Target(manager, out _, out _) != null; }
        catch (Exception ex) { Compatibility.Block(Feature, ex, Clear); return false; }
    }

    internal static void Tick()
    {
        var test = DevelopmentBuild && DevMenu.Waiting(Pick);
        try
        {
            if (_hit == null && !test && !Input.GetMouseButtonDown(0)) return;
            if (!Plugin.InviteGuard.Value || !Compatibility.Allowed(Feature) || GameUi.Root == null || ModUi.IsOpen || Manager is not { } manager)
            { Clear(); return; }
            var window = manager.Field("_cachedInviteWindow");
            var open = GameUi.Visible(window);
            if (_hit == null && !test && !open) return;
            var start = Target(manager, out var id, out var matching);
            if (start == null || _hit != null && (start.Pointer != _start!.Pointer || id != _lobby || matching != _matching || !GameUi.Visible(_hit)))
            { Clear(); return; }
            if (open)
            {
                if (_hit != null && (_invite?.Pointer != window!.Pointer || _releaseFrame >= 0 && _sentFrame < 0 && !Held(_send!))) Clear();
                _lastOpen = Time.unscaledTime;
                Observe(window!, start, id, matching);
                return;
            }
            if (GameUi.FocusWindow() != null) { Clear(); return; }
            var now = Time.unscaledTime;
            if (test && Inside(start) && GameUi.OnPath(GameUi.PointerPath(hitTest: true), _hit != null && _ended < 0 ? _hit : start)
                && DevMenu.Pressed(Pick))
            {
                if (_hit != null && _ended < 0) DevMenu.Note(ModText.DevMenuInviteBusy);
                else
                {
                    Clear();
                    Cover(start, id, matching);
                    Begin(now, "debug");
                }
            }
            if (_invite != null)
            {
                // Don't revive a stale guard after an entire lock interval with no view of the modal.
                if (now - _lastOpen >= Seconds || !Inside(start) || _sentFrame < 0 && !ClickedAtClose()) { Clear(); return; }
                Begin(_sentFrame >= 0 ? now : _lastOpen, _sentFrame >= 0 ? "send" : "tap");
            }
            if (_hit != null) Draw(start, now);
        }
        catch (Exception ex) { Compatibility.Block(Feature, ex, Clear); }
    }

    private static void Observe(RuntimeObject window, RuntimeObject start, long id, bool matching)
    {
        if (_hit == null)
        {
            var send = window.Get("contentPane")?.Field("btn_Invite");
            if (!Enabled(send) || window.Field("_inviteFriendIds")!.Get<int>("Count") == 0) return;
            if (!Input.GetMouseButtonDown(0) || !GameUi.OnPath(GameUi.PointerPath(refresh: true), send!) || Held(send!)) return;
            // Arm below the modal before it can disappear between input ticks.
            Cover(start, id, matching);
            _invite = window;
            _send = send;
        }
        if (Held(_send!))
        {
            if (_sentFrame < 0) _sentFrame = Time.frameCount;
            return;
        }
        if (_sentFrame >= 0) return;
        if (Input.GetMouseButtonUp(0))
        {
            // FairyGUI clicks the original down target even if the pointer slips just over its edge.
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonUp(1) || Input.GetMouseButtonUp(2)
                || !Enabled(_send) || window.Field("_inviteFriendIds")!.Get<int>("Count") == 0
                || !_send!.Field<bool>("_down") && !Input.GetMouseButtonDown(0)) { Clear(); return; }
            _releaseFrame = Time.frameCount;
            _releasedOverStart = Inside(start);
        }
        else if (!Input.GetMouseButton(0)) Clear();
    }

    // LateUpdate may dispatch and finish the send between ticks. End clears the timestamp on cancellation.
    private static bool ClickedAtClose()
    {
        if (_releaseFrame != Time.frameCount - 1 || !_releasedOverStart) return false;
        var stage = RuntimeObject.StaticCall(RuntimeObject.FindClass("FairyGUI", "Stage"), "get_inst");
        var mouse = stage?.Field("_touches")?.CallOverload("GetValue", new[] { "System.Int32" }, 0);
        return mouse != null && !mouse.Field<bool>("clickCancelled") && mouse.Field<int>("lastClickButton") == 0
            && mouse.Field<float>("lastClickTime") == _lastOpen;
    }

    private static bool Inside(RuntimeObject start)
    {
        var mouse = Input.mousePosition;
        // Like NativeUi.Contains, use the painted top left even for an anchored pivot.
        var p = start.Get("displayObject")!.Result<Vector2, Vector2>("GlobalToLocal", UnityMath.V2(mouse.x, Screen.height - mouse.y));
        return p.x >= 0 && p.x < start.Get<float>("width") && p.y >= 0 && p.y < start.Get<float>("height");
    }

    private static void Cover(RuntimeObject start, long id, bool matching)
    {
        _start = start; _lobby = id; _matching = matching;
        _sentFrame = _releaseFrame = -1;
        _ended = _impact = -1;
        _presses = 0;
        var parent = start.Get("parent")!;
        _hit = NativeUi.Component(parent, start.Get<float>("width"), start.Get<float>("height"));
        parent.Call("SetChildIndex", _hit, parent.IndexOfChild(start) + 1);
        _hit.Call("SetXY", start.Get<float>("xMin"), start.Get<float>("yMin"));
        _hit.Call("AddRelation", start, RuntimeObject.EnumValue("FairyGUI", "RelationType", "Left_Left"));
        _hit.Call("AddRelation", start, RuntimeObject.EnumValue("FairyGUI", "RelationType", "Top_Top"));
        _hit.Set("opaque", true);
    }

    private static void Begin(float now, string source)
    {
        _invite = _send = null;
        _began = now;
        InviteGuardArt.Show(_start!, _hit!);
        Plugin.Diagnostics.Write($"inviteGuard.start source={source}; matching={_matching}; pendingFrames={(_sentFrame < 0 ? 0 : Time.frameCount - _sentFrame)}");
    }

    private static void Draw(RuntimeObject start, float now)
    {
        var elapsed = now - _began;
        if (_ended < 0)
        {
            if (elapsed >= Seconds || !Inside(start))
            {
                _hit!.Set("touchable", false);
                _ended = now;
                Plugin.Diagnostics.Write(FormattableString.Invariant($"inviteGuard.end by={(elapsed >= Seconds ? "timeout" : "exit")}; seconds={elapsed:F2}; presses={_presses}"));
            }
            else if (Input.GetMouseButtonDown(0) && GameUi.OnPath(GameUi.PointerPath(hitTest: true), _hit!))
            {
                _impact = now;
                _presses++;
            }
        }
        var gone = _ended < 0 ? -1 : now - _ended;
        if (gone >= InviteGuardArt.Release) { Clear(); return; }
        InviteGuardArt.Draw(elapsed, elapsed / Seconds, now - _impact, gone);
    }

    internal static void Clear()
    {
        var hit = _hit;
        _hit = _start = _invite = _send = null;
        try { GameUi.Dispose(hit); }
        finally { InviteGuardArt.Clear(); }
    }
}
