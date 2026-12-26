public static class EncounterRecommendationCheck
{
    private static int _checks;
    private static EncounterInput? _disagreement;
    private static void Check(bool value, string reason)
    {
        _checks++;
        if (!value) throw new Exception("Encounter recommendation: " + reason);
    }

    private static (double Ko, double Damage)[] Pairs(EncounterInput input) =>
        (from enemyDodge in new[] { false, true }
         from selfDodge in new[] { false, true }
         let outgoing = CardAdvisor.BeforeRoll(input.EnemyHp, input.Attack, input.EnemyDefense, enemyDodge, input.EnemyModifiers)
         let incoming = input.Counter ? CardAdvisor.BeforeRoll(input.Hp, input.EnemyAttack, input.Defense, selfDodge, input.Modifiers) : default
         let survives = 1 - outgoing.KnockoutChance
         select (outgoing.KnockoutChance - incoming.KnockoutChance * survives,
             outgoing.ExpectedDamage - incoming.ExpectedDamage * survives)).ToArray();

    public static void Policy()
    {
        var effects = new[] { default(HitModifiers), new HitModifiers(Immune: true), new HitModifiers(-99),
            new HitModifiers { MinimumHp = 1 }, new HitModifiers { AttackDice = DiceFaces.Range(3, 6), DefenseDice = DiceFaces.Range(1, 3) } };
        var formerlyAmbiguous = false;
        foreach (var myHp in new[] { 1, 3, 10 })
        foreach (var enemyHp in new[] { 1, 4, 10 })
        foreach (var myAttack in new[] { 0, 3, 10 })
        foreach (var enemyAttack in new[] { 0, 3, 10 })
        foreach (var counter in new[] { false, true })
        foreach (var effect in effects)
        {
            var input = new EncounterInput(9, myHp, myAttack, 2, enemyHp, enemyAttack, 1, counter)
                { Modifiers = effect, EnemyModifiers = effect };
            var result = EncounterAdvisor.Calculate(input)!.Value;
            var pairs = Pairs(input);
            var best = pairs.OrderByDescending(pair => Math.Round(pair.Ko, 9))
                .ThenByDescending(pair => Math.Round(pair.Damage, 9)).First();
            var expected = Math.Round(best.Ko, 9) > 0 || Math.Round(best.Ko, 9) == 0 && Math.Round(best.Damage, 9) > 0;
            Check(result.Attack == expected, "single favorable paired recommendation");
            Check(result.Attack.HasValue && (result.Attack == true) != (result.Attack == false), "exactly one supported recommendation");
            Check(result == EncounterAdvisor.Calculate(input), "deterministic snapshot");
            Check(result.SelfKoMin >= 0 && result.SelfKoMax <= 1 && result.SelfKoMin <= result.SelfKoMax
                && result.EnemyKoMin >= 0 && result.EnemyKoMax <= 1 && result.EnemyKoMin <= result.EnemyKoMax, "public probability bounds preserved");
            Check(result.Quick == "상대 KO " + CombatAdvisor.WholePercent(result.EnemyKoMax)
                + "\n내 KO " + CombatAdvisor.WholePercent(result.SelfKoMin), "existing favorable display unchanged");
            var oldChoices = pairs.Select(pair => Math.Abs(pair.Ko) > 1e-6 ? (bool?)(pair.Ko > 0)
                : Math.Abs(pair.Damage) > 1e-6 ? pair.Damage > 0 : null).ToArray();
            formerlyAmbiguous |= oldChoices.Any(choice => !choice.HasValue) || oldChoices.Distinct().Count() > 1;
            if (_disagreement == null && oldChoices.Contains(true) && oldChoices.Contains(false)) {
                _disagreement = input;
                Console.WriteLine($"REPRO: old paired choices disagree, HP/ATK/DEF {myHp}/{myAttack}/2 vs {enemyHp}/{enemyAttack}/1, counter={counter}; new single recommendation={(expected ? "attack" : "release")}.");
            }
        }
        Check(formerlyAmbiguous, "old consensus/no recommendation condition actually exercised");
        Check(_disagreement.HasValue, "old attack/release disagreement separately exercised, not only exact ties");
        var baseline = new EncounterInput(9, 10, 3, 2, 9, 0, 0, false);
        Check(EncounterAdvisor.Calculate(baseline)!.Value.Attack == true, "harmless encounter attack");
        Check(EncounterAdvisor.Calculate(new(9, 1, 0, 0, 100, 20, 20, true))!.Value.Attack == false, "unfavorable return attack release");
        Check(EncounterAdvisor.Calculate(baseline with { Counter = true, Modifiers = new(Immune: true), EnemyModifiers = new(Immune: true) })!.Value.Attack == false,
            "exact tie releases");
        foreach (var map in new[] { 0, 1, 2, 3, 5, 7, 8, 11, 99 })
            Check(EncounterAdvisor.Calculate(baseline with { MapType = map }) == null, "PvP/unknown maps rejected");
        foreach (var invalid in new[] { baseline with { Hp = 0 }, baseline with { EnemyHp = 0 }, baseline with { Attack = -1 },
            baseline with { EnemyAttack = 1001 }, baseline with { Defense = -1001 }, baseline with { EnemyDefense = 1001 },
            baseline with { Modifiers = new() { DiceUnsupported = true } }, baseline with { EnemyModifiers = new() { AttackDistributionUnknown = true } },
            baseline with { Modifiers = new() { DefenseDistributionUnknown = true } }, baseline with { EnemyModifiers = new(-10001) } })
            Check(EncounterAdvisor.Calculate(invalid) == null, "unsupported public data rejected");
        Console.WriteLine($"PASS: favorable paired encounter policy {_checks} assertions, no hidden information or native execution.");
    }

    // The hand (2026-12-20). An independent brute force over every order of play and every roll stands against the production choice.
    public static void Hand()
    {
        static CardBonus Atk(int min, int max, int cost) => new(true, min, max, cost);
        static CardBonus Def(int min, int max, int cost) => new(false, min, max, cost);
        static IEnumerable<CardBonus[]> Subsets(CardBonus[] cards, bool attack, int limit) =>
            from mask in Enumerable.Range(0, 1 << cards.Length)
            let set = cards.Where((_, index) => (mask >> index & 1) != 0).ToArray()
            where set.All(card => card.Attack == attack) && set.Sum(card => card.Cost) <= limit select set;
        static IEnumerable<int> Sums(CardBonus[] set) => set.Aggregate(new[] { 0 }.AsEnumerable(),
            (sums, card) => (from sum in sums from bonus in Enumerable.Range(card.Min, card.Max - card.Min + 1) select sum + bonus).ToArray());
        static double Seen(double chance) => CombatAdvisor.WholePercent(chance) switch { "<1%" => .5, ">99%" => 99.5, var text => double.Parse(text[..^1]) };
        static (double Gain, double Enemy, double Self) Brute(EncounterInput input) {
            var hand = input.Cards!;
            var incoming = !input.Counter ? 0 : (from dodge in new[] { false, true } from set in Subsets(hand, false, input.CostLimit)
                select Sums(set).Average(sum => CardAdvisor.BeforeRoll(input.Hp, input.EnemyAttack, input.Defense + sum, dodge, input.Modifiers).KnockoutChance)).Min();
            // Card Advice's rule (2026-12-23): the best chances as they are shown, then the cheapest set, then the one with fewer cards. Attack
            // cards are left out where Card Advice would show them for damage: a KO chance below one in two that they raise by 5 points or less.
            var sets = (from set in Subsets(hand, true, input.CostLimit)
                let boost = set.Aggregate(default(FinalBoost), (total, card) => total.Plus(card.FinalPercent))
                let defense = Math.Max(input.EnemyDefense - set.Sum(card => card.TargetDefense), Math.Min(input.EnemyDefense, 0))
                let enemy = new[] { false, true }.Max(dodge => Sums(set).Average(sum => CardAdvisor.BeforeRoll(input.EnemyHp, input.Attack + sum, defense, dodge, input.EnemyModifiers, boost).KnockoutChance))
                let self = set.Any(card => card.PreventCounter) ? 0 : incoming * (1 - enemy)
                let hurt = new[] { false, true }.Max(dodge => Sums(set).Average(sum => CardAdvisor.BeforeRoll(input.EnemyHp, input.Attack + sum, defense, dodge, input.EnemyModifiers, boost).ExpectedDamage))
                select (Gain: enemy - self, Enemy: enemy, Self: self, Hurt: hurt, Cost: set.Sum(card => card.Cost), Count: set.Length)).ToArray();
            var best = sets.OrderByDescending(set => Seen(set.Enemy) - Seen(set.Self)).ThenBy(set => set.Cost).ThenBy(set => set.Count).ThenByDescending(set => Math.Round(set.Gain, 9)).First();
            var none = sets.Single(set => set.Count == 0);
            var worst = sets.OrderByDescending(set => Math.Round(set.Hurt, MidpointRounding.AwayFromZero)).ThenBy(set => set.Cost).ThenBy(set => set.Count).ThenByDescending(set => Math.Round(set.Hurt, 9)).First();
            var damage = none.Enemy < .5 && best.Gain - none.Gain <= .05 && best.Enemy < 1 - 1e-9 && (none.Self <= 1e-9 || best.Self > 1e-9) && worst.Hurt - none.Hurt >= 1;
            return damage ? (none.Gain, none.Enemy, none.Self) : (best.Gain, best.Enemy, best.Self);
        }
        var hands = new[] {
            new[] { Atk(1, 3, 1) }, new[] { Def(1, 6, 2) }, new[] { Atk(1, 6, 2), Atk(1, 3, 1), Def(1, 3, 1) }, new[] { Atk(1, 3, 1), Def(1, 3, 1), Atk(1, 3, 1), Atk(1, 3, 1) },
            new[] { Atk(1, 6, 2) with { PreventCounter = true }, Atk(1, 10, 3) }, new[] { Atk(2, 4, 2) with { FinalPercent = 50 }, Atk(1, 3, 1) },
            new[] { Atk(3, 3, 2) with { TargetDefense = 3 }, Def(1, 6, 2), Def(1, 3, 1) } };
        int improved = 0, flipped = 0, spared = 0;
        foreach (var hand in hands)
        foreach (var limit in new[] { 0, 3, 4 })
        foreach (var (hp, atk, def, enemyHp, enemyAtk, enemyDef) in new[] { (6, 4, 1, 8, 5, 1), (3, 2, 0, 12, 6, 2), (10, 8, 3, 5, 2, 0), (1, 0, 0, 30, 20, 5), (7, 5, 2, 14, 9, 4) })
        foreach (var counter in new[] { false, true })
        {
            var bare = new EncounterInput(9, hp, atk, def, enemyHp, enemyAtk, enemyDef, counter);
            var input = bare with { Cards = hand, CostLimit = limit };
            var without = EncounterAdvisor.Calculate(bare)!.Value; var with = EncounterAdvisor.Calculate(input)!.Value;
            var brute = Brute(input); var bareGain = Pairs(bare).Max(pair => pair.Ko);
            Check(with with { Attack = null, WithCards = null } == without with { Attack = null }, "the bare chances stay as they were");
            Check(without.WithCards == null && without.Table == null, "no hand, no table");
            static string Shown(double enemy, double self) => CombatAdvisor.WholePercent(enemy) + "/" + CombatAdvisor.WholePercent(self);
            Check((with.WithCards != null) == (brute.Gain > bareGain + 1e-6 && Shown(brute.Enemy, brute.Self) != Shown(without.EnemyKoMax, without.SelfKoMin)), $"cards count exactly when they raise the KO gain and a shown figure ({string.Join(" ", hand)}, limit {limit}, {hp}/{atk}/{def} against {enemyHp}/{enemyAtk}/{enemyDef}, {counter}): {brute}, {bareGain}, {with.WithCards}");
            Check((with.WithCards != null) == (with.Table != null), "counted cards and the table go together");
            if (with.WithCards is { } cards) {
                improved++;
                Check(Math.Abs(cards.EnemyKo - cards.SelfKo - brute.Gain) < 1e-9, "best affordable cards against the brute force");
                Check(cards.EnemyKo >= without.EnemyKoMax - 1e-9 && cards.SelfKo <= without.SelfKoMin + 1e-9, "cards never worsen either shown chance");
                Check(with.Attack == (brute.Gain > 1e-6 || Math.Abs(brute.Gain) <= 1e-6 && Pairs(bare).Where(pair => Math.Abs(pair.Ko - bareGain) < 1e-9).Max(pair => pair.Damage) > 1e-6), "the recommendation follows the chance with cards");
                if (with.Attack != without.Attack) { flipped++; Check(with.Attack == true, "cards only ever turn Let Go into Attack"); }
            }
            else Check(with.Attack == without.Attack, "cards that change no shown figure change nothing");
            if (limit == 0) Check(with.WithCards == null, "nothing affordable, nothing counted");
            // 카드 아끼기: never better than the best cards, at most 15 points worse for the enemy's KO and in the counterattack, and both sets on show count as the best.
            var saving = EncounterAdvisor.Calculate(input with { AttackAim = CardAim.Save, DefendAim = CardAim.Save })!.Value;
            var attackOnly = EncounterAdvisor.Calculate(input with { AttackAim = CardAim.Save })!.Value;
            if (with.WithCards is { } most && attackOnly.WithCards is { } fewer)
            { spared += fewer == most ? 0 : 1; Check(fewer.EnemyKo - fewer.SelfKo <= most.EnemyKo - most.SelfKo + .01 && fewer.EnemyKo - fewer.SelfKo >= most.EnemyKo - most.SelfKo - .15 - 1e-9, "a saving set at the encounter"); }
            if (attackOnly.WithCards is { } same && saving.WithCards is { } guarded) Check(guarded.SelfKo >= same.SelfKo - 1e-9 && guarded.SelfKo <= same.SelfKo + .15 + 1e-9 || guarded.EnemyKo != same.EnemyKo, "fewer cards in the counterattack");
            Check(EncounterAdvisor.Calculate(input with { AttackAim = CardAim.Both, DefendAim = CardAim.Both }) == with, "both sets on show: the best one counts");
        }
        Check(improved > 20 && flipped > 0 && spared > 3, $"improving, recommendation-changing and card-saving hands exercised: {improved}, {flipped}, {spared}");
        var draft = new EncounterInput(9, 6, 4, 1, 8, 5, 1, true) { Cards = new[] { Atk(1, 6, 2), Atk(1, 3, 1), Def(1, 3, 1) }, CostLimit = 4 };
        Check(EncounterAdvisor.Calculate(draft)!.Value.Table!.SequenceEqual(new[] { "카드 없이", "카드 사용", "상대 KO", "3%", "62%", "내 KO", "27%", "4%" }), "the approved draft's figures");
        Check(EncounterAdvisor.Calculate(draft with { Modifiers = new() { ShushuShield = true }, Cards = new[] { Def(5, 5, 1) } })!.Value.WithCards == null, "a Shushu shield dodges, so DEF cards add nothing");
        Check(new EncounterAdvice(true, 0, .9984, .00001, 1) { WithCards = (.9986, .00002) }.Table == null, "equal shown figures keep the two lines");
        foreach (var (chance, shown) in new[] { (0d, "0%"), (.0001, "<1%"), (.005, "1%"), (.125, "13%"), (.994, "99%"), (.996, ">99%"), (1d, "100%") })
            Check(CombatAdvisor.WholePercent(chance) == shown, "whole percent " + shown);

        // The production reader and table on the real encounter path.
        GameUi.Reset(); RuntimeObject.MissingAsset = false;
        var scene = Scene(draft);
        var actor = scene.Fight.Get("_AttackerData")!;
        void Give(params (int Id, int Effect, int Cost, int[] Params)[] cards) => actor.Members["cardContainer"] = RuntimeObject.Node(("HandCards", RuntimeObject.List(cards.Select(card =>
            (object)RuntimeObject.Node(("CardId", RuntimeObject.Value(card.Id)), ("Cost", card.Cost), ("Config", RuntimeObject.Node(("Id", card.Id), ("EffectType", card.Effect), ("CardType", card.Effect),
                ("Params", RuntimeObject.List(card.Params.Select(value => (object)RuntimeObject.Value(value)).ToArray())), ("BuffIds", RuntimeObject.List()), ("CardIds", RuntimeObject.List()))))).ToArray())));
        // An effect card and a battle card the model does not know stay out; the costs come from the window's GetCost.
        Give((10003, 1, 2, new[] { 1, 6 }), (20001, 3, 1, new[] { 1, 1 }), (10001, 1, 1, new[] { 1, 3 }), (10002, 2, 1, new[] { 1, 3 }), (10011, 1, 0, new[] { 9, 9, 9 }));
        GameUi.RunEncounter(scene.Fight, scene.Ui, 9);
        Check(GameUi.AttackPanel!.Get<float>("height") == AdviceBadge.TableHeight && GameUi.LeavePanel!.Get<float>("height") == 76f, "the table needs the taller Attack panel alone");
        var cells = GameUi.AttackPanel.Children.Where(child => child.Kind == "label").Select(child => child.Members.GetValueOrDefault("text") as string).Where(text => text != null).ToArray();
        Check(cells.Length == 8 && cells[0]!.Contains("카드 없이") && cells[3]!.Contains(">3%<") && cells[4]!.Contains(">62%<") && cells[6]!.Contains(">27%<") && cells[7]!.Contains(">4%<"), "eight cells show the approved figures");
        Check(scene.Fight.CostCalls == 4, "each battle card's cost is asked once");
        Check(scene.Attack.Recommendations == 1 && scene.Leave.Recommendations == 0, "thumb on the Attack button");
        Time.unscaledTime += .2f; GameUi.HideBadges(); GameUi.RunEncounter(scene.Fight, scene.Ui, 9);
        Check(scene.Fight.CostCalls == 4, "the hand is not read again while the encounter stays");
        Time.unscaledTime += .2f; Give((10003, 1, 2, new[] { 1, 6 })); GameUi.RunEncounter(scene.Fight, scene.Ui, 9);
        Check(scene.Fight.CostCalls == 5, "another hand size reads it again");
        Time.unscaledTime += 5; Give((10002, 2, 1, new[] { 1, 3 })); GameUi.RunEncounter(scene.Fight, scene.Ui, 9);
        Check(scene.Fight.CostCalls == 6, "a later encounter reads the hand again at the same size");
        Time.unscaledTime += 5; Give(); GameUi.RunEncounter(scene.Fight, scene.Ui, 9);
        Check(GameUi.AttackPanel!.Get<float>("height") == 76f && Compatibility.Blocked.Count == 0, "no battle cards: the two lines on the usual panel");
        Time.unscaledTime += 5; actor.Members.Remove("cardContainer"); GameUi.RunEncounter(scene.Fight, scene.Ui, 9);
        Check(scene.Attack.Recommendations + scene.Leave.Recommendations == 1 && Compatibility.Blocked.SetEquals(new[] { "EncounterCards" }), "an unreadable hand trips its own breaker and keeps the bare advice");
        Compatibility.Blocked.Clear();
        Console.WriteLine($"PASS: hand cards at the encounter; {improved} improved, {flipped} changed the recommendation, {_checks} cumulative assertions.");
    }

    public static void Badges()
    {
        var attack = new EncounterInput(9, 10, 3, 2, 9, 0, 0, false);
        var release = new EncounterInput(9, 1, 0, 0, 100, 20, 20, true);
        var tie = attack with { Counter = true, Modifiers = new(Immune: true), EnemyModifiers = new(Immune: true) };
        foreach (var input in new[] { attack, release, tie, _disagreement ?? new EncounterInput(9, 3, 0, 2, 4, 3, 1, true) })
        foreach (var missingAsset in new[] { false, true })
        {
            GameUi.Reset(); RuntimeObject.MissingAsset = missingAsset;
            var scene = Scene(input);
            var oldAttack = scene.Attack.Snapshot(); var oldLeave = scene.Leave.Snapshot();
            GameUi.RunEncounter(scene.Fight, scene.Ui, input.MapType);
            var recommendation = EncounterAdvisor.Calculate(input)!.Value.Attack!.Value;
            Check(scene.Attack.Recommendations == (recommendation ? 1 : 0)
                && scene.Leave.Recommendations == (recommendation ? 0 : 1), "actual encounter/badge path shows one native thumb or fallback");
            Check(GameUi.AttackPanel?.Get<bool>("visible") == false && GameUi.LeavePanel?.Get<bool>("visible") == false, "no unsolicited hover panels");
            Check(oldAttack == scene.Attack.Snapshot() && oldLeave == scene.Leave.Snapshot(), "native button appearance/input untouched");
            Time.unscaledTime += .2f;
            GameUi.RunEncounter(scene.Fight, scene.Ui, input.MapType);
            Check(scene.Attack.Recommendations + scene.Leave.Recommendations == 1, "cached snapshot does not duplicate thumbs");
            GameUi.HideBadges();
            Check(scene.Attack.Recommendations + scene.Leave.Recommendations == 0, "native phase exit hides owned recommendation");
            GameUi.RunEncounter(scene.Fight, scene.Ui, input.MapType);
            Check(scene.Attack.Recommendations + scene.Leave.Recommendations == 1, "same native button later encounter recovers");
        }
        foreach (var gate in new[] { "spectator", "forced", "disabled", "grayed", "hidden", "enemy-player", "hidden-hp", "malformed-stat", "missing-property", "missing-counter", "unsupported-effect", "PvP" })
        {
            GameUi.Reset(); RuntimeObject.MissingAsset = false;
            var scene = Scene(attack);
            var map = 9;
            switch (gate) {
                case "spectator": scene.Ui.Field("playerState")!.Members["selectedIndex"] = 2; break;
                case "forced": scene.Launch.Members["internalVisible"] = false; break;
                case "disabled": scene.Attack.Members["touchable"] = false; break;
                case "grayed": scene.Leave.Members["grayed"] = true; break;
                case "hidden": scene.Attack.Members["internalVisible2"] = false; break;
                case "enemy-player": scene.Fight.Get("_DefenderData")!.Members["characterType"] = 1; break;
                case "hidden-hp": scene.Launch.Field("txt_HP")!.Members["onStage"] = false; break;
                case "malformed-stat": scene.Launch.Field("txt_ATK")!.Members["text"] = RuntimeObject.Text("unknown"); break;
                case "missing-property": scene.Fight.Get("_AttackerData")!.Members.Remove("Property"); break;
                case "missing-counter": scene.Fight.Get("_DefenderData")!.Get("Property")!.Members.Remove("Counter"); break;
                case "unsupported-effect": scene.Fight.Get("_DefenderData")!.Modifiers = null; break;
                case "PvP": map = 0; break;
            }
            GameUi.RunEncounter(scene.Fight, scene.Ui, map);
            Check(scene.Attack.Recommendations + scene.Leave.Recommendations == 0, "native/public eligibility gate retained: " + gate);
        }
        // A Shooting Star failure trips only its own breaker; the encounter recommendation still shows.
        GameUi.Reset(); RuntimeObject.MissingAsset = false; ShootingStar.Failure = new InvalidOperationException("inert relic read failure");
        var failing = Scene(attack); GameUi.RunEncounter(failing.Fight, failing.Ui, attack.MapType);
        Check(failing.Attack.Recommendations == 1 && Compatibility.Blocked.SetEquals(new[] { "ShootingStar" }) && ShootingStarUi.Cleared == 1,
            "a Shooting Star failure blocks only the star and keeps the encounter advice");
        ShootingStar.Failure = null; Compatibility.Blocked.Clear();
        Console.WriteLine($"PASS: production UpdateEncounter/EnsureBadges/AdviceBadge native substitutes; {_checks} cumulative assertions. Real asset rendering unexecuted.");
    }

    private static (RuntimeObject Fight, RuntimeObject Ui, RuntimeObject Launch, RuntimeObject Attack, RuntimeObject Leave) Scene(EncounterInput input)
    {
        var attack = RuntimeObject.Button(100); var leave = RuntimeObject.Button(450);
        var launch = RuntimeObject.Node(("btn_PK", attack), ("btn_Leave", leave),
            ("txt_HP", RuntimeObject.Node(("text", RuntimeObject.Text(input.EnemyHp.ToString(CultureInfo.InvariantCulture))))),
            ("txt_ATK", RuntimeObject.Node(("text", RuntimeObject.Text(input.EnemyAttack.ToString(CultureInfo.InvariantCulture))))),
            ("txt_DEF", RuntimeObject.Node(("text", RuntimeObject.Text(input.EnemyDefense.ToString(CultureInfo.InvariantCulture))))));
        var ui = RuntimeObject.Node(("com_LaunchPK", launch), ("playerState", RuntimeObject.Node(("selectedIndex", 0))));
        RuntimeObject Actor(int hp, int atk, int def, bool counter, HitModifiers modifiers, int type) {
            var actor = RuntimeObject.Node(("Property", RuntimeObject.Node(("HP", RuntimeObject.Node(("Value", hp))),
                ("ATK", RuntimeObject.Node(("Value", atk))), ("DEF", RuntimeObject.Node(("Value", def))),
                ("Counter", RuntimeObject.Node(("Value", counter))), ("level", RuntimeObject.Node(("Value", 1))))), ("characterType", type),
                ("player", RuntimeObject.Node(("Id", 7L))), ("cardContainer", RuntimeObject.Node(("HandCards", RuntimeObject.List()))));
            actor.Modifiers = modifiers; return actor;
        }
        var fight = RuntimeObject.Node(("_AttackerData", Actor(input.Hp, input.Attack, input.Defense, false, input.Modifiers, 1)),
            ("_DefenderData", Actor(input.EnemyHp, input.EnemyAttack, input.EnemyDefense, input.Counter, input.EnemyModifiers, 2)));
        return (fight, ui, launch, attack, leave);
    }
}

internal sealed class RuntimeObject
{
    private static long _next;
    internal static bool MissingAsset;
    internal readonly IntPtr Pointer = new(++_next);
    internal string Kind = "node";
    internal readonly Dictionary<string, object?> Members = new() { ["width"] = 200f, ["height"] = 64f, ["x"] = 0f,
        ["y"] = 0f, ["alpha"] = 1f, ["touchable"] = true, ["grayed"] = false, ["visible"] = true,
        ["onStage"] = true, ["internalVisible"] = true, ["internalVisible2"] = true, ["isDisposed"] = false };
    internal readonly List<RuntimeObject> Children = new();
    internal HitModifiers? Modifiers = default(HitModifiers);
    internal int Recommendations => Children.Count(child => child.Get<bool>("visible") && !child.Get<bool>("isDisposed")
        && (child.Kind == "thumb" || child.Kind == "label" && child.Members.GetValueOrDefault("caption") is "추천"));
    internal static RuntimeObject Node(params (string Key, object? Value)[] members) { var node = new RuntimeObject(); foreach (var (key, value) in members) node.Members[key] = value; return node; }
    internal static RuntimeObject Text(string text) => Node(("value", text));
    internal static RuntimeObject Value(int value) => Node(("value", value));
    internal T Value<T>() => Get<T>("value");
    internal static RuntimeObject List(params object[] items) { var list = Node(("Count", items.Length)); list.Children.AddRange(items.Cast<RuntimeObject>()); return list; }
    internal int CostCalls;
    internal RuntimeObject? Call(string name, int index) => name == "get_Item" ? Children[index] : throw new Exception("Unexpected native method " + name);
    internal RuntimeObject? Call(string name, long player, int id, RuntimeObject card) {
        if (name != "GetCost" || player != 7 || card.Field("CardId")!.Value<int>() != id) throw new Exception("Unexpected native method " + name);
        CostCalls++; return Value(card.Get<int>("Cost"));
    }
    internal static RuntimeObject Button(float x) { var result = Node(("x", x)); result.Kind = "button"; return result; }
    internal string Snapshot() => string.Join("|", new[] { "x", "y", "alpha", "touchable", "grayed", "visible", "width", "height" }.Select(key => Members[key]));
    internal RuntimeObject? Get(string name) => Members.TryGetValue(name, out var value) ? value as RuntimeObject : null;
    internal T Field<T>(string name) => Field(name)!.Value<T>();
    internal RuntimeObject? Field(string name) => Get(name);
    internal T Get<T>(string name) => Members.TryGetValue(name, out var value) && value is T typed ? typed : throw new Exception("Unexpected getter " + name);
    internal string String() => Get<string>("value");
    internal void Set(string name, object value) { if (Kind == "button") throw new Exception("Native button modified"); if (name is not ("text" or "touchable" or "visible" or "alpha" or "y" or "rotation" or "verticalAlign" or "singleLine")) throw new Exception("Unexpected setter " + name); Members[name] = value; }
    internal static string FindClass(string package, string name) => package == "FairyGUI" && name is "GComponent" or "UIPackage" ? name : throw new Exception("Unexpected class");
    internal static RuntimeObject New(string type) => type == "GComponent" ? new() { Kind = "panel" } : throw new Exception("Unexpected allocation");
    internal static RuntimeObject? StaticCall(string type, string name, string url) => type == "UIPackage" && name == "CreateObjectFromURL" && url == "ui://1ov1i0v9r0lyc7"
        ? MissingAsset ? null : new() { Kind = "thumb" } : throw new Exception("Unexpected asset call");
    internal void Call(string name, params object[] args) {
        if (name == "AddChild" && args.Length == 1 && args[0] is RuntimeObject child) { Children.Add(child); child.Members["parent"] = this; return; }
        if (Kind == "button") throw new Exception("Native button mutated");
        if (name is "SetSize" or "SetXY" or "SetScale" && args.Length == 2 && args.All(value => value is float)) {
            var keys = name == "SetSize" ? new[] { "width", "height" } : name == "SetXY" ? new[] { "x", "y" } : new[] { "scaleX", "scaleY" };
            Members[keys[0]] = args[0]; Members[keys[1]] = args[1]; return;
        }
        if (name == "SetPivot" && args.Length == 3 && args[0] is float && args[1] is float && args[2] is bool) return;
        throw new Exception("Unexpected native method " + name);
    }
}

internal static class ModText { internal static string Text(string text) => text; }
internal static class PublicCombatEffects {
    internal static HitModifiers? Read(RuntimeObject? actor, string key, RuntimeObject? source) => actor?.Modifiers;
    internal static (int Attack, int Damage) OnAttack(RuntimeObject? attacker, RuntimeObject? target) => default;
}
internal static class CardUi { internal static CardAim Aim(bool attack) => CardAim.Best; }
internal static class Plugin {
    internal sealed class Setting<T>(T value) { internal T Value = value; }
    internal static readonly Setting<float> UiScale = new(1);
    internal static readonly Setting<bool> EncounterAdvice = new(true), ShootingStarShow = new(true);
    internal static readonly SilentLogger Logger = new();
    internal sealed class SilentLogger { internal void LogInfo(string value) { } internal void LogWarning(string value) { } }
    internal static readonly SilentDiagnostics Diagnostics = new();
    internal sealed class SilentDiagnostics { internal bool IsRecording => false; internal void State(string key, string value) { } }
}
// No Shooting Star relic in these fixtures: the release badge text stays empty as before.
internal readonly record struct ReleaseGain(int DamageMin, int DamageMax, int Stacks) { internal string Damage => DamageMin.ToString(); }
internal static class ShootingStar {
    internal static Exception? Failure;
    internal static ReleaseGain? Read(RuntimeObject? self, RuntimeObject? monster, HitModifiers? incoming) { if (Failure != null) throw Failure; return null; }
    internal static string Evidence => "";
}
internal static class ReleaseWatch { internal static void Offer(RuntimeObject monster, string evidence) { } }
internal static class ShootingStarUi { internal static int Cleared; internal static void Show(RuntimeObject button, ReleaseGain gain, float scale) { } internal static void Clear() { Cleared++; } }
internal static class Compatibility {
    internal static readonly HashSet<string> Blocked = new();
    internal static bool Allowed(string feature) => !Blocked.Contains(feature);
    internal static void Block(string feature, Exception error, params Action[] cleanup) { if (Blocked.Add(feature)) foreach (var action in cleanup) action(); }
}
internal readonly record struct Color(float R, float G, float B, float A);
internal static class SmoothShape {
    internal static void Create(RuntimeObject parent, float x, float y, float width, float height, Color fill, float a, float b, float c, float d) { }
}
internal static class NativeUi {
    internal sealed class Surface(RuntimeObject panel, float width, float height) { internal void Refresh() { } }
    internal static RuntimeObject? Arrow(RuntimeObject parent, float x, float y, int size, bool direction) => throw new Exception("Encounter guide intentionally disabled");
    internal static void Play(RuntimeObject node, string transition, int repeat = 1) => throw new Exception("Encounter guide intentionally disabled");
}
internal static class GameUi {
    private static RuntimeObject? _defButton, _dodgeButton;
    private static AdviceBadge? _defBadge, _dodgeBadge;
    private static EncounterInput? _encounterInput;
    private static EncounterAdvice? _encounterResult;
    private static bool _adviceShowing;
    internal static RuntimeObject? AttackPanel => _defBadge?.Panel;
    internal static RuntimeObject? LeavePanel => _dodgeBadge?.Panel;
    private static (CardBonus[] Cards, int Limit) _encounterHand;
    private static int _encounterHandCount;
    private static float _encounterHandAt = -1;
    internal static void Reset() { _encounterHandAt = -1; _defBadge?.Dispose(); _dodgeBadge?.Dispose(); _defBadge = _dodgeBadge = null; _defButton = _dodgeButton = null; _encounterInput = null; _encounterResult = null; _adviceShowing = false; Time.unscaledTime += 1; }
    internal static void HideBadges() { _defBadge?.Hide(); _dodgeBadge?.Hide(); _adviceShowing = false; }
    internal static void RunEncounter(RuntimeObject fight, RuntimeObject ui, int map) { UpdateEncounter(fight, ui, map); if (_adviceShowing) { _defBadge?.Animate(); _dodgeBadge?.Animate(); } }
    internal static bool Visible(RuntimeObject? node) { if (node == null || node.Get<bool>("isDisposed") || !node.Get<bool>("onStage")) return false; for (var current = node; current != null; current = current.Get("parent")) if (!current.Get<bool>("internalVisible") || !current.Get<bool>("internalVisible2")) return false; return true; }
    internal static RuntimeObject NewLabel(RuntimeObject parent, string text, int size, int align = 1, bool rich = false, bool dark = false) { var label = RuntimeObject.Node(("caption", text)); label.Kind = "label"; label.Members["touchable"] = false; parent.Call("AddChild", label); return label; }
    internal static void Dispose(RuntimeObject? node) { if (node != null) node.Members["isDisposed"] = true; }
__ENCOUNTER_UI__
}
