using UnityEngine;

namespace BetterAstralParty;

// After a reconnect the game counts a character's extra move from 0: it adds up the attack and the defense of what the server
// sends (Hero.AdditionAttrs) but leaves the move out, so chips and effects miss from the plates until the next change. The game
// then makes every character's BattleProperty anew; each one is given its move once, when first seen, through the game's own
// OnChangeExtraMovePoint, which only the plates read. The sums match in 5112 snapshots (research.md, 2026-12-24).
// The sent list is not kept up to date, so nothing may put the first look off: it does not wait for a plate, the settings window or the zoom.
internal static class MoveRestore
{
    // Held, so that no later object can take the address of one already seen.
    private static readonly Dictionary<IntPtr, RuntimeObject> Known = new();
    private static readonly HashSet<IntPtr> Present = new();
    private static readonly List<IntPtr> Gone = new();
    private static IntPtr _logicClass;
    private static float _scanAt;
    private static bool _failed;

    internal static void Tick()
    {
        if (_failed || Time.unscaledTime < _scanAt) return;
        _scanAt = Time.unscaledTime + 1;
        try
        {
            if (_logicClass == IntPtr.Zero) _logicClass = RuntimeObject.FindClass("GameLogic", "GameLogicManager");
            var logic = _logicClass == IntPtr.Zero ? null : RuntimeObject.StaticField(_logicClass, "_inst");
            if (!VisibleCombatAdvisor.IsPve(logic?.Get("room")?.Get("curRoomInfo")?.Field("info")?.Get<int>("MapType") ?? 0)
                || logic!.Get("battle")?.Field("PlayerDatas") is not { } characters) return;
            Present.Clear();
            for (int i = 0, count = characters.Get<int>("Count"); i < count; i++)
            {
                var owner = characters.Call("get_Item", i)?.Field("player");
                if (owner?.Field("Property") is not { } property) continue;
                Present.Add(property.Pointer);
                // One first seen with Player Indicators OFF is left alone for good.
                if (Known.TryAdd(property.Pointer, property) && Plugin.PlayerIndicators.Value) Restore(owner, property);
            }
            if (Known.Count == Present.Count) return;
            Gone.Clear();
            foreach (var known in Known.Keys) if (!Present.Contains(known)) Gone.Add(known);
            foreach (var gone in Gone) Known.Remove(gone);
        }
        // The game's own number stays.
        catch (Exception ex) { _failed = true; Known.Clear(); Plugin.Diagnostics.Error("MoveRestore", ex); }
    }

    private static void Restore(RuntimeObject owner, RuntimeObject property)
    {
        if (property.Field("ExtraAddMovePoint")!.Get<int>("Value") != 0 || property.Field("ExtraMinusMovePoint")!.Get<int>("Value") != 0) return;
        if (owner.Get("Hero")?.Get("AdditionAttrs") is not { } sources || sources.Get<int>("Count") == 0) return;
        int add = 0, minus = 0;
        var entries = sources.Call("System.Collections.IDictionary.GetEnumerator")!;
        while (entries.Call("MoveNext")!.Value<bool>())
        {
            var move = entries.Get("Value")!.Get<int>("MovePoint");
            if (move > 0) add += move; else minus -= move;
        }
        if (add == 0 && minus == 0) return;
        property.Call("OnChangeExtraMovePoint", add, minus);
        Plugin.Diagnostics.Write($"extra move restored add={add}; minus={minus}");
    }
}
