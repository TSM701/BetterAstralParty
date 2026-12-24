namespace BetterAstralParty;

public readonly record struct VisibleCombat(int MapType, int Hp, int AttackMin, int AttackMax,
    int AttackDie, int DefenseMin, int DefenseMax, bool DodgeAvailable)
{
    public HitModifiers Modifiers { get; init; }
    // The attacker's used Powerful Attack cards, for viewers who know them (ServerFight.Boost).
    public FinalBoost Boost { get; init; }
}

// What the own buttons (ChoiceAdviceUi) and the observer panel (ChoiceVisual) show. Evading is null while the native dodge is unavailable.
public readonly record struct VisibleAdvice(RecommendedAction Recommendation, ChoiceFigures Defending, ChoiceFigures? Evading);

// One choice of the defender. Risk: its chance to be KO'd. Low to High: the damage of a hit that lands, overkill kept, as the fight
// itself shows it (7 at HP 3), and 0 for one the Airbag chip takes or an evade that never fails. Escapes: an evade may also take none of it.
public readonly record struct ChoiceFigures(double Risk, long Low, long High, bool Escapes = false)
{
    internal string Damage => Low == High ? FormattableString.Invariant($"{Low}") : FormattableString.Invariant($"{Low}~{High}");
}

public static class VisibleCombatAdvisor
{
    internal static Func<int, bool>? PveClassifier { get; set; }
    public static bool IsPve(int mapType) => PveClassifier?.Invoke(mapType) ?? (mapType is 4 or 6 or 9 or 10 or 12);

    // rolls: how likely each DEF from Low up is, where that is known not to be even (CardUi.DefenseRolls).
    public static VisibleAdvice? Calculate(VisibleCombat input, (int Low, double[] Rolls)? rolls = null)
    {
        if (!IsPve(input.MapType) || input.Hp is <= 0 or > 10000 || input.AttackDie is < 0 or > 6
            || input.AttackDie == 0 && !input.Modifiers.AttackDice.ZeroOnly
            || !input.Modifiers.Valid || !input.Modifiers.DiceValid || !input.Boost.Valid
            || input.AttackMin < 0 || input.AttackMax < input.AttackMin || input.AttackMax > 1000
            || input.DefenseMin < -1000 || input.DefenseMax < input.DefenseMin || input.DefenseMax > 1000
            || input.AttackMax - input.AttackMin > 100 || input.DefenseMax - input.DefenseMin > 100)
            return null;

        long hitLow = long.MaxValue, hitHigh = 0, missLow = long.MaxValue, missHigh = 0;
        long Hit(long damage) { damage = CombatAdvisor.HitDamage(damage, input.Modifiers, input.Hp); return input.Modifiers.Airbag && damage > input.Hp ? 0 : damage; }
        // The ATK and DEF that unrolled cards leave open are averaged, as Card Advice and the encounter do: a card rolls its range evenly
        // (research.md). Until 2026.12.7-dev.18 the best roll stood here, and a defense of +3~10 read as no KO risk where a low roll was a KO.
        (ChoiceStats Defend, ChoiceStats Dodge) Mean(bool high, HitModifiers modifiers)
        {
            double defendDamage = 0, defendKo = 0, dodgeDamage = 0, dodgeKo = 0;
            for (var atk = input.AttackMin; atk <= input.AttackMax; atk++)
            for (var def = input.DefenseMin; def <= input.DefenseMax; def++)
            {
                var boosted = input.Boost.Apply(atk + input.AttackDie);
                var one = CombatAdvisor.Calculate(new CombatInput(input.Hp, (int)(high ? boosted.High : boosted.Low), input.AttackDie, def) { Modifiers = modifiers }, false);
                var chance = (rolls is { } known ? known.Rolls[def - known.Low] : 1d / (input.DefenseMax - input.DefenseMin + 1)) / (input.AttackMax - input.AttackMin + 1);
                defendDamage += chance * one.Defend.ExpectedDamage; defendKo += chance * one.Defend.KnockoutChance;
                dodgeDamage += chance * one.Dodge.ExpectedDamage; dodgeKo += chance * one.Dodge.KnockoutChance;
            }
            return (new(defendDamage, defendKo, 0), new(dodgeDamage, dodgeKo, 0));
        }
        var allDodge = true;
        double defKoLow = 1, dodgeKoLow = 1;
        // What is not known to be even stays apart: a final-ATK boost raises ATK + die by one of two candidate rules, and a face
        // restriction does not prove equal weights, so every allowed defense face counts for itself. The publicly revealed attack is fixed.
        for (var rule = 0; rule < (input.Boost.Count > 0 ? 2 : 1); rule++)
        for (var face = input.Modifiers.DefenseDistributionUnknown ? input.Modifiers.DefenseDice.Min : 0;
             face <= (input.Modifiers.DefenseDistributionUnknown ? input.Modifiers.DefenseDice.Max : 0); face++)
        {
            if (face > 0 && !input.Modifiers.DefenseDice.Contains(face)) continue;
            var modifiers = face == 0 ? input.Modifiers : input.Modifiers with
                { DefenseDice = DiceFaces.Range(face, face), DefenseDistributionUnknown = false };
            var (defend, dodge) = Mean(rule == 1, modifiers);
            defKoLow = Math.Min(defKoLow, defend.KnockoutChance);
            dodgeKoLow = Math.Min(dodgeKoLow, dodge.KnockoutChance);
            allDodge &= CombatAdvisor.Choose(defend, dodge, modifiers.Airbag, () => Mean(rule == 1, modifiers with { Airbag = false })) == RecommendedAction.Dodge;
            for (var atk = input.AttackMin; atk <= input.AttackMax; atk++)
            {
                var boosted = input.Boost.Apply(atk + input.AttackDie);
                long total = rule == 1 ? boosted.High : boosted.Low;
                var miss = Hit(total); missLow = Math.Min(missLow, miss); missHigh = Math.Max(missHigh, miss);
                for (var def = input.DefenseMin; def <= input.DefenseMax; def++)
                for (var die = 0; die <= 6; die++)
                {
                    if (!modifiers.DefenseDice.Contains(die)) continue;
                    var hit = Hit(Math.Max(1, total - def - die)); hitLow = Math.Min(hitLow, hit); hitHigh = Math.Max(hitHigh, hit);
                }
            }
        }
        // An active Shushu shield recommends dodge even where the native dodge is unavailable. Probabilities remain unchanged.
        var recommendation = input.Modifiers.ShushuShield || input.DodgeAvailable && allDodge
            ? RecommendedAction.Dodge : RecommendedAction.Defend;
        var escapes = Enumerable.Range(0, 7).Where(face => input.Modifiers.DodgeDice.Contains(face)).Select(face => CombatAdvisor.Evades(face, input.Modifiers.DodgeBonus, input.AttackDie)).ToArray();
        var always = escapes.All(escape => escape);
        return new(recommendation, new(defKoLow, hitLow, hitHigh),
            input.DodgeAvailable ? always ? new(0, 0, 0) : new(dodgeKoLow, missLow, missHigh, escapes.Any(escape => escape)) : null);
    }
}
