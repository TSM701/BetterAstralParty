using UnityEngine;

namespace BetterAstralParty;

// Confirm the native recommendation, not a fabricated message or a replacement sender.
internal static class AutoThanksUi
{
    private const string Feature = "AutoThanks";
    // The native recommendation lasts 5 s (UniTask.Delay(5000)); 0.2 s of it is left for the frame it is first seen and the send's frame.
    internal const float MaxWait = 4.8f;
    private static (IntPtr Window, IntPtr Cts, int Id)? _episode, _pending;
    private static float _sendAt;

    internal static void Tick()
    {
        if (!Plugin.AutoThanks.Value) return;
        if (!Compatibility.Allowed(Feature)) return;
        try
        {
            var root = GameUi.Root;
            if (root == null || GameUi.HomeAvailable || PvpSafety.Suspended) { Clear(); return; }
            var logic = RuntimeObject.StaticField(RuntimeObject.FindClass("GameLogic", "GameLogicManager"), "_inst");
            var roomLogic = logic?.Get("room");
            var room = roomLogic?.Get("curRoomInfo");
            var roomState = roomLogic?.Field("roomController")?.Field<int>("roomStateType");
            if (roomState != 4) { if (roomState != null) Clear(); return; }
            var window = GameUi.Find(root, "ExpressionWindow", maxDepth: 1);
            var button = window?.Field("_btn_QuickReply");
            if (!GameUi.Visible(button) || !button!.Get<bool>("touchable") || button.Get<bool>("grayed")) return;
            var cts = window!.Field("quickReplyCts");
            if (cts == null || cts.Field<bool>("_dispose") || cts.Field("cts") == null
                || cts.Get<bool>("IsCancellationRequested")) return;
            var episode = (window.Pointer, cts.Pointer, cts.Field<int>("id"));
            if (_episode == episode) return;
            // Random Delay (issue #20, a range since 2026-12-13): one wait per recommendation, drawn from the player's Delay Range
            // and counted from the frame it is first seen, as the settings' time line shows; every check below runs again when
            // it is up, and one answered, expired or replaced meanwhile is not sent. Game time, as the recommendation's own 5 s
            // is: with a speed mod the 5 s pass sooner, and a wait in real time would miss it (arca 193237622, 2026-12-24).
            if (_pending != episode)
            {
                _pending = episode;
                var (lo, hi) = Range(Plugin.AutoThanksMinDelay.Value, Plugin.AutoThanksMaxDelay.Value);
                _sendAt = Time.time + Wait(System.Random.Shared, lo, hi);
            }
            // Temporary UI locks must not reset the recommendation's once-only latch.
            // Native recommendations may coexist with other popups/modals; their own button/CTS/listener owns availability.
            if (ModUi.IsOpen || root.Get<bool>("modalWaiting")) return;
            // Background input can remain latched after Alt+Tab; manual-click guards only apply in the focused game.
            if (Application.isFocused)
            {
                if (Input.touchCount > 0
                    || GameUi.LiveDrag() != null) return;
                for (var i = 0; i < 3; i++)
                    if (Input.GetMouseButton(i) || Input.GetMouseButtonDown(i) || Input.GetMouseButtonUp(i)) return;
            }
            if (room?.Call("IsPVE")?.Value<bool>() != true || room.Call("GetSelfInfo") == null
                || logic?.Get("watch")?.Call("PlayerIsWatcher")?.Value<bool>() != false
                || logic.Get("replay")?.Get("Session")?.Get<bool>("CanSendC2S") != true) return;
            var battle = logic.Get("battle");
            if (battle?.Field<bool>("clientFinishReady") != true) return;
            var player = battle.Call("GetSelfPlayerData")?.Field("player");
            var localId = logic.Get("account")?.Call("GetPlayerID");
            if (player == null || localId == null || localId.Value<long>() == 0 || localId.Value<long>() != player.Get<long>("Id")) return;
            if (window.Field("_showQuickReply") == null || !window.Get<bool>("isShowing")) return;
            var click = button.Get("onClick");
            var bridge = click?.Field("_bridge");
            if (bridge?.Field("owner") == null || bridge.Field<bool>("_isLocking")
                || click!.Get<bool>("isEmpty") || click.Get<bool>("isDispatching")) return;
            var handler = bridge.Field("_callback0");
            if (handler?.Call("GetInvocationList")?.Get<int>("Length") != 1
                || bridge.Field("_callback1") != null || bridge.Field("_captureCallback") != null) return;
            var callback = handler.Get("Target");
            if (callback?.Field("<>4__this")?.Pointer != window.Pointer) return;
            // shortcut: native gratitude IDs are 50000..50002; re-audit if its recommendation producer changes.
            if (callback.Field<int>("chatId") is not (50000 or 50001 or 50002)) return;
            if (Plugin.AutoThanksDelay.Value && Time.time < _sendAt) return;
            // Native Call's bool is not a send acknowledgement; never retry an uncertain dispatch.
            _episode = episode; _pending = null;
            click.Call("Call");
            Plugin.Diagnostics.State("autoThanks", "native-recommendation-confirmed");
        }
        catch (Exception ex) { Compatibility.Block(Feature, ex); }
    }

    // The saved Delay Range in order, each end inside 0-4.8 s in 0.1 s steps, so a hand-edited file still sends inside the
    // recommendation's 5 s; a value that is not a number falls back to its default.
    internal static (float Lo, float Hi) Range(float min, float max)
    {
        static float Fit(float value, float fallback) => MathF.Round(Math.Clamp(float.IsFinite(value) ? value : fallback, 0f, MaxWait) * 10f) / 10f;
        float lo = Fit(min, 0.8f), hi = Fit(max, 3f);
        return lo <= hi ? (lo, hi) : (hi, lo);
    }

    // Anywhere in the range alike, as the settings show it: a span, not a curve (proposed with the range on 2026-12-13).
    internal static float Wait(System.Random random, float lo, float hi) => lo + (float)random.NextDouble() * (hi - lo);

    internal static void Clear() => _episode = _pending = null;
}
