using UnityEngine;

namespace BetterAstralParty;

// Auto Thanks' Delay Range (user-chosen 2026-12-13, drafts in artifacts/cc/thanks-range-drafts): a line in the Random Delay
// row whose native slider bar holds two grips, and, while that line is hovered, a time line under the help text: the
// Thanks ping's 5 s, the send range, and a paper plane flying from the 0 s line (전송 가능) to a random point in the range.
internal static partial class ModUi
{
    private const string RangeAction = "AutoThanksRange";
    // The native bar is the pink span between the grips: its x at 0 s and its whole width in slider units. The native grip
    // is hidden; two copies of it, and two faint ones at the defaults, sit where it would at each value (AddDefaultMark).
    private static float _rangeBarX, _rangeWidth, _rangeGripX, _rangeGripY;
    private static readonly RuntimeObject?[] RangeGrips = new RuntimeObject?[2], RangeHelpGrips = new RuntimeObject?[2];
    private static (int Lo, int Hi) _rangeShown = (-1, -1);
    private static int? _rangeGrip;
    // The held grip's value over it while a press lasts (round 7's 2, user-chosen 2026-12-13), in the list over the rows.
    private static RuntimeObject? _rangeCapsule, _rangeCapsuleFill, _rangeCapsuleText;
    private static int _rangeCapsuleTenths;
    private const float RangeNearPixels = 8f; // About half a grip on screen: a press this close drags the grip from where it is.

    private static (int Lo, int Hi) RangeTenths()
    {
        var (lo, hi) = AutoThanksUi.Range(Plugin.AutoThanksMinDelay.Value, Plugin.AutoThanksMaxDelay.Value);
        return ((int)MathF.Round(lo * 10), (int)MathF.Round(hi * 10));
    }

    // Called once the new slider shows its whole value, so the bar is full and the native grip at its end.
    private static void SetupRange(RuntimeObject slider)
    {
        slider.SetField("changeOnClick", false);
        var bar = slider.Field("_barObjectH") ?? throw new MissingFieldException("GSlider", "_barObjectH");
        var grip = slider.Field("_gripObject") ?? throw new MissingFieldException("GSlider", "_gripObject");
        _rangeBarX = bar.Get<float>("x");
        _rangeWidth = bar.Get<float>("width");
        _rangeGripX = grip.Get<float>("x") - _rangeWidth;
        _rangeGripY = grip.Get<float>("y");
        grip.Set("visible", false);
        var index = slider.Call("GetChildIndex", grip)!.Value<int>();
        foreach (var fallback in new[] { ThanksRangePlan.DefaultLo, ThanksRangePlan.DefaultHi })
        {
            var mark = NativeUi.Create("Setting", "Setting_Com_Slider_grip")!;
            mark.Set("touchable", false);
            mark.Set("alpha", DefaultMarkAlpha);
            mark.Call("SetXY", RangeGripX(fallback), _rangeGripY);
            slider.Call("AddChildAt", mark, index);
        }
        for (var i = 0; i < 2; i++)
        {
            // Touchable, as the native grip is: a press on a star's half past the bar's end still reaches the slider.
            var copy = NativeUi.Create("Setting", "Setting_Com_Slider_grip")!;
            slider.Call("AddChild", copy);
            RangeGrips[i] = copy;
        }
        AddRangeHelpGrips();
        GameUi.Dispose(_rangeCapsule);
        _rangeCapsule = NativeUi.Component(_settingsContent!, 58, 24);
        _rangeCapsule.Set("touchable", false);
        _rangeCapsule.Set("visible", false);
        _rangeCapsuleFill = Shape(_rangeCapsule, 0, 0, 58, 24, RowCream, 12, 12, 12, 12, 2f, Color.black);
        _rangeCapsuleText = NativeUi.Label(_rangeCapsule, "", 0, 0, 58, 24, 15);
        _rangeCapsuleText.Set("singleLine", true);
        GameUi.StyleText(_rangeCapsuleText, 15, align: 1);
        Plain(_rangeCapsuleText);
        _rangeCapsuleText.Set("verticalAlign", 1);
        _rangeCapsuleText.Set("autoSize", 0);
        _rangeCapsuleTenths = -1;
        var (lo, hi) = RangeTenths();
        PlaceRange(slider, lo, hi); // At once, so the whole bar never shows for a frame.
    }

    // The help box's small grips come from the same Setting package, which is only sure to be loaded once a slider is
    // made (TickSlider waits for it), so they are made here, again whenever the slider is.
    private static void AddRangeHelpGrips()
    {
        for (var i = 0; i < 2; i++) { GameUi.Dispose(RangeHelpGrips[i]); RangeHelpGrips[i] = null; }
        if (_rangeHelp == null) return;
        try
        {
            for (var i = 0; i < 2; i++)
            {
                var grip = NativeUi.Create("Setting", "Setting_Com_Slider_grip")!;
                grip.Call("SetScale", 0.178f, 0.178f); // 0.72 of the settings rows' grips, as drawn.
                grip.Call("SetPivot", 0.5f, 0.5f, true);
                grip.Set("touchable", false);
                _rangeHelp.Call("AddChildAt", grip, _rangeHelp.Call("GetChildIndex", _rangePlane)!.Value<int>()); // Under the plane.
                RangeHelpGrips[i] = grip;
            }
            if (_helpAction == RangeAction) ShowRangeHelp(true);
        }
        catch (Exception ex) { DropRangeHelp(ex); }
    }

    private static float RangeGripX(int tenths) => _rangeGripX + tenths * _rangeWidth / ThanksRangePlan.Steps;

    private static void PlaceRange(RuntimeObject slider, int lo, int hi)
    {
        var bar = slider.Field("_barObjectH")!;
        bar.Set("x", _rangeBarX + lo * _rangeWidth / ThanksRangePlan.Steps);
        bar.Set("width", (hi - lo) * _rangeWidth / ThanksRangePlan.Steps);
        bar.Set("visible", hi > lo);
        RangeGrips[0]!.Call("SetXY", RangeGripX(lo), _rangeGripY);
        RangeGrips[1]!.Call("SetXY", RangeGripX(hi), _rangeGripY);
        _rangeShown = (lo, hi);
        Labels[RangeAction + "Value"].Set("text", ModText.ThanksRangeValue(lo, hi));
        if (_helpAction == RangeAction) ShowRangeHelp(true);
    }

    // A press on the bar takes the grip on its side (stacked grips: the side the pointer then moves to), jumps it there
    // unless it was pressed, and drags it with the pointer; arrow keys step the grip on the pointer's side while the line
    // is hovered. The file is written once the press ends (FlushSliderSave), as for the other sliders.
    private static void TickRange(RuntimeObject slider)
    {
        var (lo, hi) = RangeTenths();
        if (_rangeShown != (lo, hi)) PlaceRange(slider, lo, hi);
        var left = slider.Call("LocalToGlobal", new Vector2(_rangeBarX, 0))!.Value<Vector2>().x;
        var pixels = slider.Call("LocalToGlobal", new Vector2(_rangeBarX + _rangeWidth, 0))!.Value<Vector2>().x - left;
        if (pixels <= 0) return;
        float perPixel = ThanksRangePlan.Steps / pixels, x = TouchX(), at = (x - left) * perPixel, near = RangeNearPixels * perPixel, snap = DefaultSnapPixels * perPixel;
        if (Input.GetMouseButtonDown(0))
        {
            if (slider.Get<bool>("touchable") && GameUi.PointerPath(hitTest: true).Any(item => item.Pointer == slider.Pointer))
            {
                _dragSlider = slider.Pointer;
                _dragX = x;
                HoldScroll();
                _rangeGrip = ThanksRangePlan.Grip(at, lo, hi, near);
                _dragStart = ThanksRangePlan.Start(_rangeGrip, at, lo, hi, near);
                if (_rangeGrip is { } grip)
                {
                    SetRange(slider, ThanksRangePlan.Move(grip, (float)_dragStart, lo, hi, snap), lo, hi);
                    ShowRangeCapsule(slider, grip);
                }
            }
            return;
        }
        if (!Input.GetMouseButton(0)) _dragSlider = IntPtr.Zero;
        if (_dragSlider == slider.Pointer)
        {
            var move = (x - _dragX) * perPixel;
            if (_rangeGrip == null)
            {
                if (Math.Abs(x - _dragX) < 2f) return;
                _rangeGrip = ThanksRangePlan.Follow(move);
            }
            SetRange(slider, ThanksRangePlan.Move(_rangeGrip.Value, (float)_dragStart + move, lo, hi, snap), lo, hi);
            ShowRangeCapsule(slider, _rangeGrip.Value);
            return;
        }
        _rangeCapsule?.Set("visible", false);
        var leftKey = Input.GetKey(KeyCode.LeftArrow);
        if (leftKey == Input.GetKey(KeyCode.RightArrow) || _dragSlider != IntPtr.Zero || !slider.Get<bool>("touchable") || Typing()) return;
        var pressed = Input.GetKeyDown(leftKey ? KeyCode.LeftArrow : KeyCode.RightArrow);
        if (!pressed && Time.unscaledTime < _nudgeAt) return;
        var area = SliderAreas.GetValueOrDefault(RangeAction)?.Pointer ?? IntPtr.Zero;
        if (GameUi.PointerPath(hitTest: true).All(item => item.Pointer != slider.Pointer && item.Pointer != area)) return;
        _nudgeAt = Time.unscaledTime + (pressed ? 0.4f : 0.05f);
        SetRange(slider, ThanksRangePlan.Nudge(at, lo, hi, near, leftKey), lo, hi);
    }

    // The capsule sits 15 over the held grip's centre, as wide as its value and 9 more on each side.
    private static void ShowRangeCapsule(RuntimeObject slider, int grip)
    {
        if (_rangeCapsule == null) return;
        var tenths = grip == 0 ? _rangeShown.Lo : _rangeShown.Hi;
        if (_rangeCapsuleTenths != tenths)
        {
            _rangeCapsuleTenths = tenths;
            _rangeCapsuleText!.Set("text", ModText.ThanksRangeValue(tenths, tenths));
            var width = _rangeCapsuleText.Get<float>("textWidth") + 18;
            foreach (var part in new[] { _rangeCapsule, _rangeCapsuleFill!, _rangeCapsuleText }) part.Call("SetSize", width, 24f);
        }
        var copy = RangeGrips[grip]!;
        var centre = slider.Call("LocalToGlobal", new Vector2(copy.Get<float>("x") + copy.Get<float>("width") / 2, copy.Get<float>("y") + copy.Get<float>("height") / 2))!.Value<Vector2>();
        var local = _settingsContent!.Call("GlobalToLocal", centre)!.Value<Vector2>();
        _rangeCapsule.Call("SetXY", MenuLayout.TextLeft(local.x, _rangeCapsule.Get<float>("width")), MathF.Round(local.y) - 39f);
        _rangeCapsule.Set("visible", true);
    }

    private static void SetRange(RuntimeObject slider, (int Lo, int Hi) next, int lo, int hi)
    {
        if (next == (lo, hi)) return;
        DeferSliderSave();
        Plugin.AutoThanksMinDelay.Value = next.Lo / 10f;
        Plugin.AutoThanksMaxDelay.Value = next.Hi / 10f;
        _changedAt = Time.unscaledTime;
        PlaceRange(slider, next.Lo, next.Hi);
    }

    // The help box's time line (draft 다 with the paper plane, r5-파.gif, round 6's 나 ends and round 7's two-line body,
    // user-chosen 2026-12-13), in help box units: the body above 160 (two lines of the game's 22 size), the ends' words at
    // 168, the ping lane at 200, the send lane at 248 and the seconds at 278, from past the longer lane name to 330;
    // dashed lines drop from the words through the lanes at 0 s (grey) and 5 s (red).
    private const float HeadLine = 168, PingLane = 200, SendLane = 248, SecondsLine = 278, RangeEnd = 330, PlaneSize = 26;
    private static readonly Color RangePink = new(1f, 0.176f, 0.553f), RangeText = new(0.431f, 0.408f, 0.361f), PlaneFold = new(0.808f, 0.769f, 0.698f),
        RangeDeadline = new(0.784f, 0.235f, 0.235f);
    private static RuntimeObject? _rangeHelp, _rangeSpan, _rangeMark, _rangePlane;
    private static float _rangeStart, _rangeHelpAt, _rangeFrom, _rangeTo, _rangeLast;
    private static int _rangeFlight;
    private static readonly System.Random RangeRandom = new();
    private static float RangeAt(float seconds) => ThanksRangePlan.At(seconds, _rangeStart, RangeEnd);

    private static void CreateRangeHelp(RuntimeObject helpArea)
    {
        _rangeHelp = NativeUi.Component(helpArea, 360, MenuLayout.HelpHeight);
        _rangeHelp.Set("touchable", false);
        _rangeHelp.Set("visible", false);
        var widest = 0f;
        foreach (var (name, lane) in new[] { ("감사 핑 범위", PingLane), ("자동 전송 범위", SendLane) })
        {
            var label = NativeUi.Label(_rangeHelp, ModText.Text(name), 18, lane - 12, 150, 24, 15);
            label.Set("singleLine", true);
            GameUi.StyleText(label, 15, align: 0);
            Plain(label);
            label.Set("verticalAlign", 1);
            label.Set("autoSize", 0); // Its whole width, as the slider names measure theirs.
            widest = Math.Max(widest, label.Get<float>("textWidth"));
        }
        _rangeStart = Math.Min(18 + widest + 12, 170);
        // 전송 가능 at 0 s and 전송 마감 at 5 s with 시간 → between them, and the two dashed lines under them, behind the lanes.
        var start = HeadLabel(ModText.ThanksRangeEnd(false), _rangeStart - 6, 0, RangeText);
        var end = HeadLabel(ModText.ThanksRangeEnd(true), RangeAt(5) + 12 - 140, 2, RangeDeadline);
        var time = HeadLabel(ModText.ThanksRangeTime, 0, 0, RangeText);
        float startEnd = _rangeStart - 6 + start.Get<float>("textWidth"), endStart = RangeAt(5) + 12 - end.Get<float>("textWidth");
        float timeWidth = time.Get<float>("textWidth"), timeX = MenuLayout.TextLeft((startEnd + endStart) / 2, timeWidth + 21);
        time.Call("SetXY", timeX, HeadLine - 9);
        Arrow(_rangeHelp, 16, false, RangeText).Call("SetXY", timeX + timeWidth + 5, HeadLine - 5);
        foreach (var (x, color) in new[] { (_rangeStart, RangeText), (RangeAt(5), RangeDeadline) })
            for (var y = HeadLine + 12; y < SendLane + 24; y += 7)
                Shape(_rangeHelp, x - 0.5f, y, 1, Math.Min(4, SendLane + 24 - y), color, 0, 0, 0, 0);
        Shape(_rangeHelp, _rangeStart, PingLane - 7, RangeAt(5) - _rangeStart, 14, ChildOn, 7, 7, 7, 7, 1.5f, Color.black);
        Shape(_rangeHelp, _rangeStart, SendLane - 1, RangeAt(AutoThanksUi.MaxWait) - _rangeStart, 2, Divider, 1, 1, 1, 1);
        _rangeSpan = Shape(_rangeHelp, _rangeStart, SendLane - 7, 14, 14, RangePink, 7, 7, 7, 7);
        for (var second = 0; second <= 5; second++)
        {
            Shape(_rangeHelp, RangeAt(second) - 0.5f, SecondsLine - 5, 1, 4, RangeText, 0, 0, 0, 0);
            var label = NativeUi.Label(_rangeHelp, ModText.ThanksRangeSecond(second), MenuLayout.TextLeft(RangeAt(second), 40), SecondsLine, 40, 18, 13);
            label.Set("singleLine", true);
            GameUi.StyleText(label, 13, align: 1);
            Plain(label, RangeText);
        }
        _rangeMark = Shape(_rangeHelp, 0, SendLane - 11, 8, 22, Color.white, 3, 3, 3, 3, 1.3f, Color.black);
        // The small grips join under the plane once the Setting package is loaded (AddRangeHelpGrips).
        // The plane, pointing right in a 26-unit box: a black outline, white wings, and the fold in tan with its own edge.
        _rangePlane = NativeUi.Component(_rangeHelp, PlaneSize, PlaneSize);
        _rangePlane.Call("SetPivot", 0.5f, 0.5f, true);
        _rangePlane.Set("touchable", false);
        const int mask = 64;
        const float unit = mask / PlaneSize;
        (float X, float Y)[] Points(params (float X, float Y)[] points) => points.Select(point => (point.X * unit, point.Y * unit)).ToArray();
        var wings = Points((2, 4), (24, 13), (3, 22), (7.5f, 13));
        var fold = Points((7.5f, 13), (24, 13), (10, 19));
        foreach (var (key, points, grow, color) in new[]
                 {
                     ("plane.edge", wings, 1.6f * unit, Color.black), ("plane.wings", wings, 0f, Color.white),
                     ("plane.foldEdge", fold, 0.65f * unit, Color.black), ("plane.fold", fold, 0f, PlaneFold)
                 })
        {
            var layer = SmoothShape.MaskImage(key, mask, () => ShapeRaster.Polygon(mask, points, grow));
            if (layer == null) break; // Smooth shapes failed: the time line without its plane.
            _rangePlane.Call("AddChild", layer);
            layer.Call("SetSize", PlaneSize, PlaneSize);
            layer.Set("color", color);
        }
    }

    // One line of the ends' words, 140 wide, measured at its whole width.
    private static RuntimeObject HeadLabel(string text, float x, int align, Color color)
    {
        var label = NativeUi.Label(_rangeHelp!, text, x, HeadLine - 9, 140, 18, 13);
        label.Set("singleLine", true);
        GameUi.StyleText(label, 13, align: align);
        Plain(label, color);
        label.Set("autoSize", 0);
        return label;
    }

    // Shows the time line under the help text, or puts the body's full height back; the body follows the saved range. A
    // failure here drops only the time line: the row and the help text stay.
    private static void ShowRangeHelp(bool show)
    {
        try { PlaceRangeHelp(show); }
        catch (Exception ex) { DropRangeHelp(ex); }
    }

    private static void DropRangeHelp(Exception ex)
    {
        Plugin.Diagnostics.Error("ThanksRangeHelp", ex);
        GameUi.Dispose(_rangeHelp);
        _rangeHelp = null;
        _helpViewport?.Call("SetSize", 324f, MenuLayout.HelpHeight - 96f);
    }

    private static void PlaceRangeHelp(bool show)
    {
        if (_rangeHelp == null) show = false;
        else
        {
            if (show && !_rangeHelp.Get<bool>("visible")) { _rangeHelpAt = Time.unscaledTime; _rangeFlight = -1; _rangeTo = _rangeLast = float.NaN; }
            _rangeHelp.Set("visible", show);
        }
        _helpViewport!.Call("SetSize", 324f, show ? PictureTextHeight : MenuLayout.HelpHeight - 96f);
        if (!show) return;
        var (lo, hi) = RangeTenths();
        var label = Labels["HelpBody"];
        label.Set("text", ModText.ThanksRangeHelp(lo, hi));
        _helpOverflow = Math.Max(0, label.Get<float>("textHeight") - _helpViewport.Get<float>("height"));
        float from = RangeAt(lo / 10f), to = RangeAt(hi / 10f), width = Math.Max(14f, to - from);
        _rangeSpan!.Call("SetXY", (from + to - width) / 2, SendLane - 7);
        _rangeSpan.Call("SetSize", width, 14f);
        RangeHelpGrips[0]?.Call("SetXY", from, SendLane);
        RangeHelpGrips[1]?.Call("SetXY", to, SendLane);
    }

    // One flight per 1.5 s, each to a new random point of the current range; the mark shows where the last one landed.
    private static void AnimateRangeHelp()
    {
        if (_rangeHelp == null) return;
        try { FlyRangeHelp(); }
        catch (Exception ex) { DropRangeHelp(ex); }
    }

    private static void FlyRangeHelp()
    {
        if (!_rangeHelp!.Get<bool>("visible")) return;
        var time = Time.unscaledTime - _rangeHelpAt;
        var flight = (int)(time / ThanksRangePlan.Cycle);
        var u = time - flight * ThanksRangePlan.Cycle;
        if (flight != _rangeFlight)
        {
            var (lo, hi) = RangeTenths();
            _rangeFlight = flight;
            _rangeLast = _rangeTo;
            _rangeFrom = RangeAt(0); // From the 전송 가능 line, as the wait counts from the ping (user-decided 2026-12-13).
            _rangeTo = RangeAt((lo + (float)RangeRandom.NextDouble() * (hi - lo)) / 10f);
        }
        var plane = ThanksRangePlan.Fly(u, _rangeFrom, _rangeTo);
        _rangePlane!.Call("SetXY", plane.X, SendLane - 14 + plane.Lift);
        _rangePlane.Set("rotation", plane.Rotation);
        _rangePlane.Call("SetScale", plane.Scale, plane.Scale);
        _rangePlane.Set("alpha", plane.Alpha);
        var (current, alpha) = ThanksRangePlan.Mark(u);
        var markX = current ? _rangeTo : _rangeLast;
        _rangeMark!.Set("visible", !float.IsNaN(markX) && alpha > 0);
        if (float.IsNaN(markX)) return;
        _rangeMark.Call("SetXY", markX - 4, SendLane - 11);
        _rangeMark.Set("alpha", alpha);
    }
}
