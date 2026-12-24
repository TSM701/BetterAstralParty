using System;
using UnityEngine;

namespace BetterAstralParty;

// Air Bag Indicator (에어백 준비 표시; user-requested 2026-12-23, draft 바 of artifacts/cc/airbag-mark-drafts): the game shows the
// Airbag chip nowhere in a fight, so a defender who holds it with the energy it costs gets the chip's airbag on the floor in
// front of them. When the chip then takes a hit, Air Bag Effect opens this very airbag. AirbagPlan has the motion, AirbagProp the
// drawing. Not before an attacker (user, 2026-12-23): the chip works only for the one who is hit, whom a counterattack makes the
// defender.
internal static class AirbagStand
{
    internal const string Feature = "AirbagStand";
    // BattleShowDirector.PKShowProcess.
    private const int ShowDice = 1, DefenderDead = 3;
    private const float ScanEvery = .1f;
    private static readonly string[] IntType = { "System.Int32" };
    private static IntPtr _logicClass, _battleClass;
    private static float _scanAt;
    // The defender's panel and player that the airbag below stands for, since when the header shows, and the airbag's own times.
    private static IntPtr _panel, _player;
    private static AirbagProp? _prop;
    private static float _headerSince = -1, _start = -1, _leave = -1;
    // This fight's dice rolled. Until then the game's show may still stand at the last fight's step.
    private static bool _rolled;

    private static void Watch(RuntimeObject? actor, RuntimeObject? player, bool preview)
    {
        var ui = actor?.Field("_UI");
        var panel = ui?.Get<bool>("isDisposed") == false ? ui.Field("com_Defend") : null;
        if ((panel?.Pointer ?? IntPtr.Zero) != _panel || (player?.Pointer ?? IntPtr.Zero) != _player)
        { Clear(); _panel = panel?.Pointer ?? IntPtr.Zero; _player = player?.Pointer ?? IntPtr.Zero; }
        if (panel == null || player == null) return;
        var energy = player.Get("Property")?.Field("EnergyNum")?.Field("property")?.Get<int>("Value") ?? 0;
        var ready = preview || energy >= AirbagPlan.Energy && player.Get("buffContainer")?.CallOverload("Contain", IntType, AirbagPlan.Buff)?.Value<bool>() == true;
        if (_prop != null)
        {
            if (!ready) Leave("energy " + energy);
            else if (_start < 0 && _prop.Loaded) _start = Time.time;
            return;
        }
        // It comes with the header, as the counter icon does; the dice take the header away for the rest of the fight.
        var header = panel.Call("GetChild", "n24");
        if (!BattleStatusLayout.CounterReady(GameUi.Visible(header) && header!.Get<float>("alpha") > 0, Time.unscaledTime, ref _headerSince) || !ready) return;
        _prop = new(panel);
        Plugin.Diagnostics.Write($"airbag stand energy={energy}; preview={preview}");
    }

    private static void Move()
    {
        if (_prop == null || _start < 0) return;
        var fade = _leave < 0 ? 1 : 1 - (Time.time - _leave) / AirbagPlan.Leave;
        if (fade <= 0 || !_prop.Show(AirbagPlan.Stand(Time.time - _start), fade)) Drop();
    }

    private static void Leave(string why)
    {
        if (_prop == null || _leave >= 0) return;
        Plugin.Diagnostics.Write("airbag stand gone=" + why);
        if (_start < 0) Drop(); // Nothing of it has shown yet.
        else _leave = Time.time;
    }

    private static void Drop() { var prop = _prop; _prop = null; _start = _leave = -1; prop?.Dispose(); }
    internal static void Clear() { _panel = _player = IntPtr.Zero; _headerSince = -1; _rolled = false; Drop(); }

    internal static void Tick()
    {
        if (!Compatibility.Allowed(Feature)) return;
        try
        {
            if (Time.unscaledTime >= _scanAt) { _scanAt = Time.unscaledTime + ScanEvery; Scan(); }
            Move();
        }
        catch (Exception ex) { Compatibility.Block(Feature, ex, Clear); }
    }

    // The hit Air Bag Effect shows opens the airbag that stands there: where its middle is in the panel, or null. It is gone from
    // here. A failure is this feature's, not the effect's.
    internal static (float X, float Y)? Take()
    {
        try
        {
            if (_prop == null) return null;
            var at = _start >= 0 && _leave < 0 ? AirbagProp.Middle(AirbagPlan.Stand(Time.time - _start)) : ((float, float)?)null;
            Plugin.Diagnostics.Write("airbag stand gone=hit");
            Drop();
            return at;
        }
        catch (Exception ex) { Compatibility.Block(Feature, ex, Clear); return null; }
    }

    private static void Scan()
    {
        if (_logicClass == IntPtr.Zero) _logicClass = RuntimeObject.FindClass("GameLogic", "GameLogicManager");
        if (_battleClass == IntPtr.Zero) _battleClass = RuntimeObject.FindClass("Core.Scene", "BattleSceneController");
        if (_logicClass == IntPtr.Zero || _battleClass == IntPtr.Zero) return;
        var preview = AirbagShow.Preview;
        var logic = Plugin.AirbagStand.Value || preview ? RuntimeObject.StaticField(_logicClass, "_inst") : null;
        var director = logic?.Get("fight")?.Field("fightStatus")?.Value<bool>() == true
            && VisibleCombatAdvisor.IsPve(logic.Get("room")?.Get("curRoomInfo")?.Field("info")?.Get<int>("MapType") ?? 0)
            ? RuntimeObject.StaticField(_battleClass, "inst")?.Field("directorManager") : null;
        if (director == null) { Clear(); return; }
        Watch(director.Get("victim"), director.Field("_defenderData"), preview);
        // The KO show takes the airbag away: damage for exactly the HP left, or Air Bag Effect is OFF.
        var process = director.Field("_pkShowProcess")!.Value<int>();
        if (process == ShowDice) _rolled = true;
        else if (_rolled && process == DefenderDead) Leave("ko");
    }
}
