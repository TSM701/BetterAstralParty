using System.Text.RegularExpressions;
using UnityEngine;

namespace BetterAstralParty;

internal static partial class FieldMonsterSkills
{
    private const float Step = 66, Width = 380;
    private static string ClockText(int left, int total) => $"[color=#7FFD37]{left}[/color]/{total}";
    private static readonly string ClockSamples = string.Join("\n",
        from total in Enumerable.Range(1, 9) from left in Enumerable.Range(0, total + 1) select ClockText(left, total));
    private static readonly Color Ink = new Color32(16, 15, 18, 255), Yellow = new Color32(255, 218, 18, 255);
    private static readonly Dictionary<IntPtr, Bar> Bars = new();
    private static readonly List<IntPtr> Stale = new();
    private static Bar? _active;
    private static RuntimeObject? _tip, _background, _shadow, _highlight, _body, _ring, _buffTemplate;
    private static RuntimeObject[] _titles = Array.Empty<RuntimeObject>();
    private static int _selected, _shown;
    private static float _started, _slide, _from, _height, _until, _opacity, _nextMove;
    private static float _lastSlot, _lastAlpha;
    private static (float X, float Y)? _tipPosition;
    private static Vector3 _mouse;
    private static bool _leaving, _resumeAfterZoom;

    private sealed class Bar(RuntimeObject root, Monster monster)
    {
        internal readonly RuntimeObject Root = root;
        internal readonly Monster Owner = monster;
        internal readonly RuntimeObject[] Labels = new RuntimeObject[monster.Skills.Count];
        internal readonly (int Left, int Total)[] Values = new (int, int)[monster.Skills.Count];
        internal bool Seen;
        internal (float X, float Y)? Position;
    }

    private static void Create(Bar bar, RuntimeObject plate)
    {
        var root = bar.Root;
        root.Set("touchable", false);
        SmoothShape.Create(root, 0, 0, Step * bar.Labels.Length + 2, 28, new Color32(69, 69, 69, 255), 14, 14, 14, 14, 2);
        const float digitWidth = 36;
        var scale = 1f;
        for (var i = 0; i < bar.Labels.Length; i++)
        {
            var x = 5 + i * Step;
            NativeUi.Icon(root, "时间", x, 4, 20);
            var label = bar.Labels[i] = NativeUi.Label(root, "", x + 22, 0, digitWidth, 28, 24);
            NativeUi.CopyTextFormat(label, plate.Field("txt_HP")!);
            label.Set("UBBEnabled", true);
            // Measure the widest digit pair once so a narrow 1 cannot enlarge the entire fraction.
            if (i == 0)
            {
                label.Set("singleLine", false);
                label.Set("autoSize", 1);
                label.Set("text", ClockSamples);
                scale = digitWidth / Math.Max(digitWidth, label.Get<float>("textWidth"));
                label.Set("text", "");
                label.Set("autoSize", 0);
            }
            label.Call("SetSize", digitWidth / scale, 28 / scale);
            label.Call("SetScale", scale, scale);
            label.Set("color", Color.white);
            label.Set("verticalAlign", 1);
            label.Set("singleLine", true);
        }
    }

    internal static void Show(RuntimeObject ui, RuntimeObject player)
    {
        if (_room == null) return;
        try
        {
            if (Find(player.Field("player")) is not { Skills.Count: > 0 } monster) return;
            if (!Bars.TryGetValue(ui.Pointer, out var bar) || bar.Owner != monster || bar.Root.Get<bool>("isDisposed"))
            {
                if (bar != null) Remove(ui.Pointer);
                bar = new Bar(NativeUi.Component(ui, Step * monster.Skills.Count + 2, 28), monster);
                Bars[ui.Pointer] = bar;
                Create(bar, ui);
            }
            // A value first seen after reopening has no cast date. Keep the dated snapshot.
            // shortcut: if both presentations finish between frames only a changed primary survives, prefer a retained history if added.
            if (_replay == null) monster.ObservePrimary(player, baseline: bar.Position == null || _resumeAfterZoom || monster.LastNative == null);
            bar.Seen = true;
            var name = ui.Field("txt_Name")!;
            var number = ui.Field("txt_Number")!;
            var right = name.Get<float>("xMin") + name.Get<float>("width");
            if (GameUi.Visible(number)) right = Math.Max(right, number.Get<float>("xMin") + number.Get<float>("width"));
            var x = right + 8;
            var y = name.Get<float>("yMin") + (name.Get<float>("height") - 28) / 2 + 2;
            if (bar.Position != (x, y)) { bar.Root.Call("SetXY", x, y); bar.Position = (x, y); }

            for (var i = 0; i < monster.Skills.Count; i++)
            {
                var skill = monster.Skills[i];
                var left = skill.Left(_round);
                if (bar.Values[i] == (left, skill.Total)) continue;
                if ((bar.Values[i].Total > 9) != (skill.Total > 9))
                    bar.Labels[i].Set("autoSize", skill.Total > 9 ? 3 : 0);
                bar.Labels[i].Set("text", ClockText(left, skill.Total));
                bar.Values[i] = (left, skill.Total);
            }
        }
        catch (Exception ex) { Fail(ex); }
    }

    private static string Local(int key)
    {
        var texts = RuntimeObject.StaticCall(_config, "get_STRSkill")?.Get("LocalDict");
        return texts?.Result<bool, int>("ContainsKey", key) == true
            ? RuntimeObject.StaticCall(RuntimeObject.FindClass("UI", "UIHelper"), "GetLocal", key,
                RuntimeObject.EnumValue("UI", "UIStringType", "Skill"))?.String() ?? "" : "";
    }

    private static string Description(int key)
    {
        var text = Regex.Replace(Local(key), @"\[/?color(?:=[^\]]*)?\]", "");
        return RuntimeObject.StaticCall(RuntimeObject.FindClass("UI", "CommonUIManager"), "MatchSkillTextContent", text, _difficulty)!.String();
    }

    private static void StyleTitle(RuntimeObject title, bool selected)
    {
        NativeUi.InheritText(title, dark: !selected);
        ModUi.Plain(title);
    }

    private static void Open(Bar bar, int index, float now)
    {
        Hide();
        _active = bar;
        _started = _slide = now;
        _from = _selected = index;
        _shown = -1;
        _lastSlot = _lastAlpha = -1;
        _tipPosition = null;
        _ring = NativeUi.Component(bar.Root, 70, 32);
        _ring.Set("touchable", false);
        SmoothShape.Create(_ring, 0, 0, 70, 32, Color.clear, 16, 16, 16, 16, 2, Ink);
        SmoothShape.Create(_ring, 1.5f, 1.5f, 67, 29, Color.clear, 15, 15, 15, 15, 2.5f, Yellow);
        _tip = NativeUi.Component(GameUi.Root!, Width, 100);
        _tip.Set("sortingOrder", 28000); // Same layer as Battle Status, above field arrows and below settings.
        _tip.Set("touchable", false);
        _shadow = SmoothShape.Create(_tip, 3, 5, Width, 100, new Color32(0, 0, 0, 112), 17, 17, 17, 17);
        _background = SmoothShape.Create(_tip, 0, 0, Width, 100, new Color32(51, 51, 51, 255), 17, 17, 17, 17, 3, Ink);
        SmoothShape.Create(_tip, 5, 5, Width - 10, 36, new Color32(26, 25, 28, 255), 12, 12, 12, 12);
        var slot = (Width - 14) / bar.Labels.Length;
        _highlight = SmoothShape.Create(_tip, 7, 7, slot, 32, Yellow, 10, 10, 10, 10);
        _titles = new RuntimeObject[bar.Labels.Length];
        var scale = 1f;
        for (var i = 0; i < _titles.Length; i++)
        {
            var title = _titles[i] = NativeUi.Label(_tip, "", 15 + i * slot, 7, slot - 16, 32, 20);
            title.Set("singleLine", true);
            title.Set("autoSize", 1);
            title.Set("verticalAlign", 1);
            title.Set("text", Local(bar.Owner.Skills[i].Name));
            StyleTitle(title, i == index);
            scale = Math.Min(scale, (slot - 16) / Math.Max(1, title.Get<float>("textWidth")));
        }
        foreach (var title in _titles)
        {
            title.Set("autoSize", 0);
            title.Call("SetSize", (slot - 16) / scale, 32 / scale);
            title.Call("SetScale", scale, scale);
        }
        if (_buffTemplate == null || _buffTemplate.Get<bool>("isDisposed"))
            _buffTemplate = NativeUi.Create("Common", "Com_BuffInfoItem")
                ?? throw new TypeLoadException("Common/Com_BuffInfoItem");
        _body = NativeUi.Label(_tip, "", 15, 48, Width - 30, 25, 18);
        _body.Set("align", 0);
        _body.Set("singleLine", false);
        _body.Set("autoSize", 2);
        NativeUi.CopyTextFormat(_body, _buffTemplate.Field("txt_Desc")!);
        _body.Set("UBBEnabled", true);
    }

    private static void Resize(float height)
    {
        _height = height;
        _background!.Call("SetSize", Width, height);
        _shadow!.Call("SetSize", Width, height);
        _tip!.Call("SetSize", Width, height);
    }

    private static float Ease(float t)
    {
        var u = 1 - Math.Clamp(t, 0, 1);
        return 1 - u * u * u;
    }

    internal static void Hover()
    {
        if (Bars.Count == 0) return;
        try
        {
            if (!Application.isFocused) { Hide(); return; }
            var now = Time.unscaledTime;
            if (now >= _until || now >= _nextMove && _mouse != Input.mousePosition)
            {
                _mouse = Input.mousePosition;
                _nextMove = now + 1f / 30;
                _until = now + (_active == null ? .15f : .04f);
                var mouse = NativeUi.Pointer();
                Bar? hit = null;
                var slot = 0;
                var best = float.PositiveInfinity;
                foreach (var bar in Bars.Values)
                {
                    if (bar.Root.Get<bool>("isDisposed")) continue;
                    var p = bar.Root.Result<Vector2, Vector2>("GlobalToLocal", mouse);
                    if (!(p.y >= 0 && p.y < 28 && p.x >= 0 && p.x < Step * bar.Labels.Length + 2) || !GameUi.Visible(bar.Root)) continue;
                    var i = Math.Min((int)(p.x / Step), bar.Labels.Length - 1);
                    var distance = Math.Abs(p.x - (34 + Step * i)) + Math.Abs(p.y - 14);
                    if (distance < best) { best = distance; hit = bar; slot = i; }
                }
                if (hit != null)
                {
                    if (hit != _active || _leaving) Open(hit, slot, now);
                    else if (slot != _selected)
                    {
                        _from += (_selected - _from) * Ease((now - _slide) / .16f);
                        _selected = slot;
                        _slide = now;
                    }
                }
                else if (_active != null && !_leaving) { _leaving = true; _started = now; }
            }
            if (_active == null) return;
            if (!GameUi.Visible(_active.Root) || _tip!.Get<bool>("isDisposed") || _ring!.Get<bool>("isDisposed"))
            { Hide(); return; }
            var alpha = _leaving ? _opacity * (1 - Ease((now - _started) / .16f)) : _opacity = Ease((now - _started) / .2f);
            if (_leaving && alpha <= 0) { Hide(); return; }
            var u = _from + (_selected - _from) * Ease((now - _slide) / .16f);
            var next = (int)Math.Round(u);
            if (_shown != next)
            {
                if (_shown >= 0)
                {
                    StyleTitle(_titles[_shown], selected: false);
                    StyleTitle(_titles[next], selected: true);
                }
                var content = Description(_active.Owner.Skills[next].Description);
                _body!.Set("text", Regex.Replace(content, @"\[/?url(?:=[^\]]*)?\]", "").Replace("[color=#FFB425]", "[color=#FFDF54]"));
                _ = _body.Get<float>("textHeight"); // Populate parsedText before ModFont checks the whole phrase.
                ModFont.Track(_body, _shown < 0);
                Resize(62 + _body.Get<float>("textHeight"));
                PrepareArt(content, _active.Owner.Kind, now);
                _shown = next;
            }
            if (!_leaving && (_loading || _portrait != null)) FinishArt(now);
            if (u != _lastSlot)
            {
                _highlight!.Call("SetXY", 7 + (Width - 14) * u / _titles.Length, 7f);
                _ring.Call("SetXY", -1 + Step * u, -2f);
                _lastSlot = u;
            }
            if (alpha != _lastAlpha)
            {
                _ring.Set("alpha", alpha);
                _tip.Set("alpha", alpha);
                _lastAlpha = alpha;
            }
            var root = GameUi.Root!;
            var at = _active.Root.Result<Vector2, Vector2>("TransformPoint", UnityMath.V2(1 + Step * _titles.Length / 2 - 10, 0), root);
            var y = at.y - _height - 14;
            if (y < 8) y = _active.Root.Result<Vector2, Vector2>("TransformPoint", UnityMath.V2(0, 28), root).y + 14;
            var x = Math.Clamp(at.x - Width / 2, 8, Math.Max(8, root.Get<float>("width") - Width - 8));
            y = Math.Clamp(y + 12 * (1 - alpha), 8, Math.Max(8, root.Get<float>("height") - _height - 8));
            if (_tipPosition != (x, y)) { _tip.Call("SetXY", x, y); _tipPosition = (x, y); }
        }
        catch (Exception ex) { Fail(ex); }
    }

    internal static void Hide()
    {
        if (FieldIndicatorOpacity.Hidden) _resumeAfterZoom = true;
        if (_active == null) return;
        GameUi.Dispose(_tip);
        GameUi.Dispose(_ring);
        _sheet = _icons = _portrait = null;
        Terms.Clear();
        _loading = false;
        _tip = _ring = _body = _shadow = _background = _highlight = null;
        _titles = Array.Empty<RuntimeObject>();
        _active = null;
        _leaving = false;
    }

    private static void Remove(IntPtr key)
    {
        if (!Bars.Remove(key, out var bar)) return;
        if (_active == bar) Hide();
        GameUi.Dispose(bar.Root);
    }

    internal static void Sweep()
    {
        _resumeAfterZoom = false;
        Stale.Clear();
        foreach (var (key, bar) in Bars)
            if (!bar.Seen) Stale.Add(key); else bar.Seen = false;
        foreach (var key in Stale) Remove(key);
    }

    internal static void Clear(bool reset)
    {
        if (!reset && Bars.Count == 0) return;
        Hide();
        foreach (var bar in Bars.Values) GameUi.Dispose(bar.Root);
        Bars.Clear();
        if (!reset) return;
        GameUi.Dispose(_buffTemplate);
        _buffTemplate = null;
        Monsters.Clear();
        _room = _battle = _replay = _frames = _queue = _lastMessage = _roster = null;
        _checkAt = 0;
    }
}
