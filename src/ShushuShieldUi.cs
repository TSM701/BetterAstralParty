using UnityEngine;

namespace BetterAstralParty;

// Public buff 1071101 only. Reuse native field art, never change buffs or combat outcomes.
internal static class ShushuShieldUi
{
    internal const int BuffId = 1071101;
    internal const string Feature = "ShushuShield";
    internal const string RestrictionsFeature = "ShushuDefendLock";
    private static IntPtr _logicClass, _battleClass;
    private static readonly ActorShield Attacker = new(), Defender = new();
    private sealed record PendingEffect(ActorShield Owner, RuntimeObject Awaiter, GameObject Container);
    private static readonly List<PendingEffect> Loading = new();
    private static RuntimeObject? _window;
    private static readonly ShieldDefenseButton Defense = new();
    private static readonly Dictionary<IntPtr, (RuntimeObject Card, IntPtr Data, ShieldDefenseButton Lock)> Cards = new();
    private static readonly HashSet<IntPtr> LiveCards = new();
    // Defense cards the shield restriction currently dims and blocks; card advice treats them as unusable.
    internal static bool BlocksCard(IntPtr card) => Cards.ContainsKey(card);
    private static readonly List<IntPtr> StaleCards = new();
    private static IntPtr _gobject;
    private static float _findAt;
    private static readonly Action[] DisplayCleanup = { Attacker.Clear, Defender.Clear };
    private static readonly Action[] RestrictionCleanup = { ClearCards, ClearDefense, ClearMarks };
    // One click lifts the lock for this fight (user-chosen 2026-12-13, 나 of round 2 in artifacts/cc/shushu-unlock-drafts):
    // a click on the dimmed Defend button or a dimmed defense card lifts it for the button and the cards together until the
    // fight's stage closes, and the next click is the game's own. It is kept while the game is unfocused or the settings
    // are open, which clear the restriction's changes, and only a closed stage (or no PvE match) ends it.
    private static bool _unlocked, _pressed;
    // Refused unlock presses logged this fight (diagnostics, a few at most).
    private static int _refusals;
    // The capsules under Defend and the buff's icon badges, in a holder above the fight window's content (_marksIn).
    private static RuntimeObject? _marks, _closedCapsule, _openCapsule, _buttonBadge;
    private static IntPtr _marksIn;
    // The buff's icon url from its table row, read once.
    private static string? _iconUrl;
    private static readonly List<RuntimeObject> CardBadges = new();

    private sealed class ActorShield
    {
        internal RuntimeObject? Actor, Player, Buff, Effect, Awaiter;
        internal GameObject? Container, Mouse;
        internal long BuffKey;
        internal float ScanAt;
        internal bool Retired;

        internal void Clear()
        {
            var container = Container;
            var effect = Effect;
            var mouse = Mouse;
            var loading = Awaiter != null;
            Retired = true;
            Effect = Awaiter = null; Container = Mouse = null;
            Actor = Player = Buff = null; BuffKey = 0; ScanAt = 0;
            // The mouse is back before the instance can return to the pool the field's own shield draws from.
            try { ShowMouse(mouse); }
            finally
            {
                try
                {
                    if (container != null) container.SetActive(false);
                    ReleaseOwned(effect, container);
                }
                finally
                {
                    if (!loading && container != null) UnityEngine.Object.Destroy(container);
                }
            }
        }
    }

    // Both shield prefabs, 107_A_Buff and the 107_05 skin's, draw the Shiyu-Shiyu mouse on this child, in front of the
    // character; the other children are the barrier (user-decided 2026-12-13: keep only the barrier). A renamed child
    // leaves the whole effect shown and is logged.
    private const string MousePath = "Rot/ShuShu";

    private static void HideMouse(ActorShield slot)
    {
        var root = slot.Effect?.Get("transform");
        var mouse = root == null ? null : new Transform(root.Pointer).Find(MousePath)?.gameObject;
        if (mouse == null) { Plugin.Diagnostics.State("shushuShield.mouse", "absent"); return; }
        if (!mouse.activeSelf) return; // Not ours to turn back on.
        mouse.SetActive(false);
        slot.Mouse = mouse;
    }

    private static void ShowMouse(GameObject? mouse)
    {
        if (mouse != null && !mouse.activeSelf) mouse.SetActive(true);
    }

    // Async results can also refer to an instance already recycled by the native pool.
    private static bool OwnsEffect(RuntimeObject? effect, GameObject? container) => container != null
        && effect?.Get<bool>("IsActive") == true
        && effect.Get("transform")?.Get("parent")?.Pointer == container.transform.Pointer;

    private static void ReleaseOwned(RuntimeObject? effect, GameObject? container)
    {
        if (OwnsEffect(effect, container)) effect!.Call("ReleaseEffect");
    }

    internal static RuntimeObject? ActiveBuff(RuntimeObject? player)
    {
        var shown = player?.Get("buffContainer")?.Call("GetShowBuffs", player, false)?.Field("Item1");
        var count = shown?.Get<int>("Count") ?? 0;
        if (count < 0 || count > 256) throw new InvalidOperationException("Invalid public buff count");
        for (var i = 0; i < count; i++)
        {
            var buff = shown!.Call("get_Item", i)!;
            if (buff.Get<int>("BuffId") == BuffId && buff.Get<int>("DelayRound") <= 0) return buff;
        }
        return null;
    }

    // Drain even when PvP/settings/compatibility cleanup has retired a load. No native callbacks.
    internal static void PollLoads()
    {
        for (var i = Loading.Count - 1; i >= 0; i--)
        {
            var pending = Loading[i];
            if (!pending.Awaiter.Get<bool>("IsCompleted")) continue;
            var slot = pending.Owner;
            Loading.RemoveAt(i);
            try
            {
                var effect = pending.Awaiter.Call("GetResult");
                if (slot.Retired || pending.Container == null || slot.Container?.Pointer != pending.Container.Pointer
                    || slot.Awaiter?.Pointer != pending.Awaiter.Pointer)
                {
                    ReleaseOwned(effect, pending.Container);
                    if (pending.Container != null) UnityEngine.Object.Destroy(pending.Container);
                }
                else { slot.Effect = effect; slot.Awaiter = null; HideMouse(slot); }
            }
            catch (Exception ex)
            {
                if (pending.Container != null) UnityEngine.Object.Destroy(pending.Container);
                if (slot.Awaiter?.Pointer == pending.Awaiter.Pointer) slot.Awaiter = null;
                slot.Clear();
                Compatibility.Block(Feature, ex, ClearDisplay);
            }
        }
    }

    internal static void Tick()
    {
        var display = Plugin.ShushuMaster.Value && Plugin.ShushuShield.Value && Compatibility.Allowed(Feature);
        var restrictions = Plugin.ShushuMaster.Value && Plugin.ShushuDefendLock.Value && Compatibility.Allowed(RestrictionsFeature);
        if (!display && !restrictions) { Clear(); return; }
        try
        {
            if (!Application.isFocused || ModUi.IsOpen || GameUi.Root == null)
            { Clear(); return; }
            if (_logicClass == IntPtr.Zero) _logicClass = RuntimeObject.FindClass("GameLogic", "GameLogicManager");
            if (_battleClass == IntPtr.Zero) _battleClass = RuntimeObject.FindClass("Core.Scene", "BattleSceneController");
            if (_logicClass == IntPtr.Zero || _battleClass == IntPtr.Zero) return;
            var logic = RuntimeObject.StaticField(_logicClass, "_inst");
            var map = logic?.Get("room")?.Get("curRoomInfo")?.Field("info")?.Get<int>("MapType") ?? 0;
            if (!VisibleCombatAdvisor.IsPve(map) || !GameUi.FightOn(logic))
            { _unlocked = false; _refusals = 0; Clear(); return; }
            Tick(logic!, RuntimeObject.StaticField(_battleClass, "inst")?.Field("directorManager"));
        }
        catch (Exception ex)
        {
            if (display) Compatibility.Block(Feature, ex, ClearDisplay);
            if (restrictions) Compatibility.Block(RestrictionsFeature, ex, ClearRestrictions);
        }
    }

    internal static void Tick(RuntimeObject logic, RuntimeObject? director)
    {
        if (!Plugin.ShushuMaster.Value || !Plugin.ShushuShield.Value || !Compatibility.Allowed(Feature)) ClearDisplay();
        else
            try
            {
                UpdateActor(Attacker, director?.Get("attacker"), logic, true);
                UpdateActor(Defender, director?.Get("victim"), logic, false);
            }
            catch (Exception ex) { Compatibility.Block(Feature, ex, ClearDisplay); }
        if (!Plugin.ShushuMaster.Value || !Plugin.ShushuDefendLock.Value || !Compatibility.Allowed(RestrictionsFeature)) ClearRestrictions();
        else
            try { UpdateRestrictions(director); }
            catch (Exception ex) { Compatibility.Block(RestrictionsFeature, ex, ClearRestrictions); }
    }

    private static void UpdateRestrictions(RuntimeObject? director)
    {
        var root = GameUi.Root;
        if (!GameUi.Visible(_window) && root != null && Time.unscaledTime >= _findAt)
        {
            _findAt = Time.unscaledTime + 0.2f;
            _window = GameUi.Find(root, "FightWindow", maxDepth: 1);
        }
        var ui = GameUi.Visible(_window) ? _window!.Get("contentPane") : null;
        var deciding = Deciding(ui);
        // Read only the public local defender buff; the display/effect branch is independent.
        var shielded = (deciding || ChoosingCards(ui)) && ActiveBuff(Player(director?.Get("victim"), false)) != null;
        Unlock(shielded);
        Defense.Update(ui?.Field("btn_Defend"), shielded && !_unlocked && deciding, deciding);
        UpdateCards(ui, shielded && !_unlocked);
        UpdateMarks(ui, shielded && deciding ? ui!.Field("btn_Defend") : null, shielded);
    }

    // A press and release on the dimmed Defend button or a dimmed defense card, read from the mouse: both take no input
    // while dimmed, so nothing of the game sees the click. Only when the click falls into the fight window or below it
    // (OverFight), so a window over it, or the small Fight PiP (whose frame takes the click), keeps its own clicks.
    private static void Unlock(bool shielded)
    {
        if (!shielded || _unlocked) { _pressed = false; return; }
        var down = UnityEngine.Input.GetMouseButtonDown(0);
        var up = UnityEngine.Input.GetMouseButtonUp(0);
        if (!down && !up) return;
        var target = LockedUnderPointer();
        if (down) { _pressed = target != null; return; }
        if (_pressed && target != null)
        {
            _unlocked = true;
            Plugin.Diagnostics.State("shushuShield.unlock", target);
        }
        _pressed = false;
    }

    private static string? LockedUnderPointer()
    {
        if (_window == null) return null;
        var point = NativeUi.Pointer();
        var target = Defense.Button is { } button && NativeUi.Contains(button, point) ? "button" : null;
        if (target == null) foreach (var entry in Cards.Values) if (NativeUi.Contains(entry.Card, point)) { target = "card"; break; }
        if (target == null) return null;
        var refused = OverFight(_window);
        if (refused == null) return target;
        if (_refusals++ < 3) Plugin.Diagnostics.State("shushuShield.unlock", "refused " + target + "; " + refused);
        return null;
    }

    // Null when the pointer's hit is the fight window's or lies under it, else why not. A dimmed part takes no hit, so the
    // click falls to what is under it: the window's own content under a card, but nothing of the window under Defend, where
    // it went below the window (2026.12.4-dev.12 asked for a hit inside the window, and Defend never unlocked; user-reported
    // 2026-12-13). A window above the fight or the small Fight PiP's frame keeps the click, and so does a fight Fight PiP
    // holds untouchable (shrunk, or growing back).
    private static string? OverFight(RuntimeObject window)
    {
        if (!window.Get<bool>("touchable")) return "fight untouchable";
        var path = GameUi.PointerPath(refresh: true);
        if (path.Count < 2) return null;
        RuntimeObject top = path[path.Count - 2], stage = path[path.Count - 1];
        if (top.Pointer == window.Pointer) return null;
        int at = stage.IndexOfChild(top), fight = stage.IndexOfChild(window);
        return fight >= 0 && at >= 0 && at < fight ? null : "over " + top.TypeName + " at " + at + "/" + fight;
    }

    // While a shielded choice lasts: under Defend a cream capsule with a closed lock and 누르면 잠금 해제, or once lifted an
    // open lock and 이번 전투만 잠금 해제, and on its top-left rim the buff's own icon (UT_Buff_Shield, the Combat Status
    // row's) at full opacity on a black plate, saying why it is locked; a smaller badge marks each dimmed defense card.
    // Placed every frame from the native objects' rectangles, in the fight window's content, so they follow its motion and
    // shrink with the small Fight PiP.
    private static void UpdateMarks(RuntimeObject? ui, RuntimeObject? button, bool shielded)
    {
        if (ui == null || !shielded || button == null && Cards.Count == 0) { ClearMarks(); return; }
        if (_marks == null || _marks.Get<bool>("isDisposed") || _marksIn != ui.Pointer) BuildMarks(ui);
        var marks = _marks!;
        if (marks.Get("parent")?.Pointer == ui.Pointer && ui.IndexOfChild(marks) != ui.Get<int>("numChildren") - 1)
        { ui.Call("RemoveChild", marks); ui.Call("AddChild", marks); }
        var shown = button != null && GameUi.Visible(button);
        _closedCapsule!.Set("visible", shown && !_unlocked);
        _openCapsule!.Set("visible", shown && _unlocked);
        _buttonBadge!.Set("visible", shown);
        if (shown)
        {
            var (x, y, w, h) = RectIn(marks, button!);
            var capsule = _unlocked ? _openCapsule : _closedCapsule;
            capsule.Call("SetXY", x + w / 2 - capsule.Get<float>("width") / 2, y + h + 4f);
            _buttonBadge.Call("SetXY", x + w / 6 - ButtonBadge / 2, y + h / 6 - ButtonBadge / 2);
        }
        var i = 0;
        foreach (var entry in Cards.Values)
        {
            if (!GameUi.Visible(entry.Card)) continue;
            if (i == CardBadges.Count) CardBadges.Add(Badge(marks, CardBadge));
            var (x, y, _, _) = RectIn(marks, entry.Card);
            CardBadges[i].Set("visible", true);
            CardBadges[i++].Call("SetXY", x - 6f, y - 6f);
        }
        for (; i < CardBadges.Count; i++) CardBadges[i].Set("visible", false);
    }

    private const float ButtonBadge = 46f, CardBadge = 34f;

    private static (float X, float Y, float W, float H) RectIn(RuntimeObject space, RuntimeObject item)
    {
        var from = item.Call("TransformPoint", Vector2.zero, space)!.Value<Vector2>();
        var to = item.Call("TransformPoint", new Vector2(item.Get<float>("width"), item.Get<float>("height")), space)!.Value<Vector2>();
        return (from.x, from.y, to.x - from.x, to.y - from.y);
    }

    private static void BuildMarks(RuntimeObject ui)
    {
        ClearMarks();
        _marks = NativeUi.Component(ui, ui.Get<float>("width"), ui.Get<float>("height"));
        _marks.Set("touchable", false);
        _marksIn = ui.Pointer;
        _closedCapsule = LockCapsule(_marks, "누르면 잠금 해제", open: false);
        _openCapsule = LockCapsule(_marks, "이번 전투만 잠금 해제", open: true);
        _buttonBadge = Badge(_marks, ButtonBadge);
    }

    // The cream capsule of the drafts: 34 high, a black ring of 2.5, a soft shadow, a padlock and the words.
    private static RuntimeObject LockCapsule(RuntimeObject parent, string text, bool open)
    {
        const float h = 34f, pad = 12f, lockWidth = 15f, size = 17f;
        var box = NativeUi.Component(parent, 10f, h + 3f);
        box.Set("touchable", false);
        var label = NoteUi.Text(box, text, pad + lockWidth + 7f, .5f - NoteUi.CentreLift * size, 600f, h, (int)size, NoteUi.Ink);
        var width = pad + lockWidth + 7f + label.Get<float>("textWidth") + pad + 2f;
        label.Call("SetSize", label.Get<float>("textWidth") + 8f, h);
        box.Call("SetSize", width, h + 3f);
        var shadow = SmoothShape.Create(box, 0f, 3f, width, h, NoteUi.Shadow, h / 2, h / 2, h / 2, h / 2);
        var body = SmoothShape.Create(box, 0f, 0f, width, h, NoteUi.Cream, h / 2, h / 2, h / 2, h / 2, 2.5f, Color.black);
        box.Call("SetChildIndex", shadow, 0);
        box.Call("SetChildIndex", body, 1);
        Padlock(box, pad + lockWidth / 2, h / 2 - 1.5f, open);
        return box;
    }

    // A padlock in the capsule's ink, centred on (cx, cy): a rounded body and a shackle, lifted and swung right when open
    // (its left leg cut short by a patch of the capsule's cream), with a cream keyhole.
    private static void Padlock(RuntimeObject box, float cx, float cy, bool open)
    {
        const float line = 2.4f;
        float lift = open ? 2.5f : 0f, shift = open ? 4.5f : 0f, sx = cx + shift, top = cy - 9f - lift;
        SmoothShape.Create(box, sx - 5f, top, 10f, cy + 3f - top, new Color(0f, 0f, 0f, 0f), 5f, 5f, 0f, 0f, line, NoteUi.Ink);
        if (open) SmoothShape.Create(box, sx - 5.5f, top + 8f, line + 1f, cy - 1f - top - 8f, NoteUi.Cream, 0f, 0f, 0f, 0f);
        SmoothShape.Create(box, cx - 7.5f, cy - 1f, 15f, 11f, NoteUi.Ink, 2.5f, 2.5f, 2.5f, 2.5f);
        SmoothShape.Create(box, cx - 1.6f, cy + 3f, 3.2f, 3.2f, NoteUi.Cream, 1.6f, 1.6f, 1.6f, 1.6f);
    }

    // The buff's own icon (its table Icon, loaded as the game's loaders load it) on a black plate, as the field's buff badges.
    private static RuntimeObject Badge(RuntimeObject parent, float size)
    {
        var badge = NativeUi.Component(parent, size, size);
        badge.Set("touchable", false);
        SmoothShape.Create(badge, 0f, 0f, size, size, Color.black, size * .2f, size * .2f, size * .2f, size * .2f);
        var icon = RuntimeObject.New(RuntimeObject.FindClass("UI", "TextureLoader"));
        icon.Set("touchable", false);
        badge.Call("AddChild", icon);
        var inset = size * 3f / 46f;
        icon.Call("SetSize", size - inset * 2, size - inset * 2); icon.Call("SetXY", inset, inset);
        icon.Set("fill", 1); icon.Set("align", 1); icon.Set("verticalAlign", 1); // LoaderFillType.Scale, centred
        icon.Set("url", _iconUrl ??= Config().Get("Icon")!.String());
        return badge;
    }

    private static void ClearMarks()
    {
        var marks = _marks;
        _marks = _closedCapsule = _openCapsule = _buttonBadge = null; _marksIn = IntPtr.Zero; _pressed = false;
        CardBadges.Clear();
        GameUi.Dispose(marks);
    }

    private static bool ChoosingCards(RuntimeObject? ui) => ui?.Field("playerState")?.Get<int>("selectedIndex") == 1
        && ui.Field("step")?.Get<int>("selectedIndex") == 3
        && GameUi.Visible(ui.Field("com_Card")?.Field("btn_FinishPkCard"));

    private static bool SameCard(RuntimeObject card, IntPtr data) => !card.Get<bool>("isDisposed")
        && card.Get("CardData")?.Pointer == data && card.Field("IsRelease")?.Value<bool>() == false;

    private static void UpdateCards(RuntimeObject? ui, bool shielded)
    {
        // GetVailCard selects EffectType 2 for the local defender. Never inspect spectator hands.
        if (!shielded || !ChoosingCards(ui)) { ClearCards(); return; }
        var list = _window?.Field("cardItemList");
        var count = list?.Get<int>("Count") ?? 0;
        if (count is < 0 or > 11) throw new InvalidOperationException("Invalid combat hand count");
        LiveCards.Clear();
        if (_gobject == IntPtr.Zero) _gobject = RuntimeObject.FindClass("FairyGUI", "GObject");
        var dragging = RuntimeObject.StaticCall(_gobject, "get_draggingObject");
        for (var i = 0; i < count; i++)
        {
            var card = list!.Call("get_Item", i)!;
            var data = card.Get("CardData");
            if (data == null || !SameCard(card, data.Pointer) || !GameUi.Visible(card)
                || card.Get("_config")?.Get<int>("EffectType") != 2) continue;
            LiveCards.Add(card.Pointer);
            if (Cards.TryGetValue(card.Pointer, out var old) && old.Data != data.Pointer)
            { old.Lock.Clear(false); Cards.Remove(card.Pointer); }
            if (!Cards.TryGetValue(card.Pointer, out var entry))
            {
                entry = (card, data.Pointer, new ShieldDefenseButton());
                Cards.Add(card.Pointer, entry);
            }
            entry.Lock.Update(card, true, true);
            // A setting enabled during an existing drag must not leave a pending drop.
            if (dragging?.Pointer == card.Pointer) card.Call("StopDrag");
        }
        StaleCards.Clear();
        foreach (var key in Cards.Keys) if (!LiveCards.Contains(key)) StaleCards.Add(key);
        foreach (var key in StaleCards)
        {
            var entry = Cards[key]; Cards.Remove(key);
            entry.Lock.Clear(SameCard(entry.Card, entry.Data));
        }
    }

    private static void ClearCards()
    {
        if (Cards.Count == 0) return;
        var choosing = ChoosingCards(GameUi.Visible(_window) ? _window!.Get("contentPane") : null);
        StaleCards.Clear(); StaleCards.AddRange(Cards.Keys);
        foreach (var key in StaleCards)
        {
            var entry = Cards[key]; Cards.Remove(key);
            try { entry.Lock.Clear(choosing && SameCard(entry.Card, entry.Data)); }
            catch (Exception ex) { Compatibility.Block(RestrictionsFeature, ex); }
        }
        LiveCards.Clear(); StaleCards.Clear();
    }

    private static bool Deciding(RuntimeObject? ui) => ui != null && ui.Field("step")?.Get<int>("selectedIndex") == 5
            && ui.Field("playerState")?.Get<int>("selectedIndex") == 1
            && GameUi.Visible(ui.Field("btn_Defend")) && GameUi.Visible(ui.Field("btn_Dodge"))
            && ui.Field("btn_Dodge")!.Get<bool>("touchable");

    internal static bool IsBlocking(RuntimeObject button) => Defense.IsBlocking(button);

    private static RuntimeObject? Player(RuntimeObject? actor, bool attacking)
    {
        var ui = actor?.Field("_UI");
        return ui?.Get<bool>("isDisposed") == false ? ui.Field(attacking ? "attackerData" : "defenderData") : null;
    }

    private static void UpdateActor(ActorShield slot, RuntimeObject? actor, RuntimeObject logic, bool attacking)
    {
        var ui = actor?.Field("_UI");
        var player = Player(actor, attacking);
        if (actor?.Pointer != slot.Actor?.Pointer || player?.Pointer != slot.Player?.Pointer)
        { slot.Clear(); slot.Actor = actor; slot.Player = player; }
        if (player == null) return;
        if (Time.unscaledTime >= slot.ScanAt)
        {
            // An instance the native pool took back gets its mouse back at once.
            if (slot.Mouse != null && !OwnsEffect(slot.Effect, slot.Container)) { ShowMouse(slot.Mouse); slot.Mouse = null; }
            var buff = ActiveBuff(player);
            var key = buff?.Get<long>("UniqueId") ?? 0;
            if ((buff == null) != (slot.Buff == null) || key != slot.BuffKey)
            {
                // Keep a retired in-flight slot alive until its native awaiter is consumed.
                slot.Clear(); slot.Actor = actor; slot.Player = player;
                slot.Buff = buff; slot.BuffKey = key; slot.Retired = false;
                if (buff != null) CreateEffect(slot, logic);
            }
            slot.ScanAt = Time.unscaledTime + 0.1f;
        }
        if (slot.Container != null && !slot.Retired && slot.Awaiter == null)
        {
            var renderer = actor!.Field("actorRenderer");
            var visible = renderer?.Get<bool>("activeInHierarchy") == true && GameUi.Visible(ui);
            if (slot.Container.activeSelf != visible)
            {
                slot.Container.SetActive(visible);
                // Loading under an inactive staging parent must not leave particles stopped.
                if (visible && OwnsEffect(slot.Effect, slot.Container))
                    slot.Effect!.Call("PlayAllParticles", slot.Effect.Get("transform"));
            }
        }
    }

    private static RuntimeObject Config() => RuntimeObject.StaticCall(RuntimeObject.FindClass("UI", "UIHelper"), "GetBuffConfigure", BuffId)!;

    private static void CreateEffect(ActorShield slot, RuntimeObject logic)
    {
        var config = Config();
        // If a future native build already displays it, do not draw a second shield.
        if (config.Get<bool>("IsShowEffectDuringPK")) return;
        var id = config.Get<int>("EffectID");
        // Same caster-skin lookup as LianSkillShieldBuffEffectHandler.Play, not the target's skin.
        var caster = logic.Get("battle")?.Call("GetPlayerDataByHeroId", 107);
        var skin = caster?.Field("player")?.Get("standingPainting")?.Get<int>("ItemID");
        var replacements = config.Get("SkinReplaceEffectID");
        if (skin is { } item && replacements?.Call("ContainsKey", item)?.Value<bool>() == true)
            id = replacements.Call("get_Item", item)!.Value<int>();
        var parent = slot.Actor!.Field("effectParent");
        if (id == 0 || parent == null) return;
        slot.Container = new GameObject("BetterAstralParty.ShushuShield");
        slot.Container.SetActive(false);
        var anchor = new Transform(parent.Pointer);
        slot.Container.transform.SetParent(anchor, false);
        // The attack and move timelines and the hit shake move actorRenderer, not EffectParent. As the renderer's child
        // the shield is drawn where the character is in the same frame; an offset copied in this Update tick ran after
        // the shake and before the timeline's animation pass, so it trailed by a frame (user-reported again 2026-12-13).
        // Motion drawn inside the character's frames, such as a dodge's lean, moves no transform and is not followed.
        // shortcut: the shield keeps EffectParent's place relative to the renderer as first seen (the battle intro); a
        // shield first seen mid-lunge would sit offset for that fight.
        var body = slot.Actor.Field("actorRenderer")?.Get("transform");
        // A renderer on the actor root already carries EffectParent with it.
        if (body != null && !anchor.IsChildOf(new Transform(body.Pointer)))
            slot.Container.transform.SetParent(new Transform(body.Pointer), true);
        var manager = RuntimeObject.StaticCall(RuntimeObject.FindClass("Core", "EffectManager"), "get_inst")!;
        // Match BattleActor.CreateBuffEffect's local placement and combat scale.
        slot.Awaiter = manager.Call("PlayById", id, Vector3.zero, Quaternion.identity,
            new RuntimeObject(slot.Container.transform.Pointer), null, 0.25f)!.Call("GetAwaiter")!;
        Loading.Add(new(slot, slot.Awaiter, slot.Container));
    }

    internal static void Clear()
    {
        ClearRestrictions(); ClearDisplay();
    }

    internal static void ClearDisplay()
    {
        foreach (var cleanup in DisplayCleanup)
            try { cleanup(); }
            catch (Exception ex) { Compatibility.Block(Feature, ex); }
    }

    internal static void ClearRestrictions()
    {
        foreach (var cleanup in RestrictionCleanup)
            try { cleanup(); }
            catch (Exception ex) { Compatibility.Block(RestrictionsFeature, ex); }
    }

    private static void ClearDefense()
    {
        var deciding = false;
        try { deciding = Deciding(GameUi.Visible(_window) ? _window!.Get("contentPane") : null); }
        finally
        {
            _window = null; _findAt = 0;
            Defense.Clear(deciding);
        }
    }
}

// User-authorized, reversible native button exception; no click handlers or automatic Dodge.
internal sealed class ShieldDefenseButton
{
    private RuntimeObject? _button;
    private float _originalAlpha, _appliedAlpha;
    private bool _canRestore;
    internal bool IsBlocking(RuntimeObject button) => _button?.Pointer == button.Pointer;
    internal RuntimeObject? Button => _button;

    internal void Update(RuntimeObject? button, bool blocked, bool deciding)
    {
        if (_button?.Pointer != button?.Pointer) Clear(_canRestore && deciding);
        _canRestore = deciding;
        if (!blocked) Clear();
        if (!blocked || button == null || button.Get<bool>("isDisposed")) return;
        if (_button == null)
        {
            if (!button.Get<bool>("touchable")) return; // Do not take ownership of a native restriction.
            _button = button; _originalAlpha = button.Get<float>("alpha"); _appliedAlpha = _originalAlpha * 0.45f;
        }
        _canRestore = deciding;
        if (button.Get<bool>("touchable")) button.Set("touchable", false);
        if (button.Get<float>("alpha") == _originalAlpha) button.Set("alpha", _appliedAlpha);
    }

    internal void Clear(bool? canRestore = null)
    {
        var button = _button;
        var restore = canRestore ?? _canRestore;
        _button = null; _canRestore = false;
        if (button != null && !button.Get<bool>("isDisposed"))
        {
            if (restore && !button.Get<bool>("touchable")) button.Set("touchable", true);
            if (button.Get<float>("alpha") == _appliedAlpha) button.Set("alpha", _originalAlpha);
        }
    }
}
