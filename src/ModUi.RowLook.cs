using UnityEngine;

namespace BetterAstralParty;

// How a settings row looks when it is no ordinary setting (user-chosen 2026-12-25, snapped.png of
// artifacts/cc/optimization-row-drafts): Closed, its feature failed: grey, the words 사용 불가 and its own control (switch,
// choice, slider, check) broken in red; Active, a line of 성능 that only says something is at work: green, with a check. Neither takes a click.
internal static partial class ModUi
{
    private enum RowLook { Plain, Closed, Active }
    private static readonly Color ClosedLine = new(168 / 255f, 160 / 255f, 146 / 255f), ClosedName = new(120 / 255f, 112 / 255f, 100 / 255f), ClosedWord = new(170 / 255f, 34 / 255f, 40 / 255f),
        ActiveFill = new(248 / 255f, 254 / 255f, 246 / 255f), ActiveHover = new(222 / 255f, 243 / 255f, 216 / 255f), ActiveGreen = new(24 / 255f, 148 / 255f, 72 / 255f), ActiveWord = new(16 / 255f, 112 / 255f, 54 / 255f);

    private static bool Inert(IntPtr button) => SettingRows.TryGetValue(button, out var row) && row.Look != RowLook.Plain;

    private static (Color Fill, Color Line) RowColors(SettingRow row, bool on, bool hot) => row.Look switch
    {
        RowLook.Closed => (TopOff, ClosedLine),
        RowLook.Active => (hot ? ActiveHover : ActiveFill, ActiveGreen),
        _ when row.GitHub => (hot ? IssueFaceHover : IssueFace, row.LineColor),
        _ => (hot ? Color.Lerp(row.Top ? on ? TopOn : TopOff : row.Base, RowOn, 0.15f) : row.Top ? on ? TopOn : TopOff : row.Base, row.LineColor)
    };

    // The name at the left, the words and the control's picture at the right. A name and words too long for the row share what
    // room there is at one size, instead of the name alone shrinking.
    private static void LayLook(SettingRow row, string action, RowLook look, string words)
    {
        var button = row.Button;
        var name = button.Call("GetChild", "title")!;
        float width = button.Get<float>("width"), height = button.Get<float>("height"), left = MenuLayout.TextX(action);
        var track = MenuLayout.TrackSize(action);
        float scale = track.Height / 32, inset = MenuLayout.TrackInset(action);
        var control = MenuLayout.IsStatus(action) ? ShapeRaster.Control.Check : MenuLayout.IsSlider(action) ? ShapeRaster.Control.Bar
            : MenuLayout.IsDropdown(action) ? ShapeRaster.Control.Disc : ShapeRaster.Control.Switch;
        row.NameInk ??= Ink(name); row.WordInk ??= Ink(row.Value);
        if (row.Value.Get("text")?.String() != words) row.Value.Set("text", words);
        // What stands left of the words, and where the words end.
        var beside = control switch { ShapeRaster.Control.Check => 42f, ShapeRaster.Control.Bar => 36 + 120 * scale, _ => 8f };
        var end = width - control switch
        {
            ShapeRaster.Control.Switch when MenuLayout.InlineButtons.Any(inline => inline.Row == action) => inset + track.Width + 2 * InlineGap + InlineSize,
            ShapeRaster.Control.Switch => inset + track.Width + MathF.Round(6 + 6 * scale),
            ShapeRaster.Control.Disc => 48,
            _ => 16
        };
        float nameWidth = FullWidth(name) + 2, wordWidth = FullWidth(row.Value) + 2, share = Math.Min(1, (end - left - beside) / (nameWidth + wordWidth));
        name.Call("SetXY", left, 0f); name.Call("SetSize", nameWidth * share, height);
        wordWidth *= share;
        row.Value.Call("SetXY", end - wordWidth, 0f); row.Value.Call("SetSize", wordWidth, height);
        Plain(name, look == RowLook.Closed ? ClosedName : row.NameInk); Plain(row.Value, look == RowLook.Closed ? ClosedWord : ActiveWord);
        var middle = control switch
        {
            ShapeRaster.Control.Check => end - wordWidth - 17, // The words start a gutter in from their label.
            ShapeRaster.Control.Bar => end - wordWidth - 24 - 60 * scale,
            ShapeRaster.Control.Disc => width - 29,
            _ => width - inset - track.Width / 2
        };
        ShowMark(row, control, look, middle, height / 2, control == ShapeRaster.Control.Check ? 1 : scale);
    }

    // In a component of its own: a native button turns its image children white while it is pressed.
    private static void ShowMark(SettingRow row, ShapeRaster.Control control, RowLook look, float x, float y, float scale)
    {
        var whole = look == RowLook.Active;
        if (row.Mark == null || row.MarkWhole != whole)
        {
            GameUi.Dispose(row.Mark); row.Mark = null;
            var square = ShapeRaster.SnapSize(control);
            // Without Smooth Shapes the words stand alone.
            if (SmoothShape.MaskImage("settings.control." + control + (whole ? ".whole" : ""), (int)(square * ShapeRaster.Density), () => ShapeRaster.Snap(control, whole)) is not { } image) return;
            row.Mark = NativeUi.Component(row.Button, 0, 0);
            row.Mark.Set("touchable", false);
            row.Mark.Call("AddChild", image);
            image.Call("SetSize", square, square);
            image.Call("SetXY", -square / 2, -square / 2);
            row.MarkWhole = whole;
        }
        row.Mark.Call("SetScale", scale, scale);
        row.Mark.Call("SetXY", x, y);
        row.Mark.Set("visible", true);
    }

    // Back to an ordinary row; RowText lays the name and value out again.
    private static void ClearLook(SettingRow row)
    {
        row.Mark?.Set("visible", false);
        if (row.NameInk is { } name) Plain(row.Button.Call("GetChild", "title")!, name);
        if (row.WordInk is { } word) Plain(row.Value, word);
    }

    private static Color Ink(RuntimeObject label) => label.Get("textFormat")!.Field<Color>("color");

    private static float FullWidth(RuntimeObject label)
    {
        label.Set("autoSize", 0);
        var width = label.Get<float>("textWidth");
        label.Set("autoSize", 3);
        return width;
    }
}
