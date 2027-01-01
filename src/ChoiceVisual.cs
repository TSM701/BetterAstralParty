using UnityEngine;

namespace BetterAstralParty;

// Defend/dodge advice for a defender the viewer does not control: spectated fights, and a player or a monster the local
// player attacks (user-chosen 2026-11-16, draft 나-3 of artifacts/cc/defense-advice-drafts, replacing a copy of the local
// buttons whose numbers showed only under the pointer). One 520 x 126 cream panel at the bottom centre with two cells, the
// game's own fight-header icons (Fight/防御图标 and 闪避图标, the pair the DEFENSE header swaps by the defender's choice),
// each choice's KO chance as its main figure (a percent above 0 % in the advice's warning red) and its damage under it, from best to
// worst like the own buttons' (user-decided 2026-12-24, the mean until then), and
// the recommendation thumb on the recommended cell. The defender's name sits above it in the colour the game's choice tip
// gives it. Once the game announces the choice (FightWindow.ShowChoiceResult), the chosen cell gets a 선택 tag and the
// other dims. Same defender-benefit comparison as the local badges; it never predicts the defender's input.
// Sizes since 2026-11-16 (draft 가 of artifacts/cc/defense-advice-drafts/readability, the user finding the 400 x 96 panel
// hard to read in a real match on 2026.11.2-dev.14): no text below 16, the damage figure in ink at 22, the unchosen cell
// at 72 % with its icon in colour, and a 48 thumb.
internal sealed class ChoiceVisual
{
    internal const float Width = 520, Height = 126;
    private const float CellWidth = Width / 2, TextLeft = 84, TextRight = 14, ThumbSize = 48, DimAlpha = 0.72f;
    private static readonly Color Grey = new(80f / 255, 76f / 255, 70f / 255, 1f);
    private static readonly Color Rule = new(205f / 255, 200f / 255, 190f / 255, 1f), Warning = new(181f / 255, 22f / 255, 59f / 255, 1f);
    internal readonly RuntimeObject Root;
    private readonly RuntimeObject _parent, _name, _rule, _step, _viewer, _announcement, _defendText, _evadeText;
    private RuntimeObject? _fight, _director, _attacker, _defender, _data;
    private readonly NativeUi.Surface _surface;
    private readonly RuntimeObject _split, _paper, _top, _bottom, _left, _right;
    private readonly RuntimeObject? _west, _east;
    private Cell _defend, _dodge;
    private ChoiceHold _hold;
    private (long, long) _sides;
    private int _role;
    private float _shownAt, _phase = -1;
    private bool _valid, _thumbSettled, _bannerSettled;
    private bool? _consumedEvade;
    private static bool _thumbMissing;
    private (VisibleAdvice? Advice, int Language) _drawn = (null, ModText.Revision);
    private string? _nameText;

    private sealed class Cell
    {
        internal readonly RuntimeObject Root, Icon, Title, KoLabel, Ko, DamageLabel, Damage;
        private readonly RuntimeObject _banner, _whiteTitle, _tag;
        internal RuntimeObject? Thumb;
        internal Cell(RuntimeObject parent, float left, string icon)
        {
            Root = NativeUi.Component(parent, CellWidth, Height);
            Root.Set("touchable", false);
            Root.Call("SetXY", left, 0f);
            // The fight header's icons are 120-unit items with their art trimmed inside; a 72 box shows it about 60 high.
            Icon = NativeUi.Create("Fight", icon)!;
            Icon.Set("touchable", false);
            Icon.Call("SetSize", 72f, 72f);
            Icon.Call("SetXY", 6f, 30f);
            Root.Call("AddChild", Icon);
            float Top(float centre, float box, int size) => centre - box / 2 - NoteUi.CentreLift * size;
            Title = NoteUi.Text(Root, "", TextLeft, Top(28, 30, 22), 85, 30, 22, NoteUi.Ink);
            Title.Set("autoSize", 3);
            KoLabel = NoteUi.Text(Root, "", TextLeft, Top(66, 24, 16), 120, 24, 16, Grey);
            Ko = NoteUi.Text(Root, "", TextLeft, Top(64, 40, 30), 100, 40, 30, NoteUi.Ink);
            DamageLabel = NoteUi.Text(Root, "", TextLeft, Top(100, 24, 16), 140, 24, 16, Grey);
            Damage = NoteUi.Text(Root, "", TextLeft, Top(99, 30, 22), 100, 30, 22, NoteUi.Ink);
            // A long figure, or one after the English "Damage if hit", shrinks to the cell instead of leaving it.
            Ko.Set("autoSize", 3);
            Damage.Set("autoSize", 3);
            // Clip the print and the white copy of the title together as the band crosses the dark title.
            _banner = NativeUi.Component(Root, 256, 48);
            _banner.Set("touchable", false);
            _banner.Call("SetupOverflow", 1);
            SmoothShape.WatchTree(_banner);
            var ko = ModText.Korean;
            var cyan = new Color(112/255f, 244/255f, 246/255f);
            void Art(RuntimeObject parent, RuntimeObject? image, float x, float y, float w, float h, Color color)
            {
                if (image == null) return;
                parent.Call("AddChild", image);
                image.Call("SetSize", w, h);
                image.Call("SetXY", x, y);
                image.Set("color", color);
            }
            void Strip(RuntimeObject parent, string key, float x, float y, float w, float h, float skew, Color color)
            {
                const int size = 160;
                var s = skew * size / w;
                var image = SmoothShape.MaskImage("defense." + key, size, () => ShapeRaster.Polygon(size,
                    new (float, float)[] { (s, 0), (size, 0), (size-s, size), (0, size) }, 0));
                if (image == null) SmoothShape.Create(parent, x, y, w, h, color, 0, 0, 0, 0);
                else Art(parent, image, x, y, w, h, color);
            }
            Strip(_banner, "band", 73, 9, 178, 37, 8, new Color(32/255f, 31/255f, 43/255f));
            Strip(_banner, "slash", 71, 9, 11, 37, 8, new Color(0, 143/255f, 156/255f));
            Strip(_banner, "slash", 74, 9, 11, 37, 8, cyan);
            Art(_banner, SmoothShape.MaskImage(ko ? "defense.dots" : "defense.dots.en", 104,
                () => ShapeRaster.Dots(104, ko ? 8 : 4, 6, 6, 5.6f, ko ? .52f : 1.08f, .14f)),
                ko ? 144 : 168, 12, 52, 52, new Color(58/255f, 83/255f, 96/255f));
            _whiteTitle = NoteUi.Text(_banner, "", TextLeft, Top(28, 30, 22), 85, 30, 22, Color.white);
            _whiteTitle.Set("autoSize", 3);
            var width = ko ? 60f : 70f;
            var size = ko ? 17 : 15;
            _tag = NativeUi.Component(Root, width, 27);
            _tag.Call("SetXY", ko ? 182f : 174f, 14f);
            _tag.Set("touchable", false);
            Strip(_tag, ko ? "tag" : "tag.en", 0, 0, width, 27, ko ? 8 : 5, cyan);
            NoteUi.Text(_tag, ko ? "선택" : "Chosen", 6.5f, -NoteUi.CentreLift * size, width - 13, 27,
                size, new Color(16/255f, 22/255f, 32/255f), 1).Set("autoSize", 3);
            _banner.Set("visible", false);
            _tag.Set("visible", false);
        }

        // A label and its figure on one line: the figure starts after the label and shrinks to what is left of the cell.
        private static void Figure(RuntimeObject label, RuntimeObject figure, string text, float height, Color colour)
        {
            var x = TextLeft + label.Get<float>("textWidth") + 8;
            figure.Call("SetXY", x, figure.Get<float>("y"));
            figure.Call("SetSize", Math.Max(1f, CellWidth - TextRight - x), height);
            var format = figure.Get("textFormat")!;
            format.SetField("color", colour);
            figure.Set("textFormat", format);
            figure.Set("text", text);
        }

        internal void Draw(string title, string label, ChoiceFigures? figures)
        {
            Title.Set("text", title);
            _whiteTitle.Set("text", title);
            KoLabel.Set("text", figures == null ? ModText.Text("회피 불가") : "KO");
            Ko.Set("visible", figures != null);
            DamageLabel.Set("text", figures == null ? "" : label);
            Damage.Set("visible", figures != null);
            if (figures is { } known)
            {
                Figure(KoLabel, Ko, CombatAdvisor.WholePercent(known.Risk), 40f, known.Risk > 1e-9 ? Warning : NoteUi.Ink);
                Figure(DamageLabel, Damage, known.Damage, 30f, NoteUi.Ink);
            }
        }

        internal void Reveal(bool selected, float age)
        {
            _banner.Set("visible", selected);
            _tag.Set("visible", selected && age >= .08f);
            if (!selected) return;
            _banner.Call("SetSize", 64 + 192 * CardDiceLayout.Ease(age / .2f), 48f);
            _tag.Set("alpha", .5f + .5f * CardDiceLayout.Ease((age - .08f) / .1f));
        }
    }

    internal ChoiceVisual(RuntimeObject parent)
    {
        _parent = parent;
        _step = parent.Field("step")!;
        _viewer = parent.Field("playerState")!;
        _announcement = parent.Field("group__audienceChoiceResult")!;
        _defendText = parent.Field("txt_Defend")!;
        _evadeText = parent.Field("txt_Dodge")!;
        Root = NativeUi.Component(parent, Width, Height);
        Root.Set("touchable", false);
        Root.Set("visible", false);
        _surface = new NativeUi.Surface(Root, Width, Height);
        // The two slanted ends move only in the first/last 80 ms, before any text is visible.
        _split = NativeUi.Component(Root, Width, Height);
        _split.Set("touchable", false);
        RuntimeObject Bar(Color color) => SmoothShape.Create(_split, 0, 0, 3, 3, color, 0, 0, 0, 0);
        _paper = Bar(_surface.FillColor);
        RuntimeObject? Wing(bool right)
        {
            const int size = 160;
            var wing = SmoothShape.MaskImage(right ? "defense.right" : "defense.left", size,
                () => ShapeRaster.Polygon(size, new (float, float)[] { (0, 0), (size, 0), (right ? 0 : size, size) }, 0));
            if (wing != null) _split.Call("AddChild", wing);
            return wing;
        }
        _west = Wing(false);
        _east = Wing(true);
        _top = Bar(Color.black);
        _bottom = Bar(Color.black);
        _left = Bar(Color.black);
        _right = Bar(Color.black);
        _left.Call("SetPivot", .5f, .5f, true);
        _right.Call("SetPivot", .5f, .5f, true);
        _rule = SmoothShape.Create(Root, CellWidth - 1, 16f, 2f, Height - 32, Rule, 0f, 0f, 0f, 0f);
        (_defend, _dodge) = Cells();
        // Above the panel, in the template face with its outline, like the native banner's name.
        _name = NativeUi.Label(Root, "", 0f, -34f, Width, 28, 20, dark: true);
    }

    private (Cell, Cell) Cells() => (new Cell(Root, 0f, "防御图标"), new Cell(Root, CellWidth, "闪避图标"));

    // A scan that stops before verifying the PvE actors must not extend a previous panel.
    internal void BeginScan() => _valid = false;

    internal void Bind(RuntimeObject fight, RuntimeObject director, int viewer, int step)
    {
        var data = director.Get("fightData");
        if (_hold.Restarted(step) || _fight?.Pointer != fight.Pointer || _director?.Pointer != director.Pointer
            || viewer != _role || !SameActors() || _data?.Pointer != data?.Pointer)
        {
            Hide();
            _fight = fight;
            _director = director;
            _sides = Sides;
            _role = viewer;
            _attacker = fight.Field("_AttackerData");
            _defender = fight.Field("_DefenderData");
            _data = data;
        }
        _valid = true;
        if (step == 5 && _hold.Advice != null && _hold.Chosen == null) ReadName();
        if (_hold.Advice != null) Position();
    }

    // COUNTERATTACK is already true during the first choice. The ordered IDs change on the reply.
    private (long, long) Sides => (_director!.Field<long>("attackerId"), _director.Field<long>("defendeId"));

    private bool SameActors() => _attacker != null && _defender != null && _sides == Sides
        && _fight!.FieldPointer("_AttackerData") == _attacker.Pointer && _fight.FieldPointer("_DefenderData") == _defender.Pointer
        && _director!.FieldPointer("_attackerData") == _attacker.Pointer && _director.FieldPointer("_defenderData") == _defender.Pointer;

    private void Position()
    {
        _surface.Refresh();
        var scale = Plugin.UiScale.Value;
        Root.Call("SetXY", (_parent.Get<float>("width") - Width * scale) / 2,
            _parent.Get<float>("height") - (112 + Height) * scale);
        Root.Call("SetScale", scale, scale);
    }

    internal void Show(VisibleAdvice advice)
    {
        var now = Time.unscaledTime;
        var previous = _hold.Advice;
        if (!_valid || !_hold.Offer(now, advice)) return;
        if (previous == null)
        {
            ReadName();
            Position();
            Root.Set("visible", true);
        }
        if (previous?.Recommendation != advice.Recommendation)
        {
            _shownAt = previous == null ? now + .08f : now;
            _thumbSettled = false;
        }
        if (_drawn != (advice, ModText.Revision)) Draw(advice);
    }

    private void Draw(VisibleAdvice advice)
    {
        if (_drawn.Language != ModText.Revision)
        {
            GameUi.Dispose(_defend.Root);
            GameUi.Dispose(_dodge.Root);
            (_defend, _dodge) = Cells();
            _phase = -1;
            _thumbSettled = _bannerSettled = false;
        }
        _drawn = (advice, ModText.Revision);
        _defend.Draw(ModText.Text("방어"), ModText.Text("예상 피해"), advice.Defending);
        _dodge.Draw(ModText.Text("회피"), ModText.Text("실패 시 피해"), advice.Evading);
    }

    // RefreshDefendReadyChoice gives the choice tip the defender's name: the nickname for a player, the character name for a
    // monster, and its slot colour. Reading those variables names the defender exactly as the game does.
    private void ReadName()
    {
        var vars = _parent.Field("txt_ChoiceTip")?.Get("templateVars");
        if (vars == null || vars.Call("ContainsKey", "playerName")?.Value<bool>() != true) { _nameText = null; _name.Set("visible", false); return; }
        var name = vars.Call("get_Item", "playerName")?.String() ?? "";
        if (name == _nameText) return;
        _nameText = name;
        _name.Set("text", name);
        _name.Set("visible", name.Length > 0);
        var hex = vars.Call("ContainsKey", "color")?.Value<bool>() == true ? vars.Call("get_Item", "color")?.String() : null;
        if (HomePortrait.Hex("#" + hex) is { } colour)
        {
            var format = _name.Get("textFormat")!;
            format.SetField("color", colour);
            _name.Set("textFormat", format);
        }
    }

    internal void Tick()
    {
        if (_consumedEvade != null && !Root.Get<bool>("isDisposed") && !_announcement.Get<bool>("visible")) _consumedEvade = null;
        if (_fight == null) return;
        var now = Time.unscaledTime;
        var active = _valid && Plugin.ActionAdvice.Value && Plugin.DefenseAdvice.Value && !Root.Get<bool>("isDisposed")
            && GameUi.Visible(_parent) && _viewer.Get<int>("selectedIndex") == _role;
        var step = active ? _step.Get<int>("selectedIndex") : -1;
        var same = active && SameActors();
        var announced = same && _hold.Chosen == null && _announcement.Get<bool>("visible");
        var evade = announced && _evadeText.Get<bool>("visible");
        // A new choice can replace the prior one without a frame between the two banners.
        var fresh = announced && _consumedEvade != evade;
        var defend = fresh && _defendText.Get<bool>("visible");
        if (fresh && _data?.Pointer != _director!.Get("fightData")?.Pointer) same = false;
        if (_hold.Restarted(step) || step == 5 && !same) GameUi.ScanSoon();
        var show = _hold.Advance(now, step, same, fresh, defend, evade);
        if (fresh && defend != evade && _hold.RetainContext) _consumedEvade = evade;
        if (!show)
        {
            if (!_hold.RetainContext) Hide();
            else if (Root.Get<bool>("visible")) Root.Set("visible", false);
            return;
        }
        if (_drawn.Language != ModText.Revision) Draw(_hold.Advice!.Value);
        var phase = _hold.Phase(now);
        if (_phase != phase || !_bannerSettled && _hold.Chosen != null) Paint(now, phase);
        if (!_thumbSettled) AnimateThumb(now, _hold.Advice!.Value.Recommendation);
    }

    private void Paint(float now, float phase)
    {
        if (phase != _phase)
        {
            _phase = phase;
            var u = CardDiceLayout.Ease(phase * 2);
            Split(u);
            _rule.Set("alpha", .4f + .6f * u);
            _name.Set("alpha", u);
        }
        var age = now - _hold.Revealed;
        var content = CardDiceLayout.Smooth(phase * 2 - 1);
        var dim = content * (1 - (1 - DimAlpha) * CardDiceLayout.Smooth(age / .14f));
        _defend.Root.Set("alpha", _hold.Chosen == RecommendedAction.Dodge ? dim : content);
        _dodge.Root.Set("alpha", _hold.Chosen == RecommendedAction.Defend ? dim : content);
        if (_hold.Chosen == null || _bannerSettled) return;
        (_hold.Chosen == RecommendedAction.Defend ? _defend : _dodge).Reveal(true, age);
        _bannerSettled = age >= .2f;
    }

    private void Split(float u)
    {
        var moving = u < 1 && _west != null && _east != null;
        _split.Set("visible", moving);
        _surface.Graph.Set("visible", !moving);
        if (!moving) return;
        float half = Math.Max(20, MathF.Round(CellWidth * u)), skew = Math.Min(half - 4, 34 * (1 - u*u));
        float left = CellWidth - half + 2, right = CellWidth + half - 2;
        static void Place(RuntimeObject part, float x, float y, float w, float h)
        {
            part.Call("SetSize", w, h);
            part.Call("SetXY", x, y);
        }
        _split.Set("alpha", .4f + .6f * u);
        SmoothShape.Fill(_paper, _surface.FillColor);
        Place(_paper, left + skew, 3, right - left - 2 * skew, Height - 6);
        _west!.Set("color", _surface.FillColor);
        _east!.Set("color", _surface.FillColor);
        Place(_west, left, 3, skew, Height - 6);
        Place(_east, right - skew, 3, skew, Height - 6);
        Place(_top, left - 1.5f, 0, right - left + 3, 3);
        Place(_bottom, left + skew - 1.5f, Height - 3, right - left - 2 * skew + 3, 3);
        var length = MathF.Sqrt((Height - 3) * (Height - 3) + skew * skew);
        var angle = MathF.Atan2(skew, Height - 3) * 180 / MathF.PI;
        Place(_left, left + skew / 2, Height / 2, 3, length);
        Place(_right, right - skew / 2, Height / 2, 3, length);
        _left.Set("rotation", -angle);
        _right.Set("rotation", angle);
    }

    private void AnimateThumb(float now, RecommendedAction recommendation)
    {
        var cell = recommendation == RecommendedAction.Defend ? _defend : _dodge;
        (cell == _defend ? _dodge : _defend).Thumb?.Set("visible", false);
        var elapsed = now - _shownAt;
        if (elapsed < 0) { cell.Thumb?.Set("visible", false); return; }
        if (cell.Thumb == null && !_thumbMissing) cell.Thumb = Thumb(cell.Root);
        if (cell.Thumb == null) { _thumbSettled = true; return; }
        var pop = AdviceText.RecommendationScale(elapsed);
        cell.Thumb.Set("visible", true);
        cell.Thumb.Call("SetScale", pop, pop);
        cell.Thumb.Set("rotation", elapsed < 0.5f ? -12f * (1 - elapsed / 0.5f) : 0f);
        _thumbSettled = elapsed >= 0.5f;
    }

    private static RuntimeObject? Thumb(RuntimeObject parent)
    {
        // Relic_Button_Item.txt_Recommend's thumb (Common_Internal/r0lyc7), as AdviceBadge uses it.
        var thumb = RuntimeObject.StaticCall(RuntimeObject.FindClass("FairyGUI", "UIPackage"), "CreateObjectFromURL", "ui://1ov1i0v9r0lyc7");
        if (thumb == null) { _thumbMissing = true; return null; }
        var ratio = ThumbSize / Math.Max(thumb.Get<float>("width"), thumb.Get<float>("height"));
        thumb.Call("SetSize", thumb.Get<float>("width") * ratio, thumb.Get<float>("height") * ratio);
        thumb.Call("SetPivot", 0.5f, 0.5f, true);
        thumb.Set("touchable", false);
        parent.Call("AddChild", thumb);
        thumb.Call("SetXY", 24f, 14f);
        return thumb;
    }

    internal void Hide()
    {
        if (_fight != null && !Root.Get<bool>("isDisposed"))
        {
            Root.Set("visible", false);
            _defend.Reveal(false, 0);
            _dodge.Reveal(false, 0);
        }
        _valid = _bannerSettled = false;
        _fight = _director = _attacker = _defender = _data = null;
        _hold = default;
        _phase = -1;
        _nameText = null;
    }
    internal void Dispose() => GameUi.Dispose(Root);
}
