using UnityEngine;

namespace BetterAstralParty;

// Card Advice's capsule: [lead] word now ▶ main ▶ (best), the last figure in a dashed pill, which stands for the cards in a
// dashed outline (user-chosen 2026-12-23, draft 나 of artifacts/cc/card-combo-drafts, modes.py). The settings window's pictures
// show the same capsule, smaller.
internal sealed class PlanCapsule
{
    internal const int Lead = 0, Word = 1, Now = 2, Main = 3, Best = 4;
    private const float Height = CardPlanLayout.CapsuleHeight, Gap = 10, Arrow = 14, PillWidth = 88, PillHeight = 40;
    private static readonly Color Ink = new(20 / 255f, 18 / 255f, 16 / 255f, 1f), Grey = new(120 / 255f, 110 / 255f, 96 / 255f, 1f), Pale = new(1f, 238 / 255f, 120 / 255f, 1f);

    internal readonly RuntimeObject Root;
    private readonly NativeUi.Surface _body;
    private readonly RuntimeObject _flash, _pill;
    private readonly RuntimeObject?[] _arrows = new RuntimeObject?[2];
    private readonly RuntimeObject[] _labels = new RuntimeObject[5];
    private readonly string[] _texts = { "", "", "", "", "" };
    private readonly float[] _widths = new float[5];
    private readonly bool _fixed;
    private (float Width, float Fold, float Open)? _laid;
    private Color? _color;

    // Its middle is Root's own point. fixedOpacity: off the battle, it does not follow the background opacity.
    internal PlanCapsule(RuntimeObject parent, bool fixedOpacity = false)
    {
        _fixed = fixedOpacity;
        Root = NativeUi.Component(parent, 0, 0);
        Root.Set("touchable", false); Root.Set("fairyBatching", true); // A batch of its own, so no cord comes over it (as in CardDiceUi).
        _flash = SmoothShape.Create(Root, -50, -Height / 2 - 6, 100, Height + 12, new(0f, 0f, 0f, 0f), Height / 2 + 6, Height / 2 + 6, Height / 2 + 6, Height / 2 + 6, 7f, new(1f, 226 / 255f, 0f, 1f));
        _flash.Set("alpha", 0f);
        _body = new NativeUi.Surface(Root, 100, Height, fixedOpacity);
        _pill = NativeUi.Component(Root, PillWidth, PillHeight);
        SmoothShape.Create(_pill, 0, 0, PillWidth, PillHeight, Pale, PillHeight / 2, PillHeight / 2, PillHeight / 2, PillHeight / 2);
        const int size = (int)(PillWidth + 8) * ShapeRaster.Density;
        var edge = SmoothShape.MaskImage("cardPlan.pill", size, () => ShapeRaster.Dashed(size, (PillWidth / 2 - 1.3f) * ShapeRaster.Density, (PillHeight / 2 - 1.3f) * ShapeRaster.Density, (PillHeight / 2 - 1.3f) * ShapeRaster.Density,
            9 * ShapeRaster.Density, 6.5f * ShapeRaster.Density, (2.6f * ShapeRaster.Density, 0, 1, 1, 1), (0, 0, 1, 1, 1)));
        if (edge != null)
        {
            _pill.Call("AddChild", edge);
            edge.Call("SetSize", PillWidth + 8, PillWidth + 8);
            edge.Call("SetXY", -4f, (PillHeight - PillWidth) / 2 - 4);
            edge.Set("color", Ink);
        }
        for (var i = 0; i < _labels.Length; i++)
        {
            var text = i switch { Word or Best => 26, Main => 34, _ => 22 };
            _labels[i] = NoteUi.Text(Root, "", 0, -40 - NoteUi.CentreLift * text, 300, 80, text, i is Lead or Now ? Grey : Ink);
            _labels[i].Set("singleLine", true);
        }
        for (var i = 0; i < _arrows.Length; i++)
        {
            _arrows[i] = SmoothShape.MaskImage("cardPlan.arrow", 40, () => ShapeRaster.Polygon(40, new (float, float)[] { (6, 2), (34, 20), (6, 38) }, 0));
            if (_arrows[i] is not { } arrow) continue;
            Root.Call("AddChild", arrow); arrow.Call("SetSize", 20f, 20f); arrow.Set("color", Grey);
        }
    }

    internal void Write(int label, string text)
    {
        if (_texts[label] == text) return;
        _texts[label] = text;
        _labels[label].Set("text", text);
        _widths[label] = text.Length == 0 ? 0 : _labels[label].Get<float>("textWidth") - 4; // Without the field's 2-unit gutter on each side.
        _laid = null;
    }

    // The colour of the figures the cards lead to.
    internal void Paint(Color color)
    {
        if (_color == color) return;
        _color = color;
        foreach (var label in new[] { Main, Best })
        {
            var format = _labels[label].Get("textFormat")!;
            format.SetField("color", color);
            _labels[label].Set("textFormat", format);
        }
    }

    internal void Glow(float alpha) => _flash.Set("alpha", alpha);
    internal void Refresh() { if (!_fixed) _body.Refresh(); }

    // fold: how far the present figure and its arrow are gone (nothing to compare with, or the plan was followed to its end);
    // open: how far the pill is out.
    internal float Width(float fold, float open) => 44 - 10 * open + LeadWidth + _widths[Word] + Gap + Middle * (1 - fold) + _widths[Main] + Tail * open;
    private float LeadWidth => _widths[Lead] > 0 ? _widths[Lead] + Gap : 0;
    private float Middle => _widths[Now] + Arrow + 2 * Gap;
    private const float Tail = Arrow + 2 * Gap + PillWidth;

    internal void LayOut(float fold, float open)
    {
        var width = Width(fold, open);
        if (_laid is { } laid && laid == (width, fold, open)) return;
        _laid = (width, fold, open);
        _body.Resize(width, Height);
        _body.Graph.Call("SetXY", -width / 2, -Height / 2);
        _flash.Call("SetSize", width + 12, Height + 12);
        _flash.Call("SetXY", -width / 2 - 6, -Height / 2 - 6);
        void Put(int label, float at, float alpha) { _labels[label].Call("SetXY", at - 2, _labels[label].Get<float>("y")); _labels[label].Set("alpha", alpha); }
        void Point(int arrow, float at, float alpha) { _arrows[arrow]?.Call("SetXY", at - 3, -10f); _arrows[arrow]?.Set("alpha", alpha); }
        float x = -width / 2 + 22, there = 1 - Math.Min(1f, fold * 1.6f), out_ = Math.Max(0f, open * 2.5f - 1.5f);
        Put(Lead, x, 1); x += LeadWidth;
        Put(Word, x, 1); x += _widths[Word] + Gap;
        Put(Now, x, there); Point(0, x + _widths[Now] + Gap, there); x += Middle * (1 - fold);
        Put(Main, x, 1);
        x = width / 2 - 12 - PillWidth; // At the right end, so that it stays inside while the capsule grows.
        Point(1, x - Gap - Arrow, out_);
        _pill.Call("SetXY", x, -PillHeight / 2); _pill.Set("alpha", out_);
        Put(Best, x + (PillWidth - _widths[Best]) / 2, out_);
    }
}
