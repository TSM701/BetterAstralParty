using UnityEngine;

namespace BetterAstralParty;

// BOT Marker (user-designed 2026-12-08, .agents/skills/bap-guide/references/rules/bot-marker.md, drafts in artifacts/cc/bot-badge): on every PvE player
// bar (PlayerBars) of a player seen as a person who lost the connection or was replaced by a bot in this match,
// a BOT tag after the nickname and the connection-lost icon right of the bar, both
// popping in; on reconnect the tag closes and the icon's red X turns into a green check before it closes (R2). While ours
// shows, the native offline icon (n85 image, n86 graph) is hidden by alpha; a bar ours cannot be placed on, the setting
// OFF, PvP, a preview, cleanup and a failure leave or give back the native icon as the game has it. Native input, layout
// and the online controller are never changed, except by the development debug key.
internal static class BotMarkerUi
{
    internal const string Feature = "BotMarker";
    // Bar units (UICom_PlayerInfo). The tag is 26 high, 5 past the nickname's last glyph (the field's 2-unit gutter
    // included in its width), its bottom on the border's top (n83), one unit above the bar's black edge: centred on the
    // nickname it floated 3-4 units above the bar (user, 2026-12-08). BOT is the rank label's face at 21 (the bold nickname
    // face at 21 gave a 16-unit cap height).
    // The icon is 40 across, 4 right of the bar's border (n83) and centred on it, clear of the portrait and the panel.
    private const float TagHeight = 26, TagGap = 3, TagPad = 7.8f, TagRadius = 3, TagRim = 1.5f, IconSize = 40, IconGap = 4;
    private const int TextSize = 21, MaskSize = 80;
    // The rank face's middle-aligned line sets BOT's caps 3 units below the box's middle (in game, 2026-12-08: 7 units
    // above the caps and none below), so its label sits that much higher.
    private const float RankFaceLift = 3;
    private static readonly Color TagFill = new(40 / 255f, 27 / 255f, 18 / 255f, 236 / 255f), TagRimColor = new(176 / 255f, 106 / 255f, 46 / 255f, 1f),
        TagInk = new(243 / 255f, 172 / 255f, 96 / 255f, 1f), Black = new(24 / 255f, 20 / 255f, 20 / 255f, 1f), White = new(1f, 1f, 1f, 1f),
        Gray = new(190 / 255f, 193 / 255f, 204 / 255f, 1f), Red = new(226 / 255f, 58 / 255f, 48 / 255f, 1f), Green = new(66 / 255f, 196 / 255f, 80 / 255f, 1f);
    private static readonly bool DevelopmentBuild = Plugin.Version.Contains("-dev.", StringComparison.Ordinal);

    private sealed class Bar
    {
        internal RuntimeObject Owner = null!;
        internal readonly BotMarkerPlan.State State = new();
        internal RuntimeObject? Name, Border, NativeImage, NativeGraph, Online;
        internal bool Unsupported, Moving;
        internal RuntimeObject? Tag, Icon, Plug, Cross, Check;
        internal (float, float, float, float) Layout = (float.NaN, 0, 0, 0);
        internal readonly (float Alpha, float Scale)[] Applied = { (-1, -1), (-1, -1), (-1, -1), (-1, -1) };
        // The native alphas hidden by us (NaN while not hidden), and the debug key's online page (-1: the game's).
        internal float ImageAlpha = float.NaN, GraphAlpha = float.NaN;
        internal int SimulatedPage = -1;
        internal bool? RealOnline;
    }

    private static readonly Dictionary<IntPtr, Bar> Bars = new();
    private static readonly HashSet<IntPtr> Seen = new();
    private static readonly List<IntPtr> Stale = new();
    private static BotMarkerRoster? _roster;
    private static (IntPtr Room, long Id, long Start, bool Live) _match;
    // Development debug key: player -> step (0 disconnect, 1 reconnect, 2 original bot offline).
    private static readonly Dictionary<long, int> Simulated = new();
    private static readonly string[] Steps = { "disconnect", "reconnect", "original-bot-offline" };
    private static IntPtr _logicClass, _stageClass;
    private static float _scanAt;

    internal static void Tick()
    {
        // A preview (the development menu's settingUnavailable) gates the feature without cleanup, so the native icon comes back here.
        if (!Compatibility.Allowed(Feature)) { if (Bars.Count > 0) Clear(); return; }
        try
        {
            if (!Plugin.BotMarker.Value || GameUi.Root == null) { if (Bars.Count > 0) Clear(); return; }
            var now = Time.unscaledTime;
            if (DevelopmentBuild) DebugKey();
            if (now >= _scanAt) { _scanAt = now + 0.2f; Scan(now); }
            // Per frame only while a part moves, and once more to settle its last values.
            foreach (var bar in Bars.Values)
                if (bar.Moving || BotMarkerPlan.Moving(bar.State, now)) Animate(bar, now);
        }
        catch (Exception ex) { Compatibility.Block(Feature, ex, Clear); }
    }

    private static void Scan(float now)
    {
        if (_logicClass == IntPtr.Zero) _logicClass = RuntimeObject.FindClass("GameLogic", "GameLogicManager");
        var logic = RuntimeObject.StaticField(_logicClass, "_inst");
        var room = logic?.Get("room")?.Get("curRoomInfo");
        var info = room?.Field("info");
        if (logic == null || info == null || !VisibleCombatAdvisor.IsPve(info.Get<int>("MapType"))) { if (Bars.Count > 0) Clear(); return; }
        var players = PlayerBars.Find(logic);
        if (players.Count != 0)
        {
            var live = logic.Get("replay")?.Get("Session")?.Get<bool>("IsReplay") == false
                && logic.Get("watch")?.Call("PlayerIsWatcher")?.Value<bool>() == false;
            var match = (Room: room!.Pointer, Id: info.Get<long>("Id"), Start: info.Get<long>("StartTime"), Live: live);
            if (_roster == null || match != _match)
            {
                Clear();
                _match = match;
                _roster = new BotMarkerRoster(match.Id, match.Start, live, StartupGuard.Directory, line => Plugin.Diagnostics.Write(line));
            }
            else _roster.Load();
        }
        Seen.Clear();
        foreach (var (owner, data) in players)
        {
            Seen.Add(owner.Pointer);
            var fresh = !Bars.TryGetValue(owner.Pointer, out var bar);
            // A disposed bar, or a new one at its address (its nickname field is then the old, disposed one), starts over.
            if (!fresh && (bar!.Owner.Get<bool>("isDisposed") || bar.Name != null && bar.Name.Get<bool>("isDisposed"))) { Drop(bar); fresh = true; }
            if (fresh) Bars[owner.Pointer] = bar = new Bar { Owner = owner };
            Update(bar!, data, fresh, now);
        }
        if (players.Count != 0) _roster!.Save();
        Stale.Clear();
        foreach (var key in Bars.Keys) if (!Seen.Contains(key)) Stale.Add(key);
        foreach (var key in Stale) { Drop(Bars[key]); Bars.Remove(key); }
    }

    private static void Update(Bar bar, RuntimeObject data, bool fresh, float now)
    {
        var player = data.Field("player");
        var id = player?.Get<long>("Id") ?? 0;
        var isBot = id != 0 && player!.Get<bool>("IsBot");
        bool? online = bar.RealOnline = data.Get("Property")?.Field("Online")?.Get<bool>("Value");
        var marked = _roster!.Marked(id, isBot, online);
        var simulated = id != 0 && Simulated.TryGetValue(id, out var step) ? step : -1;
        if (simulated >= 0) marked = simulated == 0;
        var was = bar.State.Marked;
        BotMarkerPlan.Step(bar.State, fresh, id, marked, now);
        // Rare (a connection lost or back), so each is written; never the player.
        if (!fresh && was != bar.State.Marked)
            Plugin.Diagnostics.Write("botMarker " + (bar.State.Marked ? "shown" : "reconnected") + (simulated >= 0 ? "; debug" : ""));
        Simulate(bar, simulated >= 0 ? (simulated == 1 ? 0 : 1) : -1, bar.RealOnline);
        if (BotMarkerPlan.Gone(bar.State, now)) { Hide(bar); return; }
        if (!Place(bar)) { Hide(bar); return; }
        if (bar.State.Marked) HideNative(bar); else ShowNative(bar);
        Animate(bar, now);
    }

    // Builds ours on the bar's first mark and keeps it on the nickname's end and the border; false leaves the bar native.
    private static bool Place(Bar bar)
    {
        if (bar.Unsupported) return false;
        var owner = bar.Owner;
        if (bar.Name == null)
        {
            bar.Name = owner.Field("txt_PlayerName");
            bar.Border = owner.Call("GetChild", "n83");
            bar.NativeImage = owner.Call("GetChild", "n85");
            bar.NativeGraph = owner.Call("GetChild", "n86");
            bar.Online = owner.Field("isOnline");
            if (bar.Name == null || bar.Border == null || bar.NativeImage == null || bar.NativeGraph == null || bar.Online == null)
            {
                bar.Unsupported = true;
                Plugin.Diagnostics.State("botMarker.fallback", "bar without " + (bar.Name == null ? "txt_PlayerName" : bar.Border == null ? "n83"
                    : bar.NativeImage == null ? "n85" : bar.NativeGraph == null ? "n86" : "isOnline"));
                return false;
            }
        }
        if (bar.Tag == null || bar.Tag.Get<bool>("isDisposed") || bar.Icon == null || bar.Icon.Get<bool>("isDisposed")) Build(bar);
        var name = bar.Name!;
        var border = bar.Border!;
        // The nickname's field sizes itself to the name (autoSize both); textWidth lays it out first.
        var nameEnd = name.Get<float>("x") + name.Get<float>("textWidth") * name.Get<float>("scaleX");
        var borderTop = border.Get<float>("y");
        var borderEnd = border.Get<float>("x") + border.Get<float>("width") * border.Get<float>("scaleX");
        var borderMiddle = borderTop + border.Get<float>("height") * border.Get<float>("scaleY") / 2;
        var layout = (nameEnd, borderTop, borderEnd, borderMiddle);
        if (layout != bar.Layout)
        {
            bar.Layout = layout;
            bar.Tag!.Call("SetXY", nameEnd + TagGap, borderTop - TagHeight);
            bar.Icon!.Call("SetXY", borderEnd + IconGap, borderMiddle - IconSize / 2);
        }
        // The tag's own visibility follows its motion (Apply); the icon's parts each follow theirs.
        bar.Icon!.Set("visible", true);
        return true;
    }

    private static void Build(Bar bar)
    {
        GameUi.Dispose(bar.Tag); GameUi.Dispose(bar.Icon);
        bar.Tag = bar.Icon = null;
        Array.Fill(bar.Applied, (-1f, -1f));
        bar.Layout = (float.NaN, 0, 0, 0);
        // Plain components, never images straight under the bar: a button's state change recolours its image children.
        var tag = NativeUi.Component(bar.Owner, 10, TagHeight);
        RuntimeObject? icon = null;
        try
        {
            tag.Set("touchable", false);
            tag.Set("visible", false);
            var box = SmoothShape.Create(tag, 0f, 0f, 10, TagHeight, TagFill, TagRadius, TagRadius, TagRadius, TagRadius, TagRim, TagRimColor);
            var label = GameUi.NewLabel(tag, "BOT", TextSize);
            // The rank label's round face (txt_Slot, "1st": JingNanBoBoHei), the nickname's where a bar has none, in DbD's amber
            // without outline or shadow (user-chosen 2026-12-08: the bold nickname face read narrower than the draft's round one).
            var rank = bar.Owner.Field("txt_Slot");
            NativeUi.CopyTextFormat(label, rank ?? bar.Name!);
            var format = label.Get("textFormat")!;
            format.SetField("color", TagInk);
            format.SetField("outline", 0f);
            format.SetField("shadowOffset", Vector2.zero);
            label.Set("textFormat", format);
            label.Set("singleLine", true);
            label.Set("align", 1); label.Set("verticalAlign", 1);
            // textWidth includes the field's 2-unit gutter on each side.
            var width = MathF.Round(label.Get<float>("textWidth") - 4 + 2 * TagPad);
            foreach (var part in new[] { tag, box, label }) part.Call("SetSize", width, TagHeight);
            if (rank != null) label.Call("SetXY", 0f, -RankFaceLift);
            tag.Call("SetPivot", .5f, .5f, false);
            icon = NativeUi.Component(bar.Owner, IconSize, IconSize);
            icon.Set("touchable", false);
            bar.Plug = Layer(icon, .5f, .5f, (BotMarkerArt.Mask.PlugOutline, Black), (BotMarkerArt.Mask.PlugFace, White), (BotMarkerArt.Mask.PlugShade, Gray));
            const float badge = BotMarkerArt.BadgeX / BotMarkerArt.Box;
            bar.Cross = Layer(icon, badge, badge, (BotMarkerArt.Mask.BadgeRing, Black), (BotMarkerArt.Mask.BadgeFill, Red), (BotMarkerArt.Mask.Cross, White), (BotMarkerArt.Mask.Gloss, White));
            bar.Check = Layer(icon, badge, badge, (BotMarkerArt.Mask.BadgeRing, Black), (BotMarkerArt.Mask.BadgeFill, Green), (BotMarkerArt.Mask.Check, White), (BotMarkerArt.Mask.Gloss, White));
            bar.Tag = tag;
            bar.Icon = icon;
        }
        catch { GameUi.Dispose(tag); GameUi.Dispose(icon); throw; }
    }

    // One animated part: white masks in the 64-unit box, each tinted, scaling about the given pivot.
    private static RuntimeObject Layer(RuntimeObject icon, float pivotX, float pivotY, params (BotMarkerArt.Mask Mask, Color Color)[] masks)
    {
        var layer = NativeUi.Component(icon, IconSize, IconSize);
        layer.Set("touchable", false);
        layer.Call("SetPivot", pivotX, pivotY, false);
        foreach (var (mask, color) in masks)
        {
            var image = SmoothShape.MaskImage("botMarker." + mask, MaskSize, () => BotMarkerArt.Pixels(mask, MaskSize))
                ?? throw new TypeLoadException("SmoothShape masks unavailable");
            image.Call("SetSize", IconSize, IconSize);
            image.Set("color", color);
            layer.Call("AddChild", image);
        }
        layer.Set("visible", false);
        return layer;
    }

    private static void Animate(Bar bar, float now)
    {
        bar.Moving = BotMarkerPlan.Moving(bar.State, now);
        if (bar.Tag == null || bar.Tag.Get<bool>("isDisposed") || bar.Icon!.Get<bool>("isDisposed")) return;
        var (tag, plug, cross, check) = BotMarkerPlan.Parts(bar.State, now);
        Apply(bar, 0, bar.Tag, tag);
        Apply(bar, 1, bar.Plug!, plug);
        Apply(bar, 2, bar.Cross!, cross);
        Apply(bar, 3, bar.Check!, check);
    }

    private static void Apply(Bar bar, int index, RuntimeObject part, (float Alpha, float Scale)? motion)
    {
        (float Alpha, float Scale) value = motion is { Alpha: > 0 } shown ? shown : (0f, 0f);
        if (bar.Applied[index] == value) return;
        bar.Applied[index] = value;
        part.Set("visible", value.Alpha > 0);
        if (value.Alpha <= 0) return;
        part.Set("alpha", value.Alpha);
        part.Call("SetScale", value.Scale, value.Scale);
    }

    private static void HideNative(Bar bar)
    {
        var image = bar.NativeImage!; var graph = bar.NativeGraph!;
        if (float.IsNaN(bar.ImageAlpha)) (bar.ImageAlpha, bar.GraphAlpha) = (image.Get<float>("alpha"), graph.Get<float>("alpha"));
        // A gear of the game's may set it again.
        if (image.Get<float>("alpha") != 0) image.Set("alpha", 0f);
        if (graph.Get<float>("alpha") != 0) graph.Set("alpha", 0f);
    }

    private static void ShowNative(Bar bar)
    {
        if (float.IsNaN(bar.ImageAlpha)) return;
        if (bar.NativeImage is { } image && !image.Get<bool>("isDisposed")) image.Set("alpha", bar.ImageAlpha);
        if (bar.NativeGraph is { } graph && !graph.Get<bool>("isDisposed")) graph.Set("alpha", bar.GraphAlpha);
        bar.ImageAlpha = bar.GraphAlpha = float.NaN;
    }

    private static void Hide(Bar bar)
    {
        ShowNative(bar);
        if (bar.Tag is { } tag && !tag.Get<bool>("isDisposed")) tag.Set("visible", false);
        if (bar.Icon is { } icon && !icon.Get<bool>("isDisposed")) icon.Set("visible", false);
        Array.Fill(bar.Applied, (-1f, -1f)); // Shown again, every part is set again.
    }

    private static void Drop(Bar bar)
    {
        ShowNative(bar);
        Simulate(bar, -1, bar.RealOnline);
        GameUi.Dispose(bar.Tag);
        GameUi.Dispose(bar.Icon);
        bar.Tag = bar.Icon = null;
    }

    // The debug key's page on the online controller (1 offline, 0 online), asserted every scan since the game's own
    // listener sets it again; -1 gives the game's page back from the player's real state.
    private static void Simulate(Bar bar, int page, bool? online)
    {
        if (page < 0 && bar.SimulatedPage < 0) return;
        var controller = bar.Online ?? bar.Owner.Field("isOnline");
        if (controller == null || bar.Owner.Get<bool>("isDisposed")) { bar.SimulatedPage = -1; return; }
        var target = page >= 0 ? page : online == false ? 1 : 0;
        if (controller.Get<int>("selectedIndex") != target) controller.Set("selectedIndex", target);
        bar.SimulatedPage = page;
    }

    // Development builds only: the development menu's botMarker over a player bar in a match steps that player through a disconnect, the
    // reconnect, an original bot's offline state (the native icon alone) and back to the game's state. The bar is the one
    // whose own rectangle holds the pointer: in solo practice the pointer's hit path held no bar (2026-12-08, dev.2).
    private static void DebugKey()
    {
        if (!DevMenu.Pressed("botMarker")) return;
        if (_stageClass == IntPtr.Zero) _stageClass = RuntimeObject.FindClass("FairyGUI", "Stage");
        var point = RuntimeObject.StaticCall(_stageClass, "get_inst")!.Get<Vector2>("touchPosition");
        foreach (var bar in Bars.Values)
        {
            if (bar.State.Player == 0 || !GameUi.Visible(bar.Owner)) continue;
            var local = bar.Owner.Get("displayObject")!.Call("GlobalToLocal", point)!.Value<Vector2>();
            if (!(local.x >= 0 && local.y >= 0 && local.x < bar.Owner.Get<float>("width") && local.y < bar.Owner.Get<float>("height"))) continue;
            var player = bar.State.Player;
            var next = Simulated.TryGetValue(player, out var step) ? step + 1 : 0;
            if (next >= Steps.Length) Simulated.Remove(player);
            else Simulated[player] = next;
            _scanAt = 0;
            Plugin.Diagnostics.Write("botMarker.debug step=" + (next >= Steps.Length ? "game" : Steps[next]));
            return;
        }
        Plugin.Diagnostics.Write("botMarker.debug no player bar under the pointer; " + Missed(point));
        DevMenu.Note(ModText.DevMenuMiss("botMarker"));
    }

    // The numbers a missed press took, each watched bar's included (dev.3 still found none in solo practice, 2026-12-08).
    private static string Missed(Vector2 point)
    {
        try
        {
            var mouse = Input.mousePosition;
            var text = new System.Text.StringBuilder(FormattableString.Invariant(
                $"mouse={mouse.x:0},{mouse.y:0}; touch={point.x:0},{point.y:0}; screen={Screen.width}x{Screen.height}; bars={Bars.Count}"));
            foreach (var bar in Bars.Values)
            {
                var display = bar.Owner.Get("displayObject");
                var local = display?.Call("GlobalToLocal", point)?.Value<Vector2>() ?? new Vector2(float.NaN, float.NaN);
                var from = display?.Call("LocalToGlobal", Vector2.zero)?.Value<Vector2>() ?? new Vector2(float.NaN, float.NaN);
                float width = bar.Owner.Get<float>("width"), height = bar.Owner.Get<float>("height");
                var to = display?.Call("LocalToGlobal", new Vector2(width, height))?.Value<Vector2>() ?? new Vector2(float.NaN, float.NaN);
                text.Append("; ").Append(bar.Owner.Get("parent")?.TypeName).Append(FormattableString.Invariant(
                    $" id={(bar.State.Player != 0 ? 1 : 0)} shown={(GameUi.Visible(bar.Owner) ? 1 : 0)} local={local.x:0},{local.y:0} size={width:0}x{height:0} at={from.x:0},{from.y:0}-{to.x:0},{to.y:0}"));
            }
            return text.Append("; hit=").Append(string.Join("<", GameUi.PointerPath(hitTest: true).Take(6)
                .Select(item => item.TypeName + (Bars.ContainsKey(item.Pointer) ? "*" : "")))).ToString();
        }
        catch (Exception ex) { return "numbers unreadable: " + ex.GetType().Name; }
    }

    internal static void Clear()
    {
        foreach (var bar in Bars.Values)
            try { Drop(bar); }
            catch (Exception ex) { Plugin.Diagnostics.Error("BotMarker.clear", ex); }
        Bars.Clear();
        Simulated.Clear();
        _scanAt = 0;
    }
}
