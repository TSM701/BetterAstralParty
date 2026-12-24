namespace BetterAstralParty;

internal readonly record struct EncounterInput(int MapType, int Hp, int Attack, int Defense,
    int EnemyHp, int EnemyAttack, int EnemyDefense, bool Counter)
{
    public HitModifiers Modifiers { get; init; }
    public HitModifiers EnemyModifiers { get; init; }
    // The local player's battle cards and the cost one attack or one defense may spend; the array is replaced, never changed.
    public CardBonus[]? Cards { get; init; }
    public int CostLimit { get; init; }
    // What Card Advice would go for in the fight and in its counterattack.
    public CardAim AttackAim { get; init; }
    public CardAim DefendAim { get; init; }
}

internal readonly record struct EncounterAdvice(bool? Attack, double EnemyKoMin, double EnemyKoMax,
    double SelfKoMin, double SelfKoMax)
{
    // The same exchange with the cards that gain most, or null when no affordable card changes a figure the table shows.
    public (double EnemyKo, double SelfKo)? WithCards { get; init; }
    internal string Quick => $"상대 KO {CombatAdvisor.WholePercent(EnemyKoMax)}\n내 KO {CombatAdvisor.WholePercent(SelfKoMin)}";
    // Both chances side by side where the cards change a shown figure (user-chosen 2026-12-20, draft 나 of
    // artifacts/cc/encounter-card-drafts); null keeps the two lines of Quick. Two headers, then label, bare, with cards.
    internal string[]? Table
    {
        get
        {
            if (WithCards is not { } cards) return null;
            var enemy = (Bare: CombatAdvisor.WholePercent(EnemyKoMax), Cards: CombatAdvisor.WholePercent(cards.EnemyKo));
            var self = (Bare: CombatAdvisor.WholePercent(SelfKoMin), Cards: CombatAdvisor.WholePercent(cards.SelfKo));
            return enemy.Bare == enemy.Cards && self.Bare == self.Cards ? null
                : new[] { "카드 없이", "카드 사용", "상대 KO", enemy.Bare, enemy.Cards, "내 KO", self.Bare, self.Cards };
        }
    }
}

internal static class EncounterAdvisor
{
    // The exchange with the cards Card Advice would show in the fight: attack cards for the enemy's KO and, with a full limit
    // of their own, defense cards for the counterattack. Attack cards the fight would show for damage are left out. Null
    // unless they gain more KO chance than the bare exchange, so cards are never spent for HP alone.
    private static (double Gain, double EnemyKo, double SelfKo)? BestWithCards(EncounterInput input, double bareGain)
    {
        if (input.Cards is not { Length: > 0 } hand) return null;
        var fight = new PlanFight(true, input.EnemyHp, input.Attack, new[] { 1d }, input.EnemyDefense, input.EnemyDefense)
            { Modifiers = input.EnemyModifiers, Incoming = input.Counter ? CardPlanner.Incoming(input.Hp, input.EnemyAttack, input.Defense, input.Modifiers, hand, input.CostLimit, input.DefendAim) : 0 };
        // Both sets on show: the table counts the best one.
        var plan = CardPlanner.Choose(fight, hand.Take(11).Select(card => (CardBonus?)card).ToArray(), input.CostLimit, aim: input.AttackAim)!.Value;
        var then = plan.Kind == PlanKind.Damage ? plan.Now : plan.Then;
        return then.Gain > bareGain + 0.000001 ? (then.Gain, then.EnemyKo, then.SelfKo) : null;
    }

    internal static EncounterAdvice? Calculate(EncounterInput input)
    {
        if (!input.Modifiers.Valid || !input.EnemyModifiers.Valid || !input.Modifiers.PreRollDiceKnown || !input.EnemyModifiers.PreRollDiceKnown
            || !CardAdvisor.Valid(new(input.MapType, input.EnemyHp, input.Attack, input.Attack,
                input.EnemyDefense, input.EnemyDefense))
            || !CardAdvisor.Valid(new(input.MapType, input.Hp, input.EnemyAttack, input.EnemyAttack,
                input.Defense, input.Defense))) return null;

        double enemyMin = 1, enemyMax = 0, selfMin = 1, selfMax = 0;
        double bestKoGain = double.NegativeInfinity, bestDamageGain = double.NegativeInfinity;
        const double epsilon = 0.000001;
        var outgoingOptions = new[] {
            CardAdvisor.BeforeRoll(input.EnemyHp, input.Attack, input.EnemyDefense, false, input.EnemyModifiers),
            CardAdvisor.BeforeRoll(input.EnemyHp, input.Attack, input.EnemyDefense, true, input.EnemyModifiers) };
        var incomingOptions = input.Counter ? new[] {
            CardAdvisor.BeforeRoll(input.Hp, input.EnemyAttack, input.Defense, false, input.Modifiers),
            CardAdvisor.BeforeRoll(input.Hp, input.EnemyAttack, input.Defense, true, input.Modifiers) } : new ChoiceStats[2];
        // ponytail: one basic exchange, not a reward/mission planner; add public special-rule
        // handlers when supported. No dice seeds or future random results.
        for (var enemyDodge = 0; enemyDodge < 2; enemyDodge++)
        for (var selfDodge = 0; selfDodge < 2; selfDodge++)
        {
            var outgoing = outgoingOptions[enemyDodge];
            var incoming = incomingOptions[selfDodge];
            // A knocked-out defender cannot make the return attack.
            var survives = 1 - outgoing.KnockoutChance;
            var selfKo = incoming.KnockoutChance * survives;
            var selfDamage = incoming.ExpectedDamage * survives;
            enemyMin = Math.Min(enemyMin, outgoing.KnockoutChance);
            enemyMax = Math.Max(enemyMax, outgoing.KnockoutChance);
            selfMin = Math.Min(selfMin, selfKo);
            selfMax = Math.Max(selfMax, selfKo);
            var koGain = outgoing.KnockoutChance - selfKo;
            var damageGain = outgoing.ExpectedDamage - selfDamage;
            // Choose one achievable pair, not separately combined best-case statistics.
            if (koGain > bestKoGain + epsilon
                || Math.Abs(koGain - bestKoGain) <= epsilon && damageGain > bestDamageGain + epsilon)
            {
                bestKoGain = koGain;
                bestDamageGain = damageGain;
            }
        }
        var advice = new EncounterAdvice(null, enemyMin, enemyMax, selfMin, selfMax);
        if (BestWithCards(input, bestKoGain) is { } played)
        {
            var counted = advice with { WithCards = (played.EnemyKo, played.SelfKo) };
            // Cards the table cannot show do not move the recommendation either: the two never disagree.
            if (counted.Table != null) (advice, bestKoGain) = (counted, played.Gain);
        }
        var attack = bestKoGain > epsilon || Math.Abs(bestKoGain) <= epsilon && bestDamageGain > epsilon;
        return advice with { Attack = attack };
    }
}
