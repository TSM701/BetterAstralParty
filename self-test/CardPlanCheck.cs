using BetterAstralParty;

// Card Advice's choice (CardPlanner) against an independent enumeration of every order of dice and card rolls, and the drawn
// parts' geometry (CardPlanLayout).
internal static class CardPlanCheck
{
    private static int _checks;
    private static void Check(bool value, string reason) { _checks++; if (!value) throw new Exception("Card plan: " + reason); }
    private static void Near(double a, double b, string reason) => Check(Math.Abs(a - b) < 1e-9, $"{reason}: {a} != {b}");

    private static readonly CardBonus Middle = new(true, 1, 3, 1), Big = new(true, 2, 6, 2), Huge = new(true, 3, 10, 3), Shadow = new(true, 3, 3, 2) { PreventCounter = true };
    private static readonly CardBonus Guard = new(false, 1, 3, 1), Wall = new(false, 2, 6, 2), Fort = new(false, 3, 10, 3);

    private static PlanFight Attack(int atk, int hp, int def, double incoming = 0) => new(true, hp, atk, new[] { 1d }, def, def) { Incoming = incoming };
    private static PlanFight Defend(int atk, int def, int hp, HitModifiers modifiers = default) => new(false, hp, def, new[] { 1d }, atk, atk) { Modifiers = modifiers };
    private static CardBonus?[] Hand(params CardBonus?[] cards) => cards;
    private static CardPlan Plan(PlanFight fight, CardBonus?[] hand, int cost, bool noCounter = false, CardPlan? before = null, int must = -1, bool damage = true, CardAim aim = CardAim.Best) =>
        CardPlanner.Choose(fight, hand, cost, noCounter, before, must, damage, aim)!.Value;

    internal static void Run()
    {
        // The approved draft: ATK 5 against HP 10, DEF 2 at a limit of 4 (no KO, 71 % with 1~3 and 3~10), then card by card.
        var hand = Hand(Middle, Big, Huge, Shadow);
        var fight = Attack(5, 10, 2);
        var plan = Plan(fight, hand, 4);
        Check(plan is { Kind: PlanKind.Ko, Cards: 0b0101 }, "the approved draft's cards: " + plan);
        Near(plan.Now.EnemyKo, 0, "no KO without cards"); Check(Math.Abs(plan.Then.EnemyKo - .7106) < .0001, "71 % with both: " + plan.Then);
        var (low, rolls) = CardPlanner.Stat(8, 15, new[] { Huge });
        Check(low == 5 && rolls.Length == 11, "a played card is taken out of the shown range");
        var second = Plan(new(true, 10, low, rolls, 2, 2), Hand(Middle, Big, Shadow), 1, before: new(PlanKind.Ko, 1, default, default));
        Check(second is { Kind: PlanKind.Ko, Cards: 1 }, "the rest of the plan stays"); Near(second.Now.EnemyKo, .5, "50 % after the first card"); Near(second.Then.EnemyKo, plan.Then.EnemyKo, "the same end either way");
        (low, rolls) = CardPlanner.Stat(9, 18, new[] { Huge, Middle });
        var end = Plan(new(true, 10, low, rolls, 2, 2), Hand(Big, Shadow), 0, before: new(PlanKind.Ko, 0, default, default));
        Check(end is { Kind: PlanKind.NoCards, Cards: 0 }, "nothing left to play"); Near(end.Now.EnemyKo, plan.Then.EnemyKo, "71 % at the end");
        // Two played cards do not roll their sum evenly, and a range they do not explain counts as even.
        Check(rolls[4] == 1d / 24 && Math.Abs(rolls[8] - 3d / 24) < 1e-12, "two cards' sum");
        Check(CardPlanner.Stat(3, 6, new[] { Huge }) is { Low: 3, Rolls.Length: 4 }, "an unexplained range is even");

        // The preview holds the card and keeps to the cost that is left: Shadow Attack, then 2~6.
        plan = Plan(fight, hand, 4, must: 3);
        Check(plan is { Kind: PlanKind.Ko, Cards: 0b1010 } && Math.Abs(plan.Then.EnemyKo - .567) < .001, "another card's plan: " + plan);
        Check(CardPlanner.Choose(fight, Hand(Middle, null), 4, must: 1) == null && CardPlanner.Choose(fight, Hand(Middle, Huge), 2, must: 1) == null, "an unknown or unaffordable card has no plan");

        // Defending: the draft's 17 % to 0 %, nothing without a risk, nothing under the Shushu shield.
        Check(Plan(Defend(5, 3, 5), Hand(Fort, Guard, Wall), 3) is { Kind: PlanKind.SelfKo, Cards: 0b001 }, "one card before two of the same cost");
        plan = Plan(Defend(5, 3, 5), Hand(Guard, Wall), 3);
        Check(plan is { Kind: PlanKind.SelfKo, Cards: 0b11 } && plan.Then.SelfKo == 0, "certain survival is not given up for a card that nearly gives it: " + plan);
        Check(Plan(Defend(2, 5, 20), Hand(Guard), 3).Kind == PlanKind.None, "no risk, no advice");
        Check(Plan(Defend(9, 3, 5, new() { ShushuShield = true }), Hand(Guard, Wall), 3).Kind == PlanKind.None, "the Shushu shield dodges");
        // Evade cards (10014, 2026-12-23): +2 on the own evade die, worth it where the evade comes out of it; the shield leaves them alone.
        var evade = CardAdvisor.FromConfig(10014, 9, 2, new[] { 0, 0, 2, 1 }, 1, 0, 3);
        Check(evade == new CardBonus(false, 0, 0, 3) { Dodge = 2 } && CardAdvisor.FromConfig(10014, 9, 2, new[] { 0, 0, 7, 1 }, 1, 0, 3) == null && CardAdvisor.FromConfig(10014, 9, 2, new[] { 1, 0, 2, 1 }, 1, 0, 3) == null, "the evade card and its bounds");
        plan = Plan(Defend(30, 0, 5), Hand(Guard, evade), 3);
        Check(plan is { Kind: PlanKind.SelfKo, Cards: 0b10 }, "an evade card where no DEF helps: " + plan);
        // By hand: attack die 1..6 against min(6, die + 2): 6, 6, 6, 5, 4, 4 faces less those not above it.
        Near(plan.Then.SelfKo, Enumerable.Range(1, 6).SelectMany(attack => Enumerable.Range(1, 6).Select(die => Math.Min(6, die + 2) is var own && (own > attack || own == 6) ? 0d : 1d)).Average(), "the evade card's chance");
        plan = Plan(Defend(9, 3, 5, new() { ShushuShield = true }), Hand(Guard, evade, Fort), 6);
        Check(plan is { Kind: PlanKind.SelfKo, Cards: 0b010 }, "under the shield the evade card alone: " + plan);
        Check(CardPlanner.Incoming(5, 30, 0, default, new CardBonus[] { evade!.Value }, 3) < CardPlanner.Incoming(5, 30, 0, default, Array.Empty<CardBonus>(), 3), "a counterattack meets the evade card too");
        // A second Powerful Attack adds only its own ATK.
        var powerful = new CardBonus(true, 1, 1, 2) { FinalPercent = 50 };
        Near(Plan(Attack(10, 200, 0), Hand(powerful, powerful), 4).Then.Damage, Plan(Attack(10, 200, 0), Hand(powerful, new CardBonus(true, 1, 1, 2)), 4).Then.Damage, "one boost at most");
        // A counterattack: the pair the server announced it for comes back swapped while the flag still stands.
        foreach (var chosen in new[] { false, true }) // Whether the flag is still up on the first look after the defender's choice.
        {
            var track = new CounterattackTrack();
            Check(!track.Step((1, 2), false, false) && !track.Step((1, 2), true, false) && !track.Step((1, 2), true, true), "the attack itself");
            Check(track.Step((2, 1), true, chosen ? false : null) && track.Step((2, 1), true, false) && track.Step((2, 1), false, false) && track.Step((2, 1), false, true), "the counterattack until it is over");
            Check(!track.Step((2, 1), false, false) && !track.Step((1, 2), false, false), "the next battle, even of the same two");
        }
        // The same two meet again the other way round, and this time the counterattack is announced for the other side (reviewer, 2026-12-23).
        var again = new CounterattackTrack();
        foreach (var ended in new[] { false, true }) again.Step((1, 2), true, ended);
        again.Step((2, 1), true, false); again.Step((2, 1), false, true);
        Check(!again.Step((2, 1), false, false) && !again.Step((2, 1), true, false) && !again.Step((2, 1), true, true) && again.Step((1, 2), true, false) && again.Step((1, 2), false, true)
            && !again.Step((2, 1), false, false), "the next attack the other way round is no counterattack, and its own counterattack is");
        var plain = new CounterattackTrack();
        Check(!plain.Step((1, 2), false, false) && !plain.Step((1, 2), false, true) && !plain.Step((2, 1), false, false), "a battle back without an announced counterattack");
        Check(Plan(Defend(30, 0, 5, new() { Airbag = true }), Hand(Guard, Wall), 3).Kind == PlanKind.None, "the Airbag takes a hit larger than the HP");
        Check(Plan(Defend(30, 0, 5), Hand(Guard, Wall), 3) is { Kind: PlanKind.NoCards, Cards: 0 }, "cards that do not help are not advised");

        // Damage where cards do not bring a KO, but never once a KO plan was followed, and not for what hardly hurts more.
        plan = Plan(Attack(5, 40, 2), hand, 4);
        Check(plan is { Kind: PlanKind.Damage, Cards: 0b0101 } && plan.Then.Damage > plan.Now.Damage + 8, "the most damage: " + plan);
        Check(Plan(Attack(5, 40, 2), hand, 4, damage: false).Cards == 0, "no damage plan where it is not wanted");
        Check(Plan(Attack(5, 40, 2), Hand(new CardBonus(true, 0, 0, 1), Huge), 3, must: 0) is { Kind: PlanKind.Damage, Cards: 1 }, "a weak card's preview stays with damage");
        Check(Plan(new(true, 40, 5, new[] { 1d }, 2, 2) { Modifiers = new(Immune: true) }, hand, 4).Kind == PlanKind.None, "an immune target gets no plan");
        Check(Plan(Attack(30, 10, 2), hand, 4) is { Kind: PlanKind.NoCards, Now.EnemyKo: 1 }, "a certain KO needs no cards");

        // The own KO in the counterattack: a card that keeps it away, one already played, and a KO that makes it moot.
        plan = Plan(Attack(1, 100, 0, incoming: .4), Hand(Middle, Shadow), 3);
        Check(plan is { Kind: PlanKind.SelfKo, Cards: 0b10 } && plan.Now.SelfKo == .4 && plan.Then.SelfKo == 0, "no counterattack: " + plan);
        plan = Plan(Attack(1, 100, 0, incoming: .04), Hand(Huge, Shadow), 3);
        Check(plan is { Kind: PlanKind.SelfKo, Cards: 0b10, Then.SelfKo: 0 }, "certain survival is not given up for damage: " + plan);
        Check(Plan(Attack(1, 100, 0, incoming: .4), Hand(Middle, Shadow), 3, noCounter: true) is { Now.SelfKo: 0, Kind: not PlanKind.SelfKo }, "a played card already keeps it away");

        // Of equal cards the ones closest together, and a shown plan does not jump to its twin.
        Check(Plan(fight, Hand(Middle, null, Big, null, Middle, Huge), 4).Cards == 0b110000, "neighbours");
        Check(Plan(fight, Hand(Middle, Big, Middle, Huge), 4, before: new(PlanKind.Ko, 0b1001, default, default)).Cards == 0b1001, "the shown twin stays");

        Kinds();
        Brute();
        Shapes();
        Console.WriteLine($"PASS: card plans, {_checks} assertions.");
    }

    // 카드 아끼기 and 둘 다 표시, and the settings window's two examples.
    private static void Kinds()
    {
        static int Percent(double chance) => (int)CombatAdvisor.ShownPercent(chance);
        var hand = Hand(Huge, Big, Middle);
        var fight = Attack(5, 10, 2);
        var both = Plan(fight, hand, 6, aim: CardAim.Both);
        Check(both is { Kind: PlanKind.Ko, Cards: 0b111, Core: 0b011 } && (Percent(both.Now.EnemyKo), Percent(both.Middle.EnemyKo), Percent(both.Then.EnemyKo)) == CardPlanLayout.ExampleAttack, "the attack example: " + both);
        Check(Plan(fight, hand, 6) is { Cards: 0b111, Core: 0b111 } && Plan(fight, hand, 6, aim: CardAim.Save) is { Cards: 0b011, Core: 0b011 }, "the best set and the saving set by themselves");
        var guards = Hand(Fort, Wall, Guard);
        both = Plan(Defend(13, 2, 5), guards, 6, aim: CardAim.Both);
        Check(both is { Kind: PlanKind.SelfKo, Cards: 0b111, Core: 0b011 } && (Percent(both.Now.SelfKo), Percent(both.Middle.SelfKo), Percent(both.Then.SelfKo)) == CardPlanLayout.ExampleDefend, "the defence example: " + both);
        // Nothing worth a card once saving: the bare chance; with both, every card is a further one.
        var close = Attack(14, 10, 2);
        Check(Plan(close, Hand(Middle), 3, aim: CardAim.Save) is { Kind: PlanKind.NoCards, Cards: 0 } && Plan(close, Hand(Middle), 3, aim: CardAim.Both) is { Kind: PlanKind.Ko, Cards: 1, Core: 0 } open && open.Middle == open.Now, "no card needed");
        Check(Plan(Attack(5, 40, 2), hand, 6, aim: CardAim.Save).Cards == 0 && Plan(Attack(5, 40, 2), hand, 6, aim: CardAim.Both) is { Kind: PlanKind.Damage } hurt && hurt.Core == hurt.Cards, "no cards for damage while saving, one group of them otherwise");
        // A card held over the drop zone belongs to the plan it would lead to.
        Check((Plan(fight, hand, 6, must: 2, aim: CardAim.Save).Cards & 0b100) != 0, "a saving plan's preview holds the card");
        // Shadow Attack beside a card that already makes the KO: its good, no counterattack, is not in the shown figure.
        Check(Plan(Attack(9, 10, 2, incoming: .9), Hand(Shadow, Big), 4, aim: CardAim.Both) is var plan && (plan.Core == plan.Cards || Percent(plan.Then.EnemyKo) > Percent(plan.Middle.EnemyKo) || Percent(plan.Then.SelfKo) < Percent(plan.Middle.SelfKo)), "further cards improve the shown figure");
        // Of two like cards the one shown until now stays, also where the plan before held the saving set alone.
        var twins = Hand(Middle, null, null, Middle, Big);
        Check((Plan(new(true, 10, 6, new[] { .5, .5 }, 2, 2), twins, 3, before: new(PlanKind.Ko, 0b00001, default, default)).Cards & 0b01001) is 0b00001 or 0b01001, "the like card on show stays");
        Check(CardPlanner.Aim("Save") == CardAim.Save && CardPlanner.Aim("Both") == CardAim.Both && CardPlanner.Aim("Best") == CardAim.Best && CardPlanner.Aim("x") == CardAim.Save && CardPlanner.Aim(null) == CardAim.Save, "a saved choice, the default for any other");
        foreach (var chance in Enumerable.Range(0, 10001).Select(i => i / 10000d))
            Check((CombatAdvisor.ShownPercent(chance) == CombatAdvisor.ShownPercent(chance + .0001)) == (CombatAdvisor.WholePercent(chance) == CombatAdvisor.WholePercent(chance + .0001))
                && CombatAdvisor.ShownPercent(chance) <= CombatAdvisor.ShownPercent(chance + .0001), "chances that look the same count as equal, in order");
    }

    // Every subset by itself, its rolls written out, against the rules in their words.
    private static void Brute()
    {
        static IEnumerable<int> Sums(CardBonus[] set) => set.Aggregate(new[] { 0 }.AsEnumerable(), (sums, card) =>
            (from sum in sums from bonus in Enumerable.Range(card.Min, card.Max - card.Min + 1) select sum + bonus).ToArray());
        static double Ko(int hp, int atk, int def, bool dodge) => Enumerable.Range(1, 6).Average(a =>
        {
            var defend = Enumerable.Range(1, 6).Count(d => Math.Max(1, atk + a - def - d) >= hp) / 6d;
            var evade = Enumerable.Range(1, 6).Count(d => !(d > a || d == 6 && a == 6) && atk + a >= hp) / 6d;
            return dodge ? Math.Min(defend, evade) : defend;
        });
        static double Seen(double chance) => double.Parse(CombatAdvisor.WholePercent(chance) switch { "<1%" => "0.5", ">99%" => "99.5", var text => text[..^1] }, System.Globalization.CultureInfo.InvariantCulture);
        // The plan played card by card in every order: what is left of it stays the plan, and the saving set stays too as long as its
        // own cards are played first.
        static void Follow(PlanFight fight, CardBonus?[] hand, int cost, bool noCounter, CardAim aim, CardPlan plan)
        {
            for (var i = 0; i < hand.Length; i++)
            {
                if ((plan.Cards >> i & 1) == 0) continue;
                var card = hand[i]!.Value;
                var (low, rolls) = (fight.Low + card.Min, new double[fight.Stat.Length + card.Max - card.Min]);
                for (var own = 0; own < fight.Stat.Length; own++) for (var bonus = 0; bonus <= card.Max - card.Min; bonus++) rolls[own + bonus] += fight.Stat[own] / (card.Max - card.Min + 1);
                int Without(int cards) => cards & (1 << i) - 1 | cards >> i + 1 << i;
                var left = hand.Where((_, at) => at != i).ToArray();
                var now = plan with { Cards = Without(plan.Cards), Core = Without(plan.Core) };
                var next = Plan(fight with { Low = low, Stat = rolls }, left, cost - card.Cost, noCounter || card.PreventCounter, now, damage: false, aim: aim);
                // Cards whose good the figure did not show may turn into further ones once the capsule tells of another figure.
                var turned = aim == CardAim.Both && plan.Core == plan.Cards && next.Kind != plan.Kind;
                var further = plan.Core != 0 && (plan.Core >> i & 1) == 0;
                Check(next.Cards == now.Cards && (next.Cards == 0 || next.Core == now.Core || now.Core == 0 || turned || further), $"the rest of a followed plan stays ({aim}, {fight}, {string.Join(",", left)}): {now} -> {next}");
                if (next.Cards != 0) Follow(fight with { Low = low, Stat = rolls }, left, cost - card.Cost, noCounter || card.PreventCounter, aim, next);
            }
        }
        var hands = new[] { new[] { Middle, Big, Huge, Shadow, Middle }, new[] { Shadow, Shadow, Big, Middle }, new[] { Guard, Wall, Fort, Guard, Wall }, new[] { Huge, Fort, Middle, Guard } };
        int differs = 0, spared = 0, split = 0;
        foreach (var hand in hands)
        foreach (var attack in new[] { true, false })
        foreach (var cost in new[] { 0, 2, 3, 5 })
        foreach (var (own, other, hp) in new[] { (5, 2, 10), (2, 1, 6), (8, 3, 14), (3, 9, 5), (1, 6, 4), (6, 0, 7) })
        foreach (var incoming in attack ? new[] { 0, .3, .9 } : new[] { 0d })
        {
            var sets = (from mask in Enumerable.Range(0, 1 << hand.Length)
                let set = hand.Where((_, i) => (mask >> i & 1) != 0).ToArray()
                where set.All(card => card.Attack == attack) && set.Sum(card => card.Cost) <= cost
                let ko = Sums(set).Average(sum => attack ? Ko(hp, own + sum, other, false) : Ko(hp, other, own + sum, true))
                let self = !attack ? ko : set.Any(card => card.PreventCounter) ? 0 : incoming * (1 - ko)
                select (Mask: mask, Cost: set.Sum(card => card.Cost), Count: set.Length, Enemy: attack ? ko : 0, Self: self)).ToArray();
            // Best: the best figures as shown, then the cheapest. Save: the cheapest part of it at most 15 points worse, a certain KO or survival kept.
            var top = sets.OrderByDescending(set => Seen(set.Enemy) - Seen(set.Self)).ThenBy(set => set.Cost).ThenBy(set => set.Count).ThenByDescending(set => Math.Round(set.Enemy - set.Self, 9)).First();
            var part = sets.Where(set => (set.Mask & ~top.Mask) == 0 && set.Enemy - set.Self >= top.Enemy - top.Self - .15 - 1e-9 && (top.Enemy < 1 - 1e-9 || set.Enemy >= 1 - 1e-9) && (top.Self > 1e-9 || set.Self <= 1e-9))
                .OrderBy(set => set.Cost).ThenBy(set => set.Count).ThenByDescending(set => Math.Round(set.Enemy - set.Self, 9)).First();
            var fight = attack ? Attack(own, hp, other, incoming) : Defend(other, own, hp);
            var cards = hand.Select(card => (CardBonus?)card).ToArray();
            foreach (var aim in new[] { CardAim.Best, CardAim.Save, CardAim.Both })
            {
                var plan = Plan(fight, cards, cost, damage: false, aim: aim);
                if (!attack && sets[0].Self <= 1e-9) { Check(plan.Kind == PlanKind.None, "nothing to defend against"); continue; }
                var good = aim == CardAim.Save ? part : top;
                Near(plan.Then.EnemyKo, good.Enemy, $"enemy KO of the chosen set ({aim}, {string.Join(",", hand)} cost {cost} {own}/{other}/{hp})"); Near(plan.Then.SelfKo, good.Self, "own KO of the chosen set");
                Near(plan.Now.EnemyKo, sets[0].Enemy, "enemy KO now"); Near(plan.Now.SelfKo, sets[0].Self, "own KO now");
                var chosen = sets.Single(set => set.Mask == plan.Cards);
                Check(chosen.Cost == good.Cost && chosen.Count == good.Count, "the cheapest of the good sets");
                Check((plan.Core & ~plan.Cards) == 0 && (aim == CardAim.Both || plan.Core == plan.Cards), "the saving set is a part of the best one");
                if (plan.Core != plan.Cards)
                {
                    split++;
                    var core = sets.Single(set => set.Mask == plan.Core);
                    Check(core.Cost == part.Cost && core.Count == part.Count, "the same saving set beside the best one"); Near(plan.Middle.EnemyKo, part.Enemy, "enemy KO of the saving set"); Near(plan.Middle.SelfKo, part.Self, "own KO of the saving set");
                    Check(plan.Kind == PlanKind.Ko ? Seen(plan.Then.EnemyKo) > Seen(plan.Middle.EnemyKo) : Seen(plan.Then.SelfKo) < Seen(plan.Middle.SelfKo), "the further cards show in the figure");
                }
                Follow(fight, cards, cost, false, aim, plan);
            }
            if (top.Mask != sets.OrderByDescending(set => set.Enemy - set.Self).First().Mask) differs++;
            if (part.Cost < top.Cost) spared++;
        }
        Check(differs > 5 && spared > 20 && split > 20, $"ties, saving sets and split plans were exercised: {differs}, {spared}, {split}");
    }

    private static void Shapes()
    {
        Check(CardPlanLayout.CapsuleX(700 + 900, 2, 1920, 232, true) == 800 && CardPlanLayout.CapsuleX(500, 1, 1920, 232, true) == 798 && CardPlanLayout.CapsuleX(1500, 1, 1920, 232, true) == 932
            && CardPlanLayout.CapsuleX(500, 1, 1920, 232, false) == 1042 && CardPlanLayout.CapsuleX(1500, 1, 1920, 232, false) == 1157, "between the HP plate and READY!");
        foreach (var attack in new[] { true, false })
            foreach (var scale in new[] { .75f, 1f, 1.5f })
                for (var width = 190f; width < 520; width += 7)
                {
                    var (fit, room) = (CardPlanLayout.Fit(width, scale, attack), attack ? 366f : 347f);
                    foreach (var card in new[] { 300f, 960f, 1700f })
                    {
                        var x = CardPlanLayout.CapsuleX(card, 1, 1920, width * fit, attack);
                        Check(fit <= scale && (fit == scale || Math.Abs(width * fit - room) < .01f) && x - width * fit / 2 >= (attack ? 682 : 926) - .01f && x + width * fit / 2 <= (attack ? 1048 : 1273) + .01f, $"a capsule {width} wide stays between them");
                    }
                }
        // Beside an enlarged card (306 x 449, its middle at 875): never on it, away from READY!.
        (float X, float Y, int Step) Aside(float card, bool attack, float down = 875, int step = 0, float home = 0) =>
            CardPlanLayout.Aside(home > 0 ? home : attack ? 865 : 1100, 232, 54, 1920, 1080, card, down, 153, 224.5f, attack, step);
        Check(Aside(1300, true) == (865, 786, 0) && Aside(960, true, 480) == (865, 786, 0) && Aside(960, true, 545) == (865, 828, 1), "it stays where the card leaves it free");
        Check(Aside(960, true) == (659, 828, 2) && Aside(960, false) == (1261, 828, 3), "beside the card");
        Check(Aside(420, true, home: 400) == (721, 828, 3) && Aside(1198, false) == (897, 828, 2), "on the other side where there is no room");
        for (var attack = 0; attack < 2; attack++)
            for (var count = 1; count <= 10; count++)
            {
                // The hand's own seats (CardHelper): it changes sides at one card at most, wherever the capsule stands.
                var sides = attack == 0 ? new[] { 798, 865, 932 } : new[] { 1042, 1100, 1157 };
                foreach (var home in sides)
                {
                    int crossed = 0, side = 0, step = 0;
                    for (var i = 0; i < count; i++)
                    {
                        var card = 960 + 918 * MathF.Sin((count <= 6 ? 10 * i - 5 * (count - 1) : 60f * i / (count - 1) - 30) * MathF.PI / 180);
                        var (x, y, next) = Aside(card, attack == 0, step: step, home: home);
                        Check(Math.Abs(x - card) >= 116 + 153 + 20 && x - 116 >= 10 && (x + 116 <= 1570 || next == 0), $"free of card {i} of {count}");
                        if (side != 0 && Math.Sign(x - card) != side) crossed++;
                        (side, step) = (Math.Sign(x - card), next);
                    }
                    Check(crossed <= 1, "it crosses the pointer once at most over a hand");
                }
            }
        void Still(float card, bool attack, float down, bool across)
        {
            int step = Aside(card, attack, down).Step, changes = 0;
            for (var i = 0; i < 40; i++)
            {
                var shake = i % 9 - 4;
                var next = Aside(card + (across ? shake : 0), attack, down + (across ? 0 : shake), step).Step;
                if (i > 9 && next != step) changes++;
                step = next;
            }
            Check(changes == 0, $"a card held near {card}, {down} does not make it go to and fro");
        }
        for (var down = 480f; down < 640; down++) Still(960, true, down, false);
        for (var card = 400f; card < 1500; card++) { Still(card, true, 700, true); Still(card, false, 700, true); }
        Check(CardPlanLayout.Held(.418f, .418f, .695f) == 0 && CardPlanLayout.Held(.695f, .418f, .695f) == 1 && CardPlanLayout.Held(1, 1, 1) == 0, "how far a card is held");
        Span<(float X, float Y)> path = stackalloc (float, float)[15];
        CardPlanLayout.Cord(path, 865, 1080, 800, 985, -15, 0, 0, 0, 0, 1);
        var head = CardPlanLayout.Head(800, 985, -15, 121);
        Check(path[0].Y == 800 && Math.Abs(path[0].X - 865) <= 70 && Math.Abs(path[14].X - head.X) < .01f && Math.Abs(path[14].Y - head.Y) < .01f, "from the capsule to the card's top");
        CardPlanLayout.Cord(path, 865, 1080, 1200, 600, 0, 1, 0, 0, 0, 1);
        Check(Math.Abs(path[14].X - 1200) < .01f && Math.Abs(path[14].Y - 600) < .01f, "to a held card's middle");
        CardPlanLayout.Cord(path, 865, 1080, 1200, 600, 0, 1, 0, 0, 0, CardPlanLayout.Rest(1));
        CardPlanLayout.Swing(path, 1);
        foreach (var point in path) Check(Math.Abs(point.Y - 800) < .01f && !float.IsNaN(point.X), "home in the capsule");
        // Dashes of one length along a cord, the first at the capsule; they grow only where there are not enough of them.
        Span<(float X, float Y, float EndX, float EndY)> dashes = stackalloc (float, float, float, float)[14];
        foreach (var (toX, toY, held) in new[] { (865f, 985f, 0f), (700f, 985f, 0f), (1200f, 985f, 0f), (1400f, 300f, 1f), (866f, 800f, 1f) })
        {
            CardPlanLayout.Cord(path, 865, 1080, toX, toY, 0, held, 0, 0, 0, 1);
            var length = 0f; for (var i = 1; i < path.Length; i++) length += MathF.Sqrt(MathF.Pow(path[i].X - path[i - 1].X, 2) + MathF.Pow(path[i].Y - path[i - 1].Y, 2));
            var count = CardPlanLayout.Dashes(path, dashes);
            Check(count == Math.Clamp((int)MathF.Ceiling((length - 6) / 30), 0, 14) && (count == 0 || Math.Abs(dashes[0].X - path[0].X) < .01f), $"{count} dashes over {length}");
            for (var i = 0; i < count; i++)
            {
                var dash = MathF.Sqrt(MathF.Pow(dashes[i].EndX - dashes[i].X, 2) + MathF.Pow(dashes[i].EndY - dashes[i].Y, 2));
                Check(!float.IsNaN(dash) && dash <= Math.Max(17, length / 14 * 17 / 30) + .01f && (i == count - 1 || dash > 12 || toX == 866), "a dash's length");
            }
        }
        Check(CardPlanLayout.Bump(0) == 0 && CardPlanLayout.Bump(CardPlanLayout.Home * 1.35f) > .99f && CardPlanLayout.Bump(1) == 0 && CardPlanLayout.Back(1) == 1 && CardPlanLayout.Back(0) == 0 && CardPlanLayout.Back(.7f) > 1, "swell and glide");

        var film = ShapeRaster.Contour(48, 2, 20, ShapeRaster.Between(-9999, 0));
        int Alpha(byte[] pixels, int size, int x, int y) => pixels[((size - 1 - y) * size + x) * 4 + 3];
        Check(Alpha(film, 48, 24, 24) == 255 && Alpha(film, 48, 24, 1) == 0 && Alpha(film, 48, 24, 3) == 255 && Alpha(film, 48, 4, 4) == 0, "the film fills the rounded card and nothing around it");
        var ring = ShapeRaster.Contour(88, 20, 20, ShapeRaster.Between(11, 16));
        Check(Alpha(ring, 88, 44, 44) == 0 && Alpha(ring, 88, 44, 6) == 255 && Alpha(ring, 88, 44, 1) == 0 && Alpha(ring, 88, 44, 15) == 0, "a ring outside the edge");
        var band = ShapeRaster.Band(32, 14);
        Check(Alpha(band, 32, 0, 16) == 255 && Alpha(band, 32, 31, 16) == 255 && Alpha(band, 32, 16, 0) == 0, "a cord piece from side to side");
        // The dashed outline: dark dashes with yellow ones in them along the card's edge, alike in all four quarters, see-through between.
        var dashed = ShapeRaster.Dashed(200, 60, 80, 13, 21, 15, (10, 2, 1f, 0f, 0f), (6, 0, 1f, 1f, 0f));
        int coloured = 0, clear = 0;
        for (var y = 0; y < 200; y++)
            for (var x = 0; x < 200; x++)
            {
                var alpha = Alpha(dashed, 200, x, y);
                Check(alpha == Alpha(dashed, 200, 199 - x, y) && alpha == Alpha(dashed, 200, x, 199 - y), "the quarters are alike");
                if (Math.Abs(x - 99.5f) < 53 && Math.Abs(y - 99.5f) < 73 || Math.Abs(x - 99.5f) > 67 || Math.Abs(y - 99.5f) > 87) Check(alpha == 0, "only along the edge");
                else if (Math.Abs(x + .5f - 160) < 1 && y is > 30 and < 170) { if (alpha == 255) coloured++; else if (alpha == 0) clear++; }
            }
        Check(coloured > 40 && clear > 20 && dashed[((200 - 1 - 100) * 200 + 159) * 4] == 255, "dashes and gaps");
        var diamond = ShapeRaster.Diamond(160, 62, 6, 14);
        Check(Alpha(diamond, 160, 80, 18) == 255 && Alpha(diamond, 160, 80, 80) is > 120 and < 135 && Alpha(diamond, 160, 2, 2) == 0, "a blinking diamond");
    }
}
