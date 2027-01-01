using System.Text;
using UnityEngine;

namespace BetterAstralParty;

// 차단 목록 한도 해제 / Remove Blacklist Limit (편의 기능; default ON; user-requested 2026-12-15, rules in
// .agents/skills/bap-guide/references/rules/blacklist.md). The server keeps at most 30 blacklisted players (the Global table's FRIEND_BLACKLIST_NUMBLIMIT).
// While ON:
// - with the server's list full, the game's own block buttons (a profile's, a match record's) put the player into the mod's
//   list instead of asking the server, and the profile's unblock button takes such a player out again;
// - the mod's list is a file per account in %LOCALAPPDATA%\BetterAstralParty\Blacklist, so it outlives the mod's removal;
// - its players are put into the game's own list after every answer of the server, so whatever reads it works as it does for
//   the rest: their chat muted as a match starts, their rooms marked, their invites and friend requests left out, and the
//   friend screen's blacklist tab, whose count reads 9/∞ instead of 9/30.
// It runs in PvP too (user-decided 2026-12-15), so it sits before the PvP gate. Logs hold counts only, never an ID or a name.
internal static class BlacklistKeeper
{
    internal const string Feature = "BlacklistLimit"; // The settings row's action, so a tripped breaker grays it.
    private const float Interval = .1f, Retry = 5f;
    private const int BlockMessage = 4, UnblockMessage = 6; // FriendOperator.msgId, the button's text ID.
    private static readonly string[] TipTypes = { "System.String", "System.Single" };
    private static readonly bool DevelopmentBuild = Plugin.Version.Contains("-dev.", StringComparison.Ordinal);
    internal static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BetterAstralParty", "Blacklist");

    private static IntPtr _logicClass;
    private static long _own; // The account _extras belongs to; 0 before a login.
    private static List<BlacklistEntry>? _extras; // Null until the file is read, so nothing is ever written over an unread one.
    private static bool _unsaved, _trial; // _trial: the development menu's full server list.
    private static RuntimeObject? _friend, _window, _count; // _count: the tab's count label, while the tab shows.
    // The players this run put into the game's list. One of _extras that is missing here was in the server's own answer.
    private static readonly HashSet<long> Inserted = new();
    // What the game's lists looked like after the last merge: their change counters, and the friend requests waiting.
    private static readonly (int Black, int Shown, int RequestList, int Requests) Unread = (-1, -1, -1, -1);
    private static (int Black, int Shown, int RequestList, int Requests) _versions = Unread;
    private static float _next, _retryAt;

    private sealed record Site(RuntimeObject Item, long Id, bool Block, bool Record, bool Hold);
    private static readonly List<Site> Sites = new();
    private static readonly Dictionary<IntPtr, RuntimeObject> Held = new();
    private static IntPtr _pressed;

    // Every frame, before the PvP gate.
    internal static void Tick()
    {
        // Development menu: the server's list counts as full, so the mod's list can be tried without 30 blocks.
        if (DevelopmentBuild && DevMenu.Pressed("blacklistFull")) { _trial = !_trial; DevMenu.Toggled("blacklistFull", _trial); }
        if (!Compatibility.Allowed(Feature)) return;
        try
        {
            if (!Plugin.BlacklistLimit.Value) { Clear(); return; }
            if (Time.unscaledTime >= _next)
            {
                _next = Time.unscaledTime + Interval;
                Merge();
                _window = _extras == null || GameUi.Root is not { } root ? null : GameUi.Find(root, "AccountInfoWindow", maxDepth: 1);
                _count = _extras == null ? null : Tab()?.Field("com_BlackList")?.Field("txt_blackNum");
            }
            TickWindow();
            TickCount();
        }
        catch (Exception ex) { Compatibility.Block(Feature, ex, Clear); }
    }

    // OFF and the breaker: the buttons and the game's list as without the mod. The file stays.
    internal static void Clear()
    {
        Release();
        if (_own == 0) return;
        if (_friend != null)
        {
            RuntimeObject black = _friend.Field("_BlacksList")!, shown = _friend.Field("ShowBlacksList")!;
            foreach (var id in Inserted) { black.Call("Remove", id); shown.Call("Remove", id); }
            Refresh(_friend); // The game writes its own count and limit again.
        }
        Plugin.Diagnostics.State("blacklist", "off; taken out=" + Inserted.Count);
        Forget();
    }

    // The shared UI broke: no press is read any more, so the buttons must reach the game again.
    internal static void Release()
    {
        foreach (var item in Held.Values) Lock(item, false);
        Held.Clear();
        Sites.Clear();
        _pressed = IntPtr.Zero;
        _window = _count = null;
    }

    private static void Forget()
    {
        if (_unsaved) Save();
        _own = 0; _extras = null; _unsaved = false; _friend = null; _versions = Unread; _retryAt = 0;
        Inserted.Clear();
    }

    // Null for the first seconds of every start: this runs before the PvP gate, so before the game's own code is loaded
    // (2026.12.5-dev.17 and dev.18 read it then, and the breaker turned the feature off at every start).
    private static RuntimeObject? Logic()
    {
        if (_logicClass == IntPtr.Zero) _logicClass = RuntimeObject.FindClass("GameLogic", "GameLogicManager");
        return _logicClass == IntPtr.Zero ? null : RuntimeObject.StaticField(_logicClass, "_inst");
    }

    // The account's file, then its players into the game's list whenever that list changed (the server's answers refill it:
    // at login, on every friend change and each time the tab opens).
    private static void Merge()
    {
        var logic = Logic();
        var own = logic?.Get("account")?.Call("GetPlayerID")?.Value<long>() ?? 0;
        if (own != _own) { Forget(); _own = own; }
        if (own == 0 || logic!.Get("friend") is not { } friend) return;
        if ((_extras == null || _unsaved) && Time.unscaledTime >= _retryAt)
        {
            _retryAt = Time.unscaledTime + Retry;
            if (_extras == null) Load(); else Save();
        }
        if (_extras == null) return;
        if (friend.Pointer != _friend?.Pointer) { _friend = friend; _versions = Unread; Inserted.Clear(); }
        RuntimeObject black = friend.Field("_BlacksList")!, shown = friend.Field("ShowBlacksList")!,
            requestList = friend.Field("ShowApplyList")!, requests = friend.Field("ApplyDict")!;
        (int, int, int, int) Now() => (black.Field<int>("_version"), shown.Field<int>("_version"), requestList.Field<int>("_version"), requests.Get<int>("Count"));
        if (Now() == _versions) return;

        var refused = 0;
        foreach (var extra in _extras)
        {
            if (!friend.Result<bool, long>("IsBlack", extra.Id)) { black.Call("Add", extra.Id); Inserted.Add(extra.Id); }
            // The server does not know the block, so it passes on this player's friend requests, and the game filters them
            // before this merge. Only the list and its red point are cleared; the server is not answered.
            if (friend.Result<bool, long>("IsAddForMe", extra.Id)) { friend.Call("DeleteApply", extra.Id); refused++; }
        }
        if (refused > 0 && requests.Get<int>("Count") == 0) friend.Field("applyStatus")!.Call("SetValue", false);
        // The tab's own list is filled only by the answer to opening it, and so are the players' details: added before, they
        // would make the guild chat button think the friend list had already been fetched (FriendLogic.PlayersList).
        var listed = 0;
        if (shown.Get<int>("Count") > 0 || Tab() != null)
            foreach (var extra in _extras)
            {
                if (shown.Result<bool, long>("Contains", extra.Id)) continue;
                AddDetails(friend, extra);
                shown.Call("Add", extra.Id);
                listed++;
            }
        if (listed > 0) Refresh(friend);
        _versions = Now();
        Plugin.Diagnostics.State("blacklist", FormattableString.Invariant($"server={black.Get<int>("Count") - Inserted.Count}; extra={_extras.Count}; inserted={Inserted.Count}"));
        if (refused > 0) Plugin.Diagnostics.Write(FormattableString.Invariant($"blacklist.requests hidden={refused}"));
    }

    // The friend screen's UI while its blacklist tab shows.
    private static RuntimeObject? Tab() => RuntimeObject.StaticField(RuntimeObject.FindClass("UI", "UIManager"), "_inst")?.Get("currentPanel") is { TypeName: "FriendPanel" } panel
        && panel.Get("ui") is { } ui && ui.Field("type")?.Get<int>("selectedIndex") == 3 ? ui : null;

    // The limit in the tab's count (user-requested 2026-12-15). Every frame, since the game writes "9/30" at each redraw. The
    // sign is in the label's own font, the official one and the Korean patch's.
    private static void TickCount()
    {
        if (_count == null || _friend == null || _count.Get<bool>("isDisposed")) return;
        var text = FormattableString.Invariant($"{_friend.Result<int>("GetBlackCount")}/∞");
        if (_count.Get("templateVars") is { } vars && vars.Call("ContainsKey", "num")!.Value<bool>() && vars.Call("get_Item", "num")?.String() == text) return;
        _count.Call("SetVar", "num", text);
        _count.Call("FlushVars");
    }

    // The tab draws its rows and its count again. Only while it shows: the panel hides the loading tip first on any tab.
    private static void Refresh(RuntimeObject friend)
    {
        if (Tab() != null) friend.Field("signal")!.Field("refreshBlackFriends")!.Call("Dispatch");
    }

    private static void AddDetails(RuntimeObject friend, BlacklistEntry extra)
    {
        var players = friend.Field("playersData")!;
        if (players.Result<bool, long>("ContainsKey", extra.Id)) return;
        var data = RuntimeObject.New(RuntimeObject.FindClass("GameLogic", "FriendData"));
        data.SetField("playerId", extra.Id);
        data.SetField("_nick", extra.Nick);
        data.SetField("LV", extra.Level);
        data.SetField("headPropId", extra.Head);
        data.SetField("labelPropId", extra.Label);
        // An item a game update removed would stop the whole tab from drawing; 0 is the game's default picture.
        foreach (var (field, getter) in new[] { ("headPropId", "HeadURL"), ("labelPropId", "Label") })
            try { data.Get(getter); }
            catch (InvalidOperationException) { data.SetField(field, 0); }
        players.Call("TryAdd", extra.Id, data);
    }

    private static void TickWindow()
    {
        if (_window == null && Held.Count == 0) { _pressed = IntPtr.Zero; return; }
        Sites.Clear();
        if (_extras != null && _friend != null && GameUi.Visible(_window)) Collect(_window!, _friend, _extras);
        foreach (var (pointer, item) in Held.ToArray())
            if (!Sites.Exists(site => site.Hold && site.Item.Pointer == pointer)) { Lock(item, false); Held.Remove(pointer); }
        // Every frame, since the game's render of the list unlocks its buttons (EventListener.Set).
        foreach (var site in Sites) if (site.Hold) { Held[site.Item.Pointer] = site.Item; Lock(site.Item, true); }

        var down = Input.GetMouseButtonDown(0);
        if (!down && !Input.GetMouseButtonUp(0)) return;
        var path = Sites.Count == 0 ? null : GameUi.PointerPath(refresh: true);
        var target = path == null ? null : Sites.Find(site => path.Any(hit => hit.Pointer == site.Item.Pointer));
        if (down) { _pressed = target?.Item.Pointer ?? IntPtr.Zero; return; }
        var pressed = _pressed;
        _pressed = IntPtr.Zero;
        if (target == null || target.Item.Pointer != pressed) return;
        if (target.Block) Block(_window!, _friend!, _extras!, target); else Unblock(_window!, _friend!, _extras!, target);
    }

    // The buttons whose press is the mod's: both block buttons while the server's list is full, and the unblock button of a
    // player the mod keeps. The profile's are found by the game's own message ID, not their text, which a patch may change.
    private static void Collect(RuntimeObject window, RuntimeObject friend, List<BlacklistEntry> extras)
    {
        var ui = window.Get("contentPane");
        var full = _trial || ServerCount(friend) >= Limit();
        var id = window.Field("playerCareer")?.Field<long>("playerId") ?? 0;
        if (window.Field("operatorData") is { } operators && ui?.Field("list_Operate") is { } list)
            for (int i = 0, count = Math.Min(operators.Get<int>("Count"), list.Get<int>("numChildren")); i < count; i++)
            {
                var message = operators.Call("get_Item", i)!.Field<int>("msgId");
                if (message == BlockMessage && full || message == UnblockMessage && extras.Exists(extra => extra.Id == id))
                    Sites.Add(new(list.Call("GetChildAt", i)!, id, message == BlockMessage, false, message == BlockMessage || Inserted.Contains(id)));
            }
        if (full && ui?.Field("com_Main")?.Field("com_Fight")?.Field("btn_Block") is { } button && button.Get<bool>("visible") && !button.Get<bool>("grayed")
            && button.Field("data") is { TypeName: "PlayerFightData" } data && data.Get<long>("PlayerId") is var player && player >= BlacklistPlan.FirstPlayer
            && !friend.Result<bool, long>("IsBlack", player))
            Sites.Add(new(button, player, true, true, true));
    }

    // The server counts only its own list, so the players the mod put into the game's list do not fill it.
    private static int ServerCount(RuntimeObject friend) => BlacklistPlan.ServerCount(friend.Result<int>("GetBlackCount"), Inserted.Count);
    private static int Limit() => RuntimeObject.StaticCall(RuntimeObject.FindClass("", "StaticGlobalData"), "get_FRIEND_BLACKLIST_NUMBLIMIT")!.Value<int>();

    // FairyGUI's own lock: a locked listener drops the click before the game's callback.
    private static void Lock(RuntimeObject item, bool on)
    {
        if (item.Get<bool>("isDisposed")) return;
        var bridge = item.Get("onClick")!.Field("_bridge")!;
        if (bridge.Field<bool>("_isLocking") != on) bridge.Call(on ? "Retain" : "Release");
    }

    // What the game does once the server accepted a block: its list and signals (PutInBlack), the waiting room's seats, its
    // tip, then the profile closes or the record's buttons go.
    private static void Block(RuntimeObject window, RuntimeObject friend, List<BlacklistEntry> extras, Site site)
    {
        if (extras.Exists(extra => extra.Id == site.Id)) return;
        extras.Add(site.Record ? FromRecord(friend, site) : FromProfile(window, friend, site.Id));
        Save();
        friend.Call("PutInBlack", site.Id);
        Inserted.Add(site.Id);
        RedrawRoom();
        Tip(104, null);
        if (site.Record) { site.Item.Set("grayed", true); window.Call("SetOperationVisible", false); }
        else window.Call("QuitInfoWindow");
        Plugin.Diagnostics.Write(FormattableString.Invariant($"blacklist.block from={(site.Record ? "record" : "profile")}; extra={extras.Count}; saved={!_unsaved}"));
    }

    // A player the server holds too (blocked there while the mod was away) is only taken out of the file; the press itself
    // reaches the game, which asks the server.
    private static void Unblock(RuntimeObject window, RuntimeObject friend, List<BlacklistEntry> extras, Site site)
    {
        extras.RemoveAll(extra => extra.Id == site.Id);
        Save();
        var local = Inserted.Remove(site.Id);
        Plugin.Diagnostics.Write(FormattableString.Invariant($"blacklist.unblock local={local}; extra={extras.Count}; saved={!_unsaved}"));
        if (!local) return;
        var nick = window.Field("playerCareer")!.Call("GetNick", false)?.String();
        friend.Call("PutOutBlack", site.Id);
        RedrawRoom();
        Tip(106, nick);
        window.Call("QuitInfoWindow");
    }

    // The seats of a waiting room mark a blacklisted player; the game sends this after every answer, in a room or not.
    private static void RedrawRoom() => Logic()?.Get("room")?.Field("signal")?.Field("roomPlayerChange")?.Call("Dispatch");

    // A profile holds its picture only as an address, so the item IDs come from the friend screen's data, or from the room both
    // players are in; without either the tab shows the default picture.
    private static BlacklistEntry FromProfile(RuntimeObject window, RuntimeObject friend, long id)
    {
        var career = window.Field("playerCareer")!;
        var (head, label) = Known(friend, id) ?? (0, 0);
        if (head == 0 && Logic()?.Get("room")?.Get("curRoomInfo")?.Call("GetPlayerById", id)?.Call("GetFashionPlan") is { } plan)
        {
            int Part(int kind) => plan.Result<bool, int>("ContainsKey", kind) ? plan.Result<int, int>("get_Item", kind) : 0;
            (head, label) = (Part(1), Part(2));
        }
        return new(id, career.Field("_nick")?.String() ?? "", career.Field<int>("_LV"), head, label);
    }

    private static BlacklistEntry FromRecord(RuntimeObject friend, Site site)
    {
        var data = site.Item.Field("data")!;
        var (head, label) = Known(friend, site.Id) ?? (data.Get<int>("HeadIcon"), data.Get<int>("Background"));
        return new(site.Id, data.Get("Name")?.String() ?? "", data.Get<int>("PlayerLevel"), head, label);
    }

    private static (int Head, int Label)? Known(RuntimeObject friend, long id)
    {
        var players = friend.Field("playersData")!;
        if (!players.Result<bool, long>("ContainsKey", id)) return null;
        var data = players.Call("get_Item", id)!;
        return (data.Field<int>("headPropId"), data.Field<int>("labelPropId"));
    }

    // The game's own tip for the same result (FriendLogic.RequestFriendOpC2S's answer): table 24, for 1.5 s.
    private static void Tip(int id, string? nick)
    {
        var tip = RuntimeObject.StaticCall(RuntimeObject.FindClass("UI", "UIHelper"), "GetLocal", id, 24)?.String();
        if (tip != null) RuntimeObject.StaticField(RuntimeObject.FindClass("UI", "UIManager"), "_inst")?.Get("systemTips")
            ?.CallOverload("ShowTips", TipTypes, tip.Replace("{0}", nick ?? "", StringComparison.Ordinal), 1.5f);
    }

    private static string FilePath => Path.Combine(Folder, FormattableString.Invariant($"{_own}.txt"));

    private static void Load()
    {
        try { _extras = File.Exists(FilePath) ? BlacklistPlan.Parse(File.ReadAllLines(FilePath)) : new(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Plugin.Diagnostics.State("blacklist.file", "read failed: " + ex.GetType().Name); }
    }

    // On the disk before it takes the old file's place, so a power cut leaves one or the other. A failed write is tried again.
    private static void Save()
    {
        _unsaved = true;
        try
        {
            Directory.CreateDirectory(Folder);
            var staging = FilePath + ".tmp";
            using (var file = new FileStream(staging, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                file.Write(Encoding.UTF8.GetBytes(BlacklistPlan.Format(_extras!)));
                file.Flush(true);
            }
            File.Move(staging, FilePath, true);
            _unsaved = false;
            Plugin.Diagnostics.State("blacklist.file", "saved");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Plugin.Diagnostics.State("blacklist.file", "write failed: " + ex.GetType().Name); }
    }
}
