using UnityEngine;

namespace BetterAstralParty;

// Defend/Evade Advice on the local defender's own two buttons (user-settled 2026-12-23, draft 가 of artifacts/cc/choice-rework-drafts): over
// each button a capsule with the chance to be KO'd by that choice, or its damage where neither choice can KO; a yellow ring and the thumb on
// the advised button, a dark film on the other. Under the pointer a capsule opens to that button's damage. Children of the native buttons, so
// they come and go with them; they take no input and change nothing of the buttons. Both stay the player's to press.
internal static class ChoiceAdviceUi
{
    internal const string Feature = "DefenseAdvice"; // The settings row's action, so a tripped breaker grays it.
    // The button's art in its 240 x 240 box, the capsule over its upper rim, the thumb on its upper right.
    private const float MiddleX = 120.5f, MiddleY = 120, Radius = 101, CapsuleY = -8, ThumbX = 208, ThumbY = 49, ThumbSize = 62, Halo = 248;
    private static readonly float Dark = ShapeRaster.Film(.3f);
    private const float Height = 52, Side = 19, Gap = 9, Divider = 25, Apart = 10;
    private static readonly Color Ink = new(20 / 255f, 18 / 255f, 16 / 255f, 1f), Red = new(224 / 255f, 20 / 255f, 62 / 255f, 1f), Teal = new(0f, 150 / 255f, 160 / 255f, 1f), Grey = new(120 / 255f, 110 / 255f, 96 / 255f, 1f),
        Rule = new(200 / 255f, 192 / 255f, 178 / 255f, 1f);

    private sealed class Half
    {
        internal RuntimeObject Button = null!, Root = null!;
        internal RuntimeObject? Film, Ring, Thumb, Capsule, Shadow, Line;
        internal NativeUi.Surface? Body;
        internal readonly List<(RuntimeObject Label, float At, bool Extra)> Labels = new();
        internal float Width, Extra, Hover; // The capsule's width at rest, what the damage adds to it, how far the pointer has opened it.
        internal (float X, float Width, float K)? Placed;
    }
    private static readonly Half[] Halves = { new(), new() };
    private static (VisibleAdvice Advice, bool Drawn, bool Locked, int Language)? _shown;
    private static float _openedAt, _leftAt, _madeAt, _seenAt = -10;
    private static bool _evade, _advised;

    // The own choice is open, or made. Evade: the button pointed at, else the advised one; after the press the one it was made on, for a second
    // of game time: the game then shows an evade itself (UIFight_Com_Defenser.changeState), and at the time limit it chooses without a press.
    internal static bool Choosing { get; private set; }
    internal static bool Chosen { get; private set; }
    internal static bool Evade => _evade && (Choosing || Time.time - _madeAt < 1);

    // One scan of the open choice. drawn: Defend/Evade Advice is ON; without it only the pointer is followed, for the KO view.
    internal static void Show(RuntimeObject defend, RuntimeObject dodge, VisibleAdvice advice, bool drawn)
    {
        if (!Compatibility.Allowed(Feature)) return;
        try
        {
            var now = Time.unscaledTime;
            var locked = ShushuShieldUi.IsBlocking(defend);
            var key = (advice, drawn, locked, ModText.Revision);
            var fresh = now - _seenAt > .5f || Halves[0].Button?.Pointer != defend.Pointer || Halves[0].Root.Get<bool>("isDisposed");
            _seenAt = now;
            if (fresh || _shown != key)
            {
                Dispose();
                Halves[0].Button = defend; Halves[1].Button = dodge;
                _shown = key;
                _advised = drawn && advice.Recommendation == RecommendedAction.Dodge && advice.Evading != null;
                if (fresh) { _openedAt = now; _evade = _advised; }
                for (var i = 0; i < 2; i++) Build(i, advice, drawn, locked);
            }
            Choosing = true; Chosen = false; _leftAt = -1;
        }
        catch (Exception ex) { Compatibility.Block(Feature, ex, Clear); }
    }

    private static void Build(int index, VisibleAdvice advice, bool drawn, bool locked)
    {
        var half = Halves[index];
        half.Root = NativeUi.Component(half.Button, 0, 0);
        half.Root.Set("touchable", false);
        half.Placed = null;
        if (!drawn) return;
        // Nothing on a button that cannot be pressed: the game strikes an unavailable Evade through, the shield's lock dims Defend.
        if ((index == 0 ? advice.Defending : advice.Evading) is not { } figure || index == 0 && locked) return;
        if (_advised == (index == 1))
        {
            half.Ring = Mask(half.Root, "choice.ring", () => ShapeRaster.Halo((int)Halo, Radius - 1, 7, 2, 15), Halo);
            half.Thumb = Thumb(half.Root);
        }
        if (half.Ring == null)
        {
            half.Film = Mask(half.Root, "choice.film", () => ShapeRaster.Contour(104, 2, 50, distance => Math.Clamp(.5f - distance, 0f, 1f)), Radius * 2.08f);
            half.Film?.Set("color", new Color(8 / 255f, 8 / 255f, 12 / 255f, 1f));
        }
        var capsule = half.Capsule = NativeUi.Component(half.Root, 0, 0);
        half.Shadow = SmoothShape.CapsuleShadow(capsule);
        half.Body = new NativeUi.Surface(capsule, 100, Height);
        var at = Side;
        void Add(string text, int size, Color color, bool extra)
        {
            var label = NoteUi.Text(capsule, text, 0, -40 - NoteUi.CentreLift * size, 300, 80, size, color);
            label.Set("singleLine", true);
            half.Labels.Add((label, at, extra));
            at += label.Get<float>("textWidth") - 4 + Gap; // Without the field's gutter of 2 on each side.
        }
        // Where no choice can KO, the damage is what tells them apart, and it stands alone.
        var risky = advice.Defending.Risk > 1e-9 || advice.Evading is { Risk: > 1e-9 };
        if (risky)
        {
            Add(ModText.Text("내 KO"), 21, Ink, false);
            Add(CombatAdvisor.WholePercent(figure.Risk), 33, figure.Risk > 1e-9 ? Red : Teal, false);
            half.Width = at - Gap + Side;
            at += Divider - Gap;
            half.Line = SmoothShape.Create(capsule, 0, -Height / 2 + 13, 2, Height - 26, Rule, 0f, 0f, 0f, 0f);
        }
        int word = risky ? 20 : 22, number = risky ? 28 : 31;
        Add(ModText.Text("피해"), word, Ink, risky);
        if (figure.Escapes && figure.Low > 0) // A range from 0 on says it by itself (an Airbag taking all but the lowest hit).
        {
            Add("0", number, Teal, risky); Add(ModText.Text("또는"), risky ? 16 : 17, Grey, risky);
        }
        Add(figure.Damage, number, Ink, risky);
        if (risky) half.Extra = at - Gap + Side - half.Width; else (half.Width, half.Extra) = (at - Gap + Side, 0);
    }

    private static RuntimeObject? Mask(RuntimeObject parent, string key, Func<byte[]> pixels, float size)
    {
        var image = SmoothShape.MaskImage(key, key == "choice.ring" ? (int)Halo : 104, pixels);
        if (image == null) return null;
        parent.Call("AddChild", image);
        image.Call("SetSize", size, size);
        image.Call("SetPivot", .5f, .5f, true);
        image.Call("SetXY", MiddleX, MiddleY);
        image.Set("alpha", 0f);
        return image;
    }

    private static RuntimeObject? Thumb(RuntimeObject parent)
    {
        // Relic_Button_Item.txt_Recommend's thumb (Common_Internal/r0lyc7), as AdviceBadge uses it.
        var thumb = RuntimeObject.StaticCall(RuntimeObject.FindClass("FairyGUI", "UIPackage"), "CreateObjectFromURL", "ui://1ov1i0v9r0lyc7");
        if (thumb == null) return null; // The ring still marks the button.
        var ratio = ThumbSize / Math.Max(thumb.Get<float>("width"), thumb.Get<float>("height"));
        thumb.Call("SetSize", thumb.Get<float>("width") * ratio, thumb.Get<float>("height") * ratio);
        thumb.Call("SetPivot", .5f, .5f, true);
        thumb.Set("touchable", false);
        parent.Call("AddChild", thumb);
        thumb.Call("SetXY", ThumbX, ThumbY);
        thumb.Set("rotation", -8f);
        thumb.Call("SetScale", 0f, 0f);
        return thumb;
    }

    internal static void Tick()
    {
        if (_shown == null || !Compatibility.Allowed(Feature)) return;
        try { Frame(); }
        catch (Exception ex) { Compatibility.Block(Feature, ex, Clear); }
    }

    private static void Frame()
    {
        RuntimeObject defend = Halves[0].Button, dodge = Halves[1].Button;
        if (defend.Get<bool>("isDisposed") || dodge.Get<bool>("isDisposed") || Halves[0].Root.Get<bool>("isDisposed")) { Clear(); return; }
        var now = Time.unscaledTime;
        var step = Math.Min(Time.unscaledDeltaTime, .1f);
        if (Choosing && !Open(defend, dodge)) { Choosing = false; Chosen = true; _leftAt = now; _madeAt = Time.time; }
        var pointed = -1;
        if (Choosing)
        {
            foreach (var item in GameUi.PointerPath())
                if (item.Pointer == defend.Pointer) { pointed = 0; break; } else if (item.Pointer == dodge.Pointer) { pointed = 1; break; }
            _evade = pointed < 0 ? _advised : pointed == 1 && _shown is { Advice.Evading: not null };
        }
        var gone = _leftAt < 0 ? 0 : CardDiceLayout.Smooth((now - _leftAt) / .22f);
        if (gone >= 1) { Dispose(); _shown = null; return; }

        var since = now - _openedAt;
        // At rest as large as the setting says, as far as both fit side by side.
        var k = Math.Min(Plugin.UiScale.Value, Halves[0].Width + Halves[1].Width > 0 ? 2 * (Distance(defend, dodge) - Apart) / (Halves[0].Width + Halves[1].Width) : 1);
        for (var i = 0; i < 2; i++) Halves[i].Hover = Math.Clamp(Halves[i].Hover + (i == pointed ? step : -step) / .16f, 0f, 1f);
        float Open_(int i) => CardDiceLayout.Smooth(Halves[i].Hover);
        float Wide(int i) => (Halves[i].Width + Halves[i].Extra * Open_(i)) * k;
        // An opened capsule goes outwards only as far as both need.
        float over = Halves[0].Width > 0 && Halves[1].Width > 0 ? Math.Max(0, (Wide(0) + Wide(1)) / 2 + Apart - Distance(defend, dodge)) : 0, both = Halves[0].Hover + Halves[1].Hover;
        for (var i = 0; i < 2; i++)
        {
            var half = Halves[i];
            half.Root.Set("alpha", 1 - gone);
            half.Ring?.Set("alpha", CardDiceLayout.Smooth(since / .2f));
            half.Film?.Set("alpha", Dark * CardDiceLayout.Smooth(since / .2f) * (1 - .8f * Open_(i)));
            if (half.Thumb is { } thumb) { var grown = CardDiceLayout.Pop((since - .18f) / .28f); thumb.Call("SetScale", grown, grown); }
            if (half.Capsule is not { } capsule) continue;
            half.Body!.Refresh();
            var shift = both > 0 ? over * half.Hover / both * (i == 0 ? -1 : 1) : 0;
            var placed = (shift, Wide(i) / k, k * CardDiceLayout.Pop((since - .05f * i) / .24f));
            if (half.Placed == placed) continue;
            half.Placed = placed;
            var width = placed.Item2;
            capsule.Set("visible", placed.Item3 > .02f);
            capsule.Call("SetXY", MiddleX + shift, CapsuleY);
            capsule.Call("SetScale", placed.Item3, placed.Item3);
            half.Body.Resize(width, Height);
            SmoothShape.Lay(half.Shadow, width, Height);
            half.Body.Graph.Call("SetXY", -width / 2, -Height / 2);
            var there = Math.Clamp((Open_(i) - .35f) / .5f, 0f, 1f);
            foreach (var (label, at, extra) in half.Labels)
            {
                label.Call("SetXY", -width / 2 + at - 2, label.Get<float>("y"));
                if (extra) { label.Set("visible", there > 0); label.Set("alpha", there); }
            }
            if (half.Line == null) continue;
            half.Line.Set("visible", there > 0); half.Line.Set("alpha", there);
            half.Line.Call("SetXY", -width / 2 + half.Width - Side + (Divider - Gap) / 2, half.Line.Get<float>("y"));
        }
    }

    private static float Distance(RuntimeObject defend, RuntimeObject dodge) => Math.Max(60, Math.Abs(dodge.Get<float>("x") - defend.Get<float>("x")));

    // The buttons take a press; under the shield's lock Defend does not, and Evade does.
    internal static bool Open(RuntimeObject defend, RuntimeObject dodge) => GameUi.Visible(defend) && GameUi.Visible(dodge)
        && (defend.Get<bool>("touchable") || ShushuShieldUi.IsBlocking(defend) && dodge.Get<bool>("touchable"));

    private static void Dispose()
    {
        foreach (var half in Halves)
        {
            if (half.Root != null) GameUi.Dispose(half.Root);
            half.Film = half.Ring = half.Thumb = half.Capsule = half.Shadow = half.Line = null; half.Body = null; half.Labels.Clear();
            half.Width = half.Extra = 0; half.Placed = null;
        }
    }

    internal static void Clear()
    {
        Choosing = Chosen = _evade = _advised = false;
        if (_shown == null) return;
        _shown = null; _seenAt = -10;
        Dispose();
        foreach (var half in Halves) half.Hover = 0;
    }
}
