using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
namespace BapAirbag {
__SOURCE__

// The game's fight, named and stepping as in the game, so the fake RuntimeObject below tells a field from a property. The show
// itself reads IncHp through VictimHp and VictimIncHp as BattleShowDirector does.
enum PKShowProcess { None, ShowDice, AttackerHit, DefenderDead, ChainHit, BattleDraw }
sealed class GameLogicManager { public static GameLogicManager _inst = new(); public RoomLogic room { get; } = new(); public FightLogic fight { get; } = new(); }
sealed class RoomLogic { public RoomInfo curRoomInfo { get; } = new(); }
sealed class RoomInfo { public Info info = new(); }
sealed class Info { public int MapType { get; set; } = 4; }
sealed class FightLogic { public bool fightStatus; public BattleFightData battleFightData; }
sealed class BattleFightData { public bool isEnd; public BattleRole defenderInfo; }
sealed class BattleRole { public int IncHp { get; set; } public long PlayerId { get; set; } = 9; public long ChainAttacker { get; set; } }
sealed class Reactive { public int Value { get; set; } }
sealed class PropertyData { public Reactive property = new(); }
sealed class BattleProperty { public Reactive HP = new(); public PropertyData EnergyNum = new(); }
sealed class BuffContainer { internal HashSet<int> Held = new(); public bool Contain(int id) => Held.Contains(id); public bool Contain(List<int> ids) => throw new Exception("the list overload"); }
sealed class BattlePlayerData { public BattleProperty Property { get; } = new(); public BuffContainer buffContainer { get; set; } = new(); }
sealed class Transition { public bool playing { get; internal set; } }
sealed class GObject { public bool visible { get; set; } public float alpha => 1; }
class UIFight_Com_Defenser { internal GObject Header = new(); public GObject GetChild(string name) => name == "n24" ? Header : throw new Exception("another child"); public Transition DamgeFloat = new(), HugeDamage = new(); }
sealed class UIFight_PlayerInfo { public bool isDisposed => false; public UIFight_Com_Defenser com_Defend = new(); }
sealed class BattleActor { public UIFight_PlayerInfo _UI = new(); }
sealed class PKCameraManager { public object PKMainCamera = new(); }
sealed class BattleSceneController { public static BattleSceneController inst = new(); public BattleShowDirector directorManager = new(); }
sealed class BattleShowDirector {
    public PKShowProcess _pkShowProcess; public long defendeId = 9; public BattlePlayerData _defenderData = new(); public PKCameraManager PKCamera = new();
    public BattleActor victim { get; } = new(); public BattleFightData fightData => GameLogicManager._inst.fight.battleFightData;
    internal int VictimHp() => _defenderData.Property.HP.Value + fightData.defenderInfo.IncHp;
    internal bool VictimDead() => VictimHp() <= 0;
}

// The mod's side.
static class Time { internal static float time, unscaledTime; }
sealed class Entry { internal bool Value = true; }
sealed class Log { internal readonly List<string> Lines = new(); internal void Write(string text) => Lines.Add(text); }
static class Plugin { internal const string Version = "2026.1.0-dev.1"; internal static Entry AirbagShow = new(), AirbagStand = new(); internal static Log Diagnostics = new(); }
static class DevMenu { internal static bool Pick; internal static bool Pressed(string id) { var pick = Pick && id == "airbagShow"; Pick = false; return pick; } internal static void Toggled(string id, bool on) { } }
static class VisibleCombatAdvisor { internal static bool IsPve(int map) => map != 1; }
static class Compatibility {
    internal static readonly Dictionary<string, Exception> Failures = new(); internal static bool Allowed(string feature) => !Failures.ContainsKey(feature);
    internal static void Block(string feature, Exception error, params Action[] cleanup) { Failures.TryAdd(feature, error); foreach (var clean in cleanup) clean(); }
}
static class GameUi { internal static bool Visible(RuntimeObject obj) => obj != null && obj.Get<bool>("visible"); }
static class BattleStatusLayout { internal static bool CounterReady(bool visible, float now, ref float since) { if (!visible) { since = -1; return false; } if (since < 0) since = now; return now - since >= .75f; } }
sealed class AirbagProp {
    internal static Exception Fail; internal static readonly List<AirbagProp> All = new();
    internal float Alpha; internal bool Gone;
    internal AirbagProp(RuntimeObject panel) { if (Fail != null) throw Fail; All.Add(this); }
    internal bool Loaded => true;
    internal bool Show(AirbagPlan.Pose pose, float fade) { if (Gone) throw new Exception("moved after it was gone"); Alpha = pose.Alpha * fade; return true; }
    internal static (float X, float Y) Middle(AirbagPlan.Pose pose) => (-16, 432 - pose.Up);
    internal void Dispose() => Gone = true;
}
static class AirbagArt {
    internal static bool Ready; internal static int Frames; internal static float Last; internal static (float X, float Y)? Stood;
    internal static void Prepare(RuntimeObject camera, RuntimeObject victim, RuntimeObject panel) { Ready = true; Frames = 0; }
    internal static void Open((float X, float Y)? stood) => Stood = stood;
    internal static bool Draw(float t) { if (!Ready) throw new Exception("drawn without its copies"); Frames++; Last = Time.time; return true; }
    internal static void Clear() => Ready = false;
}
sealed class RuntimeObject {
    const BindingFlags Any = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
    static readonly List<Type> Known = new() { null };
    static readonly ConditionalWeakTable<object, object> Ids = new(); static long _id = 1000;
    readonly object Target; RuntimeObject(object target) { Target = target; }
    internal static RuntimeObject Wrap(object target) => target == null ? null : new(target);
    internal IntPtr Pointer => (IntPtr)(long)Ids.GetValue(Target, _ => ++_id);
    internal static IntPtr FindClass(string ns, string name) { var type = typeof(Check).Assembly.GetType("BapAirbag." + name, true); if (!Known.Contains(type)) Known.Add(type); return (IntPtr)Known.IndexOf(type); }
    static FieldInfo FieldOf(Type type, string name) => type.GetField(name, Any) ?? throw new MissingFieldException(type.Name + "." + name);
    static PropertyInfo PropertyOf(Type type, string name) => type.GetProperty(name, Any) ?? throw new MissingMethodException(type.Name + "." + name);
    internal static RuntimeObject StaticField(IntPtr type, string name) => Wrap(FieldOf(Known[(int)type], name).GetValue(null));
    internal T Field<T>(string name) => Field(name)!.Value<T>();
    internal RuntimeObject Field(string name) => Wrap(FieldOf(Target.GetType(), name).GetValue(Target));
    internal RuntimeObject Get(string name) => Wrap(PropertyOf(Target.GetType(), name).GetValue(Target));
    internal T Get<T>(string name) => (T)PropertyOf(Target.GetType(), name).GetValue(Target);
    internal RuntimeObject Call(string name, params object[] args) => Wrap(Target.GetType().GetMethod(name, Any, args.Select(value => value.GetType()).ToArray()).Invoke(Target, args));
    internal void Set<T>(string name, T value) => PropertyOf(Target.GetType(), name).SetValue(Target, value);
    internal RuntimeObject CallOverload(string name, string[] types, params object[] args) => Wrap(Target.GetType().GetMethods(Any).Single(method => method.Name == name && method.GetParameters().Select(parameter => parameter.ParameterType.FullName).SequenceEqual(types)).Invoke(Target, args));
    internal T Value<T>() => (T)(Target is Enum ? Convert.ChangeType(Target, typeof(T)) : Target);
}

public static class Check {
    static BattleShowDirector Director => BattleSceneController.inst.directorManager;
    static FightLogic Fight => GameLogicManager._inst.fight;
    static BattlePlayerData Player => Director._defenderData;
    static bool _dead; static int _number; static float _speed = 1; // Of a speed mod: game seconds in a real one.
    static void Require(bool value, string name) { if (!value) throw new Exception("Air Bag fixture: " + name + "\n" + string.Join("\n", Plugin.Diagnostics.Lines.TakeLast(6))); Console.WriteLine("PASS: Air Bag fixture: " + name); }
    static void Run(float seconds) { for (var end = Time.time + seconds; Time.time < end;) { AirbagStand.Tick(); AirbagShow.Tick(); Time.time += .02f; Time.unscaledTime += .02f / _speed; } }
    static void Holder(int hp, int energy, bool chip = true) { Player.Property.HP.Value = hp; Player.Property.EnergyNum.property.Value = energy; Player.buffContainer.Held.Clear(); if (chip) Player.buffContainer.Held.Add(5008601); }
    static void Headers(bool shown) { Director.victim._UI.com_Defend.Header.visible = shown; }
    static bool Stands() => AirbagProp.All.Any(prop => !prop.Gone && prop.Alpha > 0);
    // ActiveBattlePlatform, and the time both sides choose their cards.
    static void Choose() { Fight.fightStatus = true; Headers(true); Run(2); }
    // BattleS2C with IsEnd, then Dice_Show.
    static BattleRole Decided(int change, long chain = 0) {
        Fight.fightStatus = true; Run(.1f);
        Fight.battleFightData = new() { isEnd = true, defenderInfo = new() { IncHp = change, ChainAttacker = chain } };
        Director._pkShowProcess = PKShowProcess.ShowDice; Headers(false); return Fight.battleFightData.defenderInfo;
    }
    // PK_SHow: the attack, the hit, then the show of the KO or of the hit survived.
    static void Show() {
        Director._pkShowProcess = PKShowProcess.AttackerHit; Run(.5f);
        _number = Fight.battleFightData.defenderInfo.IncHp; var number = Director.victim._UI.com_Defend.DamgeFloat; number.playing = true; Run(.8f);
        _dead = Director.VictimDead(); Director._pkShowProcess = _dead ? PKShowProcess.DefenderDead : PKShowProcess.BattleDraw; number.playing = false; Run(1.5f);
    }
    // CloseBattlePlatform, then the messages that waited: the HP the server left and the energy it took.
    static void Close(int hp, int energy) { Fight.fightStatus = false; Run(.3f); Player.Property.HP.Value = hp; Player.Property.EnergyNum.property.Value = energy; Run(.5f); }
    static BattleRole Play(int change, long chain = 0) { var role = Decided(change, chain); Run(1); Show(); return role; }
    static void Fails() { if (Compatibility.Failures.Count > 0) throw new Exception("breaker: " + Compatibility.Failures.First()); }

    public static void Run() {
        Director._pkShowProcess = PKShowProcess.BattleDraw; Run(.2f); Fails();
        Holder(10, 6); var role = Decided(-22); Run(.1f);
        Require(role.IncHp == 0 && AirbagShow.Raw(RuntimeObject.Wrap(role)) == -22 && AirbagArt.Ready && AirbagArt.Frames == 0, "a save is set while the dice roll, and nothing shows yet");
        Run(1); Director._pkShowProcess = PKShowProcess.AttackerHit; Run(.5f); Require(AirbagArt.Frames == 0, "nor before the hit");
        var hit = Time.time; Show(); Fails();
        Require(!_dead && _number == 0 && AirbagArt.Frames > 60 && AirbagArt.Last - hit < 2.4f && !AirbagArt.Ready, "the game plays its survived show with 0, and the glow runs from the hit to its end");
        Close(10, 0); Fails(); Require(Plugin.Diagnostics.Lines.Last().Contains("result=Saved"), "the server's answer is checked");

        foreach (var (hp, energy, change, chip, name) in new[] { (10, 15, -10, true, "damage equal to the HP"), (12, 2, -20, true, "too little energy"), (10, 15, -22, false, "no chip") }) {
            Holder(hp, energy, chip); role = Play(change); Require(role.IncHp == change && _dead && !AirbagArt.Ready && AirbagShow.Raw(RuntimeObject.Wrap(role)) == null, name + " keeps the KO show"); Close(0, energy); Fails();
        }
        Holder(10, 9); role = Play(-3); Require(role.IncHp == -3 && !_dead && !AirbagArt.Ready, "a hit survived anyway is the game's"); Close(7, 10);
        Holder(10, 9); role = Play(-22, chain: 5); Require(role.IncHp == -22 && _dead, "a hit with a chain attack behind it is left alone"); Close(10, 3);
        GameLogicManager._inst.room.curRoomInfo.info.MapType = 1; Holder(10, 9); role = Play(-22); Require(role.IncHp == -22, "PvP is left alone"); Close(10, 3); GameLogicManager._inst.room.curRoomInfo.info.MapType = 4;
        Holder(10, 9); Decided(-22); Director.defendeId = 8; Run(.5f); Require(Fight.battleFightData.defenderInfo.IncHp == -22, "a fight the stage does not show is left alone"); Director.defendeId = 9; Close(10, 3);

        // The message came while the last fight's step stood, and the tick first ran again at the hit.
        Holder(10, 9); role = Decided(-22); Director._pkShowProcess = PKShowProcess.BattleDraw; Run(.1f); Require(role.IncHp == -22, "nothing is set before the dice");
        Show(); Require(role.IncHp == -22 && _dead, "nor once the hit may have read it"); Close(10, 3);

        // A counterattack: the stage stays, the next message brings another defender.
        Holder(10, 6); Play(-22); var second = Play(-10); Fails();
        Require(second.IncHp == -10 && _dead && AirbagShow.Raw(RuntimeObject.Wrap(second)) == null, "the counterattack's hit is its own"); Require(Plugin.Diagnostics.Lines.Any(line => line.Contains("result=Dropped")), "a check given up for it is logged"); Close(0, 6); Fails();
        Require(Compatibility.Failures.Count == 0, "and its KO is not taken for the save's");

        // Scaled time, the setting and the scene.
        Plugin.AirbagShow.Value = false; Holder(10, 9); role = Play(-22); Require(role.IncHp == -22 && _dead, "OFF leaves the KO show"); Close(10, 3); Plugin.AirbagShow.Value = true;
        Holder(10, 9); role = Decided(-22); Run(1); Director._pkShowProcess = PKShowProcess.AttackerHit; Run(.2f); Director.victim._UI.com_Defend.HugeDamage.playing = true; Run(.2f); Require(AirbagArt.Frames > 0, "the big damage number starts it too");
        Director.victim._UI.com_Defend.HugeDamage.playing = false; Plugin.AirbagShow.Value = false; Run(.1f); Require(!AirbagArt.Ready && role.IncHp == 0 && !Director.VictimDead(), "OFF in the middle takes the drawing, and the hit already shown stays survived"); Close(10, 3); Plugin.AirbagShow.Value = true;
        Holder(10, 9); Decided(-22); Run(.5f); Fight.fightStatus = false; Run(.1f); Require(!AirbagArt.Ready, "a stage that closes takes the drawing"); Close(10, 3);
        Holder(10, 9); Decided(-22); Run(.5f); AirbagShow.Clear(); Require(!AirbagArt.Ready, "so does the cleanup"); Close(10, 3);

        // The development menu's item.
        Plugin.AirbagShow.Value = false; DevMenu.Pick = true; Holder(10, 0, chip: false); role = Play(0); Require(role.IncHp == 0 && !AirbagArt.Ready && AirbagArt.Frames < 999, "a dodged hit does not use the preview up"); Close(10, 0);
        var held = Player.buffContainer; Player.buffContainer = null; // A fighter that never had a buff.
        role = Play(-4); Require(role.IncHp == 0 && AirbagArt.Frames > 60, "the preview shows on the next hit, setting and chip or not"); Player.buffContainer = held; Close(6, 0); Fails();
        role = Play(-4); Require(role.IncHp == 0, "and on every one after it"); Close(2, 0);
        DevMenu.Pick = true; Run(.1f); role = Play(-1); Require(role.IncHp == -1, "until it is picked again"); Close(1, 0); Plugin.AirbagShow.Value = true;

        Standing();

        Holder(10, 9); Play(-22); Close(0, 9);
        Require(!Compatibility.Allowed("AirbagShow") && !AirbagArt.Ready, "a KO shown as a save turns the feature off"); role = Decided(-22); Holder(10, 9); Run(1); Require(role.IncHp == -22, "for the session");
    }

    // Air Bag Indicator, beside the effect as in the game.
    static void Standing() {
        AirbagProp.All.Clear(); Close(10, 0);
        _speed = 5; Holder(10, 6); Choose(); Require(Stands(), "at five times the speed it stands as early in the fight"); Close(10, 0); _speed = 1; AirbagProp.All.Clear();
        Holder(10, 6); Choose(); Require(Stands(), "an airbag stands before the holder");
        var role = Decided(-22); Run(1); Require(Stands(), "it stays while the dice roll");
        Show(); Require(role.IncHp == 0 && !Stands() && AirbagArt.Stood is (-16, > 380 and <= 432), "the hit opens that very airbag"); Fails();

        // The counterattack that follows, on the same stage, has the other fighter defend, here without the chip.
        var first = Director._defenderData; Director._defenderData = new(); Player.Property.HP.Value = 20; Choose(); Require(!Stands(), "the new defender's chip is what counts"); Play(-3);
        Close(17, 0); Holder(10, 9); Choose(); Require(Stands(), "theirs holds one up"); Close(10, 9); Director._defenderData = first; Fails();

        // Damage for exactly the HP left, and the next fight, which starts on this one's step and message.
        Holder(10, 9); Choose(); Play(-10); Require(_dead && !Stands(), "the KO show takes it away");
        Fight.fightStatus = false; Headers(false); Run(.3f); Holder(10, 9); Choose(); Require(Director._pkShowProcess == PKShowProcess.DefenderDead && Stands(), "the last fight's KO does not");
        Player.Property.EnergyNum.property.Value = 5; Run(.5f); Require(!Stands(), "energy spent before the hit does"); Close(10, 5);
        Holder(10, 9); Choose(); Play(-3); Require(Stands(), "a hit survived without it leaves it standing"); Close(7, 9);

        // Without the effect the game's own show runs.
        Plugin.AirbagShow.Value = false; Holder(10, 6); Choose(); Decided(-22); Run(1); Require(Stands(), "without the effect it stays until the hit"); Show(); Require(_dead && !Stands(), "and goes with the game's KO show");
        first = Director._defenderData; Director._defenderData = new(); Holder(10, 9); Choose(); Require(Director._pkShowProcess == PKShowProcess.DefenderDead && Stands(), "which leaves the next defender on the same stage alone"); Close(10, 9); Director._defenderData = first; Close(10, 0); Plugin.AirbagShow.Value = true; Fails();
        Holder(10, 6); Choose(); role = Play(-22, chain: 5); Require(role.IncHp == -22 && _dead && !Stands(), "so it does with a chain attack behind the hit"); Close(10, 0); Fails();
        Plugin.AirbagStand.Value = false; Holder(10, 9); Choose(); Require(!Stands(), "OFF shows none"); AirbagArt.Stood = (1, 1); Play(-22); Require(AirbagArt.Frames > 60 && AirbagArt.Stood == null, "and the effect opens its own"); Close(10, 3);
        DevMenu.Pick = true; Holder(10, 0, chip: false); Choose(); Require(Stands(), "the development menu's item shows it, setting and chip or not");
        DevMenu.Pick = true; Run(.5f); Require(!Stands(), "until it is picked again"); Close(10, 0); Plugin.AirbagStand.Value = true;
        GameLogicManager._inst.room.curRoomInfo.info.MapType = 1; Holder(10, 9); Choose(); Require(!Stands(), "none in PvP"); Close(10, 9); GameLogicManager._inst.room.curRoomInfo.info.MapType = 4;
        Holder(10, 9); Choose(); AirbagStand.Clear(); Require(!Stands(), "the cleanup takes it"); Close(10, 9); Fails();

        // Its own breaker leaves the effect alone.
        AirbagProp.Fail = new Exception("no panel"); Holder(10, 9); Choose(); role = Play(-22); Require(!Compatibility.Allowed("AirbagStand") && Compatibility.Allowed("AirbagShow") && role.IncHp == 0 && AirbagArt.Frames > 60, "a failure of the indicator is not the effect's"); Close(10, 3); AirbagProp.Fail = null;
    }
}
}
