public static class PresentationCheck
{
    private static int _checks;
    private static void Check(bool value, string reason)
    {
        _checks++;
        if (!value) throw new Exception("Probability UI: " + reason);
    }
    private static void Equal(double expected, double actual, string reason) =>
        Check(Math.Abs(expected - actual) < 1e-9, reason);

    public static void Run()
    {
        foreach (var (chance, expected) in new[] { (0d, "0%"), (1d, "100%"), (20d / 36, "56%"),
            (1d / 36, "3%"), (5d / 6, "83%"), (0.00001, "<1%"), (0.99999, ">99%") })
            Check(CombatAdvisor.WholePercent(chance) == expected, "one value with safe rounding");

        // The reported HP1 range is real: normal defense always loses its minimum 1 HP,
        // but 16/36 pre-roll dodge outcomes survive (including 6 against 6).
        Equal(1, CardAdvisor.BeforeRoll(1, 0, 0, false).KnockoutChance, "HP1 ordinary defense");
        Equal(20d / 36, CardAdvisor.BeforeRoll(1, 0, 0, true).KnockoutChance, "HP1 dodge remains possible");
        CardPlan Card(int hp, int attack, int defense, CardBonus card, HitModifiers effect = default) =>
            CardPlanner.Choose(new(true, hp, attack, new[] { 1d }, defense, defense) { Modifiers = effect }, new CardBonus?[] { card }, 9, must: 0)!.Value;
        Check(Card(1, 0, 0, new(true, 0, 0, 0)).Then.EnemyKo == 1, "attack card chooses favorable endpoint, not average or range");
        var noEffect = Card(5, 5, 0, new(true, 0, 0, 0));
        Check(noEffect.Now == noEffect.Then, "a card without a bonus changes nothing");
        var immune = new HitModifiers(Immune: true);
        var reduced = new HitModifiers(-99);
        var spared = new HitModifiers { MinimumHp = 1 };
        foreach (var effect in new[] { immune, reduced, spared })
            Check(Card(1, 0, 0, new(true, 1, 1, 1), effect).Then.EnemyKo == 0, "HP1 is not forced to 100 through public protection");
        Check(VisibleCombatAdvisor.Calculate(new(9, 1, 0, 0, 3, 0, 0, true))!.Value
            is { Evading: { Risk: 0.5 } }, "revealed-roll HP1 dodge risk remains calculated");

        // What unrolled cards leave open is averaged in the figures and in the recommendation alike.
        var uncertain = VisibleCombatAdvisor.Calculate(new(4, 2, 1, 10, 3, 0, 10, true))!.Value;
        Check(uncertain.Defending.Damage == "1~12" && CombatAdvisor.WholePercent(uncertain.Defending.Risk) == "38%", "an open defense shows its whole damage and its mean risk");
        Check(uncertain.Evading is { Damage: "4~13" } && CombatAdvisor.WholePercent(uncertain.Evading!.Value.Risk) == "50%", "own dodge risk");
        Check(uncertain.Recommendation == RecommendedAction.Defend, "dodge only when it survives more often");

        foreach (var hp in new[] { 1, 2, 5 })
        foreach (var attack in new[] { 0, 2, 5 })
        foreach (var defense in new[] { 0, 3 })
        foreach (var die in new[] { 1, 3, 6 })
        foreach (var available in new[] { false, true })
        {
            var input = new VisibleCombat(9, hp, attack, attack + 2, die, defense, defense + 2, available);
            var advice = VisibleCombatAdvisor.Calculate(input)!.Value;
            var outcomes = (from a in Enumerable.Range(attack, 3)
                from d in Enumerable.Range(defense, 3)
                select CombatAdvisor.Calculate(new(hp, a + die, die, d))).ToArray();
            double defend = outcomes.Average(x => x.Defend.KnockoutChance), dodge = outcomes.Average(x => x.Dodge.KnockoutChance);
            Equal(defend, advice.Defending.Risk, "defense risk over every visible outcome");
            Check(available == (advice.Evading != null), "dodge availability");
            if (available) Equal(dodge, advice.Evading!.Value.Risk, "dodge risk over every visible outcome");
            var safer = dodge < defend - 1e-9 || outcomes.All(x => x.Dodge.ExpectedDamage == 0) && outcomes.Any(x => x.Defend.ExpectedDamage > 0);
            Check(advice.Recommendation == (available && safer ? RecommendedAction.Dodge : RecommendedAction.Defend), "dodge only when it survives more often");
        }

        foreach (var hp in new[] { 1, 5, 10 })
        foreach (var attack in new[] { 0, 3 })
        foreach (var defense in new[] { 0, 3 })
        foreach (var effect in new[] { default(HitModifiers), immune, reduced })
        {
            // An even range of ATK, DEF and card bonus is averaged; the unknown dodge is taken as the attacker would like it.
            var average = new[] { false, true }.Max(dodge => (from a in Enumerable.Range(attack, 2)
                from d in Enumerable.Range(defense, 2)
                from bonus in Enumerable.Range(1, 3)
                select CardAdvisor.BeforeRoll(hp, a + bonus, d, dodge, effect).KnockoutChance).Average());
            Equal(average, CardPlanner.Choose(new(true, hp, attack, new[] { .5, .5 }, defense, defense + 1) { Modifiers = effect },
                new CardBonus?[] { new CardBonus(true, 1, 3, 1) }, 1, must: 0)!.Value.Then.EnemyKo, "card chance averaged over the public ranges");
            var encounter = EncounterAdvisor.Calculate(new EncounterInput(9, hp, attack, defense, hp, attack, defense, true)
                { Modifiers = effect, EnemyModifiers = effect })!.Value;
            Check(encounter.Quick == "상대 KO " + CombatAdvisor.WholePercent(encounter.EnemyKoMax)
                + "\n내 KO " + CombatAdvisor.WholePercent(encounter.SelfKoMin), "enemy maximum / own minimum encounter display");
        }

        var unknown = new HitModifiers { AttackDistributionUnknown = true };
        Check(CardPlanner.Choose(new(true, 1, 0, new[] { 1d }, 0, 0) { Modifiers = unknown }, new CardBonus?[] { new CardBonus(true, 1, 1, 1) }, 1) == null,
            "unknown pre-roll distribution unsupported");
        Check(EncounterAdvisor.Calculate(new EncounterInput(9, 1, 0, 0, 1, 0, 0, false) { Modifiers = unknown }) == null,
            "unknown encounter distribution unsupported");
        Check(VisibleCombatAdvisor.Calculate(new VisibleCombat(9, 1, 0, 0, 1, 0, 0, true)
            { Modifiers = new HitModifiers { DiceUnsupported = true } }) == null, "unsupported visible dice rejected");
        Check(!CardAdvisor.Valid(new(0, 1, 0, 0, 0, 0)), "PvP/unknown map stays excluded");

        foreach (var language in new[] { "한국어", "English" })
        {
            ModText.Select(language);
            Check(ModText.Text("예상 피해 3") == (language == "한국어" ? "예상 피해 3" : "Damage 3"), "existing label localization");
            Check(ModText.Text("상대 KO 100%\n내 KO 0%") == (language == "한국어" ? "상대 KO 100%\n내 KO 0%" : "Enemy KO 100%\nKO Risk 0%"), "encounter localization");
            var styled = AdviceText.Quick("예상 피해 " + uncertain.Defending.Damage);
            Check(styled.Contains("1~12") && !styled.Contains("최대") && !styled.Contains("최소") && !styled.Contains("내지는"),
                "shared hover/spectator styling retains damage only ranges, no extra wording");
            var tiny = AdviceText.Quick("KO " + CombatAdvisor.WholePercent(0.00001));
            Check(System.Xml.Linq.XElement.Parse("<root>" + tiny + "</root>").Value.Contains("<1%"),
                "tiny odds escape safely in rich text");
        }
        Console.WriteLine($"PASS: production probability presentation {_checks} assertions; numeric bounds and conservative advice preserved.");
    }
}
