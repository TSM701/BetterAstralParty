namespace BetterAstralParty.Development;

internal static partial class TestCommands
{
    private const string GeneralCharacterNames0 = """""""
#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
namespace __NAMESPACE__ {
public class RuntimeObject {
    private static int next;
    public IntPtr Pointer = (IntPtr)(++next);
    public Dictionary<string, object> Props = new();
    public object? Scalar;
    public int Flushes;
    public RuntimeObject? Get(string key) => Props.TryGetValue(key, out var value)
        ? value as RuntimeObject ?? new RuntimeObject { Scalar = value } : null;
    public T Get<T>(string key) => Props.TryGetValue(key, out var value) ? (T)value : default!;
    public string? String() => (string?)Scalar;
    public T Value<T>() => (T)Scalar!;
    public void Set(string key, object value) => Props[key] = value;
    public RuntimeObject? Call(string method, params object[] args) {
        switch (method) {
            case "ContainsKey": return new RuntimeObject { Scalar = Props.ContainsKey((string)args[0]) };
            case "get_Item": return Get((string)args[0]);
            case "SetVar": Get("templateVars")!.Set((string)args[0], args[1]); return this;
            case "FlushVars": Flushes++; return null;
            default: throw new Exception(method);
        }
    }
}
static class Plugin {
    public static readonly Log Logger = new();
    public class Log { public void LogInfo(string value) {} }
}
static class CharacterNameTables { public static int Restores; public static void Restore() => Restores++; }
__NAMES__
public static class Check {
    private static readonly Dictionary<IntPtr, (RuntimeObject Label, string Property, string Original, string Applied)> Changed = new();
    private static readonly Dictionary<string, string> _names = new() { ["시장의 지배자"] = "파루난" };
    private static readonly Dictionary<string, string> _sentences = new() { ["시장의 지배자"] = "파루난" };
    private static int _language;
    private static bool _loggedApplied;
    private static readonly Stack<int> Pending = new();
__METHODS__
    static void Assert(bool value) { if (!value) throw new Exception("Character name regression"); }
    public static void Run() {
        foreach (var sentence in new[] { "선호 캐릭터: {data}", "Favorite character: {data}", "{data} / favorite" }) {
            var label = new RuntimeObject();
            var vars = new RuntimeObject();
            label.Set("text", sentence); label.Set("templateVars", vars);
            vars.Set("data", "시장의 지배자"); vars.Set("other", "untouched");
            Replace(label, "data"); Replace(label, "data");
            Assert(ReadLabel(label, "data") == "파루난" && label.Flushes == 1);
            Assert(label.Get("text")!.String() == sentence && vars.Get("other")!.String() == "untouched");
            RestoreAll(); Assert(ReadLabel(label, "data") == "시장의 지배자" && label.Flushes == 2);
            Replace(label, "data"); vars.Set("data", "다른 캐릭터");
            RestoreAll(); Assert(ReadLabel(label, "data") == "다른 캐릭터");
            vars.Set("data", "시장의 지배자"); Replace(label, "data");
            vars.Set("data", "시장의 지배자"); Replace(label, "data");
            Assert(ReadLabel(label, "data") == "파루난"); RestoreAll();
        }
        var plain = new RuntimeObject(); plain.Set("text", "시장의 지배자");
        Replace(plain, "text"); Assert(ReadLabel(plain, "text") == "파루난");
        RestoreAll(); Assert(ReadLabel(plain, "text") == "시장의 지배자");
        var missing = new RuntimeObject(); Replace(missing, "data");
        missing.Set("templateVars", new RuntimeObject()); Replace(missing, "data");
        Assert(missing.Flushes == 0 && Changed.Count == 0);
        // The assist vote's tip fills its epithet as template variable "target".
        var tip = new RuntimeObject(); var tipVars = new RuntimeObject();
        tip.Set("text", "{target} 지원"); tip.Set("templateVars", tipVars); tipVars.Set("target", "시장의 지배자");
        Replace(tip, "target"); Assert(ReadLabel(tip, "target") == "파루난" && tip.Get("text")!.String() == "{target} 지원");
        RestoreAll(); Assert(ReadLabel(tip, "target") == "시장의 지배자");
        // A sentence slot replaces the epithet inside the sentence and restores the whole sentence; a name slot leaves it.
        var desc = new RuntimeObject(); desc.Set("text", "시장의 지배자(으)로 50회 플레이하기");
        Replace(desc, "text"); Assert(ReadLabel(desc, "text") == "시장의 지배자(으)로 50회 플레이하기");
        Replace(desc, "text", true); Assert(ReadLabel(desc, "text") == "파루난(으)로 50회 플레이하기");
        Replace(desc, "text", true); Assert(ReadLabel(desc, "text") == "파루난(으)로 50회 플레이하기");
        var restores = CharacterNameTables.Restores;
        _language = 23; RestoreAll();
        Assert(ReadLabel(desc, "text") == "시장의 지배자(으)로 50회 플레이하기" && CharacterNameTables.Restores == restores + 1 && _language == -1);
    }
}
}
""""""";

    private const string GeneralRuntimeOverload0 = """""""
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
namespace BapOverloadFixture {
public static class RuntimeObject {
    private static readonly Dictionary<(IntPtr, string, int), IntPtr> Methods = new();
    private static readonly List<string> Notes = new();
    private static void Note(string text) => Notes.Add(text);
    private static string ClassName(IntPtr klass) => "Class" + klass;
    private sealed record Method(IntPtr Owner, string Name, string[] Params, IntPtr NamePointer);
    private static readonly List<Method> All = new();
    private static IntPtr Add(IntPtr owner, string name, params string[] types) { All.Add(new(owner, name, types, Marshal.StringToCoTaskMemUTF8(name))); return All.Count; }
    private static Method Of(IntPtr method) => All[(int)method - 1];
    private static class IL2CPP {
        internal static IntPtr il2cpp_class_get_methods(IntPtr klass, ref IntPtr iter) {
            for (var i = (int)iter; i < All.Count; i++) if (All[i].Owner == klass) { iter = i + 1; return i + 1; }
            iter = All.Count; return IntPtr.Zero;
        }
        internal static uint il2cpp_method_get_param_count(IntPtr method) => (uint)Of(method).Params.Length;
        internal static IntPtr il2cpp_method_get_name(IntPtr method) => Of(method).NamePointer;
        internal static IntPtr il2cpp_method_get_param(IntPtr method, uint index) => Marshal.StringToCoTaskMemUTF8(Of(method).Params[index]);
        internal static string il2cpp_type_get_name_(IntPtr type) => Marshal.PtrToStringUTF8(type)!;
        internal static IntPtr il2cpp_class_get_parent(IntPtr klass) => klass == 1 ? 2 : IntPtr.Zero;
    }
__OVERLOAD__
    private static void Check(bool value, string name) { if (!value) throw new Exception("Overload regression: " + name); }
    private static bool Fails(Func<IntPtr> pick) { try { pick(); return false; } catch (MissingMethodException) { return true; } catch (System.Reflection.AmbiguousMatchException) { return true; } }
    public static void Run() {
        IntPtr tips = 1, window = 2, twins = 3;
        var byId = Add(tips, "ShowTips", "System.Int32", "System.Single");
        Add(tips, "Hide");
        var byText = Add(tips, "ShowTips", "System.String", "System.Single");
        var show = Add(window, "Show", "System.String");
        Add(window, "ShowTips", "System.String", "System.Single");
        Add(twins, "Twin", "System.String"); Add(twins, "Twin", "System.String");
        string[] text = { "System.String", "System.Single" };
        Check(Overload(tips, "ShowTips", text) == byText, "the string overload, though the Int32 one comes first");
        Check(Overload(tips, "ShowTips", new[] { "System.Int32", "System.Single" }) == byId, "the Int32 overload by its own types");
        Check(Overload(tips, "Show", new[] { "System.String" }) == show, "a method the parent declares");
        Check(Fails(() => Overload(tips, "ShowTips", new[] { "System.Double", "System.Single" })), "no match fails");
        Check(Fails(() => Overload(tips, "ShowTips", new[] { "System.String" })), "another argument count fails");
        Check(Fails(() => Overload(twins, "Twin", new[] { "System.String" })), "two matches fail");
        Check(Notes.Contains("missing method Class1.ShowTips(System.Double,System.Single)") && Notes.Contains("method Class1.ShowTips/2"), "the access ledger names it");
        All.Clear();
        Check(Overload(tips, "ShowTips", text) == byText, "a found overload is kept");
    }
}
}
""""""";

    private const string GeneralRuntimeArguments0 = """""""
#nullable enable
using System;
using System.Collections.Generic;
namespace __NAMESPACE__ {
namespace UnityEngine {
    public struct Color {} public struct Vector2 {} public struct Vector3 {}
    public struct Quaternion { public float x, y, z, w; }
    public struct Rect { public float x, y, width, height; }
}
public struct NullableRect { public bool HasValue; public UnityEngine.Rect Value; }
public unsafe class RuntimeObject {
    private static long Counted(IntPtr method) => 0; private static void Called(IntPtr method, long began) { }
    private static readonly Dictionary<IntPtr, Type> Types = new();
    public IntPtr Class { get; }
    public IntPtr Pointer { get; }
    public RuntimeObject(Type type) { Class = Id(type); }
    public RuntimeObject(IntPtr pointer) { Pointer = pointer; }
    private static RuntimeObject? Wrap(IntPtr pointer) => pointer == IntPtr.Zero ? null : new(pointer);
    private static IntPtr MethodInfo(IntPtr klass, string name, int count) => klass;
    private static UnityEngine.Quaternion Captured;
    private static double CapturedDouble;
    private static long CapturedLong;
    private static bool CapturedFlag;
    private static UnityEngine.Rect CapturedRect;
    private static (int Flag, int Value, int Size) _nullableRect, GridLayout = (0, 4, 20);
    private static Type ParamType = typeof(UnityEngine.Quaternion);
    private static IntPtr Id(Type type) {
        foreach (var entry in Types) if (entry.Value == type) return entry.Key;
        var id = (IntPtr)(Types.Count + 1); Types.Add(id, type); return id;
    }
    private static IntPtr FindClass(string ns, string name) => Id(Type.GetType(ns + "." + name, true)!);
    private static void CheckValue<T>(IntPtr klass) where T : unmanaged {
        if (Types[klass] != typeof(T)) throw new InvalidCastException();
    }
    private static void CheckNullableRect(IntPtr klass) {
        if (Types[klass] != typeof(NullableRect)) throw new InvalidCastException();
        _nullableRect = GridLayout;
    }
    private static class IL2CPP {
        internal static bool il2cpp_type_is_byref(IntPtr type) => Types[type].IsByRef;
        internal static IntPtr il2cpp_class_from_type(IntPtr type) => type;
        internal static bool il2cpp_class_is_valuetype(IntPtr type) => Types[type].IsValueType;
        internal static bool il2cpp_class_is_assignable_from(IntPtr target, IntPtr value) => Types[target].IsAssignableFrom(Types[value]);
        internal static string il2cpp_type_get_name_(IntPtr type) => Types[type].FullName!;
        internal static IntPtr ManagedStringToIl2Cpp(string text) => Id(typeof(string));
        internal static int Held, HeldInCall;
        internal static IntPtr il2cpp_field_get_type(IntPtr field) => Id(ParamType);
        internal static void il2cpp_field_set_value(IntPtr instance, IntPtr field, void* value) => HeldInCall = Held;
        internal static IntPtr il2cpp_gchandle_new(IntPtr value, bool pinned) { Held++; return value; }
        internal static void il2cpp_gchandle_free(IntPtr handle) => Held--;
        internal static IntPtr il2cpp_method_get_param(IntPtr method, uint index) => Id(ParamType);
        internal static IntPtr il2cpp_runtime_invoke(IntPtr method, IntPtr instance, void** args, ref IntPtr exception) {
            if (ParamType == typeof(double)) CapturedDouble = *(double*)args[0];
            else if (ParamType == typeof(long)) CapturedLong = *(long*)args[0];
            else if (ParamType == typeof(UnityEngine.Rect)) CapturedRect = *(UnityEngine.Rect*)args[0];
            else if (ParamType == typeof(string)) HeldInCall = Held;
            else if (ParamType == typeof(NullableRect)) {
                var raw = (byte*)args[0];
                CapturedFlag = raw[GridLayout.Flag] == 1;
                CapturedRect = *(UnityEngine.Rect*)(raw + GridLayout.Value);
            }
            else Captured = *(UnityEngine.Quaternion*)args[0];
            return IntPtr.Zero;
        }
    }
__CHECK_ARGUMENT__
__INVOKE__
__SET_STRING__
    private static IntPtr FieldInfo(IntPtr klass, string name) => klass;
    private static bool Accepts(Type target, object? value) {
        try { CheckArgument(Id(target), value); return true; }
        catch (InvalidCastException) { return false; }
    }
    public static bool AcceptsObjectString() => Accepts(typeof(object), "중첩·진행 3 · 남은 턴 2");
    public static bool AcceptsQuaternion() => Accepts(typeof(UnityEngine.Quaternion), new UnityEngine.Quaternion());
    public static bool InvokesQuaternion() {
        var value = new UnityEngine.Quaternion { x = .125f, y = -.25f, z = .5f, w = 1 };
        try { Invoke((IntPtr)1, IntPtr.Zero, "QuaternionProbe", new object?[] { value }); }
        catch (ArgumentException) { return false; }
        catch (InvalidCastException) { return false; }
        return Captured.x == value.x && Captured.y == value.y && Captured.z == value.z && Captured.w == value.w;
    }
    // GSlider.value/max are System.Double; the settings marker slider writes them.
    public static bool AcceptsDouble() => Accepts(typeof(double), .375d);
    public static bool InvokesDouble() {
        ParamType = typeof(double);
        try { Invoke((IntPtr)1, IntPtr.Zero, "DoubleProbe", new object?[] { 62.5d }); }
        catch (ArgumentException) { return false; }
        catch (InvalidCastException) { return false; }
        finally { ParamType = typeof(UnityEngine.Quaternion); }
        return CapturedDouble == 62.5d;
    }
    // BattleLogic.GetPlayerDataById takes a System.Int64 player ID; all 64 bits must arrive.
    public static bool AcceptsLong() => Accepts(typeof(long), 0x7FFF_FFFF_0000_0001L);
    public static bool InvokesLong() {
        ParamType = typeof(long);
        try { Invoke((IntPtr)1, IntPtr.Zero, "LongProbe", new object?[] { 0x7FFF_FFFF_0000_0001L }); }
        catch (ArgumentException) { return false; }
        catch (InvalidCastException) { return false; }
        finally { ParamType = typeof(UnityEngine.Quaternion); }
        return CapturedLong == 0x7FFF_FFFF_0000_0001L;
    }
    // FairyGUI.NTexture(NTexture, Rect, bool) takes the atlas region as a plain UnityEngine.Rect: all four floats must arrive.
    public static bool AcceptsRect() => Accepts(typeof(UnityEngine.Rect), new UnityEngine.Rect { x = 4, y = 6, width = 58, height = 60 });
    public static bool InvokesRect() {
        ParamType = typeof(UnityEngine.Rect); CapturedRect = default;
        try { Invoke((IntPtr)1, IntPtr.Zero, "RegionProbe", new object?[] { new UnityEngine.Rect { x = 4, y = 6, width = 58, height = 60 } }); }
        catch (ArgumentException) { return false; }
        catch (InvalidCastException) { return false; }
        finally { ParamType = typeof(UnityEngine.Quaternion); }
        return CapturedRect.x == 4 && CapturedRect.y == 6 && CapturedRect.width == 58 && CapturedRect.height == 60;
    }
    // FairyGUI.Image.scale9Grid takes System.Nullable<UnityEngine.Rect>: the flag and all four floats must arrive.
    public static bool AcceptsNullableRect() => Accepts(typeof(NullableRect), new NullableRect { HasValue = true, Value = new UnityEngine.Rect { x = 25, y = 25, width = 2, height = 2 } });
    // Written where the runtime's fields sit: the in-game order (flag first) and the reverse.
    public static bool InvokesNullableRect() {
        foreach (var layout in new[] { (0, 4, 20), (16, 0, 20) }) {
            GridLayout = layout; CapturedFlag = false; CapturedRect = default;
            ParamType = typeof(NullableRect);
            var grid = new NullableRect { HasValue = true, Value = new UnityEngine.Rect { x = 25, y = 27, width = 2, height = 3 } };
            try { Invoke((IntPtr)1, IntPtr.Zero, "GridProbe", new object?[] { grid }); }
            catch (ArgumentException) { return false; }
            catch (InvalidCastException) { return false; }
            finally { ParamType = typeof(UnityEngine.Quaternion); GridLayout = (0, 4, 20); }
            if (!CapturedFlag || CapturedRect.x != 25 || CapturedRect.y != 27 || CapturedRect.width != 2 || CapturedRect.height != 3) return false;
        }
        return true;
    }
    public static void Run() {
        foreach (var target in new[] { typeof(string), typeof(object), typeof(IComparable), typeof(IEnumerable<char>) })
            foreach (var text in new[] { "", "중첩·진행 3 · 남은 턴 2" })
                if (!Accepts(target, text)) throw new Exception("Valid string reference rejected: " + target);
        foreach (var target in new[] { typeof(int), typeof(bool), typeof(float), typeof(Type), typeof(string[]), typeof(IEnumerable<int>), typeof(string).MakeByRefType() })
            if (Accepts(target, "text")) throw new Exception("Invalid string reference accepted: " + target);
        if (!Accepts(typeof(object), new RuntimeObject(typeof(string))) || !Accepts(typeof(int), 3)
            || Accepts(typeof(float), 3) || Accepts(typeof(string), new RuntimeObject(typeof(object)))
            || !Accepts(typeof(string), null) || Accepts(typeof(int), null))
            throw new Exception("Other argument guards changed");
        try { CheckArgument(IntPtr.Zero, "text"); throw new Exception("Missing metadata accepted"); }
        catch (InvalidCastException) { }
        if (!AcceptsQuaternion() || !InvokesQuaternion()) throw new Exception("Quaternion check/marshaling failed");
        foreach (var target in new[] { typeof(UnityEngine.Vector3), typeof(object), typeof(UnityEngine.Quaternion).MakeByRefType() })
            if (Accepts(target, new UnityEngine.Quaternion())) throw new Exception("Invalid Quaternion target accepted");
        if (!AcceptsDouble() || !InvokesDouble()) throw new Exception("Double check/marshaling failed");
        if (Accepts(typeof(float), .5d) || Accepts(typeof(double), .5f) || Accepts(typeof(double), 1)) throw new Exception("Double guard is not exact");
        if (!AcceptsLong() || !InvokesLong()) throw new Exception("Int64 check/marshaling failed");
        if (Accepts(typeof(int), 5L) || Accepts(typeof(long), 5) || Accepts(typeof(double), 5L) || Accepts(typeof(long), null)) throw new Exception("Int64 guard is not exact");
        if (!AcceptsNullableRect() || !InvokesNullableRect()) throw new Exception("Nullable<Rect> check/marshaling failed");
        if (!AcceptsRect() || !InvokesRect()) throw new Exception("Rect check/marshaling failed");
        if (Accepts(typeof(NullableRect), new UnityEngine.Rect()) || Accepts(typeof(UnityEngine.Quaternion), new UnityEngine.Rect()) || Accepts(typeof(UnityEngine.Rect), null)) throw new Exception("Rect guard is not exact");
        // Strings made for a call are held while it runs and let go after it, also when a later argument is refused.
        ParamType = typeof(string);
        Invoke((IntPtr)1, IntPtr.Zero, "StringProbe", new object?[] { "a", "b" });
        if (IL2CPP.HeldInCall != 2 || IL2CPP.Held != 0) throw new Exception("Call strings are not held exactly while the call runs");
        try { Invoke((IntPtr)1, IntPtr.Zero, "StringProbe", new object?[] { "a", 3 }); throw new Exception("Invalid second argument accepted"); }
        catch (InvalidCastException) { }
        if (IL2CPP.Held != 0) throw new Exception("A refused call keeps its strings held");
        IL2CPP.HeldInCall = 0;
        new RuntimeObject((IntPtr)1).SetField("StringProbe", "a");
        if (IL2CPP.HeldInCall != 1 || IL2CPP.Held != 0) throw new Exception("A field's string is not held exactly while it is written");
        ParamType = typeof(UnityEngine.Quaternion);
        if (Accepts(typeof(UnityEngine.Rect), new NullableRect()) || Accepts(typeof(object), new NullableRect()) || Accepts(typeof(NullableRect), null)) throw new Exception("Nullable<Rect> guard is not exact");
    }
}
}
""""""";

    // RuntimeObject's allocation-free call forms against stub metadata that records each argument's bytes (2026-11-13).
    private const string GeneralRuntimeGeneric0 = """""""
#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
namespace BapGenericFixture {
namespace UnityEngine { public struct Vector2 { public float x, y; } }
public struct NullableRect { public bool HasValue; public float Value; }
public unsafe class RuntimeObject {
    private static readonly Dictionary<IntPtr, Type> Types = new();
    private static readonly HashSet<IntPtr> CheckedReferences = new();
    private static readonly Dictionary<string, string> Getters = new(), Setters = new();
    public IntPtr Class { get; } = Id(typeof(object));
    public IntPtr Pointer { get; }
    public RuntimeObject(IntPtr pointer) { Pointer = pointer; }
    private static Type[] Params = Array.Empty<Type>();
    private static Type Return = typeof(void);
    private static string? Fallback;
    private static readonly List<string> Captured = new();
    private static readonly IntPtr Buffer = Marshal.AllocHGlobal(32);
    private static IntPtr Id(Type type) {
        foreach (var entry in Types) if (entry.Value == type) return entry.Key;
        var id = (IntPtr)(Types.Count + 1); Types.Add(id, type); return id;
    }
    private static IntPtr ClassOf(IntPtr pointer) => Id(typeof(object));
    private static IntPtr MethodInfo(IntPtr klass, string name, int count) {
        if (count != Params.Length) throw new MissingMethodException(name);
        return (IntPtr)1000;
    }
    private static string Accessor(Dictionary<string, string> names, string prefix, string property) => prefix + property;
    private static void CheckValue<T>(IntPtr klass) where T : unmanaged {
        if (Types[klass] != typeof(T)) throw new InvalidCastException(typeof(T).Name);
    }
    private static void CheckArgument(IntPtr type, object? value) {
        if (Types[type].IsValueType ? value is not null : value is not null and not RuntimeObject) throw new InvalidCastException("argument");
    }
    private static RuntimeObject? Wrap(IntPtr pointer) => pointer == IntPtr.Zero ? null : new(pointer);
    // Plain and computed getters and GetChildAt (RuntimeObject.PlainOffset, ComputedKind): none of this fixture's methods.
    private const int ChildAt = 6;
    private static int ComputedKind(IntPtr method, string name) => 0;
    private static IntPtr ChildAtOf(IntPtr component, int index) => IntPtr.Zero;
    private static int PlainOffset(IntPtr method, string property) => -1;
    private static long Counted(IntPtr method) => 0; private static void Called(IntPtr method, long began) { }
    private static int ChainOffset(IntPtr method, string property, out string next) { next = ""; return -1; }
    private static (int First, int Second) GuardOffset(IntPtr method, string name) => (-1, -1);
    private static bool Computed<T>(IntPtr method, string property, IntPtr instance, out T value) where T : unmanaged { value = default; return false; }
    // The params form: reached only for Nullable<Rect> and calls the generic forms do not take.
    public RuntimeObject? Call(string method, params object?[] args) { Fallback = method; return null; }
    private static string S(float value) => value.ToString(CultureInfo.InvariantCulture);
    private static class IL2CPP {
        internal static IntPtr il2cpp_method_get_param(IntPtr method, uint index) => Id(Params[index]);
        internal static IntPtr il2cpp_method_get_return_type(IntPtr method) => Id(Return);
        internal static bool il2cpp_type_is_byref(IntPtr type) => Types[type].IsByRef;
        internal static IntPtr il2cpp_class_from_type(IntPtr type) => type;
        internal static bool il2cpp_class_is_valuetype(IntPtr klass) => Types[klass].IsValueType;
        internal static IntPtr il2cpp_object_unbox(IntPtr value) => value;
        internal static IntPtr il2cpp_runtime_invoke(IntPtr method, IntPtr instance, void** args, ref IntPtr exception) {
            for (var i = 0; i < Params.Length; i++) {
                var type = Params[i];
                if (type == typeof(float)) Captured.Add("f" + S(*(float*)args[i]));
                else if (type == typeof(int)) Captured.Add("i" + *(int*)args[i]);
                else if (type == typeof(bool)) Captured.Add("b" + *(byte*)args[i]);
                else if (type == typeof(UnityEngine.Vector2)) { var v = *(UnityEngine.Vector2*)args[i]; Captured.Add("v" + S(v.x) + "," + S(v.y)); }
                else Captured.Add("o" + (long)(IntPtr)args[i]);
            }
            Captured.Add("@" + (long)instance);
            return Return == typeof(void) ? IntPtr.Zero : Buffer;
        }
    }
__GENERIC__
    private static void Reset(Type result, params Type[] parameters) { Params = parameters; Return = result; Fallback = null; Captured.Clear(); CheckedReferences.Clear(); }
    private static string Seen => string.Join("|", Captured);
    private static void Expect(bool ok, string reason) { if (!ok) throw new Exception(reason + " / " + Seen); }
    private static bool Refuses<E>(Action action) where E : Exception { try { action(); return false; } catch (E) { return true; } }
    public static void Run() {
        var plate = new RuntimeObject((IntPtr)0x40);
        var layer = new RuntimeObject((IntPtr)0x55);
        // The compiler picks the allocation-free forms for the existing call shapes, and each value arrives whole.
        Reset(typeof(void), typeof(float), typeof(float));
        plate.Call("SetXY", 1.5f, -2.25f);
        Expect(Fallback == null && Seen == "f1.5|f-2.25|@64", "Two floats bind the generic form");
        Reset(typeof(void), typeof(UnityEngine.Vector2));
        plate.Call("UpdateOffset", new UnityEngine.Vector2 { x = 3, y = -4 });
        Expect(Fallback == null && Seen == "v3,-4|@64", "A Vector2 binds the generic form");
        Reset(typeof(void), typeof(bool));
        plate.Set("visible", true);
        Expect(Fallback == null && Seen == "b1|@64", "Set with a bool binds the generic form");
        Reset(typeof(void), typeof(UnityEngine.Vector2), typeof(object));
        plate.Call("RootToLocal", new UnityEngine.Vector2 { x = 7, y = 8 }, layer);
        Expect(Fallback == null && Seen == "v7,8|o85|@64", "A value and an object pass the value bytes and the object pointer");
        // The exact guards stay: another value type, a by-ref parameter and an object for a value parameter are refused.
        Reset(typeof(void), typeof(float));
        Expect(Refuses<InvalidCastException>(() => plate.Call("SetX", 3)), "An int is refused for a float parameter");
        Reset(typeof(void), typeof(float).MakeByRefType());
        Expect(Refuses<InvalidCastException>(() => plate.Call("SetX", 3f)), "A by-ref parameter is refused");
        Reset(typeof(void), typeof(UnityEngine.Vector2), typeof(float));
        Expect(Refuses<InvalidCastException>(() => plate.Call("Pair", new UnityEngine.Vector2(), layer)), "An object is refused for a value parameter");
        // Nullable<Rect> keeps its own runtime layout through the params form.
        Reset(typeof(void), typeof(NullableRect));
        plate.Set("scale9Grid", new NullableRect { HasValue = true });
        Expect(Fallback == "set_scale9Grid" && Captured.Count == 0, "Nullable<Rect> goes back to the params form");
        // Result<T> unboxes a value result and checks its type before calling.
        *(UnityEngine.Vector2*)Buffer = new UnityEngine.Vector2 { x = 11, y = 12 };
        Reset(typeof(UnityEngine.Vector2), typeof(UnityEngine.Vector2));
        var local = layer.Result<UnityEngine.Vector2, UnityEngine.Vector2>("GlobalToLocal", new UnityEngine.Vector2 { x = 1, y = 2 });
        Expect(local.x == 11 && local.y == 12 && Seen == "v1,2|@85", "Result<T> unboxes the value result");
        Reset(typeof(float), typeof(UnityEngine.Vector2));
        Expect(Refuses<InvalidCastException>(() => layer.Result<UnityEngine.Vector2, UnityEngine.Vector2>("GlobalToLocal", new UnityEngine.Vector2())) && Captured.Count == 0,
            "Result<T> refuses another return type before calling");
        // StaticResult<T> passes one object to a static method: no instance, the same type guards.
        *(bool*)Buffer = true;
        Reset(typeof(bool), typeof(object));
        Expect(StaticResult<bool>((IntPtr)1, "IsTweening", layer) && Seen == "o85|@0", "StaticResult passes the object and no instance");
        Reset(typeof(float), typeof(object));
        Expect(Refuses<InvalidCastException>(() => StaticResult<bool>((IntPtr)1, "IsTweening", layer)) && Captured.Count == 0, "StaticResult refuses another return type before calling");
        Reset(typeof(bool), typeof(int));
        Expect(Refuses<InvalidCastException>(() => StaticResult<bool>((IntPtr)1, "IsTweening", layer)) && Captured.Count == 0, "StaticResult refuses an object for a value parameter");
        // Pointer forms: a reference result's pointer, getters on a bare pointer, and no call on a null one.
        Reset(typeof(object), typeof(int));
        Expect(layer.CallPointer("GetChildAt", 2) == Buffer && Seen == "i2|@85", "CallPointer returns the reference result's pointer");
        Reset(typeof(UnityEngine.Vector2), typeof(int));
        Expect(Refuses<InvalidCastException>(() => layer.CallPointer("GetChildAt", 2)), "CallPointer refuses a value result");
        *(bool*)Buffer = true;
        Reset(typeof(bool));
        Expect(GetOf<bool>((IntPtr)0x66, "visible") && Seen == "@102", "GetOf reads a value getter on a bare pointer");
        Reset(typeof(object));
        Expect(GetPointerOf((IntPtr)0x66, "parent") == Buffer, "GetPointerOf returns the reference getter's pointer");
        Reset(typeof(bool));
        Expect(Refuses<NullReferenceException>(() => GetOf<bool>(IntPtr.Zero, "visible")) && Captured.Count == 0, "No getter runs on a null pointer");
    }
}
}
""""""";

    // RuntimeObject.CheckNullableRect against metadata shaped like the runtime's System.Nullable<UnityEngine.Rect>.
    private const string GeneralNullableRectLayout0 = """""""
#nullable enable
using System;
using System.Collections.Generic;
namespace BapNullableRect {
namespace UnityEngine { public struct Rect { public float x, y, width, height; } }
public struct NullableRect { public bool HasValue; public UnityEngine.Rect Value; }
public unsafe class RuntimeObject {
    private static readonly HashSet<(IntPtr, Type)> CheckedValues = new();
    private static string Noted = "";
    private static void Note(string entry) => Noted = entry;
    private static (int Flag, int Value, int Size) _nullableRect = (-1, -1, 0);
    private static string ClassName(IntPtr klass) => Namespace + "." + Name;
    private static string Namespace = "", Name = "", FlagType = "", ValueType = "";
    private static bool IsValueType, HasFlag, HasValueField;
    private static int Size;
    private static uint FlagOffset, ValueOffset;
    private static class IL2CPP {
        internal static bool il2cpp_class_is_valuetype(IntPtr klass) => IsValueType;
        internal static string il2cpp_class_get_namespace_(IntPtr klass) => Namespace;
        internal static string il2cpp_class_get_name_(IntPtr klass) => Name;
        internal static IntPtr il2cpp_class_get_field_from_name(IntPtr klass, string name) =>
            name == "hasValue" && HasFlag ? (IntPtr)1 : name == "value" && HasValueField ? (IntPtr)2 : IntPtr.Zero;
        internal static IntPtr il2cpp_field_get_type(IntPtr field) => field;
        internal static string il2cpp_type_get_name_(IntPtr type) => type == (IntPtr)1 ? FlagType : ValueType;
        internal static int il2cpp_class_value_size(IntPtr klass, ref uint alignment) => Size;
        internal static uint il2cpp_field_get_offset(IntPtr field) => field == (IntPtr)1 ? FlagOffset : ValueOffset;
    }
__CHECK__
    private static string Refusal = "";
    private static bool Accepts(IntPtr klass) {
        CheckedValues.Clear(); _nullableRect = (-1, -1, 0); Refusal = "";
        try { CheckNullableRect(klass); return true; }
        catch (InvalidCastException ex) { Refusal = ex.Message; return false; }
    }
    // The runtime's own layout: hasValue at 0 and value at 4 after the boxed header, 20 bytes.
    private static void Runtime() {
        Namespace = "System"; Name = "Nullable`1"; FlagType = "System.Boolean"; ValueType = "UnityEngine.Rect";
        IsValueType = HasFlag = HasValueField = true; Size = 20;
        FlagOffset = (uint)(2 * IntPtr.Size); ValueOffset = FlagOffset + 4;
    }
    public static void Run() {
        var header = (uint)(2 * IntPtr.Size);
        // Accepted layouts and where the flag and the Rect are written.
        foreach (var (flagAt, valueAt, size, expected) in new[] {
            (header, header + 4, 20, (0, 4, 20)), (0u, 4u, 20, (0, 4, 20)), (header + 16, header, 20, (16, 0, 20)), (header, header + 8, 24, (0, 8, 24)) })
        {
            Runtime(); FlagOffset = flagAt; ValueOffset = valueAt; Size = size;
            if (!Accepts((IntPtr)7) || _nullableRect != expected || !Noted.Contains("hasValue System.Boolean", StringComparison.Ordinal))
                throw new Exception("Runtime Nullable<Rect> layout rejected or misread: " + flagAt + "/" + valueAt + " " + Refusal);
        }
        if (Accepts(IntPtr.Zero)) throw new Exception("Missing class accepted");
        foreach (var change in new Action[] {
            () => Namespace = "Il2CppSystem", () => Name = "Nullable", () => FlagType = "System.Int32", () => ValueType = "UnityEngine.Vector4",
            () => IsValueType = false, () => Size = 40, () => Size = 18, () => HasFlag = false, () => HasValueField = false,
            () => FlagOffset = ValueOffset + 4 })
        {
            Runtime(); change();
            if (Accepts((IntPtr)7)) throw new Exception("Mismatched Nullable<Rect> layout accepted");
        }
        // A refusal names what it saw, so a runtime log shows which part differs.
        Runtime(); ValueType = "UnityEngine.Vector4";
        if (Accepts((IntPtr)7) || !Refusal.Contains("value UnityEngine.Vector4 at", StringComparison.Ordinal)) throw new Exception("Refusal does not name the layout: " + Refusal);
    }
}
}
""""""";

    // RuntimeObject's handles and their owners (2026-12-25) against a handle table: each is freed once, and only after its wrapper is gone.
    private const string GeneralRuntimeOwners0 = """""""
#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
namespace BapOwnersFixture {
namespace Il2CppSystem { internal sealed class Object { internal IntPtr Pointer = IntPtr.Zero; } }
internal sealed unsafe class RuntimeObject {
    private static bool _counting = true;
    private static long _boxedMade, _sharedMade, _directMade;
    private readonly object _owner;
    internal IntPtr Pointer { get; }
    private static class IL2CPP {
        internal static readonly Dictionary<IntPtr, IntPtr> Live = new();
        internal static int Wrong;
        private static int _next;
        internal static IntPtr il2cpp_gchandle_new(IntPtr value, bool pinned) { lock (Live) { var handle = (IntPtr)(++_next); Live[handle] = value; return handle; } }
        internal static void il2cpp_gchandle_free(IntPtr handle) { lock (Live) if (!Live.Remove(handle)) Wrong++; }
        // Pointers under 1000 are ordinary objects, those over it boxed values; 1 is the empty string.
        internal static IntPtr il2cpp_object_get_class(IntPtr pointer) => pointer == (IntPtr)1 ? (IntPtr)1 : (long)pointer < 1000 ? (IntPtr)2 : (IntPtr)3;
        internal static bool il2cpp_class_is_valuetype(IntPtr klass) => klass == (IntPtr)3;
        internal static IntPtr ManagedStringToIl2Cpp(string text) => (IntPtr)1;
    }
__OWNERS__
__SHARED__
    private static int Held(Func<long, bool> which) { lock (IL2CPP.Live) return IL2CPP.Live.Values.Count(value => which((long)value)); }
    private static void Collect() { for (var i = 0; i < 3; i++) { GC.Collect(); GC.WaitForPendingFinalizers(); } }
    [MethodImpl(MethodImplOptions.NoInlining)] private static RuntimeObject Boxes(int count, int keep) {
        RuntimeObject? kept = null;
        for (var i = 0; i < count; i++) { var made = Shared((IntPtr)(1000 + i)); if (i == keep) kept = made; }
        return kept!;
    }
    [MethodImpl(MethodImplOptions.NoInlining)] private static RuntimeObject Objects() {
        var first = Shared((IntPtr)10);
        for (var i = 0; i < 20; i++) { Shared((IntPtr)(11 + i)); _ = new RuntimeObject((IntPtr)10); }
        if (!ReferenceEquals(first, Shared((IntPtr)10))) throw new Exception("A living object's wrapper is not shared");
        return first;
    }
    [MethodImpl(MethodImplOptions.NoInlining)] private static void Phase() {
        var box = Boxes(3 * 64 + 5, 70);
        var item = Objects();
        Collect();
        // The batch of the kept one (64 to 127) and the one being filled stay; of the objects only the kept one's handle.
        if (Held(value => value >= 1000) != 64 + 5 || Held(value => value == (long)box.Pointer) != 1) throw new Exception("Boxed values are freed at the wrong time: " + Held(value => value >= 1000));
        if (Held(value => value < 1000) != 1 || Held(value => value == (long)item.Pointer) != 1) throw new Exception("Objects are freed at the wrong time: " + Held(value => value < 1000));
        GC.KeepAlive(box); GC.KeepAlive(item);
    }
    public static void Run() {
        Phase();
        Collect();
        if (Held(_ => true) != 5) throw new Exception("Handles outlive their wrappers: " + Held(_ => true));
        Again();
        if (IL2CPP.Wrong != 0) throw new Exception("A handle was freed twice");
        if (_boxedMade != 3 * 64 + 5 || _sharedMade != 22 || _directMade != 20) throw new Exception($"Wrappers miscounted: {_boxedMade} {_sharedMade} {_directMade}");
        foreach (var make in new Func<RuntimeObject>[] { () => new RuntimeObject(IntPtr.Zero), () => Shared(IntPtr.Zero) })
            try { make(); throw new Exception("Null pointer accepted"); } catch (NullReferenceException) { }
    }
    // A dead entry gives a new wrapper with a handle of its own.
    [MethodImpl(MethodImplOptions.NoInlining)] private static void Again() {
        var again = Shared((IntPtr)10);
        if (Held(value => value == 10) != 1) throw new Exception("A wrapper made anew holds no handle");
        GC.KeepAlive(again);
    }
}
}
""""""";

    private const string GeneralRuntimeGetters0 = """""""
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
public unsafe class GetterProbe {
    static readonly Dictionary<string,string> Getters = new();
    static readonly HashSet<(IntPtr, Type)> CheckedFields = new();
    static readonly IntPtr Storage = Marshal.AllocHGlobal(32);
    static Type ReturnType;
    static bool Fail, Missing;
    static int Calls;
    IntPtr Class => (IntPtr)1;
    // Plain getters read their field at an offset from the object (RuntimeObject.PlainOffset); here the object is Storage.
    static bool PlainMode;
    IntPtr Pointer => PlainMode ? Storage : (IntPtr)2;
    static int PlainOffset(IntPtr method, string property) {
        if (method != (IntPtr)3 || property != "Value") throw new Exception("Wrong plain getter lookup");
        return PlainMode ? 0 : -1;
    }
    // Computed getters (onStage, internalVisible, numChildren) are FairyGUI's own; this probe's getter is not one.
    static long Counted(IntPtr method) => 0; static void Called(IntPtr method, long began) { } // RuntimeObject counts native calls for the development call log.
    static int ChainOffset(IntPtr method, string property, out string next) { next = ""; return -1; }
    static T GetOf<T>(IntPtr instance, string property) where T : unmanaged => throw new Exception("No chained getter here");
    static bool Computed<T>(IntPtr method, string property, IntPtr instance, out T value) where T : unmanaged {
        value = default;
        return false;
    }
    static IntPtr MethodInfo(IntPtr c, string name, int count) {
        if (name != "get_Value" || count != 0) throw new Exception("Wrong accessor");
        return (IntPtr)3;
    }
    static IntPtr FieldInfo(IntPtr c, string name) {
        if (c == (IntPtr)1 && name == "Static") return (IntPtr)5;
        if (c != (IntPtr)1 || name != "Value") throw new MissingFieldException(name);
        return (IntPtr)4;
    }
    static void CheckValue<T>(IntPtr c) where T : unmanaged {
        if (ReturnType != typeof(T)) throw new InvalidCastException();
    }
    static class IL2CPP {
        internal static IntPtr il2cpp_class_from_type(IntPtr p) => p;
        internal static IntPtr il2cpp_method_get_return_type(IntPtr p) => p;
        internal static IntPtr il2cpp_field_get_type(IntPtr p) => p;
        internal static void il2cpp_field_get_value(IntPtr instance, IntPtr field, void* value) {
            if (instance != (IntPtr)2 || field != (IntPtr)4) throw new Exception("Wrong field instance/metadata");
            Calls++;
            // IL2CPP Boolean is one byte, unlike Marshal.SizeOf<bool>().
            var size = ReturnType == typeof(bool) ? 1 : Marshal.SizeOf(ReturnType);
            Buffer.MemoryCopy((void*)Storage, value, size, size);
        }
        internal static uint il2cpp_field_get_flags(IntPtr field) => field == (IntPtr)5 ? 0x16u : 0x6u;
        internal static void il2cpp_runtime_class_init(IntPtr klass) => Inits++;
        internal static void il2cpp_field_static_get_value(IntPtr field, void* value) {
            if (field != (IntPtr)5 || Inits == 0) throw new Exception("Static read before its checks");
            *(int*)value = StaticValue;
        }
        internal static void il2cpp_field_static_set_value(IntPtr field, void* value) {
            if (field != (IntPtr)5 || Inits == 0) throw new Exception("Static write before its checks");
            StaticValue = *(int*)value;
        }
        internal static bool il2cpp_class_is_valuetype(IntPtr p) => false;
        internal static IntPtr il2cpp_object_unbox(IntPtr p) => p;
        internal static IntPtr il2cpp_runtime_invoke(IntPtr m, IntPtr i, void** args, ref IntPtr ex) {
            Calls++;
            if (args != null) throw new Exception("Getter arguments not empty");
            if (Fail) ex = (IntPtr)1;
            return Missing ? IntPtr.Zero : Storage;
        }
    }
__ACCESSOR__
__GETTER__
__FIELD_GETTER__
    static readonly HashSet<(IntPtr, Type)> CheckedStatics = new();
    static int Inits, StaticValue;
__STATIC_FIELDS__
    // Static value fields (2026-12-22): checked and initialized before the first access, every type for itself, then read live.
    static void Statics() {
        ReturnType = typeof(int); StaticValue = 7;
        if (StaticField<int>((IntPtr)1, "Static") != 7 || Inits != 1) throw new Exception("Static field value");
        SetStaticField((IntPtr)1, "Static", 9);
        if (StaticValue != 9 || StaticField<int>((IntPtr)1, "Static") != 9) throw new Exception("Static field write");
        try { StaticField<int>((IntPtr)1, "Value"); throw new Exception("Instance field read as static"); }
        catch (InvalidOperationException) { }
        try { StaticField<float>((IntPtr)1, "Static"); throw new Exception("Static mismatch accepted"); }
        catch (InvalidCastException) { }
        long start = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 10000; i++) { StaticValue = i; if (StaticField<int>((IntPtr)1, "Static") != i) throw new Exception("Stale static value"); }
        if (GC.GetAllocatedBytesForCurrentThread() != start || Inits != 1) throw new Exception("Static read allocations or repeated checks");
    }
    struct Point { public float X, Y; }
    static void RoundTrip<T>(T value) where T : unmanaged {
        ReturnType = typeof(T);
        *(T*)Storage = value;
        if (!new GetterProbe().Get<T>("Value").Equals(value)) throw new Exception("Wrong value: " + typeof(T));
        if (!new GetterProbe().Field<T>("Value").Equals(value)) throw new Exception("Wrong field value: " + typeof(T));
    }
    public static void Run() {
        try {
            Statics();
            RoundTrip(123); RoundTrip(-7.5f); RoundTrip(true); RoundTrip(false);
            RoundTrip(long.MaxValue); RoundTrip(new Point { X = 3, Y = -5 });
            ReturnType = typeof(string); CheckedFields.Clear();
            int before = Calls;
            try { new GetterProbe().Get<int>("Value"); throw new Exception("Mismatch accepted"); }
            catch (InvalidCastException) { }
            try { new GetterProbe().Field<int>("Value"); throw new Exception("Field mismatch accepted"); }
            catch (InvalidCastException) { }
            if (Calls != before) throw new Exception("Type validation must precede invocation");
            ReturnType = typeof(int);
            Fail = true;
            try { new GetterProbe().Get<int>("Value"); throw new Exception("Native exception ignored"); }
            catch (InvalidOperationException) { }
            Fail = false; Missing = true;
            try { new GetterProbe().Get<int>("Value"); throw new Exception("Null return ignored"); }
            catch (InvalidOperationException) { }
            Missing = false;
            var probe = new GetterProbe();
            for (int i = 0; i < 1000; i++) probe.Get<int>("Value");
            long start = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 10000; i++) probe.Get<int>("Value");
            long bytes = GC.GetAllocatedBytesForCurrentThread() - start;
            if (bytes != 0) throw new Exception("Hot getter managed allocations: " + bytes);
            if (Getters.Count != 1) throw new Exception("Accessor cache grew per read");
            Console.WriteLine("Typed getter: values, pre-invoke type guard, native errors, nulls passed; 10000 warm reads = 0 managed bytes (native substitute).");
            try { probe.Field<int>("Missing"); throw new Exception("Missing field accepted"); }
            catch (MissingFieldException) { }
            for (int i = 0; i < 1000; i++) probe.Field<int>("Value");
            start = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 10000; i++) {
                *(int*)Storage = i; // Read the current native value, not a cached game-state copy.
                if (probe.Field<int>("Value") != i) throw new Exception("Stale field value");
            }
            bytes = GC.GetAllocatedBytesForCurrentThread() - start;
            if (bytes != 0) throw new Exception("Hot field getter managed allocations: " + bytes);
            Console.WriteLine("Typed field getter: primitives/structs, instance, missing/type guards, live changes passed; 10000 warm reads = 0 managed bytes (native substitute).");
            // A plain getter reads the field without invoking it, after the same type guard.
            PlainMode = true;
            ReturnType = typeof(int); *(int*)Storage = 41;
            before = Calls;
            if (probe.Get<int>("Value") != 41) throw new Exception("Plain getter value");
            *(float*)Storage = 2.5f; ReturnType = typeof(float);
            if (probe.Get<float>("Value") != 2.5f) throw new Exception("Plain getter float");
            ReturnType = typeof(string);
            try { probe.Get<int>("Value"); throw new Exception("Plain mismatch accepted"); }
            catch (InvalidCastException) { }
            if (Calls != before) throw new Exception("Plain getter invoked the native getter");
            ReturnType = typeof(int);
            start = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 10000; i++) { *(int*)Storage = i; if (probe.Get<int>("Value") != i) throw new Exception("Stale plain value"); }
            if (GC.GetAllocatedBytesForCurrentThread() != start) throw new Exception("Plain getter managed allocations");
            PlainMode = false;
            Console.WriteLine("Plain getter: field read at its offset, type guard first, no native invoke, live values, 0 managed bytes.");
        } finally { Marshal.FreeHGlobal(Storage); }
    }
}
""""""";

    private const string GeneralPvpSafety0 = """""""
using System;
using System.Collections.Generic;
namespace UnityEngine { static class Time { public static float realtimeSinceStartup=5f; } }
namespace __NS__ {
__SOURCE__
static class VisibleCombatAdvisor { public static bool IsPve(int m)=>m is 4 or 6 or 9 or 10 or 12; }
static class Plugin { public static Log Diagnostics=new(); public static Log Logger=new(); }
sealed class Log { public void Error(string scope,Exception ex) {} public void LogWarning(string text) {} }
sealed class RuntimeObject {
    public static RuntimeObject Manager;
    public Dictionary<string,object> Data=new();
    public static IntPtr FindClass(string ns,string name)=>(IntPtr)1;
    public static RuntimeObject StaticField(IntPtr type,string name)=>Manager;
    public RuntimeObject Get(string key)=>Data[key] as RuntimeObject ?? Box(Data[key]);
    public T Field<T>(string name) => Field(name)!.Value<T>();
    public RuntimeObject Field(string key)=>Get(key);
    public T Get<T>(string key)=>(T)Data[key];
    public T Value<T>()=>(T)Data["value"];
    public static RuntimeObject Box(object value)=>value==null ? null : new() { Data=new() { ["value"]=value } };
}
public static class Check {
    static RuntimeObject Node(string key,object value)=>new() { Data=new() { [key]=value } };
    public static void Run() {
        void Expect(bool blocked,string name,bool? suspended=null) {
            if(PvpSafety.Poll()!=blocked || PvpSafety.Suspended!=(suspended ?? blocked)) throw new Exception(name);
        }
        Expect(true,"cold startup pauses gameplay, not one-shot startup features",false);
        var match=new RuntimeObject { Data=new() { ["TeamId"]=0L,["MatchMode"]=1 } };
        var room=new RuntimeObject { Data=new() { ["roomStateType"]=0,["localRoom"]=Node("info",Node("MapType",1)) } };
        RuntimeObject.Manager=new() { Data=new() { ["match"]=Node("matchData",match),["room"]=Node("roomController",room) } };
        var manager=RuntimeObject.Manager;
        manager.Data["room"]=null;
        Expect(true,"partially initialized startup",false);
        match.Data["TeamId"]=1L;
        Expect(true,"known PvP queue blocks even before room reader exists");
        RuntimeObject.Manager=null; Expect(true,"PvP suspension survives missing manager");
        RuntimeObject.Manager=manager; match.Data["TeamId"]=0L;
        manager.Data["room"]=Node("roomController",room);
        Expect(false,"home with stale PvP mode/room");
        foreach(var mode in new[] { 0,1,2,3,5,7,8,11,99 }) {
            match.Data["TeamId"]=1L; match.Data["MatchMode"]=mode;
            Expect(true,"PvP/unknown waiting team");
            room.Data["roomStateType"]=1; room.Data["localRoom"]=Node("info",Node("MapType",mode));
            Expect(true,"match success overlapping team/room");
            match.Data["TeamId"]=0L;
            foreach(var state in new[] { 1,2,3,4,5,6 }) { room.Data["roomStateType"]=state; Expect(true,"room/reconnect/spectator"); }
            room.Data["roomStateType"]=0; Expect(false,"leave/cancel with stale native objects");
        }
        foreach(var mode in new[] { 4,6,9,10,12 }) {
            match.Data["TeamId"]=1L; match.Data["MatchMode"]=mode;
            room.Data["roomStateType"]=0; Expect(false,"PvE queue");
            room.Data["roomStateType"]=4; room.Data["localRoom"]=Node("info",Node("MapType",mode));
            Expect(false,"PvE play");
            match.Data["MatchMode"]=1; Expect(true,"PvP queue wins over stale PvE room");
            match.Data["TeamId"]=0L; Expect(false,"inactive stale match does not block PvE");
        }
        // RoomController.Dispose (a replay's exit) nulls localRoom and keeps roomStateType: that room is gone.
        room.Data["roomStateType"]=4; room.Data["localRoom"]=null; Expect(false,"disposed room keeps its state, not PvP");
        match.Data["TeamId"]=1L; match.Data["MatchMode"]=1; Expect(true,"PvP queue still blocks after a disposed room");
        match.Data["TeamId"]=0L;
        room.Data.Remove("roomStateType"); Expect(true,"binding failure");
        if(!PvpSafety.Broken) throw new Exception("binding failure is reported as broken, not as PvP");
        RuntimeObject.Manager=null; Expect(true,"manager unavailable");
        RuntimeObject.Manager=manager;
        room.Data["roomStateType"]=0;
        Expect(false,"recovery after binding failure");
        if(PvpSafety.Broken) throw new Exception("recovery clears the broken state");
        manager.Data["match"]=null;
        room.Data["roomStateType"]=4; room.Data["localRoom"]=Node("info",Node("MapType",1));
        Expect(true,"known PvP room blocks without match reader");
        if(!PvpSafety.InRoom || PvpSafety.InRoomAt!=5f) throw new Exception("a PvP room is a room, and its time is kept");
        room.Data["roomStateType"]=0; PvpSafety.Poll(); if(PvpSafety.InRoom || PvpSafety.InRoomAt!=5f) throw new Exception("a room that is over keeps its time");
        Console.WriteLine("PASS: PvP queue/room/transitions, unknown fail-closed, stale-state cancellation and PvE recovery; production poll with native substitute.");
    }
}
}
""""""";

    private const string GeneralFightReadiness0 = """""""
using System;
public static class FightReadinessProbe {
    sealed class RuntimeObject {
        internal RuntimeObject Content, Controller;
        internal bool Disposed;
        internal string TypeName = "UIFightWindow";
        internal RuntimeObject Get(string name) { return Content; }
        internal RuntimeObject Field(string name) { return Controller; }
        internal T Get<T>(string name) { return (T)(name == "isDisposed" ? (object)Disposed : 5); }
        internal static RuntimeObject StaticField(IntPtr klass, string name) { return null; }
    }
    static readonly IntPtr _logicClass = IntPtr.Zero;
    static class ReleaseWatch { internal static void Poll(RuntimeObject logic, int step) {} }
    static class CardUi { internal static void Clear() {} }
    static class FinalDamageUi {
        internal static void Clear() {}
        internal static void ResetCapture() {}
    }
    static class Plugin {
        internal static class Diagnostics {
            internal static string Last;
            internal static void State(string key, string value) { Last = value; }
        }
    }
    static int Reached;
    static void RunFrame(RuntimeObject fight) {
__BLOCK__
        Reached++;
    }
    public static void Run() {
        var fight = new RuntimeObject();
        RunFrame(fight);
        if (Reached != 0 || Plugin.Diagnostics.Last != "waiting-content") throw new Exception("Null content");
        fight.Content = new RuntimeObject { Disposed = true };
        RunFrame(fight);
        if (Reached != 0) throw new Exception("Disposed content");
        fight.Content.Disposed = false;
        RunFrame(fight);
        if (Reached != 0 || Plugin.Diagnostics.Last != "waiting-step") throw new Exception("Null controller");
        fight.Content.Controller = new RuntimeObject();
        RunFrame(fight);
        if (Reached != 1 || Plugin.Diagnostics.Last != "ready") throw new Exception("Did not recover");
        fight.Content = null;
        RunFrame(fight);
        fight.Content = new RuntimeObject { Controller = new RuntimeObject() };
        RunFrame(fight);
        if (Reached != 2) throw new Exception("Scene re-entry did not recover");
        Console.WriteLine("PASS: delayed/disposed content, delayed controller, ready and scene re-entry (native substitute).");
    }
}
""""""";

    private const string GeneralProbability0 = """""""
#nullable enable
#pragma warning disable CS8618
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security;
using System.Text.RegularExpressions;
namespace __NS__ {
""""""";

    private const string GeneralEncounter0 = """""""
#nullable enable
#pragma warning disable CS8618, CS9113
using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Security;
using System.Text.RegularExpressions;
namespace __NS__ {
internal static class Time { internal static float unscaledTime; }
""""""";

    private const string GeneralEncounter1 = """""""
        double enemyMin = 1, enemyMax = 0, selfMin = 1, selfMax = 0;
        bool? consensus = null;
        var first = true;
        var disagrees = false;
        var outgoingOptions = new[] {
            CardAdvisor.BeforeRoll(input.EnemyHp, input.Attack, input.EnemyDefense, false, input.EnemyModifiers),
            CardAdvisor.BeforeRoll(input.EnemyHp, input.Attack, input.EnemyDefense, true, input.EnemyModifiers) };
        var incomingOptions = input.Counter ? new[] {
            CardAdvisor.BeforeRoll(input.Hp, input.EnemyAttack, input.Defense, false, input.Modifiers),
            CardAdvisor.BeforeRoll(input.Hp, input.EnemyAttack, input.Defense, true, input.Modifiers) } : new ChoiceStats[2];
        for (var enemyDodge = 0; enemyDodge < 2; enemyDodge++)
        for (var selfDodge = 0; selfDodge < 2; selfDodge++) {
            var outgoing = outgoingOptions[enemyDodge]; var incoming = incomingOptions[selfDodge];
            var survives = 1 - outgoing.KnockoutChance;
            var selfKo = incoming.KnockoutChance * survives; var selfDamage = incoming.ExpectedDamage * survives;
            enemyMin = Math.Min(enemyMin, outgoing.KnockoutChance); enemyMax = Math.Max(enemyMax, outgoing.KnockoutChance);
            selfMin = Math.Min(selfMin, selfKo); selfMax = Math.Max(selfMax, selfKo);
            const double epsilon = 0.000001;
            var koGain = outgoing.KnockoutChance - selfKo; var damageGain = outgoing.ExpectedDamage - selfDamage;
            bool? attack = Math.Abs(koGain) > epsilon ? koGain > 0 : Math.Abs(damageGain) > epsilon ? damageGain > 0 : null;
            if (first) { consensus = attack; first = false; } else if (consensus != attack) disagrees = true;
        }
        return new(disagrees ? null : consensus, enemyMin, enemyMax, selfMin, selfMax);
""""""";

    private const string GeneralKoMinimum0 = """""""
#nullable enable
#pragma warning disable CS8618 // Existing production result records are initialized by their resolver.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security;
using System.Text.RegularExpressions;
using System.Reflection;
namespace __NS__ {
// Only diagnostics/localization boundaries are substituted; all resolver/display math is production code.
internal static class Plugin { internal static readonly CombatDiagnostics Diagnostics = new(); }
internal sealed class CombatDiagnostics {
    internal bool IsRecording => false;
    internal void State(string key, string value) {
        if (!key.StartsWith("combatEffects.", StringComparison.Ordinal) && !key.StartsWith("combatDice.", StringComparison.Ordinal))
            throw new InvalidOperationException("Unexpected diagnostic boundary");
    }
}
internal static class ModText { internal static string Text(string text) => text; }
""""""";

    private const string GeneralKoMinimum1 = """""""
// Exercise the production latch with projected header positions, including a wide first frame in Fight PiP.
static class DefenseFaces {
    static (int Step, bool Ended, bool Chosen) _moved;
    static RuntimeObject _ui;
    static object? _attacker = null, _placed;
    static bool _fresh;
    static float _partedAt, _hideAt, _headers, _busyUntil, gap;
    const int _attack = 0, _defense = 1;
    static int reads;
    static (float X, float Y)? Plate(int side) { reads++; return (side * gap, 300); }
__FOLLOW__
    public static void Run() {
        foreach (var scale in new[] { .375f, 1f, 4 / 3f })
        foreach (var cards in new[] { 2, 3 })
        foreach (var roll in new[] { 4, 5 }) {
            _ui = RuntimeObject.Node(("height", RuntimeObject.Number(1080 * scale)));
            _fresh = true; _partedAt = _hideAt = -1;
            void Frame(int step, float distance, int time, bool grid, int expectedReads) {
                _moved.Step = step; gap = distance * scale; reads = 0;
                if (!Follow(time) || (_partedAt >= 0) != grid || reads != expectedReads)
                    throw new Exception($"Defense layout at step {step}, gap {distance}, parted at {_partedAt}, {reads} header reads");
            }
            Frame(cards, 1027, 1, false, 2);
            Frame(cards, 487, 2, false, 2);
            Frame(roll, 487, 3, false, 2);
            Frame(roll, 1027, 4, true, 2);
            Frame(5, 487, 5, true, 0);
            _hideAt = 6;
            Frame(2, 487, 6, true, 0);
            _hideAt = -1; _placed = new object();
            Frame(cards, 487, 7, false, 2);
            if (_placed != null) throw new Exception("Returning to cards must redraw even at the same position");
            Frame(4, 1027, 8, true, 2);
            Frame(cards, 1027, 9, false, 2);
        }
    }
}
public static class FocusedCombat {
    public static void Run() { CombatEffectsCheck.Run(); Schema(); DefenseFaces.Run(); }
    public static void Thresholds() {
        typeof(CombatEffectsCheck).GetMethod("CheckThresholdRanges", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, null);
    }
    public static void Schema() {
__SCHEMA__
        var count = 0;
        void Check(bool value, string reason) {
            count++;
            if (!value) throw new Exception("Native card schema: " + reason);
        }
        foreach (var min in new[] { 0, 5, 7, 100 })
        foreach (var max in new[] { 0, 5, 9, 100 }) {
            var card = CardAdvisor.FromConfig(10009, 1, 1, new[] { min, max, 10010 }, 0, 0, 2);
            Check(card == (max >= min ? new CardBonus(true, min, max, 2) : (CardBonus?)null), "live additive bounds, no later-card current-hit effect");
            if (card is { } known) {
                Check(!known.PreventCounter, "later-card grant is not counter prevention");
                var input = new PreRollCombat(9, 10, 4, 4, 2, 2);
                Check(CardKoMinimum.Calculate(input, known, possible: true)
                    == CardKoMinimum.Calculate(input, new CardBonus(true, min, max, 2), possible: true), "later grant cannot alter current KO math");
            }
        }
        foreach (var parameters in new[] { new[] { -1, 5, 10010 }, new[] { 9, 5, 10010 },
            new[] { 5, 101, 10010 }, new[] { 5, 5, 10011 }, new[] { 5, 5, 1 }, new[] { 5, 5, 10010, 1 } })
            Check(CardAdvisor.FromConfig(10009, 1, 1, parameters, 0, 0, 2) == null, "invalid grant schema rejected");
        foreach (var cost in new[] { -1, 21 })
            Check(CardAdvisor.FromConfig(10009, 1, 1, new[] { 5, 5, 10010 }, 0, 0, cost) == null, "invalid cost rejected");
        foreach (var extra in new[] { (Buff:1, Card:0), (Buff:0, Card:1) })
            Check(CardAdvisor.FromConfig(10009, 1, 1, new[] { 5, 5, 10010 }, extra.Buff, extra.Card, 2) == null, "additional outcome-changing fields rejected");
        foreach (var id in new[] { 10008, 10010, 99999 })
            Check(CardAdvisor.FromConfig(id, 1, 1, new[] { 5, 5, 10010 }, 0, 0, 2) == null, "later-card semantic mapping not generalized to unknown IDs");
        foreach (var multiplier in new[] { 0, 1, 50, 10010 })
            Check(CardAdvisor.FromConfig(10010, 1, 1, new[] { 6, 6, multiplier }, 0, 0, 2)
                == (multiplier is > 0 and <= 100 ? new CardBonus(true, 6, 6, 2) { FinalPercent = multiplier } : (CardBonus?)null), "final-ATK percent kept, never downgraded to plain additive");
        Console.WriteLine($"Native card schema: existing Program assertions + {count} additive/bounds/ID/future-hand/multiplier checks passed.");
    }
}
}
""""""";

    private const string GeneralRelicBackground0 = """""""
#nullable enable
using System;
namespace RelicBackgroundTest {
struct Color {
    public float r,g,b,a;
    public Color(float r,float g,float b,float a=1) { this.r=r; this.g=g; this.b=b; this.a=a; }
    public static Color black => new(0,0,0);
}
static class Plugin { internal static Setting Opacity = new(); internal class Setting { public float Value = 1; } }
static class SmoothShape {
    public static RuntimeObject Create(RuntimeObject parent,float x,float y,float width,float height,Color fill,float topLeft,float topRight,float bottomLeft,float bottomRight,float line=0,Color? lineColor=null) {
        if(line!=3||topLeft!=topRight||bottomLeft!=bottomRight||topLeft!=bottomLeft) throw new Exception("Unexpected surface shape");
        return new RuntimeObject { Fill=fill, Border=lineColor ?? Color.black };
    }
    public static void Fill(RuntimeObject shape,Color fill) { shape.Fill=fill; shape.Writes++; }
}
class RuntimeObject {
    public Color Fill, Border;
    public int Writes;
    public static IntPtr FindClass(string a,string b) => IntPtr.Zero;
    public static RuntimeObject New(IntPtr p) => new();
    public RuntimeObject Get(string name) => this;
    public void Set(string name,object value) {
        if(name == "color") { Fill=(Color)value; Writes++; }
        else if(name != "touchable") throw new Exception("Changed non-fill property: " + name);
    }
    public void Call(string name,params object[] args) {
        if(name == "DrawRoundRect") { Border=(Color)args[1]; Fill=(Color)args[2]; }
    }
}
static class NativeUi {
""""""";

    private const string GeneralRelicBackground1 = """""""
}
public static class RelicBackgroundCheck {
    static void Equal(float a,float b) { if(Math.Abs(a-b)>0.0001) throw new Exception(a+" != "+b); }
    public static void Run() {
        var root = new RuntimeObject();
        foreach(var initial in new[]{0f,0.5f,1f}) {
            Plugin.Opacity.Value=initial;
            var relic=new NativeUi.Surface(root,400,600,fill:new Color(0,0,0,0.88f));
            var normal=new NativeUi.Surface(root,400,600);
            Equal(relic.Graph.Fill.a,initial*0.88f);
            foreach(var opacity in new[]{0f,0.5f,1f}) {
                Plugin.Opacity.Value=opacity; relic.Refresh(); normal.Refresh();
                Equal(relic.Graph.Fill.a,opacity*0.88f); Equal(relic.Graph.Fill.r,0);
                Equal(normal.Graph.Fill.a,opacity); Equal(normal.Graph.Fill.r,1);
                Equal(normal.Graph.Fill.g,0.985f); Equal(normal.Graph.Fill.b,0.95f);
                Equal(relic.Graph.Border.a,1);
                var writes=relic.Graph.Writes; relic.Refresh(); Equal(relic.Graph.Writes,writes);
                relic.Resize(400,800); Equal(relic.Graph.Fill.a,opacity*0.88f);
            }
        }
    }
}
}
""""""";

    private const string GeneralTypography0 = """""""
public static class FontCoverageCheck {
    public static void Run() {
        System.Func<char,bool> latin = c => c < 128;
        if (FontCoverage.NeedsFallback("Mod Settings", latin)) throw new System.Exception("Native Latin must stay");
        if (!FontCoverage.NeedsFallback("모드 Settings", latin)) throw new System.Exception("Mixed phrase must fall back");
        if (FontCoverage.NeedsFallback("모드 Settings", c => true)) throw new System.Exception("Patched native coverage must stay");
        if (FontCoverage.NeedsFallback(" \n\t\uFFFC", c => false)) throw new System.Exception("Non-glyph placeholders");
        if (!FontCoverage.NeedsFallback("모드", c => false)) throw new System.Exception("Unavailable fallback must not claim coverage");
        if (FontCoverage.NeedsFallback("Back", latin)) throw new System.Exception("Return to native");
    }
}
""""""";

    private const string GeneralPrepSkillInfo0 = """""""
public static class CharacterRoleCheck {
    public static void Run() {
        if (CharacterRole.Label(2, true) != "딜러" || CharacterRole.Label(4, true) != "서포터") throw new System.Exception("Role-only labels");
        if (CharacterRole.Label(3, true) != "카드 특화" || CharacterRole.Label(3, false) != "Card") throw new System.Exception("Card role translation");
        for (int tag = -1; tag <= 10; tag++)
            if (CharacterRole.Label(tag, true).Contains("추천") || CharacterRole.Label(tag, false).Contains("Slots")) throw new System.Exception("Slot recommendation remains");
        if (CharacterRole.Label(1000, true) != "" || CharacterRole.Label(0, false) != "") throw new System.Exception("Unknown tag");
        for (int tag = 1; tag <= 5; tag++)
            if (CharacterRole.Label(tag, true) == "" || CharacterRole.Label(tag, false) == "") throw new System.Exception("Missing language");
    }
}
""""""";

}

