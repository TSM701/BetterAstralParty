using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
namespace BapSkillCheck {
__SOURCE__

// The game's hand panel, named and stepping as in the game (HandCardPanel), so the fake RuntimeObject below tells a field from
// a property and a missing member from a real one.
enum KeyCode { None, M = 109, R = 114 }
enum KeyboardType { Skill = 14, Move = 15 }
static class GameSettings { internal static KeyCode Bound = KeyCode.M; public static KeyCode GetShortcutKey(KeyboardType type) => type == KeyboardType.Move ? Bound : KeyCode.None; }
sealed class GameLogicManager { public static GameLogicManager _inst = new(); public RoomLogic room { get; } = new(); public AccountLogic account { get; } = new(); public BattleLogic battle { get; } = new(); public WatchLogic watch { get; } = new(); }
sealed class RoomLogic { public RoomInfo curRoomInfo { get; } = new(); }
sealed class RoomInfo { public Info info = new(); public int Round { get; set; } = 1; }
sealed class Info { public int MapType { get; set; } = 5; }
sealed class AccountLogic { public long GetPlayerID() => 7; }
sealed class BattleLogic { public long curPlayerId { get; set; } }
sealed class WatchLogic { internal bool Watching; public bool PlayerIsWatcher() => Watching; }
sealed class UIHandCardPanel { public bool isDisposed { get; internal set; } public GButton btn_Move = new(); public UIHandCard_Com_Skill com_Skill = new(); }
sealed class UIHandCard_Com_Skill { public GButton btn_Skill = new(); }
sealed class GButton { public bool touchable { get; set; } = true; public bool grayed { get; set; } = true; public bool visible { get; set; } = true; public EventListener onClick { get; } = new(); internal bool Locked => onClick._bridge._isLocking; }
sealed class EventListener { public EventBridge _bridge = new(); }
sealed class EventBridge { public bool _isLocking; public void Retain() => _isLocking = true; public void Release() => _isLocking = false; }
static class Game {
    internal static UIHandCardPanel Ui = new(); internal static int Rolls;
    internal static GButton Move => Ui.btn_Move; internal static GButton Skill => Ui.com_Skill.btn_Skill;
    internal static void DealUseEffectCard(bool usable) { GameLogicManager._inst.battle.curPlayerId = 7; Move.touchable = true; Skill.touchable = usable; Move.grayed = false; Skill.grayed = !usable; Move.onClick._bridge.Release(); Skill.onClick._bridge.Release(); }
    internal static void ForbidOperate() { Skill.onClick._bridge.Retain(); Move.onClick._bridge.Retain(); }
    internal static void TimeOut() { Move.touchable = Skill.touchable = false; Move.grayed = Skill.grayed = true; }
    internal static void OtherTurn() { GameLogicManager._inst.battle.curPlayerId = 8; TimeOut(); }
    internal static void OperatorDice() { TimeOut(); Move.onClick._bridge.Retain(); Rolls++; }
    internal static void OnCancelThrowDiceC2S() { Move.touchable = Skill.touchable = true; Move.grayed = Skill.grayed = false; Move.onClick._bridge.Release(); }
    internal static void Click() { if (Move.touchable && !Move.Locked && !Move.grayed) OperatorDice(); } // Gray: OperatorDice returns, as no action is open.
}

// The mod's side.
static class Time { internal static float unscaledTime; }
static class Input {
    internal static bool Down, Up, Held; internal static KeyCode KeyDown, Key, KeyUp;
    internal static bool GetMouseButtonDown(int button) => Down; internal static bool GetMouseButtonUp(int button) => Up; internal static bool GetMouseButton(int button) => Held;
    internal static bool anyKeyDown => Down || KeyDown != KeyCode.None; internal static bool GetKeyDown(KeyCode key) => KeyDown == key; internal static bool GetKey(KeyCode key) => Key == key; internal static bool GetKeyUp(KeyCode key) => KeyUp == key;
}
sealed class Entry { internal bool Value = true; }
sealed class Log { internal readonly List<string> Lines = new(); internal void Write(string text) => Lines.Add(text); }
static class Plugin { internal static Entry SkillCheck = new(); internal static Log Diagnostics = new(); }
static class ModUi { internal static bool IsOpen; }
static class Compatibility { internal static bool Allowed(string feature) => true; internal static void Block(string feature, Exception error, Action clear) => throw new Exception("breaker " + feature + ": " + error, error); }
static class SkillCheckArt {
    internal static bool Shown, Rolled; internal static float Out(bool rolled) => rolled ? .4f : .2f;
    internal static void Draw(RuntimeObject ui, RuntimeObject move, RuntimeObject skill, float t, float gone, bool rolled) { if (Game.Ui.isDisposed) throw new Exception("drawn on a disposed panel"); Shown = gone < 0; Rolled = rolled; }
    internal static void Clear() => Shown = Rolled = false;
}
sealed class RootView { public TextField focus { get; internal set; } }
sealed class TextField { public TextField asTextInput => this; public bool focused => true; }
static class GameUi {
    internal static bool Panel = true, Fight; internal static object Hit; internal static RootView View = new();
    internal static RuntimeObject Root => RuntimeObject.Wrap(View);
    internal static RuntimeObject Find(RuntimeObject root, string type, int maxDepth) => Panel && type == "UIHandCardPanel" ? RuntimeObject.Wrap(Game.Ui) : null;
    internal static bool Visible(RuntimeObject item) => item.Get<bool>("visible"); internal static bool FightOn(RuntimeObject logic) => Fight;
    internal static IReadOnlyList<RuntimeObject> PointerPath(bool refresh) => Hit == null ? Array.Empty<RuntimeObject>() : new[] { RuntimeObject.Wrap(Hit) };
}
sealed class RuntimeObject {
    const BindingFlags Any = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
    static readonly List<Type> Known = new() { null };
    static readonly ConditionalWeakTable<object, object> Ids = new(); static long _id = 1000;
    readonly object Target; RuntimeObject(object target) { Target = target; }
    internal static RuntimeObject Wrap(object target) => target == null ? null : new(target);
    internal IntPtr Pointer => (IntPtr)(long)Ids.GetValue(Target, _ => ++_id);
    internal static IntPtr FindClass(string ns, string name) { var type = typeof(Game).Assembly.GetType("BapSkillCheck." + name, true); if (!Known.Contains(type)) Known.Add(type); return (IntPtr)Known.IndexOf(type); }
    internal static int EnumValue(string ns, string name, string field) => Convert.ToInt32(Enum.Parse(typeof(Game).Assembly.GetType("BapSkillCheck." + name, true), field));
    internal static bool IsPve(int map) => map != 1;
    static FieldInfo FieldOf(Type type, string name) => type.GetField(name, Any) ?? throw new MissingFieldException(type.Name + "." + name);
    static object Invoke(Type type, object target, string name, object[] args) {
        var method = type.GetMethod(name, Any) ?? throw new MissingMethodException(type.Name + "." + name); var wanted = method.GetParameters();
        return method.Invoke(target, args.Select((value, i) => wanted[i].ParameterType.IsEnum ? Enum.ToObject(wanted[i].ParameterType, value) : value).ToArray());
    }
    internal static RuntimeObject StaticField(IntPtr type, string name) => Wrap(FieldOf(Known[(int)type], name).GetValue(null));
    internal static RuntimeObject StaticCall(IntPtr type, string name, params object[] args) => Wrap(Invoke(Known[(int)type], null, name, args));
    internal RuntimeObject Field(string name) => Wrap(FieldOf(Target.GetType(), name).GetValue(Target));
    internal T Field<T>(string name) => (T)FieldOf(Target.GetType(), name).GetValue(Target);
    internal RuntimeObject Get(string name) => Wrap(Invoke(Target.GetType(), Target, "get_" + name, Array.Empty<object>()));
    internal T Get<T>(string name) => (T)Invoke(Target.GetType(), Target, "get_" + name, Array.Empty<object>());
    internal RuntimeObject Call(string name, params object[] args) => Wrap(Invoke(Target.GetType(), Target, name, args));
    internal T Value<T>() => (T)(Target is Enum ? Convert.ChangeType(Target, typeof(T)) : Target);
}

public static class Check {
    static void Require(bool value, string name) { if (!value) throw new Exception("Skill check fixture: " + name + "\n" + string.Join("\n", Plugin.Diagnostics.Lines.TakeLast(6))); Console.WriteLine("PASS: Skill check fixture: " + name); }
    static void Frame() { SkillCheckUi.Tick(); Time.unscaledTime += .02f; }
    static void Run(float seconds) { for (var end = Time.unscaledTime + seconds; Time.unscaledTime < end;) Frame(); }
    // The mod's tick comes before the game handles the frame's input.
    static void Click(object hit = null, float held = .06f) {
        GameUi.Hit = hit ?? Game.Move; Input.Down = Input.Held = true; Frame(); Input.Down = false; Run(held);
        Input.Held = false; Input.Up = true; SkillCheckUi.Tick(); if (ReferenceEquals(GameUi.Hit, Game.Move)) Game.Click(); Time.unscaledTime += .02f; Input.Up = false; GameUi.Hit = null; Frame();
    }
    // The key reaches the game in OnGUI, again and again while it is held.
    static void Key(float held) { Input.KeyDown = Input.Key = GameSettings.Bound; Game.Click(); SkillCheckUi.Tick(); Input.KeyDown = KeyCode.None; for (var end = Time.unscaledTime + held; Time.unscaledTime < end;) { Game.Click(); Frame(); }
        Input.Key = KeyCode.None; Input.KeyUp = GameSettings.Bound; SkillCheckUi.Tick(); Game.Click(); Time.unscaledTime += .02f; Input.KeyUp = KeyCode.None; Frame(); }
    static void NextTurn(bool usable = true) { Game.OtherTurn(); Run(.3f); GameLogicManager._inst.room.curRoomInfo.Round++; Game.DealUseEffectCard(usable); Run(.1f); Game.Rolls = 0; }

    public static void Run() {
        GameLogicManager._inst.battle.curPlayerId = 8; Game.Move.grayed = Game.Skill.grayed = false; Run(.3f); Require(!Game.Move.Locked, "buttons left open in another player's turn are left alone");
        GameLogicManager._inst.battle.curPlayerId = 7; Game.Move.grayed = Game.Skill.grayed = true; Run(.3f); Click(); Require(!Game.Move.Locked && !SkillCheckArt.Shown, "and so are the gray buttons before the player's own first turn opens");
        Game.OtherTurn(); Run(.3f); Require(!Game.Move.Locked, "another player's turn is left alone");
        Game.DealUseEffectCard(true); Run(.1f); Require(Game.Move.Locked && !SkillCheckArt.Shown, "the turn's first press on 이동 is held while the skill can be used");
        Click(); Require(Game.Rolls == 0 && SkillCheckArt.Shown, "it asks instead of rolling");
        Click(); Require(Game.Rolls == 0, "a double-click does not roll");
        Run(.5f); Require(!Game.Move.Locked, "then 이동 is the game's again"); Click(); Require(Game.Rolls == 1 && !SkillCheckArt.Shown && SkillCheckArt.Rolled, "and the next press rolls");
        Require(Game.Move.Locked, "the roll's own lock stays the game's"); Run(1); Require(!SkillCheckArt.Rolled, "the last frame goes");

        Game.OnCancelThrowDiceC2S(); Run(.1f); Require(Game.Move.Locked && !SkillCheckArt.Shown, "a refused roll gives the turn back without the guide showing by itself");
        Click(); Run(.5f); Click(); Require(Game.Rolls == 2, "and asks as at first");

        NextTurn(usable: false); Click(); Require(Game.Rolls == 1 && !SkillCheckArt.Shown, "a skill on cooldown asks nothing");
        NextTurn(); Key(held: 1); Require(Game.Rolls == 0 && SkillCheckArt.Shown, "the key asks too, and holding it does not roll"); Key(held: .05f); Require(Game.Rolls == 1, "the key's next press rolls");
        NextTurn(); GameUi.View.focus = new(); Key(held: .05f); Require(Game.Rolls == 0 && !SkillCheckArt.Shown, "typing the key's letter asks nothing"); GameUi.View.focus = null;
        Click(new object()); Require(!SkillCheckArt.Shown, "a press elsewhere asks nothing");

        // The skill, then a card, in the middle of it: the game's lock is never taken off.
        NextTurn(); Game.ForbidOperate(); Run(.1f); Require(Game.Move.Locked && Game.Skill.Locked, "the game's lock stays while a card or the skill is used");
        Plugin.SkillCheck.Value = false; Run(.1f); Require(Game.Move.Locked, "turning the setting off leaves the game's lock"); Plugin.SkillCheck.Value = true;
        Game.DealUseEffectCard(true); Run(.3f); Click(); Run(.5f); Game.ForbidOperate(); Run(.5f); Require(!SkillCheckArt.Shown && Game.Move.Locked, "using a card after the ask hides it");
        Game.DealUseEffectCard(true); Run(.1f); Require(SkillCheckArt.Shown && !Game.Move.Locked, "with the skill still unused it shows again, without asking again"); Click(); Require(Game.Rolls == 1, "and 이동 rolls");
        NextTurn(); Click(); Game.DealUseEffectCard(false); Run(1); Require(!SkillCheckArt.Shown && !Game.Move.Locked, "a used skill ends it"); Click(); Require(Game.Rolls == 1, "and 이동 rolls at once");

        // Whatever ends it lets the button go.
        NextTurn(); Plugin.SkillCheck.Value = false; Run(.1f); Require(!Game.Move.Locked, "OFF lets 이동 go"); Plugin.SkillCheck.Value = true; Run(.3f); Require(Game.Move.Locked, "ON holds it again");
        SkillCheckUi.Clear(); Require(!Game.Move.Locked, "PvP and the breaker let it go"); Run(.3f);
        Game.TimeOut(); Run(.1f); Require(!Game.Move.Locked, "the turn's time running out lets it go");
        NextTurn(); GameUi.Panel = false; Run(.3f); Require(!Game.Move.Locked, "leaving the match lets it go"); GameUi.Panel = true;
        NextTurn(); GameUi.Fight = true; Run(.1f); Require(!Game.Move.Locked, "a fight lets it go"); GameUi.Fight = false;
        GameLogicManager._inst.watch.Watching = true; Run(.3f); Require(!Game.Move.Locked, "a spectator is left alone"); GameLogicManager._inst.watch.Watching = false;
        foreach (var map in new[] { 1, 2, 10 }) { GameLogicManager._inst.room.curRoomInfo.info.MapType = map; Run(.3f); Require(!Game.Move.Locked, "map type " + map + " is left alone"); }
        GameLogicManager._inst.room.curRoomInfo.info.MapType = 5; Run(.3f); Require(Game.Move.Locked, "PvE holds it");
        Click(); Require(SkillCheckArt.Shown, "the guide shows"); Game.Ui.isDisposed = true; GameUi.Panel = false; Run(.3f); Require(!SkillCheckArt.Shown, "a match that ends under it takes it along"); GameUi.Panel = true;
        Game.Ui = new(); GameLogicManager._inst.room.curRoomInfo.Round = 1; Game.DealUseEffectCard(true); Run(.3f); Click(); Require(SkillCheckArt.Shown && Game.Rolls == 0, "a new match asks again in its first round");
    }
}
}
