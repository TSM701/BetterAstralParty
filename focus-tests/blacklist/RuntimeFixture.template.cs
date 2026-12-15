using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
namespace BapBlacklist {
__SOURCE__

// The game's side, named as in the game, so the fake RuntimeObject below tells a field from a property and a missing member
// from a real one. The mod asks the server nothing, so Server only fills the game's list again.
static class World {
    internal static readonly string Root = Path.Combine(AppContext.BaseDirectory, "local");
    internal static readonly List<long> Server = new();
    internal static readonly List<string> Log = new(), Tips = new();
}
sealed class GameLogicManager { public static GameLogicManager _inst; public AccountLogic account { get; set; } public FriendLogic friend { get; set; } public RoomLogic room { get; } = new(); }
sealed class RoomLogic { public object curRoomInfo => null; public RoomSignal signal = new(); }
sealed class RoomSignal { public Signal roomPlayerChange = new(); }
sealed class AccountLogic { public long Id; public long GetPlayerID() => Id; }
sealed class PlayerCareer {
    public long playerId; public string _nick = "nick"; public int _LV = 7;
    public string GetNick(bool cover) => _nick;
}
sealed class PlayerFightData { public long PlayerId { get; set; } public string Name { get; set; } = "record"; public int HeadIcon { get; set; } = 11; public int Background { get; set; } = 12; public int PlayerLevel { get; set; } = 13; }
sealed class FriendSignal { public Signal refreshBlackFriends = new(); }
sealed class Signal { internal int Count; public void Dispatch() { Count++; (UIManager._inst.currentPanel as FriendPanel)?.OnRefreshBlackFriends(); } }
sealed class ReadOnlyReactiveProperty { internal bool Value; public void SetValue(bool value) => Value = value; }
sealed class FriendData {
    public long playerId; public string _nick; public int LV, headPropId, labelPropId;
    public string HeadURL => headPropId == 666 ? throw new Exception("no such item") : "ui://head"; public string Label => "label";
}
sealed class FriendLogic {
    public List<long> _BlacksList = new(), ShowBlacksList = new(), ShowApplyList = new();
    public Dictionary<long, FriendData> playersData = new(), ApplyDict = new();
    public FriendSignal signal = new(); public ReadOnlyReactiveProperty applyStatus = new();
    public bool IsBlack(long id) => _BlacksList.Contains(id);
    public bool IsAddForMe(long id) => ApplyDict.ContainsKey(id);
    public int GetBlackCount() => _BlacksList.Count;
    public void DeleteApply(long id) { ApplyDict.Remove(id); ShowApplyList.Remove(id); }
    public void PutInBlack(long id) { if (!IsBlack(id)) { _BlacksList.Add(id); signal.refreshBlackFriends.Dispatch(); } }
    public void PutOutBlack(long id) { if (IsBlack(id)) { _BlacksList.Remove(id); ShowBlacksList.Remove(id); signal.refreshBlackFriends.Dispatch(); } }
    internal void UpdateData() { _BlacksList.Clear(); _BlacksList.AddRange(World.Server); }
    internal void AnswerTab() {
        _BlacksList.Clear(); ShowBlacksList.Clear();
        foreach (var id in World.Server) { playersData.TryAdd(id, new() { playerId = id }); _BlacksList.Add(id); ShowBlacksList.Add(id); }
        signal.refreshBlackFriends.Dispatch();
    }
}
static class StaticGlobalData { public static int FRIEND_BLACKLIST_NUMBLIMIT => 30; }
static class UIHelper { public static string GetLocal(int id, int table) => table == 24 ? "tip " + id + " {0}" : null; }
sealed class UIManager { public static UIManager _inst = new(); public object currentPanel { get; set; } public SystemTipsWindow systemTips { get; } = new(); }
sealed class SystemTipsWindow { public void ShowTips(string text, float seconds) => World.Tips.Add(text); }
sealed class FriendPanel {
    public UIFriendPanel ui { get; } = new(); internal string Count => ui.com_BlackList.txt_blackNum.Shown;
    internal void OnRefreshBlackFriends() { if (ui.type.selectedIndex == 3) { ui.com_BlackList.txt_blackNum.SetVar("num", GameLogicManager._inst.friend.GetBlackCount() + "/30"); ui.com_BlackList.txt_blackNum.FlushVars(); } }
}
sealed class UIFriendPanel { public Controller type = new(); public UIFriend_Com_BlackList com_BlackList = new(); }
sealed class UIFriend_Com_BlackList { public GTextField txt_blackNum = new(); }
sealed class GTextField {
    Dictionary<string, string> _templateVars; internal string Shown = "00/00"; public Dictionary<string, string> templateVars => _templateVars; public bool isDisposed => false;
    public GTextField SetVar(string name, string value) { (_templateVars ??= new())[name] = value; return this; }
    public void FlushVars() => Shown = _templateVars["num"];
}
sealed class Controller { public int selectedIndex { get; set; } = 3; }
sealed class AccountInfoWindow {
    public PlayerCareer playerCareer; public List<FriendOperator> operatorData = new(); public UIAccountInfoWindow contentPane { get; } = new();
    internal bool Shown; internal int Reached; // Presses that came through to the game.
    public void QuitInfoWindow() => Shown = false;
    public void SetOperationVisible(bool visible) => contentPane.com_Main.com_Fight.btn_Block.visible = visible;
    internal void Open(long player, bool black) { playerCareer = new() { playerId = player }; operatorData = new() { new() { msgId = 1 }, new() { msgId = black ? 6 : 4 } }; contentPane.list_Operate.Items = new() { new(), new() }; Shown = true; }
}
sealed class FriendOperator { public int msgId; }
sealed class UIAccountInfoWindow { public GList list_Operate = new(); public UIAccountInfo_Com_Main com_Main = new(); }
sealed class UIAccountInfo_Com_Main { public UIAccountInfo_Com_FightInfo com_Fight = new(); }
sealed class UIAccountInfo_Com_FightInfo { public GButton btn_Block = new() { visible = false }; }
sealed class GList { internal List<GButton> Items = new(); public int numChildren => Items.Count; public GButton GetChildAt(int index) => Items[index]; }
sealed class GButton { public bool visible { get; set; } = true; public bool grayed { get; set; } public bool isDisposed => false; public object data; public EventListener onClick { get; } = new(); }
sealed class EventListener { public EventBridge _bridge = new(); }
sealed class EventBridge { public bool _isLocking; public void Retain() => _isLocking = true; public void Release() => _isLocking = false; }

// The mod's side.
static class Time { internal static float unscaledTime; }
static class Input { internal static bool Down, Up; internal static bool GetMouseButtonDown(int button) => Down; internal static bool GetMouseButtonUp(int button) => Up; }
sealed class Entry { internal bool Value = true; }
sealed class Log { internal void Write(string text) => World.Log.Add(text); internal void State(string key, string text) => World.Log.Add(key + "=" + text); }
static class Plugin { internal const string Version = "2026.0.0-dev.1"; internal static Entry BlacklistLimit = new(); internal static Log Diagnostics = new(); }
static class Compatibility { internal static bool Allowed(string feature) => true; internal static void Block(string feature, Exception error, Action clear) => throw new Exception("breaker " + feature + ": " + error, error); }
static class DevMenu {
    internal static string Pick;
    internal static bool Pressed(string id) { if (Pick != id) return false; Pick = null; return true; }
    internal static void Toggled(string id, bool on) { }
}
static class GameUi {
    internal static AccountInfoWindow Window = new(); internal static GButton Hit;
    internal static RuntimeObject Root => GameLogicManager._inst == null ? null : RuntimeObject.Wrap(Window);
    internal static RuntimeObject Find(RuntimeObject root, string type, int maxDepth) => Window.Shown && type == "AccountInfoWindow" ? RuntimeObject.Wrap(Window) : null;
    internal static bool Visible(RuntimeObject item) => item != null && Window.Shown;
    internal static IReadOnlyList<RuntimeObject> PointerPath(bool refresh) => Hit == null ? Array.Empty<RuntimeObject>() : new[] { RuntimeObject.Wrap(Hit) };
}
sealed class RuntimeObject {
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    internal static bool Loaded; // The game's code; nothing of it can be found before.
    static readonly List<Type> Known = new();
    static readonly ConditionalWeakTable<object, object> Ids = new(); static long _id = 1000;
    internal readonly object Target;
    RuntimeObject(object target) { Target = target; }
    internal static RuntimeObject Wrap(object target) => target == null ? null : new(target);
    internal IntPtr Pointer => (IntPtr)(long)Ids.GetValue(Target, _ => ++_id);
    internal string TypeName => Target.GetType().Name;
    internal static IntPtr FindClass(string ns, string name) {
        if (!Loaded) return IntPtr.Zero;
        var type = typeof(World).Assembly.GetType("BapBlacklist." + name) ?? throw new Exception("unknown class " + name);
        if (!Known.Contains(type)) Known.Add(type);
        return (IntPtr)(Known.IndexOf(type) + 1);
    }
    static Type TypeOf(IntPtr handle) => handle == IntPtr.Zero ? throw new TypeLoadException("Required runtime class is unavailable") : Known[(int)handle - 1];
    static FieldInfo FieldOf(Type type, string name) => type.GetField(name, Any) ?? throw new MissingFieldException(type.Name + "." + name);
    static object Invoke(Type type, object target, string name, object[] args) {
        var values = args.Select(value => value is RuntimeObject wrapped ? wrapped.Target : value).ToArray();
        var method = type.GetMethods(Any).SingleOrDefault(candidate => candidate.Name == name && candidate.GetParameters().Length == values.Length) ?? throw new MissingMethodException(type.Name + "." + name);
        // The bridge checks value types exactly, with no widening.
        for (var i = 0; i < values.Length; i++)
            if (values[i] is ValueType value && method.GetParameters()[i].ParameterType is { IsValueType: true } wanted && wanted != value.GetType()) throw new InvalidCastException(name + " wants " + wanted.Name);
        try { return method.Invoke(target, values); }
        catch (TargetInvocationException ex) { throw new InvalidOperationException("Game UI call failed: " + name, ex.InnerException); }
    }
    internal static RuntimeObject StaticField(IntPtr type, string name) => Wrap(FieldOf(TypeOf(type), name).GetValue(null));
    internal static RuntimeObject StaticCall(IntPtr type, string name, params object[] args) => Wrap(Invoke(TypeOf(type), null, name, args));
    internal static RuntimeObject New(IntPtr type) => Wrap(Activator.CreateInstance(TypeOf(type)));
    internal RuntimeObject Field(string name) => Wrap(FieldOf(Target.GetType(), name).GetValue(Target));
    internal T Field<T>(string name) => (T)FieldOf(Target.GetType(), name).GetValue(Target);
    internal void SetField(string name, object value) => FieldOf(Target.GetType(), name).SetValue(Target, value);
    internal RuntimeObject Get(string name) => Wrap(Invoke(Target.GetType(), Target, "get_" + name, Array.Empty<object>()));
    internal T Get<T>(string name) => (T)Invoke(Target.GetType(), Target, "get_" + name, Array.Empty<object>());
    internal void Set(string name, object value) => Invoke(Target.GetType(), Target, "set_" + name, new[] { value });
    internal RuntimeObject Call(string name, params object[] args) => Wrap(Invoke(Target.GetType(), Target, name, args));
    internal RuntimeObject CallOverload(string name, string[] types, params object[] args) => Call(name, args);
    internal T Result<T>(string name) => (T)Invoke(Target.GetType(), Target, name, Array.Empty<object>());
    internal T Result<T, A>(string name, A value) => (T)Invoke(Target.GetType(), Target, name, new object[] { value });
    internal T Value<T>() => (T)Target;
    internal string String() => (string)Target;
}

public static class Check {
    static void Require(bool value, string name) { if (!value) throw new Exception("Blacklist fixture: " + name + "\n" + string.Join("\n", World.Log.TakeLast(12))); Console.WriteLine("PASS: Blacklist fixture: " + name); }
    static FriendLogic Friend => GameLogicManager._inst.friend;
    static void Run(float seconds) {
        for (var end = Time.unscaledTime + seconds; Time.unscaledTime < end; Time.unscaledTime += .05f) BlacklistKeeper.Tick();
    }
    // A click as the game takes it: a locked listener drops it.
    static void Click(GButton button) {
        GameUi.Hit = button; Input.Down = true; BlacklistKeeper.Tick(); Input.Down = false; Input.Up = true;
        if (!button.onClick._bridge._isLocking) GameUi.Window.Reached++;
        BlacklistKeeper.Tick(); Input.Up = false; GameUi.Hit = null;
    }
    static GButton Operate => GameUi.Window.contentPane.list_Operate.Items[1];
    static void Open(long player, bool black) { GameUi.Window.Reached = 0; GameUi.Window.Open(player, black); Run(.3f); }
    static int Room => GameLogicManager._inst.room.signal.roomPlayerChange.Count;

    public static void Run() {
        if (Directory.Exists(World.Root)) Directory.Delete(World.Root, true);
        var file = Path.Combine(World.Root, "BetterAstralParty", "Blacklist", "100500.txt");
        // A cold start: no game code, then no manager, no logics, no login.
        Run(3); RuntimeObject.Loaded = true; Run(1);
        GameLogicManager._inst = new(); Run(1);
        GameLogicManager._inst.account = new(); GameLogicManager._inst.friend = new(); Run(1);
        Require(!World.Log.Any(line => line.Contains("off", StringComparison.Ordinal)), "a cold start does not turn the feature off");

        World.Server.AddRange(Enumerable.Range(200001, 30).Select(id => (long)id));
        GameLogicManager._inst.account.Id = 100500; Friend.UpdateData(); Run(1);
        Require(Friend._BlacksList.SequenceEqual(World.Server) && !File.Exists(file), "a login alone changes nothing");

        // Past the limit: the profile's button, then a match record's.
        Open(300001, black: false); Click(Operate); Run(.3f);
        Require(Friend.IsBlack(300001) && GameUi.Window.Reached == 0 && !GameUi.Window.Shown && Room == 1 && World.Tips[^1].StartsWith("tip 104", StringComparison.Ordinal) && File.ReadAllText(file).StartsWith("300001\t7\t", StringComparison.Ordinal),
            "the 31st is the mod's: in the game's list and the file, and the room's seats are drawn again");
        Open(100500, black: false); GameUi.Window.contentPane.list_Operate.Items.Clear(); GameUi.Window.operatorData.Clear();
        var block = GameUi.Window.contentPane.com_Main.com_Fight.btn_Block; block.visible = true; block.data = new PlayerFightData { PlayerId = 300002, HeadIcon = 666 }; Run(.1f);
        Click(block); Run(.3f);
        Require(Friend.IsBlack(300002) && GameUi.Window.Reached == 0 && block.grayed && !block.visible && !block.onClick._bridge._isLocking && File.ReadAllLines(file).Length == 2 && Room == 2, "a match record's button too, and it is let go");
        GameUi.Window.Shown = false;

        // Each answer of the server refills the game's list; the mod's players come back, in the tab once it shows.
        Require(Friend.playersData.Count == 0, "no details before the tab: an empty table means the friend list was not fetched yet");
        Friend.UpdateData(); Run(.3f); Require(Friend.IsBlack(300001) && Friend._BlacksList.Count == 32 && Friend.ShowBlacksList.Count == 0, "a friend-list change puts them back");
        var tab = new FriendPanel(); UIManager._inst.currentPanel = tab; var drawn = Friend.signal.refreshBlackFriends.Count;
        Friend.AnswerTab(); Run(1);
        Require(Friend.ShowBlacksList.Count == 32 && Friend.playersData[300001]._nick == "nick" && Friend.playersData[300002].headPropId == 0 && Friend.playersData[300002].labelPropId == 12 && Friend.signal.refreshBlackFriends.Count == drawn + 2,
            "the tab lists them with their details, a missing picture as the default, and draws again");
        Friend.signal.refreshBlackFriends.Dispatch(); var native = tab.Count; BlacklistKeeper.Tick(); Require(native == "32/30" && tab.Count == "32/∞", "the count has no limit, from the frame the game writes one");
        Friend.ApplyDict[300001] = new(); Friend.ShowApplyList.Add(300001); Friend.applyStatus.Value = true; Run(.3f);
        Require(Friend.ApplyDict.Count == 0 && Friend.ShowApplyList.Count == 0 && !Friend.applyStatus.Value, "their friend requests are hidden");

        // OFF takes them out and keeps the file; a later login finds them.
        Plugin.BlacklistLimit.Value = false; Run(.3f); Require(Friend._BlacksList.SequenceEqual(World.Server) && Friend.ShowBlacksList.Count == 30 && File.ReadAllLines(file).Length == 2 && tab.Count == "30/30", "OFF leaves only the server's players and the game's limit");
        Plugin.BlacklistLimit.Value = true; Run(.3f); Require(Friend._BlacksList.Count == 32 && tab.Count == "32/∞", "ON puts them back");
        GameLogicManager._inst.account.Id = 0; Run(.3f); GameLogicManager._inst.friend = new(); Friend.UpdateData(); GameLogicManager._inst.account.Id = 100500; Run(.3f);
        Require(Friend.IsBlack(300001) && Friend.IsBlack(300002) && Friend._BlacksList.Count == 32, "a new login reads them from the file");

        // Unblocking: the mod's own player here, the server's through the game.
        Open(300001, black: true); Click(Operate); Run(.3f);
        Require(!Friend.IsBlack(300001) && GameUi.Window.Reached == 0 && World.Tips[^1] == "tip 106 nick" && File.ReadAllLines(file).Length == 1 && Room == 3, "unblocking one of them shortens the file");
        Open(200005, black: true); Click(Operate); Require(GameUi.Window.Reached == 1 && File.ReadAllLines(file).Length == 1, "unblocking the server's player stays the game's"); GameUi.Window.Shown = false;
        World.Server.Remove(200005); Friend.PutOutBlack(200005); Run(.3f);
        Open(300003, black: false); Click(Operate); Run(.3f); Require(GameUi.Window.Reached == 1 && !Friend.IsBlack(300003), "a place freed on the server is the server's again"); GameUi.Window.Shown = false;
        Open(300002, black: true); Click(Operate); Run(.3f); Require(Friend._BlacksList.Count == 29 && tab.Count == "29/∞", "the last of them is out");
        Plugin.BlacklistLimit.Value = false; Run(.3f); Require(tab.Count == "29/30", "OFF gives the limit back with nobody kept too"); Plugin.BlacklistLimit.Value = true; Run(.3f);

        // The development menu's item: below the limit a block is the mod's while it is on, and stays after it.
        World.Server.RemoveRange(9, World.Server.Count - 9); Friend.UpdateData(); DevMenu.Pick = "blacklistFull"; Run(.3f);
        Open(300004, black: false); Click(Operate); Run(.3f); DevMenu.Pick = "blacklistFull"; Run(.3f); Friend.AnswerTab(); Run(.3f);
        Require(Friend.IsBlack(300004) && GameUi.Window.Reached == 0 && tab.Count == "10/∞" && World.Server.Count == 9 && File.ReadAllLines(file).Length == 1, "with the server's list taken as full the 10th is the mod's and stays");
        Open(300005, black: false); Click(Operate); Run(.3f); Require(GameUi.Window.Reached == 1 && !Friend.IsBlack(300005), "without it the next block is the game's again");
        Require(!World.Log.Any(line => line.Contains("30000", StringComparison.Ordinal) || line.Contains("100500", StringComparison.Ordinal)), "no ID in the log");
        Directory.Delete(World.Root, true);
    }
}
}
