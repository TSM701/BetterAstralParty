using UnityEngine;

namespace BetterAstralParty;

// 골라서 일괄 구매 / Pick & Buy All (상점 일괄 구매 / Shop Bulk Purchase until 2026-12-08, renamed by the user when the game
// added its own Buy All). Design: draft D of artifacts/cc/shop-bulk-drafts v6 (user-chosen 2026-11-13). Since the 2026-12-08
// game update the Star Coin shop is tab 2 of the exchange shop (StoreExchangePanel), whose own Buy All (btn_BuyAll) buys
// everything at once; the user kept this feature for picking. Its two buttons are draft 가 of v9 (user-chosen 2026-12-08): two
// tail-less bodies of the Buy All bubble stacked over it. 무료 일괄 수령 claims the free goods at once, 골라서 구매 opens a
// cream basket card listing every buyable goods with a checkbox; each is gray while it has nothing to act on. Presets (무료, 배지,
// 50% 이상 할인, 전부) are independent toggles that add or remove their own goods, a row ticks itself, and only the card's 구매
// spends Star Coins (the card opens with the presets remembered when the last one closed, issue #26, PickBuyAllPlan); the
// purchase then runs inside the card (each row's state, a bar, 중지; draft K of v8) and the card returns
// to its pick state, the result shown in its footer for a moment. The card pops in and fades out (draft MB). The 2026-12-15
// rework (drafts v10 A, v11 band 1, v12 가, user-chosen): the card sits at the screen centre at 1.2 times draft D's size, under
// a band in the shop's selected-tab pink with the official Buy All's cart mouse on its left end, rows keep their height while
// the card fits, thumbnails stand on the shelf's own grade backgrounds, free goods read like the shelf (the coin and 0, the
// struck price, 100% OFF), Esc closes only the card, and the two buttons copy the official button's motion. Each purchase is
// the native buy button's own request, StoreLogic.RequestMallBuy(2, goodsId, 1, 0, 0) (PurchaseWindow.OnBuyGoodsByToken for
// shop tab 2), sent one at a time after the previous reply; any failure stops the rest and nothing is retried. The game's reply
// handler refreshes the shelf itself (refreshCurShelf).
internal static class PickBuyAllUi
{
    internal const string Feature = "PickBuyAll";
    private const int StarShopTab = 2, StarCoin = 1, BadgeType = 17;
    private const int RewardTitle = 1008; // RewardWindow's common reward title (BagLogic's TryShowAsync(0, 1008), OnMohuClick)
    // Draft 가 (v9): the Buy All bubble's body (全部购买气泡, 220 x 67 with about 13 px corners, no tail) at 56 high, its left
    // 3 right of btn_BuyAll's (1579, 738 on the panel's 1920 x 1080 design), the two 10 apart and the lower one 10 above it.
    private const float BubbleW = 220f, BubbleH = 56f, BubbleDx = 3f, FreeDy = -132f, PickDy = -66f, BubbleR = 13f, ButtonH = 53f;
    // The basket card at the screen centre, 1.2 times draft D's 630 (user-decided 2026-12-15; it sat on list_ExchangeGoods,
    // 170 right of the centre): rows 74 high while the card fits, the footer FooterGap under the last row. The mascot rises
    // Rise above the card's top, which stays Margin inside the panel.
    private const float CardW = 756f, RowsTop = 139f, RowH = 74f, FooterGap = 10f, FooterH = 101f, Rise = 75f, Margin = 8f;
    private const float Outline = 5f, Corner = 26f, BandH = 65f, MascotScale = 0.9f;
    // The shop's own yellow tab (黄色小页签) and the Buy All bubble's done gray.
    private static readonly Color BubbleYellow = new(1f, 196f / 255, 0f, 1f), BubbleGray = new(181f / 255, 181f / 255, 181f / 255, 1f);
    private static readonly Color BubbleInk = new(40f / 255, 28f / 255, 20f / 255, 1f);
    private static readonly Color Yellow = new(1f, 201f / 255, 15f / 255, 1f), Green = new(122f / 255, 214f / 255, 54f / 255, 1f);
    private static readonly Color Gray = new(190f / 255, 186f / 255, 178f / 255, 1f), Rim = new(112f / 255, 112f / 255, 112f / 255, 1f);
    private static readonly Color Cream = new(1f, 251f / 255, 241f / 255, 1f), Tan = new(200f / 255, 186f / 255, 150f / 255, 1f);
    private static readonly Color Ink = new(34f / 255, 30f / 255, 26f / 255, 1f), Muted = new(140f / 255, 132f / 255, 112f / 255, 1f);
    private static readonly Color Red = new(220f / 255, 50f / 255, 50f / 255, 1f), Picked = new(1f, 244f / 255, 196f / 255, 1f);
    private static readonly Color Track = new(58f / 255, 0f, 120f / 255, 1f), ThumbBack = new(236f / 255, 226f / 255, 1f, 1f);
    private static readonly Color Dim = new(20f / 255, 0f, 40f / 255, 0.5f), Shadow = new(40f / 255, 0f, 80f / 255, 1f);
    private static readonly Color HoverFill = new(1f, 249f / 255, 228f / 255, 1f), HoverLine = new(230f / 255, 214f / 255, 160f / 255, 1f);
    private static readonly Color Flat = new(238f / 255, 234f / 255, 224f / 255, 1f), FlatText = new(178f / 255, 170f / 255, 150f / 255, 1f);
    private static readonly Color FlatLine = new(200f / 255, 196f / 255, 188f / 255, 1f);
    private static readonly Color Rule = new(186f / 255, 168f / 255, 124f / 255, 1f); // the card's dividers (Tan read too faint)
    private static readonly Color BandPink = new(1f, 49f / 255, 150f / 255, 1f); // the shop's selected tab (스타 코인)
    // The shelf cell's grade background by QualityType (Com_GoodsQuality_Store's quality controller, its display gears decoded
    // 2026-12-15: Green 绿色品质, Blue 蓝色品质, Purple 紫色品质, Orange 金色品质); None and White show none there either.
    private static readonly string?[] GradeImages = { null, null, "绿色品质", "蓝色品质", "紫色品质", "金色品质" };
    private const float CheckIdle = 0.22f; // the open box's check: black at this alpha
    // Draft MB (user-chosen 2026-11-13, artifacts/cc/shop-bulk-drafts v8): the game's window fade, shorter, with the card
    // growing from 92 % with a slight overshoot; closing fades it to 96 %.
    private const float OpenTime = 0.22f, CloseTime = 0.16f;

    private sealed class Goods
    {
        internal int Id, Price, Original, Quality; internal bool Badge; internal string Name = "", Icon = "";
        internal bool Free => Price == 0;
        internal bool Half => Price > 0 && Price * 2 <= Original;
    }

    private enum CardMode { Pick, Buying }

    private sealed class Batch
    {
        internal readonly Queue<(int Id, int Price)> Items = new();
        internal readonly HashSet<int> Ids = new(), DoneIds = new();
        internal int Count, Done, Spent, Current = -1, CurrentPrice;
        internal bool Free, FromCard, Stop, Bad; internal RuntimeObject? Reply, Sent; internal string Result = "";
    }

    // The screen's own button look (its 갱신 and 방 생성): a gray rim, a thick black outline, a flat fill and the shop title's
    // face. Scaled about its centre for hover and press feedback.
    private sealed class Sticker
    {
        internal readonly RuntimeObject Root, Body, Label;
        internal Sticker(RuntimeObject parent, float w, float h, int size)
        {
            Root = NativeUi.Component(parent, w + 6f, h + 6f);
            Root.Set("opaque", true); // the hit area; presses are read from the hit path, no listener is added
            Root.Call("SetPivot", 0.5f, 0.5f, false);
            var r = h / 2;
            SmoothShape.Create(Root, 0f, 0f, w + 6f, h + 6f, Rim, r + 3f, r + 3f, r + 3f, r + 3f);
            Body = SmoothShape.Create(Root, 3f, 3f, w, h, Yellow, r, r, r, r, 4f, Color.black);
            Label = NativeUi.Label(Root, "", 3f, 3f, w, h, size);
            Face(Label);
            Label.Set("align", 1); Label.Set("verticalAlign", 1); Label.Set("singleLine", true);
        }
        internal void Show(string text, Color fill)
        {
            SmoothShape.Fill(Body, fill);
            if (Label.Get("text")?.String() != text) Label.Set("text", text);
            if (!Root.Get<bool>("visible")) Root.Set("visible", true);
        }
        internal bool Hit(IntPtr pointer) => Root.Pointer == pointer && Root.Get<bool>("visible");
    }

    // Draft 가: a flat body of the Buy All bubble, dark text on green or yellow, white on gray while it has nothing to act on.
    // The label is the Buy All button's own face (its 购买完成 text), shrunk to fit.
    private sealed class Bubble
    {
        internal readonly RuntimeObject Root, Body, Label;
        internal Bubble(RuntimeObject parent)
        {
            Root = NativeUi.Component(parent, BubbleW, BubbleH);
            Root.Set("opaque", true); // the hit area; presses are read from the hit path, no listener is added
            Root.Call("SetPivot", 0.5f, 0.5f, false);
            Body = SmoothShape.Create(Root, 0f, 0f, BubbleW, BubbleH, BubbleYellow, BubbleR, BubbleR, BubbleR, BubbleR);
            Label = NativeUi.Label(Root, "", 12f, 0f, BubbleW - 24f, BubbleH, 28);
            Face(Label);
            var format = Label.Get("textFormat")!;
            format.SetField("size", 28);
            Label.Set("textFormat", format);
            Label.Set("align", 1); Label.Set("verticalAlign", 1); Label.Set("singleLine", true); Label.Set("autoSize", 3);
        }
        internal void Show(string text, Color fill, Color ink)
        {
            SmoothShape.Fill(Body, fill);
            if (Label.Get("text")?.String() != text) Label.Set("text", text);
            Label.Set("color", ink);
            if (!Root.Get<bool>("visible")) Root.Set("visible", true);
        }
        internal bool Hit(IntPtr pointer) => Root.Pointer == pointer;
    }

    // A preset capsule on the basket card, an independent toggle (user-decided 2026-11-13, replacing cumulative tiers that
    // replaced the ticks): pressed, it ticks its own goods, or unticks them when all already are; it shows on (yellow) while
    // every goods of it is ticked. No count: a preset with nothing to tick is flat and borderless.
    private sealed class Preset
    {
        internal readonly RuntimeObject Root, Shape, Label; internal readonly int Tier;
        internal Preset(RuntimeObject parent, int tier, string text, float x, float y)
        {
            Tier = tier;
            Root = NativeUi.Component(parent, 240f, 41f);
            Root.Set("opaque", true);
            Label = Text(Root, text, 0f, 1f, 240f, 41f, 19, Ink);
            var w = Label.Get<float>("textWidth") + 36f;
            Root.Call("SetSize", w, 41f); Root.Call("SetXY", x, y); Root.Call("SetPivot", 0.5f, 0.5f, false);
            Label.Call("SetSize", w, 41f); Label.Set("align", 1); Label.Set("verticalAlign", 1);
            Shape = SmoothShape.Create(Root, 0f, 0f, w, 41f, Cream, 20.5f, 20.5f, 20.5f, 20.5f, 3f, Tan);
            Root.Call("SetChildIndex", Shape, 0);
        }
    }

    private sealed class Row
    {
        internal int Id; internal RuntimeObject Root = null!, Back = null!, Box = null!, Disc = null!, Check = null!, Spinner = null!;
        internal readonly List<RuntimeObject> Parts = new(); // faded while a purchase leaves this goods out
    }

    private static readonly List<Goods> Shelf = new();
    private static readonly HashSet<int> Chosen = new();
    private static readonly HashSet<int> Pressed = new(); // presets pressed on this card: only these can join the memory
    private static readonly List<Preset> Presets = new();
    private static readonly List<Row> Rows = new();
    private static RuntimeObject? _ui, _layer, _group, _face, _manager, _heldStore;
    private static IntPtr _scannedPanel;
    private static bool _scannedExchange;
    private static RuntimeObject? _dim, _card, _close, _sumCount, _sumCoin, _sumAmount, _held, _heldCoin, _cardBar, _cardBarFill;
    private static Sticker? _buy, _cancel;
    private static Bubble? _free, _bulk;
    private static Batch? _batch, _cardBatch;
    private static CardMode _mode;
    private static int _coins;
    private static string _cardIds = "";
    private static IntPtr _down;
    private static float _scanAt, _readAt, _resultUntil, _mergeUntil, _openedAt, _closingAt = -1f, _shownAlpha = -1f, _shownScale = -1f, _shownDim = -1f;
    private static bool _mergeOff, _gradeOff;
    private static int _blockedFrame;

    internal static void Tick()
    {
        if (!Compatibility.Allowed(Feature)) return;
        // The OFF path's cleanup is inside the breaker too: its failure stops only this feature, never the shared UI.
        try
        {
            if (!Plugin.PickBuyAll.Value) { Clear(); return; }
            Update();
            if (_card != null) HoldEsc(); else ReturnEsc();
        }
        catch (Exception ex) { Compatibility.Block(Feature, ex, Clear); }
    }

    private static void Update()
    {
        // Until the shop shows only a pointer check runs each frame, so the buttons join the Buy All's Cut in from its first frame.
        if (_ui == null && !ExchangeTabShown()) return;
        var root = GameUi.Root;
        // The exchange shop (UIPanelType 304) becomes currentPanel when it opens (UIManager.ShowPanel); one instance serves every
        // tab, so only its tab 2 (the Star Coin shop, the one its Buy All shows on) counts.
        var panel = root == null || PvpSafety.Suspended ? null
            : RuntimeObject.StaticField(RuntimeObject.FindClass("UI", "UIManager"), "_inst")?.Get("currentPanel");
        var ui = panel?.TypeName == "StoreExchangePanel" && panel.Field("curShopData")?.Field<int>("tabType") == StarShopTab ? panel.Get("ui") : null;
        var list = ui?.Field("list_ExchangeGoods");
        var anchor = ui?.Field("btn_BuyAll");
        if (ui == null || anchor == null || list == null) { Clear(); return; }
        if (_ui?.Pointer != ui.Pointer || _layer == null || _layer.Get<bool>("isDisposed")) { Clear(); Create(ui, anchor); }
        var logic = RuntimeObject.StaticField(RuntimeObject.FindClass("GameLogic", "GameLogicManager"), "_inst")!;
        // The list away while the shop panel stays (2026-11-13 review): hidden, and a running purchase only collects its reply
        // and waits, so it goes on when the list returns. Leaving the panel ends it.
        var shown = GameUi.Visible(list);
        if (_layer!.Get<bool>("visible") != shown) _layer.Set("visible", shown);
        if (!shown) { Run(logic, true); _down = IntPtr.Zero; CloseCard(); return; }
        if (Time.unscaledTime >= _readAt) Read(panel!, logic);
        // A native window on top (the purchase window or the guide) or the mod settings pause everything here. It ends a pick;
        // a purchase keeps its card and only waits. The game's reward window, which each purchase's reward opens
        // (BagLogic.ScheduleRewardPresentation -> RewardWindow.ShowReward), neither pauses a purchase nor closes the card, and
        // while our purchases run the rewards waiting behind it join the one on screen (user-requested 2026-11-13, kept
        // 2026-12-08: every item showed its own window, and the next waited until it was closed). Presses still wait under it.
        // The window holding the keys, not GRoot's top window: the SystemTipsWindow overlay stays on GRoot for the session once a
        // tip has shown, and paused every purchase after it (2026-11-14, see GameUi.FocusWindow).
        var top = GameUi.FocusWindow();
        var blocked = ModUi.IsOpen || top != null || root!.Get<bool>("hasModalWindow") || root.Get<bool>("modalWaiting");
        var reward = top?.TypeName == "RewardWindow" && !ModUi.IsOpen && !root!.Get<bool>("modalWaiting");
        if (reward && Time.unscaledTime < _mergeUntil) MergeRewards(logic, top!);
        var halted = blocked && !reward;
        Run(logic, halted);
        if (halted && _mode == CardMode.Pick) CloseCard();
        Layout(anchor, blocked);
        if (blocked) { _down = IntPtr.Zero; _blockedFrame = Time.frameCount; }
        else HandleInput();
    }

    // Without wrappers: currentPanel's pointer, its type once per pointer, then its tab (one panel serves every tab). The
    // manager and the pointer seen are read again four times a second, so nothing stale is trusted for long.
    private static bool ExchangeTabShown()
    {
        if (Time.unscaledTime >= _scanAt)
        {
            _scanAt = Time.unscaledTime + 0.25f;
            _manager = RuntimeObject.StaticField(RuntimeObject.FindClass("UI", "UIManager"), "_inst");
            _scannedPanel = IntPtr.Zero;
        }
        if (_manager == null || GameUi.Root == null || PvpSafety.Suspended) return false;
        var panel = RuntimeObject.GetPointerOf(_manager.Pointer, "currentPanel");
        if (panel != _scannedPanel)
        {
            _scannedPanel = panel;
            _scannedExchange = panel != IntPtr.Zero && new RuntimeObject(panel).TypeName == "StoreExchangePanel";
        }
        if (!_scannedExchange) return false;
        var data = RuntimeObject.FieldPointerOf(panel, "curShopData");
        return data != IntPtr.Zero && RuntimeObject.FieldOf<int>(data, "tabType") == StarShopTab;
    }

    // While the card shows, Esc is the card's (user-reported 2026-12-15: Esc in the card left the shop for home). The store
    // container's StorePanel.OnKeyDown presses 돌아가기 on Esc while its _FocusStatus is set (BasePanel.Show and ResumeFocus set
    // it; the game's windows clear only currentPanel's, the exchange panel). FairyGUI hands keys out in OnGUI, possibly a frame
    // before Input reports them (FightPip, dev.18), so the flag stays off for the card's whole life and is cleared again if the
    // game sets it.
    private static void HoldEsc()
    {
        var store = RuntimeObject.StaticField(RuntimeObject.FindClass("UI", "UIManager"), "_inst")?.Get("storePanel");
        if (store == null || !store.Field<bool>("_FocusStatus")) return;
        store.SetField("_FocusStatus", false);
        if (_heldStore?.Pointer != store.Pointer) Plugin.Diagnostics.State("shopBulk.esc", "held");
        _heldStore = store;
    }

    // Once the card is gone, the store answers Esc again after the key that closed it is up; leaving, the switch OFF or the
    // breaker return it at once. Only a flag this feature cleared is set again.
    private static void ReturnEsc(bool force = false)
    {
        var store = _heldStore;
        if (store == null || !force && (Input.GetKey(KeyCode.Escape) || Input.GetKeyUp(KeyCode.Escape))) return;
        _heldStore = null;
        try
        {
            if (!store.Field<bool>("_FocusStatus")) store.SetField("_FocusStatus", true);
            Plugin.Diagnostics.State("shopBulk.esc", "returned");
        }
        catch (Exception ex) { Plugin.Diagnostics.State("shopBulk.esc", "focus not returned: " + ex.GetType().Name); }
    }

    // The shelf the panel shows (its own GoodsDatas), only goods still buyable with Star Coins from shop tab 2.
    private static void Read(RuntimeObject panel, RuntimeObject logic)
    {
        _readAt = Time.unscaledTime + 0.2f;
        Shelf.Clear();
        var datas = panel.Field("GoodsDatas");
        var count = datas?.Get<int>("Count") ?? 0;
        for (var i = 0; i < count; i++)
        {
            var g = datas!.Call("get_Item", i);
            if (g == null || g.Field<int>("shopTabType") != StarShopTab || g.Field<int>("currencyID") != StarCoin) continue;
            if (g.Result<bool>("SellOut") || g.Result<bool>("IsOwn") || g.Result<int>("RemainingNum") <= 0) continue;
            var item = g.Field("itemConfig");
            Shelf.Add(new Goods
            {
                Id = g.Field<int>("goodsId"), Price = g.Get<int>("SalePrice"), Original = g.Result<int>("GetOriginalPrice"),
                Badge = item?.Get<int>("ItemType") == BadgeType, Quality = QualityOf(item), Name = g.Call("GetName")?.String() ?? "",
                Icon = item?.Get("ShowIcon")?.String() ?? "" // the goods cell's own loader_Goods url (UIButton_GoodsItem_Store.InitData)
            });
        }
        Chosen.RemoveWhere(id => Shelf.All(g => g.Id != id));
        _coins = logic.Get("bag")?.Result<int, int>("GetItemCount", StarCoin) ?? 0;
    }

    // A preset's goods: 1 free, 2 badges, 3 50 % off or more, 4 everything. Free first, then badges, then by price.
    // A goods' grade for its thumbnail's background; decoration only, so a failed read shows none and is not tried again.
    private static int QualityOf(RuntimeObject? item)
    {
        if (_gradeOff || item == null) return 0;
        try { return item.Get<int>("QualityType"); }
        catch (Exception ex) { _gradeOff = true; Plugin.Diagnostics.State("shopBulk.grade", "unread: " + ex.GetType().Name); return 0; }
    }

    private static List<Goods> Tier(int tier) => Order(Shelf.Where(g => tier switch
    {
        1 => g.Free,
        2 => g.Badge,
        3 => g.Half,
        _ => true
    }));

    private static List<Goods> Order(IEnumerable<Goods> goods) => goods.OrderBy(g => g.Price > 0).ThenBy(g => !g.Badge).ThenBy(g => g.Price).ToList();

    private static void Start(List<Goods> goods, bool fromCard)
    {
        var batch = new Batch { Count = goods.Count, Free = goods.All(g => g.Free), FromCard = fromCard };
        foreach (var g in goods) { batch.Items.Enqueue((g.Id, g.Price)); batch.Ids.Add(g.Id); }
        _batch = batch;
        _mergeUntil = float.MaxValue; // until a moment after it ends: the last reward may come after the last reply
        if (fromCard) { _cardBatch = batch; _mode = CardMode.Buying; } // the ticks stay: those not bought are still ticked after
        Plugin.Diagnostics.Write(FormattableString.Invariant($"shopBulk.start count={goods.Count}; total={goods.Sum(g => g.Price)}; card={fromCard}"));
    }

    // One request at a time; a reply that failed or timed out stops the rest, and nothing is sent twice. 중지 stops before
    // the next request, never in the middle of one.
    private static void Run(RuntimeObject logic, bool blocked)
    {
        var batch = _batch;
        if (batch == null) return;
        if (batch.Reply != null)
        {
            if (!batch.Reply.Field<bool>("isCompleted")) return;
            // A lost connection only marks the request completed (RPCMsgManager.SetRpcActionConnectFailed); an answer puts its own
            // frame in place of the one sent.
            var lost = batch.Reply.FieldPointer("frame") == batch.Sent?.Pointer;
            var failed = lost || batch.Reply.Field<bool>("isTimeOut") || batch.Reply.Field<int>("errId") != 0;
            Plugin.Diagnostics.Write(FormattableString.Invariant($"shopBulk.reply err={batch.Reply.Field<int>("errId")}; timeout={batch.Reply.Field<bool>("isTimeOut")}; lost={lost}"));
            batch.Reply = null;
            _readAt = 0;
            if (failed) { batch.Current = -1; Finish(batch, "failed"); return; }
            batch.Done++; batch.Spent += batch.CurrentPrice; batch.DoneIds.Add(batch.Current); batch.Current = -1;
        }
        if (batch.Stop) { Finish(batch, "stopped"); return; }
        if (blocked) return;
        while (batch.Items.Count > 0)
        {
            var (id, price) = batch.Items.Dequeue();
            var goods = Shelf.FirstOrDefault(g => g.Id == id);
            // Gone or repriced since the press (a refresh or a manual buy): skipped, never bought at another price.
            if (goods == null || goods.Price != price) { batch.Count--; batch.Ids.Remove(id); continue; }
            if (_coins < price) { Finish(batch, "failed"); return; }
            batch.Reply = logic.Get("store")!.Call("RequestMallBuy", StarShopTab, id, 1, 0, 0)
                ?? throw new InvalidOperationException("StoreLogic.RequestMallBuy returned no result");
            batch.Current = id; batch.CurrentPrice = price; batch.Sent = batch.Reply.Field("frame");
            _coins -= price;
            Plugin.Diagnostics.Write(FormattableString.Invariant($"shopBulk.buy goods={id}; price={price}"));
            return;
        }
        Finish(batch, "done");
    }

    private static void Finish(Batch batch, string outcome)
    {
        _batch = null;
        _mergeUntil = Time.unscaledTime + 3f;
        batch.Bad = outcome == "failed";
        // Only a failure keeps a line, in the card's footer (user-decided 2026-11-14: "n개 받음" and "n개 구매 완료" lines are gone,
        // and the shelf buttons never give way to a progress or result line).
        batch.Result = batch.Bad ? Words($"구매가 멈췄습니다 {batch.Done}/{batch.Count}", $"Purchase stopped {batch.Done}/{batch.Count}") : "";
        if (batch.FromCard && _card != null && _cardBatch == batch)
        {
            // Back to the pick state (user-decided 2026-11-13: dev.8's result screen had to be closed and the card reopened to
            // buy more). The goods bought leave the list with the shelf refresh and those not bought stay ticked.
            _mode = CardMode.Pick;
            Chosen.ExceptWith(batch.DoneIds);
            _resultUntil = batch.Bad ? Time.unscaledTime + 4f : 0f;
        }
        Plugin.Diagnostics.Write(FormattableString.Invariant($"shopBulk.done outcome={outcome}; bought={batch.Done}; count={batch.Count}; spent={batch.Spent}"));
    }

    // Since the 2026-12-08 update BagLogic.ScheduleRewardPresentation queues each purchase's BagItemChangeS2C in
    // _pendingRewardPresentations and presents one at a time: ShowReward, then ApplyBagItemChange, then it waits for the window to
    // close. So a purchase's bag change (its Star Coins too) waits behind the window on screen. Those waiting are taken out in
    // order, handed to the window's ShowReward, which queues their items as one list in rewardsDataDic[0].showQueue while it
    // shows, and applied with the game's own ApplyBagItemChange. An entry the game would not show (an auto-transform in Item2 or
    // a hidden change, Item3 false) and everything behind it stay for the game.
    private static void TakeQueued(RuntimeObject logic, RuntimeObject window)
    {
        var bag = logic.Get("bag");
        var pending = bag?.Field("_pendingRewardPresentations");
        if (bag == null || pending == null) return;
        var taken = 0;
        while (pending.Get<int>("Count") > 0)
        {
            var next = pending.Call("Peek")!;
            var change = next.Field("Item1");
            if (change == null || next.Field("Item2") != null || !next.Field<bool>("Item3")) break;
            // The first one-argument ShowReward is the BagItemChangeS2C one (pinned by field-buffs); the argument check
            // throws before any call if not, and nothing has left the queue yet.
            window.Call("ShowReward", change);
            pending.Call("Dequeue");
            bag.Call("ApplyBagItemChange", change);
            taken++;
        }
        if (taken > 0) Plugin.Diagnostics.Write(FormattableString.Invariant($"shopBulk.rewardTake presentations={taken}"));
    }

    // The reward window keeps each purchase's items as one list in rewardsDataDic[0].showQueue and shows the next one per press
    // on it (ShowCommonReward). The lists queued behind the one on screen are folded into it, which ShowCommonReward then
    // redraws, so a bulk purchase ends on one window with every item. A failure stops only the folding for the session.
    private static void MergeRewards(RuntimeObject logic, RuntimeObject window)
    {
        if (_mergeOff || !window.Get<bool>("isShowing")) return;
        try
        {
            TakeQueued(logic, window);
            var data = window.Field("rewardsDataDic")?.Call("get_Item", 0); // type 0, the common rewards
            var queue = data?.Field("showQueue");
            var shown = data?.Field("itemList");
            var queued = queue?.Get<int>("Count") ?? 0;
            if (queued == 0 || shown == null || shown.Get<int>("Count") == 0) return;
            var merged = queue!.Call("Dequeue") ?? throw new InvalidOperationException("RewardsData.showQueue.Dequeue returned nothing");
            merged.Call("InsertRange", 0, shown); // what is on screen first, then each later purchase's items
            for (var i = 1; i < queued; i++) merged.Call("AddRange", queue.Call("Dequeue"));
            queue.Call("Enqueue", merged);
            window.Call("ShowCommonReward", RewardTitle);
            Plugin.Diagnostics.Write(FormattableString.Invariant($"shopBulk.rewardMerge lists={queued + 1}; items={merged.Get<int>("Count")}"));
        }
        catch (Exception ex) { _mergeOff = true; Plugin.Diagnostics.Error("ShopBulk.rewardMerge", ex); }
    }

    private static string Words(string korean, string english) => ModText.Korean ? korean : english;

    private static void Create(RuntimeObject ui, RuntimeObject anchor)
    {
        _ui = ui;
        // The Buy All button's own text (n8, "购买完成" once everything is bought), or the panel's refresh time.
        _face = anchor.Call("GetChild", "n8") ?? ui.Field("txt_RefreshTime");
        _layer = NativeUi.Component(ui, ui.Get<float>("width"), ui.Get<float>("height"));
        // The two buttons ride on a group as tall as the Buy All button plus the room above it, its pivot at the group's
        // bottom-right corner, the button's own (1, 1): copying the button's x, rotation and visibility each frame moves them
        // with its Cut in. Not opaque, so presses between the bubbles still reach the button.
        _group = NativeUi.Component(_layer, anchor.Get<float>("width"), anchor.Get<float>("height") - FreeDy);
        _group.Call("SetPivot", 1f, 1f, false);
        _free = new Bubble(_group);
        _free.Root.Call("SetXY", BubbleDx, 0f);
        _bulk = new Bubble(_group);
        _bulk.Root.Call("SetXY", BubbleDx, PickDy - FreeDy);
        Plugin.Diagnostics.Write("shopBulk.show");
    }

    // The settings list's text face without the template's outline, dilation or shadow (user-reported 2026-11-13: the
    // light template's thick outline merged with white text at 15 into a blur).
    private static RuntimeObject Text(RuntimeObject parent, string text, float x, float y, float width, float height, int size, Color color)
    {
        var label = NativeUi.Label(parent, text, x, y, width, height, size);
        ModUi.Plain(label, color);
        return label;
    }

    // The shop's own face for the buttons and the card title (the template face read thin and small in game, 1.9.2-dev.5), in
    // dark ink without letter spacing, outline or shadow: negative spacing made letters overlap at button sizes (dev.7,
    // 2026-11-13), and the buttons sit on light fills.
    private static void Face(RuntimeObject label)
    {
        if (_face == null || _face.Get<bool>("isDisposed")) return;
        NativeUi.CopyTextFormat(label, _face);
        var format = label.Get("textFormat")!;
        format.SetField("letterSpacing", 0); format.SetField("outline", 0f); format.SetField("shadowOffset", Vector2.zero);
        format.SetField("color", BubbleInk);
        label.Set("textFormat", format);
    }

    // The Star Coin icon of the Common package (the exchange shop's own goods show theirs through loaders).
    private static RuntimeObject Coin(RuntimeObject parent, float size)
    {
        var coin = NativeUi.Create("Common", "星币") ?? throw new TypeLoadException("Common/星币 unavailable");
        var scale = size / Math.Max(coin.Get<float>("width"), 1f);
        coin.Call("SetScale", scale, scale);
        coin.Set("touchable", false);
        parent.Call("AddChild", coin);
        return coin;
    }

    // Hover lifts a live button a little and a press pushes it in, as the screen's own buttons do (scaled about its centre).
    private static void Feel(RuntimeObject root, IntPtr hover, bool live)
    {
        var target = !live ? 1f : _down == root.Pointer && Input.GetMouseButton(0) ? 0.95f : hover == root.Pointer ? 1.04f : 1f;
        var now = root.Get<float>("scaleX");
        if (Math.Abs(now - target) < 0.0005f) return;
        var next = Mathf.MoveTowards(now, target, Time.unscaledDeltaTime * 1.5f);
        root.Call("SetScale", next, next);
    }

    private static void Show(RuntimeObject item, bool visible)
    {
        if (item.Get<bool>("visible") != visible) item.Set("visible", visible);
    }

    private static void Fade(RuntimeObject item, float alpha)
    {
        if (Math.Abs(item.Get<float>("alpha") - alpha) > 0.001f) item.Set("alpha", alpha);
    }

    // The official Buy All's only motion is StoreExchangePanel's Cut in as the shop opens (x and rotation about the button's
    // bottom-right corner); a tab change only shows or hides it (RefreshBuyAllButton). The buttons copy all of it (2026-12-15).
    private static void Follow(RuntimeObject anchor)
    {
        var group = _group!;
        var x = anchor.Get<float>("x"); var y = anchor.Get<float>("y") + FreeDy;
        if (Math.Abs(group.Get<float>("x") - x) > 0.01f || Math.Abs(group.Get<float>("y") - y) > 0.01f) group.Call("SetXY", x, y);
        var rotation = anchor.Get<float>("rotation");
        if (Math.Abs(group.Get<float>("rotation") - rotation) > 0.001f) group.Set("rotation", rotation);
        Show(group, anchor.Get<bool>("visible"));
        Fade(group, anchor.Get<float>("alpha"));
    }

    private static void Layout(RuntimeObject anchor, bool blocked)
    {
        Follow(anchor);
        var hover = blocked ? IntPtr.Zero : Hover();
        // The two buttons always stay (user-decided 2026-11-14); while a claim or purchase runs they only stop answering. A button
        // with nothing to act on is gray, without a count (user-decided 2026-11-13).
        var free = Shelf.Any(g => g.Free);
        _free!.Show(Words("무료 일괄 수령", "Claim All Free"), free ? Green : BubbleGray, free ? BubbleInk : Color.white);
        _bulk!.Show(Words("골라서 구매", "Pick & Buy"), Shelf.Count > 0 ? BubbleYellow : BubbleGray, Shelf.Count > 0 ? BubbleInk : Color.white);
        Feel(_free.Root, hover, free && _batch == null && _card == null);
        Feel(_bulk.Root, hover, Shelf.Count > 0 && _batch == null && _card == null);
        if (_card == null) return;
        // Draft MB: the open pop, or the closing fade that disposes the card when it ends.
        var now = Time.unscaledTime;
        if (_closingAt >= 0f)
        {
            var u = (now - _closingAt) / CloseTime;
            if (u >= 1f) { CloseCard(); return; }
            Motion(1f - u, 1f - 0.04f * u, 1f - u);
        }
        else
        {
            var t = Math.Min(1f, (now - _openedAt) / OpenTime);
            Motion(Math.Min(1f, 1.6f * t), 0.92f + 0.08f * EaseOutBack(t), 1f - (1f - t) * (1f - t) * (1f - t));
        }
        // While picking, the card follows the shelf: a goods that left (or arrived) rebuilds it, keeping the ticks of those
        // that stay. A purchase keeps the rows it started with.
        if (_mode == CardMode.Pick && _closingAt < 0f && Ids() != _cardIds) { OpenCard(false); if (_card == null) return; }
        _card.Call("SetXY", (_ui!.Get<float>("width") - CardW) / 2, PickBuyAllPlan.CardTop(_card.Get<float>("height"), _ui.Get<float>("height"), Rise, Margin));
        var pick = _mode == CardMode.Pick;
        var batch = _cardBatch;
        foreach (var row in Rows)
        {
            if (pick)
            {
                var on = Chosen.Contains(row.Id);
                var over = hover == row.Root.Pointer;
                Show(row.Back, on || over);
                SmoothShape.Restyle(row.Back, on ? Picked : HoverFill, 2.5f, on ? Picked : HoverLine);
                Show(row.Box, true); Show(row.Disc, false); Show(row.Spinner, false);
                SmoothShape.Restyle(row.Box, on ? Yellow : Color.white, 3.5f, Color.black);
                Show(row.Check, true); Fade(row.Check, on ? 1f : CheckIdle);
                foreach (var part in row.Parts) Fade(part, 1f);
                continue;
            }
            // Buying: the goods of the purchase show their state at the checkbox's place; the rest are faded.
            var mine = batch != null && batch.Ids.Contains(row.Id);
            var done = mine && batch!.DoneIds.Contains(row.Id);
            var current = mine && batch!.Current == row.Id;
            Show(row.Back, false);
            foreach (var part in row.Parts) Fade(part, mine ? 1f : 0.4f);
            Show(row.Disc, done);
            Show(row.Spinner, current);
            if (current) row.Spinner.Set("rotation", now * 300f % 360f);
            Show(row.Box, mine && !done && !current);
            if (mine && !done) SmoothShape.Restyle(row.Box, Flat, 2.5f, FlatLine);
            Show(row.Check, done); Fade(row.Check, 1f);
        }
        foreach (var preset in Presets)
        {
            var goods = Tier(preset.Tier);
            var usable = goods.Count > 0;
            var active = pick && usable && goods.All(g => Chosen.Contains(g.Id));
            var over = pick && usable && hover == preset.Root.Pointer;
            SmoothShape.Restyle(preset.Shape, !usable ? Flat : active ? Yellow : Cream, 3f, !usable ? Flat : active ? Color.black : over ? HoverLine : Tan);
            preset.Label.Set("color", usable ? Ink : FlatText);
            Feel(preset.Root, hover, pick && usable);
        }
        Show(_close!, _mode != CardMode.Buying);
        Feel(_close!, hover, _mode != CardMode.Buying);
        var footY = _sumCount!.Get<float>("y");
        if (pick)
        {
            var picked = Shelf.Where(g => Chosen.Contains(g.Id)).ToList();
            var total = picked.Sum(g => g.Price);
            var shortOf = total > _coins;
            var result = now < _resultUntil ? batch : null; // the purchase just ended: its result for a moment
            if (result != null)
            {
                _sumCount.Set("text", result.Result);
                _sumCount.Set("color", result.Bad ? Red : Ink);
                if (result.Spent > 0) Sum(result.Spent, Ink, footY);
                else { Show(_sumCoin!, false); Show(_sumAmount!, false); }
                Held(Words($"보유 {_coins}", $"Balance {_coins}"), Muted);
            }
            else
            {
                _sumCount.Set("text", Words($"{picked.Count}개 선택", $"{picked.Count} selected"));
                _sumCount.Set("color", Ink);
                Sum(total, shortOf ? Red : Ink, footY);
                Held(shortOf ? Words($"보유 {_coins} · 스타 코인이 부족합니다", $"Balance {_coins} · not enough Star Coins")
                    : picked.Count > 0 ? Words($"보유 {_coins} → {_coins - total}", $"Balance {_coins} → {_coins - total}") : Words($"보유 {_coins}", $"Balance {_coins}"),
                    shortOf ? Red : Muted);
            }
            Show(_cardBar!, false); Show(_cardBarFill!, false);
            _cancel!.Show(Words("취소", "Cancel"), Cream);
            _buy!.Show(Words("구매", "Buy"), picked.Count > 0 && !shortOf ? Yellow : Gray);
            Feel(_cancel.Root, hover, true);
            Feel(_buy.Root, hover, picked.Count > 0 && !shortOf);
        }
        else
        {
            var b = batch!;
            _sumCount.Set("text", b.Free ? Words($"받는 중 {b.Done}/{b.Count}", $"Claiming {b.Done}/{b.Count}") : Words($"구매 중 {b.Done}/{b.Count}", $"Buying {b.Done}/{b.Count}"));
            _sumCount.Set("color", Ink);
            Show(_sumCoin!, false); Show(_sumAmount!, false); Show(_held!, false); Show(_heldCoin!, false);
            Show(_cardBar!, true);
            var bw = _cardBar!.Get<float>("width");
            var fw = b.Count == 0 ? 0f : bw * b.Done / b.Count;
            Show(_cardBarFill!, fw > 17f); _cardBarFill!.Call("SetSize", Math.Max(fw, 17f), 17f);
            SmoothShape.Fill(_cardBarFill, b.Free ? Green : Yellow);
            Show(_cancel!.Root, false);
            _buy!.Show(b.Stop ? Words("중지 중", "Stopping") : Words("중지", "Stop"), Cream);
            Feel(_buy.Root, hover, !b.Stop);
        }
    }

    // "N 사용" with the coin after the footer's lead text.
    private static void Sum(int total, Color color, float y)
    {
        var cx = 31f + _sumCount!.Get<float>("textWidth") + 12f;
        Show(_sumCoin!, true); _sumCoin!.Call("SetXY", cx, y + 8.5f); // centred on the 43-high line
        Show(_sumAmount!, true); _sumAmount!.Call("SetXY", cx + 34f, y);
        _sumAmount.Set("text", Words($"{total} 사용", total.ToString()));
        _sumAmount.Set("color", color);
    }

    // The balance line under it, led by the Star Coin icon (user-requested 2026-11-13).
    private static void Held(string text, Color color)
    {
        Show(_heldCoin!, true); Show(_held!, true);
        _held!.Set("text", text); _held.Set("color", color);
    }

    private static void Motion(float alpha, float scale, float dim)
    {
        if (Math.Abs(alpha - _shownAlpha) > 0.001f) { _card!.Set("alpha", alpha); _shownAlpha = alpha; }
        if (Math.Abs(scale - _shownScale) > 0.0005f) { _card!.Call("SetScale", scale, scale); _shownScale = scale; }
        if (Math.Abs(dim - _shownDim) > 0.001f) { _dim!.Set("alpha", dim); _shownDim = dim; }
    }

    private static float EaseOutBack(float t)
    {
        const float s = 1.4f;
        t -= 1f;
        return t * t * ((s + 1f) * t + s) + 1f;
    }

    private static string Ids() => string.Join(",", Shelf.Select(g => g.Id));

    // Draft D's basket card over a dimmed screen: presets, one row per buyable goods, the total and 취소 / 구매.
    private static void OpenCard(bool fresh)
    {
        CloseCard(keepChoice: !fresh);
        if (Shelf.Count == 0) return;
        // A fresh card ticks the goods of the presets remembered when the last one closed (issue #26, PickBuyAllPlan).
        if (fresh)
        {
            Chosen.Clear(); Pressed.Clear();
            foreach (var tier in PickBuyAllPlan.Read(Plugin.PickBuyAllPresets.Value)) foreach (var g in Tier(tier)) Chosen.Add(g.Id);
        }
        var goodsList = Order(Shelf);
        var n = goodsList.Count;
        var layerW = _ui!.Get<float>("width"); var layerH = _ui.Get<float>("height"); // the panel's size, as it is now
        var rowH = PickBuyAllPlan.RowHeight(n, layerH, RowH, RowsTop + FooterGap + FooterH, Rise, Margin);
        var footerTop = RowsTop + n * rowH + FooterGap;
        var h = footerTop + FooterH;
        _dim = NativeUi.Component(_layer!, layerW, layerH);
        _dim.Set("opaque", true); // a press here closes the card; the shop behind it takes no input while it is open
        var shade = RuntimeObject.New(RuntimeObject.FindClass("FairyGUI", "GGraph"));
        shade.Call("SetSize", layerW, layerH);
        shade.Get("shape")!.Call("DrawRect", 0f, Dim, Dim);
        shade.Set("touchable", false);
        _dim.Call("AddChild", shade);
        _card = NativeUi.Component(_layer!, CardW, h);
        _card.Set("opaque", true);
        _card.Call("SetPivot", 0.5f, 0.5f, false);
        SmoothShape.Create(_card, 7f, 10f, CardW, h, Shadow, Corner, Corner, Corner, Corner);
        SmoothShape.Create(_card, 0f, 0f, CardW, h, Cream, Corner, Corner, Corner, Corner, Outline, Color.black);
        // Band 1 of v11 (user-chosen 2026-12-15): the title strip inside the outline in the shop's selected-tab pink over a black
        // rule, the title white, and the official Buy All's cart mouse (draft 가 of v12) on its left end, rising above the card.
        var inner = Corner - Outline;
        SmoothShape.Create(_card, Outline, Outline, CardW - 2 * Outline, BandH, BandPink, inner, inner, 0f, 0f);
        SmoothShape.Create(_card, Outline, Outline + BandH, CardW - 2 * Outline, 3.5f, Color.black, 0f, 0f, 0f, 0f);
        Mascot(_card);
        var title = NativeUi.Label(_card, "", 151f, 14f, 380f, 55f, 36);
        Face(title);
        title.Set("text", Words("골라서 구매", "Pick & Buy")); title.Set("align", 0); title.Set("verticalAlign", 1);
        title.Set("color", Color.white);
        _close = NativeUi.Component(_card, 43f, 43f);
        _close.Set("opaque", true); _close.Call("SetXY", CardW - 65f, 19f); _close.Call("SetPivot", 0.5f, 0.5f, false);
        SmoothShape.Create(_close, 0f, 0f, 43f, 43f, Color.white, 21.5f, 21.5f, 21.5f, 21.5f, 3.5f, Color.black);
        foreach (var angle in new[] { 45f, -45f })
        {
            var bar = SmoothShape.Create(_close, 0f, 0f, 24f, 4.3f, Ink, 2.15f, 2.15f, 2.15f, 2.15f);
            bar.Call("SetPivot", 0.5f, 0.5f, true); bar.Call("SetXY", 21.5f, 21.5f); bar.Set("rotation", angle);
        }
        var px = 31f;
        // "50% 이상 할인" (user-renamed 2026-11-13 from 반값 이하) matches the rows' N% OFF tags.
        foreach (var (tier, ko, en) in new[] { (1, "무료", "Free"), (2, "배지", "Badges"), (3, "50% 이상 할인", "50%+ Off"), (4, "전부", "All") })
        {
            var preset = new Preset(_card, tier, Words(ko, en), px, 81f);
            Presets.Add(preset);
            px += preset.Root.Get<float>("width") + 12f;
        }
        // Dividers under the presets and above the footer, in every state (user-requested 2026-11-13).
        SmoothShape.Create(_card, 24f, RowsTop - 11f, CardW - 48f, 2.5f, Rule, 1.25f, 1.25f, 1.25f, 1.25f);
        var size = rowH >= 67f ? 25 : 21;
        for (var i = 0; i < n; i++) Rows.Add(NewRow(goodsList[i], RowsTop + i * rowH, rowH, size));
        SmoothShape.Create(_card, 24f, footerTop, CardW - 48f, 2.5f, Rule, 1.25f, 1.25f, 1.25f, 1.25f);
        _sumCount = Text(_card, "", 31f, footerTop + 12f, 360f, 43f, 25, Ink);
        _sumCount.Set("align", 0); _sumCount.Set("verticalAlign", 1);
        _sumCoin = Coin(_card, 26f);
        _sumAmount = Text(_card, "", 0f, footerTop + 12f, 192f, 43f, 25, Ink);
        _sumAmount.Set("align", 0); _sumAmount.Set("verticalAlign", 1);
        _heldCoin = Coin(_card, 19f); _heldCoin.Call("SetXY", 31f, footerTop + 58f);
        _held = Text(_card, "", 55f, footerTop + 53f, 324f, 29f, 17, Muted);
        _held.Set("align", 0); _held.Set("verticalAlign", 1); _held.Set("singleLine", true); _held.Set("autoSize", 3);
        _cardBar = SmoothShape.Create(_card, 31f, footerTop + 60f, CardW - 288f, 17f, Track, 8.5f, 8.5f, 8.5f, 8.5f, 2.5f, Color.black);
        _cardBarFill = SmoothShape.Create(_card, 31f, footerTop + 60f, 17f, 17f, Yellow, 8.5f, 8.5f, 8.5f, 8.5f, 2.5f, Color.black);
        _cancel = new Sticker(_card, 146f, ButtonH, 28);
        _cancel.Root.Call("SetXY", CardW - 382f - 3f, footerTop + 24f - 3f);
        _buy = new Sticker(_card, 192f, ButtonH, 29);
        _buy.Root.Call("SetXY", CardW - 218f - 3f, footerTop + 24f - 3f);
        _cardIds = Ids();
        _mode = CardMode.Pick;
        // A fresh card pops in; a rebuild for a changed shelf stays where it was.
        _openedAt = fresh ? Time.unscaledTime : Time.unscaledTime - OpenTime;
        _shownAlpha = _shownScale = _shownDim = -1f;
        if (fresh)
        {
            Motion(0f, 0.92f, 0f);
            Plugin.Diagnostics.Write(FormattableString.Invariant($"shopBulk.open goods={n}; ticked={Chosen.Count}"));
        }
    }

    // The official Buy All's cart mouse (StoreExchange/全部购买) on the band's left end. Decoration only: if the game renames
    // it, the card shows without it.
    private static void Mascot(RuntimeObject card)
    {
        try
        {
            var mouse = NativeUi.Create("StoreExchange", "全部购买");
            if (mouse == null) return;
            mouse.Call("SetScale", MascotScale, MascotScale);
            mouse.Call("SetXY", -48f, -Rise);
            card.Call("AddChild", mouse); // part of the card: a press on it does nothing, as on the card, and never closes it
        }
        catch (Exception ex) { Plugin.Diagnostics.State("shopBulk.mascot", "missing: " + ex.GetType().Name); }
    }

    // The shelf cell's grade background under a row's thumbnail, inset under its ring. Decoration only, like the mascot.
    private static RuntimeObject? Grade(RuntimeObject card, int quality, float x, float y, float t)
    {
        var name = quality >= 0 && quality < GradeImages.Length ? GradeImages[quality] : null;
        if (name == null) return null;
        try
        {
            var image = NativeUi.Create("Common_External", name);
            if (image == null) return null;
            var scale = (t - 6f) / Math.Max(image.Get<float>("width"), 1f);
            image.Call("SetScale", scale, scale); image.Call("SetXY", x + 3f, y + 3f);
            image.Set("touchable", false);
            card.Call("AddChild", image);
            return image;
        }
        catch (Exception ex) { Plugin.Diagnostics.State("shopBulk.grade", "missing: " + ex.GetType().Name); return null; }
    }

    private static Row NewRow(Goods g, float y, float rowH, int size)
    {
        var card = _card!;
        var row = new Row { Id = g.Id };
        row.Root = NativeUi.Component(card, CardW - 38f, rowH - 5f);
        row.Root.Set("opaque", true); row.Root.Call("SetXY", 19f, y - 2.5f); // the whole row ticks its goods
        row.Back = SmoothShape.Create(card, 19f, y - 2.5f, CardW - 38f, rowH - 5f, Picked, 17f, 17f, 17f, 17f, 2.5f, Picked);
        var cy = y + rowH / 2 - 5f;
        var t = rowH - 17f;
        var ty = cy - t / 2;
        // The thumbnail: lavender, the shelf's grade background over it (2026-12-15, draft A of v10), a black ring, the icon.
        row.Parts.Add(SmoothShape.Create(card, 31f, ty, t, t, ThumbBack, 10f, 10f, 10f, 10f));
        if (Grade(card, g.Quality, 31f, ty, t) is { } grade) row.Parts.Add(grade);
        row.Parts.Add(SmoothShape.Create(card, 31f, ty, t, t, new Color(0f, 0f, 0f, 0f), 10f, 10f, 10f, 10f, 3f, Color.black));
        if (g.Icon.Length > 0)
        {
            // The goods cell's own icon url (its loader_Goods), filling the thumbnail. The game's TextureLoader, which
            // UIManager.InstanceInit makes every package loader, also loads non-package urls (TextureManager), as HomePortrait's.
            var icon = RuntimeObject.New(RuntimeObject.FindClass("UI", "TextureLoader"));
            icon.Set("touchable", false);
            card.Call("AddChild", icon);
            icon.Call("SetSize", t - 5f, t - 5f); icon.Call("SetXY", 33.5f, ty + 2.5f);
            icon.Set("fill", 1); icon.Set("align", 1); icon.Set("verticalAlign", 1); // LoaderFillType.Scale, centred
            icon.Set("url", g.Icon);
            row.Parts.Add(icon);
        }
        var nameX = 31f + t + 19f;
        var name = Text(card, "", nameX, cy - 21.5f, 360f, 43f, size, Ink);
        name.Set("text", g.Name); // the game's own item name, never through ModText
        name.Set("align", 0); name.Set("verticalAlign", 1); name.Set("singleLine", true);
        row.Parts.Add(name);
        // As the shelf shows it (draft A): N% OFF, a struck old price, the coin and the price, free goods 0 and 100% OFF.
        var off = PickBuyAllPlan.Off(g.Price, g.Original);
        if (off > 0)
        {
            var tag = Text(card, $"{off}% OFF", 0f, 0f, 144f, 24f, 14, Ink);
            var tw = tag.Get<float>("textWidth") + 17f;
            var tx = nameX + name.Get<float>("textWidth") + 12f;
            row.Parts.Add(SmoothShape.Create(card, tx, cy - 12f, tw, 24f, Green, 12f, 12f, 12f, 12f, 2.5f, Color.black));
            card.Call("SetChildIndex", tag, card.Get<int>("numChildren") - 1);
            tag.Call("SetXY", tx, cy - 12f); tag.Call("SetSize", tw, 24f); tag.Set("align", 1); tag.Set("verticalAlign", 1);
            row.Parts.Add(tag);
        }
        var right = CardW - 98f;
        var price = Text(card, "", right - 168f, cy - 21.5f, 168f, 43f, size, Ink);
        price.Set("text", g.Price.ToString()); price.Set("align", 2); price.Set("verticalAlign", 1);
        row.Parts.Add(price);
        var coinX = right - price.Get<float>("textWidth") - 34f;
        var coin = Coin(card, 26f); coin.Call("SetXY", coinX, cy - 13f);
        row.Parts.Add(coin);
        if (g.Original > g.Price)
        {
            var old = Text(card, g.Original.ToString(), coinX - 7f - 96f, cy - 14.5f, 96f, 29f, 17, Muted);
            old.Set("align", 2); old.Set("verticalAlign", 1);
            row.Parts.Add(old);
            var ow = old.Get<float>("textWidth");
            row.Parts.Add(SmoothShape.Create(card, coinX - 7f - ow - 2f, cy - 1f, ow + 4f, 2f, Muted, 1f, 1f, 1f, 1f));
        }
        row.Box = SmoothShape.Create(card, CardW - 71f, cy - 18f, 36f, 36f, Color.white, 10f, 10f, 10f, 10f, 3.5f, Color.black);
        row.Disc = SmoothShape.Create(card, CardW - 71f, cy - 18f, 36f, 36f, Green, 18f, 18f, 18f, 18f, 3.5f, Color.black);
        row.Disc.Set("visible", false);
        row.Check = NativeUi.Icon(card, "打勾（大）", CardW - 65f, cy - 12f, 24f) ?? throw new TypeLoadException("Common/打勾（大） unavailable");
        row.Check.Set("color", Color.black); row.Check.Set("alpha", CheckIdle);
        // The purchase in progress: eight dots of falling shade, turning.
        row.Spinner = NativeUi.Component(card, 36f, 36f);
        row.Spinner.Set("touchable", false); row.Spinner.Call("SetXY", CardW - 71f, cy - 18f); row.Spinner.Call("SetPivot", 0.5f, 0.5f, false);
        for (var k = 0; k < 8; k++)
        {
            var angle = k * Mathf.PI / 4f;
            var shade = (60f + k * 22f) / 255f;
            SmoothShape.Create(row.Spinner, 18f + Mathf.Cos(angle) * 12f - 3.5f, 18f + Mathf.Sin(angle) * 12f - 3.5f, 7f, 7f,
                new Color(shade, shade, shade, 1f), 3.5f, 3.5f, 3.5f, 3.5f);
        }
        row.Spinner.Set("visible", false);
        return row;
    }

    // Draft MB's close: the card fades out over CloseTime, then CloseCard runs from Layout. Presses wait meanwhile.
    private static void BeginClose()
    {
        if (_closingAt < 0f) _closingAt = Time.unscaledTime;
        _down = IntPtr.Zero;
    }

    private static void CloseCard(bool keepChoice = false)
    {
        if (_card != null && !keepChoice) RememberPresets();
        GameUi.Dispose(_card); GameUi.Dispose(_dim);
        _card = _dim = _close = _sumCount = _sumCoin = _sumAmount = _held = _heldCoin = _cardBar = _cardBarFill = null;
        _buy = _cancel = null;
        Presets.Clear(); Rows.Clear(); _cardIds = "";
        _closingAt = -1f;
        if (keepChoice) return;
        Chosen.Clear();
        _mode = CardMode.Pick;
        _cardBatch = null;
    }

    // Issue #26 (user-decided 2026-12-15): however the card closes, and when 구매 is pressed, each preset with goods that day
    // is remembered as it shows, though one turned yellow only by another's goods is never added (PickBuyAllPlan).
    // The goods a purchase just bought count as ticked until the shelf drops them. A failure here never blocks the close.
    private static void RememberPresets()
    {
        try
        {
            var bought = _cardBatch?.DoneIds;
            var usable = new List<int>(); var shown = new List<int>();
            for (var tier = PickBuyAllPlan.Free; tier <= PickBuyAllPlan.All; tier++)
            {
                var goods = Tier(tier);
                if (goods.Count == 0) continue;
                usable.Add(tier);
                if (goods.All(g => Chosen.Contains(g.Id) || bought?.Contains(g.Id) == true)) shown.Add(tier);
            }
            var value = PickBuyAllPlan.Write(PickBuyAllPlan.Remember(PickBuyAllPlan.Read(Plugin.PickBuyAllPresets.Value), usable, shown, Pressed));
            if (value != Plugin.PickBuyAllPresets.Value) Plugin.PickBuyAllPresets.Value = value;
            Plugin.Diagnostics.Write("shopBulk.remember presets=" + (value.Length == 0 ? "none" : value));
        }
        catch (Exception ex) { Plugin.Logger.LogWarning("[골라서 구매] 프리셋 기억 실패: " + ex.GetType().Name); }
    }

    // What a press at this pointer would act on: the first of our targets on its hit path.
    private static IntPtr Match(IReadOnlyList<RuntimeObject> path)
    {
        foreach (var item in path)
        {
            var p = item.Pointer;
            if (_card != null)
            {
                if (_closingAt >= 0f) return IntPtr.Zero;
                if (_buy!.Hit(p) || _cancel!.Hit(p) || p == _close?.Pointer && _mode != CardMode.Buying || p == _dim?.Pointer || p == _card.Pointer) return p;
                if (Presets.Any(x => x.Root.Pointer == p) || Rows.Any(x => x.Root.Pointer == p)) return p;
            }
            else if (_free!.Hit(p) || _bulk!.Hit(p)) return p;
        }
        return IntPtr.Zero;
    }

    private static IntPtr Hover() => Match(GameUi.PointerPath());

    // Presses are read from the hit path (no listener on native objects): a press counts when it starts and ends on one item.
    private static void HandleInput()
    {
        // Esc closes the card as 취소 does; during a purchase it is 중지 (2026-12-15). The store's own Esc is held meanwhile.
        // An Esc that just closed a window on top (the reward window hides on Esc) may reach Input a frame after the window took
        // it, so one in the frame after a block is not the card's.
        if (_card != null && _closingAt < 0f && Input.GetKeyDown(KeyCode.Escape) && Time.frameCount > _blockedFrame + 1)
        {
            if (_mode == CardMode.Pick) BeginClose();
            else if (_cardBatch is { Stop: false } stopping)
            {
                stopping.Stop = true;
                Plugin.Diagnostics.Write(FormattableString.Invariant($"shopBulk.stop done={stopping.Done}; count={stopping.Count}; key=esc"));
            }
            return;
        }
        var hit = GameUi.PointerPath(hitTest: Input.GetMouseButtonDown(0) || Input.GetMouseButtonUp(0));
        if (Input.GetMouseButtonDown(0)) { _down = Match(hit); return; }
        if (!Input.GetMouseButtonUp(0)) return;
        var up = Match(hit);
        var pressed = _down; _down = IntPtr.Zero;
        if (up == IntPtr.Zero || up != pressed) return;
        if (_card == null)
        {
            if (_batch != null) return;
            if (_free!.Hit(up)) { var free = Tier(1); if (free.Count > 0) Start(free, false); } // free goods: at once, no card
            else if (_bulk!.Hit(up) && Shelf.Count > 0) OpenCard(true);
            return;
        }
        if (_mode == CardMode.Buying)
        {
            if (_buy!.Hit(up) && _cardBatch is { } running && !running.Stop)
            {
                running.Stop = true;
                Plugin.Diagnostics.Write(FormattableString.Invariant($"shopBulk.stop done={running.Done}; count={running.Count}"));
            }
            return;
        }
        _resultUntil = 0f; // any press on the card ends the result line
        if (up == _dim?.Pointer || up == _close?.Pointer || _cancel!.Hit(up)) { BeginClose(); return; }
        if (_buy!.Hit(up))
        {
            var goods = Order(Shelf.Where(g => Chosen.Contains(g.Id)));
            if (goods.Count == 0 || goods.Sum(g => g.Price) > _coins) return;
            RememberPresets(); // before the goods leave the shelf: a preset the purchase empties then keeps this state
            Start(goods, true);
            return;
        }
        foreach (var preset in Presets)
            if (preset.Root.Pointer == up)
            {
                var goods = Tier(preset.Tier);
                if (goods.Count == 0) return;
                var on = goods.All(g => Chosen.Contains(g.Id));
                Pressed.Add(preset.Tier);
                foreach (var g in goods) { if (on) Chosen.Remove(g.Id); else Chosen.Add(g.Id); } // its own goods only
                return;
            }
        foreach (var row in Rows)
            if (row.Root.Pointer == up) { if (!Chosen.Remove(row.Id)) Chosen.Add(row.Id); return; }
    }

    internal static void Clear()
    {
        ReturnEsc(force: true);
        CloseCard();
        GameUi.Dispose(_layer);
        _ui = _layer = _group = null;
        _free = _bulk = null; _face = null;
        // A purchase cut off here never reaches Finish: give its last rewards the same 3 s, or merging stays on for the session.
        if (_batch != null) _mergeUntil = Time.unscaledTime + 3f;
        _batch = null; _down = IntPtr.Zero;
        Shelf.Clear();
    }
}
