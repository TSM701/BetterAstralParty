using UnityEngine;

namespace BetterAstralParty;

// Free Camera Rotation's "회전 시점 초기화" / "Reset Angle" button (user-chosen 2026-12-15, plan C: a wheel-button drag turns, a
// button gives the game's angle back without leaving the free view, keeping its place and zoom). The same private native clone
// as Exit Free Camera (FieldCameraReturnUi: Button_ReturnRounded, its title margins, Below and scale), mirrored to the left of
// the turn bar's pin tab, so it ends as far left of the tab as the exit button starts right of it (drafts in
// artifacts/cc/rotate-drafts, button-1x.png). It shows only with the exit button while the view is turned, and a failure here
// trips Free Camera Rotation's breaker.
internal static class FreeCameraResetUi
{
    private static RuntimeObject? _button;
    private static IntPtr _root, _field, _strip;
    private static bool _pressed, _cancelled, _hovered;
    private static Vector2 _pressAt, _titlePadding, _nativeSize, _size, _titleOrigin;
    private static (float X, float Y, float Scale)? _layout;
    private static int _language = -1, _fontRevision = -1, _fontSize = -1;

    internal static void Tick(bool visible)
    {
        try
        {
            var root = GameUi.Root;
            if (!visible || !FreeCameraRotation.Enabled || root == null) { Clear(); return; }
            var logic = RuntimeObject.StaticField(RuntimeObject.FindClass("GameLogic", "GameLogicManager"), "_inst");
            var field = logic?.Get("battle")?.Field("battleInfo")?.Get("ui");
            var strip = field?.Field("com_MapInfo");
            var pin = strip?.Field("btn_ShowMap");
            if (!GameUi.Visible(strip) || pin == null || pin.Get<bool>("isDisposed")) { Clear(); return; }
            var rowHeight = strip!.Get<float>("height");
            if (_root != root.Pointer || _field != field!.Pointer || _strip != strip.Pointer
                || _button?.Get<bool>("isDisposed") == true || _button != null && _button.Get("parent")?.Pointer != root.Pointer)
                Clear();
            if (_button == null)
            {
                // No hit surface under an input that started elsewhere.
                if (Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButton(2)) return;
                _button = NativeUi.Create("Common", "Button_ReturnRounded") ?? throw new TypeLoadException("Common/Button_ReturnRounded");
                _button.Set("visible", false);
                _button.Set("opaque", true);
                _button.Set("sortingOrder", field!.Get<int>("sortingOrder"));
                _button.SetField("changeStateOnClick", false);
                var title = _button.Call("GetChild", "title")!;
                _nativeSize = new Vector2(_button.Get<float>("width"), _button.Get<float>("height"));
                _titlePadding = new Vector2(_nativeSize.x - title.Get<float>("width"), _nativeSize.y - title.Get<float>("height"));
                _titleOrigin = new Vector2(title.Get<float>("xMin"), title.Get<float>("yMin"));
                _button.Call("GetChild", "n48")!.Get("relations")!.Call("Add", _button, 24); // As FieldCameraReturnUi.
                root.Call("AddChild", _button);
                _root = root.Pointer; _field = field!.Pointer; _strip = strip.Pointer;
            }
            var button = _button;
            var titleLabel = button.Call("GetChild", "title")!;
            var fontSize = Math.Max(1, (int)Math.Floor(20 * _nativeSize.y / rowHeight));
            if (_language != ModText.Revision || _fontRevision != ModFont.Revision || _fontSize != fontSize)
            {
                NativeUi.StyleTitle(button, ModText.Text("회전 시점 초기화"), fontSize);
                titleLabel.Set("autoSize", 0);
                _size = new Vector2(Math.Max(_nativeSize.x, titleLabel.Get<float>("textWidth") + _titlePadding.x),
                    Math.Max(_nativeSize.y, titleLabel.Get<float>("textHeight") + _titlePadding.y) + FieldCameraReturnUi.Below);
                titleLabel.Set("autoSize", 3);
                _language = ModText.Revision; _fontRevision = ModFont.Revision; _fontSize = fontSize;
            }
            float buttonWidth = _size.x, buttonHeight = _size.y;
            var left = pin.Get<float>("xMin");
            var top = strip.Call("LocalToRoot", new Vector2(left, 0), root)!.Value<Vector2>();
            var bottom = strip.Call("LocalToRoot", new Vector2(left, rowHeight), root)!.Value<Vector2>();
            var anchorHeight = bottom.y - top.y;
            var end = Math.Min(top.x, bottom.x) - anchorHeight / 2;
            var scale = Math.Min(anchorHeight * 1.25f / (buttonHeight - FieldCameraReturnUi.Below), end / buttonWidth);
            var x = end - buttonWidth * scale;
            var y = Math.Min(top.y, bottom.y);
            if (!float.IsFinite(x) || !float.IsFinite(y) || !float.IsFinite(scale) || scale <= 0 || x < 0 || y < 0
                || y + buttonHeight * scale > root.Get<float>("height") || buttonWidth <= _titlePadding.x || buttonHeight <= _titlePadding.y)
            { Clear(); return; }
            if (_layout != (x, y, scale) || button.Get<float>("width") != buttonWidth || button.Get<float>("height") != buttonHeight)
            {
                if (_pressed) _cancelled = true;
                _layout = (x, y, scale);
                if (button.Get<float>("width") != buttonWidth || button.Get<float>("height") != buttonHeight)
                    button.Call("SetSize", buttonWidth, buttonHeight);
                var buttonScale = scale * (button.Field<bool>("_downScaled") ? button.Field<float>("_downEffectValue") : 1f);
                button.Call("SetScale", buttonScale, buttonScale);
                NativeUi.Position(button, x, y, scale);
                titleLabel.Call("SetSize", buttonWidth - _titlePadding.x, buttonHeight - _titlePadding.y);
                NativeUi.Position(titleLabel, _titleOrigin.x, _titleOrigin.y, 1f);
            }
            button.Set("visible", true);
            if (!Application.isFocused || ModUi.IsOpen || Input.touchCount > 0
                || root.Get<bool>("hasModalWindow") || root.Get<bool>("modalWaiting") || root.Get<bool>("hasAnyPopup")
                || GameUi.LiveDrag() != null)
            { CancelInput(); return; }
            var path = GameUi.PointerPath(refresh: true);
            var topWindow = root.Call("GetTopWindow");
            if (topWindow != null && GameUi.Visible(topWindow) && (topWindow.Get<bool>("modal") || path.Any(hit => hit.Pointer == topWindow.Pointer)))
            { CancelInput(); return; }
            var hit = path.Any(item => item.Pointer == button.Pointer);
            if (hit != _hovered) { NativeUi.Play(button, hit ? "Switchin" : "Switchout"); _hovered = hit; }
            var mouse = Input.mousePosition;
            var pointer = new Vector2(mouse.x, mouse.y);
            if (Input.GetMouseButtonDown(0)) { _pressed = hit; _cancelled = false; _pressAt = pointer; }
            if (!_pressed) return;
            var sensitivity = RuntimeObject.StaticField(RuntimeObject.FindClass("FairyGUI", "UIConfig"), "clickDragSensitivity")!.Value<int>();
            if ((pointer - _pressAt).sqrMagnitude > sensitivity * (float)sensitivity) _cancelled = true;
            if (Input.GetMouseButtonUp(0)) { var activate = hit && !_cancelled; _pressed = false; if (activate) FreeCameraRotation.Reset(); }
            else if (!Input.GetMouseButton(0)) _pressed = false;
        }
        catch (Exception ex) { Compatibility.Block(FreeCameraRotation.Feature, ex, Clear, () => FreeCameraRotation.Clear("breaker")); }
    }

    private static void CancelInput()
    {
        if (_hovered) { NativeUi.Play(_button!, "Switchout"); _hovered = false; }
        if (_pressed) { _cancelled = true; if (!Input.GetMouseButton(0)) _pressed = false; }
    }

    internal static void Clear()
    {
        _pressed = _cancelled = _hovered = false;
        _root = _field = _strip = IntPtr.Zero; _layout = null; _language = _fontRevision = _fontSize = -1;
        if (_button == null) return;
        var button = _button;
        try { if (!button.Get<bool>("isDisposed")) { button.Set("touchable", false); button.Set("visible", false); GameUi.Dispose(button); } }
        finally { if (button.Get<bool>("isDisposed")) _button = null; }
    }
}
