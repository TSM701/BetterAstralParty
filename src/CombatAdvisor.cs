namespace BetterAstralParty;

// Zero is the ordinary 1..6 set. Bits represent achievable faces, not hidden rolls. Bit 0 is a face of 0, which only a
// rule gives: Moses's 약점 (STRBuff 1250201) makes the marked side's dice 0 against Moses.
public readonly record struct DiceFaces(byte Mask = 0)
{
    private uint Bits => Mask == 0 ? 126u : Mask;
    public bool Valid => (Mask & 128) == 0;
    // Shown dice read 0 here, the value elsewhere means "not revealed yet"; callers check this instead.
    public bool ZeroOnly => Mask == 1;
    public int Min => System.Numerics.BitOperations.TrailingZeroCount(Bits);
    public int Max => System.Numerics.BitOperations.Log2(Bits);
    public int Count => System.Numerics.BitOperations.PopCount(Bits);
    public bool Contains(int die) => die is >= 0 and <= 6 && (Bits & (1u << die)) != 0;
    internal static DiceFaces Range(int min, int max) => min is >= 0 and <= 6 && max >= min && max <= 6
        ? new((byte)(((1 << (max + 1)) - 1) & ~((1 << min) - 1))) : new(128);
}

// Up to four uncounted buff IDs (ascending) plus the total, as a value so cache keys stay comparable.
public readonly record struct UnknownEffects(int First = 0, int Second = 0, int Third = 0, int Fourth = 0, int Count = 0)
{
    internal int[] Shown => Count switch
    {
        0 => new int[0], 1 => new[] { First }, 2 => new[] { First, Second }, 3 => new[] { First, Second, Third },
        _ => new[] { First, Second, Third, Fourth }
    };
    public override string ToString() => Count == 0 ? "none" : string.Join(",", Shown) + (Count > 4 ? $" (+{Count - 4})" : "");
}

// A value snapshot shared by every advisor and cache key. Native ATK/DEF buffs
// are already resolved in the displayed stats, never added here a second time.
public readonly record struct HitModifiers(int Bonus = 0, int Cap = 0, bool Immune = false)
{
    // Recommendation policy only; do not infer shield identity from reduction magnitude.
    public bool ShushuShield { get; init; }
    public int MinimumHp { get; init; }
    public int OnHitBonus { get; init; }
    // Damage the attacker's own shown buffs add to a dice hit (PublicCombatEffects: skill 30802's 3080101, Dessert Banner, Ceremonial Sword), after
    // the minimum 1 like Bonus. A Let Go release is not a dice hit and leaves it out.
    public int DealtBonus { get; init; }
    // The attacker shows Blooming Cactus (PublicCombatEffects.IgnoreDefenseBuff): the defender's DEF stat does not count.
    public bool IgnoreDefense { get; init; }
    // The target's BattleProperty.LockHP is 1 (2026-12-08 update; its attribute plate shows 不受伤害, "takes no damage"). What
    // the server does with it is not observed, so the KO view claims no guaranteed KO while it holds (user-decided 2026-12-08).
    public bool HpLocked { get; init; }
    // The target holds the Airbag chip and the energy it costs (AirbagPlan): a hit for more than its HP takes none, so only one for
    // exactly its HP knocks out. The advice counts it in Lost (user-decided 2026-12-22). HitDamage leaves it out: the dice
    // conditions rely on damage that never falls as the attack die rises.
    public bool Airbag { get; init; }
    // The attacker's chip keeps the counterattack away (PublicCombatEffects: 50024 at half its HP or less, 50059).
    public bool NoCounter { get; init; }
    public DiceFaces AttackDice { get; init; }
    public DiceFaces DefenseDice { get; init; }
    public DiceFaces DodgeDice { get; init; }
    // The defender's dodge cards (EffectType 9, 2026-12-08 update; ServerFight.DodgeBonus): a dodge face of 1 to 6 counts as
    // min(face + bonus, 6), the value the native Dodge_Show expects the server to send (user-decided 2026-12-08, from one logged
    // dodge with a +2 card). Faces are still equally likely, so the high values pile up on 6.
    public int DodgeBonus { get; init; }
    public bool DiceUnsupported { get; init; }
    // An unsupported attacker dice rule only hides pre-roll views; once the attack die is public, defend/dodge still work.
    public bool AttackUnsupported { get; init; }
    public bool AttackDistributionUnknown { get; init; }
    public bool DefenseDistributionUnknown { get; init; }
    // Shown buffs on either combatant that the model does not count; presentation and diagnostics only.
    public UnknownEffects Unknown { get; init; }
    public bool Valid => Bonus is >= -10000 and <= 100 && Cap is >= 0 and <= 10000
        && MinimumHp is >= 0 and <= 10000 && OnHitBonus is >= 0 and <= 100 && DealtBonus is >= 0 and <= 100 && DodgeBonus is >= 0 and <= 6;
    public bool DiceValid => !DiceUnsupported && AttackDice.Valid && DefenseDice.Valid && DodgeDice.Valid;
    public bool PreRollDiceKnown => DiceValid && !AttackUnsupported && !AttackDistributionUnknown && !DefenseDistributionUnknown;
}

// Card 10010 회심의 일격 ("final ATK +50 % for this battle"); Count is 1 once one is in this fight, since a second one adds nothing
// (2026-12-23 log: two of them, ATK 34 + die 6 = 60). The native ATK range never includes it; the server applies it to ATK + die
// and rounds a half up (2026-11-11 logs: 27 -> 41 and 21 -> 32 at +50 %), so +50 % is exact and another percent stays between
// half-up (Low) and ceiling (High).
public readonly record struct FinalBoost(int Percent, int Count)
{
    internal bool Valid => Count == 0 || Percent is > 0 and <= 100 && Count == 1;
    internal FinalBoost Plus(int percent) => percent <= 0 ? this : new(Math.Max(Percent, percent), 1);
    internal (long Low, long High) Apply(long attack)
    {
        if (Count <= 0 || Percent <= 0 || attack <= 0) return (attack, attack);
        var boosted = attack * (100 + Percent);
        return ((boosted + 50) / 100, (boosted + 99) / 100);
    }
    // ATK + die whose boosted total is the server's; null unless exactly one value gives it under every candidate rule.
    internal int? Before(int total)
    {
        int? found = null;
        for (var value = 0; value <= total; value++)
            if (Apply(value) == (total, total)) { if (found != null) return null; found = value; }
        return found;
    }
}

public readonly record struct CombatInput(
    int Hp,
    int FinalAttack,
    int AttackerDie,
    int BaseDefense,
    int DefenseBonusMin = 0,
    int DefenseBonusMax = 0)
{
    public HitModifiers Modifiers { get; init; }
}

public readonly record struct ChoiceStats(
    double ExpectedDamage,
    double KnockoutChance,
    double NoDamageChance);

public readonly record struct CombatAdvice(
    ChoiceStats Defend,
    ChoiceStats Dodge,
    RecommendedAction Recommendation,
    string ReasonKo);

public enum RecommendedAction
{
    Defend,
    Dodge
}

public static class CombatAdvisor
{
    // Runtime trace: final totals are visible during choice (5); result (6) hides them.
    internal static bool IsFinalHpPhase(int step) => step == 5;

    // Dice_Show publishes showResult 2 on a failed dodge, then RefreshPoint_Defender
    // resets changeState to defense and displays zero. The icon alone loses the choice.
    internal static bool IsDodge(int changeState, int showResult) =>
        changeState == 1 || showResult is 1 or 2;

    // Inputs are the final numbers already displayed by the native result UI.
    internal static int RemainingHp(int hp, int attack, int defense, bool dodge,
        int attackDie, HitModifiers modifiers)
        => Math.Max(0, hp - FinalDamage(hp, attack, defense, dodge, attackDie, modifiers));

    internal static int FinalDamage(int hp, int attack, int defense, bool dodge,
        int attackDie, HitModifiers modifiers)
    {
        if (hp is < 0 or > 10000 || attack is < 0 or > 10000 || defense is < 0 or > 10000
            || !modifiers.Valid
            || dodge && (attackDie is < 0 or > 6 || attackDie == 0 && !modifiers.AttackDice.ZeroOnly || defense is > 6))
            throw new ArgumentOutOfRangeException(nameof(hp));
        // Zero here is the native failed-dodge total, not an achievable pre-roll die.
        var escaped = dodge && (defense > attackDie || defense == 6 && attackDie == 6);
        var damage = escaped ? 0 : HitDamage(dodge ? attack : Math.Max(1, attack - defense), modifiers, hp);
        return (int)damage;
    }

    public static CombatAdvice Calculate(CombatInput input) => Calculate(input, true);

    internal static CombatAdvice Calculate(CombatInput input, bool includeReason)
    {
        Validate(input);

        var defend = EnumerateDefend(input);
        var dodge = EnumerateDodge(input);
        // Explicit user policy: an active Shushu shield always recommends dodge.
        var recommendation = input.Modifiers.ShushuShield ? RecommendedAction.Dodge : Choose(defend, dodge, input.Modifiers.Airbag, () =>
        {
            var bare = input with { Modifiers = input.Modifiers with { Airbag = false } };
            return (EnumerateDefend(bare), EnumerateDodge(bare));
        });
        var reason = !includeReason ? "" : recommendation == RecommendedAction.Defend ? "방어"
            : input.Modifiers.ShushuShield ? "회피: 슈슈 쉴드"
            : dodge.ExpectedDamage == 0 ? "회피: 회피 시 피해 없음"
            : defend.KnockoutChance >= 1 ? "회피: 방어 시 확정 KO" : "회피: 회피 생존 확률이 더 높음";

        return new CombatAdvice(defend, dodge, recommendation, reason);
    }

    private static ChoiceStats EnumerateDefend(CombatInput input)
    {
        var outcomes = 0;
        double totalDamage = 0;
        var knockouts = 0;
        var noDamage = 0;

        for (long bonus = input.DefenseBonusMin; bonus <= input.DefenseBonusMax; bonus++)
        for (var die = 0; die <= 6; die++)
        {
            if (!input.Modifiers.DefenseDice.Contains(die)) continue;
            var damage = Lost(HitDamage(Math.Max(1L, (long)input.FinalAttack - input.BaseDefense - bonus - die), input.Modifiers, input.Hp), input);
            totalDamage += damage;
            knockouts += damage >= input.Hp ? 1 : 0;
            noDamage += damage == 0 ? 1 : 0;
            outcomes++;
        }

        return new ChoiceStats(
            (double)totalDamage / outcomes,
            (double)knockouts / outcomes,
            (double)noDamage / outcomes);
    }

    private static ChoiceStats EnumerateDodge(CombatInput input)
    {
        var successes = DodgeSuccesses(input);
        var count = input.Modifiers.DodgeDice.Count;
        var failures = count - successes;
        var damage = Lost(HitDamage(input.FinalAttack, input.Modifiers, input.Hp), input);
        return new ChoiceStats(
            (double)failures * damage / count,
            damage >= input.Hp ? (double)failures / count : 0,
            damage == 0 ? 1 : (double)successes / count);
    }

    private static int DodgeSuccesses(CombatInput input)
    {
        var successes = 0;
        for (var die = 0; die <= 6; die++)
            if (input.Modifiers.DodgeDice.Contains(die) && Evades(die, input.Modifiers.DodgeBonus, input.AttackerDie)) successes++;
        return successes;
    }

    // Whether an evade die escapes that attack die, the defender's evade cards counted in.
    internal static bool Evades(int die, int bonus, int attackerDie)
    {
        var value = die == 0 ? 0 : Math.Min(die + bonus, 6);
        return value > attackerDie || value == 6 && attackerDie == 6;
    }

    // HP a failed dodge loses, which the dodge badge shows instead of the mean (user-decided 2026-11-15);
    // 0 when every allowed dodge face escapes.
    internal static double FailedDodgeDamage(CombatInput input) => DodgeSuccesses(input) == input.Modifiers.DodgeDice.Count ? 0
        : Lost(HitDamage(input.FinalAttack, input.Modifiers, input.Hp), input);

    // All advisors compare HP actually lost: never overkill damage, and none from a hit the target's Airbag takes.
    private static long Lost(long damage, CombatInput input) =>
        input.Modifiers.Airbag && damage > input.Hp ? 0 : Math.Min(input.Hp, damage);

    // Successful dodges never enter this resolver. Zero-damage events are not hits.
    // ponytail: single-hit model. Additive modifiers precede the cap; verify mixed
    // shield/increase ordering in solo play before treating it as an exact game rule.
    internal static long HitDamage(long baseDamage, HitModifiers modifiers, int hp)
    {
        if (baseDamage <= 0 || modifiers.Immune) return 0;
        var damage = Math.Max(0, baseDamage + modifiers.Bonus + modifiers.DealtBonus);
        if (damage > 0) damage += modifiers.OnHitBonus;
        damage = Math.Min(damage, modifiers.Cap > 0 ? modifiers.Cap : long.MaxValue);
        return modifiers.MinimumHp > 0 ? Math.Min(damage, Math.Max(0, hp - modifiers.MinimumHp)) : damage;
    }

    // User policy (2026-11-20, replacing 2026-11-06's dodge only against a certain KO), shared by the Defend/Dodge advice
    // and the defender's reply that card and encounter advice model: dodge when a dodge is knocked out less often than
    // defending, or when a dodge takes nothing (a fixed dodge face) while defending can lose HP. Ties defend.
    private const double SameChance = 1e-9;
    // A ready Airbag lowers KO chances. Where it leaves them equal, the rule answers as without the chip (bare), so that its energy is
    // not spent to spare a few HP.
    internal static RecommendedAction Choose(ChoiceStats defend, ChoiceStats dodge, bool airbag, Func<(ChoiceStats Defend, ChoiceStats Dodge)> bare)
    {
        if (airbag && Math.Abs(dodge.KnockoutChance - defend.KnockoutChance) <= SameChance) (defend, dodge) = bare();
        return dodge.KnockoutChance < defend.KnockoutChance - SameChance || dodge.ExpectedDamage == 0 && defend.ExpectedDamage > 0
            ? RecommendedAction.Dodge : RecommendedAction.Defend;
    }

    // Every KO chance on show: whole percents, where a chance that is neither stays off 0 % and 100 %.
    internal static string WholePercent(double chance) => ShownPercent(chance) switch { 0.5 => "<1%", 99.5 => ">99%",
        var whole => whole.ToString(System.Globalization.CultureInfo.InvariantCulture) + "%" };
    // The figure WholePercent shows, as a number: chances that look the same are equal here (0.5 stands for <1%, 99.5 for >99%).
    internal static double ShownPercent(double chance) => chance <= 1e-9 ? 0 : chance >= 1 - 1e-9 ? 100
        : chance < 0.005 ? 0.5 : chance >= 0.995 ? 99.5 : Math.Round(chance * 100, MidpointRounding.AwayFromZero);

    private static void Validate(CombatInput input)
    {
        if (input.Hp <= 0) throw new ArgumentOutOfRangeException(nameof(input), "HP는 1 이상이어야 합니다.");
        if (input.FinalAttack < 0) throw new ArgumentOutOfRangeException(nameof(input), "최종 공격력은 음수일 수 없습니다.");
        if (!input.Modifiers.Valid || !input.Modifiers.DiceValid || input.Modifiers.DefenseDistributionUnknown)
            throw new ArgumentOutOfRangeException(nameof(input), "Invalid hit modifiers");
        if (input.AttackerDie is < 0 or > 6 || input.AttackerDie == 0 && !input.Modifiers.AttackDice.ZeroOnly)
            throw new ArgumentOutOfRangeException(nameof(input), "공격 주사위는 1~6이어야 합니다.");
        if (input.DefenseBonusMin > input.DefenseBonusMax || (long)input.DefenseBonusMax - input.DefenseBonusMin > 100)
            throw new ArgumentOutOfRangeException(nameof(input), "방어 보정 범위가 올바르지 않습니다.");
    }
}

// Tells a counterattack from the attack it answers. BattleShowDirector.COUNTERATTACK is written when a defender chose, true when the
// server announces a counterattack, and PK_SHow keeps the window open for it then. So in the counterattack itself, a battle of its own with
// the two sides swapped, it is still true until that defender has chosen; from there on the answer is kept until another battle starts.
internal sealed class CounterattackTrack
{
    private (long Attacker, long Defender)? _announced, _counter;
    private bool _ended;

    // ended: whether the server has decided the shown battle; null while no battle data is there.
    internal bool Step((long Attacker, long Defender) pair, bool flag, bool? ended)
    {
        if (ended is { } now) { if (_ended && !now) _counter = null; _ended = now; }
        if (pair == _counter) return true;
        // The flag stands from the announcement to the counterattack without a break: what was announced before it fell is over, or the same
        // two meeting again the other way round would pass for one.
        if (!flag) { _announced = null; return false; }
        if (_announced is { } announced && pair == (announced.Defender, announced.Attacker)) { _counter = pair; return true; }
        _announced = pair;
        return false;
    }
}
