using UnityEngine;

namespace BetterAstralParty;

// What Skill Check Before Moving shows, without a word (user-chosen 2026-12-16, draft r3 of artifacts/cc/skill-check-drafts):
// the skill button swells in the game's own yellow highlight (image_Hover, its ping mark) with a wave leaving it and an arrow
// bouncing over it, and a rim of two halves around 이동 has one half lit; rolling lights the other. Everything lies under the
// two buttons in the hand panel and takes no input; only the skill button's scale and pivot are the game's, given back on Clear.
internal static class SkillCheckArt
{
    private static readonly Color Yellow = new(1f, .84f, .25f, 1f), Wave = new(1f, .89f, .31f, 1f), Grey = new(.38f, .38f, .38f, 1f), Clear0 = new(0f, 0f, 0f, 0f);
    // The skill button is 150 x 62; the middle of 이동's disc, 100 in radius, measured in its art (圆按钮底 at -14, -12).
    private const float SkillWidth = 150, SkillHeight = 62, MoveX = 107, MoveY = 109, Disc = 100;
    private const float RimHalf = 114, ArrowHalf = 36, WaveGrow = 7, Period = 1.2f, FadeOut = .22f, RimOut = .25f;

    private static RuntimeObject? _holder, _atSkill, _atMove, _arrow, _skill;
    private static readonly List<RuntimeObject> Waves = new(), Rings = new(), Lit = new();
    private static (float ScaleX, float ScaleY, float PivotX, float PivotY, bool Anchor) _native;

    internal static float Out(bool rolled) => rolled ? FadeOut + RimOut : FadeOut;

    // t: seconds since the asking press; gone: seconds since it ended, negative before.
    internal static void Draw(RuntimeObject ui, RuntimeObject move, RuntimeObject skill, float t, float gone, bool rolled)
    {
        if (_holder == null) Build(ui, move, skill);
        _atSkill!.Call("SetXY", skill.Get<float>("x") + SkillWidth / 2, skill.Get<float>("y") + SkillHeight / 2);
        _atMove!.Call("SetXY", move.Get<float>("x") + MoveX, move.Get<float>("y") + MoveY);

        var on = Ease(t / .15f) * (gone < 0 ? 1 : Math.Clamp(1 - gone / FadeOut, 0, 1));
        var beat = MathF.Cos(t * 2 * MathF.PI / Period);
        var scale = 1 + on * (.05f + .03f * beat + Math.Max(-.04f, .16f * MathF.Exp(-6 * t) * MathF.Cos(16 * t)));
        _skill!.Call("SetScale", _native.ScaleX * scale, _native.ScaleY * scale);
        for (var i = 0; i < Rings.Count; i++) { Rings[i].Call("SetScale", scale, scale); Rings[i].Set("alpha", on * (i == 0 ? 1f : .8f)); }
        for (var i = 0; i < Waves.Count; i++)
        {
            var phase = (t / Period + i * .5f) % 1;
            var grow = 2 * (WaveGrow + 11 * Ease(phase));
            Waves[i].Call("SetScale", (SkillWidth + grow) / (SkillWidth + 2 * WaveGrow), (SkillHeight + grow) / (SkillHeight + 2 * WaveGrow));
            Waves[i].Set("alpha", on * (1 - phase));
        }
        _arrow!.Call("SetXY", 0f, -80 - 9 * Math.Abs(MathF.Sin(t * 2 * MathF.PI / Period)));
        _arrow.Set("alpha", on);

        // The rim outlasts the rest when it fills up.
        _atMove.Set("alpha", !rolled ? on : Math.Clamp(1 - (gone - FadeOut) / RimOut, 0, 1));
        for (var i = 0; i < Lit.Count; i++)
        {
            var part = i == 0 ? Ease(t / .3f) : rolled ? Ease(gone / .18f) : 0;
            Lit[i].Set("visible", part > 0);
            Lit[i].Set("fillAmount", part / 2);
        }
    }

    private static void Build(RuntimeObject ui, RuntimeObject move, RuntimeObject skill)
    {
        _holder = RuntimeObject.New(RuntimeObject.FindClass("FairyGUI", "GComponent"));
        _holder.Set("touchable", false);
        ui.Call("AddChildAt", _holder, Math.Min(ui.IndexOfChild(move), ui.IndexOfChild(skill)));
        _atSkill = NativeUi.Component(_holder, 0, 0);
        _atMove = NativeUi.Component(_holder, 0, 0);
        for (var i = 0; i < 2; i++)
        {
            float w = SkillWidth + 2 * WaveGrow, h = SkillHeight + 2 * WaveGrow;
            Waves.Add(Centred(SmoothShape.Create(_atSkill, -w / 2, -h / 2, w, h, Clear0, h / 2, h / 2, h / 2, h / 2, 4.5f, Wave)));
        }
        // The game's highlight sits 14, 13 outside the button; twice, as one alone is faint on a bright board.
        var url = skill.Field("image_Hover")?.Get("resourceURL")?.String();
        for (var i = 0; i < 2 && url != null; i++)
        {
            if (RuntimeObject.StaticCall(RuntimeObject.FindClass("FairyGUI", "UIPackage"), "CreateObjectFromURL", url) is not { } ring) break;
            _atSkill.Call("AddChild", ring);
            ring.Call("SetXY", -14 - SkillWidth / 2, -13 - SkillHeight / 2);
            Rings.Add(Centred(ring));
        }
        _arrow = NativeUi.Component(_atSkill, 0, 0);
        Mask(_arrow, "skillCheck.arrow.dark", ArrowHalf, size => ShapeRaster.Polygon(size, Arrow, 4.5f * ShapeRaster.Density), Color.black);
        Mask(_arrow, "skillCheck.arrow", ArrowHalf, size => ShapeRaster.Polygon(size, Arrow, 0), Yellow);
        // Each half is the same mask, the left one turned half round, so both fill clockwise from their first end.
        for (var i = 0; i < 2; i++)
        {
            Rim("skillCheck.rim.dark", 14, 10, Color.black, i);
            Rim("skillCheck.rim", 9, 12.5f, Grey, i);
            if (Rim("skillCheck.rim", 9, 12.5f, Yellow, i) is not { } lit) continue;
            lit.Set("fillMethod", RuntimeObject.EnumValue("FairyGUI", "FillMethod", "Radial360"));
            Lit.Add(lit);
        }
        _native = (skill.Get<float>("scaleX"), skill.Get<float>("scaleY"), skill.Get<float>("pivotX"), skill.Get<float>("pivotY"), skill.Get<bool>("pivotAsAnchor"));
        _skill = Centred(skill);
    }

    // Scaled and turned about its middle, its place still counted from its top left.
    private static RuntimeObject Centred(RuntimeObject item) { item.Call("SetPivot", .5f, .5f, false); return item; }

    private static RuntimeObject? Rim(string key, float width, float gap, Color color, int half)
    {
        var image = Mask(_atMove!, key, RimHalf, size => ShapeRaster.HalfRing(size, (Disc + 5) * ShapeRaster.Density, width * ShapeRaster.Density, gap * ShapeRaster.Density), color);
        if (image != null && half == 1) Centred(image).Set("rotation", 180f);
        return image;
    }

    // A mask of 2 x half units a side around its parent's origin; null once smooth shapes have failed.
    private static RuntimeObject? Mask(RuntimeObject parent, string key, float half, Func<int, byte[]> pixels, Color color)
    {
        var size = (int)(2 * half * ShapeRaster.Density);
        var image = SmoothShape.MaskImage(key, size, () => pixels(size));
        if (image == null) return null;
        parent.Call("AddChild", image);
        image.Call("SetSize", 2 * half, 2 * half);
        image.Call("SetXY", -half, -half);
        image.Set("color", color);
        return image;
    }

    // The arrow pointing down, in the mask's pixels: 56 x 50 units around the mask's middle.
    private static readonly (float X, float Y)[] Arrow = new (float X, float Y)[] { (-13, -25), (13, -25), (13, -3), (28, -3), (0, 25), (-28, -3), (-13, -3) }
        .Select(point => ((point.X + ArrowHalf) * ShapeRaster.Density, (point.Y + ArrowHalf) * ShapeRaster.Density)).ToArray();

    private static float Ease(float value) { value = 1 - Math.Clamp(value, 0, 1); return 1 - value * value * value; }

    internal static void Clear()
    {
        if (_holder == null) return;
        var (holder, skill) = (_holder, _skill);
        _holder = _atSkill = _atMove = _arrow = _skill = null;
        Waves.Clear(); Rings.Clear(); Lit.Clear();
        try
        {
            if (skill != null && !skill.Get<bool>("isDisposed"))
            {
                skill.Call("SetScale", _native.ScaleX, _native.ScaleY);
                skill.Call("SetPivot", _native.PivotX, _native.PivotY, _native.Anchor);
            }
        }
        finally { GameUi.Dispose(holder); }
    }
}
