using System.Text.RegularExpressions;
using UnityEngine;

namespace BetterAstralParty;

internal static partial class FieldMonsterSkills
{
    private sealed class Term(string text, string key)
    {
        internal readonly string Text = text, Key = key;
        internal RuntimeObject? Root, Loader, Frame;
        internal BuffArt? Art;
        internal bool Loaded, Settled;
        internal Color Accent = new Color32(255, 223, 84, 255);
        internal readonly List<(RuntimeObject Label, RuntimeObject Underline)> Runs = new();
    }

    private static readonly List<Term> Terms = new();
    private static RuntimeObject? _sheet, _icons, _portrait;
    private static string _words = "", _boss = "";
    private static bool _loading;
    private static float _deadline;

    private static RuntimeObject ArtLoader(RuntimeObject parent)
    {
        var loader = RuntimeObject.New(RuntimeObject.FindClass("UI", "TextureLoader"));
        parent.Call("AddChild", loader);
        loader.Set("touchable", false);
        loader.Set("fill", 1);
        loader.Set("align", 1);
        loader.Set("verticalAlign", 1);
        loader.Call("SetSize", 19f, 19f);
        loader.Call("SetXY", 1.5f, 1.5f);
        return loader;
    }

    private static void PreparePortrait(int kind)
    {
        try
        {
            FieldMonsterTint.BeginHover();
            _boss = Item("get_Monster", kind)?.Get("CharacterMap")?.String() ?? "";
            if (_boss.Length > 0 && !FieldMonsterTint.Known(_boss))
            {
                _portrait = ArtLoader(_tip!);
                _portrait.Set("visible", false);
                _portrait.Set("url", _boss);
            }
            else SmoothShape.Fill(_highlight!, FieldMonsterTint.Accent(_boss, true, Yellow));
        }
        catch (Exception ex)
        {
            GameUi.Dispose(_portrait);
            _portrait = null;
            Plugin.Diagnostics.Error("MonsterSkills.portrait", ex);
        }
    }

    private static void PrepareArt(string content, int kind, float now)
    {
        GameUi.Dispose(_sheet);
        GameUi.Dispose(_icons);
        _sheet = _icons = null;
        Terms.Clear();
        _body!.Set("visible", true);
        _deadline = now + 1;
        try
        {
            if (_shown < 0) PreparePortrait(kind);
            // Keep the formatter's reference boundaries, including repeated names and attached particles.
            _words = Regex.Replace(content, @"\[url=(Buff|Card):(\d+)\]\[color=#FFB425\](.+?)\[/color\]\[/url\]", m =>
            {
                var buff = m.Groups[1].Value == "Buff";
                var key = int.TryParse(m.Groups[2].Value, out var id)
                    ? Item(buff ? "get_Buff" : "get_Card", id)?.Get(buff ? "Icon" : "Image")?.String() : null;
                Terms.Add(new Term(m.Groups[3].Value, key ?? ""));
                return "\uFFFC";
            });
            if (Terms.Count > 0 && !content.Contains('\uFFFC') && !Regex.IsMatch(_words, @"\[/?(?:url|color)[=\]]"))
            {
                _icons = NativeUi.Component(_tip!, Width, 100);
                _icons.Set("touchable", false);
                foreach (var term in Terms)
                {
                    if (term.Key.Length == 0) continue;
                    var root = term.Root = NativeUi.Component(_icons, 22, 22);
                    root.Set("visible", false);
                    root.Call("SetPivot", .5f, .5f, true);
                    root.Set("rotation", -9f);
                    SmoothShape.Create(root, -1, -1, 24, 24, Ink, 6, 6, 6, 6);
                    term.Frame = SmoothShape.Create(root, 0, 0, 22, 22, Yellow, 5, 5, 5, 5);
                    try
                    {
                        term.Loader = ArtLoader(root);
                        term.Art = new BuffArt(term.Loader);
                        term.Art.Show(term.Key);
                    }
                    catch (Exception ex) { OmitIcon(term, ex); }
                }
                BuffArt.Settle();
            }
            _loading = _icons != null;
        }
        catch (Exception ex) { ArtFailed(ex); }
    }

    private static void OmitIcon(Term term, Exception? error = null)
    {
        term.Root!.Set("visible", false);
        term.Loader = null;
        term.Loaded = false;
        if (error != null) Plugin.Diagnostics.Error("MonsterSkills.icon", error);
    }

    private static bool PortraitReady()
    {
        try { return _portrait!.Get("texture") is { } face && FieldMonsterTint.Ready(_boss, face); }
        catch (Exception ex) { Plugin.Diagnostics.Error("MonsterSkills.portrait", ex); return true; }
    }

    private static void ArtFailed(Exception ex)
    {
        _loading = false;
        GameUi.Dispose(_portrait);
        _portrait = null;
        _sheet?.Set("visible", false);
        _icons?.Set("visible", false);
        _body!.Set("visible", true);
        Plugin.Diagnostics.Error("MonsterSkills.art", ex);
    }

    private static void FinishArt(float now)
    {
        try
        {
            if (_portrait != null && (now >= _started + 1 || PortraitReady()))
            {
                if (now < _started + 1)
                    SmoothShape.Fill(_highlight!, FieldMonsterTint.Accent(_boss, true, Yellow));
                GameUi.Dispose(_portrait);
                _portrait = null;
            }
            if (!_loading) return;
            // Poll may have populated the shared cache this frame. Freeze the display before consulting it.
            var layout = _sheet == null;
            _loading = false;
            if (now < _deadline)
            {
                foreach (var term in Terms)
                {
                    if (term.Loader == null || term.Settled) continue;
                    try
                    {
                        if (term.Loader.Get("texture") is not { } icon || icon.Get("nativeTexture") == null)
                        {
                            _loading = true;
                            continue;
                        }
                        if (!term.Loaded)
                        {
                            term.Art!.Tick();
                            term.Loaded = layout = true;
                            term.Root!.Set("visible", true);
                        }
                        if (!FieldMonsterTint.Ready(term.Key, icon)) { _loading = true; continue; }
                        term.Settled = true;
                        term.Accent = FieldMonsterTint.Accent(term.Key, false, term.Accent);
                        if (layout) continue;
                        SmoothShape.Fill(term.Frame!, term.Accent);
                        foreach (var (label, underline) in term.Runs)
                        {
                            label.Set("color", term.Accent);
                            SmoothShape.Fill(underline, term.Accent);
                        }
                    }
                    catch (Exception ex)
                    {
                        layout |= term.Loaded;
                        OmitIcon(term, ex);
                    }
                }
            }
            if (!layout) return;
            BuffArt.Settle();
            GameUi.Dispose(_sheet);
            _sheet = NativeUi.Component(_tip!, Width, 100);
            _sheet.Set("touchable", false);
            foreach (var term in Terms) term.Runs.Clear();
            LayoutTerms(_sheet);
        }
        catch (Exception ex) { ArtFailed(ex); }
    }

    private static void LayoutTerms(RuntimeObject sheet)
    {
        const float available = Width - 30;
        var korean = Regex.IsMatch(_words, "[가-힣]") || Terms.Any(t => Regex.IsMatch(t.Text, "[가-힣]"));
        var line = korean ? 27f : 29f;
        var y = 63f;
        var x = 0f;
        var index = 0;
        var pending = "";
        var start = 0f;
        RuntimeObject Label(float left, float width)
        {
            var label = NativeUi.Label(sheet, "", 13 + left, y - line / 2, width + 4, line, 18);
            label.Set("align", 0);
            label.Set("singleLine", true);
            label.Set("verticalAlign", 1);
            NativeUi.CopyTextFormat(label, _body!);
            return label;
        }
        var measure = Label(0, available);
        measure.Set("visible", false);
        measure.Set("autoSize", 1);
        var widths = new Dictionary<string, float> { [""] = 0 };
        float Measure(string text)
        {
            if (widths.TryGetValue(text, out var width)) return width;
            measure.Set("text", text);
            return widths[text] = Math.Max(0, measure.Get<float>("textWidth") - 4);
        }
        void Flush()
        {
            if (pending.Length == 0) return;
            var label = Label(start, x - start);
            label.Set("text", pending);
            ModFont.Track(label, true);
            pending = "";
        }
        void NextLine() { Flush(); x = 0; y += line; }
        void Draw(string text, Term? term)
        {
            while (text.Length > 0)
            {
                var part = text;
                if (Measure(text) > available - x)
                {
                    var end = 0;
                    foreach (var at in System.Globalization.StringInfo.ParseCombiningCharacters(text))
                    {
                        if (at == 0) continue;
                        if (Measure(text[..at]) > available - x) break;
                        end = at;
                    }
                    if (end == 0 && x > 0) { NextLine(); continue; }
                    if (end > 0) part = text[..end];
                }
                var length = Math.Min(available - x, Measure(part));
                if (term != null)
                {
                    var label = Label(x, length);
                    label.Set("text", part);
                    label.Set("color", term.Accent);
                    ModFont.Track(label, true);
                    var underline = SmoothShape.Create(sheet, 15 + x, y + (korean ? 10 : 13), length, 2, term.Accent, 1, 1, 1, 1);
                    term.Runs.Add((label, underline));
                }
                else
                {
                    if (pending.Length == 0) start = x;
                    pending += part;
                }
                x += length;
                text = text[part.Length..];
                if (text.Length > 0) NextLine();
            }
        }
        var space = Measure(" ");
        var gap = "";
        foreach (Match word in Regex.Matches(_words, @"\n|[^\S\n]+|\S+"))
        {
            if (word.Value == "\n") { NextLine(); gap = ""; continue; }
            if (char.IsWhiteSpace(word.Value[0])) { gap = word.Value; continue; }
            var parts = word.Value.Split('\uFFFC');
            var width = parts.Sum(Measure);
            for (var i = 0; i < parts.Length - 1; i++)
            {
                var term = Terms[index + i];
                width += Measure(term.Text) + (term.Loaded ? 26 : 0);
            }
            if (x > 0 && x + space * gap.Length + width > available) NextLine();
            if (x > 0)
            {
                if (pending.Length > 0) pending += gap;
                x += space * gap.Length;
            }
            gap = "";
            for (var i = 0; i < parts.Length; i++)
            {
                if (i > 0)
                {
                    Flush();
                    var term = Terms[index++];
                    if (term.Loaded)
                    {
                        if (x + 26 + Measure(term.Text) > available && x > 0) NextLine();
                        term.Root!.Call("SetXY", 15 + x + 11, y);
                        SmoothShape.Fill(term.Frame!, term.Accent);
                        x += 26;
                    }
                    Draw(term.Text, term);
                }
                Draw(parts[i], null);
            }
        }
        Flush();
        GameUi.Dispose(measure);
        Resize(y + 26);
        _body!.Set("visible", false);
        sheet.Set("visible", true);
    }
}
