using UnityEngine;

namespace BetterAstralParty;

// 방 설정 기억 / Remember Room Settings (issue #23, user-decided 2026-12-10; plan in RoomMemoryPlan): saves the room-creation
// choices of GameLogicManager.room.roomController.roomDefaultSetting into the settings file and gives them back to the next
// session's fresh instance through the game's own UpdateRoom* setters, before the create screen first reads them. The game
// checks each index against its list (GetAvailableIndex) and a map id against its maps (GetMapIndexByMapId, the first map
// when missing), so a value a game update no longer offers falls back to the game's default. Matchmaking choices (Match*)
// are left alone. Checked once a second; nothing is read or written while the setting is OFF or in PvP (after the PvP gate).
internal static class RoomMemory
{
    internal const string Feature = "RememberRoom";
    private static readonly (string Value, string Flag, string Setter)[] Fields = {
        ("RoomMapId", "_roomMapInitialized", "UpdateRoomMapId"),
        ("RoomThinkTimeIndex", "_roomThinkTimeInitialized", "UpdateRoomThinkTimeIndex"),
        ("RoomGameSpeedIndex", "_roomGameSpeedInitialized", "UpdateRoomGameSpeedIndex"),
        ("RoomLabelIndex", "_roomLabelInitialized", "UpdateRoomLabelIndex"),
        ("RoomUpgrade", "_roomUpgradeInitialized", "UpdateRoomUpgradeIndex"),
        ("RoomDifficulty", "_roomDifficultyInitialized", "UpdateRoomDifficulty") };
    private static IntPtr _instance;
    private static RoomChoices _last;
    private static float _scanAt;

    internal static void Tick()
    {
        if (!Compatibility.Allowed(Feature)) return;
        try
        {
            if (!Plugin.RememberRoom.Value) { Clear(); return; }
            if (Time.unscaledTime < _scanAt) return;
            _scanAt = Time.unscaledTime + 1f;
            Update();
        }
        catch (Exception ex) { Compatibility.Block(Feature, ex, Clear); }
    }

    private static void Update()
    {
        var setting = RuntimeObject.StaticField(RuntimeObject.FindClass("GameLogic", "GameLogicManager"), "_inst")?.Get("room")
            ?.Field("roomController")?.Field("roomDefaultSetting");
        if (setting == null) return;
        if (setting.Pointer != _instance)
        {
            _instance = setting.Pointer;
            var first = Read(setting);
            // An instance already in use (the setting turned ON mid-session, or after PvP) keeps this session's choices.
            if (RoomMemoryPlan.Fresh(first)) Restore(setting, RoomMemoryPlan.Parse(Plugin.RememberedRoom.Value));
            _last = Read(setting);
            return;
        }
        var now = Read(setting);
        var text = RoomMemoryPlan.Save(Plugin.RememberedRoom.Value, _last, now);
        _last = now;
        if (text == null) return;
        Plugin.RememberedRoom.Value = text;
        Plugin.Diagnostics.Write("roomMemory.save fields=" + RoomMemoryPlan.Names(now));
    }

    private static RoomChoices Read(RuntimeObject setting)
    {
        int? Value(int i) => setting.Field<bool>(Fields[i].Flag) ? setting.Field<int>(Fields[i].Value) : null;
        return new(Value(0), Value(1), Value(2), Value(3), Value(4), Value(5), setting.Field("RoomPassword")?.String() ?? "");
    }

    private static void Restore(RuntimeObject setting, RoomChoices saved)
    {
        int?[] values = { saved.Map, saved.Think, saved.Speed, saved.Label, saved.Upgrade, saved.Difficulty };
        for (var i = 0; i < Fields.Length; i++)
            if (values[i] is { } value) setting.Call(Fields[i].Setter, value);
        if (saved.Password != null) setting.Call("UpdateRoomPassword", saved.Password);
        Plugin.Diagnostics.Write("roomMemory.restore fields=" + RoomMemoryPlan.Names(saved));
    }

    internal static void Clear()
    {
        _instance = IntPtr.Zero;
        _scanAt = 0;
    }
}
