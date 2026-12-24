namespace BetterAstralParty;

// The decided fight (user-decided 2026-11-08). Once both sides have chosen, the server's BattleS2C sets isEnd and starts
// BattleShowDirector.PlayBattleResult, and FightLogic.battleFightData then holds the dice (Point), the totals (Atk, Def),
// the dodge and the defender's HP change (IncHp: the game shows it as the hit value, and VictimDead is HP + IncHp <= 0).
// Never read before isEnd: until then the fight is still being chosen. The one exception is Rolled below.
// Since the 2026-12-08 update a dodge is decided by the attack die against the choice reply's value (BattleChoiceS2C.Val, kept
// as the director's defendDiceResult; BattleShowDirector.DefendDiceSuccess), which the dodge show expects to be the rolled dodge
// die (Point) plus the defender's DodgePoint, at most 6. DodgeDie is that value; DodgePoint is logged.
// Airbag is the server's raw change of a hit Air Bag Effect shows as a save (AirbagShow, whose IncHp, and so HpChange, is 0).
internal readonly record struct ServerFight(int AttackDie, int DefenseDie, int Attack, int Defense, bool Dodge, int HpChange, int DodgeDie, int DodgePoint, int? Airbag = null)
{
    private const int PowerfulAttack = 10010, DodgeEffect = 9;
    // Session breaker: a failed read leaves the views on their pre-choice bounds; advice and dice keep working.
    private static bool _failed;

    internal static ServerFight? Decided(RuntimeObject? director)
    {
        if (_failed || director == null) return null;
        try
        {
            if (Shown(director) is not { } fight || !fight.Data.Field("isEnd")!.Value<bool>()) return null;
            return new(fight.Attacker.Get<int>("Point"), fight.Defender.Get<int>("Point"), fight.Attacker.Get<int>("Atk"),
                fight.Defender.Get<int>("Def"), fight.Defender.Get<bool>("Dodge"), fight.Defender.Get<int>("IncHp"),
                director.Field("defendDiceResult")!.Value<int>(), fight.Defender.Get<int>("DodgePoint"), AirbagShow.Raw(fight.Defender));
        }
        catch (Exception ex) { Fail(ex); return null; }
    }

    // Whether Decided has an answer, for a look each frame.
    internal static bool Ended(RuntimeObject? director)
    {
        if (_failed || director == null) return false;
        try { return Shown(director) is { } fight && fight.Data.Field("isEnd")!.Value<bool>(); }
        catch (Exception ex) { Fail(ex); return false; }
    }

    // Rolled card values (user-decided 2026-11-11): the server sends every rolled card bonus the moment the card is used
    // (a non-end BattleS2C), before either die. Atk then holds the attacker's value plus its thrown die (Point), and Def the
    // defender's value plus its die once the fight ends; in the logged match of 2026-11-10 that value equalled the final
    // total minus the die in all 21 attacks and 20 defenses. Callers use it only for a viewer with nothing left to choose.
    // Powerful Attack (card 10010) boosts ATK + die once the die is thrown (2026-11-11: Atk 24 with Point 0, then 41 with
    // Point 3), so a boosted attacker's value is the one whose boosted total is Atk, or none while the rule leaves several.
    internal static (int? Attack, int? Defense)? Rolled(RuntimeObject? director)
    {
        if (_failed || director == null) return null;
        try
        {
            if (Shown(director) is not { } fight) return null;
            var atk = fight.Attacker.Get<int>("Atk");
            var point = fight.Attacker.Get<int>("Point");
            var boost = AttackerBoost(fight.Attacker);
            return (boost.Count == 0 || point == 0 ? atk - point : boost.Before(atk) - point,
                fight.Defender.Get<int>("Def") - fight.Defender.Get<int>("Point"));
        }
        catch (Exception ex) { Fail(ex); return null; }
    }

    // The shown fight's attacker's Powerful Attack cards. CardCombatBonus lists every used attack or defense card with its
    // rolled value (TutorialLogic.CalFightCardValue; UseCards holds hand-card GUIDs, not card IDs). The cards show publicly
    // only in the result show (Dice_Show), so callers pass this only to the attacker itself and to spectators.
    internal static FinalBoost Boost(RuntimeObject? director)
    {
        if (_failed || director == null) return default;
        try { return Shown(director) is { } fight ? AttackerBoost(fight.Attacker) : default; }
        catch (Exception ex) { Fail(ex); return default; }
    }

    // The shown fight's defender's dodge cards, which the defend/dodge advice counts (HitModifiers.DodgeBonus, user-decided
    // 2026-12-08). Like Boost it reads CardCombatBonus, which the server fills at each card's use (seen 0.2 s after the card,
    // 2 s before the choice); callers pass it to the local defender, whose own card it is, and to viewers who see rolled values.
    internal static int DodgeBonus(RuntimeObject? director)
    {
        if (_failed || director == null) return 0;
        try { return Shown(director) is { } fight ? DodgeCardBonus(fight.Defender) : 0; }
        catch (Exception ex) { Fail(ex); return 0; }
    }

    // The summed CardBonus of a role's dodge cards (EffectType 9, new in the 2026-12-08 update), as the native dodge show sums
    // the dodge bonus it shows (BattleShowDirector.GetPointInfos type 2 reads each CardId's EffectType).
    internal static int DodgeCardBonus(RuntimeObject role)
    {
        var bonus = role.Get("CardCombatBonus");
        var sum = 0;
        for (int i = 0, total = bonus?.Get<int>("Count") ?? 0; i < total; i++)
        {
            var card = bonus!.Call("get_Item", i)!;
            if (PublicCombatEffects.CardEffect(card.Get<int>("CardId")) == DodgeEffect) sum += card.Get<int>("CardBonus");
        }
        return sum;
    }

    private static FinalBoost AttackerBoost(RuntimeObject attacker)
    {
        var bonus = attacker.Get("CardCombatBonus");
        for (int i = 0, total = bonus?.Get<int>("Count") ?? 0; i < total; i++)
            // The live card's percent (Params [ATK min, max, final percent]); an unreadable one leaves the boost invalid.
            if (bonus!.Call("get_Item", i)!.Get<int>("CardId") == PowerfulAttack) return new(PublicCombatEffects.Parameter("Card", PowerfulAttack, 2, 3, 0, 0) ?? 0, 1);
        return default;
    }

    // Whether the shown fight is a counterattack, which nobody answers with another one (none of the 15 logged on 2026-12-23 was, and
    // a monster with the Counter flag did not in the reported one). Both the advice and the counter icons ask, each on its own.
    private static readonly CounterattackTrack Counter = new();
    private static bool _counterFailed;
    internal static bool Counterattack(RuntimeObject? director)
    {
        if (_counterFailed || director == null) return false;
        try
        {
            return Counter.Step((director.Field("attackerId")!.Value<long>(), director.Field("defendeId")!.Value<long>()),
                director.Field("COUNTERATTACK")!.Value<bool>(), director.Get("fightData")?.Field("isEnd")?.Value<bool>());
        }
        catch (Exception ex) { _counterFailed = true; Plugin.Diagnostics.Error("ServerFight.Counterattack", ex); return false; }
    }

    // Whether the shown fight's attack has begun: its cutscene, the KO or survived show and a chain attack all follow (PK_SHow). Null while
    // the data is a counterattack's already and the stage still the last fight's. Nothing resets the game's step, so one past the dice
    // counts for a decided fight only: the decision and the step back to the dice come in one call.
    private const int AttackerHit = 2; // BattleShowDirector.PKShowProcess.
    private static bool _attackFailed;
    internal static bool? Attacked(RuntimeObject? director)
    {
        if (_attackFailed || director == null) return false;
        try
        {
            if (director.Field("_pkShowProcess")!.Value<int>() < AttackerHit) return false;
            return Shown(director) is { } fight ? fight.Data.Field("isEnd")!.Value<bool>() : null;
        }
        catch (Exception ex) { _attackFailed = true; Plugin.Diagnostics.Error("ServerFight.Attacked", ex); return false; }
    }

    // ActiveBattlePlatform binds the shown fight's players; a counterattack is its own battle with its own data.
    private static (RuntimeObject Data, RuntimeObject Attacker, RuntimeObject Defender)? Shown(RuntimeObject director)
    {
        var data = director.Get("fightData");
        var attacker = data?.Field("attackerInfo");
        var defender = data?.Field("defenderInfo");
        if (data == null || attacker == null || defender == null
            || attacker.Get<long>("PlayerId") != director.Field("attackerId")!.Value<long>()
            || defender.Get<long>("PlayerId") != director.Field("defendeId")!.Value<long>()) return null;
        return (data, attacker, defender);
    }

    private static void Fail(Exception ex)
    {
        _failed = true;
        Plugin.Diagnostics.Error("ServerFight", ex);
    }
}
