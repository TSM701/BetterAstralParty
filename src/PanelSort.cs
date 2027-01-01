using Il2CppInterop.Runtime;
using UnityEngine;

namespace BetterAstralParty;

// The battle UI's drawing order, worked out less often (2026-12-25, user-approved; figures in .agents/skills/bap-guide/references/records/research.md). FairyGUI sorts a
// panel's parts for batching when something asks for it (Container.DoFairyBatching: it measures what moved and compares the parts in pairs),
// and a transition that moves, turns or scales its target asks in every frame it plays (Transition.ApplyValue, while
// invalidateBatchingEveryFrame, which every Play sets). The battle info panel always has some playing, such as an arrow on each player card,
// shown or not, and so its 170 to 350 parts were sorted in every frame: 0.3 to 1.1 ms of 3 to 4.
// Here its transitions are kept from asking, and the panel is asked for a sort 20 times a second instead, since what only moves, the name
// plates above all, never asks and still has to be drawn on the right side of what it comes over. Whatever else asks (a text, a picture, a
// part that comes, goes or changes places) has it sorted at once, as before.
internal static class PanelSort
{
    internal const string Feature = "PanelSort";
    private const float SortSeconds = 0.05f;
    private const int BatchingRoot = 32768; // DisplayObject.Flags.BatchingRoot.
    private const string Asks = "invalidateBatchingEveryFrame";
    private static readonly List<(IntPtr Tween, IntPtr Transition)> Playing = new();
    private static RuntimeObject? _root;
    private static IntPtr _tweens, _transition;
    private static float _sortAt;
    private static bool _asked;
    // The frame test's sortsNative step.
    internal static bool Off;
    // The names FindAskers gave, for one step of that test: made anew in every frame they would cost the step that counts the most askers.
    internal static readonly Dictionary<IntPtr, string> Names = new();

    internal static void Tick()
    {
        _asked = false;
        if (!Compatibility.Allowed(Feature)) return;
        try
        {
            if (Off) { Clear(); return; }
            var now = Time.unscaledTime;
            if (now < _sortAt) return;
            _sortAt = now + SortSeconds;
            var logic = RuntimeObject.StaticField(RuntimeObject.FindClass("GameLogic", "GameLogicManager"), "_inst");
            var root = logic?.Get("battle")?.Field("battleInfo")?.Get("ui")?.Get("rootContainer");
            if (root?.Pointer != _root?.Pointer) { Clear(); _root = root; }
            if (root == null) return;
            // One played anew asks again until the next look.
            FindPlaying();
            foreach (var (_, transition) in Playing)
                if (RuntimeObject.FieldOf<bool>(transition, Asks) && InPanel(transition, root.Pointer)) RuntimeObject.Shared(transition).SetField(Asks, false);
            root.Call("InvalidateBatchingState", true);
            _asked = true;
        }
        catch (Exception ex) { Compatibility.Block(Feature, ex, Clear); }
    }

    // Whether what it asks is the panel, going up as InvalidateBatchingState does.
    private static bool InPanel(IntPtr transition, IntPtr root)
    {
        var owner = RuntimeObject.FieldPointerOf(transition, "_owner");
        if (owner == IntPtr.Zero) return false;
        var container = RuntimeObject.FieldPointerOf(owner, "<container>k__BackingField");
        while (container != IntPtr.Zero && (RuntimeObject.FieldOf<int>(container, "_flags") & BatchingRoot) == 0)
            container = RuntimeObject.FieldPointerOf(container, "<parent>k__BackingField");
        return container == root;
    }

    // Who asked since the tick before this one: "own", and each transition as <its owner>.<its name> (FrameProbe, before this class's tick).
    internal static void FindAskers(IntPtr root, HashSet<string> askers)
    {
        askers.Clear();
        if (_asked) askers.Add("own");
        FindPlaying();
        foreach (var (tween, transition) in Playing)
        {
            if (!RuntimeObject.FieldOf<bool>(transition, Asks) || !RuntimeObject.FieldOf<bool>(tween, "_started") || !InPanel(transition, root)) continue;
            // XY, Size, Scale, Pivot, Rotation, Shake and Skew ask; Alpha, Color and the others do not.
            if (RuntimeObject.FieldOf<int>(RuntimeObject.FieldPointerOf(tween, "_target"), "type") is not (0 or 1 or 2 or 3 or 5 or 11 or 13)) continue;
            if (!Names.TryGetValue(transition, out var name))
            {
                var asker = new RuntimeObject(transition);
                Names[transition] = name = UiCensus.Label(asker.Field("_owner")!) + "." + asker.Field("<name>k__BackingField")?.String();
            }
            askers.Add(name);
        }
    }

    // Only Play and the asking itself use the field, so each playing transition that does not ask is one of these.
    // shortcut: one with no tween at this moment (only a timed jump left) is missed until it is played anew; none of the panel's endless ones waits so.
    internal static void Clear()
    {
        _asked = false;
        if (_root == null) return;
        FindPlaying();
        foreach (var (_, transition) in Playing)
            if (!RuntimeObject.FieldOf<bool>(transition, Asks)) RuntimeObject.Shared(transition).SetField(Asks, true);
        _root = null; // Last, so that a cleanup that failed is done again.
    }

    // The transitions with a tween under way, straight from FairyGUI's list; the pointers hold for this call only.
    private static unsafe void FindPlaying()
    {
        Playing.Clear();
        if (_tweens == IntPtr.Zero) _tweens = RuntimeObject.FindClass("FairyGUI", "TweenManager");
        if (_transition == IntPtr.Zero) _transition = RuntimeObject.FindClass("FairyGUI", "Transition");
        if (_tweens == IntPtr.Zero || _transition == IntPtr.Zero || RuntimeObject.StaticField(_tweens, "_activeTweens") is not { } array) return;
        var count = Math.Min((int)IL2CPP.il2cpp_array_length(array.Pointer), RuntimeObject.StaticField<int>(_tweens, "_totalActiveTweens"));
        var elements = array.Pointer + 4 * IntPtr.Size; // After the array's header, as in HandLayoutUi.
        for (var i = 0; i < count; i++)
        {
            var tween = *(IntPtr*)(elements + i * IntPtr.Size);
            if (tween == IntPtr.Zero || RuntimeObject.FieldOf<bool>(tween, "_killed")) continue;
            var listener = RuntimeObject.FieldPointerOf(tween, "_listener");
            if (RuntimeObject.ClassOf(listener) == _transition) Playing.Add((tween, listener));
        }
        GC.KeepAlive(array);
    }
}
