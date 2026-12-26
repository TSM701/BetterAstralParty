using UnityEngine;

namespace BetterAstralParty;

// Keeps the thrown field dice where they appear in the native default view. Native DiceManager.ThrowDice places each
// DiceController root at the player position + (0, 48, 0) (two dice: ±10 on x/z) and animates only its Container
// child, so moving the root by the camera's displacement from the native default view (zoom and free-view pan)
// keeps the whole roll at the same screen pose.
// Only the root position is touched; native placement wins whenever it moves the root, and it is restored on exit. A free
// view turned by FreeCameraRotation also turns the root about the camera by the same yaw (position and rotation), since a
// move alone left the roll where the unturned view had it (dev.12, user-reported); the rotation is restored the same way.
internal static class FieldDiceUi
{
    private const string Feature = "FieldDice";
    // The wrapper keeps the pooled controller alive while tracked; a raw pointer could outlive a scene unload. One a throw, not one a frame.
    private sealed class Tracked { internal Component Controller = null!; internal Vector3 Native, Applied; internal Quaternion NativeTurn, AppliedTurn; internal bool Turned; }
    private static readonly Dictionary<IntPtr, Tracked> Dice = new();
    private static readonly List<IntPtr> Gone = new();
    private static IntPtr _managerClass;

    internal static void Tick()
    {
        if (!Compatibility.Allowed(Feature)) return;
        try { Update(); }
        catch (Exception ex) { Compatibility.Block(Feature, ex, Clear); }
    }

    private static void Update()
    {
        // Pin Dice to Screen OFF returns tracked dice to their native field position and stops tracking.
        var enabled = Plugin.FieldZoom.Value && Plugin.DicePin.Value && !PvpSafety.Suspended;
        var delta = enabled ? FieldZoomUi.DiceViewDelta : Vector3.zero;
        // In the free view a roll is tracked even while the delta reads zero, so the diagnostics see it.
        var watch = delta != Vector3.zero || enabled && FieldFreeCamera.Holding;
        if (!watch && Dice.Count == 0) return;
        var turning = watch && delta != Vector3.zero && FreeCameraRotation.Turning;
        var turn = turning ? FreeCameraRotation.Turn : default;
        var camera = turning ? FieldZoomUi.DiceViewPosition : default;
        // Picks up a new throw on its first frame; the pool holds only a few controllers.
        if (watch) Scan();
        Gone.Clear();
        foreach (var (pointer, dice) in Dice)
        {
            var component = dice.Controller;
            if (!component) { Gone.Add(pointer); continue; }
            var transform = component.transform;
            if (!component.gameObject.activeInHierarchy) { Release(transform, dice); Gone.Add(pointer); continue; }
            var position = transform.position;
            // A new throw or a native move replaces our base; never fight native placement.
            if ((position - dice.Applied).sqrMagnitude > 0.0001f) dice.Native = position;
            // Turned: the roll keeps its place and pose relative to the camera, which sits delta from the native view.
            dice.Applied = turning ? camera + turn * (dice.Native - (camera - delta)) : dice.Native + delta;
            if ((position - dice.Applied).sqrMagnitude > 0.0001f) transform.position = dice.Applied;
            // The rotation is read only while turned, and once more to give it back.
            if (turning || dice.Turned)
            {
                var rotation = transform.rotation;
                if (Quaternion.Angle(rotation, dice.AppliedTurn) > 0.01f) dice.NativeTurn = rotation;
                dice.AppliedTurn = turning ? turn * dice.NativeTurn : dice.NativeTurn;
                if (Quaternion.Angle(rotation, dice.AppliedTurn) > 0.01f) transform.rotation = dice.AppliedTurn;
                dice.Turned = turning;
            }
        }
        foreach (var pointer in Gone) Dice.Remove(pointer);
        // Bounded (logged on change): which native view pinned the tracked dice, so an unpinned roll names its cause.
        if (Dice.Count > 0) Plugin.Diagnostics.State("fieldDice", "tracked=" + Dice.Count + "; pinned=" + (delta != Vector3.zero) + "; view=" + FieldZoomUi.DiceViewSource);
    }

    // Pooled controllers: DiceManager._diceControllerPool.Cache holds every created DiceController.
    private static void Scan()
    {
        if (_managerClass == IntPtr.Zero) _managerClass = RuntimeObject.FindClass("Core", "DiceManager");
        var cache = RuntimeObject.StaticField(_managerClass, "_inst")?.Field("_diceControllerPool")?.Field("Cache");
        if (cache == null) return;
        var keys = cache.Get("Keys")!.Call("GetEnumerator")!;
        try
        {
            while (keys.Result<bool>("MoveNext"))
            {
                var controller = keys.Get("Current");
                // The dice at rest are read through shared wrappers: every frame of a held free view comes by here.
                if (controller == null || Dice.ContainsKey(controller.Pointer) || controller.Field<IntPtr>("m_CachedPtr") == IntPtr.Zero
                    || controller.Get("gameObject")?.Get<bool>("activeInHierarchy") != true) continue;
                var component = new Component(controller.Pointer);
                var position = component.transform.position;
                var rotation = component.transform.rotation;
                Dice[controller.Pointer] = new Tracked { Controller = component, Native = position, Applied = position, NativeTurn = rotation, AppliedTurn = rotation };
            }
        }
        finally { keys.Call("Dispose"); }
    }

    private static void Release(Transform transform, Tracked dice)
    {
        if ((transform.position - dice.Applied).sqrMagnitude <= 0.0001f) transform.position = dice.Native;
        if (dice.Turned && Quaternion.Angle(transform.rotation, dice.AppliedTurn) <= 0.01f) transform.rotation = dice.NativeTurn;
    }

    internal static void Clear()
    {
        foreach (var dice in Dice.Values)
            try { if (dice.Controller) Release(dice.Controller.transform, dice); }
            catch { } // A destroyed scene object needs no restore.
        Dice.Clear();
    }
}
