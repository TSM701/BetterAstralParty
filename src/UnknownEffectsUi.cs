using UnityEngine;

namespace BetterAstralParty;

// The game's buff icons as Combat Status shows them: a native Button_Buff of our own, only its icon loader filled, never RefreshBuff.
internal static class BuffIcons
{
    internal static RuntimeObject Create(RuntimeObject parent, float size)
    {
        var icon = NativeUi.Create("Common_Internal", "Button_Buff") ?? throw new InvalidOperationException("Required buff icon unavailable");
        icon.Set("touchable", false);
        icon.Set("visible", false);
        foreach (var name in new[] { "txt_Num", "txt_Round" }) icon.Field(name)?.Set("visible", false);
        var scale = size / Math.Max(icon.Get<float>("width"), icon.Get<float>("height"));
        icon.Call("SetScale", scale, scale);
        parent.Call("AddChild", icon);
        return icon;
    }

    internal static RuntimeObject? Config(int id) =>
        RuntimeObject.StaticCall(RuntimeObject.FindClass("UI", "UIHelper"), "GetBuffConfigure", id);

    // art: makes the picture of a small icon sharp; its Tick follows until the picture has loaded.
    internal static bool Show(RuntimeObject icon, int id, float x, float y, BuffArt? art = null)
    {
        var url = Config(id)?.Get("Icon")?.String();
        icon.Set("visible", !string.IsNullOrEmpty(url));
        if (string.IsNullOrEmpty(url)) return false;
        if (art != null) art.Show(url); else icon.Field("loader_Icon")!.Set("url", url);
        NativeUi.Position(icon, x, y, icon.Get<float>("scaleX"));
        return true;
    }
}

// Hover help under the KO view's "?" for effects the combat model does not count: what the mark means, each effect's native icon and
// name, and the hovered effect's native description. It stays open while the pointer is over the mark or the help
// itself, and opens once by itself the first time uncounted effects appear (remembered in the settings file).
// Since 2026-11-16 its title sits in the notes' light grey header band with a light grey "?" (NoteUi, user-chosen with
// Received Likes' muted note); the body keeps the panel opacity setting, so it has no shadow.
internal sealed class UnknownEffectsHelp
{
    private const float Width = 380, Padding = 14, ItemHeight = 30, HoverDelay = 0.15f, AutoSeconds = 4;
    private const float Band = 42, Ring = 3, Radius = 18, BodyTop = Band + 10;
    private readonly RuntimeObject _panel, _title, _body, _detail, _ring;
    private readonly NativeUi.Surface _background;
    private readonly List<(RuntimeObject Icon, BuffArt Art, RuntimeObject Name)> _items = new();
    private (int[] Ids, int Detail, int Language)? _drawn;
    private float _hoverSince = -1, _autoUntil;

    internal UnknownEffectsHelp(RuntimeObject parent)
    {
        _panel = NativeUi.Component(parent, Width, 120);
        _panel.Set("touchable", false);
        _panel.Set("visible", false);
        _background = new NativeUi.Surface(_panel, Width, 120);
        // The band covers the top of the panel's ring and a ring copy goes back over it, hiding the band's edge.
        SmoothShape.Create(_panel, Ring / 2, Ring / 2, Width - Ring, Band - Ring / 2, NoteUi.Grey, Radius - Ring / 2, Radius - Ring / 2, 0f, 0f);
        SmoothShape.Create(_panel, Ring, Band, Width - 2 * Ring, 2.5f, Color.black, 0f, 0f, 0f, 0f);
        _ring = SmoothShape.Create(_panel, 0f, 0f, Width, 120, new Color(0f, 0f, 0f, 0f), Radius, Radius, Radius, Radius, Ring, Color.black);
        NoteUi.Badge(_panel, Padding + NoteUi.BadgeRadius, Band / 2 + 1, NoteUi.BadgeRadius);
        _title = NoteUi.Text(_panel, "", Padding + 30, 1 - NoteUi.BandTitleLift * 18, Width - 2 * Padding - 30, Band, 18, NoteUi.Ink);
        _body = NativeUi.Label(_panel, "", Padding, BodyTop, Width - 2 * Padding, 40, 15, dark: true);
        _body.Set("autoSize", 2);
        // Each name starts right beside its icon (2026.11.2-dev.13 in a real match showed it centred across the panel).
        for (var i = 0; i < 4; i++)
        {
            var name = NativeUi.Label(_panel, "", 0, 0, Width - 2 * Padding - 30, 26, 15, dark: true);
            name.Set("align", 0);
            name.Set("verticalAlign", 1);
            var icon = BuffIcons.Create(_panel, 22);
            _items.Add((icon, new BuffArt(icon.Field("loader_Icon")!), name));
        }
        // RefreshHyperlinkDesc takes a rich text field (the Combat Status tooltip's native txt_Desc is one).
        _detail = GameUi.NewLabel(_panel, "", 14, rich: true, dark: true);
        _detail.Call("SetXY", Padding, 0f);
        _detail.Call("SetSize", Width - 2 * Padding, 40f);
        _detail.Set("autoSize", 2);
    }

    // The help has its own session breaker: its failure hides only the help, never the dice indicator or the advice.
    private const string Feature = "UnknownEffectsHelp";

    // mark: the "?"; the help hangs with its top middle at (x, y).
    internal void Tick(int[] ids, RuntimeObject mark, float x, float y, float scale)
    {
        if (!Compatibility.Allowed(Feature)) return;
        try { TickCore(ids, mark, x, y, scale); }
        catch (Exception ex) { Compatibility.Block(Feature, ex, Hide); }
    }

    private void TickCore(int[] ids, RuntimeObject mark, float x, float y, float scale)
    {
        var now = Time.unscaledTime;
        if (ids.Length == 0) { _hoverSince = -1; _autoUntil = 0; Hide(); return; }
        if (!Plugin.UnknownHelpSeen.Value) { Plugin.UnknownHelpSeen.Value = true; _autoUntil = now + AutoSeconds; }
        var point = NativeUi.Pointer();
        // Only an open help keeps itself open; a hidden one still has its rectangle under a resting pointer.
        var overHelp = _panel.Get<bool>("visible") && NativeUi.Contains(_panel, point);
        var overMark = NativeUi.Contains(mark, point);
        if (overMark || overHelp) { if (_hoverSince < 0) _hoverSince = now; } else _hoverSince = -1;
        var open = overHelp || overMark && now - _hoverSince >= HoverDelay || now < _autoUntil;
        if (!open) { Hide(); return; }
        Draw(ids, overHelp ? IconAt(ids, point) : 0);
        for (var i = 0; i < ids.Length && i < _items.Count; i++) _items[i].Art.Tick();
        BuffArt.Settle();
        _panel.Call("SetScale", scale, scale);
        _panel.Call("SetXY", x - Width / 2 * scale, y);
        _background.Refresh();
        _panel.Set("visible", true);
    }

    private int IconAt(int[] ids, Vector2 point)
    {
        for (var i = 0; i < ids.Length && i < _items.Count; i++)
            if (NativeUi.Contains(_items[i].Icon, point) || NativeUi.Contains(_items[i].Name, point)) return ids[i];
        return 0;
    }

    private void Draw(int[] ids, int detail)
    {
        if (_drawn is { } drawn && drawn.Ids.SequenceEqual(ids) && drawn.Detail == detail && drawn.Language == ModText.Revision) return;
        _drawn = (ids, detail, ModText.Revision);
        _title.Set("text", ModText.Text("미반영 효과"));
        _body.Set("text", ModText.Text("이 효과는 아직 모드 계산에 들어가지 않습니다. 위 조건은 이 효과를 빼고 계산해서 실제 결과와 다를 수 있습니다."));
        var y = BodyTop + _body.Get<float>("textHeight") + 10;
        for (var i = 0; i < _items.Count; i++)
        {
            var (icon, art, name) = _items[i];
            var shown = i < ids.Length && BuffIcons.Show(icon, ids[i], Padding, y + 2, art);
            name.Set("visible", shown);
            if (!shown) { icon.Set("visible", false); continue; }
            name.Set("text", Local(BuffIcons.Config(ids[i]), "NameId"));
            name.Call("SetXY", Padding + 30, y);
            y += ItemHeight;
        }
        var config = detail == 0 ? null : BuffIcons.Config(detail);
        _detail.Set("visible", config != null);
        if (config != null)
        {
            _detail.Call("SetXY", Padding, y + 4);
            // Native rich description (keywords, colours), same renderer as the Combat Status tooltip.
            RuntimeObject.StaticCall(RuntimeObject.FindClass("UI", "CommonUIManager"), "RefreshHyperlinkDesc",
                Local(config, "DescId"), _detail, BattleStatusUi.Difficulty);
            ModFont.Track(_detail);
            y += 8 + _detail.Get<float>("textHeight");
        }
        var height = y + Padding;
        _panel.Call("SetSize", Width, height);
        _background.Resize(Width, height);
        _ring.Call("SetSize", Width, height);
    }

    private static string Local(RuntimeObject? config, string property)
    {
        var id = config?.Get<int>(property) ?? 0;
        return id <= 0 ? "" : RuntimeObject.StaticCall(RuntimeObject.FindClass("UI", "UIHelper"), "GetLocal", id,
            RuntimeObject.EnumValue("UI", "UIStringType", "Buff"))?.String() ?? "";
    }

    internal void Hide()
    {
        if (_panel.Get<bool>("visible")) _panel.Set("visible", false);
    }
}
