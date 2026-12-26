namespace BetterAstralParty.Development;

internal static partial class TestCommands
{
    private const string GeneralPingFocus0 = """""""
namespace UnityEngine {
    public enum KeyCode { LeftAlt, RightAlt, Tab }
    public static class Application { public static bool isFocused = true; }
    public static class Input {
        public static bool Alt, Right, Tab;
        public static bool GetKey(KeyCode k) => k == KeyCode.Tab ? Tab : k == KeyCode.LeftAlt ? Alt : Right;
    }
}
static class Compatibility {
    public static bool Allowed(string s) => true;
    public static void Block(string s, Exception ex) { throw ex; }
}
static class Plugin { internal static class PingFocus { internal static bool Value=true; } }
class RuntimeObject {
    public static bool Active, Present = true;
    public static bool Target, Hover;
    public static int Exits, Sent, Timer;
    public static IntPtr FindClass(string ns, string n) => Present ? new IntPtr(1) : IntPtr.Zero;
    public static RuntimeObject StaticField(IntPtr c, string n) => new RuntimeObject();
    public RuntimeObject Field(string n) => this;
    public T Get<T>(string n) => (T)(object)Active;
    public RuntimeObject Get(string n) => this;
    public void SetField(string name, RuntimeObject? value) {
        if (name != "_currentTarget" || value != null) throw new Exception("Unexpected field mutation");
        Target = false;
    }
    public void Call(string n) {
        if (n == "ExitCurrentHover") { Hover = false; Timer = 0; return; }
        if (n != "ExitMark") throw new Exception(n);
        if (Target) Sent++; // Native MarkExit -> SelectedCurrentTarget -> OnMarkSelected.
        Target = false; Active = false; Exits++;
    }
}
public static class PingFocusCheck {
    static void Check(bool pass) { if(!pass) throw new Exception("Ping focus regression"); }
    static void Reset() {
        Plugin.PingFocus.Value=true; PingFocusGuard.Reset();
        RuntimeObject.Active=RuntimeObject.Target=RuntimeObject.Hover=false; RuntimeObject.Present=true;
        RuntimeObject.Exits=RuntimeObject.Sent=RuntimeObject.Timer=0;
        Input.Alt=Input.Right=Input.Tab=false; Application.isFocused=true;
    }
    public static void Run() {
        Reset();
        RuntimeObject.Target = true; new RuntimeObject().Call("ExitMark");
        Check(RuntimeObject.Sent == 1); // Prove the old close-only path sends a ping.
        RuntimeObject.Sent = 0;
        foreach (var target in new[] { "card", "relic", "skill", "task", "player", "land" }) {
            RuntimeObject.Active = RuntimeObject.Target = RuntimeObject.Hover = true;
            RuntimeObject.Timer = 1;
            Input.Alt = Input.Tab = true; PingFocusGuard.Tick();
            Check(!RuntimeObject.Active && !RuntimeObject.Target && !RuntimeObject.Hover && RuntimeObject.Timer == 0 && RuntimeObject.Sent == 0);
            Input.Alt = Input.Tab = false; PingFocusGuard.Tick();
        }
        RuntimeObject.Target = true; new RuntimeObject().Call("ExitMark");
        Check(RuntimeObject.Sent == 1); // Ordinary native confirmation is unchanged.
        RuntimeObject.Sent = 0;
        RuntimeObject.Active = true; Input.Alt = true; PingFocusGuard.Tick();
        Check(RuntimeObject.Active); // Standalone Alt remains native.
        Input.Tab = true; PingFocusGuard.Tick(); Check(!RuntimeObject.Active);
        Input.Tab = false; RuntimeObject.Active = true; PingFocusGuard.Tick(); Check(!RuntimeObject.Active);
        Input.Alt = false; PingFocusGuard.Tick();
        RuntimeObject.Active = true; PingFocusGuard.Tick(); Check(RuntimeObject.Active); // G/mouse unaffected.
        Application.isFocused = false; RuntimeObject.Target = true; PingFocusGuard.Tick();
        Check(RuntimeObject.Sent == 0 && !RuntimeObject.Target);
        Application.isFocused = true; RuntimeObject.Active = true;
        PingFocusGuard.Tick(); Check(!RuntimeObject.Active);
        RuntimeObject.Active = true; PingFocusGuard.Tick(); Check(RuntimeObject.Active);
        Input.Right = true; Input.Tab = true; PingFocusGuard.Tick(); Check(!RuntimeObject.Active);
        Input.Right = Input.Tab = false; PingFocusGuard.Tick();
        Application.isFocused = false; RuntimeObject.Active = true; PingFocusGuard.Tick(); Check(!RuntimeObject.Active);
        RuntimeObject.Present = false; PingFocusGuard.Tick(); // Loading/closed scene.
        Application.isFocused = true; PingFocusGuard.Tick();
        RuntimeObject.Present = true; RuntimeObject.Active = true; PingFocusGuard.Tick(); Check(RuntimeObject.Active);
        Reset(); Plugin.PingFocus.Value=false; Input.Alt=Input.Tab=true;
        RuntimeObject.Active=RuntimeObject.Target=RuntimeObject.Hover=true; RuntimeObject.Timer=1;
        PingFocusGuard.Tick();
        Check(RuntimeObject.Active && RuntimeObject.Target && RuntimeObject.Hover && RuntimeObject.Timer==1 && RuntimeObject.Exits==0 && RuntimeObject.Sent==0);
        Plugin.PingFocus.Value=true; PingFocusGuard.Tick();
        Check(!RuntimeObject.Active && !RuntimeObject.Target && !RuntimeObject.Hover && RuntimeObject.Timer==0 && RuntimeObject.Exits==1 && RuntimeObject.Sent==0);
        Plugin.PingFocus.Value=false; Input.Alt=Input.Tab=false; PingFocusGuard.Tick();
        RuntimeObject.Active=RuntimeObject.Target=RuntimeObject.Hover=true; RuntimeObject.Timer=1;
        Plugin.PingFocus.Value=true; PingFocusGuard.Tick();
        Check(RuntimeObject.Active && RuntimeObject.Target && RuntimeObject.Hover && RuntimeObject.Timer==1 && RuntimeObject.Exits==1 && RuntimeObject.Sent==0);
        Input.Alt=Input.Tab=true; PingFocusGuard.Tick();
        Check(!RuntimeObject.Active && !RuntimeObject.Target && RuntimeObject.Sent==0 && RuntimeObject.Exits==2);
        Reset();
    }
}
""""""";

    private const string GeneralShushuShield0 = """""""
#nullable enable
using System;
using System.Collections.Generic;
namespace ShieldUiTest {
using UnityEngine;
namespace UnityEngine {
    public class Object {
        public IntPtr Pointer = RuntimeObject.NewPointer();
        public bool Destroyed;
        public static void Destroy(Object obj) { obj.Destroyed=true; if(obj is GameObject go)go.SetActive(false); }
    }
    public class Transform : Object {
        // Children by (parent pointer, path), so a Find on a fresh wrapper of the same pointer sees them.
        public static Dictionary<(IntPtr,string),GameObject> Children=new();
        public Transform(){ }
        public Transform(IntPtr p){Pointer=p;}
        public GameObject? owner; public GameObject gameObject=>owner!;
        public void SetParent(Transform p,bool world){var d=RuntimeObject.DataAt(Pointer);d["parent"]=new RuntimeObject(p.Pointer);d["worldStays"]=world;}
        public bool IsChildOf(Transform t)=>false;
        public Transform? Find(string path)=>Children.TryGetValue((Pointer,path),out var go)?go.transform:null;
    }
    public class GameObject : Object {
        public Transform transform = new();
        public bool activeSelf=true;
        public GameObject(string name){transform.owner=this;RuntimeObject.DataAt(Pointer)["transform"]=new RuntimeObject(transform.Pointer);}
        public void SetActive(bool state){activeSelf=state;}
    }
    public struct Vector3 { public float x; public static Vector3 zero => new(); }
    public struct Quaternion { public static Quaternion identity => new(); }
    public struct Vector2 { public float x, y; public Vector2(float x,float y){this.x=x;this.y=y;} public static Vector2 zero => new(); }
    public struct Color { public float r,g,b,a; public Color(float r,float g,float b,float a){this.r=r;this.g=g;this.b=b;this.a=a;} public static Color black => new(0,0,0,1); }
    public static class Input { public static bool Down, Up; public static bool GetMouseButtonDown(int b)=>Down; public static bool GetMouseButtonUp(int b)=>Up; }
    public static class Time { public static float unscaledTime; public static float time => unscaledTime; }
    public static class Application { public static bool isFocused=true; }
}
sealed class RuntimeObject {
    static int next;
    static Dictionary<IntPtr,Dictionary<string,object>> all=new();
    public IntPtr Pointer;
    public Dictionary<string,object> Data => DataAt(Pointer);
    public int Writes, Releases, Reads, ParticleStarts;
    public RuntimeObject(){Pointer=NewPointer();}
    public RuntimeObject(IntPtr p){Pointer=p;}
    public static IntPtr NewPointer() => (IntPtr)(++next);
    public static Dictionary<string,object> DataAt(IntPtr p){if(!all.ContainsKey(p))all[p]=new();return all[p];}
    public RuntimeObject? Get(string key)=>Data.GetValueOrDefault(key) as RuntimeObject;
    public T Field<T>(string name) where T : unmanaged => Field(name)!.Value<T>();
    public RuntimeObject? Field(string key)=>Get(key);
    public T Get<T>(string key) where T:unmanaged {
        if(key=="numChildren")return (T)(object)1;
        // Sizes and the disposal flag of the unlock's own parts, which the fixture does not lay out.
        if(!Data.ContainsKey(key)&&key is "width" or "height" or "textWidth" or "isDisposed")return default;
        if(key=="Count")return (T)(object)((List<RuntimeObject>)Data["items"]).Count;
        return (T)Data[key];
    }
    public T Value<T>()where T:unmanaged=>(T)Data["value"];
    public string String()=>(string)Data["value"];
    public void Set(string key,object value){Data[key]=value; Writes++;}
    public static RuntimeObject New(IntPtr type)=>new();
    // The stage's child order for the unlock's window test: a child's "order", 0 when it has none.
    public int IndexOfChild(RuntimeObject child)=>child.Data.TryGetValue("order",out var order)?(int)order:0;
    public string TypeName=>"Stub";
    public static IntPtr FindClass(string ns,string name)=>(IntPtr)(name=="UIHelper"?1:name=="GameLogicManager"?3:name=="BattleSceneController"?4:2);
    public static RuntimeObject? StaticField(IntPtr type,string name)=>type==(IntPtr)3?Probe.Logic:Probe.Scene;
    public static RuntimeObject? StaticCall(IntPtr type,string method,params object?[] args){if(method=="GetBuffConfigure"){Probe.ConfigReads++;return Probe.Config;}return method=="get_draggingObject"?Probe.Dragging:Probe.Manager;}
    public RuntimeObject? Call(string method,params object?[] args){
        Reads++;
        switch(method){
        case "StopDrag":Probe.Dragging=null;return null;
        case "GetShowBuffs":
            if(args.Length!=2||!Equals(args[1],false))throw new Exception("Must use public filter");
            return Get("shown");
        case "get_Item":
            if(Data.ContainsKey("items"))return ((List<RuntimeObject>)Data["items"])[(int)args[0]!];
            return new(){Data={{"value",((Dictionary<int,int>)Data["map"])[(int)args[0]!]}}};
        case "ContainsKey":return new(){Data={{"value",((Dictionary<int,int>)Data["map"]).ContainsKey((int)args[0]!)}}};
        case "GetPlayerDataByHeroId": if(!Equals(args[0],107))throw new Exception("Wrong caster");return Get("caster");
        case "PlayById":
            Probe.PlayAttempts++;
            if(Probe.FailPlay)throw new InvalidCastException("Quaternion probe");
            if(!Equals(args[5],.25f))throw new Exception("Wrong combat scale");
            Probe.LastEffectId=(int)args[0]!;
            var effect=new RuntimeObject{Data={{"IsActive",true},{"transform",new RuntimeObject{Data={{"parent",args[3]!}}}}}};
            if(!Probe.NoMouse){var mouse=new GameObject("ShuShu");Transform.Children[(effect.Get("transform")!.Pointer,"Rot/ShuShu")]=mouse;Probe.Mice[effect.Pointer]=mouse;}
            var awaiter=new RuntimeObject{Data={{"IsCompleted",false},{"result",effect}}};
            Probe.Loads.Add(awaiter);return awaiter;
        case "GetAwaiter":return this;
        case "GetResult":if(Data.ContainsKey("failResult"))throw new InvalidOperationException("Load probe");return Get("result");
        case "ReleaseEffect":Releases++;if(Probe.Mice.TryGetValue(Pointer,out var pooled)&&!pooled.activeSelf)Probe.HiddenReleases++;
            if(Data.ContainsKey("failRelease"))throw new InvalidOperationException("Release probe");Set("IsActive",false);return null;
        case "PlayAllParticles":ParticleStarts++;return null;
        case "GetChild":return Get("header");
        case "GetChildIndex":return new(){Data={{"value",0}}};
        case "GetTransition":return this;
        case "TransformPoint":return new(){Data={{"value",args[0]!}}};
        default:return null;
        }
    }
}
static class Probe {
    public static RuntimeObject Config=new(){Data={{"EffectID",901},{"IsShowEffectDuringPK",false},
        {"SkinReplaceEffectID",new RuntimeObject{Data={{"map",new Dictionary<int,int>{{710,902}}}}}},
        {"Icon",new RuntimeObject{Data={{"value","shield_icon"}}}}}};
    public static RuntimeObject Manager=new();
    public static List<RuntimeObject> Loads=new();
    public static Dictionary<IntPtr,GameObject> Mice=new();
    public static int LastEffectId, PlayAttempts, ConfigReads, HiddenReleases;
    public static bool FailPlay, NoMouse;
    // What the pointer is over, for NativeUi.Contains.
    public static RuntimeObject? Under;
    public static RuntimeObject? Logic, Scene, Dragging;
}
static class Plugin {
    public static DiagnosticsProbe Diagnostics=new(); public sealed class DiagnosticsProbe{public List<string> States=new(); public void State(string key,string value)=>States.Add(key+"="+value);}
    public static FloatSetting UiScale=new(); public sealed class FloatSetting{public float Value=1;}
    public static BoolSetting ShushuShield=new(), ShushuDefendLock=new(), BattleStatus=new(), ShushuMaster=new();public sealed class BoolSetting{public bool Value=true;}
}
static class ModUi { public static bool IsOpen=>false; }
static class VisibleCombatAdvisor { public static bool IsPve(int map)=>map==9; }
static class Compatibility {
    public static HashSet<string> Blocked=new();
    public static bool Allowed(string key)=>!Blocked.Contains(key)&&!Blocked.Contains("CoreUi");
    public static void Block(string key,Exception ex,params Action[] clear){
        if(!Blocked.Add(key))return;
        foreach(var c in clear){try{c();}catch{}}
    }
}
static class BattleStatusUi {
    public static int Clears;
    public static void Clear(){Clears++;}
__COUNTER__
    public static void CheckPlayers(){
        foreach(var attacker in new[]{false,true})
        foreach(var type in new[]{1,2}){
            var mark=new CounterMark(attacker);
            var value=new RuntimeObject{Data={{"Value",true}}};
            var player=new RuntimeObject{Data={{"characterType",type},{"Property",new RuntimeObject{Data={{"Counter",value}}}}}};
            var actor=new RuntimeObject{Data={{"isDisposed",false},{attacker?"attackerData":"defenderData",player},
                {attacker?"com_Attack":"com_Defend",new RuntimeObject{Data={{"header",new RuntimeObject()}}}}}};
            mark.Refresh(actor);
            if(!mark._available||mark._icon==null)throw new Exception("Player/monster counter omitted, attacker="+attacker);
            mark.Refresh(actor,true);if(mark._available)throw new Exception("A counterattack is not answered with another one");
            value.Set("Value",false);mark.Refresh(actor);
            if(mark._available)throw new Exception("Removed counter still available");
            // The other role's data and panel never light this side.
            var other=new RuntimeObject{Data={{"isDisposed",false},{attacker?"defenderData":"attackerData",player},
                {attacker?"com_Defend":"com_Attack",new RuntimeObject{Data={{"header",new RuntimeObject()}}}}}};
            value.Set("Value",true);mark.Refresh(other);
            if(mark._available||mark._icon!=null)throw new Exception("Counter read from the other fight role, attacker="+attacker);
            mark.Refresh(null);if(mark._available||mark._icon!=null)throw new Exception("Counter cleanup");
            // A hero's counter stacks (property 10008) count without CanCounter; zero stacks do not.
            var stacks=new RuntimeObject{Data={{"Value",2}}};
            var stacked=new RuntimeObject{Data={{"characterType",type},{"Property",new RuntimeObject{Data={{"Counter",new RuntimeObject{Data={{"Value",false}}}},
                {"CounterCount",new RuntimeObject{Data={{"property",stacks}}}}}}}}};
            var stackedActor=new RuntimeObject{Data={{"isDisposed",false},{attacker?"attackerData":"defenderData",stacked},
                {attacker?"com_Attack":"com_Defend",new RuntimeObject{Data={{"header",new RuntimeObject()}}}}}};
            mark.Refresh(stackedActor);
            if(!mark._available||mark._icon==null)throw new Exception("Counter stacks omitted, attacker="+attacker);
            stacks.Set("Value",0);mark.Refresh(stackedActor);
            if(mark._available)throw new Exception("Zero counter stacks still available, attacker="+attacker);
            mark.Refresh(null);
        }
    }
}
static class NativeUi {
    public static RuntimeObject? CounterIndicator(RuntimeObject parent){
        return new(){Data={{"isDisposed",false},{"visible",false}}};
    }
    public static void Play(RuntimeObject obj,string name){if(name!="MaxPoint")throw new Exception("Wrong transition");}
    public static void PlayCounter(RuntimeObject obj)=>Play(obj,"MaxPoint");
    public static RuntimeObject Component(RuntimeObject parent,float w,float h)=>new(){Data={{"isDisposed",false}}};
    public static Vector2 Pointer()=>default;
    public static bool Contains(RuntimeObject? item,Vector2 point)=>item!=null&&item.Pointer==Probe.Under?.Pointer;
}
static class NoteUi {
    public const float CentreLift=.07f;
    public static readonly Color Cream=new(1,1,1,1), Ink=new(0,0,0,1), Shadow=new(0,0,0,.3f);
    public static RuntimeObject Text(RuntimeObject parent,string text,float x,float y,float w,float h,int size,Color color,int align=0)=>new(){Data={{"text",text}}};
}
static class SmoothShape {
    public static RuntimeObject Create(RuntimeObject parent,float x,float y,float w,float h,Color fill,float a,float b,float c,float d,float line=0f,Color? lineColor=null)=>new();
}
static class BattleStatusLayout {
    public static bool CounterReady(bool visible,float now,ref float since){if(!visible){since=-1;return false;}if(since<0)since=now;return now-since>=.75f;}
    public static (float X,float Y) CounterAnchor(float x,float y,float width,float size,bool attacker)=>(x,y);
}
static class GameUi {
    public static RuntimeObject? Root=new(), Window;
    public static bool Visible(RuntimeObject? obj)=>obj!=null && !Equals(obj.Data.GetValueOrDefault("isDisposed"),true) && !Equals(obj.Data.GetValueOrDefault("visible"),false);
    public static RuntimeObject? Find(RuntimeObject root,string name,int depth=0,int maxDepth=4)=>Window;
    public static void Dispose(RuntimeObject? obj){obj?.Set("isDisposed",true);}
    public static List<RuntimeObject> Path=new();
    public static IReadOnlyList<RuntimeObject> PointerPath(bool refresh=false,bool hitTest=false)=>Path;
    public static bool FightOn(RuntimeObject? logic)=>logic?.Get("fight")?.Field("fightStatus")?.Value<bool>()==true;
}
__SOURCE__
public static class Check {
    static void Assert(bool ok,string what){if(!ok)throw new Exception(what);}
    static RuntimeObject Button(float alpha=1,bool touch=true)=>new(){Data={{"alpha",alpha},{"touchable",touch},{"visible",true},{"isDisposed",false}}};
    static RuntimeObject Buff(int id,long sn,int delay=0)=>new(){Data={{"BuffId",id},{"UniqueId",sn},{"DelayRound",delay}}};
    static RuntimeObject Card(int effect=2,bool touch=true) {
        var card=Button(touch:touch);card.Set("CardData",new RuntimeObject());
        card.Set("_config",new RuntimeObject{Data={{"EffectType",effect}}});
        card.Set("IsRelease",new RuntimeObject{Data={{"value",false}}});return card;
    }
    static RuntimeObject Player(List<RuntimeObject> buffs)=>new(){Data={{"buffContainer",new RuntimeObject{Data={{"shown",new RuntimeObject{Data={{"Item1",new RuntimeObject{Data={{"items",buffs}}}}}}}}}}}};
    static RuntimeObject Actor(RuntimeObject player,bool atk){
        var header=new RuntimeObject{Data={{"alpha",1f},{"scaleX",1f},{"scaleY",1f},{"xMin",94f},{"yMin",3f},{"width",120f},{"height",120f}}};
        var ui=new RuntimeObject{Data={{"isDisposed",false},{atk?"attackerData":"defenderData",player},
            {"com_Defend",new RuntimeObject{Data={{"header",header}}}}}};
        return new(){Data={{"effectParent",new RuntimeObject()},{"actorRenderer",new RuntimeObject{Data={{"activeInHierarchy",true},{"transform",new RuntimeObject()}}}},{"_UI",ui}}};
    }
    public static void Run(){
        BattleStatusUi.CheckPlayers();
        var ownership=new ShieldDefenseButton();var button=Button(.8f);
        ownership.Update(button,true,true);Assert(!button.Get<bool>("touchable")&&Math.Abs(button.Get<float>("alpha")-.36f)<.001,"Dim/lock");
        var writes=button.Writes;ownership.Update(button,true,true);Assert(button.Writes==writes,"Idle writes");
        ownership.Update(button,false,true);Assert(button.Get<bool>("touchable")&&button.Get<float>("alpha")==.8f,"Shield removal restores");
        ownership.Update(button,true,true);ownership.Update(button,false,false);Assert(!button.Get<bool>("touchable"),"Never re-enable post-choice");
        var restricted=Button(.5f,false);ownership.Update(restricted,true,true);Assert(!ownership.IsBlocking(restricted)&&restricted.Writes==0,"Preserve native restriction");
        button=Button();ownership.Update(button,true,true);button.Set("alpha",.2f);ownership.Clear();Assert(button.Get<float>("alpha")==.2f,"Preserve foreign alpha");
        button=Button();ownership.Update(button,true,true);var replacement=Button();ownership.Update(replacement,true,true);
        Assert(button.Get<bool>("touchable")&&ownership.IsBlocking(replacement),"Replacement restore");ownership.Clear(false);
        var atkBuffs=new List<RuntimeObject>{Buff(ShushuShieldUi.BuffId,1)};
        var defBuffs=new List<RuntimeObject>{Buff(ShushuShieldUi.BuffId,2)};
        Assert(ShushuShieldUi.ActiveBuff(Player(new(){Buff(999,3),Buff(ShushuShieldUi.BuffId,4,1)}))==null,"Ignore unrelated/delayed");
        var atk=Actor(Player(atkBuffs),true);var def=Actor(Player(defBuffs),false);
        var director=new RuntimeObject{Data={{"attacker",atk},{"victim",def}}};
        var skin=new RuntimeObject{Data={{"ItemID",710}}};
        var caster=new RuntimeObject{Data={{"player",new RuntimeObject{Data={{"standingPainting",skin}}}}}};
        var logic=new RuntimeObject{Data={{"battle",new RuntimeObject{Data={{"caster",caster}}}}}};
        var step=new RuntimeObject{Data={{"selectedIndex",5}}};var role=new RuntimeObject{Data={{"selectedIndex",1}}};
        var defend=Button();var dodge=Button();var ui=new RuntimeObject{Data={{"step",step},{"playerState",role},{"btn_Defend",defend},{"btn_Dodge",dodge}}};
        GameUi.Window=new(){Data={{"contentPane",ui},{"touchable",true},{"order",1}}};
        ShushuShieldUi.Tick(logic,director);
        Assert(Probe.Loads.Count==2&&Probe.LastEffectId==902,"Both actors/caster skin");
        Assert(!defend.Get<bool>("touchable")&&dodge.Get<bool>("touchable")&&ShushuShieldUi.IsBlocking(defend),"Local shield decision");
        var oldLoad=Probe.Loads[0];var oldEffect=oldLoad.Get("result")!;
        atkBuffs.Clear();Time.unscaledTime=.11f;ShushuShieldUi.Tick(logic,director);
        oldLoad.Set("IsCompleted",true);ShushuShieldUi.PollLoads();Assert(oldEffect.Releases==1,"Consumed shield late load released");
        Probe.Loads[1].Set("IsCompleted",true);ShushuShieldUi.PollLoads();Time.unscaledTime=.25f;ShushuShieldUi.Tick(logic,director);
        Assert(Probe.Loads[1].Get("result")!.ParticleStarts==1,"Activate native particles after staging");
        var shown=Probe.Loads[1].Get("result")!;
        Assert(!Probe.Mice[shown.Pointer].activeSelf,"Shiyu-Shiyu mouse hidden, barrier kept");
        // Regression (2026-12-13, second report): the shield is the renderer's child, so the hierarchy carries it in the
        // frame the timeline or shake moves the renderer, instead of an offset copied a frame late.
        var holder=RuntimeObject.DataAt(shown.Get("transform")!.Get("parent")!.Pointer);
        Assert(((RuntimeObject)holder["parent"]).Pointer==def.Get("actorRenderer")!.Get("transform")!.Pointer&&Equals(holder["worldStays"],true),"Shield rides on the renderer");
        ShushuShieldUi.Tick(logic,director);Assert(Probe.Loads[1].Get("result")!.ParticleStarts==1,"Do not restart unchanged particles");
        defBuffs.Clear();Time.unscaledTime=.4f;ShushuShieldUi.Tick(logic,director);
        Assert(defend.Get<bool>("touchable")&&defend.Get<float>("alpha")==1,"Live removal unlock");
        Assert(Probe.Loads[1].Get("result")!.Releases==1,"Owned active effect released");
        Assert(Probe.Mice[shown.Pointer].activeSelf&&Probe.HiddenReleases==0,"Mouse back on before the effect returns to the pool");
        defBuffs.Add(Buff(ShushuShieldUi.BuffId,5));role.Set("selectedIndex",2);Time.unscaledTime=.6f;ShushuShieldUi.Tick(logic,director);
        Assert(defend.Get<bool>("touchable")&&Probe.Loads.Count==3,"Spectator shows without blocking");
        ShushuShieldUi.Clear();Probe.Loads[2].Set("IsCompleted",true);ShushuShieldUi.PollLoads();ShushuShieldUi.PollLoads();
        Assert(Probe.Loads[2].Get("result")!.Releases==1,"Cleanup late load released once");
        role.Set("selectedIndex",1);Time.unscaledTime=1;ShushuShieldUi.Tick(logic,director);step.Set("selectedIndex",6);dodge.Set("touchable",false);ShushuShieldUi.Clear();
        Assert(!defend.Get<bool>("touchable"),"Cleanup preserves final native restriction");
        Probe.Loads[3].Set("IsCompleted",true);ShushuShieldUi.PollLoads();
        Probe.Config.Set("IsShowEffectDuringPK",true);step.Set("selectedIndex",5);dodge.Set("touchable",true);defend.Set("touchable",true);
        ShushuShieldUi.Tick(logic,director);Assert(Probe.Loads.Count==4,"No duplicate native shield");ShushuShieldUi.Clear();
        Probe.Config.Set("IsShowEffectDuringPK",false);Time.unscaledTime=2;ShushuShieldUi.Tick(logic,director);
        defBuffs.Clear();defBuffs.Add(Buff(ShushuShieldUi.BuffId,6));Time.unscaledTime=2.2f;ShushuShieldUi.Tick(logic,director);
        Probe.Loads[4].Set("IsCompleted",true);ShushuShieldUi.PollLoads();
        Assert(Probe.Loads[4].Get("result")!.Releases==1 && !defend.Get<bool>("touchable"),"Old load cannot replace new shield");
        Probe.Loads[5].Set("IsCompleted",true);ShushuShieldUi.PollLoads();ShushuShieldUi.Clear();
        Assert(Probe.Loads[5].Get("result")!.Releases==1&&defend.Get<bool>("touchable"),"Current load/setting cleanup restore");
        Probe.FailPlay=true;Time.unscaledTime=3;ShushuShieldUi.Tick(logic,director);
        Assert(Compatibility.Blocked.Count==1&&Compatibility.Blocked.Contains(ShushuShieldUi.Feature)
            &&Compatibility.Allowed("BattleStatus")&&BattleStatusUi.Clears==0,"Creation failure must not disable counters/public rows");
        var attempts=Probe.PlayAttempts;ShushuShieldUi.Tick(logic,director);
        Assert(Probe.PlayAttempts==attempts&&!defend.Get<bool>("touchable")&&Compatibility.Allowed(ShushuShieldUi.RestrictionsFeature),"Display breaker prevents effect retries without disabling the independent restriction");
        Compatibility.Blocked.Clear();Probe.FailPlay=false;Time.unscaledTime=4;ShushuShieldUi.Tick(logic,director);
        Assert(!defend.Get<bool>("touchable"),"Pending shield owns defense lock");
        var failedLoad=Probe.Loads[^1];failedLoad.Set("failResult",true);failedLoad.Set("IsCompleted",true);ShushuShieldUi.PollLoads();
        Assert(Compatibility.Blocked.Count==1&&Compatibility.Blocked.Contains(ShushuShieldUi.Feature)
            &&Compatibility.Allowed("BattleStatus")&&BattleStatusUi.Clears==0,"Async failure must not disable counters/public rows");
        Assert(!defend.Get<bool>("touchable")&&Compatibility.Allowed(ShushuShieldUi.RestrictionsFeature),"Async display failure leaves the independent defense restriction intact");
        Compatibility.Blocked.Clear();Time.unscaledTime=5;ShushuShieldUi.Tick(logic,director);
        var recycledLoad=Probe.Loads[^1];var recycledEffect=recycledLoad.Get("result")!;
        ShushuShieldUi.Clear();
        recycledEffect.Get("transform")!.Set("parent",new RuntimeObject());
        recycledLoad.Set("IsCompleted",true);ShushuShieldUi.PollLoads();
        Assert(recycledEffect.Releases==0,"Late completion must not release a pooled effect now owned by native UI");
        Time.unscaledTime=5.5f;ShushuShieldUi.Tick(logic,director);
        var activeRecycledLoad=Probe.Loads[^1];var activeRecycledEffect=activeRecycledLoad.Get("result")!;
        activeRecycledLoad.Set("IsCompleted",true);ShushuShieldUi.PollLoads();
        activeRecycledEffect.Get("transform")!.Set("parent",new RuntimeObject());
        Time.unscaledTime=5.7f;ShushuShieldUi.Tick(logic,director);ShushuShieldUi.Clear();
        Assert(activeRecycledEffect.ParticleStarts==0&&activeRecycledEffect.Releases==0,"Never restart or release an active recycled native effect");
        Assert(Probe.Mice[activeRecycledEffect.Pointer].activeSelf,"A recycled native effect gets its mouse back");
        Probe.NoMouse=true;Time.unscaledTime=5.9f;ShushuShieldUi.Tick(logic,director);
        Probe.Loads[^1].Set("IsCompleted",true);ShushuShieldUi.PollLoads();Probe.NoMouse=false;
        Assert(Plugin.Diagnostics.States.Contains("shushuShield.mouse=absent")&&Compatibility.Allowed(ShushuShieldUi.Feature),"A renamed mouse child shows the whole effect and is logged");
        ShushuShieldUi.Clear();
        atkBuffs.Add(Buff(ShushuShieldUi.BuffId,9));Time.unscaledTime=6;ShushuShieldUi.Tick(logic,director);
        var brokenLoad=Probe.Loads[^2];var healthyLoad=Probe.Loads[^1];
        brokenLoad.Set("IsCompleted",true);healthyLoad.Set("IsCompleted",true);ShushuShieldUi.PollLoads();
        brokenLoad.Get("result")!.Set("failRelease",true);
        ShushuShieldUi.Clear();
        Assert(defend.Get<bool>("touchable")&&defend.Get<float>("alpha")==1,"Effect cleanup failure must not prevent button restoration");
        Assert(healthyLoad.Get("result")!.Releases==1,"One failed actor must not prevent other actor cleanup");
        Assert(Compatibility.Allowed("BattleStatus")&&BattleStatusUi.Clears==0,"Cleanup failure must remain isolated from existing counters");
        ShushuShieldUi.Clear();
        Assert(brokenLoad.Get("result")!.Releases==1,"Failed cleanup must not repeat every frame");
        Compatibility.Blocked.Clear();atkBuffs.Clear();Time.unscaledTime=7;
        var info=new RuntimeObject{Data={{"MapType",9}}};
        var roomInfo=new RuntimeObject();roomInfo.Set("info",info);
        var room=new RuntimeObject();room.Set("curRoomInfo",roomInfo);logic.Set("room",room);
        var fightStatus=new RuntimeObject{Data={{"value",true}}};logic.Set("fight",new RuntimeObject{Data={{"fightStatus",fightStatus}}});
        Probe.Logic=logic;Probe.Scene=new RuntimeObject{Data={{"directorManager",director}}};
        Plugin.BattleStatus.Value=false;ShushuShieldUi.Tick();
        Assert(!defend.Get<bool>("touchable"),"Shield setting must work independently of Battle Info");
        Plugin.ShushuShield.Value=false;Plugin.ShushuDefendLock.Value=false;ShushuShieldUi.Tick();
        Assert(defend.Get<bool>("touchable")&&defend.Get<float>("alpha")==1,"Both settings OFF remove native button lock");
        Probe.Loads[^1].Set("IsCompleted",true);ShushuShieldUi.PollLoads();
        Assert(Probe.Loads[^1].Get("result")!.Releases==1,"OFF drains late effects");
        Plugin.ShushuShield.Value=true;Plugin.ShushuDefendLock.Value=true;Time.unscaledTime=8;ShushuShieldUi.Tick();
        Assert(!defend.Get<bool>("touchable"),"Setting ON restores shield feature");
        info.Set("MapType",1);ShushuShieldUi.Tick();
        Assert(defend.Get<bool>("touchable"),"Independent shield retains PvE gate");
        Probe.Loads[^1].Set("IsCompleted",true);ShushuShieldUi.PollLoads();
        info.Set("MapType",9);step.Set("selectedIndex",3);Time.unscaledTime=9;
        var ready=Button();ui.Set("com_Card",new RuntimeObject{Data={{"btn_FinishPkCard",ready}}});
        var defenseCard=Card();var otherCard=Card(1);var nativeLocked=Card(touch:false);
        var hand=new List<RuntimeObject>{defenseCard,otherCard,nativeLocked};
        GameUi.Window!.Set("cardItemList",new RuntimeObject{Data={{"items",hand}}});
        Probe.Dragging=defenseCard;ShushuShieldUi.Tick();
        Assert(!defenseCard.Get<bool>("touchable")&&defenseCard.Get<float>("alpha")==.45f&&Probe.Dragging==null,"Shield locks/dims defense card and cancels live drag");
        Assert(otherCard.Writes==3&&nativeLocked.Writes==3&&ready.Get<bool>("touchable"),"Other cards/native locks/Ready untouched");
        writes=defenseCard.Writes;ShushuShieldUi.Tick();Assert(writes==defenseCard.Writes,"No idle card writes");
        Plugin.ShushuDefendLock.Value=false;ShushuShieldUi.Tick();
        Assert(defenseCard.Get<bool>("touchable")&&defenseCard.Get<float>("alpha")==1,"OFF restores cards");
        Plugin.ShushuDefendLock.Value=true;Time.unscaledTime=10;ShushuShieldUi.Tick();
        defBuffs.Clear();Time.unscaledTime=10.2f;ShushuShieldUi.Tick();
        Assert(defenseCard.Get<bool>("touchable"),"Buff removal unlocks cards");
        defBuffs.Add(Buff(ShushuShieldUi.BuffId,100));Time.unscaledTime=10.4f;
        foreach(var view in new[]{0,2}) {
            role.Set("selectedIndex",view);ShushuShieldUi.Tick();
            Assert(defenseCard.Get<bool>("touchable"),"Attacker/spectator hand untouched");
        }
        role.Set("selectedIndex",1);ShushuShieldUi.Tick();
        defenseCard.Set("CardData",new RuntimeObject());defenseCard.Set("alpha",1f);defenseCard.Set("touchable",true);
        ShushuShieldUi.Tick();Assert(!defenseCard.Get<bool>("touchable"),"Recycled card acquired afresh");
        defenseCard.Get("IsRelease")!.Set("value",true);defenseCard.Set("visible",false);ShushuShieldUi.Tick();
        Assert(!defenseCard.Get<bool>("touchable"),"Never enable released card");
        var fresh=Card();hand.Add(fresh);ShushuShieldUi.Tick();
        step.Set("selectedIndex",4);ShushuShieldUi.Tick();
        Assert(!fresh.Get<bool>("touchable")&&fresh.Get<float>("alpha")==1,"Post-choice input stays restricted, dim removed");
        ShushuShieldUi.Clear();

        // One click lifts the lock for this fight (user-chosen 2026-12-13): a press and release on the dimmed Defend button,
        // read only when the pointer's hit is inside the fight window; the next click is the game's own, the defense cards
        // are free too, and a closed stage locks the next fight again.
        role.Set("selectedIndex",1);step.Set("selectedIndex",5);dodge.Set("touchable",true);defend.Set("touchable",true);defend.Set("alpha",1f);Time.unscaledTime=11;
        ShushuShieldUi.Tick();Assert(!defend.Get<bool>("touchable"),"Locked before the click");
        var stage=new RuntimeObject();
        void Click(RuntimeObject hit){GameUi.Path.Clear();GameUi.Path.Add(hit);GameUi.Path.Add(stage);
            Input.Down=true;ShushuShieldUi.Tick();Input.Down=false;Input.Up=true;ShushuShieldUi.Tick();Input.Up=false;ShushuShieldUi.Tick();}
        Probe.Under=defend;Click(new RuntimeObject{Data={{"order",2}}});
        Assert(!defend.Get<bool>("touchable"),"A window over the fight keeps its click");
        GameUi.Window!.Set("touchable",false);Click(new RuntimeObject{Data={{"order",0}}});GameUi.Window!.Set("touchable",true);
        Assert(!defend.Get<bool>("touchable"),"A fight Fight PiP holds untouchable takes no unlock");
        // Regression (2026-12-13, user-reported on dev.12): the dimmed Defend takes no hit, and the click falls below the
        // fight window, not into it.
        Click(new RuntimeObject{Data={{"order",0}}});
        Assert(defend.Get<bool>("touchable")&&defend.Get<float>("alpha")==1&&Plugin.Diagnostics.States.Contains("shushuShield.unlock=button"),"A click on the dimmed Defend lifts the lock");
        var unlockedCard=Card();hand.Add(unlockedCard);step.Set("selectedIndex",3);ShushuShieldUi.Tick();
        Assert(unlockedCard.Get<bool>("touchable")&&unlockedCard.Get<float>("alpha")==1,"The lifted lock frees the defense cards of the fight");
        Application.isFocused=false;ShushuShieldUi.Tick();Application.isFocused=true;step.Set("selectedIndex",5);ShushuShieldUi.Tick();
        Assert(defend.Get<bool>("touchable"),"Leaving the game does not lock the fight again");
        fightStatus.Set("value",false);ShushuShieldUi.Tick();fightStatus.Set("value",true);ShushuShieldUi.Tick();
        Assert(!defend.Get<bool>("touchable"),"The next fight is locked again");
        Probe.Under=null;GameUi.Path.Clear();hand.Remove(unlockedCard);ShushuShieldUi.Clear();

        // Each user-visible part must retain its own setting and compatibility breaker.
        Compatibility.Blocked.Clear();role.Set("selectedIndex",1);step.Set("selectedIndex",5);
        defend.Set("touchable",true);dodge.Set("touchable",true);Time.unscaledTime=20;
        Plugin.ShushuShield.Value=false;Plugin.ShushuDefendLock.Value=false;
        var loadCount=Probe.Loads.Count;ShushuShieldUi.Tick();
        Assert(Probe.Loads.Count==loadCount&&defend.Get<bool>("touchable"),"Display OFF restrictions OFF has no effect or lock");
        Plugin.ShushuDefendLock.Value=true;Probe.FailPlay=true;var configReads=Probe.ConfigReads;ShushuShieldUi.Tick();
        Assert(Probe.Loads.Count==loadCount&&Probe.ConfigReads==configReads&&!defend.Get<bool>("touchable")&&Compatibility.Blocked.Count==0,"Display OFF restrictions ON does not read effect/configuration or start a load");
        Plugin.ShushuShield.Value=true;Plugin.ShushuDefendLock.Value=false;Probe.FailPlay=false;Time.unscaledTime=21;ShushuShieldUi.Tick();
        Assert(Probe.Loads.Count==loadCount+1&&defend.Get<bool>("touchable"),"Display ON restrictions OFF draws without a button lock");
        var pendingOff=Probe.Loads[^1];Plugin.ShushuShield.Value=false;Plugin.ShushuDefendLock.Value=true;ShushuShieldUi.Tick();
        pendingOff.Set("IsCompleted",true);ShushuShieldUi.PollLoads();
        Assert(pendingOff.Get("result")!.Releases==1&&!defend.Get<bool>("touchable"),"Display OFF drains a pending effect without releasing restriction ownership");
        Plugin.ShushuShield.Value=true;Time.unscaledTime=22;ShushuShieldUi.Tick();
        Assert(Probe.Loads.Count==loadCount+2&&!defend.Get<bool>("touchable"),"Display ON restrictions ON operates both parts");
        Plugin.ShushuDefendLock.Value=false;ShushuShieldUi.ClearRestrictions();
        Assert(defend.Get<bool>("touchable")&&Probe.Loads[^1].Get("result")!.Releases==0,"Restrictions OFF restores only its lock and retains the pending display");
        Probe.Loads[^1].Set("IsCompleted",true);ShushuShieldUi.PollLoads();
        Plugin.ShushuDefendLock.Value=true;ShushuShieldUi.Tick();
        Plugin.ShushuShield.Value=false;ShushuShieldUi.ClearDisplay();
        Assert(!defend.Get<bool>("touchable"),"Display toggle cleanup never restores restriction-owned inputs");
        Plugin.ShushuShield.Value=true;Time.unscaledTime=23;Probe.FailPlay=true;ShushuShieldUi.Tick();
        Assert(Compatibility.Blocked.Contains(ShushuShieldUi.Feature)&&Compatibility.Allowed(ShushuShieldUi.RestrictionsFeature)&&!defend.Get<bool>("touchable"),"Display failure is isolated from restrictions");
        Probe.FailPlay=false;Compatibility.Blocked.Clear();ShushuShieldUi.Clear();
        Plugin.ShushuDefendLock.Value=true;step.Set("selectedIndex",3);Time.unscaledTime=24;
        var invalidHand=new List<RuntimeObject>();for(var i=0;i<12;i++)invalidHand.Add(Card());
        GameUi.Window!.Set("cardItemList",new RuntimeObject{Data={{"items",invalidHand}}});
        loadCount=Probe.Loads.Count;ShushuShieldUi.Tick();
        Assert(Compatibility.Blocked.Contains(ShushuShieldUi.RestrictionsFeature)&&Compatibility.Allowed(ShushuShieldUi.Feature)&&Probe.Loads.Count==loadCount+1,"Restriction ABI failure does not disable display");
        ShushuShieldUi.Clear();foreach(var load in Probe.Loads)load.Set("IsCompleted",true);ShushuShieldUi.PollLoads();Compatibility.Blocked.Clear();
        step.Set("selectedIndex",3);Time.unscaledTime=25;defenseCard=Card();nativeLocked=Card(touch:false);
        GameUi.Window!.Set("cardItemList",new RuntimeObject{Data={{"items",new List<RuntimeObject>{defenseCard,nativeLocked}}}});
        Plugin.ShushuShield.Value=false;Plugin.ShushuDefendLock.Value=true;ShushuShieldUi.Tick();
        Assert(!defenseCard.Get<bool>("touchable")&&!nativeLocked.Get<bool>("touchable"),"Restrictions-only mode locks only available defense cards");
        Plugin.ShushuDefendLock.Value=false;ShushuShieldUi.Tick();
        Assert(defenseCard.Get<bool>("touchable")&&!nativeLocked.Get<bool>("touchable"),"Restrictions OFF restores owned card locks but leaves native restrictions");
        Plugin.ShushuDefendLock.Value=true;ShushuShieldUi.Tick();info.Set("MapType",1);ShushuShieldUi.Tick();
        Assert(defenseCard.Get<bool>("touchable")&&!nativeLocked.Get<bool>("touchable"),"Restrictions-only PvP cleanup preserves native card restrictions");
        info.Set("MapType",9);Plugin.ShushuShield.Value=true;Time.unscaledTime=26;ShushuShieldUi.Tick();
        var pvpPending=Probe.Loads[^1];info.Set("MapType",1);ShushuShieldUi.Tick();pvpPending.Set("IsCompleted",true);ShushuShieldUi.PollLoads();
        Assert(pvpPending.Get("result")!.Releases==1&&defenseCard.Get<bool>("touchable"),"PvP cleanup restores restrictions and drains display independently");
        ShushuShieldUi.Clear();
    }
}
}
""""""";

    private const string GeneralRemainingHp0 = """""""
public static class SpectatorKoProbe {
    static int shown, cleared;
    static class Plugin {
        internal static class ActionAdvice { internal static bool Value=true; }
        internal static class KoDiceTarget { internal static bool Value=true; }
        internal static class FinalDamage { internal static bool Value=true; }
        internal static class KoSpectator { internal static bool Value=true; }
        internal static class KoCardHover { internal static bool Value=true; }
        internal static class CardAdvice { internal static bool Value=true; }
    }
    static class CardDiceUi {
        internal static void Show(int ui, int attack, int defense, int input) { shown++; } // No card to preview.
        internal static void Clear() { cleared++; }
    }
    static void Clear(bool keepDice) {
        if (!keepDice) throw new System.Exception("Spectator animation reset");
    }
    static void Update(int role) {
        int ui = 0, attack = 0, defense = 0, input = 0;
__OBSERVER__
        throw new System.Exception("Spectator reached local ready/hand path");
    }
    public static void Run() {
        foreach (var advice in new[] { false, true })
        foreach (var conditions in new[] { false, true })
        foreach (var damage in new[] { false, true }) {
            Plugin.ActionAdvice.Value = advice;
            Plugin.KoDiceTarget.Value = conditions;
            Plugin.FinalDamage.Value = damage;
            int beforeShown = shown, beforeCleared = cleared;
            Update(2);
            if (shown - beforeShown != (conditions ? 1 : 0) || cleared - beforeCleared != (conditions ? 0 : 1))
                throw new System.Exception("Independent spectator indicator setting failed");
        }
        Plugin.ActionAdvice.Value=Plugin.KoDiceTarget.Value=Plugin.FinalDamage.Value=true;
    }
}
""""""";

    private const string GeneralRemainingHp1 = """""""
public static class CombatSettingEntryProbe {
    static class Plugin {
        internal static class ActionAdvice { internal static bool Value=true; }
        internal static class KoDiceTarget { internal static bool Value=true; }
        internal static class FinalDamage { internal static bool Value=true; }
        internal static class KoSpectator { internal static bool Value=true; }
        internal static class KoCardHover { internal static bool Value=true; }
        internal static class CardAdvice { internal static bool Value=true; }
        internal static class Diagnostics { internal static void EndCombat() { ended++; } }
    }
    static class CardUi { internal static void Clear() { cardCleared++; } }
    static class ChoiceAdviceUi { internal static void Clear() {} }
    static class FinalDamageUi { internal static void Clear() { damageCleared++; } }
    static int reached, ended, cardCleared, damageCleared;
    static void Update() {
__ENTRY__
        reached++;
    }
    public static void Run() {
        reached=ended=cardCleared=damageCleared=0;
        Plugin.ActionAdvice.Value=Plugin.KoDiceTarget.Value=Plugin.FinalDamage.Value=true;
        foreach (var advice in new[] { false, true })
        foreach (var conditions in new[] { false, true })
        foreach (var damage in new[] { false, true }) {
            Plugin.ActionAdvice.Value = advice; Plugin.KoDiceTarget.Value = conditions; Plugin.FinalDamage.Value = damage;
            int before = reached, beforeEnded=ended, beforeCards=cardCleared, beforeDamage=damageCleared;
            Update();
            var active=advice || conditions || damage;
            if (reached - before != (active ? 1 : 0) || ended-beforeEnded != (active ? 0 : 1)
                || cardCleared-beforeCards != (active ? 0 : 1) || damageCleared-beforeDamage != (active ? 0 : 1))
                throw new System.Exception("Independent combat entry failed");
        }
        Plugin.ActionAdvice.Value=Plugin.KoDiceTarget.Value=Plugin.FinalDamage.Value=true;
    }
}
""""""";

    private const string GeneralRemainingHp2 = """""""
using System;
using System.Globalization;
using System.Collections.Generic;
__COMBAT__
sealed class RuntimeObject {
    static int next;
    internal IntPtr Pointer=(IntPtr)(++next);
    internal readonly Dictionary<string,object?> Data=new() { ["visible"]=true, ["isDisposed"]=false };
    internal RuntimeObject? Get(string name)=>Data[name] as RuntimeObject;
    internal T Field<T>(string name) => Field(name)!.Value<T>();
    internal RuntimeObject? Field(string name)=>Get(name);
    internal T Get<T>(string name)=>(T)Data[name]!;
    internal T Value<T>()=>(T)Data["value"]!;
    internal string String()=>(string)Data["value"]!;
    internal RuntimeObject? Call(string name,params object[] args)=>name=="GetTransition"
        ? Get("transition:"+(string)args[0]) : name=="get_Item" ? ((List<RuntimeObject>)Data["items"]!)[(int)args[0]] : throw new Exception("Unexpected native call: "+name);
    internal static RuntimeObject Box(object value) { var result=new RuntimeObject(); result.Data["value"]=value; return result; }
}
static class Time { internal static float time; }
static class GameUi {
    internal static RuntimeObject? Root;
    internal static bool HomeAvailable;
    internal static int Disposed;
    internal static bool Visible(RuntimeObject? value)=>value!=null && value.Get<bool>("visible") && !value.Get<bool>("isDisposed");
    internal static void Dispose(RuntimeObject? value) { if(value!=null && !value.Get<bool>("isDisposed")){value.Data["isDisposed"]=true;Disposed++;} }
}
static class Plugin {
    internal static class ActionAdvice { internal static bool Value=true; }
    internal static class KoDiceTarget { internal static bool Value=true; }
    internal static class FinalDamage { internal static bool Value=true; }
    internal static class KoSpectator { internal static bool Value=true; }
    internal static class KoCardHover { internal static bool Value=true; }
    internal static class CardAdvice { internal static bool Value=true; }
    internal static class Logger { internal static void LogWarning(string value)=>throw new Exception(value); }
    internal static class Diagnostics {
        internal static bool IsRecording=true;
        internal static int Events,Results;
        internal static (int Hp,int Damage,int Observed) LastResult;
        internal static void CombatEvent(string value) { Events++; }
        internal static void CombatResult(int hp,int damage,int observed,HitModifiers modifiers,bool monsterDefeat,int? changeHp=null) { Results++;LastResult=(hp,damage,observed); }
        internal static void Error(string name,Exception error)=>throw new Exception(name,error);
    }
}
static class PublicCombatEffects {
    internal static bool Fail;
    internal static HitModifiers? Read(RuntimeObject defender,string context,RuntimeObject? attacker)=>Fail?null:default(HitModifiers);
    internal static int? Parameter(string kind,int id,int index,int expectedCount,int buffId,int expectedBuffCount=1)=>kind=="Card" && id==10010 && index==2 && expectedBuffCount==0 ? 50 : null;
    internal static int? CardEffect(int id)=>id==10014?9:id is 10001 or 10003 or 10010?1:null;
}
__SERVER__
static class CardDiceUi {
    internal static int Calls,Damage;
    internal static bool Evade;
    internal static void ShowFinal(RuntimeObject parent,int hp,int damage,int die,int defenseDie,bool evade) {
        if(!Plugin.KoDiceTarget.Value)return;
        Calls++;Damage=damage;Evade=evade;
    }
}
internal static class AirbagShow { internal static int? Saved; internal static int? Raw(RuntimeObject defender) => Saved; }
internal static class FinalDamageUi {
__FIELDS__
    internal static int Rendered;
__UPDATE__
__LOG__
__ANIMATE__
__RESET__
__DISPLAY_CLEAR__
__CLEAR__
    sealed class World {
        internal readonly RuntimeObject Fight=new(),Parent=new(),Attack=new(),Defense=new(),Attacker=new(),Defender=new();
        internal World() {
            Clear(); _failed=false; Rendered=0;
            Plugin.ActionAdvice.Value=Plugin.KoDiceTarget.Value=Plugin.FinalDamage.Value=true;
            Plugin.Diagnostics.Events=Plugin.Diagnostics.Results=0; Plugin.Diagnostics.LastResult=default;
            CardDiceUi.Calls=CardDiceUi.Damage=GameUi.Disposed=0;PublicCombatEffects.Fail=false;
            GameUi.Root=new();GameUi.HomeAvailable=false;
            Fight.Data["_DefenderData"]=Defender;Fight.Data["_AttackerData"]=Attacker;Defender.Data["Property"]=null;
            Attacker.Data["characterType"]=RuntimeObject.Box(1);
            Parent.Data["txt_Failure"]=new RuntimeObject();((RuntimeObject)Parent.Data["txt_Failure"]!).Data["visible"]=false;
            Attack.Data["com_Point"]=new RuntimeObject();
            Defense.Data["txt_Life"]=new RuntimeObject();
        }
        internal void Capture() { Update(Fight,Parent,Attack,Defense,3,10,null);Update(Fight,Parent,Attack,Defense,5,10,null); }
        // The server's decided hit: raw dice 3 and 2, totals 8 and 3, and the defender's HP change.
        internal void Decide(int damage,bool dodge=false)=>Update(Fight,Parent,Attack,Defense,5,10,new ServerFight(3,2,8,3,dodge,-damage,2,0));
    }
    static void Check(bool pass,string reason) { if(!pass)throw new Exception("Final damage lifetime: "+reason); }
    static void Display() { _point=new();_pointContext=_parent!.Pointer;_layout=(1,1,1);_alpha=.5f;_showing=_animated=true; }
    static RuntimeObject Director(bool end,long attacker,long defender,int[]? cards=null,int point=4,int atk=12,int[]? defenderCards=null) {
        RuntimeObject Role(long id,int point,int atk,int def,bool dodge,int incHp) {
            var role=new RuntimeObject();role.Data["PlayerId"]=id;role.Data["Point"]=point;role.Data["Atk"]=atk;role.Data["Def"]=def;role.Data["Dodge"]=dodge;role.Data["IncHp"]=incHp;role.Data["DodgePoint"]=0;
            role.Data["UseCards"]=null;role.Data["CardCombatBonus"]=null;return role;
        }
        var data=new RuntimeObject();data.Data["isEnd"]=RuntimeObject.Box(end);
        data.Data["attackerInfo"]=Role(7,point,atk,0,false,0);data.Data["defenderInfo"]=Role(9,2,0,5,false,-7);
        void Use(string side,int[]? ids) {
            if(ids==null)return;
            var used=new RuntimeObject();var items=new List<RuntimeObject>();
            foreach(var id in ids){var card=new RuntimeObject();card.Data["CardId"]=id;card.Data["CardBonus"]=id==10014?2:3;items.Add(card);}
            used.Data["items"]=items;used.Data["Count"]=items.Count;((RuntimeObject)data.Data[side]!).Data["CardCombatBonus"]=used;
        }
        Use("attackerInfo",cards);Use("defenderInfo",defenderCards);
        var director=new RuntimeObject();director.Data["fightData"]=data;
        director.Data["attackerId"]=RuntimeObject.Box(attacker);director.Data["defendeId"]=RuntimeObject.Box(defender);director.Data["defendDiceResult"]=RuntimeObject.Box(2);
        return director;
    }
    internal static void Run() {
        Check(ServerFight.Decided(Director(true,7,9))==new ServerFight(4,2,12,5,false,-7,2,0),"server fight read after both choices");
        Check(ServerFight.Decided(Director(false,7,9))==null,"nothing is read before the server ends the fight");
        Check(ServerFight.Rolled(Director(false,7,9))==((int?)8,(int?)3) && ServerFight.Rolled(Director(true,7,9))==((int?)8,(int?)3),"rolled values are the totals without their dice, before and after the end");
        Check(ServerFight.Rolled(Director(false,9,7))==null,"another fight's rolled values are not this fight's");
        // Powerful Attack (10010) in CardCombatBonus: 24 before the die, then 24 + die 3 = 27 -> 41 from the server.
        Check(ServerFight.Boost(Director(false,7,9,new[]{10001,10010}))==new FinalBoost(50,1) && ServerFight.Boost(Director(false,7,9,new[]{10001}))==default
            && ServerFight.Boost(Director(false,9,7,new[]{10010}))==default,"the shown attacker's Powerful Attack card is known by its card ID");
        Check(ServerFight.Boost(Director(false,7,9,new[]{10010,10010}))==new FinalBoost(50,1),"a second Powerful Attack adds nothing");
        RuntimeObject Counter(long attacker,long defender,bool flag,bool end) { var director=Director(end,attacker,defender);director.Data["COUNTERATTACK"]=RuntimeObject.Box(flag);return director; }
        Check(!ServerFight.Counterattack(null) && !ServerFight.Counterattack(Counter(7,9,true,true)) && ServerFight.Counterattack(Counter(9,7,true,false))
            && ServerFight.Counterattack(Counter(9,7,false,true)) && !ServerFight.Counterattack(Counter(7,9,false,false)),"the announced counterattack is told from the attack before and after it");
        Check(ServerFight.Rolled(Director(false,7,9,new[]{10010},0,24))==((int?)24,(int?)3) && ServerFight.Rolled(Director(false,7,9,new[]{10010},3,41))==((int?)24,(int?)3)
            && ServerFight.Rolled(Director(false,7,9,new[]{10010},3,40))==((int?)null,(int?)3),"a boosted attacker's rolled value comes back from the server's total");
        // Dodge cards (EffectType 9, card 10014 +2) among the shown defender's cards, before the choice: their CardBonus summed.
        Check(ServerFight.DodgeBonus(Director(false,7,9,defenderCards:new[]{10003,10014}))==2 && ServerFight.DodgeBonus(Director(false,7,9,defenderCards:new[]{10014,10014}))==4
            && ServerFight.DodgeBonus(Director(false,7,9,defenderCards:new[]{10003}))==0 && ServerFight.DodgeBonus(Director(false,7,9))==0
            && ServerFight.DodgeBonus(Director(false,7,9,new[]{10014}))==0 && ServerFight.DodgeBonus(Director(false,9,7,defenderCards:new[]{10014}))==0
            && ServerFight.DodgeBonus(null)==0,"only the shown defender's own dodge cards add their bonus");
        // The logged fight (2026-12-08): ATK 4 against DEF 2, attack die 2, HP 14. Without the card a failed dodge (faces 1, 2) costs 4 and defending
        // costs 1, so defend; with +2 every face reaches 3 or more and escapes. An attack 6 needs a 6: faces 4-6 reach it.
        var logged=new CombatInput(14,4,2,2);
        Check(CombatAdvisor.Calculate(logged).Recommendation==RecommendedAction.Defend && CombatAdvisor.FailedDodgeDamage(logged)==4
            && CombatAdvisor.Calculate(logged with { Modifiers=new() { DodgeBonus=2 } }).Recommendation==RecommendedAction.Dodge
            && CombatAdvisor.FailedDodgeDamage(logged with { Modifiers=new() { DodgeBonus=2 } })==0
            && Math.Abs(CombatAdvisor.Calculate(new CombatInput(14,4,6,2) { Modifiers=new() { DodgeBonus=2 } }).Dodge.ExpectedDamage-2)<1e-9
            && !new HitModifiers { DodgeBonus=7 }.Valid,"a dodge face counts its card bonus up to 6");
        Check(ServerFight.Decided(Director(true,9,7))==null && ServerFight.Decided(Director(true,7,8))==null,"another fight's players (a counterattack) are not this fight");
        var empty=new RuntimeObject();empty.Data["fightData"]=null;
        Check(ServerFight.Decided(empty)==null && ServerFight.Decided(null)==null,"no fight data, no director");
        var w=new World();w.Capture();
        Check(_hp==10 && _captured && _prediction==-1 && Plugin.Diagnostics.Events==0 && Rendered==0,"nothing before the server decides");
        w.Decide(5);
        Check(_prediction==5 && Plugin.Diagnostics.Events==2 && CardDiceUi.Calls==1 && CardDiceUi.Damage==5 && Rendered==1,"server hit frozen once with the model check");
        w.Decide(9);
        Check(_prediction==5 && Plugin.Diagnostics.Events==2 && CardDiceUi.Calls==1 && Rendered==1,"a frozen hit is not replaced");
        Display();var oldPoint=_point;Plugin.FinalDamage.Value=false;Animate();ClearDisplay();
        Check(_point==null && _pointContext==IntPtr.Zero && _layout==null && _alpha==-1 && _resultAt==-1 && !_showing && !_animated && GameUi.Disposed==1 && oldPoint!.Get<bool>("isDisposed"),"OFF removes only owned artwork idempotently");
        Check(_hp==10 && _prediction==5 && _captured && !_resultLogged && _parent==w.Parent,"OFF preserves the original HP and frozen evidence");
        Update(w.Fight,w.Parent,w.Attack,w.Defense,6,5,null);
        Check(Plugin.Diagnostics.Results==1 && Plugin.Diagnostics.LastResult==(10,5,5) && _hp==10 && _prediction==5,"result after OFF uses original HP rather than recapturing post-hit HP");
        Plugin.FinalDamage.Value=true;Update(w.Fight,w.Parent,w.Attack,w.Defense,6,5,null);
        Check(Plugin.Diagnostics.Results==1 && Plugin.Diagnostics.Events==2 && CardDiceUi.Calls==1,"ON cannot duplicate consumed evidence/results");
        Clear();Check(_hp==0 && _prediction==-1 && !_captured && !_resultLogged && _parent==null,"native scene clear resets the capture");
        w=new World();Plugin.ActionAdvice.Value=false;Plugin.FinalDamage.Value=false;w.Capture();w.Decide(12);
        Check(_prediction==12 && CardDiceUi.Calls==1 && CardDiceUi.Damage==12 && Rendered==0 && Plugin.Diagnostics.Events==2,"KO view settles from the server while advice and damage art are OFF");
        Update(w.Fight,w.Parent,w.Attack,w.Defense,6,0,null);
        Check(Plugin.Diagnostics.LastResult==(10,12,0) && Plugin.Diagnostics.Results==1,"overkill stays in the frozen figure");
        w=new World();w.Capture();w.Decide(5);Display();Time.time=7;Update(w.Fight,w.Parent,w.Attack,w.Defense,5,10,null);
        Check(_resultAt==-1,"the figure is held through the dice show");
        Update(w.Fight,w.Parent,w.Attack,w.Defense,6,5,null);Time.time=8;Update(w.Fight,w.Parent,w.Attack,w.Defense,6,5,null);
        Check(_resultAt==7 && Plugin.Diagnostics.Results==1,"the result step starts the figure's fade once");
        w=new World();w.Capture();w.Decide(0,dodge:true);
        Check(_prediction==0 && CardDiceUi.Calls==1 && CardDiceUi.Evade && Rendered==1,"an escaped evade shows no damage and settles the KO view as one");
        // A hit the Airbag chip took (AirbagShow set the message's IncHp to 0): no damage to show, the raw change kept, and no
        // prediction line, so combat-audit compares nothing with a hit that never landed.
        AirbagShow.Saved=-22;Check(ServerFight.Decided(Director(true,7,9)) is { Airbag: -22 } && ServerFight.Decided(Director(false,7,9))==null,"the raw change of a save is read with the decided fight");AirbagShow.Saved=null;
        w=new World();w.Capture();Update(w.Fight,w.Parent,w.Attack,w.Defense,5,10,new ServerFight(3,2,8,3,false,0,2,0,-22));
        Check(_prediction==0 && CardDiceUi.Damage==0 && CardDiceUi.Calls==1 && Plugin.Diagnostics.Events==1 && Rendered==1,"a save shows 0 and is left out of the model check");
        w=new World();PublicCombatEffects.Fail=true;w.Capture();w.Decide(4);
        Check(!_captured && _prediction==-1 && Rendered==0,"no figure without a captured pre-hit state");
        w=new World();w.Capture();w.Decide(4);Display();GameUi.HomeAvailable=true;Plugin.FinalDamage.Value=true;Animate();
        Check(_prediction==-1 && !_captured && _parent==null && _point==null,"scene exit still performs full cleanup");
        GameUi.HomeAvailable=false;Clear();Plugin.ActionAdvice.Value=Plugin.KoDiceTarget.Value=Plugin.FinalDamage.Value=true;
    }
}
""""""";

}

