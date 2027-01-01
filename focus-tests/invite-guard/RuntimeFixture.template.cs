using System;
using System.Collections.Generic;
using System.Linq;

namespace BapInvite {
__SOURCE__

enum ReplayPhase { Ready, Queued, Restoring, Empty, Done, Partial }
record struct Color(float R,float G,float B,float A) { internal static Color white => new(1,1,1,1); }
record struct Vector2(float x, float y);
static class UnityMath { internal static Vector2 V2(float x,float y) => new(x,y); }
static class Screen { internal const int height = 1080; }
static class Time { internal static float unscaledTime; internal static int frameCount; }
enum KeyCode { Escape }
static class Input {
    internal static Vector2 mousePosition;
    internal static bool Down, Up, Held, Escape;
    internal static bool GetKeyDown(KeyCode key) => Escape;
    internal static bool GetMouseButtonDown(int n) => Down;
    internal static bool GetMouseButtonUp(int n) => n==0 && Up;
    internal static bool GetMouseButton(int n) => n==0 && Held;
}
static class ModUi { internal static bool IsOpen; }
static class PvpSafety { internal static bool Suspended; }
static class ModText { internal const string DevMenuInviteBusy = "busy"; }
static class DevMenu {
    internal static bool Pick;
    internal static string Message;
    internal static bool Waiting(string id) => Pick && id == "inviteGuard";
    internal static bool Pressed(string id) => Waiting(id);
    internal static void Note(string text) => Message = text;
}
static class Compatibility {
    internal static bool Allowed(string name) => true;
    internal static void Block(string name, Exception ex, Action clear) { clear(); throw ex; }
}
class Entry { internal bool Value = true; }
class Log { internal readonly List<string> Lines = new(); internal void Write(string s) => Lines.Add(s); }
static class Plugin {
    internal const string Version = "1.0.0-dev.1";
    internal static Entry InviteGuard = new();
    internal static Log Diagnostics = new();
}

sealed class RuntimeObject : Dictionary<string,object> {
    static int next;
    internal readonly IntPtr Pointer = ++next;
    internal string TypeName;
    internal bool Live = true;
    internal readonly List<RuntimeObject> Children = new();
    internal static IntPtr FindClass(string ns, string name) => name switch { "UIManager" => 1, "Stage" => 3, _ => 2 };
    internal static RuntimeObject StaticCall(IntPtr type,string name) => type==3 && name=="get_inst" ? Check.Stage : throw new Exception(name);
    internal RuntimeObject CallOverload(string name,string[] types,int index) =>
        name=="GetValue" && types.Single()=="System.Int32" && index==0 ? Get("mouse") : throw new Exception(name);
    internal static RuntimeObject StaticField(IntPtr type,string key) => type == 1 ? Check.Manager : Check.Logic;
    internal static int EnumValue(string ns,string type,string field) => field switch { "Radial360" => 5, "Left_Left" => 0, "Top_Top" => 7, _ => throw new Exception(field) };
    internal T Get<T>(string key) => (T)this[key];
    internal T Field<T>(string key) => Get<T>(key);
    internal RuntimeObject Get(string key) => Get<RuntimeObject>(key);
    internal RuntimeObject Field(string key) => Get(key);
    internal int IndexOfChild(RuntimeObject node) => Children.IndexOf(node);
    internal void Set(string property,object value) {
        if (property=="width" && ContainsKey("pivotX"))
            this["xMin"]=Get<float>("xMin")+(Get<float>("width")-(float)value)*Get<float>("pivotX");
        this[property]=value;
    }
    internal T Result<T,A>(string method,A point) {
        if (method != "GlobalToLocal" || point is not Vector2 p) throw new Exception(method);
        return (T)(object)new Vector2(p.x / Check.Zoom - Get<float>("xMin"), p.y / Check.Zoom - Get<float>("yMin"));
    }
    internal RuntimeObject Call(string method,params object[] args) {
        switch (method) {
            case "GetChild": return Get((string)args[0]);
            case "SetChildIndex": Children.Remove((RuntimeObject)args[0]); Children.Insert((int)args[1],(RuntimeObject)args[0]); break;
            case "AddChild": var child=(RuntimeObject)args[0]; Children.Add(child); child["parent"]=this; break;
            case "SetXY": this["x"]=args[0]; this["y"]=args[1]; break;
            case "SetScale": this["scaleX"]=args[0]; break;
            case "SetSize": this["width"]=args[0]; this["height"]=args[1]; break;
            case "SetPivot": break;
            case "AddRelation": this["relation"+args[1]]=args[0]; break;
            default: throw new Exception("unexpected native action "+method);
        }
        return null;
    }
}
static class GameUi {
    internal static RuntimeObject Root = new(), Other, Top;
    internal static RuntimeObject FocusWindow() => Other;
    internal static bool Visible(RuntimeObject o) => o != null && o.Live;
    internal static bool OnPath(RuntimeObject path,RuntimeObject o) => ReferenceEquals(path,o);
    static int hitFrame=-1;
    static RuntimeObject hit;
    internal static RuntimeObject PointerPath(bool refresh=false,bool hitTest=false) {
        if (hitTest || refresh) return Hit();
        if (hitFrame!=Time.frameCount) { hitFrame=Time.frameCount; hit=Hit(); }
        return hit;
    }
    static RuntimeObject Hit() {
        if (Top!=null) return Top;
        if (Check.Window.Live) return Check.Invite;
        var p=Input.mousePosition;
        foreach (var item in Check.Panel.Children.AsEnumerable().Reverse()) {
            if (!item.Live || !item.Get<bool>("touchable") || item!=Check.Start && !item.Get<bool>("opaque")) continue;
            float x=p.x/Check.Zoom-item.Get<float>(item==Check.Start?"xMin":"x");
            float y=(Screen.height-p.y)/Check.Zoom-item.Get<float>(item==Check.Start?"yMin":"y");
            if (x>=0 && y>=0 && x<item.Get<float>("width") && y<item.Get<float>("height")) return item;
        }
        return null;
    }
    internal static void Dispose(RuntimeObject o) { if (o != null) { o.Live=false; o.Get("parent").Children.Remove(o); } }
}
static class NativeUi {
    internal static RuntimeObject Component(RuntimeObject p,float w,float h) {
        var item=new RuntimeObject { ["touchable"]=true, ["scaleX"]=1f };
        item.Call("SetSize",w,h); p.Call("AddChild",item); return item;
    }
}
static class SmoothShape {
    internal static RuntimeObject Closed;
    internal static RuntimeObject Create(RuntimeObject parent,float x,float y,float w,float h,Color c,float a,float b,float d,float e,float line=0,Color? edge=null) => NativeUi.Component(parent,w,h);
    internal static RuntimeObject MaskImage(string key,int size,Func<byte[]> pixels) {
        var item=new RuntimeObject();
        if (key=="inviteGuard.closed") Closed=item;
        return item;
    }
}

static class Check {
    internal static RuntimeObject Start, Manager, Logic, Window, Invite, Panel, Role, State, Title, Selection;
    internal static RuntimeObject Stage, Mouse;
    static RuntimeObject pressed;
    static int clicks, invites;
    internal static float Zoom;
    internal static RuntimeObject Cover => Panel.Children.SingleOrDefault(o=>o!=Start);
    internal static bool Blocking => Cover != null && GameUi.PointerPath(hitTest:true)==Cover;
    static RuntimeObject Button() => new() { ["touchable"]=true, ["grayed"]=false,
        ["onClick"]=new RuntimeObject { ["_bridge"]=new RuntimeObject { ["_isLocking"]=false } } };
    static RuntimeObject Bridge(RuntimeObject button) => button.Get("onClick").Field("_bridge");
    static void Assert(bool pass,string name) { if(!pass) throw new Exception("invite guard: "+name); }
    static void Setup(bool match) {
        InviteGuardUi.Clear(); Plugin.InviteGuard.Value=true; DevMenu.Message=null; GameUi.Other=GameUi.Top=pressed=null; clicks=invites=0; Input.Held=false;
        Zoom = match ? .75f : 1f;
        Mouse=new() { ["clickCancelled"]=false, ["lastClickTime"]=0f, ["lastClickButton"]=0 };
        Stage=new() { ["_touches"]=new RuntimeObject { ["mouse"]=Mouse } };
        Start=Button(); Invite=Button(); Role=new() { ["selectedIndex"]=match ? 0 : 1 };
        Start["displayObject"]=Start; Invite["_down"]=false;
        Start["width"]=410f; Start["height"]=101f; Start["xMin"]=match ? 1424f : 1286f; Start["yMin"]=match ? 895f : 882f;
        Title=new() { ["isDisposed"]=false, ["width"]=383f, ["xMin"]=9f, ["textWidth"]=match ? 380f : 170f };
        Title["pivotX"]=match ? .5f : 0f;
        Start["title"]=Title; Start.Call("AddChild",Title);
        Panel=new() { [match ? "leader" : "roomMaster"]=Role, [match ? "btn_StartMatch" : "btn_Start"]=Start };
        Panel.Call("AddChild",Start);
        Selection=new() { ["Count"]=1 };
        Window=new() { Live=false, ["contentPane"]=new RuntimeObject { ["btn_Invite"]=Invite }, ["_inviteFriendIds"]=Selection };
        Manager=new() { ["_cachedInviteWindow"]=Window, ["currentPanel"]=new RuntimeObject { TypeName=match ? "MatchPanel" : "RoomWaitPanel", ["ui"]=Panel } };
        State=new() { ["InTeam"]=true, ["MatchStatus"]=1, ["TeamId"]=23L, ["Id"]=13L };
        Logic=new() { ["room"]=new RuntimeObject { ["curRoomInfo"]=State, ["IsInRoom"]=!match }, ["match"]=new RuntimeObject { ["matchData"]=State } };
    }
    static void Step(float t,float x=200,bool down=false,bool up=false,bool debug=false,bool esc=false,float y=46,bool cancel=false,bool hide=false) {
        Time.frameCount++; Time.unscaledTime=t;
        Input.Down=down; Input.Up=up; Input.Held=(down || Input.Held) && !up; Input.Escape=esc; DevMenu.Pick=debug;
        Input.mousePosition=new((Start.Get<float>("xMin")+x)*Zoom, Screen.height-(Start.Get<float>("yMin")+y)*Zoom);
        InviteGuardUi.Tick();
        if (Panel.ContainsKey("roomMaster")) _=GameUi.PointerPath(); // RoomCopy hover caches the Stage target.
        var target=GameUi.PointerPath();
        if (down) { pressed=target; Invite["_down"]=target==Invite; }
        if (up) {
            Invite["_down"]=false;
            Mouse["clickCancelled"]=cancel; Mouse["lastClickTime"]=cancel?0f:t;
            // LateUpdate keeps the original on-stage target, even just outside its painted edge.
            if (!cancel && pressed==Start) clicks++;
            if (!cancel && !esc && pressed==Invite && Window.Live && !Bridge(Invite).Get<bool>("_isLocking") && Selection.Get<int>("Count")>0) invites++;
            if (hide) Window.Live=false;
            pressed=null;
        }
        Assert(!Bridge(Start).Get<bool>("_isLocking") && Start.Get<bool>("touchable"),"native listener and keyboard path untouched");
    }
    static void Sent(bool delayed=false) {
        Window.Live=true; Step(1,down:true); Step(1.1f,up:true);
        Bridge(Invite)["_isLocking"]=true; Step(1.2f); Step(8); Bridge(Invite)["_isLocking"]=false;
        if (delayed) Step(8.9f);
        Assert(Cover!=null && GameUi.PointerPath()==Invite && Start.Children.Count==1,"armed below invite, no early decoration");
        Window.Live=false; Step(9);
    }
    internal static void Run() {
        foreach(var match in new[]{false,true}) {
            Setup(match); Sent();
            Assert(Blocking && Start.Children.Last()==Title && Start.Children.Count==2 && Cover.Get<float>("width")==410 && Cover.Get<float>("x")==Start.Get<float>("xMin"),"actual guard and native title");
            Assert(Cover.Get("relation0")==Start && Cover.Get("relation7")==Start,"follows native lobby repositioning");
            float lockX=SmoothShape.Closed.Get<float>("x");
            Assert(lockX==65 && Title.Get<float>("xMin")== (match?99:9) && Title.Get<float>("width")== (match?293:383),
                "long English title shrinks inside the button, clear of adjacent Exit Team");
            var heldTarget=Cover;
            Step(10,down:true); Step(10.05f,debug:true);
            Assert(DevMenu.Message=="busy" && SmoothShape.Closed.Get<float>("rotation")!=0,"press shakes only the lock");
            Step(11.99f,down:true); Assert(Blocking,"still locked");
            Step(12,up:true);
            Assert(!Blocking && !heldTarget.Get<bool>("touchable") && !Start.Children[0].Get<bool>("visible"),"3 seconds from close even with repeat clicks");
            Step(12.29f); Assert(clicks==0 && Cover==null && !heldTarget.Live && Start.Children.Single()==Title,"no released press sent to Start");
            Assert(Title.Get<float>("xMin")==9 && Title.Get<float>("width")==383,"native layout restored");
            Step(13,down:true); Step(13.1f,up:true); Assert(clicks==1,"new press works after timeout");
            Setup(match); Sent(); Step(12.1f,down:true); Step(12.2f,up:true);
            Assert(clicks==1,"first LateUpdate press after a stalled frame passes through");
            Setup(match); Sent(delayed:true); Assert(Blocking,"confirmed send survives a delayed hide");
            Setup(match); Window.Live=true; Step(1,down:true); Step(1.1f,up:true);
            Bridge(Invite)["_isLocking"]=true; Step(1.2f); InviteGuardUi.Clear();
            Step(1.3f,down:true); Step(1.4f,up:true);
            Bridge(Invite)["_isLocking"]=false; Window.Live=false; Step(1.5f);
            Assert(Cover==null && invites==1,"a retained send cannot arm a fresh guard after cleanup");
            Setup(match); Window.Live=true; Step(1,down:true); Window.Live=false; Step(1.1f,up:true);
            Assert(Cover==null,"dismissal before non-cancelled release lost the Invite target");
            Setup(match); Window.Live=true; Step(1,down:true); GameUi.Top=new(); Step(1.1f,up:true,hide:true); GameUi.Top=null; Step(1.2f);
            Assert(invites==1 && Blocking,"captured press can send across the Invite edge");
            Setup(match); Window.Live=true;
            if (match) { Step(1,-1,down:true); Step(1.1f,-1,up:true,hide:true); Step(1.2f,1); }
            else { Step(1,down:true,y:102); Step(1.1f,up:true,y:102,hide:true); Step(1.2f,y:100); }
            Assert(invites==1 && Cover==null,"moving onto Start after immediate closure must not lock");
            Setup(match); Window.Live=true; Step(1,down:true); Step(1.1f,up:true,hide:true); Step(1.2f,esc:true);
            Assert(Blocking,"Escape after the completed click does not cancel a visible lobby guard");
            Setup(match); Window.Live=true; Step(1,down:true,up:true,hide:true); Step(1.02f);
            Assert(invites==1 && Blocking,"press and release in the same frame");
            Setup(match); Window.Live=true; Step(1,down:true); Step(1.1f,up:true);
            Bridge(Invite)["_isLocking"]=true; Step(1.15f); Bridge(Invite)["_isLocking"]=false; Window.Live=false; Step(5.2f);
            Assert(Cover==null,"no fresh lock after the entire interval elapsed between samples");
            Setup(match); Window.Live=true; Step(1,down:true); Step(1.1f,up:true,cancel:true); Window.Live=false; Step(1.2f);
            Assert(Cover==null,"cancelled click before dismissal");
            Setup(match); Window.Live=true; Step(1,down:true); Window.Live=false; Step(1.1f,up:true,cancel:true);
            Assert(Cover==null,"dismissal on cancelled release");
            Setup(match); Window.Live=true; Step(1,down:true); Step(1.1f,up:true); Mouse["lastClickTime"]=.5f; Window.Live=false; Step(1.2f);
            Assert(Cover==null,"stale click cannot arm a dismissal");
            Setup(match); Window.Live=true; Step(1,down:true); Step(1.1f,up:true); Mouse["lastClickButton"]=1; Window.Live=false; Step(1.2f);
            Assert(Cover==null,"right click cannot arm a dismissal");
            Setup(match); Window.Live=true; Step(1,down:true); Step(1.04f); Step(1.08f); Step(1.25f,up:true,hide:true); Step(1.5f);
            Assert(Blocking,"fast send hides after release tick"); Step(4.24f); Assert(Blocking,"still protected after a frame gap");
            Step(4.25f); Assert(!Blocking,"first hidden frame does not restart the three seconds");
            Setup(match); Window.Live=true; Step(1,down:true); Step(1.25f,up:true,hide:true); Step(5);
            Assert(Cover==null,"expired quick response never flashes or extends the lock");
            Setup(match); Sent(); Step(9.2f,409); Assert(Blocking,"outside paint inside full button");
            Step(9.3f,410); Assert(!Blocking,"right edge excluded");
            Step(9.4f,100); Assert(!Blocking,"no relock on return");
            Setup(match); Sent(); Step(9.5f,down:true); Step(9.6f,y:101); Step(10); Step(11,up:true);
            Assert(!Blocking && clicks==0,"holding through removal cannot start the game");
            Setup(match); Sent(); Step(9.2f,y:-1); Step(9.24f,down:true); Step(9.26f,up:true);
            Assert(!Blocking && clicks==1,"exit animation passes a fresh press");
            Setup(match); Assert(InviteGuardUi.CanTest(),"debug eligible");
            Step(1,-1,debug:true); Assert(!Blocking,"pointer required");
            Step(2,debug:true); Assert(Blocking && invites==0 && Plugin.Diagnostics.Lines.Last().Contains("source=debug"),"debug starts real guard");
            Step(4.99f,down:true); Assert(Blocking,"debug protects real button");
            Step(5); Assert(!Blocking,"same timeout");
            GameUi.Top=new(); Step(5.1f,debug:true); GameUi.Top=null; Assert(!Blocking,"no obscured re-trigger during exit");
            Setup(match); GameUi.Top=new(); Step(1,debug:true); Assert(!Blocking,"obscured debug button");
            Setup(match); Sent(); GameUi.Other=new(); Step(10); Assert(Cover==null,"another dialog");
            Setup(match); Sent(); Window.Live=true; Step(10); Assert(Cover==null,"invite window reopened");
            Setup(match); Sent(); Start.Live=false; Step(10); Assert(Cover==null,"screen left");
            Setup(match); Sent(); Title["width"]=233f; Title["xMin"]=31f; InviteGuardUi.Clear();
            Assert(Title.Get<float>("width")==233 && Title.Get<float>("xMin")==31,"keep later native layout");
            Setup(match); Sent(); Title["xMin"]=31f; InviteGuardUi.Clear();
            Assert(Title.Get<float>("width")==383 && Title.Get<float>("xMin")==31,"preserve a native move across anchored width restore");
            Setup(match); Sent(); Title["xMin"]=MathF.BitIncrement(Title.Get<float>("xMin")); InviteGuardUi.Clear();
            Assert(MathF.Abs(Title.Get<float>("xMin")-9)<.001f,"pivot rounding does not leave the title offset");
            Setup(match); Sent(); Role["selectedIndex"]=match?1:0; Step(10); Assert(Cover==null,"role changed");
            Setup(match); Sent(); State[match?"TeamId":"Id"]=15L; Step(10); Assert(Cover==null,"lobby replaced");
            Setup(match); Sent(); Plugin.InviteGuard.Value=false; Step(10); Assert(Cover==null && !InviteGuardUi.CanTest(),"off");
            Setup(match); Sent(); InviteGuardUi.Clear(); Assert(Cover==null && Start.Children.Count==1 && Title.Get<float>("xMin")==9 && Title.Get<float>("width")==383,"PvP cleanup");
            Setup(match); Start["grayed"]=true; Step(1,debug:true); Assert(!Blocking && !InviteGuardUi.CanTest(),"unavailable");
            Setup(match); Window.Live=true; GameUi.Top=new(); Step(1,down:true); Step(2,up:true); Window.Live=false; Step(3); Assert(!Blocking,"ordinary close");
            Setup(match); Window.Live=true; Step(1,down:true); GameUi.Top=new(); Step(2,up:true,cancel:true); Window.Live=false; Step(3); Assert(!Blocking,"cancelled drag outside Invite");
            Setup(match); Window.Live=true; Step(1,down:true); Invite["_down"]=false; GameUi.Top=new(); Step(1.1f,up:true);
            Assert(Cover==null,"rejected release disarms immediately"); Step(1.2f,down:true); Step(1.3f,up:true,hide:true);
            GameUi.Top=null; Assert(Cover==null,"dismissal on following click is not an invite");
            Setup(match); Window.Live=true; Step(1,down:true); Step(1.1f,up:true,cancel:true);
            Step(1.2f,down:true); Step(1.3f,up:true,hide:true); Step(1.4f);
            Assert(invites==1 && Blocking,"a new Invite press after cancellation arms again");
            Setup(match); Window.Live=true; Selection["Count"]=0; Step(1,down:true); Step(2,up:true); Window.Live=false; Step(3); Assert(!Blocking,"empty send");
            Setup(match); Window.Live=true; Step(1,down:true); Step(2,up:true,esc:true); Window.Live=false; Step(3); Assert(!Blocking,"Escape");
            Setup(match); Window.Live=true; Step(1,down:true); Step(2,up:true); Step(3); Window.Live=false; Step(4); Assert(!Blocking,"no delayed false positive");
            Setup(match); Window.Live=true; Step(1,down:true); Step(2,up:true); Window.Live=false; Step(3,-1); Step(4); Assert(!Blocking,"outside at close");
        }
        Setup(false); ModUi.IsOpen=true; Step(1,debug:true); ModUi.IsOpen=false; Assert(!Blocking,"settings open");
        PvpSafety.Suspended=true; Assert(!InviteGuardUi.CanTest(),"no PvP debug item"); PvpSafety.Suspended=false;
        Setup(true); Sent(); State["MatchStatus"]=2; Step(10); Assert(!Blocking && !InviteGuardUi.CanTest(),"never block cancel");
        Setup(false); Bridge(Start)["_isLocking"]=true; Assert(!InviteGuardUi.CanTest() && Bridge(Start).Get<bool>("_isLocking"),"native lock preserved");
    }
}
}
