using System.Globalization;
using UnityEngine;

namespace BetterAstralParty;

// 방 ID·비밀번호 복사 / Copy Room ID & Password (issue #23, user-chosen 2026-12-10, round 2 draft 나 in artifacts/cc/room-copy-drafts):
// on the room screen (RoomWaitPanel; the create screen shares Com_RoomSetting but has no room yet) a copy button right after
// "방 ID:" and one just right of the password box, each the game's own copy icon (Common/复制, the settings window's UID copy
// icon) in white with the ID text's black outline. A press copies that one value, read from the room the server sent
// (GameLogicManager.room.curRoomInfo Id and Pwd, not the label or the input a host may be editing), with the clipboard call
// and the "copied" tip the settings window's UID button uses (SettingWindow.CopyUID). No password, no password button.
internal static class RoomCopyUi
{
    internal const string Feature = "RoomCopy";
    // Com_RoomSetting draws its 800x760 design 1:1 at 1080p (the reporter's capture): the icon 40 tall like the 40-size ID text,
    // 14 after its text and 13 right of the black box, which reaches 4 past the input (n81 is x 23, w 760; the input x 33, w 746).
    private const float IconHeight = 40f, TextGap = 14f, BoxGap = 13f, BoxEdge = 4f, Pad = 4f;
    private static readonly (float X, float Y)[] Outline = { (3f, 0f), (-3f, 0f), (0f, 3f), (0f, -3f), (2.1f, 2.1f), (-2.1f, 2.1f), (2.1f, -2.1f), (-2.1f, -2.1f) };
    private static readonly CopyButton IdButton = new(), PasswordButton = new();
    private static readonly string[] TipTypes = { "System.String", "System.Single" };
    private static IntPtr _parent;
    private static float _scanAt;

    internal static void Tick()
    {
        if (!Compatibility.Allowed(Feature)) return;
        try
        {
            if (!Plugin.RoomCopy.Value) { Clear(); return; }
            Update();
        }
        catch (Exception ex) { Compatibility.Block(Feature, ex, Clear); }
    }

    private static void Update()
    {
        // Looked for four times a second until the room screen shows, every frame while it does.
        if (_parent == IntPtr.Zero && Time.unscaledTime < _scanAt) return;
        _scanAt = Time.unscaledTime + 0.25f;
        var panel = GameUi.Root == null ? null : RuntimeObject.StaticField(RuntimeObject.FindClass("UI", "UIManager"), "_inst")?.Get("currentPanel");
        var setting = panel?.TypeName == "RoomWaitPanel" ? panel.Get("ui")?.Field("com_SetRoom") : null;
        var room = setting == null ? null : RuntimeObject.StaticField(RuntimeObject.FindClass("GameLogic", "GameLogicManager"), "_inst")?.Get("room")?.Get("curRoomInfo");
        if (setting == null || room == null || !GameUi.Visible(setting)) { Clear(); return; }
        if (setting.Pointer != _parent)
        {
            Clear();
            _parent = setting.Pointer;
            IdButton.Create(setting);
            PasswordButton.Create(setting);
            Plugin.Diagnostics.Write("roomCopy.show");
        }
        var text = setting.Field("txt_RoomId")!;
        var input = setting.Field("txtField_PSW")!;
        IdButton.Place(text.Get<float>("x") + 2 + text.Get<float>("textWidth") + TextGap, text.Get<float>("y") + text.Get<float>("height") / 2, true);
        var password = room.Get("Pwd")?.String() ?? "";
        PasswordButton.Place(input.Get<float>("x") + input.Get<float>("width") + BoxEdge + BoxGap, input.Get<float>("y") + input.Get<float>("height") / 2, password.Length > 0);
        if (IdButton.Pressed()) Copy(room.Get<long>("Id").ToString(CultureInfo.InvariantCulture), "id");
        if (PasswordButton.Pressed() && password.Length > 0) Copy(password, "password");
    }

    // As SettingWindow.CopyUID: GUIUtility.systemCopyBuffer, then the system tip GetLocal(1009, 55) for 1.5 s.
    private static void Copy(string value, string kind)
    {
        RuntimeObject.StaticCall(RuntimeObject.FindClass("UnityEngine", "GUIUtility"), "set_systemCopyBuffer", value);
        var tip = RuntimeObject.StaticCall(RuntimeObject.FindClass("UI", "UIHelper"), "GetLocal", 1009, 55)?.String();
        // ShowTips also takes (Int32 id, Single), which Call would bind first by name and count; that one reads another string table.
        if (tip != null) RuntimeObject.StaticField(RuntimeObject.FindClass("UI", "UIManager"), "_inst")?.Get("systemTips")?.CallOverload("ShowTips", TipTypes, tip, 1.5f);
        Plugin.Diagnostics.Write("roomCopy.copy kind=" + kind); // never the value
    }

    internal static void Clear()
    {
        IdButton.Clear();
        PasswordButton.Clear();
        _parent = IntPtr.Zero;
    }

    // One button: the white icon over eight black copies around it, in a component whose pivot is the icon's centre, so it grows
    // a little under the pointer and bounces once when pressed, as the mod's other stickers do. Presses are read from the hit
    // path, no listener is added.
    private sealed class CopyButton
    {
        private RuntimeObject? _root;
        private float _width, _height, _hover = 1, _bounceAt = -10;
        private bool _down;

        internal void Create(RuntimeObject parent)
        {
            _root = NativeUi.Component(parent, 1f, 1f);
            _root.Set("opaque", true); // The hit area.
            foreach (var (x, y) in Outline) NativeUi.Icon(_root, "复制", Pad + x, Pad + y, IconHeight)!.Set("color", Color.black);
            var icon = NativeUi.Icon(_root, "复制", Pad, Pad, IconHeight)!;
            _width = icon.Get<float>("width") * icon.Get<float>("scaleX") + Pad * 2;
            _height = IconHeight + Pad * 2;
            _root.Call("SetSize", _width, _height);
            _root.Call("SetPivot", 0.5f, 0.5f, true);
            _root.Set("visible", false);
        }

        // x is the icon's left edge and y its centre, in Com_RoomSetting units.
        internal void Place(float x, float y, bool shown)
        {
            if (_root == null || _root.Get<bool>("isDisposed")) return;
            if (!shown) { if (_root.Get<bool>("visible")) _root.Set("visible", false); _down = false; return; }
            var bounce = Time.unscaledTime - _bounceAt;
            _hover = Mathf.MoveTowards(_hover, Over() ? 1.08f : 1f, Time.unscaledDeltaTime * 0.8f);
            var scale = _hover * (bounce < 0.45f ? 1 + 0.15f * Mathf.Sin(bounce / 0.45f * Mathf.PI) : 1);
            _root.Call("SetScale", scale, scale);
            _root.Call("SetXY", x - Pad + _width / 2, y);
            if (!_root.Get<bool>("visible")) _root.Set("visible", true);
        }

        private bool Over(bool hitTest = false)
        {
            foreach (var item in GameUi.PointerPath(hitTest: hitTest))
                if (item.Pointer == _root!.Pointer) return true;
            return false;
        }

        // A press counts when it starts and ends on the button.
        internal bool Pressed()
        {
            if (_root == null || !_root.Get<bool>("visible") || ModUi.IsOpen) { _down = false; return false; }
            if (Input.GetMouseButtonDown(0)) { _down = Over(hitTest: true); return false; }
            if (!_down) return false;
            if (Input.GetMouseButtonUp(0))
            {
                _down = false;
                if (!Over(hitTest: true)) return false;
                _bounceAt = Time.unscaledTime;
                return true;
            }
            if (!Input.GetMouseButton(0)) _down = false;
            return false;
        }

        internal void Clear()
        {
            GameUi.Dispose(_root);
            _root = null;
            _down = false;
            _hover = 1;
            _bounceAt = -10;
        }
    }
}
