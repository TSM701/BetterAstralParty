namespace BetterAstralParty;

internal readonly record struct EncounterInput(int MapType, int Hp, int Attack, int Defense,
    int EnemyHp, int EnemyAttack, int EnemyDefense, bool Counter)
{
    public HitModifiers Modifiers { get; init; }
    public HitModifiers EnemyModifiers { get; init; }
    // The local player's battle cards and the cost one attack or one defense may spend; the array is replaced, never changed.
    public CardBonus[]? Cards { get; init; }
    public int CostLimit { get; init; }
}

internal readonly record struct EncounterAdvice(bool? Attack, double EnemyKoMin, double EnemyKoMax,
    double SelfKoMin, double SelfKoMax)
{
    // The same exchange with the cards that gain most, or null when no affordable card changes a figure the table shows.
    public (double EnemyKo, double SelfKo)? WithCards { get; init; }
    internal string Quick => $"상대 KO {CombatAdvisor.Probability(EnemyKoMax)}%\n내 KO {CombatAdvisor.Probability(SelfKoMin)}%";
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
    // Cards played together: how likely each summed bonus is (index = bonus; every card rolls its range evenly, replays
    // 2026-12-20), and what they do besides. A DEF debuff stops at 0 here, the lower of the two rules it may follow.
    private sealed record CardSet(double[] Rolls, int Lowered, FinalBoost Boost, bool PreventCounter)
    {
        internal CardSet Add(CardBonus card)
        {
            var rolls = new double[Rolls.Length + card.Max];
            for (var sum = 0; sum < Rolls.Length; sum++)
                for (var bonus = card.Min; bonus <= card.Max; bonus++) rolls[sum + bonus] += Rolls[sum] / (card.Max - card.Min + 1);
            return new(rolls, Lowered + card.TargetDefense, Boost.Plus(card.FinalPercent), PreventCounter || card.PreventCounter);
        }
    }

    // Every affordable choice of the given cards, none first; equal cards stand together, so each choice comes once.
    private static IEnumerable<CardSet> Sets(CardBonus[] cards, int from, int cost, CardSet played)
    {
        yield return played;
        for (var i = from; i < cards.Length; i++)
        {
            if (cards[i].Cost > cost || i > from && cards[i] == cards[i - 1]) continue;
            foreach (var set in Sets(cards, i + 1, cost - cards[i].Cost, played.Add(cards[i]))) yield return set;
        }
    }

    // The best exchange with cards: attack cards for the enemy's KO and, with a full limit of their own, defense cards for
    // the counterattack. Null unless it gains more KO chance than the bare exchange, so cards are never spent for HP alone.
    private static (double Gain, double EnemyKo, double SelfKo)? BestWithCards(EncounterInput input, double bareGain)
    {
        if (input.Cards is not { Length: > 0 } hand) return null;
        var known = new Dictionary<(bool Attack, bool Dodge, int Bonus, int Lowered, FinalBoost Boost), double>();
        double Knockout(CardSet set, bool attack, bool dodge)
        {
            double total = 0;
            for (var bonus = 0; bonus < set.Rolls.Length; bonus++)
            {
                if (set.Rolls[bonus] == 0) continue;
                var key = (attack, dodge, bonus, set.Lowered, set.Boost);
                if (!known.TryGetValue(key, out var chance))
                    known[key] = chance = (attack
                        ? CardAdvisor.BeforeRoll(input.EnemyHp, input.Attack + bonus, CardAdvisor.LoweredDefense(input.EnemyDefense, set.Lowered, true),
                            dodge, input.EnemyModifiers, set.Boost)
                        : CardAdvisor.BeforeRoll(input.Hp, input.EnemyAttack, input.Defense + bonus, dodge, input.Modifiers)).KnockoutChance;
                total += set.Rolls[bonus] * chance;
            }
            return total;
        }
        IEnumerable<CardSet> Choices(bool attack) => Sets(hand.Where(card => card.Attack == attack).GroupBy(card => card).SelectMany(group => group).ToArray(),
            0, input.CostLimit, new CardSet(new[] { 1d }, 0, default, false));

        double incoming = input.Counter ? 1 : 0;
        if (input.Counter)
            // The shield's advice is always Dodge, where DEF cards do nothing.
            foreach (var set in input.Modifiers.ShushuShield ? Choices(false).Take(1) : Choices(false))
                incoming = Math.Min(incoming, Math.Min(Knockout(set, false, false), Knockout(set, false, true)));
        (double Gain, double EnemyKo, double SelfKo)? best = null;
        foreach (var set in Choices(true))
        foreach (var dodge in new[] { false, true })
        {
            var enemy = Knockout(set, true, dodge);
            var self = set.PreventCounter ? 0 : incoming * (1 - enemy);
            if (enemy - self > (best?.Gain ?? bareGain) + 0.000001) best = (enemy - self, enemy, self);
        }
        return best;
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
