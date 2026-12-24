namespace BetterAstralParty;

// The one choice of cards behind Card Advice and the encounter's table (user-decided 2026-12-23; combat.md, Card Advice).
// Pure: public numbers, the local player's own cards, even dice and even card rolls; nothing that is already rolled.

// What the fight comes to: the enemy's KO and the HP it loses on average (0 while defending), and the own KO, which for an
// attacker is the counterattack's and needs the enemy to survive.
internal readonly record struct PlanOutcome(double EnemyKo, double SelfKo, double Damage)
{
    internal double Gain => EnemyKo - SelfKo;
}

// Which figure a plan is about. NoCards: nothing in the hand is worth playing, the figure is the bare one.
internal enum PlanKind { None, Ko, SelfKo, Damage, NoCards }

// What the player wants of Card Advice, chosen apart for attacking and defending (user-decided 2026-12-23): the best chance
// whatever it costs, the best set without the cards that matter least, or both at once.
internal enum CardAim { Best, Save, Both }

// Cards: a bit for each card of the hand that belongs to the plan. Core and Middle: for Both, the part of them that is the
// saving set, and what that part comes to; the whole plan otherwise.
internal readonly record struct CardPlan(PlanKind Kind, int Cards, PlanOutcome Now, PlanOutcome Then)
{
    internal int Core { get; init; } = Cards;
    internal PlanOutcome Middle { get; init; } = Then;
}

// One hit as the side that plays cards sees it. Stat: how likely each value from Low up is for its own ATK or DEF, the cards
// already played counted in. Incoming: an attacker's own KO chance in the counterattack.
internal sealed record PlanFight(bool Attack, int Hp, int Low, double[] Stat, int OtherMin, int OtherMax)
{
    internal HitModifiers Modifiers { get; init; }
    internal FinalBoost Boost { get; init; }
    internal double Incoming { get; init; }
}

internal static class CardPlanner
{
    // Spared: how much worse a saving set may be than the best one (user-told 2026-12-23). Little: a KO chance that cards raise by
    // no more than this gives way to a plan for damage. WorthDamage: cards that add less are not worth such a plan.
    private const double Spared = 0.15, Little = 0.05, Tiny = 1e-9, WorthDamage = 1;

    // A saved choice; anything else (a hand edit) is the default.
    internal static CardAim Aim(string? value) => value switch { "Best" => CardAim.Best, "Both" => CardAim.Both, _ => CardAim.Save };

    // Cards played together: how likely each summed bonus is (index = bonus; every card rolls its range evenly, replays
    // 2026-12-20), and what they do besides. A DEF debuff stops at 0 here, the lower of the two rules it may follow.
    private sealed record CardSet(double[] Rolls, int Lowered, int Dodge, FinalBoost Boost, bool PreventCounter, int Cost, int Count)
    {
        internal CardSet Add(CardBonus card) => new(Roll(Rolls, card), Lowered + card.TargetDefense, Dodge + card.Dodge, Boost.Plus(card.FinalPercent),
            PreventCounter || card.PreventCounter, Cost + card.Cost, Count + 1);
    }

    private readonly record struct Option(int Cards, CardSet Set, PlanOutcome Outcome);

    private static double[] Roll(double[] rolls, CardBonus card)
    {
        var next = new double[rolls.Length + card.Max];
        for (var sum = 0; sum < rolls.Length; sum++)
            for (var bonus = card.Min; bonus <= card.Max; bonus++) next[sum + bonus] += rolls[sum] / (card.Max - card.Min + 1);
        return next;
    }

    // The own stat's values. The game shows min..max with the played cards in it; two played cards do not roll their sum
    // evenly, so their ranges are taken out and rolled again. A range they do not explain is taken as even.
    internal static (int Low, double[] Rolls) Stat(int min, int max, IEnumerable<CardBonus> played)
    {
        var rolls = new[] { 1d };
        int least = 0, most = 0;
        foreach (var card in played) { rolls = Roll(rolls, card); least += card.Min; most += card.Max; }
        return max - min == most - least ? (min - least, rolls) : (min, Enumerable.Repeat(1d / (max - min + 1), max - min + 1).ToArray());
    }

    // Every affordable choice of this side's cards, none first.
    private static List<Option> Options(PlanFight fight, CardBonus?[] hand, int cost, bool noCounter)
    {
        // The defender's KO chance and lost HP for one value of the own stat. Dodge availability is not public yet, so both
        // scenarios count and the caller takes the one that favors the local side, as everywhere (CombatAdvisor.Probability).
        var known = new Dictionary<(int Stat, int Lowered, int Evade, FinalBoost Boost, bool Dodge), ChoiceStats>();
        ChoiceStats Hit(int stat, CardSet set, bool dodge)
        {
            var key = (stat, set.Lowered, set.Dodge, set.Boost, dodge);
            if (known.TryGetValue(key, out var hit)) return hit;
            double damage = 0, ko = 0;
            var modifiers = fight.Modifiers with { DodgeBonus = Math.Min(6, fight.Modifiers.DodgeBonus + set.Dodge) };
            for (var other = fight.OtherMin; other <= fight.OtherMax; other++)
            {
                var one = fight.Attack ? CardAdvisor.BeforeRoll(fight.Hp, Math.Max(0, stat), CardAdvisor.LoweredDefense(other, set.Lowered, true), dodge, modifiers, set.Boost)
                    : CardAdvisor.BeforeRoll(fight.Hp, other, stat, dodge, modifiers, set.Boost);
                damage += one.ExpectedDamage; ko += one.KnockoutChance;
            }
            var count = fight.OtherMax - fight.OtherMin + 1;
            return known[key] = new(damage / count, ko / count, 0);
        }
        PlanOutcome Outcome(CardSet set)
        {
            Span<double> ko = stackalloc double[2], damage = stackalloc double[2];
            for (var own = 0; own < fight.Stat.Length; own++)
            for (var bonus = 0; bonus < set.Rolls.Length; bonus++)
            {
                var chance = fight.Stat[own] * set.Rolls[bonus];
                if (chance == 0) continue;
                for (var dodge = 0; dodge < 2; dodge++)
                {
                    var hit = Hit(fight.Low + own + bonus, set, dodge == 1);
                    ko[dodge] += chance * hit.KnockoutChance; damage[dodge] += chance * hit.ExpectedDamage;
                }
            }
            if (!fight.Attack) return new(0, fight.Modifiers.ShushuShield ? ko[1] : Math.Min(ko[0], ko[1]), 0);
            var enemy = Math.Max(ko[0], ko[1]);
            return new(enemy, set.PreventCounter ? 0 : fight.Incoming * (1 - enemy), Math.Max(damage[0], damage[1]));
        }

        // Equal cards make equal sets: each combination is worked out once, whichever of them are in it.
        var kinds = hand.Where(card => card != null).Distinct().ToList();
        var sets = new Dictionary<long, (CardSet Set, PlanOutcome Outcome)>();
        var options = new List<Option>();
        void Visit(int from, int left, int cards, long key, Func<CardSet> make)
        {
            if (!sets.TryGetValue(key, out var found)) { var set = make(); sets[key] = found = (set, Outcome(set)); }
            options.Add(new(cards, found.Set, found.Outcome));
            for (var i = from; i < hand.Length; i++)
                if (hand[i] is { } card && card.Attack == fight.Attack && card.Cost <= left)
                    Visit(i + 1, left - card.Cost, cards | 1 << i, key + (1L << 4 * kinds.IndexOf(card)), () => found.Set.Add(card));
        }
        Visit(0, cost, 0, 0, () => new(new[] { 1d }, 0, 0, fight.Boost, noCounter, 0, 0));
        return options;
    }

    // The own KO chance in the counterattack of an enemy that survives, with the defense cards that lower it most, or with those
    // the player would be advised to play while saving cards, paid from a full limit of their own.
    internal static double Incoming(int hp, int attack, int defense, HitModifiers modifiers, CardBonus[] hand, int limit, CardAim aim = CardAim.Best)
    {
        var fight = new PlanFight(false, hp, defense, new[] { 1d }, attack, attack) { Modifiers = modifiers };
        var cards = Useful(fight, hand.Take(11).Select(card => (CardBonus?)card).ToArray());
        return aim == CardAim.Save ? Choose(fight, cards, limit, aim: aim)!.Value.Then.SelfKo : Options(fight, cards, limit, false).Min(option => option.Outcome.SelfKo);
    }

    // The Shushu shield's advice is always Evade, where DEF cards do nothing.
    private static CardBonus?[] Useful(PlanFight fight, CardBonus?[] hand) =>
        fight.Attack || !fight.Modifiers.ShushuShield ? hand : hand.Select(card => card is { Dodge: > 0 } ? card : null).ToArray();

    // The plan for a hand of at most 11 cards; null entries are cards the model does not know or that cannot be played now.
    // before: the plan shown until now, its cards in this hand's order, which are kept among equal ones. must: the plan
    // has to hold this card (the preview of a card outside the plan). noCounter: a played card already keeps the counterattack
    // away. damage: whether a plan for damage may stand in where cards hardly raise the KO chance. Null when no set can hold the
    // card or the dice are not known.
    internal static CardPlan? Choose(PlanFight fight, CardBonus?[] hand, int cost, bool noCounter = false, CardPlan? before = null, int must = -1, bool damage = true, CardAim aim = CardAim.Best)
    {
        if (!fight.Modifiers.PreRollDiceKnown) return null;
        hand = Useful(fight, hand);
        var options = Options(fight, hand, cost, noCounter);
        var bare = options[0].Outcome;
        // Without a risk there is nothing to defend against, and under the shield nothing to play but evade cards.
        if (!fight.Attack && (bare.SelfKo <= Tiny && must < 0 || fight.Modifiers.ShushuShield && hand.All(card => card == null))) return new(PlanKind.None, 0, bare, bare);
        if (must >= 0) options.RemoveAll(option => (option.Cards >> must & 1) == 0);
        if (options.Count == 0) return null;

        // By the figures as they are shown: what a card adds without changing them is not worth it.
        var best = Pick(options, outcome => CombatAdvisor.ShownPercent(outcome.EnemyKo) - CombatAdvisor.ShownPercent(outcome.SelfKo), outcome => outcome.Gain, before?.Cards ?? 0);
        var top = best.Outcome;
        // No KO to go for: cards leave its chance about where it is, below one in two, but they do hurt. Not while saving cards.
        if (damage && aim != CardAim.Save && fight.Attack && bare.EnemyKo < 0.5 && (best.Cards == 0 || top.Gain - bare.Gain <= Little && top.EnemyKo < 1 - Tiny && (bare.SelfKo <= Tiny || top.SelfKo > Tiny)))
        {
            var hurt = Pick(options, outcome => Math.Round(outcome.Damage, MidpointRounding.AwayFromZero), outcome => outcome.Damage, before?.Cards ?? 0);
            if (must >= 0 || hurt.Outcome.Damage - bare.Damage >= WorthDamage) return new(PlanKind.Damage, hurt.Cards, bare, hurt.Outcome);
        }
        // The saving set: the cheapest part of the best one that is not much worse. A certain KO or a certain survival is never given up
        // for it. Only a part of it, so that it is the same set alone and beside the best one.
        var core = aim == CardAim.Best ? best : Pick(options.Where(option => (option.Cards & ~best.Cards) == 0 && option.Outcome.Gain >= top.Gain - Spared - Tiny
            && (top.EnemyKo < 1 - Tiny || option.Outcome.EnemyKo >= 1 - Tiny) && (top.SelfKo > Tiny || option.Outcome.SelfKo <= Tiny)), _ => 0, outcome => outcome.Gain, before?.Core ?? 0);
        if (aim == CardAim.Save) best = core;
        var then = best.Outcome;
        if (best.Cards == 0) return new((fight.Attack ? bare.EnemyKo : bare.SelfKo) > Tiny ? PlanKind.NoCards : PlanKind.None, 0, bare, bare);
        static bool Better(PlanKind kind, PlanOutcome from, PlanOutcome to) => kind == PlanKind.Ko ? CombatAdvisor.ShownPercent(to.EnemyKo) > CombatAdvisor.ShownPercent(from.EnemyKo)
            : CombatAdvisor.ShownPercent(to.SelfKo) < CombatAdvisor.ShownPercent(from.SelfKo);
        // The figure on show stays while the cards still move it; otherwise the one they move most.
        var kind = before is { Kind: PlanKind.Ko or PlanKind.SelfKo } shown && Better(shown.Kind, bare, then) ? shown.Kind
            : !fight.Attack || bare.SelfKo - then.SelfKo > then.EnemyKo - bare.EnemyKo ? PlanKind.SelfKo : PlanKind.Ko;
        // Further cards whose good that figure would not show stand with the others.
        if (!Better(kind, core.Outcome, then)) core = best;
        return new(kind, best.Cards, bare, then) { Core = core.Cards, Middle = core.Outcome };
    }

    // The best set by `shown`, then the cheapest, the one with fewer cards, the better one, the one that keeps more of the cards
    // shown until now and the one whose cards lie closest together. One order over all sets, so that playing a card of the winner
    // leaves the rest of it the winner.
    private static Option Pick(IEnumerable<Option> options, Func<PlanOutcome, double> shown, Func<PlanOutcome, double> exact, int keep)
    {
        static int Spread(int cards) => cards == 0 ? 0 : System.Numerics.BitOperations.Log2((uint)cards) - System.Numerics.BitOperations.TrailingZeroCount(cards);
        return options.OrderByDescending(option => shown(option.Outcome)).ThenBy(option => option.Set.Cost).ThenBy(option => option.Set.Count).ThenByDescending(option => Math.Round(exact(option.Outcome), 9))
            .ThenByDescending(option => System.Numerics.BitOperations.PopCount((uint)(option.Cards & keep))).ThenBy(option => Spread(option.Cards)).ThenBy(option => option.Cards).First();
    }
}
