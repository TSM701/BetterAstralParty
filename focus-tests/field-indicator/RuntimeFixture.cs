#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace UnityEngine
{
    public readonly struct Vector2
    {
        public readonly float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public float sqrMagnitude => x * x + y * y;
        public static Vector2 operator -(Vector2 a, Vector2 b) => new(a.x - b.x, a.y - b.y);
        public static Vector2 operator *(Vector2 a, float d) => new(a.x * d, a.y * d);
        public static Vector2 up => new(0, 1);
    }
    public sealed class Camera
    {
        public Camera(IntPtr pointer) => throw new Exception("Unexpected field camera in input fixture");
        public bool enabled => false;
        public Vector3 WorldToScreenPoint(Vector3 point) => point;
    }
    public static class Screen { public static int height => throw new Exception("Unexpected screen read in input fixture"); }
    public readonly record struct Vector3(float x, float y, float z)
    {
        public static Vector3 zero => default;
    }
    public readonly record struct Color(float r, float g, float b);
    public static class Application { public static bool isFocused = true; }
    public static class Time { public static float unscaledTime, deltaTime = 1f / 60f; }
    public static class Input
    {
        public static bool Down, Up, Held;
        public static Vector3 mousePosition;
        public static bool GetMouseButtonDown(int button) => button == 0 && Down;
        public static bool GetMouseButtonUp(int button) => button == 0 && Up;
        public static bool GetMouseButton(int button) => button == 0 && Held;
    }
}

namespace FieldIndicatorInputTest
{
    using UnityEngine;

__PRODUCTION__

    internal sealed class RuntimeObject
    {
        private static int _next;
        internal readonly IntPtr Pointer = (IntPtr)(++_next);
        internal string TypeName => "UICom_AttrInfo";
        internal readonly Dictionary<string, object?> Values = new();
        internal int OpenCount;
        internal RuntimeObject() { Values["visible"] = true; }
        private static RuntimeObject Box(object? value)
        { var box = new RuntimeObject(); box.Values["value"] = value; return box; }
        internal T Field<T>(string name) where T : unmanaged => Field(name)!.Value<T>();
        internal RuntimeObject? Field(string name) => Get(name);
        internal RuntimeObject? Get(string name) => Values.TryGetValue(name, out var value) ? value as RuntimeObject : null;
        internal T Get<T>(string name) where T : unmanaged => Values.TryGetValue(name, out var value) ? (T)value! : default;
        internal T Value<T>() where T : unmanaged => (T)Values["value"]!;
        internal T Result<T>(string name) where T : unmanaged => Call(name)!.Value<T>();
        internal T Result<T, A>(string name, A arg) where T : unmanaged where A : unmanaged => Call(name, arg)!.Value<T>();
        internal T Result<T, A>(string name, A arg, RuntimeObject other) where T : unmanaged where A : unmanaged => Call(name, arg, other)!.Value<T>();
        internal string String() => (string)Values["value"]!;
        internal void Set(string name, object? value) => Values[name] = value;
        internal void SetField(string name, object? value) => Set(name, value);
        internal RuntimeObject? Call(string name, params object?[] args)
        {
            switch (name)
            {
                case "GetNick": return Box("fixture");
                case "SwitchInfo": return null;
                case "AddChild": ((RuntimeObject)args[0]!).Set("parent", this); return (RuntimeObject)args[0]!;
                case "OpenBuffInfo": OpenCount++; return null;
                default: throw new MissingMethodException(name);
            }
        }
        internal static IntPtr FindClass(string ns, string name) => name == "UIConfig" ? (IntPtr)1 : (IntPtr)2;
        internal static RuntimeObject? StaticField(IntPtr type, string name)
        {
            if (type == (IntPtr)1 && name == "clickDragSensitivity") return Box(5);
            throw new MissingFieldException(name);
        }
        internal static RuntimeObject? StaticCall(IntPtr type, string name, params object?[] args)
        {
            if (name != "CreateInstance") throw new MissingMethodException(name);
            var plate = new RuntimeObject();
            foreach (var field in new[] { "txt_Name", "txt_Number", "txt_HP", "graph_Line", "graph_Guide", "graph_Sign", "list_Buff", "graph_ShowBuff" })
                plate.Values[field] = new RuntimeObject();
            return plate;
        }
        internal static void RequireClasses(string feature, params (string Namespace, string Name)[] types) => throw new Exception("Unexpected home scan");
    }
    internal static class FieldMonsterSkills
    {
        internal static void Tick() { }
        internal static void Show(RuntimeObject ui, RuntimeObject player) { }
        internal static void Sweep() { }
        internal static void Hover() { }
        internal static void Hide() { }
        internal static void Clear(bool reset) { }
    }
    internal static class GameUi
    {
        internal static RuntimeObject? Root = new();
        internal static bool HomeAvailable = false;
        internal static RuntimeObject[] Path = Array.Empty<RuntimeObject>();
        internal static bool Visible(RuntimeObject? item) => item != null && !item.Get<bool>("isDisposed") && item.Get<bool>("visible");
        internal static IEnumerable<RuntimeObject> PointerPath() => Path;
        internal static bool FightOn(RuntimeObject? logic) => logic?.Get("fight")?.Field("fightStatus")?.Value<bool>() == true;
        internal static RuntimeObject? Find(RuntimeObject root, string type) => null;
        internal static void Dispose(RuntimeObject? item) => item?.Set("isDisposed", true);
    }
    internal static class FieldNameFont
    { internal static bool Apply(RuntimeObject label, RuntimeObject? ui) => true; }
    internal static class NativeUi
    {
        internal static RuntimeObject? Icon(RuntimeObject parent, string item, float x, float y, float size) => throw new Exception("Unexpected counter creation in click-only fixture");
        internal static void Position(RuntimeObject item, float x, float y, float scale) => throw new Exception("Unexpected counter layout in click-only fixture");
        internal static RuntimeObject Component(RuntimeObject parent, float width, float height) => throw new Exception("Unexpected layer creation in click-only fixture");
    }
    internal static class FieldZoomUi { internal static float IndicatorScale => 1f; internal static UnityEngine.Camera CameraOf(RuntimeObject camera) => new(camera.Pointer); }
    internal static class UnityMath
    {
        internal static UnityEngine.Vector2 V2(float x, float y) => new(x, y);
        internal static bool IsZero(UnityEngine.Vector3 v) => v.x * v.x + v.y * v.y + v.z * v.z < 1e-5f * 1e-5f;
    }
    internal static class PlateRest { internal static void Shown(RuntimeObject ui, bool changed) { } internal static void GuideMoved(RuntimeObject ui) { } }
    internal static class FieldMonsterPlates { internal static readonly List<RuntimeObject> Adopted=new(); internal static IReadOnlyList<RuntimeObject> Plates=>Adopted; }
    internal static class FieldStatePlates { internal static readonly List<RuntimeObject> Adopted=new(); internal static IReadOnlyList<RuntimeObject> Players=>Adopted; }
    internal sealed class FloatSetting { internal float Value = 1f; }
    internal static class VisibleCombatAdvisor
    { internal static bool IsPve(int map) => map == 2; }
    internal static class ModUi { internal static bool IsOpen; }
    internal static class FieldIndicatorOpacity { internal static bool Hidden; }
    internal static class IndicatorDetails { internal static bool Shown = false; internal static int ShowInfo(RuntimeObject plate) => 0; }
    internal static class FightPip { internal static bool ShowsField = false; }
    internal static class MoveRestore { internal static void Tick() { } }
    internal static class LevelMove { internal static int Of(RuntimeObject player, RuntimeObject property) => 0; }
    internal sealed class Setting { internal bool Value = true; }
    internal sealed class Diagnostics
    {
        internal bool IsRecording => false;
        internal void State(string key, string value) { }
        internal void Write(string value) { }
        internal void Error(string feature, Exception error) => throw new Exception("Unexpected diagnostic failure", error);
    }
    internal static class Plugin
    {
        internal static readonly Setting PlayerIndicators = new(), MonsterSkills = new();
        internal static readonly FloatSetting IndicatorHeight = new();
        internal static readonly Diagnostics Diagnostics = new();
    }
    internal static class Compatibility
    {
        internal static bool Allowed(string feature) => true;
        internal static void Block(string feature, Exception error, Action cleanup) => throw new Exception("Production Tick failed", error);
    }

    public static class Check
    {
        private static readonly Type Ui = typeof(PlayerIndicatorUi);
        private static readonly IDictionary Plates = (IDictionary)Ui.GetField("Plates", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
        private static int _checks;
        private static RuntimeObject Seed()
        {
            var owner = new RuntimeObject(); owner.Set("Id", 1L);
            var player = new RuntimeObject(); player.Set("player", owner);
            var plate = Activator.CreateInstance(Ui.GetNestedType("Plate", BindingFlags.NonPublic)!, BindingFlags.NonPublic | BindingFlags.Instance,
                null, new object[] { player, new RuntimeObject() }, null)!;
            var instance = (RuntimeObject)plate.GetType().GetField("Ui", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(plate)!;
            instance.Set("visible", true);
            Plates.Add(instance.Pointer, plate);
            Ui.GetField("_scanAt", BindingFlags.NonPublic | BindingFlags.Static)!.SetValue(null, float.PositiveInfinity);
            return instance;
        }
        private static void Frame(RuntimeObject? hit, float x, float y, bool down = false, bool held = false, bool up = false)
        {
            Input.Down = down; Input.Held = held; Input.Up = up; Input.mousePosition = new Vector3(x, y, 0);
            GameUi.Path = hit == null ? Array.Empty<RuntimeObject>() : new[] { hit.Field("graph_ShowBuff")!, hit };
            PlayerIndicatorUi.Tick();
        }
        private static void Assert(bool passed, string name)
        { if (!passed) throw new Exception("Field indicator input: " + name); _checks++; }
        private static RuntimeObject Reset()
        {
            Application.isFocused = true; Plugin.PlayerIndicators.Value = true; ModUi.IsOpen = false; GameUi.Root = new();
            FieldIndicatorOpacity.Hidden = false;
            PlayerIndicatorUi.Clear("fixture");
            return Seed();
        }
        public static void Run()
        {
            var plate = Reset(); Frame(plate, 100, 100, down: true, held: true); Frame(plate, 100, 100, up: true);
            Assert(plate.OpenCount == 1, "ordinary public-effect click remains available");
            plate = Reset(); Frame(plate, 100, 100, down: true, held: true); Frame(plate, 103, 102, held: true); Frame(plate, 103, 102, up: true);
            Assert(plate.OpenCount == 1, "sub-threshold jitter remains a click");
            plate = Reset(); Frame(plate, 100, 100, down: true, held: true); Frame(null, 130, 100, held: true); Frame(plate, 100, 100, held: true); Frame(plate, 100, 100, up: true);
            Assert(plate.OpenCount == 0, "a drag out and back cannot open the effect popup");
            plate = Reset(); Frame(plate, 100, 100, down: true, held: true); Frame(plate, 106, 100, up: true);
            Assert(plate.OpenCount == 0, "release-only movement cancels click");
            plate = Reset(); Frame(plate, 100, 100, down: true, held: true); Frame(plate, 105, 100, up: true);
            Assert(plate.OpenCount == 1, "exact native drag threshold remains inclusive for clicks");
            plate = Reset(); Frame(null, 100, 100, down: true, held: true); Frame(plate, 100, 100, up: true);
            Assert(plate.OpenCount == 0, "drag entering a player indicator does not acquire a click");
            plate = Reset(); var other = Seed(); Frame(plate, 100, 100, down: true, held: true); Frame(other, 100, 100, up: true);
            Assert(plate.OpenCount == 0 && other.OpenCount == 0, "releasing over another indicator does not activate either");
            plate = Reset(); Frame(plate, 100, 100, down: true, held: true); Frame(null, 100, 100, up: true);
            Assert(plate.OpenCount == 0, "release outside the originating indicator cancels click");
            plate = Reset(); Frame(plate, 100, 100, down: true, held: true); Application.isFocused = false; Frame(plate, 100, 100, held: true);
            Assert(PlayerIndicatorUi.ActivePlateCount == 1, "focus loss preserves passive player plates");
            Application.isFocused = true; Frame(plate, 100, 100, up: true);
            Assert(plate.OpenCount == 0, "focus restoration cannot revive a stale press");
            plate = Reset(); Frame(plate, 100, 100, down: true, held: true); Frame(plate, 100, 100); Frame(plate, 100, 100, up: true);
            Assert(plate.OpenCount == 0, "lost release clears pending click");
            plate = Reset(); Frame(plate, 100, 100, down: true, held: true); var root = GameUi.Root; GameUi.Root = null; Frame(plate, 100, 100, held: true);
            GameUi.Root = root; Frame(plate, 100, 100, up: true);
            Assert(plate.OpenCount == 0, "missing root cancels pending click without resurrecting it");
            plate = Reset(); Frame(plate, 100, 100, down: true, held: true); ModUi.IsOpen = true; Frame(plate, 100, 100, held: true);
            Assert(PlayerIndicatorUi.ActivePlateCount == 0, "opening settings clears owned plates");
            ModUi.IsOpen = false; plate = Seed(); Frame(plate, 100, 100, up: true);
            Assert(plate.OpenCount == 0, "settings closure cannot reuse a stale press");
            plate = Reset(); Frame(plate, 100, 100, down: true, held: true); Plugin.PlayerIndicators.Value = false; Frame(plate, 100, 100, held: true);
            Assert(PlayerIndicatorUi.ActivePlateCount == 0, "OFF clears owned plates");
            Plugin.PlayerIndicators.Value = true; plate = Seed(); Frame(plate, 100, 100, up: true);
            Assert(plate.OpenCount == 0, "re-enabling the setting does not revive a click");
            plate = Reset(); Frame(plate, 100, 100, down: true, held: true); plate.Field("graph_ShowBuff")!.Set("visible", false); Frame(plate, 100, 100, up: true);
            Assert(plate.OpenCount == 0, "hidden public-effect affordance does not open a popup");
            plate = Reset(); Frame(plate, 100, 100, down: true, held: true); PlayerIndicatorUi.Clear("fixture"); plate = Seed(); Frame(plate, 100, 100, up: true);
            Assert(plate.OpenCount == 0, "explicit cleanup cancels pending click");
            plate = Reset(); FieldIndicatorOpacity.Hidden = true;
            Ui.GetField("_scanAt", BindingFlags.NonPublic | BindingFlags.Static)!.SetValue(null, 0f);
            Frame(plate, 100, 100, down: true, held: true); Frame(plate, 100, 100, up: true);
            Assert(plate.OpenCount == 0 && PlayerIndicatorUi.ActivePlateCount == 1 && !plate.Get<bool>("isDisposed"),
                "zoom-hidden plates retain their clones without scan or cached-pointer clicks");
            FieldIndicatorOpacity.Hidden = false;
            Ui.GetField("_scanAt", BindingFlags.NonPublic | BindingFlags.Static)!.SetValue(null, float.PositiveInfinity);
            Frame(plate, 100, 100, down: true, held: true); Frame(plate, 100, 100, up: true);
            Assert(plate.OpenCount == 1, "a fresh click works after zoom reveal");
            plate = Reset(); Frame(plate, 100, 100, down: true, held: true);
            FieldIndicatorOpacity.Hidden = true; Frame(plate, 100, 100, held: true);
            FieldIndicatorOpacity.Hidden = false; Frame(plate, 100, 100, up: true);
            Assert(plate.OpenCount == 0, "zoom hide cancels a pending click before reveal");
            plate = Reset(); FieldIndicatorOpacity.Hidden = true; Plugin.PlayerIndicators.Value = false;
            Frame(plate, 100, 100);
            Assert(PlayerIndicatorUi.ActivePlateCount == 0, "setting OFF still disposes zoom-hidden clones");
            plate = Reset(); FieldIndicatorOpacity.Hidden = true; ModUi.IsOpen = true; Frame(plate, 100, 100);
            Assert(PlayerIndicatorUi.ActivePlateCount == 0, "settings still clear zoom-hidden clones");
            // Stacking on wanted places (issue #19): the lowest plate keeps its place, each higher one rises just clear of
            // every stacked or fixed plate it overlaps, ties go in list order, distant plates stay.
            var rects = new List<(float X, float Y, float Width, float Height)> { (0, 0, 10, 10), (0, 6, 10, 10), (50, 0, 10, 10) };
            PlayerIndicatorUi.StackRects(rects, null);
            Assert(rects[0].Y == -4 && rects[1].Y == 6 && rects[2].Y == 0, "the higher of two overlapping plates rises clear; distant plates stay");
            rects = new() { (0, 0, 10, 10) };
            PlayerIndicatorUi.StackRects(rects, new() { (0, 4, 10, 10) });
            Assert(rects[0].Y == -6, "a fixed monster plate lifts the hero plate clear of it");
            rects = new() { (0, 5, 10, 10), (0, 5, 10, 10), (0, 5, 10, 10), (3, 5, 20, 8) };
            PlayerIndicatorUi.StackRects(rects, null);
            Assert(rects[0].Y == 5 && rects[1].Y == -5 && rects[2].Y == -15 && rects[3].Y == -24, "a crowd on one spot stacks upward in list order, a wider plate clears all of it");
            var copy = new List<(float X, float Y, float Width, float Height)> { (0, 5, 10, 10), (0, 5, 10, 10), (0, 5, 10, 10), (3, 5, 20, 8) };
            PlayerIndicatorUi.StackRects(copy, null);
            var same = copy.Count == rects.Count;
            for (var i = 0; same && i < rects.Count; i++) same = copy[i] == rects[i];
            Assert(same, "the same wanted places always give the same stack");
            for (var i = 0; i < rects.Count; i++)
                for (var j = i + 1; j < rects.Count; j++)
                    Assert(Math.Abs(rects[i].Y - rects[j].Y) >= (rects[i].Height + rects[j].Height) * 0.5f - 0.01f
                        || Math.Abs(rects[i].X - rects[j].X) >= (rects[i].Width + rects[j].Width) * 0.5f - 0.01f, "no two stacked plates overlap");
            // Easing at UpdateOffset's rate toward a stack that does not change comes to rest: the shaking crowd of the
            // old split, which re-split current places after every ease, cannot recur.
            Assert(Math.Abs(PlayerIndicatorUi.LerpStep(1f / 60f) - 35f / 60f) < 1e-6f && PlayerIndicatorUi.LerpStep(1f) == 1f && PlayerIndicatorUi.LerpStep(0f) == 0f, "UpdateOffset's lerp step, clamped");
            var ys = new float[] { 5, 5, 5, 5 };
            for (var frame = 0; frame < 120; frame++)
            {
                var wanted = new List<(float X, float Y, float Width, float Height)> { (0, 5, 10, 10), (0, 5, 10, 10), (0, 5, 10, 10), (3, 5, 20, 8) };
                PlayerIndicatorUi.StackRects(wanted, null);
                for (var i = 0; i < ys.Length; i++) ys[i] += (wanted[i].Y - ys[i]) * PlayerIndicatorUi.LerpStep(1f / 60f);
            }
            var rested = (float[])ys.Clone();
            for (var i = 0; i < ys.Length; i++) ys[i] += (rects[i].Y - ys[i]) * PlayerIndicatorUi.LerpStep(1f / 60f);
            var still = true;
            for (var i = 0; i < ys.Length; i++) still &= Math.Abs(ys[i] - rects[i].Y) < 0.001f && ys[i] == rested[i];
            Assert(still, "a still crowd comes to rest on its stack and stays");
            Console.WriteLine("PASS: " + _checks + " production field-indicator input assertions; actual native rendering remains untested.");
        }
    }
}
