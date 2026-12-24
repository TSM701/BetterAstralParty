using System;
using UnityEngine;

namespace BetterAstralParty;

// Air Bag Effect (에어백 발동 연출; user-requested 2026-12-19): in a fight the server sends the raw damage even when the Airbag
// chip takes it (IncHp -22 on 10 HP), and only afterwards the real change of 0 and the energy spent. The game picks its show
// from HP + IncHp alone (BattleShowDirector.VictimDead), so a saved holder falls like a KO. While the dice still roll this sets
// that message's IncHp to 0, so the game plays its own show of a hit survived, with 0 as the damage, and AirbagArt draws the
// glow over it.
//
// IncHp is the fight message's own field: only VictimHp and VictimIncHp read it outside the tutorial, the player's HP comes
// from the server's later message, and the next fight brings another object. So it is never put back: between the hit and the
// show's decision that would play a survived hit and then a KO.
internal static class AirbagShow
{
    internal const string Feature = "AirbagShow";
    // BattleShowDirector.PKShowProcess.
    private const int ShowDice = 1, AttackerHit = 2;
    private const float WatchSeconds = 8;
    private static readonly bool DevelopmentBuild = Plugin.Version.Contains("-dev.", StringComparison.Ordinal);
    private static readonly string[] IntType = { "System.Int32" };
    private static IntPtr _logicClass, _battleClass;
    // The defender's BattleRole of the last decided fight looked at. Held, so that its address is not used again.
    private static RuntimeObject? _role;
    private static bool _saved, _previewed, _attacked, _drawn;
    private static int _raw;
    private static float _hitAt;
    // The development menu's airbagShow: until it is picked again, every hit that takes HP shows it, chip or not, whoever is hit,
    // and an airbag stands before every defender (AirbagStand).
    private static bool _preview;
    internal static bool Preview => _preview;
    // The saved player and their energy before, until the server's HP and energy for the hit arrive.
    private static RuntimeObject? _player;
    private static int _energy;
    private static float _watchUntil;

    internal static void Tick()
    {
        if (DevelopmentBuild && DevMenu.Pressed("airbagShow"))
        {
            _preview = !_preview;
            DevMenu.Toggled("airbagShow", _preview);
            Plugin.Diagnostics.Write("airbag preview=" + _preview);
        }
        if (!Compatibility.Allowed(Feature)) return;
        try { Step(); }
        catch (Exception ex) { Compatibility.Block(Feature, ex, Clear); }
    }

    // The server's own HP change for a fight whose IncHp this set to 0, or null.
    internal static int? Raw(RuntimeObject defender) => _saved && _role?.Pointer == defender.Pointer ? _raw : null;

    // PvP, cleanup and the breaker: the drawing goes, the fight message stays as it is.
    internal static void Clear()
    {
        _drawn = false; _player = null; _preview = false;
        AirbagArt.Clear();
    }

    private static void Step()
    {
        if (_logicClass == IntPtr.Zero) _logicClass = RuntimeObject.FindClass("GameLogic", "GameLogicManager");
        if (_battleClass == IntPtr.Zero) _battleClass = RuntimeObject.FindClass("Core.Scene", "BattleSceneController");
        if (_logicClass == IntPtr.Zero || _battleClass == IntPtr.Zero) return;
        var logic = RuntimeObject.StaticField(_logicClass, "_inst");
        if (_player != null) Watch(_player);
        var on = Plugin.AirbagShow.Value || _preview || _previewed;
        // FightLogic.fightStatus: set with the fight's stage, cleared with it.
        if (!on || logic?.Get("fight")?.Field("fightStatus")?.Value<bool>() != true) { Stop(); return; }
        var director = RuntimeObject.StaticField(_battleClass, "inst")?.Field("directorManager");
        var data = director?.Get("fightData");
        var role = data?.Field("defenderInfo");
        if (director == null || role == null || !data!.Field("isEnd")!.Value<bool>()) { Stop(); return; }
        var process = director.Field("_pkShowProcess")!.Value<int>();
        if (_role?.Pointer != role.Pointer)
        {
            Stop();
            // Dice_Show sets ShowDice first of all; before it the last fight's step still stands, and after it the hit may
            // already have read the raw change.
            if (process != ShowDice) return;
            // A counterattack's hit can KO the player the last one spared, which says nothing about the last one.
            if (_player != null) Plugin.Diagnostics.Write("airbag result=Dropped; another hit came before the server's answer");
            _role = role; _player = null; _saved = _previewed = _attacked = false; _hitAt = -1;
            Decide(logic!, director, role);
        }
        if (_saved && _drawn) Play(director, process);
    }

    private static void Decide(RuntimeObject logic, RuntimeObject director, RuntimeObject role)
    {
        var change = role.Get<int>("IncHp");
        if (change >= 0 || role.Get<long>("PlayerId") != director.Field("defendeId")!.Value<long>()
            || !VisibleCombatAdvisor.IsPve(logic.Get("room")?.Get("curRoomInfo")?.Field("info")?.Get<int>("MapType") ?? 0)) return;
        var player = director.Field("_defenderData")!;
        var property = player.Get("Property")!;
        var hp = property.Field("HP")!.Get<int>("Value");
        var energy = Energy(property);
        var holder = player.Get("buffContainer")?.CallOverload("Contain", IntType, AirbagPlan.Buff)?.Value<bool>() == true;
        var saves = Plugin.AirbagShow.Value && AirbagPlan.Saves(holder, energy, hp, change);
        // A KO never leads to the chain attack, a survived hit does: nobody has seen what the server sends with both.
        var chain = role.Get<long>("ChainAttacker") != 0;
        if (holder) Plugin.Diagnostics.Write($"airbag holder hp={hp}; incHp={change}; energy={energy}; chain={chain}; saves={saves}");
        if (chain || !saves && !_preview) return;
        _previewed = !saves;
        role.Set("IncHp", 0);
        _raw = change; _saved = true;
        Plugin.Diagnostics.Write($"airbag shown; raw={change}; incHp={role.Get<int>("IncHp")}; preview={_previewed}");
        if (saves) { _player = player; _energy = energy; _watchUntil = -1; }
        var victim = director.Get("victim")!;
        _drawn = true;
        AirbagArt.Prepare(director.Field("PKCamera")!.Field("PKMainCamera")!, victim, victim.Field("_UI")!.Field("com_Defend")!);
    }

    private static void Play(RuntimeObject director, int process)
    {
        if (_hitAt < 0)
        {
            // The hit starts the damage number's transition; the next step of the show is the fallback.
            _attacked |= process == AttackerHit;
            var panel = director.Get("victim")!.Field("_UI")!.Field("com_Defend")!;
            if (!_attacked || process == AttackerHit && !panel.Field("DamgeFloat")!.Get<bool>("playing") && !panel.Field("HugeDamage")!.Get<bool>("playing")) return;
            _hitAt = Time.time; // Scaled, as the show's timelines are.
            AirbagArt.Open(AirbagStand.Take());
        }
        var t = Time.time - _hitAt;
        if (t >= AirbagPlan.End || !AirbagArt.Draw(t)) Stop();
    }

    private static void Stop()
    {
        if (!_drawn) return;
        _drawn = false;
        AirbagArt.Clear();
    }

    // The save is worked out from the chip's text, so the server has the last word: a holder who then loses their HP was KO'd,
    // and a rule that shows a KO as a save is worse than none.
    private static void Watch(RuntimeObject player)
    {
        var property = player.Get("Property")!;
        int hp = property.Field("HP")!.Get<int>("Value"), energy = Energy(property);
        var outcome = AirbagPlan.After(_energy, energy, hp);
        // The game handles the server's next messages once the fight's window has closed.
        if (outcome == AirbagPlan.Outcome.Waiting && (_drawn || _watchUntil < 0)) { _watchUntil = Time.unscaledTime + WatchSeconds; return; }
        if (outcome == AirbagPlan.Outcome.Waiting && Time.unscaledTime < _watchUntil) return;
        _player = null;
        Plugin.Diagnostics.Write($"airbag result={outcome}; hp={hp}; energy={_energy}>{energy}");
        if (outcome == AirbagPlan.Outcome.Ko) throw new InvalidOperationException("Air Bag Effect showed a KO as a save");
    }

    private static int Energy(RuntimeObject property) => property.Field("EnergyNum")!.Field("property")!.Get<int>("Value");
}
