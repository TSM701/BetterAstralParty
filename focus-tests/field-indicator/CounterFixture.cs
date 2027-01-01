#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;

namespace UnityEngine {
    public readonly record struct Vector2(float x, float y) { public float sqrMagnitude => x*x+y*y; public static Vector2 up=>new(0,1); public static Vector2 operator -(Vector2 a,Vector2 b)=>new(a.x-b.x,a.y-b.y); public static Vector2 operator *(Vector2 a,float d)=>new(a.x*d,a.y*d); }
    public sealed class Camera { public Camera(IntPtr pointer)=>throw new Exception("Unexpected field camera in counter fixture"); public bool enabled=>false; public Vector3 WorldToScreenPoint(Vector3 point)=>point; }
    public static class Screen { public static int height=>throw new Exception("Unexpected screen read in counter fixture"); }
    public readonly record struct Vector3(float x,float y,float z) { public static Vector3 zero=>default; }
    public readonly record struct Color(float r,float g,float b) { public static Color HSVToRGB(float h,float s,float v)=>new(h,s,v);public static Color clear=>default;public static Color white=>new(1,1,1); }
    public readonly record struct Color32(byte r,byte g,byte b,byte a) { public static implicit operator Color(Color32 c)=>new(c.r/255f,c.g/255f,c.b/255f); }
    public static class Time { public static float unscaledTime, deltaTime = 1f / 60f; }
    public static class Application { public static bool isFocused=true; }
    public static class Input { public static bool Down,Up,Held; public static Vector3 mousePosition; public static bool GetMouseButtonDown(int b)=>b==0&&Down; public static bool GetMouseButtonUp(int b)=>b==0&&Up; public static bool GetMouseButton(int b)=>b==0&&Held; }
}
namespace FieldCounterTest {
using UnityEngine;
internal enum TextureFormat { RGBA32 }
internal enum RenderTextureFormat { ARGB32 }
internal enum RenderTextureReadWrite { sRGB }
internal record Texture(IntPtr pointer);
internal readonly record struct Rect(float x,float y,float width,float height);
internal record RenderTexture(int w,int h,int z,RenderTextureFormat mode,RenderTextureReadWrite rw) {
    internal static int RestoreFailures;
    internal static bool ReleaseFails;
    private static RenderTexture? current;
    internal static RenderTexture? active {
        get=>current;
        set {
            if(value?.w!=64 && RestoreFailures>0){RestoreFailures--;throw new InvalidOperationException("restore");}
            current=value;
        }
    }
    internal static int Live;
    internal static RenderTexture GetTemporary(int w,int h,int z,RenderTextureFormat mode,RenderTextureReadWrite rw)
    { Live++;return new(w,h,z,mode,rw); }
    internal static void ReleaseTemporary(RenderTexture target) {
        if(ReleaseFails)throw new InvalidOperationException("release");
        Live--;
    }
}
internal static class Graphics {
    internal static void Blit(Texture texture,RenderTexture target,Vector2 scale,Vector2 offset)=>RenderTexture.active=target;
}
internal static class SystemInfo { internal static bool supportsAsyncGPUReadback=>true; }
internal static class AsyncGPUReadback {
    internal static int Requests;
    internal static bool ThrowAfterSubmit;
    internal static AsyncGPUReadbackRequest Request(RenderTexture target,int level,TextureFormat format,object? callback) {
        Requests++;
        if(ThrowAfterSubmit)throw new InvalidOperationException("submit");
        return new();
    }
}
internal struct AsyncGPUReadbackRequest {
    internal static bool Expired;
    internal static bool Busy;
    internal static bool StatusError;
    internal static int Polls;
    internal bool done { get { Polls++;return StatusError?throw new InvalidOperationException("status"):!Busy; } }
    internal static bool ErrorQueryThrows;
    internal bool hasError=>ErrorQueryThrows?throw new InvalidOperationException("status"):Expired;
    internal int layerDataSize=>16384;
    internal IntPtr GetDataRaw(int index)=>Expired?throw new Exception("Expired read"):(IntPtr)1;
}
internal static class Marshal {
    internal static void Copy(IntPtr pointer,byte[] bytes,int start,int length) {bytes[1]=255;bytes[3]=255;}
}
internal sealed class BuffArt(RuntimeObject loader) {
    internal void Show(string key)=>loader.Set("url",key);
    internal void Tick(){}
    internal static void Settle(){}
}
__PRODUCTION__

internal static partial class FieldMonsterSkills
{
    internal static void CheckRounds(Action<bool,string> check)
    {
        var a=new Skill(71,2,1,2);
        var b=new Skill(72,3,3,4);
        var owner=World.Player(5,false);
        var original=owner.Field("player")!;
        var m=new Monster(original.Pointer,new RuntimeObject("Hero"),7,71,new(){a,b});
        var cds=new RuntimeObject("Map"){Data={{"71",RuntimeObject.Box(2)},{"72",RuntimeObject.Box(3)}}};
        m.Snapshot(cds,4);
        check(a.Left(4)==2 && b.Left(4)==3 && a.Left(5)==1 && b.Left(6)==1,"Independent remaining rounds in atlas order");
        check(a.Left(7)==0 && b.Left(8)==0,"Ready stays zero");
        cds.Data.Remove("72");
        m.Snapshot(cds,6);
        check(a.Left(6)==2 && b.Left(6)==0,"Same-value recast and omitted entry clears the old countdown");
        cds.Data["71"]=RuntimeObject.Box(1);
        m.Snapshot(cds,2);
        check(a.Left(2)==1 && b.Left(2)==0,"Earlier snapshot replaces later expiry");
        cds.Data["71"]=RuntimeObject.Box(3);
        m.Snapshot(cds,2);
        check(a.Total==3 && a.Left(2)==3,"Older replay can exceed the current table");

        original.Data["Hero"]=m.Hero;
        m.Hero.Data["HeroId"]=7;
        Monsters[5]=m;
        _battle=new RuntimeObject("Battle");
        _room=new RuntimeObject("Room"){Data={{"Round",10}}};
        var action=new RuntimeObject("SkillRecord"){Data={{"UseSkill",true},{"SkillId",72},{"PlayerId",5L},{"SkillCds",cds}}};
        var bytes=new RuntimeObject("SkillRecord"){Data={{"Length",55},{"Parsed",action}}};
        var buffer=new RuntimeObject("SkillRecord"){Data={{"readerIndex",35},{"byteLen",RuntimeObject.Box(55)},{"data",bytes}}};
        var msg=new RuntimeObject("SkillRecord"){Data={{"CMDID",5056},{"errId",0},{"PARAM",buffer},{"frame",new RuntimeObject("SkillRecord"){Data={{"LENGTH",RuntimeObject.Box(20)}}}}}};
        _queue=new RuntimeObject("List");_queue.Children.Add(msg);_queue.Children.Add(new RuntimeObject("NeverRead"));
        Observe();
        check(bytes.Opens==0,"A pending action has no effect");
        buffer.Data["readerIndex"]=55;cds.Data["72"]=RuntimeObject.Box(3);Observe();
        check(bytes.Opens==1 && a.Left(10)==3 && b.Left(10)==3,"Consumed cast refreshes both entries");
        _room.Data["Round"]=11;Observe();
        check(bytes.Opens==1 && b.Left(11)==2,"A lingering presentation does not restart the countdown");
        Presented(5056,bytes,35,21);Presented(5056,bytes,1,20);
        check(bytes.Opens==1,"Malformed ranges never reach the parser");
        _replay=new RuntimeObject("SkillRecord"){Data={{"CurrentFrameIndex",0}}};
        owner.Get("Property")!.Data["activeSkillCD"]=new RuntimeObject("NeverRead");
        _frames=new RuntimeObject("List");
        _frames.Children.Add(new RuntimeObject("SkillRecord"){Data={{"CmdId",5056},{"Payload",bytes},{"PayloadLength",55}}});
        _frames.Children.Add(new RuntimeObject("NeverRead"));
        _round=12;Observe();
        check(bytes.Opens==1,"No replay lookahead");
        _replay.Data["CurrentFrameIndex"]=1;Observe();
        check(bytes.Opens==2 && b.Left(12)==3,"Completed replay frame resets an identical value");
        RuntimeObject Round(int n)=>new("SkillRecord"){Data={{"CmdId",1015},{"PayloadLength",55},
            {"Payload",new RuntimeObject("SkillRecord"){Data={{"Length",55},{"Parsed",new RuntimeObject("SkillRecord"){Data={{"Round",n}}}}}}}}};
        _frames.Children.InsertRange(1,new[]{Round(15),_frames.Children[0],Round(16)});
        _room.Data["Round"]=16;
        _replay.Data["CurrentFrameIndex"]=4;Observe();
        check(_round==16 && b.Left(16)==2,"Batch of replay frames uses each round boundary in sequence");
        owner.Get("Property")!.Data.Remove("activeSkillCD");
        var replacement=new RuntimeObject("SkillRecord"){Data={{"HeroId",7},{"SkillCds",new RuntimeObject("Map"){Data={{"72",RuntimeObject.Box(2)}}}}}};
        var slot=new RuntimeObject("RoomPlayer"){Data={{"Id",5L},{"Hero",replacement}}};
        var row=new RuntimeObject("SkillRecord"){Data={{"Index",0},{"PveActiveSkill",71},
            {"PveActiveSkillExtra",new RuntimeObject("List"){Children={RuntimeObject.Box(72)}}}}};
        var info=new RuntimeObject("SkillRecord"){Data={{"ActiveSkill",0},{"CharacterMap",RuntimeObject.Box("FutureBoss")},{"MonsterAttributeConfigure",new RuntimeObject("SkillRecord"){
            Data={{"MonsterAttributeConfigureItems",new RuntimeObject("List"){Children={row}}}}}}}};
        RuntimeObject Table(RuntimeObject map)=>new("SkillRecord"){Data={{"InfoDict",map}}};
        RuntimeObject Config(int total)=>new("SkillRecord"){Data={{"IsShow",true},{"SkillType",1},{"Round",total},{"NameID",1},{"DescID",2}}};
        _config=(IntPtr)4;
        World.Tables["get_Monster"]=Table(new RuntimeObject("Map"){Data={{"7",info}}});
        World.Tables["get_Skill"]=Table(new RuntimeObject("Map"){Data={{"71",Config(2)},{"72",Config(3)}}});
        World.Tables["get_STRSkill"]=new RuntimeObject("Texts"){Data={{"LocalDict",new RuntimeObject("Map"){Data={{"1",true},{"2",true},{"3",true},{"4",true}}}}}};
        var frames=_frames;
        var w=new World();
        var room=w.Logic.Get("room")!.Get("curRoomInfo")!;
        room.Data["Monsters"]=new RuntimeObject("List"){Children={slot}};
        World.Owners[5]=owner;
        owner.Data["player"]=slot;
        var session=new RuntimeObject("SkillRecord"){Data={{"IsReplay",true},{"CurrentPackage",new RuntimeObject("SkillRecord"){Data={{"Frames",frames}}}}}};
        w.Logic.Data["replay"]=new RuntimeObject("SkillRecord"){Data={{"Session",session}}};
        void Seek(int start,int index,int round)
        {
            w.Info.Data["Round"]=13;room.Data["Round"]=round;
            session.Data["CurrentPlayer"]=new RuntimeObject("SkillRecord"){Data={{"CurrentFrameIndex",index},{"TotalFrameCount",frames.Children.Count-start}}};
            Time.unscaledTime+=.25f;Tick();
        }
        Seek(1,4,16);
        check(_frame==4 && _round==16 && Monsters[5].Skills[1].Left(16)==2,
            "Replacement player's first poll after a secondary cast catches up from turn start");
        Seek(1,1,13);
        var rebuilt=Monsters[5].Skills;
        check(_frame==1 && _round==13 && rebuilt[0].Left(_round)==0 && rebuilt[1].Left(_round)==2,
            "Backward seek recovers the previous secondary cast from the rebuilt room snapshot");
        var spawn=new RuntimeObject("SkillRecord"){Data={{"IsHide",false},{"Monster",slot}}};
        frames.Children[2]=new RuntimeObject("SkillRecord"){Data={{"CmdId",1018},{"PayloadLength",55},
            {"Payload",new RuntimeObject("SkillRecord"){Data={{"Length",55},{"Parsed",spawn}}}}}};
        Seek(1,4,16);
        check(Monsters[5].Skills[1].Left(16)==1,"A spawn at round 15 during replay catch-up starts at 15, not 13");
        var roster=room.Field("Monsters")!;
        roster.Children.Clear();
        roster.Children.Add(new RuntimeObject("RoomPlayer"){Data={{"Id",6L},{"Hero",replacement}}});
        roster.Data["_version"]=3;
        CaptureRoster();
        var stale=World.Plate("Attr",owner);stale.Field("txt_Number")!.Visible=false;
        Show(stale,owner);Sweep();Presented(5056,bytes,0,55);
        check(Monsters.Count==1 && Monsters.ContainsKey(6) && Bars.Count==0,"Equal-size roster change rejects a departed owner's stale UI and action");
        roster.Children[0]=new RuntimeObject("RoomPlayer"){Data={{"Id",5L},{"Hero",replacement}}};
        roster.Data["_version"]=4;
        CaptureRoster();
        _round=20;
        action.Data["Cause"]=new RuntimeObject("SkillRecord"){Data={{"S",1},{"Id",72L}}};
        Show(stale,owner);Sweep();Presented(1040,bytes,0,55);
        check(Monsters[5].Owner==roster.Children[0].Pointer && Monsters[5].Skills[1].Left(20)==0 && Bars.Count==0,
              "A stale battle owner and plate cannot restart the replacement's skill with the same IDs");
        roster.Children[0]=slot;
        roster.Data["_version"]=5;
        w.Logic.Data["replay"]=null;
        var nativePlate=w.Add("Attr",owner);
        nativePlate.Field("txt_Number")!.Visible=false;
        w.Players.Children.Add(World.Player(8,false,1));
        Input.mousePosition=new Vector3(17,7,0);
        Clear(true);
        room.Data["Round"]=13;
        foreach(var (players,clocks) in new[]{(true,true),(false,true),(false,false),(true,false),(true,true)})
        {
            Plugin.PlayerIndicators.Value=players;
            Plugin.MonsterSkills.Value=clocks;
            nativePlate.OwnerReads=0;
            Time.unscaledTime+=.25f;
            PlayerIndicatorUi.Tick();
            check(PlayerIndicatorUi.ActivePlateCount==(players?1:0) && Bars.ContainsKey(nativePlate.Pointer)==clocks,
                $"Player plates and monster clocks toggle separately: {players}/{clocks}");
            check(!nativePlate.Disposed && (_active!=null)==clocks, "Hover follows only the clocks and preserves the native plate");
            check(nativePlate.OwnerReads==(players||clocks?1:0), "Read a native plate at most once per combined scan");
            if (clocks && !players)
            {
                var existing=Bars[nativePlate.Pointer];
                w.AttrParent.Children.Remove(nativePlate);
                FieldMonsterPlates.Adopted.Add(nativePlate);
                FieldIndicatorOpacity.Hidden=true;
                Time.unscaledTime+=.25f;PlayerIndicatorUi.Tick();
                check(_active==null && nativePlate.OwnerReads==1,"Hidden plates skip the scan and lose hover");
                FieldIndicatorOpacity.Hidden=false;
                Time.unscaledTime+=.25f;PlayerIndicatorUi.Tick();
                check(Bars[nativePlate.Pointer]==existing && nativePlate.OwnerReads==2 && _active==existing,
                    "The zoom layer reuses the same clocks with player indicators off");
                FieldMonsterPlates.Adopted.Clear();
                w.AttrParent.Children.Add(nativePlate);
            }
        }
        var counter=owner.Get("Property")!.Field("Counter")!;
        counter.Data["Value"]=true;
        Time.unscaledTime+=.25f;PlayerIndicatorUi.Tick();
        var badge=nativePlate.Children.Single(c=>c.Kind=="Icon" && c.Visible);
        var noOwner=new InvalidOperationException("Game UI call failed: get_PlayerData");
        nativePlate.Data["PlayerData"]=noOwner;
        Time.unscaledTime+=.25f;PlayerIndicatorUi.Tick();
        check(Bars.Count==0 && _active==null && badge.Disposed && PlayerIndicatorUi.ActivePlateCount==1,
            "A lost native owner drops only its clock, badge and hover");
        Plugin.PlayerIndicators.Value=false;
        Plugin.Diagnostics.IsRecording=true;
        for(var i=0;i<5;i++){Time.unscaledTime+=.25f;PlayerIndicatorUi.Tick();}
        check(Plugin.Diagnostics.OwnerErrors==2,"At most one owner error per second");
        Plugin.Diagnostics.IsRecording=false;
        Plugin.PlayerIndicators.Value=true;
        nativePlate.Data["PlayerData"]=owner;
        Time.unscaledTime+=.25f;PlayerIndicatorUi.Tick();
        check(_active==Bars[nativePlate.Pointer] && nativePlate.Children.Any(c=>c.Kind=="Icon" && c.Visible),
            "A native owner recovers its badge and clock on the next scan");
        counter.Data["Value"]=false;
        var other=World.Player(9,true);
        other.Get("Property")!.Field("Counter")!.Data["Value"]=null;
        var broken=w.Add("Attr",other);
        nativePlate.Data["PlayerData"]=noOwner;
        var dated=Monsters[5];
        try { Time.unscaledTime+=.25f;PlayerIndicatorUi.Tick();throw new Exception("Counter fixture did not fail"); }
        catch(Exception ex) when(ex.InnerException?.Message=="Strict typed getter Reactive.Value/Boolean") { }
        check(_active==null && Bars.Count==0 && Monsters[5]==dated,"An interrupted sweep clears stale tips but keeps cooldown dates");
        w.AttrParent.Children.Remove(broken);
        nativePlate.Data["PlayerData"]=owner;
        var battle=w.Logic.Get("battle")!;
        battle.Data["PlayerDatas"]=null;
        foreach(var players in new[]{false,true})
        {
            Clear(false);
            w.AttrParent.Children.Remove(nativePlate);
            nativePlate=w.Add("Attr",owner);
            nativePlate.Field("txt_Number")!.Visible=false;
            Plugin.PlayerIndicators.Value=players;
            Time.unscaledTime+=.25f;PlayerIndicatorUi.Tick();
            check(_active==Bars[nativePlate.Pointer] && PlayerIndicatorUi.ActivePlateCount==0, "Missing player list must not prevent new monster clocks");
        }
        var originalBar=Bars[nativePlate.Pointer];
        battle.Data["PlayerDatas"]=w.Players;
        w.Players.Children[0].Data["characterType"]=null;
        room.Data["Round"]=14;
        try { Time.unscaledTime+=.25f;PlayerIndicatorUi.Tick();throw new Exception("Player fixture did not fail"); }
        catch(Exception ex) when(ex.InnerException?.Message=="Strict typed getter Player.characterType/Int32") { }
        w.Players.Children.Clear();
        Plugin.PlayerIndicators.Value=false;
        room.Data["Round"]=15;
        Time.unscaledTime+=.25f;PlayerIndicatorUi.Tick();
        check(_active==originalBar && Monsters[5].Skills[1].Left(_round)==0, "A player failure preserves the active tip and original cooldown expiry");
        Plugin.PlayerIndicators.Value=true;
        w.AttrParent.Children.Remove(nativePlate);
        foreach(var missingRoot in new[]{false,true})
        {
            Clear(true);
            Plugin.MonsterSkills.Value=missingRoot;GameUi.Root=missingRoot?null:w.Root;
            for(int r=13;r<=16;r++)
            {
                room.Data["Round"]=r;Time.unscaledTime+=.25f;PlayerIndicatorUi.Tick();
                check(Monsters[5].Skills[1].Left(_round)==Math.Max(0,15-r),"Hidden display still dates spawns at their first round");
            }
            Plugin.MonsterSkills.Value=true;GameUi.Root=w.Root;Time.unscaledTime+=.25f;PlayerIndicatorUi.Tick();
            check(Monsters[5].Skills[1].Left(_round)==0,"Reopening cannot restart an expired cooldown");
        }
        owner.Data["player"]=original;
        roster.Children[0]=original;
        Monsters[5]=m;
        _round=20;
        Presented(1040,bytes,0,55);
        check(b.Left(20)==3 && a.Left(20)==0,"Instant secondary skill recovered from its displayed effect");
        PlayerIndicatorUi.Clear("setting-off");
        check(Monsters[5]==m && b.Left(21)==2,"Turning the display off preserves active cooldowns");
        CheckHover(owner,check);
        var property=owner.Get("Property")!;
        var native=new RuntimeObject("Reactive"){Data={{"Value",1}}};
        property.Data["activeSkillCD"]=native;
        cds.Data.Remove("71");
        cds.Data["72"]=RuntimeObject.Box(2);
        action.Data["SkillId"]=73;
        Presented(5056,bytes,0,55);
        check(b.Left(20)==2 && m.Skills.Count==2,"An undisplayed cast still updates the full map without adding a clock");
        Show(stale,owner);
        check(a.Left(20)==0,"An unchanged native primary cannot override the cast map");
        PlayerIndicatorUi.Clear("setting-off");
        _round=21;
        Show(stale,owner);
        check(a.Left(21)==0 && b.Left(21)==1,"Reopening cannot replay a stale native primary");
        native.Data["Value"]=2;
        Show(stale,owner);
        check(a.Left(21)==2,"A new native primary value still recovers an instant cast");
        _round=23;
        native.Data["Value"]=0;
        Show(stale,owner);
        native.Data["Value"]=2;
        Presented(1040,bytes,0,55);
        Show(stale,owner);
        check(a.Left(23)==2 && b.Left(23)==3,"A secondary effect cannot swallow a new primary cooldown");
        _round=25;
        native.Data["Value"]=1;
        action.Get("Cause")!.Data["Id"]=71L;
        Presented(1040,bytes,0,55);
        Show(stale,owner);
        check(a.Left(25)==1 && a.Total==3,"The primary effect respects a changed native value shorter than the total");
        _round=26;
        native.Data["Value"]=0;
        Show(stale,owner);
        PlayerIndicatorUi.Clear("setting-off");
        native.Data["Value"]=2;
        _round=28;
        Show(stale,owner);
        check(a.Left(28)==0,"Reopening cannot date an unobserved native change from the current round");
        native.Data["Value"]=0;
        Show(stale,owner);
        PlayerIndicatorUi.Clear("setting-off");
        native.Data["Value"]=2;
        _round=30;
        action.Get("Cause")!.Data["Id"]=72L;
        Presented(1040,bytes,0,55);
        Show(stale,owner);Sweep();
        check(a.Left(30)==0 && b.Left(30)==3,"A hidden primary change cannot inherit a secondary effect's round");
        native.Data["Value"]=0;
        Show(stale,owner);Sweep();
        var retained=Bars[stale.Pointer];
        FieldIndicatorOpacity.Hidden=true;Hide();
        native.Data["Value"]=2;
        _round=32;
        FieldIndicatorOpacity.Hidden=false;
        Show(stale,owner);Sweep();
        check(a.Left(32)==0 && b.Left(32)==1 && Bars[stale.Pointer]==retained,"Zoom restores the same bar without restarting an old primary");
        PlayerIndicatorUi.Clear("setting-off");
        property.Data.Remove("activeSkillCD");
        Show(stale,owner);Sweep();
        native.Data["Value"]=1;
        property.Data["activeSkillCD"]=native;
        Show(stale,owner);Sweep();
        check(a.Left(32)==0,"A late first native sample still has no cast date");
        _replay=new RuntimeObject("SkillRecord"){Data={{"CurrentFrameIndex",1}}};
        _frame=0;
        _frames=new RuntimeObject("List");
        _frames.Children.Add(new RuntimeObject("SkillRecord"){Data={{"CmdId",1040},{"Payload",bytes},{"PayloadLength",55}}});
        var reads=bytes.Opens;
        native.Data["Value"]=2;
        Observe();
        Show(stale,owner);
        check(_frame==1 && bytes.Opens==reads && a.Left(32)==0,"Replays ignore live effects and conflicting primary values");
        PlayerIndicatorUi.Clear("pvp-safety");
        check(Monsters.Count==0 && Bars.Count==0 && _active==null && _room==null,"PvP clears both data and UI");
        Clear(true);
    }

    private static void CheckHover(RuntimeObject owner,Action<bool,string> check)
    {
        GameUi.Root=new RuntimeObject("Parent"){Data={{"width",1280f},{"height",720f}}};
        _config=(IntPtr)4;
        var plate=World.Plate("Attr",owner);plate.Field("txt_Number")!.Visible=false;
        Show(plate,owner);Sweep();
        var bar=Bars[plate.Pointer];
        check(bar.Position==(124f,19f),"Eight after the name with no serial");
        plate.Data["txt_Number"]=new RuntimeObject("Anchor"){Data={{"xMin",127f},{"width",25f}}};
        Show(plate,owner);Sweep();
        check(bar.Position==(160f,19f),"Eight after a visible serial");
        check(bar.Labels.Length==2 && (string)bar.Labels[1].Data["text"]! =="[color=#7FFD37]3[/color]/3","Two clocks, second skill active");
        var start=_round;
        var second=bar.Owner.Skills[1];
        second.UpdateCooldown(start,12);
        _round=start+2;Show(plate,owner);Sweep();
        check(bar.Labels[1].Data["text"] is "[color=#7FFD37]10[/color]/12" && bar.Labels[1].Data["autoSize"] is 3
            && bar.Labels[0].Data["autoSize"] is 0,"Only a multi-digit replay cooldown can shrink");
        var fresh=World.Plate("Attr",owner);fresh.Field("txt_Number")!.Visible=false;
        Show(fresh,owner);
        check(Bars[fresh.Pointer].Labels[1].Data["autoSize"] is 3,"A new plate can start with a two-digit cooldown");
        second.Total=3;second.UpdateCooldown(start,3);
        foreach(var left in new[]{3,2,1,0})
        {
            _round=start+3-left;
            Show(plate,owner);Sweep();
            check(bar.Labels[1].Data["text"] is string text && text==$"[color=#7FFD37]{left}[/color]/3"
                && bar.Labels.All(label=>label.Data.GetValueOrDefault("scale") is .8f && label.Data["size"] is (45f,35f)
                    && label.Data["verticalAlign"] is 1 && label.Data["autoSize"] is 0),
                "Both clocks keep one centered 36 by 28 footprint throughout the countdown");
        }
        _round=start;Show(plate,owner);Sweep();
        var writes=bar.Root.Writes+bar.Labels.Sum(x=>x.Writes);
        for(int i=0;i<100;i++){Show(plate,owner);Sweep();}
        check(writes==bar.Root.Writes+bar.Labels.Sum(x=>x.Writes),"Idle scans leave native geometry and text alone");
        var overlapping=World.Plate("Attr",owner);overlapping.Field("txt_Number")!.Visible=false;
        Show(overlapping,owner);Show(plate,owner);Sweep();
        Bars[overlapping.Pointer].Root.Data["offset"]=20f;
        void Point(float x){Input.mousePosition=new Vector3(x,7,0);Time.unscaledTime+=.25f;FieldMonsterTint.Poll();Hover();}
        Point(17);Point(17);
        check(_active==bar && _shown==0 && _body!.Data["text"] is "2" && _height==112 && _body.Data["reset"] is true,"Half-scale hit and selected description");
        check(_tip!.Data["sortingOrder"] is 28000 && _body!.Data["template"] is "BuffDescription" && !_body.Data.ContainsKey("color"),
            "Use the native description format above field arrows and below settings");
        check(_titles[0].Data["dark"] is false && _titles[1].Data["dark"] is true, "Title formats match their backgrounds");
        bool PlainTitles()=>_titles.All(t=>t.Data.GetValueOrDefault("plain") is true);
        check(PlainTitles(),"Both titles open without the button outline");
        check(bar.Root.Data["touchable"] is false && _tip!.Data["touchable"] is false && _ring!.Data["touchable"] is false,"No input capture");
        int TipWrites()=>_tip!.Writes+_ring!.Writes+_highlight!.Writes+_body!.Writes+_titles.Sum(t=>t.Writes);
        var idle=TipWrites();
        for(int i=0;i<100;i++) Point(17);
        check(TipWrites()==idle,"Settled hover does not rewrite position, opacity, styles or text");
        bar.Root.Data["origin"]=450f;
        Point(17);
        check(TipWrites()==idle+1,"Moving plate repositions only the tooltip");
        Point(50);Point(50);
        check(_active==bar && _shown==1 && _body!.Data["text"] is "4" && _height==162 && _body.Data["reset"] is false,"Nearest clock switches text and height without losing font history");
        check(_titles[0].Data["dark"] is true && _titles[1].Data["dark"] is false && _titles.All(t=>!t.Data.ContainsKey("color")),
            "Switching clocks swaps native title styles without overriding their fill");
        check(PlainTitles(),"Switching clocks strips both new button outlines");
        Point(17);Point(17);
        check(PlainTitles(),"Returning to the first clock keeps both titles plain");
        check(_shown==0 && _height==112 && _body!.Data["reset"] is false, "Returning to a shorter description restores its height");
        check(_titles.All(t=>t.Data["scale"] is float scale && scale==167f/200) && FieldMonsterTint.Known("FutureBoss")
            && RenderTexture.active==null,"Both titles fit the longer one and a new portrait restores the render target");
        check(FieldMonsterTint.Hue(new byte[]{255,0,0,199,255,255,255,255,32,0,0,255,0,255,255,255})==180
            && FieldMonsterTint.Hue(new byte[]{200,200,200,255})<0,"Ignore transparent, gray and dark pixels");
        RuntimeObject Art(string field,string key)=>new("SkillRecord"){Data={{"InfoDict",new RuntimeObject("Map"){
            Data={{"91",new RuntimeObject("SkillRecord"){Data={{field,RuntimeObject.Box(key)}}}}}}}}};
        World.Tables["get_Buff"]=Art("Icon","FutureBuff");
        World.Tables["get_Card"]=Art("Image","Missing");
        const string buff="[url=Buff:91][color=#FFB425]개조[/color][/url]";
        const string card="[url=Card:91][color=#FFB425]Incriminating Evidence[/color][/url]";
        var count=AsyncGPUReadback.Requests;
        PrepareArt(buff+"가 없으면 "+buff+"를 적용합니다.",7,0);
        FinishArt(0);FieldMonsterTint.Poll();FinishArt(.1f);
        check(!_loading && Terms.Count==2 && Terms.All(t=>t.Loaded && t.Root!.Data["rotation"] is -9f)
            && AsyncGPUReadback.Requests==count+1 && _sheet!.Children.Count(c=>c.Data.GetValueOrDefault("text") is "개조")==2,
            "Repeats use two stickers and labels, one readback, and no particle in the linked text");
        var prior=_sheet!;
        PrepareArt(buff+" "+card+".",7,1);FinishArt(1);
        check(prior.Disposed && _loading && _body!.Data["visible"] is false && Terms[0].Loaded
            && Terms[0].Root!.Data["visible"] is true && Terms[1].Root!.Data["visible"] is false
            && Terms.All(t=>t.Runs.Count>0),"Cached sticker and both underlines appear before the missing picture");
        var loading=_sheet!;
        FinishArt(1.1f);
        check(_sheet==loading && !loading.Disposed,"Waiting alone never rebuilds text");
        Terms[1].Loader!.Set("url","Arrived");
        FinishArt(1.2f);
        var reflowed=_sheet!;
        check(loading.Disposed && Terms.All(t=>t.Loaded) && Terms[0].Runs[0].Label.Data["color"] is Color kept
            && kept.r==120f/360f,"Newly available icon reflows once and preserves earlier colors");
        FieldMonsterTint.Poll();FinishArt(1.3f);
        check(!_loading && _sheet==reflowed && Terms[1].Runs[0].Underline.Data["color"] is Color tint && tint.r==120f/360f,
            "Hue updates the existing underline in place");
        PrepareArt(buff,7,1);FinishArt(1);
        check(reflowed.Disposed && !_loading && Terms.Single().Loaded,"Changed selection discards the prior sheet");
        PrepareArt(card+".",7,2);FinishArt(3);
        check(!Terms.Single().Loaded && _sheet!.Children.Any(c=>c.Data.GetValueOrDefault("text") is "Incriminating Evidence")
            && Terms.Single().Root!.Data["visible"] is false,"Unresolved art keeps the entire term without a slot");
        AsyncGPUReadbackRequest.Expired=true;
        var source=new RuntimeObject("Texture");
        check(!FieldMonsterTint.Ready("old",source),"Start sample");
        FieldMonsterTint.Poll();
        check(FieldMonsterTint.Ready("old",source) && !FieldMonsterTint.Ready("new",source),"Expired readback yields to the next asset");
        AsyncGPUReadbackRequest.Expired=false;
        FieldMonsterTint.Poll();
        FieldMonsterTint.BeginHover();
        check(FieldMonsterTint.Ready("new",source) && !FieldMonsterTint.Known("old"),"Only the matching asset receives its sample");
        _started=4;
        _portrait=ArtLoader(_tip!);_portrait.Set("url","Fails");_boss="Fails";
        World.Tables["get_Buff"]=Art("Icon","LateBuff");
        World.Tables["get_Buff"].Get("InfoDict")!.Data["92"]=new RuntimeObject("SkillRecord"){Data={{"Icon",RuntimeObject.Box("OtherBuff")}}};
        var longName="[test]"+new string('A',50);
        PrepareArt(card.Replace("Incriminating Evidence",longName)+" "+buff+" "+buff+" "+buff.Replace(":91",":92"),7,4);
        AsyncGPUReadbackRequest.Expired=true;
        FinishArt(4);FieldMonsterTint.Poll();
        AsyncGPUReadbackRequest.Expired=false;
        FinishArt(4.1f);FieldMonsterTint.Poll();FinishArt(4.2f);FieldMonsterTint.Poll();FinishArt(5);
        check(FieldMonsterTint.Known("LateBuff") && FieldMonsterTint.Known("OtherBuff") && Terms.Count(t=>t.Loaded)==3
            && string.Concat(_sheet!.Children.Select(c=>c.Data.GetValueOrDefault("text") as string)).Contains(longName),
            "Failed portrait and missing first sticker do not block later samples, bracketed oversized links wrap");
        var pieces=_sheet!.Children.Where(c=>c.Data.GetValueOrDefault("text") is string s && s.Contains('A')).ToArray();
        check(pieces.Length==2 && (float)pieces[1].Data["y"]!-(float)pieces[0].Data["y"]!>=27
            && pieces.All(c=>(float)c.Data["x"]!>=13 && (float)c.Data["x"]!+(float)c.Data["w"]!<=367),
            "Oversized linked name spans two contained lines");
        foreach(var failed in new[]{"EmptyWrapper","Throws"})
        {
            World.Tables["get_Card"]=Art("Image",failed);
            PrepareArt(card+" "+buff+" "+buff,7,6);FinishArt(6);FinishArt(7);
            check(!Terms[0].Loaded && Terms[0].Root!.Data["visible"] is false && Terms.Skip(1).All(t=>t.Loaded)
                && _sheet!.Data["visible"] is true,"No empty slot or lost later stickers on "+failed);
        }
        _started=8;
        _portrait=ArtLoader(_tip!);_portrait.Set("url","Missing");_boss="Missing";
        for(int i=0;i<=5;i++){PrepareArt(buff,7,8+i*.25f);FinishArt(8+i*.25f);}
        check(_portrait==null,"Switching skills cannot extend the original portrait deadline");
        World.Tables["get_Buff"]=Art("Icon","RecoverNow");
        _body!.Data["glyphWidth"]=13f;
        PrepareArt(buff,7,10);FinishArt(10);
        AsyncGPUReadbackRequest.StatusError=true;FieldMonsterTint.Poll();FinishArt(10.1f);
        check(_loading && RenderTexture.Live==1,"Status failure keeps the current tooltip pending");
        AsyncGPUReadbackRequest.StatusError=false;
        var requests=AsyncGPUReadback.Requests;
        AsyncGPUReadbackRequest.ErrorQueryThrows=true;FieldMonsterTint.Poll();FinishArt(10.15f);
        check(_loading && RenderTexture.Live==1,"Both status getters must succeed before release");
        AsyncGPUReadbackRequest.ErrorQueryThrows=false;FieldMonsterTint.Poll();FinishArt(10.2f);
        var recovered=_sheet!.Children.Single(c=>c.Data.GetValueOrDefault("text") is "개조");
        check(!_loading && AsyncGPUReadback.Requests==requests && recovered.Data["color"] is Color accent && accent.r==120f/360f
            && recovered.Data["glyphWidth"] is 13f && recovered.Data["w"] is 30f,
            "Recovered accent reaches the open tooltip and both measurement and final label use the body fallback");
        World.Tables["get_Buff"]=Art("Icon","AfterDeadline");
        World.Tables["get_Card"]=Art("Image","Missing");
        PrepareArt(buff+" "+card,7,11);FinishArt(11);
        var frozen=_sheet!;
        var first=Terms[0].Runs[0].Label;
        var initial=first.Data["color"];
        AsyncGPUReadbackRequest.Busy=true;FieldMonsterTint.Poll();FinishArt(11.99f);
        Terms[1].Loader!.Set("url","Late");
        AsyncGPUReadbackRequest.Busy=false;FieldMonsterTint.Poll();FinishArt(12.1f);
        check(!_loading && frozen==_sheet && Equals(first.Data["color"],initial) && !Terms[1].Loaded
            && Terms[1].Root!.Data["visible"] is false,"Late color and late texture cannot change this display");
        requests=AsyncGPUReadback.Requests;
        PrepareArt(buff,7,13);FinishArt(13);
        check(!_loading && Terms[0].Runs[0].Label.Data["color"] is Color cachedHue && cachedHue.r==120f/360f
            && !Equals(cachedHue,initial) && AsyncGPUReadback.Requests==requests,"Next display uses late color without resampling");
        _started=14;_boss="LatePortrait";_portrait=ArtLoader(_tip!);_portrait.Set("url",_boss);
        var writesBefore=_highlight!.Writes;
        FinishArt(14);FieldMonsterTint.Poll();FinishArt(15);
        check(_portrait==null && _highlight.Writes==writesBefore && FieldMonsterTint.Known("LatePortrait"),
            "Deadline is exclusive for title updates");
        AsyncGPUReadbackRequest.Busy=true;
        check(!FieldMonsterTint.Ready("closing",source),"Start sample before hiding");
        plate.Visible=false;Point(17);Point(17);
        check(_active==null && _sheet==null && Terms.Count==0 && !_loading,"A hidden ancestor releases the tooltip and stickers");
        check(RenderTexture.Live==1,"Pending sample retains its target");
        AsyncGPUReadbackRequest.StatusError=true;FieldMonsterTint.Poll();
        check(RenderTexture.Live==1,"A status exception cannot release a live target");
        AsyncGPUReadbackRequest.StatusError=false;
        AsyncGPUReadbackRequest.Busy=false;FieldMonsterTint.Poll();
        check(RenderTexture.Live==0,"Global poll returns the target after the tooltip is gone");
        check(!FieldMonsterTint.Ready("recovered",source),"A transient status exception does not disable new color samples");
        FieldMonsterTint.Poll();
        check(FieldMonsterTint.Known("recovered") && RenderTexture.Live==0,"Next sample completed and released");
        check(!FieldMonsterTint.Ready("fault-A",source),"Start failing sample");
        AsyncGPUReadbackRequest.StatusError=true;
        for(int i=0;i<3;i++)FieldMonsterTint.Poll();
        FieldMonsterTint.BeginHover();
        AsyncGPUReadbackRequest.StatusError=false;
        check(!FieldMonsterTint.Ready("healthy",source) && RenderTexture.Live==2,"Other art can continue beside an isolated fault");
        FieldMonsterTint.Poll();
        check(FieldMonsterTint.Known("healthy") && RenderTexture.Live==1,"Unknown target retained, healthy target returned");
        FieldMonsterTint.Ready("fault-B",source);
        AsyncGPUReadbackRequest.StatusError=true;
        for(int i=0;i<3;i++)FieldMonsterTint.Poll();
        var polls=AsyncGPUReadbackRequest.Polls;
        for(int i=0;i<100;i++){FieldMonsterTint.BeginHover();FieldMonsterTint.Ready("third",source);FieldMonsterTint.Poll();}
        check(AsyncGPUReadbackRequest.Polls==polls && RenderTexture.Live==2,"Repeated hovers cannot bypass backoff or allocate a third target");
        Time.unscaledTime+=.6f;FieldMonsterTint.Poll();
        check(AsyncGPUReadbackRequest.Polls==polls+2 && RenderTexture.Live==2,"Only one retry per blocked request in a retry interval");
        AsyncGPUReadbackRequest.StatusError=false;AsyncGPUReadbackRequest.Busy=true;
        Time.unscaledTime+=.6f;FieldMonsterTint.Poll();
        AsyncGPUReadbackRequest.Busy=false;Time.unscaledTime+=.016f;FieldMonsterTint.Poll();
        AsyncGPUReadbackRequest.Expired=true;Time.unscaledTime+=.016f;FieldMonsterTint.Poll();
        AsyncGPUReadbackRequest.Expired=false;FieldMonsterTint.BeginHover();
        check(RenderTexture.Live==0 && FieldMonsterTint.Known("fault-A") && FieldMonsterTint.Known("fault-B"),
            "A successful busy query resumes polling in time for a one-frame result");
        FieldMonsterTint.Ready("third",source);FieldMonsterTint.Poll();
        check(FieldMonsterTint.Known("third") && RenderTexture.Live==0,"Sampling resumes after both faults");
        RenderTexture.RestoreFailures=1;
        FieldMonsterTint.Ready("restore-once",source);
        check(RenderTexture.active==null && RenderTexture.Live==0,"Transient restore failure recovers the binding before pooling");
        var priorSurface=new RenderTexture(800,600,0,default,default);
        var otherSurface=priorSurface with {w=900};
        foreach(var intervened in new[]{false,true})
        {
            RenderTexture.active=priorSurface;RenderTexture.RestoreFailures=2;
            FieldMonsterTint.Ready("binding"+intervened,source);
            check(RenderTexture.Live==1 && RenderTexture.active?.w==64,"Do not pool a still bound surface");
            if(intervened)RenderTexture.active=otherSurface;
            FieldMonsterTint.Poll();
            check(RenderTexture.Live==0 && RenderTexture.active==(intervened?otherSurface:priorSurface),"Restore only our own binding on the next poll");
        }
        foreach(var release in new[]{true,false})
        {
            RenderTexture.ReleaseFails=release;
            AsyncGPUReadback.ThrowAfterSubmit=!release;
            var beforeSubmit=AsyncGPUReadback.Requests;
            FieldMonsterTint.Ready("cleanup"+release,source);FieldMonsterTint.Poll();
            for(int i=0;i<10;i++){FieldMonsterTint.BeginHover();FieldMonsterTint.Ready("blocked"+i,source);FieldMonsterTint.Poll();}
            check(RenderTexture.Live==1 && FieldMonsterTint.Known("unsampled") && AsyncGPUReadback.Requests==beforeSubmit+1
                && RenderTexture.active==otherSurface,"Uncertain release or submission stops new allocations");
            typeof(FieldMonsterTint).GetField("_disabled",BindingFlags.Static|BindingFlags.NonPublic)!.SetValue(null,false);
            typeof(FieldMonsterTint).GetField("_uncertain",BindingFlags.Static|BindingFlags.NonPublic)!.SetValue(null,null);
            RenderTexture.Live=0;
        }
        AsyncGPUReadback.ThrowAfterSubmit=false;RenderTexture.active=null;
    }
}

internal sealed class RuntimeObject {
    private static int next;
    internal readonly IntPtr Pointer=(IntPtr)(++next);
    internal readonly string Kind;
    internal readonly Dictionary<string,object?> Data=new();
    internal readonly List<RuntimeObject> Children=new();
    internal RuntimeObject? Parent;
    internal bool Visible=true,Disposed,OnStage=true;
    internal float Alpha=1;
    internal int Writes,Opens,OwnerReads;
    internal RuntimeObject(string kind){Kind=kind;}
    internal string TypeName=>Kind switch {"Attr"=>"UICom_AttrInfo","PlayerAttr"=>"UICom_PlayerAttrInfo",_=>"GComponent"};
    internal static RuntimeObject Box(object value)=>new("Box"){Data={{"value",value}}};
    internal RuntimeObject? Get(string name) {
        if(Kind=="Overlay"&&name=="texture")return Data.GetValueOrDefault("url") switch {
            "Missing"=>null,"EmptyWrapper"=>new RuntimeObject("EmptyWrapper"),"Throws"=>throw new InvalidOperationException("load"),_=>new RuntimeObject("Texture")};
        if(Kind=="EmptyWrapper"&&name=="nativeTexture")return null;
        if(Kind=="Texture"&&name=="nativeTexture")return this;
        if (name=="PlayerData") { OwnerReads++; if(Data.GetValueOrDefault(name) is Exception error) throw error; }
        if(Kind=="SkillRecord")return (RuntimeObject?)Data[name];
        bool ok=Kind switch {
            "Logic"=>name is "replay" or "room" or "fight" or "battle", "RoomLogic"=>name=="curRoomInfo", "BattleInfo"=>name=="ui",
            "Attr" or "PlayerAttr"=>name=="PlayerData", "Player"=>name is "Property" or "buffContainer","Bonuses"=>name=="EnhancementDict","Texts"=>name=="LocalDict","Character"=>name=="PVENurturanceEnhancementConfigureItems","Text"=>name=="Simplified","RoomPlayer"=>name=="Hero","Hero"=>name=="AdditionAttrs","Entries"=>name=="Value", _=>false};
        if(!ok)throw new Exception("Unexpected native getter "+Kind+"."+name);
        return Data.GetValueOrDefault(name) as RuntimeObject;
    }
    internal T Get<T>(string name) where T:unmanaged {
        if(Kind=="Overlay"&&name=="textWidth"&&Data.GetValueOrDefault("singleLine") is true)
            return (T)(object)(Data["text"] is "1"?200f:4f+(float)(Data.GetValueOrDefault("glyphWidth")??10f)*((string)Data["text"]!).Length);
        if(Kind=="Overlay" && name=="textWidth" && Data["autoSize"] is 1 && Data["singleLine"] is false
            && Data["UBBEnabled"] is true && Data["text"] is string sample)
            return (T)(object)sample.Split('\n').Max(pair=>pair=="[color=#7FFD37]2[/color]/3"?45f:40f);
        if(Kind=="Overlay" && name=="textHeight")return (T)(object)(Data["text"] is "4"?100f:50f);
        if(Kind=="SkillRecord"||Kind=="Hero"&&name=="HeroId"||Kind=="Info"&&name=="Round")return (T)Data[name]!;
        object? value=name switch {
            "isDisposed"=>Disposed,"onStage"=>OnStage,"visible"=>Visible,
            "numChildren" when Kind=="Parent"=>Children.Count,
            "width" or "height" when Kind=="Parent"=>Data.GetValueOrDefault(name) ?? 0f,
            "Count" when Kind=="List"=>Children.Count,"Count" when Kind=="Map"=>Data.Count,
            _=>Data.GetValueOrDefault(name)};
        bool ok=name is "isDisposed" or "onStage" or "visible" || Kind switch {
            "Parent"=>name is "numChildren" or "width" or "height","List"=>name=="Count","Player"=>name=="characterType",
            "Controller"=>name=="selectedIndex","Room"=>name is "Round" or "Difficulty","Info"=>name=="MapType","Property"=>name=="ExtraMovePoint","Reactive"=>name=="Value","RoomPlayer"=>name is "Id" or "PVEHeroLV","Bonus"=>name is "Lv" or "DescriptionID","Map"=>name=="Count","Source"=>name=="MovePoint",
            "Anchor"=>name is "xMin" or "yMin" or "width" or "height","Icon"=>name is "width" or "height",_=>false};
        if(!ok||value is not T typed)throw new Exception("Strict typed getter "+Kind+"."+name+"/"+typeof(T).Name);
        return typed;
    }
    internal T Field<T>(string name) where T : unmanaged => Kind=="Texture"&&name=="uvRect"?(T)(object)new Rect(0,0,1,1):Field(name)!.Value<T>();
    internal RuntimeObject? Field(string name) {
        if(Kind=="List"&&name=="_version")return Box(Data.GetValueOrDefault(name)??0);
        if(Kind=="Room"&&name=="Monsters")return Data.GetValueOrDefault(name) as RuntimeObject;
        if(Kind=="SkillRecord")return (RuntimeObject?)Data[name];
        if(Kind=="Property"&&name=="activeSkillCD")return Data.GetValueOrDefault(name) as RuntimeObject;
        bool ok=Kind switch {
            "BuffItem"=>name=="txt_Desc",
            "Room"=>name=="info","Battle"=>name is "battleInfo" or "PlayerDatas","Ui"=>name is "com_AttrInfos" or "com_PlayerAttrInfos",
            "Player"=>name is "player" or "CharacterInst","Property"=>name is "Counter" or "CounterCount" or "HP" or "maxHP" or "ATK" or "DEF" or "level" or "ExtraAddMovePoint" or "ExtraMinusMovePoint","Stacks"=>name=="property",
            "Tuple"=>name is "Item1" or "Item2","Attr"=>name is "type" or "txt_Name" or "txt_Number" or "txt_HP" or "graph_Line" or "graph_Guide" or "graph_Sign" or "list_Buff" or "graph_ShowBuff",
            "RoomPlayer"=>name is "characterConfig" or "Property","CharacterHandle"=>name=="Id","PlayerAttr"=>name=="loader_State","Fight"=>name=="fightStatus",_=>false};
        if(!ok)throw new Exception("Unexpected native field "+Kind+"."+name);
        return Data.GetValueOrDefault(name) as RuntimeObject;
    }
    internal void Set(string name,object? value) {
        if(Kind=="Overlay"){Data[name]=value;Writes++;return;}
        bool ok=Kind switch { "Attr"=>name=="visible","Label"=>name is "text" or "color","Anchor"=>name is "text" or "color",
            "Graph"=>name=="color","List"=>name=="numItems","Icon"=>name=="visible",_=>false };
        if(!ok)throw new Exception("Forbidden native write "+Kind+"."+name);
        if(name=="visible")Visible=(bool)value!;else Data[name]=value;Writes++;
    }
    internal void SetField(string name,object value) {
        if(Kind!="Attr"||name!="_PlayerId"||value is not long id)throw new Exception("Forbidden native field write");
        Data["PlayerData"]=World.Owners[id];Writes++;
    }
    internal T Value<T>() where T:unmanaged=>Kind=="Box"&&Data["value"] is T v?v:throw new Exception("Strict boxed value");
    internal IntPtr CallPointer(string name,int i)=>Call(name,i)!.Pointer;
    internal T Result<T>(string name) where T:unmanaged=>Call(name)!.Value<T>();
    internal T Result<T,A>(string name,A arg) where T:unmanaged where A:unmanaged=>Call(name,arg)!.Value<T>();
    internal T Result<T,A>(string name,A arg,RuntimeObject other) where T:unmanaged where A:unmanaged=>Call(name,arg,other)!.Value<T>();
    internal string String()=>Kind=="Box"&&(Data["value"] is string text)?text:throw new Exception("Strict string value");
    internal RuntimeObject? Call(string name,params object?[] args) {
        if(Kind=="Overlay" && name=="GlobalToLocal" && args is [Vector2 p])
            return Box(new Vector2((p.x-(float)(Data.GetValueOrDefault("offset")??0f))*2,p.y*2));
        if(Kind=="Overlay" && name=="TransformPoint" && args is [Vector2 origin,RuntimeObject])
            return Box(new Vector2(origin.x+(float)(Data.GetValueOrDefault("origin")??0f),origin.y));
        if(Kind=="Overlay" && name=="SetScale" && args is [float sx,float sy] && sx==sy){Set("scale",sx);return null;}
        if(Kind=="Overlay" && name=="SetSize" && args is [float w,float h]){Set("size",(w,h));return null;}
        if(Kind=="Overlay"&&name=="SetPivot")return null;
        if(Kind=="Overlay"&&name=="AddChild"&&args is [RuntimeObject image]){image.Parent=this;Children.Add(image);return image;}
        if(Kind=="Overlay" && name=="SetXY"){Writes++;return null;}
        if(Kind=="Battle"&&name=="GetPlayerDataById"&&args is [long id])return World.Owners[id];
        if(Kind=="Parser"&&name=="ParseFrom"&&args is [RuntimeObject bytes,int offset,int length]&&offset+length==55)
        {bytes.Opens++;return bytes.Get("Parsed");}
        if(Kind=="Parent"&&name=="AddChild"&&args is [RuntimeObject child]){child.Parent=this;Children.Add(child);return child;}
        if(Kind=="Parent"&&name=="GetChildAt"&&args is [int i])return Children[i];
        if(Kind=="List"&&name=="get_Item"&&args is [int index])return Children[index];
        if(Kind=="Map"&&name=="ContainsKey"&&args is [int key])return Box(Data.ContainsKey(key.ToString()));
        if(Kind=="Map"&&name=="get_Item"&&args is [int entry])return (RuntimeObject)Data[entry.ToString()]!;
        if(Kind=="Map"&&name=="System.Collections.IDictionary.GetEnumerator"){var entries=new RuntimeObject("Entries");entries.Children.AddRange(Data.Values.Cast<RuntimeObject>());return entries;}
        if(Kind=="Entries"&&name=="MoveNext"){var more=Children.Count>0;if(more){Data["Value"]=Children[0];Children.RemoveAt(0);}return Box(more);}
        if(Kind=="Property"&&name=="OnChangeExtraMovePoint"&&args is [int add,int minus]){Field("ExtraAddMovePoint")!.Data["Value"]=add;Field("ExtraMinusMovePoint")!.Data["Value"]=minus;Data["ExtraMovePoint"]=add-minus;Writes++;return null;}
        if(Kind=="RoomPlayer"&&name=="GetNick"&&args is [false])return Box("fixture");
        if(Kind=="Buffs"&&name=="GetShowBuffs"&&args is [RuntimeObject,false])return (RuntimeObject)Data["shown"]!;
        if(Kind=="Attr"&&name=="SwitchInfo"&&args is [false])return null;
        if(Kind=="Attr"&&(name=="UpdateHP"&&args is [int,int]||name is "UpdateATK" or "UpdateDEF" or "UpdateExtraMovePoint"&&args is [int])){if(name=="UpdateExtraMovePoint")Data["move"]=args[0];return null;}
        if(Kind=="Attr"&&name=="OpenBuffInfo"&&args is [null]){Opens++;return null;}
        throw new Exception("Forbidden native call "+Kind+"."+name);
    }
    internal static RuntimeObject New(IntPtr type)=>type==(IntPtr)9?new("Overlay"):throw new Exception("Unexpected loader");
    internal static IntPtr FindClass(string ns,string name)=>(ns,name) switch {("party.protocol","UseEffectCardS2C" or "RoundStartS2C" or "UpdateHeroAttrS2C" or "MonsterRefreshS2C")=>(IntPtr)6,("UI","TextureLoader")=>(IntPtr)9,("UI","UIHelper" or "CommonUIManager")=>(IntPtr)7,("Core.Scene","BattleSceneController")=>(IntPtr)8,("Core.Net","NetManager")=>(IntPtr)5,("GameLogic","GameLogicManager")=>(IntPtr)2,("UI","UICom_AttrInfo")=>(IntPtr)3,("FairyGUI","UIConfig")=>(IntPtr)1,("","StaticConfigure")=>(IntPtr)4,_=>throw new Exception("Unknown native class")};
    internal static RuntimeObject? StaticField(IntPtr type,string name)=>type==(IntPtr)5||type==(IntPtr)8&&name=="inst"?null:type==(IntPtr)2&&name=="_inst"?World.Current!.Logic:type==(IntPtr)1&&name=="clickDragSensitivity"?Box(5):throw new Exception("Unknown singleton");
    internal static RuntimeObject? StaticCall(IntPtr type,string name,params object?[] args)=>type==(IntPtr)7&&name is "GetLocal" or "MatchSkillTextContent"?Box(args[0]!.ToString()!):type==(IntPtr)6&&name=="get_Parser"?new RuntimeObject("Parser"):type==(IntPtr)4&&World.Tables.TryGetValue(name,out var table)?table:type==(IntPtr)3&&name=="CreateInstance"&&args.Length==0?World.Plate("Attr",null):throw new Exception("Forbidden static call");
    internal static int EnumValue(string ns,string type,string name)=>name=="Skill"?52:throw new Exception("Unknown string table");
    internal static void RequireClasses(string feature,params (string,string)[] types)=>throw new Exception("Unexpected home construction");
}
internal static class GameUi {
    internal static RuntimeObject? Root;internal static bool HomeAvailable;internal static RuntimeObject[] Path=Array.Empty<RuntimeObject>();
    internal static bool Visible(RuntimeObject? item){for(var p=item;p!=null;p=p.Parent)if(p.Disposed||!p.OnStage||!p.Visible)return false;return item!=null;}
    internal static IEnumerable<RuntimeObject> PointerPath()=>Path;
    internal static RuntimeObject? Find(RuntimeObject root,string type)=>null;
    internal static bool FightShown=true;
    internal static bool FightOn(RuntimeObject? logic)=>logic?.Get("fight")?.Field("fightStatus")?.Value<bool>()==true&&FightShown;
    internal static void Dispose(RuntimeObject? item){if(item==null||item.Disposed)return;item.Disposed=true;foreach(var child in item.Children.ToArray())Dispose(child);item.Parent?.Children.Remove(item);}
}
internal static class ModFont {internal static void Track(RuntimeObject obj,bool reset)=>obj.Data["reset"]=reset;}
internal static class SmoothShape {
    internal static void Fill(RuntimeObject shape,Color color)=>shape.Set("color",color);
    internal static RuntimeObject Create(RuntimeObject parent,float x,float y,float w,float h,Color fill,float a,float b,float c,float d,float line=0,Color? border=null)
        =>NativeUi.Component(parent,w,h);
}
internal static class NativeUi {
    internal static Vector2 Pointer()=>new(Input.mousePosition.x,Input.mousePosition.y);
    internal static RuntimeObject Label(RuntimeObject parent,string text,float x,float y,float w,float h,int size)
    {var label=Component(parent,w,h);label.Set("autoSize",0);label.Data["x"]=x;label.Data["y"]=y;label.Data["w"]=w;return label;}
    internal static RuntimeObject Create(string package,string item) => (package,item)==("Common","Com_BuffInfoItem")
        ? new RuntimeObject("BuffItem"){Data={{"txt_Desc",new RuntimeObject("BuffDescription")}}}
        : throw new Exception("Unknown description template");
    internal static void CopyTextFormat(RuntimeObject label,RuntimeObject source) {
        label.Data["template"]=source.Kind;
        if(source.Data.TryGetValue("glyphWidth",out var width))label.Data["glyphWidth"]=width;
    }
    internal static void InheritText(RuntimeObject label,bool dark) { label.Set("dark",dark);label.Set("plain",false); }
    internal static readonly List<RuntimeObject> Created=new();
    internal static RuntimeObject? Icon(RuntimeObject parent,string name,float x,float y,float size){if(parent.Kind=="Overlay"&&name=="时间"&&size==20)return Component(parent,size,size);if(name!="Com_Icon_Counter"||size!=36)throw new Exception("Unknown counter artwork");var icon=new RuntimeObject("Icon"){Parent=parent,Data={{"width",150f},{"height",150f},{"x",x},{"y",y},{"touchable",false}}};parent.Children.Add(icon);Created.Add(icon);return icon;}
    internal static void Position(RuntimeObject icon,float x,float y,float scale){if(icon.Kind!="Icon"||scale!=.24f)throw new Exception("Unexpected layout target");icon.Data["x"]=x;icon.Data["y"]=y;icon.Writes++;}
    // Owned hero-plate layer: an empty mod component inside the native parent.
    internal static RuntimeObject Component(RuntimeObject parent,float width,float height){if(width!=0||height!=0){var child=new RuntimeObject("Overlay"){Parent=parent};parent.Children.Add(child);return child;}var layer=new RuntimeObject("Parent");parent.Call("AddChild",layer);return layer;}
}
internal static class FieldZoomUi {internal static float IndicatorScale=>1f; internal static UnityEngine.Camera CameraOf(RuntimeObject camera)=>new(camera.Pointer);}
internal static class UnityMath {internal static UnityEngine.Vector2 V2(float x,float y)=>new(x,y); internal static bool IsZero(UnityEngine.Vector3 v)=>v.x*v.x+v.y*v.y+v.z*v.z<1e-5f*1e-5f;}
internal static class PlateRest { internal static void Shown(RuntimeObject ui, bool changed) { } internal static void GuideMoved(RuntimeObject ui) { } }
internal static class FieldMonsterPlates { internal static readonly List<RuntimeObject> Adopted=new(); internal static IReadOnlyList<RuntimeObject> Plates=>Adopted; }
internal static class FieldStatePlates { internal static readonly List<RuntimeObject> Adopted=new(); internal static IReadOnlyList<RuntimeObject> Players=>Adopted; }
internal sealed class FloatSetting {internal float Value=1f;}
internal static class ModUi {
    internal static bool IsOpen;
    internal static void Plain(RuntimeObject label)=>label.Set("plain",true);
}
internal static class FieldIndicatorOpacity {internal static bool Hidden;}
internal static class IndicatorDetails { internal static bool Shown = false; internal static int ShowInfo(RuntimeObject plate) => 0; }
internal static class FightPip {internal static bool ShowsField = false;}
internal static class FieldNameFont {internal static bool Apply(RuntimeObject label,RuntimeObject? ui)=>true;}
internal static class VisibleCombatAdvisor {internal static bool IsPve(int map)=>map==2;}
internal sealed class Setting {internal bool Value=true;}
internal sealed class Diagnostics {
    internal bool IsRecording;
    internal int Errors,OwnerErrors;
    internal void State(string key,string value){}
    internal void Write(string value){}
    internal void Error(string key,Exception ex){
        if(key=="MonsterSkills.readback" && ex.Message=="status")return;
        if(key=="MonsterSkills.tint" && ex.Message=="restore")return;
        if(key=="MonsterSkills.icon" && ex.Message=="load")return;
        if(key=="FieldBuff.inspect" && ex is InvalidOperationException && IsRecording){OwnerErrors++;return;}
        if(key!="LevelMove")throw ex;
        Errors++;
    }
}
internal static class Plugin {internal static readonly Setting PlayerIndicators=new(),MonsterSkills=new();internal static readonly FloatSetting IndicatorHeight=new();internal static readonly Diagnostics Diagnostics=new();}
internal static class Compatibility {internal static bool Allowed(string feature)=>true;internal static void Block(string feature,Exception ex,Action cleanup){cleanup();throw new Exception("Unexpected production failure",ex);}}

internal sealed class World {
    internal static readonly Dictionary<string,RuntimeObject> Tables=new();
    // Character 307's bonuses as its table has them: 1 at star 1 from level 2, 1 more at star 3 from level 4.
    internal static void LevelTables(){
        var texts=new RuntimeObject("Map");foreach(var (id,text) in new[]{(12001,"达到1星时攻击力+1"),(30702,"达到1星时防御力+1、移动速度+1"),(12004,"达到3星时攻击力+2、移动速度+1")})texts.Data[id.ToString()]=new RuntimeObject("Text"){Data={{"Simplified",RuntimeObject.Box(text)}}};
        var items=new RuntimeObject("List");foreach(var (level,text) in new[]{(1,12001),(2,30702),(4,12004),(5,99999)})items.Children.Add(new RuntimeObject("Bonus"){Data={{"Lv",level},{"DescriptionID",text}}});
        Tables["get_PVENurturance"]=new RuntimeObject("Bonuses"){Data={{"EnhancementDict",new RuntimeObject("Map"){Data={{"307",new RuntimeObject("Character"){Data={{"PVENurturanceEnhancementConfigureItems",items}}}}}}}}};
        Tables["get_STRPVENurturance"]=new RuntimeObject("Texts"){Data={{"LocalDict",texts}}};
    }
    internal static World? Current;internal static readonly Dictionary<long,RuntimeObject> Owners=new();
    internal readonly RuntimeObject Root=new("Parent"),AttrParent=new("Parent"),PlayerParent=new("Parent"),Ui=new("Ui"),Players=new("List"),Info=new("Info"),Fight=new("Fight"),Logic=new("Logic");
    internal World(){PlayerIndicatorUi.Clear("fixture-reset");foreach(var pair in new[]{("_scanAt",(object)0f),("_plateClass",(object)(IntPtr)3),("_logicClass",(object)(IntPtr)2)})typeof(PlayerIndicatorUi).GetField(pair.Item1,BindingFlags.NonPublic|BindingFlags.Static)!.SetValue(null,pair.Item2);Current=this;Owners.Clear();NativeUi.Created.Clear();GameUi.Root=Root;GameUi.HomeAvailable=false;Plugin.PlayerIndicators.Value=true;ModUi.IsOpen=false;FieldIndicatorOpacity.Hidden=false;Application.isFocused=true;Input.Down=Input.Up=Input.Held=false;Time.unscaledTime+=1;GameUi.Path=Array.Empty<RuntimeObject>();AttrParent.Parent=PlayerParent.Parent=Root;
        Info.Data["MapType"]=2;var room=new RuntimeObject("Room"){Data={{"info",Info},{"Round",1},{"Difficulty",0}}};Logic.Data["room"]=new RuntimeObject("RoomLogic"){Data={{"curRoomInfo",room}}};Fight.Data["fightStatus"]=RuntimeObject.Box(false);Logic.Data["fight"]=Fight;Ui.Data["com_AttrInfos"]=AttrParent;Ui.Data["com_PlayerAttrInfos"]=PlayerParent;Logic.Data["battle"]=new RuntimeObject("Battle"){Data={{"battleInfo",new RuntimeObject("BattleInfo"){Data={{"ui",Ui}}}},{"PlayerDatas",Players}}};}
    internal static RuntimeObject Player(long id,bool counter,int type=2) {
        var property=new RuntimeObject("Property");
        foreach(var pair in new[]{("ExtraAddMovePoint",(object)0),("ExtraMinusMovePoint",(object)0),("level",(object)0),("Counter",(object)counter),("HP",(object)5),("ATK",(object)2),("DEF",(object)1)})
            property.Data[pair.Item1]=new RuntimeObject("Reactive"){Data={{"Value",pair.Item2}}};
        property.Data["maxHP"]=RuntimeObject.Box(5);property.Data["ExtraMovePoint"]=0;
        var shown=new RuntimeObject("Tuple"){Data={{"Item1",new RuntimeObject("List")},{"Item2",new RuntimeObject("List")}}};
        var buffs=new RuntimeObject("Buffs");buffs.Data["shown"]=shown;
        var player=new RuntimeObject("Player"){Data={{"Property",property},{"characterType",type},{"CharacterInst",new RuntimeObject("Character")},
            {"player",new RuntimeObject("RoomPlayer"){Data={{"Id",id},{"Property",property}}}},{"buffContainer",buffs}}};
        Owners[id]=player;return player;
    }
    internal static RuntimeObject Plate(string kind,RuntimeObject? owner){var ui=new RuntimeObject(kind);ui.Data["PlayerData"]=owner;if(kind=="Attr"){ui.Data["type"]=new RuntimeObject("Controller"){Data={{"selectedIndex",0}}};foreach(var name in new[]{"txt_Number","txt_HP","graph_Line","graph_Sign","list_Buff","graph_ShowBuff"})ui.Data[name]=new RuntimeObject(name=="list_Buff"?"List":name.StartsWith("graph")?"Graph":"Label");ui.Data["txt_Name"]=new RuntimeObject("Anchor"){Data={{"xMin",48f},{"yMin",9f},{"width",68f},{"height",44f}}};ui.Data["graph_Guide"]=new RuntimeObject("Anchor"){Data={{"xMin",199f},{"yMin",53f},{"width",5f},{"height",4f}}};}else ui.Data["loader_State"]=new RuntimeObject("Anchor"){Data={{"xMin",120f},{"yMin",64f},{"width",60f},{"height",60f}}};return ui;}
    internal RuntimeObject Add(string kind,RuntimeObject owner,RuntimeObject? parent=null){var ui=Plate(kind,owner);(parent??(kind=="Attr"?AttrParent:PlayerParent)).Call("AddChild",ui);return ui;}
}
public static class Check {
    private static int checks;private static readonly Type Product=typeof(PlayerIndicatorUi);
    private static readonly MethodInfo Refresh=Product.GetMethod("RefreshCounters",BindingFlags.NonPublic|BindingFlags.Static)!;
    private static void Assert(bool good,string name){checks++;if(!good)throw new Exception(name);}
    private static void Scan(World w)=>Refresh.Invoke(null,new object[]{w.Ui,true,true});
    private static RuntimeObject Icon(RuntimeObject plate)=>NativeUi.Created.Single(x=>!x.Disposed&&x.Parent==plate);
    private static int Shown=>NativeUi.Created.Count(x=>!x.Disposed&&GameUi.Visible(x));
    private static void Frame(){Time.unscaledTime+=.21f;PlayerIndicatorUi.Tick();}
    public static int Run(){checks=0;FieldMonsterSkills.CheckRounds(Assert);
        var w=new World();var monster=World.Player(1,true);var m=w.Add("Attr",monster);var hero=World.Player(2,true,1);var h=w.Add("PlayerAttr",hero);Scan(w);
        Assert(Shown==2,"Both public hero and monster counter owners are shown");Assert(Icon(m).Data["touchable"] is false&&Icon(h).Data["touchable"] is false,"Counter icons never intercept input");Assert((float)Icon(m).Data["x"]! ==6f&&(float)Icon(m).Data["y"]! ==11f,"Counter centered in the empty monster type slot");Assert((float)Icon(h).Data["x"]! ==186f&&(float)Icon(h).Data["y"]! ==76f,"Native player state anchor");Assert(m.Writes==0&&h.Writes==0,"Native plate state is untouched");
        var icon=Icon(m);var writes=icon.Writes;for(var i=0;i<100;i++)Scan(w);Assert(NativeUi.Created.Count==2&&icon.Writes==writes,"Idle scans neither recreate nor write geometry/visibility");
        monster.Get("Property")!.Field("Counter")!.Data["Value"]=false;Scan(w);Assert(!icon.Visible&&Shown==1,"Public counter false hides own badge only");monster.Get("Property")!.Field("Counter")!.Data["Value"]=true;Scan(w);Assert(icon.Visible&&NativeUi.Created.Count==2,"Public counter restored without recreation");
        m.Alpha=.3f;w.AttrParent.Alpha=.6f;Assert(icon.Alpha==1&&icon.Parent!.Alpha*.6f==.18f,"Fade inherited from native plate/parent without alpha writes");m.Visible=false;Scan(w);Assert(!icon.Visible&&Shown==1,"Hidden native owner hides badge");m.Visible=true;Scan(w);Assert(icon.Visible,"Native reveal restores badge");
        foreach(var type in new[]{1,2,0}){
            m.Field("type")!.Data["selectedIndex"]=type;Scan(w);
            Assert((float)icon.Data["x"]! ==(type==0?6f:-40f)&&Icon(m)==icon,"Counter clears either type image by six and reuses an empty slot");
        }
        var anchor=m.Field("txt_Name")!;anchor.Data["xMin"]=69f;Scan(w);Assert((float)icon.Data["x"]! ==27f,"Native responsive header geometry followed");anchor.Data["xMin"]=float.NaN;Scan(w);Assert(!icon.Visible,"Nonfinite anchor fails closed");anchor.Data["xMin"]=48f;Scan(w);
        var replacement=World.Player(3,true);m.Data["PlayerData"]=replacement;Scan(w);Assert(icon.Disposed&&Icon(m)!=icon,"Reused plate with different owner replaces private badge");icon=Icon(m);m.Data["PlayerData"]=null;Scan(w);Assert(icon.Disposed,"Missing owner disposes stale badge");
        w=new World();hero=World.Player(4,true,1);h=w.Add("PlayerAttr",hero);var clone=w.Add("Attr",hero);var plates=(IDictionary)Product.GetField("Plates",BindingFlags.NonPublic|BindingFlags.Static)!.GetValue(null)!;var plate=Activator.CreateInstance(Product.GetNestedType("Plate",BindingFlags.NonPublic)!,BindingFlags.NonPublic|BindingFlags.Instance,null,new object[]{hero,w.AttrParent},null)!;var mod=(RuntimeObject)plate.GetType().GetField("Ui",BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(plate)!;mod.Visible=true;plates.Add(mod.Pointer,plate);Scan(w);Assert((float)Icon(mod).Data["x"]! ==207f,"Hero keeps the guide anchor");Assert(Shown==1&&Icon(mod).Visible,"Mod hero HP clone wins over duplicate native player/attribute plates");Assert(NativeUi.Created.Count==1,"No duplicate counter created for same visible owner");mod.Visible=false;Scan(w);Assert(Shown==1,"Hidden clone permits native visible owner fallback without double display");mod.Visible=true;Scan(w);Assert(Shown==1&&Icon(mod).Visible,"Returning clone suppresses duplicate fallback");
        Product.GetField("_scanAt",BindingFlags.NonPublic|BindingFlags.Static)!.SetValue(null,float.PositiveInfinity);GameUi.Path=new[]{mod};Input.mousePosition=new Vector3(10,10,0);Input.Down=Input.Held=true;PlayerIndicatorUi.Tick();Input.Down=false;Scan(w);Input.Up=true;Input.Held=false;GameUi.Path=new[]{Icon(mod),mod};PlayerIndicatorUi.Tick();Assert(mod.Opens==1,"Badge refresh does not cancel pending buff click or steal hit ancestry");Input.Up=false;
        foreach(var gate in new[]{"setting","settings","root","pvp","combat","parent"}){w=new World();m=w.Add("Attr",World.Player(5,true));var nativeArt=new RuntimeObject("NativeState"){Parent=m};m.Children.Add(nativeArt);Frame();icon=Icon(m);var nativeChildren=m.Children.Count;switch(gate){case "setting":Plugin.PlayerIndicators.Value=false;break;case "settings":ModUi.IsOpen=true;break;case "root":GameUi.Root=null;break;case "pvp":w.Info.Data["MapType"]=1;break;case "combat":w.Fight.Data["fightStatus"]=RuntimeObject.Box(true);break;case "parent":w.AttrParent.Visible=false;break;}Frame();Assert(icon.Disposed&&!m.Disposed&&m.Writes==0,"Cleanup preserves native owner: "+gate);Assert(m.Children.Count==nativeChildren-1&&!nativeArt.Disposed&&nativeArt.Writes==0,"Only private badge removed, native state art unchanged: "+gate);}
        // Regression (2026-12-13, user-reported on dev.12): a fight status the last match left set, with no fight window, is no fight.
        w=new World();m=w.Add("Attr",World.Player(9,true));Frame();icon=Icon(m);w.Fight.Data["fightStatus"]=RuntimeObject.Box(true);GameUi.FightShown=false;Frame();
        Assert(!icon.Disposed&&GameUi.Visible(icon),"A fight status left by the last match keeps the field parts");GameUi.FightShown=true;
        w=new World();m=w.Add("Attr",World.Player(6,true));Frame();icon=Icon(m);FieldIndicatorOpacity.Hidden=true;w.AttrParent.Visible=false;Frame();Assert(!icon.Disposed&&!GameUi.Visible(icon),"Large zoom hide uses inherited parent ownership, not repeated disposal");FieldIndicatorOpacity.Hidden=false;w.AttrParent.Visible=true;Frame();Assert(Icon(m)==icon&&GameUi.Visible(icon),"Zoom reveal preserves same badge");
        w=new World();m=w.Add("Attr",World.Player(7,true));Scan(w);icon=Icon(m);m.Parent!.Children.Remove(m);m.Parent=null;Scan(w);Assert(icon.Disposed&&!m.Disposed,"Detached native plate removes only private badge");
        w=new World();m=w.Add("Attr",World.Player(8,true));Scan(w);icon=Icon(m);m.Disposed=true;Scan(w);Assert(icon.Disposed,"Disposed native plate cleans badge safely");
        w=new World();m=w.Add("Attr",World.Player(9,true));Scan(w);icon=Icon(m);w.Ui.Data["com_AttrInfos"]=new RuntimeObject("Parent"){Parent=w.Root};Scan(w);Assert(icon.Disposed&&!m.Disposed,"Replaced parent removes old owned icon only");
        w=new World();var stacked=World.Player(11,false,1);var stacks=new RuntimeObject("Reactive"){Data={{"Value",2}}};stacked.Get("Property")!.Data["CounterCount"]=new RuntimeObject("Stacks"){Data={{"property",stacks}}};h=w.Add("PlayerAttr",stacked);Scan(w);Assert(Shown==1,"A hero's counter stacks show the badge without CanCounter");stacks.Data["Value"]=0;Scan(w);Assert(Shown==0,"Zero counter stacks hide it");
        w=new World();m=w.Add("Attr",World.Player(10,false));Scan(w);Assert(NativeUi.Created.Count==0,"Counter false never fabricates artwork");m.Get("PlayerData")!.Get("Property")!.Data["Counter"]=null;Scan(w);Assert(NativeUi.Created.Count==0,"Unknown public counter is no icon");w.AttrParent.Children.Add(new RuntimeObject("Unknown"));Scan(w);Assert(NativeUi.Created.Count==0,"Unknown field children are never inspected as units");
        w=new World();var mover=World.Player(12,false,1);w.Players.Children.Add(mover);var scan=Product.GetMethod("Scan",BindingFlags.NonPublic|BindingFlags.Static)!;scan.Invoke(null,new object[]{true,true});var own=((IDictionary)Product.GetField("Plates",BindingFlags.NonPublic|BindingFlags.Static)!.GetValue(null)!).Values.Cast<object>().Single();
        object? Move()=>((RuntimeObject)own.GetType().GetField("Ui",BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(own)!).Data["move"];
        Assert(Move() is 0,"No star level, no level bonus");var stats=mover.Get("Property")!;var room=mover.Field("player")!;World.LevelTables();
        void Level(int hero,int level,int star){room.Data["characterConfig"]=new RuntimeObject("CharacterHandle"){Data={{"Id",RuntimeObject.Box(hero)}}};room.Data["PVEHeroLV"]=level;stats.Field("level")!.Data["Value"]=star;scan.Invoke(null,new object[]{true,true});}
        stats.Data["ExtraMovePoint"]=4;Level(307,6,1);Assert(Move() is 5,"The first star level's bonus joins the game's extra move");Level(307,6,3);Assert(Move() is 6,"the third one's too");
        stats.Data["ExtraMovePoint"]=-3;Level(307,3,3);Assert(Move() is -2,"a bonus above the PvE level stays out");Level(117,6,3);Assert(Move() is -3,"a character without a table keeps the game's number");
        room.Data["characterConfig"]=null;stats.Data["ExtraMovePoint"]=2;scan.Invoke(null,new object[]{true,true});Assert(Move() is 2,"so does a player not loaded yet");
        World.Tables.Clear();Level(118,6,3);Assert(Move() is 2&&Plugin.Diagnostics.Errors==1,"A table that cannot be read leaves the plate and the game's number");Level(307,6,3);Assert(Move() is 2&&Plugin.Diagnostics.Errors==1,"for the session, logged once");
        // A reconnect: the server sends the sources of the extra move, the game starts its number at 0.
        RuntimeObject Rejoined(long id,int type,params int[] moves){var made=World.Player(id,false,type);var sources=new RuntimeObject("Map");foreach(var move in moves)sources.Data[sources.Data.Count.ToString()]=new RuntimeObject("Source"){Data={{"MovePoint",move}}};
            made.Field("player")!.Data["Hero"]=new RuntimeObject("Hero"){Data={{"AdditionAttrs",sources}}};return made;}
        void Pass(){Time.unscaledTime+=1.1f;MoveRestore.Tick();scan.Invoke(null,new object[]{true,true});}
        w=new World();mover=Rejoined(13,1,4,2,-1,0);var beast=Rejoined(14,2,-3);var idle=Rejoined(15,2);w.Players.Children.AddRange(new[]{mover,beast,idle});w.Fight.Data["fightStatus"]=RuntimeObject.Box(true);Pass();
        stats=mover.Get("Property")!;Assert((int)stats.Data["ExtraMovePoint"]! ==5&&(int)stats.Field("ExtraAddMovePoint")!.Data["Value"]! ==6&&(int)stats.Field("ExtraMinusMovePoint")!.Data["Value"]! ==1,"A reconnect's extra move comes back, in a fight too");
        Assert((int)beast.Get("Property")!.Data["ExtraMovePoint"]! ==-3&&idle.Get("Property")!.Writes==0,"a monster's too, and one without sources is left alone");
        w.Fight.Data["fightStatus"]=RuntimeObject.Box(false);Pass();own=((IDictionary)Product.GetField("Plates",BindingFlags.NonPublic|BindingFlags.Static)!.GetValue(null)!).Values.Cast<object>().Single();Assert(Move() is 5,"the player's plate shows it");
        stats.Call("OnChangeExtraMovePoint",0,0);var writesOnce=stats.Writes;Pass();Pass();Assert((int)stats.Data["ExtraMovePoint"]! ==0&&stats.Writes==writesOnce,"The server's next change stays, 0 included");
        mover.Data["Property"]=mover.Field("player")!.Data["Property"]=Rejoined(16,1,2).Get("Property");Pass();Assert((int)mover.Get("Property")!.Data["ExtraMovePoint"]! ==5,"The next reconnect is restored again");
        var known=Rejoined(17,1,9);known.Get("Property")!.Call("OnChangeExtraMovePoint",3,0);w.Players.Children.Add(known);Pass();Assert((int)known.Get("Property")!.Data["ExtraMovePoint"]! ==3,"A number the game has already is not touched");
        // Seen late, a number that has become 0 again would be given the old sum: no gate of the plates may put the first look off.
        w=new World();mover=Rejoined(18,1,2);w.Players.Children.Add(mover);ModUi.IsOpen=true;Time.unscaledTime+=1.1f;PlayerIndicatorUi.Tick();Assert((int)mover.Get("Property")!.Data["ExtraMovePoint"]! ==2,"An open settings window does not wait");
        mover.Get("Property")!.Call("OnChangeExtraMovePoint",0,0);ModUi.IsOpen=false;Pass();Assert((int)mover.Get("Property")!.Data["ExtraMovePoint"]! ==0,"nor bring the old sum back when it closes");
        w=new World();mover=Rejoined(19,1,2);w.Players.Children.Add(mover);FieldIndicatorOpacity.Hidden=true;Time.unscaledTime+=1.1f;PlayerIndicatorUi.Tick();FieldIndicatorOpacity.Hidden=false;Assert((int)mover.Get("Property")!.Data["ExtraMovePoint"]! ==2,"nor does a far zoom");
        w=new World();mover=Rejoined(20,1,2);w.Players.Children.Add(mover);Plugin.PlayerIndicators.Value=false;Time.unscaledTime+=1.1f;PlayerIndicatorUi.Tick();Plugin.PlayerIndicators.Value=true;Pass();Assert(mover.Get("Property")!.Writes==0,"One first seen while the indicators are off stays the game's");
        PlayerIndicatorUi.Clear("fixture-end");Console.WriteLine("PASS "+checks+" actual-source field-counter assertions; no native/game/RPC executed.");return checks;
    }
}
}
