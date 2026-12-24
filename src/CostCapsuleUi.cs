using UnityEngine;

namespace BetterAstralParty;

// The battle's cost capsule above the Ready button (user-settled 2026-12-23, draft c3-ready of artifacts/cc/card-combo-drafts): where
// the game puts it, a hand of five or more cards covers its diamonds, and nothing says what they count. It is the game's own
// capsule, moved and made smaller, with "코스트 4/4" over it. The diamonds that a card pointed at or held would cost blink
// together with the card's own, and a played card's go out one by one. Always on in PvE, with its own breaker and without a
// setting: it is a fix of what the hand covers. Place and scale are given back on Clear. The chat's stickers end where the capsule
// stands, so their list goes up while it shows (user-settled 2026-12-23, draft 마) and back after it.
internal static class CostCapsuleUi
{
    private const string Feature = "CostCapsule";
    private const float Scale = .7f, MostWidth = 290, Lower = 15, Blink = .62f, OutDelay = .12f, OutStep = .09f, Flash = .28f;
    // The drawn bar inside its component: from 36 right of the background's left edge to 24 left of its right one, 23 to 111 down.
    private const float BarLeft = 36, BarRight = 24, BarTop = 23, BarBottom = 111;
    // Half a blinking diamond's image, and its corner: on the grey rim of the game's own (Com_CostPoint, measured 21 around its middle).
    private const float Ring = 32, Corner = 21, MiddleX = 24.7f, MiddleY = 24.5f;
    private static readonly Color White = new(1f, 1f, 1f, 1f);

    private static RuntimeObject? _fight, _ui, _label, _ready, _list, _icon;
    private static (float X, float Y, float ScaleX, float ScaleY) _native, _applied;
    private static float _left, _right, _scanAt, _hold, _blinkAt;
    private static RuntimeObject? _marks, _word, _cardMarks;
    private static readonly List<RuntimeObject> Rings = new(), CardRings = new(), Cards = new();
    private static readonly List<(int Index, float At, RuntimeObject Copy, RuntimeObject Flash)> Out = new();
    private static int _lastLeft = -1, _role, _lit = 1; // _lit: a point's state in this side's colour.
    private static string _text = "";
    // The chat list (UIManager's ExpressionListWindow). SendAllLikesUi moves the same list at the settlement, on x alone.
    private const float ChatLift = 90, ChatTime = .25f;
    private static RuntimeObject? _chat;
    private static float _chatNative, _chatOwned, _chatUp;

    internal static void Tick()
    {
        if (!Compatibility.Allowed(Feature)) return;
        try { Update(); }
        catch (Exception ex) { Compatibility.Block(Feature, ex, Clear); }
    }

    private static void Update()
    {
        var now = Time.unscaledTime;
        if (now >= _scanAt) { _scanAt = now + .2f; Scan(); }
        if (_ui == null) return;
        if (_ui.Get<bool>("isDisposed") || !_ui.Get<bool>("onStage")) { Clear(); return; }
        var step = Math.Min(Time.unscaledDeltaTime, .1f);
        // The step shows the capsule and the button together; before and after it only the place is kept.
        var own = GameUi.Visible(_label) && GameUi.Visible(_ready) ? _fight!.Get("fightData")?.Field(_role == 0 ? "attackerInfo" : "defenderInfo") : null;
        int most = own?.Get<int>("MaxCost") ?? 0, left = own?.Get<int>("Cost") ?? 0;
        var active = most is > 0 and <= 20 && left >= 0 && left <= most;
        LiftChat(active && FightPip.Picture == null, step); // The small Fight PiP holds the capsule away from the chat.
        if (!active) { Drop(); _lastLeft = -1; }
        else
        {
            if (_marks == null) Build();
            if (_lastLeft > left) Spend(most - _lastLeft, _lastLeft - left, now);
            _lastLeft = left;
            // Points go out from the left, so the last one is lit while any is.
            if (left > 0 && Out.Count == 0 && _list!.Get<int>("numChildren") >= most && _list.Call("GetChildAt", most - 1)!.Field("CpTyper")!.Get<int>("selectedIndex") is > 0 and var lit) _lit = lit;
        }
        var flash = Burn(now);
        var held = active && Out.Count == 0 ? Held(left) : null;
        var on = held is { } card ? card.Cost : 0;
        if (on == 0) _blinkAt = now;
        _hold = Math.Clamp(_hold + (on > 0 ? step : -step) / .15f, 0f, 1f);
        Place(1 + .1f * CardPlanLayout.Ease(_hold) + .07f * flash);
        if (_marks == null) return;

        var alpha = .5f - .5f * MathF.Cos((now - _blinkAt) * 2 * MathF.PI / Blink);
        for (var i = 0; i < Math.Max(on, Rings.Count); i++)
        {
            if (i >= Rings.Count) Rings.Add(Diamond(_marks));
            var there = i < on && most - left + i < _list!.Get<int>("numChildren");
            Show(Rings[i], there, alpha);
            if (there) { var (x, y) = Point(most - left + i); Rings[i].Call("SetXY", x - Ring, y - Ring); }
        }
        MarkCard(held?.Icon, on, alpha);
        var waiting = 0;
        foreach (var point in Out) if (now < point.At) waiting++;
        var text = $"<font size='30'>{ModText.Text("코스트")}</font> {left + waiting}/{most}";
        if (_text != text) _word!.Set("text", _text = text);
    }

    private static void Scan()
    {
        var root = GameUi.Root;
        var fight = root == null || PvpSafety.Suspended ? null : GameUi.Find(root, "FightWindow", maxDepth: 1);
        var ui = fight?.Get("contentPane");
        // 0 = local attacker, 1 = local defender; a spectator has no cost of their own.
        var role = ui != null && ui.TypeName == "UIFightWindow" && GameUi.Visible(ui) ? ui.Field("playerState")!.Get<int>("selectedIndex") : -1;
        if (role is not (0 or 1)) { Clear(); return; }
        if (_ui?.Pointer != ui!.Pointer || _role != role)
        {
            Clear();
            var com = ui.Field("com_Card")!;
            var label = com.Field("com_CostLabel")!;
            (_ready, _list) = (com.Field("btn_FinishPkCard")!, label.Field("list_Cost")!);
            _native = _applied = (label.Get<float>("x"), label.Get<float>("y"), label.Get<float>("scaleX"), label.Get<float>("scaleY"));
            (_fight, _ui, _label, _role) = (fight, ui, label, role);
        }
        if (_chat == null)
        {
            _chat = RuntimeObject.StaticField(RuntimeObject.FindClass("UI", "UIManager"), "_inst")?.Field("_cachedExpressionListWindow")?.Get("contentPane")?.Field("list_Plaform");
            if (_chat != null) _chatNative = _chatOwned = _chat.Get<float>("y");
        }
        // The bar grows to the left with the cost limit.
        var bar = _label!.Call("GetChildAt", 0)!;
        _left = bar.Get<float>("x") + BarLeft; _right = bar.Get<float>("x") + bar.Get<float>("width") - BarRight;
        Cards.Clear();
        var cards = fight!.Field("cardItemList");
        for (int i = 0, count = Math.Min(11, cards?.Get<int>("Count") ?? 0); i < count; i++) Cards.Add(cards!.Call("get_Item", i)!);
    }

    // Up while the capsule shows; a place the game wrote since is the list's new own one.
    private static void LiftChat(bool up, float step)
    {
        _chatUp = Math.Clamp(_chatUp + (up ? step : -step) / ChatTime, 0f, 1f);
        if (_chat == null) return;
        if (_chat.Get<bool>("isDisposed")) { _chat = null; return; }
        var y = _chat.Get<float>("y");
        if (Math.Abs(y - _chatOwned) > .01f) _chatNative = y;
        _chatOwned = _chatNative - ChatLift * CardDiceLayout.Smooth(_chatUp);
        if (Math.Abs(y - _chatOwned) > .01f) _chat.Set("y", _chatOwned);
    }

    // The bar's middle over the button's, its lower edge a little below the button's upper one; it grows upwards.
    private static void Place(float grow)
    {
        float x = _label!.Get<float>("x"), y = _label.Get<float>("y"), scaleX = _label.Get<float>("scaleX"), scaleY = _label.Get<float>("scaleY");
        // Whatever the game or a resized window changed since the last frame belongs to the native place.
        _native = (_native.X + x - _applied.X, _native.Y + y - _applied.Y, scaleX == _applied.ScaleX ? _native.ScaleX : scaleX, scaleY == _applied.ScaleY ? _native.ScaleY : scaleY);
        var scale = Math.Min(Scale, MostWidth / Math.Max(1, _right - _left)) * grow;
        _applied = (_ready!.Get<float>("x") + _ready.Get<float>("width") / 2 - scale * (_left + _right) / 2, _ready.Get<float>("y") + Lower - scale * BarBottom, scale, scale);
        _label.Call("SetScale", scale, scale);
        _label.Call("SetXY", _applied.X, _applied.Y);
        _word?.Call("SetXY", (_left + _right) / 2 - 200, BarTop - 24 - 40);
    }

    // A place on a point, its middle by default, in the capsule's units. The list keeps its points in the middle of its height by moving
    // their container, which their own x and y do not tell (user-reported 2026-12-23: the marks stood 13 too high).
    private static (float X, float Y) Point(int index, float x = MiddleX, float y = MiddleY)
    {
        var at = _list!.Call("GetChildAt", index)!.Result<Vector2, Vector2>("TransformPoint", UnityMath.V2(x, y), _label);
        return (at.x, at.y);
    }

    // The card pointed at or held, which the game puts on top (sorting order 100), if its cost is there.
    private static (RuntimeObject Icon, int Cost)? Held(int left)
    {
        foreach (var card in Cards)
        {
            if (card.Get<bool>("isDisposed") || card.Get<int>("sortingOrder") != 100 || !card.Get<bool>("visible") || !card.Get<bool>("touchable") || card.Get("parent")?.Pointer != _label!.Get("parent")?.Pointer) continue;
            var icon = card.Field("com_Card")!.Field("com_CardIcon")!;
            var cost = icon.Field("Cost")!.Get<int>("selectedIndex");
            return cost > 0 && cost <= left ? (icon, cost) : null;
        }
        return null;
    }

    private static void Build()
    {
        _marks = NativeUi.Component(_label!, 0, 0);
        _marks.Set("touchable", false);
        _word = GameUi.NewLabel(_marks, "", 42, rich: true, dark: true);
        _word.Set("verticalAlign", 1);
        _word.Set("singleLine", true);
        _word.Call("SetSize", 400f, 80f);
        _text = "";
    }

    private static RuntimeObject Diamond(RuntimeObject parent)
    {
        const int size = (int)(2 * Ring) * ShapeRaster.Density;
        var image = SmoothShape.MaskImage("costCapsule", size, () => ShapeRaster.Diamond(size, Corner * ShapeRaster.Density, 3f * ShapeRaster.Density, 7f * ShapeRaster.Density))
            ?? throw new TypeLoadException("SmoothShape masks unavailable");
        parent.Call("AddChild", image);
        image.Call("SetSize", 2 * Ring, 2 * Ring);
        image.Set("color", White);
        return image;
    }

    private static void Show(RuntimeObject image, bool visible, float alpha)
    {
        if (image.Get<bool>("visible") != visible) image.Set("visible", visible);
        if (visible) image.Set("alpha", alpha);
    }

    // The cost diamonds down a card's left edge: Com_Card_Icon's own points, the first at (8, 70) and one each 45.
    private static void MarkCard(RuntimeObject? icon, int cost, float alpha)
    {
        if (_icon?.Pointer != icon?.Pointer || _cardMarks?.Get<bool>("isDisposed") == true)
        {
            GameUi.Dispose(_cardMarks); _cardMarks = null; CardRings.Clear();
            _icon = icon;
        }
        if (icon == null) return;
        if (_cardMarks == null)
        {
            _cardMarks = NativeUi.Component(icon, 0, 0);
            _cardMarks.Set("touchable", false);
        }
        for (var i = CardRings.Count; i < cost; i++)
        {
            CardRings.Add(Diamond(_cardMarks));
            CardRings[i].Call("SetXY", 8 + MiddleX - Ring, 70 + MiddleY + 45 * i - Ring);
        }
        for (var i = 0; i < CardRings.Count; i++) Show(CardRings[i], i < cost, alpha);
    }

    // The game darkens all points of a played card at once. A copy of each keeps it lit until its turn, then stays dark over the
    // game's own until that has changed too.
    private static void Spend(int from, int count, float now)
    {
        if (_list!.Get<int>("numChildren") == 0) return;
        var url = _list.Call("GetChildAt", 0)?.Get("resourceURL")?.String();
        for (var i = 0; i < count && url != null && from + i < _list.Get<int>("numChildren"); i++)
        {
            if (RuntimeObject.StaticCall(RuntimeObject.FindClass("FairyGUI", "UIPackage"), "CreateObjectFromURL", url) is not { } copy) return;
            copy.Set("touchable", false);
            _marks!.Call("AddChild", copy);
            var (left, top) = Point(from + i, 0, 0);
            copy.Call("SetXY", left, top);
            copy.Field("CpTyper")!.Set("selectedIndex", _lit);
            var flash = Diamond(_marks);
            var (x, y) = Point(from + i);
            flash.Call("SetXY", x - Ring, y - Ring);
            flash.Set("visible", false);
            Out.Add((from + i, now + OutDelay + OutStep * i, copy, flash));
        }
    }

    // How bright the point going out now flashes.
    private static float Burn(float now)
    {
        var strongest = 0f;
        for (var i = Out.Count - 1; i >= 0; i--)
        {
            var (index, at, copy, flash) = Out[i];
            if (now < at) continue;
            var light = Math.Max(0, 1 - (now - at) / Flash);
            var type = copy.Field("CpTyper")!;
            if (type.Get<int>("selectedIndex") != 0) type.Set("selectedIndex", 0);
            Show(flash, light > 0, light);
            strongest = Math.Max(strongest, light);
            if (light > 0 || now - at < 2 && index < _list!.Get<int>("numChildren") && _list.Call("GetChildAt", index)!.Field("CpTyper")!.Get<int>("selectedIndex") != 0) continue;
            GameUi.Dispose(copy); GameUi.Dispose(flash);
            Out.RemoveAt(i);
        }
        return strongest;
    }

    private static void Drop()
    {
        if (_marks == null) return;
        var (marks, cardMarks) = (_marks, _cardMarks);
        _marks = _word = _cardMarks = _icon = null;
        Rings.Clear(); CardRings.Clear(); Out.Clear(); _text = "";
        try { GameUi.Dispose(marks); } finally { GameUi.Dispose(cardMarks); }
    }

    internal static void Clear()
    {
        if (_ui == null) return;
        var (label, native, applied, chat) = (_label, _native, _applied, _chat);
        _fight = _ui = _label = _ready = _list = _chat = null;
        Cards.Clear(); _lastLeft = -1; _hold = 0; _chatUp = 0;
        try
        {
            if (chat != null && !chat.Get<bool>("isDisposed") && Math.Abs(chat.Get<float>("y") - _chatOwned) <= .01f) chat.Set("y", _chatNative);
            if (label != null && !label.Get<bool>("isDisposed"))
            {
                float x = label.Get<float>("x"), y = label.Get<float>("y");
                label.Call("SetScale", native.ScaleX, native.ScaleY);
                label.Call("SetXY", native.X + x - applied.X, native.Y + y - applied.Y);
            }
        }
        finally { Drop(); }
    }
}
