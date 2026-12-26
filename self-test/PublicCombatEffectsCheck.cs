using BetterAstralParty;

// Execute the production public-effect reader against the native tuple shape.
namespace BetterAstralParty
{
    internal sealed class RuntimeObject
    {
        internal readonly Dictionary<string, RuntimeObject> Members = new();
        internal object? Scalar;
        internal IntPtr Pointer => new(System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this));
        internal static RuntimeObject Node(params (string, RuntimeObject)[] entries)
        {
            var node = new RuntimeObject();
            foreach (var (key, value) in entries) node.Members.Add(key, value);
            return node;
        }
        internal static RuntimeObject Number(object value) => new() { Scalar = value };
        internal static RuntimeObject List(params RuntimeObject[] values) => new() { Scalar = values };
        internal static readonly Dictionary<string, RuntimeObject> Tables = new();
        internal RuntimeObject? Get(string key) => Members.GetValueOrDefault(key);
        internal T Field<T>(string name) => Field(name)!.Value<T>();
        internal RuntimeObject? Field(string key) => Get(key);
        // Players here leave characterType out where a test does not turn on it.
        internal T Get<T>(string key) => key == "Count" ? (T)(object)((RuntimeObject[])Scalar!).Length : key == "characterType" && Get(key) == null ? default! : Get(key)!.Value<T>();
        internal T Value<T>() => (T)Scalar!;
        internal RuntimeObject? Call(string key, params object[] args) => Scalar is Dictionary<int, RuntimeObject> table
            ? key == "ContainsKey" ? Number(table.ContainsKey((int)args[0])) : table[(int)args[0]]
            : key == "get_Item" ? ((RuntimeObject[])Scalar!)[(int)args[0]] : Get(key);
        // Contain(Int32) answers by ID where a test names the held buffs, else with its one scripted value.
        internal RuntimeObject? CallOverload(string key, string[] types, params object[] args) => Get(key)?.Scalar is int[] held ? Number(held.Contains((int)args[0])) : Call(key, args);
        internal static IntPtr FindClass(string ns, string name) => IntPtr.Zero;
        internal static RuntimeObject? StaticCall(IntPtr type, string name) => Tables.GetValueOrDefault(name);
        internal static RuntimeObject? StaticField(IntPtr type, string name) => Tables.GetValueOrDefault(name);
    }
}

internal static class PublicCombatEffectsCheck
{
    internal static void Run()
    {
        CheckReleaseAndTicks();
        RuntimeObject Property(int id, int count) => RuntimeObject.Node(
            ("buffId", RuntimeObject.Number(id)),
            ("property", RuntimeObject.Node(("Value", RuntimeObject.Number(count)))));
        HitModifiers? Read(RuntimeObject[] properties) => PublicCombatEffects.Read(
            RuntimeObject.Node(("buffContainer", RuntimeObject.Node(("GetShowBuffs", RuntimeObject.Node(
                ("Item1", RuntimeObject.List()), ("Item2", RuntimeObject.List(properties))))))), "test", null);
        void Check(bool condition) { if (!condition) throw new Exception("Public mark regression"); }
        Check(Read(Array.Empty<RuntimeObject>()) == new HitModifiers());
        // The Airbag chip counts from the energy it costs on, and only for its holder.
        HitModifiers? Holder(bool chip, int? energy) => PublicCombatEffects.Read(RuntimeObject.Node(
            ("buffContainer", RuntimeObject.Node(("Contain", RuntimeObject.Number(chip)), ("GetShowBuffs", RuntimeObject.Node(("Item1", RuntimeObject.List()), ("Item2", RuntimeObject.List()))))),
            ("Property", energy is { } value ? RuntimeObject.Node(("EnergyNum", RuntimeObject.Node(("property", RuntimeObject.Node(("Value", RuntimeObject.Number(value))))))) : RuntimeObject.Node())), "test", null);
        Check(Holder(true, 6) == new HitModifiers() { Airbag = true } && Holder(true, 12)!.Value.Airbag);
        Check(Holder(true, 5) == new HitModifiers() && Holder(false, 6) == new HitModifiers() && Holder(true, null) == new HitModifiers());
        var mark = Read(new[] { Property(10006, 1) });
        Check(mark == new HitModifiers(1));
        Check(Read(new[] { Property(10006, 3), Property(10006, 3), Property(10004, 7) }) == new HitModifiers(1));
        Check(Read(new[] { Property(10006, 0) }) == new HitModifiers());
        // Sanitized nonlethal log observations: current QA/local and previous local.
        foreach (var row in new[] { (12,16,7,2,2), (121,28,9,3,101), (94,39,8,2,62),
            (62,41,10,4,30), (19,13,11,3,16), (23,18,7,2,11) })
            Check(CombatAdvisor.RemainingHp(row.Item1, row.Item2, row.Item3, false, 0,
                Read(new[] { Property(10006, row.Item4) })!.Value) == row.Item5);
        Check(Read(new[] { Property(10006, -1) }) == null);
        Check(Read(new[] { Property(10006, 101) }) == null);
        Check(CombatAdvisor.FinalDamage(10, 10, 6, false, 0, mark!.Value) == 5);
        Check(CombatAdvisor.FinalDamage(10, 10, 6, true, 3, mark.Value) == 0);
        Check(CombatAdvisor.Calculate(new CombatInput(2, 6, 4, 4) { Modifiers = mark.Value })
            .Recommendation == RecommendedAction.Dodge);
        Check(VisibleCombatAdvisor.Calculate(new VisibleCombat(9, 2, 2, 2, 4, 4, 4, true)
            { Modifiers = mark.Value })?.Recommendation == RecommendedAction.Dodge);
        Check(CardAdvisor.BeforeRoll(2, 2, 4, false, mark.Value).KnockoutChance == 1);
        Check(EncounterAdvisor.Calculate(new EncounterInput(9, 10, 2, 4, 2, 2, 4, false)
            { EnemyModifiers = mark.Value })!.Value.EnemyKoMax == 1);
        CheckBuffs();
        CheckDice();
        Console.WriteLine("Public mark reader: tuple Item2, stacks, deduplication, bounds and all advisor paths passed (native substitute).");
    }

    private static void CheckReleaseAndTicks()
    {
        void Check(bool value, string message) { if (!value) throw new Exception("Release/ticks: " + message); }
        Check(ShootingStar.Calculate(null, null, false, 3) == null, "no Shooting Star, no offer");
        Check(ShootingStar.Calculate((1, 1), null, true, 5) == new ReleaseGain(1, 1, 1), "purple ignores bosses");
        var gold = ShootingStar.Calculate(null, (2, 1), true, 5)!.Value;
        Check(gold == new ReleaseGain(7, 7, 1) && gold.Damage == "7", "gold boss bonus counts the Starlight held before this release");
        Check(ShootingStar.Calculate(null, (2, 1), false, 5) == new ReleaseGain(2, 2, 1), "gold on a normal monster is exact");
        Check(ShootingStar.Calculate((1, 1), (2, 1), false, 0) == new ReleaseGain(3, 3, 2), "both relics on a normal monster");
        Check(ShootingStar.Calculate((1, 1), (2, 1), true, 5) == new ReleaseGain(9, 9, 2), "both relics against a boss: gold also counts the Starlight purple just granted");
        Check(ShootingStar.Calculate((1, 1), (2, 1), true, 0) == new ReleaseGain(4, 4, 2), "both relics against a boss with no Starlight held (2026-11-15: 1 + 3)");
        // Observed 2026-10-23: gold vs a boss with 15 Starlight and Weakness Mark (+1) dealt 18.
        Check(ShootingStar.Calculate(null, (2, 1), true, 15, new HitModifiers(1)) == new ReleaseGain(18, 18, 1), "release damage takes incoming modifiers");
        Check(ShootingStar.Calculate((1, 1), null, false, 0, new HitModifiers(-3)) == new ReleaseGain(0, 0, 1), "incoming reduction clamps at zero");
        Check(ShootingStar.Calculate(null, (2, 1), true, 5, new HitModifiers(0, 1)) == new ReleaseGain(1, 7, 1), "an unobserved per-hit cap widens to a range");
        Check(ShootingStar.Calculate(null, (2, 1), false, 0, new HitModifiers { OnHitBonus = 3 }) == new ReleaseGain(2, 2, 1), "a release is not a hit: no on-hit bonus");
        Check(ShootingStar.Calculate((1, 1), (2, 1), false, 0, new HitModifiers(1)) == new ReleaseGain(5, 5, 2), "two relics hit once each: +1 on both is 5");
        Check(ShootingStar.Calculate((1, 1), (2, 1), false, 0, new HitModifiers(-1)) == new ReleaseGain(1, 1, 2), "two relics with a reduction: each hit clamps at zero");
        Check(ShootingStar.IsBoss(2) && ShootingStar.IsBoss(10) && !ShootingStar.IsBoss(11) && !ShootingStar.IsBoss(0), "boss monster types");
    }

    private static void CheckDice()
    {
        RuntimeObject Numbers(params int[] values) => RuntimeObject.List(values.Select(value => RuntimeObject.Number(value)).ToArray());
        RuntimeObject Buff(int id, int stacks = 1, int delay = 0) => RuntimeObject.Node(
            ("BuffId", RuntimeObject.Number(id)), ("Progress", RuntimeObject.Number(stacks)),
            ("DelayRound", RuntimeObject.Number(delay)), ("KeepRound", RuntimeObject.Number(1)));
        RuntimeObject Actor(int[] passives, params RuntimeObject[] buffs) => RuntimeObject.Node(
            ("player", RuntimeObject.Node(("GetBattlePassiveSkillId", Numbers(passives)))),
            ("buffContainer", RuntimeObject.Node(("GetShowBuffs", RuntimeObject.Node(
                ("Item1", RuntimeObject.List(buffs)), ("Item2", RuntimeObject.List()))))));
        void Check(bool value, string message) { if (!value) throw new Exception("Public dice: " + message); }
        var configs = new Dictionary<int, RuntimeObject>();
        void Catalog(int id, int buff, params int[] values) => configs[id] = RuntimeObject.Node(
            ("Params", Numbers(values)), ("BuffId", Numbers(buff)));
        RuntimeObject.Tables["get_Skill"] = RuntimeObject.Node(("InfoDict", new RuntimeObject { Scalar = configs }));
        try
        {
            Catalog(104011, 10401101, 4,4,-2,21014,400,21015,300,21016,300);
            // The 2026-11-12 tables list the standard 20004 (闪身) icon after the skill's own buff.
            configs[104011].Members["BuffId"] = Numbers(10401101, 20004);
            Catalog(106311, 10631101, 6,1,-1,1);
            Catalog(12501, 1250101, 3);
            var ordinary = Actor(Array.Empty<int>());
            var fixedDodge = PublicCombatEffects.Read(Actor(new[] {104011}), "dice", ordinary)!.Value;
            Check(fixedDodge.DodgeDice == DiceFaces.Range(4,4), "selected public passive fixes dodge, not defense");
            var advice = CombatAdvisor.Calculate(new(10,6,3,0) { Modifiers = fixedDodge });
            Check(advice.Recommendation == RecommendedAction.Dodge && advice.Dodge.ExpectedDamage == 0, "fixed-4 reproduction corrected");
            Check(VisibleCombatAdvisor.Calculate(new(9,10,3,3,3,0,0,true) { Modifiers = fixedDodge })?.Recommendation == RecommendedAction.Dodge, "choice UI shares fixed dodge");
            // What an attack adds before its fight opens (OnAttack). The figures are those of replays and logs of 2026-09 to 12. Marks, 치유,
            // Starlight and 증거 are property effects (Item2), as the game lists them: read as buffs, 증거 never counted up to 2026.12.7-dev.18.
            RuntimeObject Side(int type, int[] skills, int hp, int max, int coins, int[] held, (int Id, int Count)[] properties, params RuntimeObject[] buffs) => RuntimeObject.Node(
                ("characterType", RuntimeObject.Number(type)), ("player", RuntimeObject.Node(("GetBattlePassiveSkillId", Numbers(skills)))),
                ("Property", RuntimeObject.Node(("HP", RuntimeObject.Node(("Value", RuntimeObject.Number(hp)))), ("maxHP", RuntimeObject.Number(max)),
                    ("gold", RuntimeObject.Node(("Value", RuntimeObject.Number(coins)))))),
                ("buffContainer", RuntimeObject.Node(("Contain", RuntimeObject.Number(held)), ("GetShowBuffs", RuntimeObject.Node(("Item1", RuntimeObject.List(buffs)),
                    ("Item2", RuntimeObject.List(properties.Select(p => RuntimeObject.Node(("buffId", RuntimeObject.Number(p.Id)), ("property", RuntimeObject.Node(("Value", RuntimeObject.Number(p.Count)))))).ToArray())))))));
            RuntimeObject Fighter(int[] held, int hp = 11, int coins = 0, int[]? skills = null, (int, int)[]? properties = null, params RuntimeObject[] buffs) =>
                Side(1, skills ?? Array.Empty<int>(), hp, 11, coins, held, properties ?? Array.Empty<(int, int)>(), buffs);
            RuntimeObject Monster(int marks = 0, params RuntimeObject[] buffs) => Side(2, Array.Empty<int>(), 9, 9, 0, Array.Empty<int>(), marks > 0 ? new[] { (10006, marks) } : Array.Empty<(int, int)>(), buffs);
            void Gains(RuntimeObject attacker, RuntimeObject target, int attack, int damage, string message)
            {
                var gain = PublicCombatEffects.OnAttack(attacker, target);
                Check(gain == (attack, damage), message + ": " + gain);
            }
            var chips = new Dictionary<int, RuntimeObject>();
            void Chip(int id, int buff, params int[] values) => chips[id] = RuntimeObject.Node(("Params", Numbers(values)), ("BuffId", RuntimeObject.Number(buff)));
            RuntimeObject.Tables["get_Relic"] = RuntimeObject.Node(("InfoDict", new RuntimeObject { Scalar = chips }));
            Chip(50013, 5001301, 1,4,1); Chip(50043, 5004301, 5,20,-6,30); Chip(50044, 5004401, 1,2); Chip(50052, 5005201, 2,1);
            Catalog(106712, 10671201, 1); Catalog(106812, 10681201, 5,1,1); configs[106812].Members["BuffId"] = Numbers(10681201, 10681202);
            Catalog(12712, 1271201, 3,1,12702,10); Catalog(30714, 3071401, 307,3071402,2);
            var evident = Fighter(Array.Empty<int>(), properties: new[] { (10013, 3) });
            Gains(Side(2, new[] {104011, 106712}, 9, 9, 0, Array.Empty<int>(), Array.Empty<(int, int)>()), evident, 3, 0, "교도소장: ATK per 증거 of the target");
            Gains(Side(2, new[] {106812}, 9, 9, 0, Array.Empty<int>(), Array.Empty<(int, int)>()), evident, 3, 0, "간수: ATK per 증거 of the target");
            Gains(Side(2, new[] {104011}, 9, 9, 0, Array.Empty<int>(), Array.Empty<(int, int)>()), evident, 0, 0, "another monster");
            Gains(Fighter(Array.Empty<int>()), Monster(3), 0, 0, "a hero without such an effect");
            Check(PublicCombatEffects.OnAttack(null, evident) == default && PublicCombatEffects.OnAttack(evident, null) == default, "nobody adds nothing");
            var cured = new[] { (10004, 5) };
            Gains(Fighter(new[] { 5001001 }, properties: cured), Monster(), 5, 0, "커터칼 at full HP");
            Gains(Fighter(new[] { 5001001, 5001101 }, properties: cured), Monster(), 10, 0, "both 커터칼");
            Gains(Fighter(new[] { 5001001 }, hp: 10, properties: cured), Monster(), 0, 0, "커터칼 below full HP");
            Gains(Fighter(new[] { 5001301 }, properties: new[] { (10005, 10) }), Monster(), 2, 0, "손전등: +1 per four Starlight");
            Gains(Fighter(new[] { 5004301 }, coins: 43), Monster(), 13, 0, "스타 코인 해머: 30 % of 43 coins");
            foreach (var (coins, atk) in new[] { (28, 9), (30, 9), (32, 10) })
                Gains(Fighter(new[] { 5004301 }, coins: coins), Monster(), atk, 0, "스타 코인 해머 rounds up at " + coins);
            Gains(Fighter(new[] { 5004301 }, coins: 20), Monster(), 0, 0, "스타 코인 해머 needs more than 20 coins");
            Gains(Fighter(new[] { 5005201 }), Monster(), 0, 1, "표준 조준경 marks an unmarked target");
            Gains(Fighter(new[] { 5005201 }), Monster(2), 0, 0, "a marked target takes no more from another mark");
            Gains(Fighter(new[] { 5004401 }), Monster(4), 10, 0, "이글 아이 조준경 counts its own mark");
            Gains(Fighter(new[] { 5004401, 5005201 }), Monster(), 4, 1, "both marks count for 이글 아이 조준경");
            Gains(Fighter(new[] { 5005201 }, skills: new[] { 12712 }), Monster(), 3, 1, "127 against the mark it just set");
            Gains(Fighter(Array.Empty<int>(), skills: new[] { 12712 }), Monster(), 0, 0, "127 against an unmarked monster");
            Gains(Fighter(new[] { 1270202 }, skills: new[] { 12712 }), Monster(1), 4, 0, "127 out of 은신");
            Gains(Fighter(Array.Empty<int>(), skills: new[] { 30713, 30714, 30715 }), Monster(0, Buff(3071402, 0)), 2, 0, "히로 against 올바르지 않음");
            Gains(Fighter(Array.Empty<int>(), skills: new[] { 30714 }), Monster(), 0, 0, "히로 against another monster");
            Catalog(106712, 10671201, 1, 1); Chip(50043, 5004301, 5,20,-6);
            Gains(Side(2, new[] {106712}, 9, 9, 0, Array.Empty<int>(), Array.Empty<(int, int)>()), evident, 0, 0, "a changed skill table");
            Gains(Fighter(new[] { 5004301 }, coins: 43), Monster(), 0, 0, "a changed chip table");
            RuntimeObject.Tables.Remove("get_Relic");
            // Moses's 정밀 기술 (1251201, STRSkill 12512 Params [3, 2, 1]): the dodge die is always above the stack count.
            Catalog(12512, 1251201, 3,2,1);
            var precise = PublicCombatEffects.Read(Actor(Array.Empty<int>(), Buff(1251201, 2)), "dice", ordinary)!.Value;
            Check(precise.DodgeDice == DiceFaces.Range(3,6) && precise.DefenseDice == default && precise.PreRollDiceKnown, "two stacks: dodge 3..6, defense unchanged");
            Check(PublicCombatEffects.Read(Actor(Array.Empty<int>(), Buff(1251201, 0)), "dice", ordinary)!.Value.DodgeDice == default, "no stacks, ordinary dodge");
            Check(PublicCombatEffects.Read(Actor(Array.Empty<int>(), Buff(1251201, 9)), "dice", ordinary)!.Value.DodgeDice == DiceFaces.Range(6,6), "the floor never passes 6");
            Check(PublicCombatEffects.Read(Actor(new[] {104011}, Buff(1251201, 1)), "dice", ordinary)!.Value.DiceUnsupported, "a fixed dodge face and the floor are not combined");
            Check(CombatAdvisor.Calculate(new(5,9,2,0) { Modifiers = precise }).Dodge.ExpectedDamage == 0
                && CombatAdvisor.Calculate(new(5,9,2,0) { Modifiers = precise }).Recommendation == RecommendedAction.Dodge, "a floor above the attack die is a certain escape");
            Check(Math.Abs(CombatAdvisor.Calculate(new(5,9,4,0) { Modifiers = precise }).Dodge.KnockoutChance - .5) < 1e-9, "faces 3..6 against a 4: two of four escape");
            // Chips without an icon (50057, 50059, 50024): faces, even odds and no counterattack, only for a player who holds them.
            var relics = new Dictionary<int, RuntimeObject>();
            void Relic(int id, int buff, params int[] values) => relics[id] = RuntimeObject.Node(("Params", Numbers(values)), ("BuffId", RuntimeObject.Number(buff)));
            RuntimeObject.Tables["get_Relic"] = RuntimeObject.Node(("InfoDict", new RuntimeObject { Scalar = relics }));
            Relic(50057, 5005701, 1,50,6,50); Relic(50059, 5005901, 6); Relic(50024, 5002401, 50,8,1060102);
            RuntimeObject Holder(int hp, int[] held, int type = 1)
            {
                var actor = Actor(Array.Empty<int>());
                actor.Members["characterType"] = RuntimeObject.Number(type);
                actor.Members["buffContainer"].Members["Contain"] = new() { Scalar = held };
                actor.Members["Property"] = RuntimeObject.Node(("HP", RuntimeObject.Node(("Value", RuntimeObject.Number(hp)))), ("maxHP", RuntimeObject.Number(11)));
                return actor;
            }
            var ends = new DiceFaces(66);
            HitModifiers Chips(RuntimeObject target, RuntimeObject from) => PublicCombatEffects.Read(target, "dice", from)!.Value;
            Check(Chips(ordinary, Holder(10, new[] { 5005701 })) is { NoCounter: false, PreRollDiceKnown: true } two && two.AttackDice == ends && two.DefenseDice == default, "an attacker's dice of 1 and 6");
            Check(Chips(Holder(10, new[] { 5005701 }), ordinary) is { PreRollDiceKnown: true } own && own.DefenseDice == ends && own.DodgeDice == ends && own.AttackDice == default, "a defender's dice of 1 and 6");
            Check(Math.Abs(CardAdvisor.BeforeRoll(8, 3, 0, false, Chips(ordinary, Holder(10, new[] { 5005701 }))).KnockoutChance - 1 / 12d) < 1e-9, "half the time a 6");
            Check(Chips(ordinary, Holder(10, new[] { 5005901 })) is { NoCounter: true } six && six.AttackDice == DiceFaces.Range(6,6), "always 6, not counterattacked");
            Check(Chips(ordinary, Holder(10, new[] { 5005901, 5005701 })).AttackUnsupported, "the two dice chips together are not combined");
            Check(Chips(Holder(10, new[] { 5005901 }), ordinary) is { NoCounter: false } defending && defending.DefenseDice == default, "always 6 is for the attack die alone");
            Check(Chips(ordinary, Holder(5, new[] { 5002401 })).NoCounter && !Chips(ordinary, Holder(6, new[] { 5002401 })).NoCounter, "Adrenaline at half the HP");
            Check(!Chips(ordinary, Holder(5, new[] { 5002401, 5005901 }, type: 2)).NoCounter, "monsters hold no chips");
            var clash = Holder(10, new[] { 5005701 }); clash.Members["player"].Members["GetBattlePassiveSkillId"] = Numbers(104011);
            Check(Chips(clash, ordinary).DiceUnsupported, "two rules on the same dice are not combined");
            Relic(50057, 5005701, 1,40,6,50);
            Check(Chips(ordinary, Holder(10, new[] { 5005701 })).AttackUnsupported, "uneven weights are not modeled");
            Catalog(12512, 1251201, 3,2);
            Check(PublicCombatEffects.Read(Actor(Array.Empty<int>(), Buff(1251201, 1)), "dice", ordinary)!.Value.DiceUnsupported, "a changed 12512 schema is unsupported");
            var source = Actor(new[] {106311});
            var fixedAttack = PublicCombatEffects.Read(ordinary, "dice", source)!.Value;
            Check(fixedAttack.AttackDice == DiceFaces.Range(6,6), "no Mind fixes attack to live face");
            var ranged = PublicCombatEffects.Read(Actor(Array.Empty<int>(), Buff(10012)), "dice", source)!.Value;
            Check(ranged.AttackDice == DiceFaces.Range(3,6), "active public Mind allows 3..6");
            Check(PublicCombatEffects.Read(Actor(Array.Empty<int>(), Buff(10012,0), Buff(10012,1,1)), "dice", source)!.Value.AttackDice == fixedAttack.AttackDice, "zero/delayed Mind does not activate");
            var capped = PublicCombatEffects.Read(Actor(Array.Empty<int>(), Buff(1250101)), "dice", ordinary)!.Value;
            Check(capped.DefenseDice == DiceFaces.Range(1,3) && capped.DodgeDice == default, "vulnerability caps defense, not dodge");
            Check(capped.DefenseDistributionUnknown && ranged.AttackDistributionUnknown, "support does not invent uniform weights");
            Check(CardPlanner.Choose(new(true,10,5,new[]{1d},2,2) { Modifiers = ranged }, new CardBonus?[] { new CardBonus(true,1,1,1) }, 1) == null, "unknown attack weights do not fabricate card percentages");
            var bounded = VisibleCombatAdvisor.Calculate(new(9,10,3,3,3,0,0,true) { Modifiers = capped })!.Value;
            Check(bounded.Defending.Damage == "3~5" && bounded.Recommendation == RecommendedAction.Defend, "unknown defense weights bound damage; a survivable defense is recommended");
            Check(CardKoMinimum.Calculate(new(9,10,5,5,2,2) { Modifiers = ranged }, null, possible:true) != null, "known support keeps KO thresholds despite unknown weights");
            Check(PublicCombatEffects.Read(ordinary, "dice", Actor(Array.Empty<int>(), Buff(1250101)))!.Value.AttackDice == DiceFaces.Range(1,3), "source attack cap");
            var unknown = PublicCombatEffects.Read(ordinary, "dice", Actor(new[] {106311}, Buff(1250101)))!.Value;
            Check(unknown.AttackUnsupported && unknown.Valid && unknown.DiceValid && !unknown.PreRollDiceKnown, "unverified cap/passive precedence not silently combined");
            Check(VisibleCombatAdvisor.Calculate(new(9,10,3,3,3,0,0,true) { Modifiers = unknown }) != null, "a revealed attack die keeps defend/dodge advice despite an unsupported attacker rule");
            Check(CardKoMinimum.Calculate(new(9,10,5,5,2,2) { Modifiers = unknown }, null, 3, possible:true) != null && CardKoMinimum.Calculate(new(9,10,5,5,2,2) { Modifiers = unknown }, null, possible:true) == null,
                "an unsupported attacker rule hides only the pre-roll KO view");
            Check(PublicCombatEffects.Read(Actor(Array.Empty<int>(), Buff(1250201)), "dice", ordinary)!.Value.DiceUnsupported, "a mark whose opponent is unknown is not treated as ordinary");
            // Moses's 약점 (1250201): the marked side's dice are 0 against Moses (character 125) and ordinary against anyone else.
            RuntimeObject Hero(int id, params RuntimeObject[] buffs) => RuntimeObject.Node(
                ("player", RuntimeObject.Node(("GetBattlePassiveSkillId", Numbers()), ("characterConfig", RuntimeObject.Node(("Id", RuntimeObject.Number(id)))))),
                ("buffContainer", RuntimeObject.Node(("GetShowBuffs", RuntimeObject.Node(("Item1", RuntimeObject.List(buffs)), ("Item2", RuntimeObject.List()))))));
            var marked = Hero(1072, Buff(1250201));
            var mosesHits = PublicCombatEffects.Read(marked, "dice", Hero(125))!.Value;
            Check(mosesHits.DefenseDice.ZeroOnly && mosesHits.DodgeDice.ZeroOnly && mosesHits.AttackDice == default && mosesHits.DiceValid && mosesHits.PreRollDiceKnown,
                "a marked defender's defense and dodge dice are 0 against Moses");
            var markedHits = PublicCombatEffects.Read(Hero(125), "dice", marked)!.Value;
            Check(markedHits.AttackDice.ZeroOnly && markedHits.DefenseDice == default && markedHits.PreRollDiceKnown, "a marked attacker's die is 0 against Moses");
            var otherHits = PublicCombatEffects.Read(marked, "dice", Hero(102))!.Value;
            Check(otherHits.DefenseDice == default && otherHits.DodgeDice == default && otherHits.PreRollDiceKnown && !otherHits.DiceUnsupported, "the mark changes nothing against another hero");
            Check(PublicCombatEffects.Read(Hero(1072, Buff(1250201), Buff(1250101)), "dice", Hero(125))!.Value.DefenseDice.ZeroOnly, "a 0 die stays 0 under the max-3 cap");
            // Logged 2026-11-08, fight 6: Moses ATK 5 + die 6 = 11 against the marked monster's DEF 2 + die 0, STR mark +1: 10.
            Check(CombatAdvisor.Calculate(new(28, 11, 6, 2) { Modifiers = mosesHits with { Bonus = 1 } }).Defend.ExpectedDamage == 10, "fight 6: a 0 defense die adds nothing");
            Check(CombatAdvisor.Calculate(new(9, 9, 2, 2) { Modifiers = mosesHits }).Dodge.KnockoutChance == 1, "a 0 dodge die never escapes");
            // Fights 5 and 23: the marked monster's shown attack die was 0 and Moses's dodge (4, 5) escaped.
            Check(CombatAdvisor.FinalDamage(8, 5, 4, true, 0, markedHits) == 0 && CombatAdvisor.FinalDamage(8, 5, 1, false, 0, markedHits) == 4, "a 0 attack die is a real roll");
            Check(CombatAdvisor.Calculate(new(8, 5, 0, 1) { Modifiers = markedHits }).Dodge.ExpectedDamage == 0, "every dodge face beats a 0 attack die");
            Check(VisibleCombatAdvisor.Calculate(new(4, 8, 5, 5, 0, 1, 1, true) { Modifiers = markedHits }) != null && VisibleCombatAdvisor.Calculate(new(4, 8, 5, 5, 0, 1, 1, true)) == null,
                "a shown 0 is a revealed die only for a 0-only attacker");
            var zeroDefense = new PreRollCombat(4, 8, 5, 5, 2, 2) { Modifiers = mosesHits };
            var zeroPair = CardKoMinimum.Calculate(zeroDefense, null)!.Value;
            // HP 8, ATK 5 + die against DEF 2 + 0: 3 + die, so a 5 or 6 is a certain KO.
            Check(zeroPair == new KoPair(5, CardKoMinimum.ZeroRow) && CardDiceLayout.Status(zeroPair, CardKoMinimum.OutcomeRange(zeroDefense, null), 8) == ""
                && CardDiceLayout.View(zeroPair, "", false, false, zeroDefense.Modifiers) is { DefenseFaces: 1, DefenseLit: 1, AttackFaces: CardDiceLayout.AllFaces, AttackLit: 0b1100000 },
                "KO against a 0 defense die needs only the attack die, and the defense row is one lit 0");
            // HP 3, ATK 5 + 0 against DEF 1 + die: 4 - die (at least 1), so Moses survives from a 2.
            var zeroAttack = new PreRollCombat(4, 3, 5, 5, 1, 1) { Modifiers = markedHits };
            var zeroSurvival = CardKoMinimum.Survival(zeroAttack, null)!.Value;
            Check(zeroSurvival == new KoPair(0, 2) && CardDiceLayout.Status(zeroSurvival, CardKoMinimum.OutcomeRange(zeroAttack, null), 3, true) == ""
                && CardDiceLayout.View(zeroSurvival, "", false, true, markedHits) is { AttackFaces: 1, AttackLit: 1, DefenseLit: 0b1111100 },
                "survival against a 0 attack die needs only the defense die, and the attack row is one lit 0");
            Check(CardKoMinimum.RevealedDie(1, true, 0, true) && !CardKoMinimum.RevealedDie(1, true, 0) && DiceFaces.Range(0, 0).Valid && !default(DiceFaces).Contains(0),
                "a shown 0 counts as revealed only for a 0-only attacker; ordinary dice never include 0");
            var uncounted = PublicCombatEffects.Read(Actor(Array.Empty<int>(), Buff(10007), Buff(2102101), Buff(9999901, 1, 2)), "dice",
                Actor(Array.Empty<int>(), Buff(2002001)))!.Value;
            Check(uncounted.Unknown == new UnknownEffects(2002001, 2102101, Count: 2) && uncounted.Bonus == 0,
                "uncounted shown buffs on both combatants are listed, delayed ones skipped, none turned into damage");
            Check(PublicCombatEffects.Read(Actor(Array.Empty<int>(), Buff(10007), Buff(1250101)), "dice", ordinary)!.Value.Unknown.Count == 0,
                "audited neutral and modeled buffs are counted");
            Check(PublicCombatEffects.Read(Actor(Array.Empty<int>(), Buff(10711102, 2), Buff(10711103), Buff(10721101, 3), Buff(10741101), Buff(5008702), Buff(8000101), Buff(3081104)), "dice", ordinary)!.Value.Unknown.Count == 0,
                "2026-10 stat, movement and card buffs are audited neutral");
            Check(CombatAdvisor.FinalDamage(10,7,4,false,0,unknown) == 3, "observed final totals remain calculable without dice distribution");
            Check(CardPlanner.Choose(new(true,10,5,new[]{1d},2,2) { Modifiers = unknown }, new CardBonus?[] { new CardBonus(true,1,1,1) }, 1) == null, "unsupported card calculation withheld");
            Check(EncounterAdvisor.Calculate(new(9,10,5,2,10,5,2,false) { EnemyModifiers = unknown }) == null, "unsupported encounter cannot throw");
            foreach (var faces in new[] {default(DiceFaces), DiceFaces.Range(3,6), DiceFaces.Range(6,6), DiceFaces.Range(1,3)})
            foreach (var defense in new[] {default(DiceFaces), DiceFaces.Range(1,3)})
            foreach (var hp in new[] {1,3,10})
            {
                var input = new PreRollCombat(9,hp,4,4,2,2) { Modifiers = new() { AttackDice=faces, DefenseDice=defense } };
                var pair = CardKoMinimum.Calculate(input,null,possible:true)!.Value;
                var survival = CardKoMinimum.Survival(input,null,possible:true)!.Value;
                Check(pair.DefenseDie == 0 || faces.Contains(pair.AttackDie) && defense.Contains(pair.DefenseDie), "KO pair achievable");
                Check(survival.DefenseDie == 0 || faces.Contains(survival.AttackDie) && defense.Contains(survival.DefenseDie), "survival pair achievable");
                var values = new List<long>();
                for (var a=1;a<=6;a++) for(var d=1;d<=6;d++)
                    if(faces.Contains(a) && defense.Contains(d)) values.Add(CardKoMinimum.DamageRange(input,null,a,d)!.Value.Min);
                Check(CardKoMinimum.OutcomeRange(input,null) == (values.Min(),values.Max()), "all-outcome bounds use allowed faces");
            }
            Catalog(104011,10401101,4,5,-2,21014,400,21015,300,21016,300);
            configs[104011].Members["BuffId"] = Numbers(10401101, 20004);
            Check(PublicCombatEffects.Read(Actor(new[] {104011}), "dice", ordinary)!.Value.DodgeDice == DiceFaces.Range(5,5), "live dodge parameter, no cached face");
            Catalog(104011,999,4,4,-2,21014,400,21015,300,21016,300);
            configs[104011].Members["BuffId"] = Numbers(999, 20004);
            Check(PublicCombatEffects.Read(Actor(new[] {104011}), "dice", ordinary)!.Value.DiceUnsupported, "changed schema association unsupported");
            Catalog(104011,10401101,4,4,-2,21014,400,21015,300,21016,300);
            Check(PublicCombatEffects.Read(Actor(new[] {104011}), "dice", ordinary)!.Value.DiceUnsupported, "the single-buff schema before 2026-11-12 is not this table");
            Console.WriteLine("Public dice: fixed dodge/attack, Mind, caps, allowed KO/survival faces, unknown precedence and final-result independence passed (native substitute).");
        }
        finally { RuntimeObject.Tables.Clear(); }
    }

    private static void CheckBuffs()
    {
        RuntimeObject Numbers(params int[] values) => RuntimeObject.List(values.Select(value => RuntimeObject.Number(value)).ToArray());
        RuntimeObject Buff(int id, int stacks = 0, int delay = 0) => RuntimeObject.Node(
            ("BuffId", RuntimeObject.Number(id)), ("Progress", RuntimeObject.Number(stacks)),
            ("KeepRound", RuntimeObject.Number(1)), ("DelayRound", RuntimeObject.Number(delay)));
        HitModifiers? Read(params RuntimeObject[] buffs) => PublicCombatEffects.Read(RuntimeObject.Node(
            ("buffContainer", RuntimeObject.Node(("GetShowBuffs", RuntimeObject.Node(
                ("Item1", RuntimeObject.List(buffs)), ("Item2", RuntimeObject.List())))))), "test.buff", null);
        HitModifiers? ReadFrom(int? sourceId, params RuntimeObject[] buffs) => PublicCombatEffects.Read(RuntimeObject.Node(
            ("buffContainer", RuntimeObject.Node(("GetShowBuffs", RuntimeObject.Node(
                ("Item1", RuntimeObject.List(buffs)), ("Item2", RuntimeObject.List())))))), "test.source",
            sourceId == null ? null : RuntimeObject.Node(("player", RuntimeObject.Node(
                ("characterConfig", RuntimeObject.Node(("Id", RuntimeObject.Number(sourceId.Value))))))));
        void Check(bool condition, string message) { if (!condition) throw new Exception("Public effects: " + message); }
        void Catalog(string kind, int id, int buff, params int[] numbers)
        {
            if (!RuntimeObject.Tables.TryGetValue("get_" + kind, out var catalog))
                RuntimeObject.Tables["get_" + kind] = catalog = RuntimeObject.Node(
                    ("InfoDict", new RuntimeObject { Scalar = new Dictionary<int, RuntimeObject>() }));
            var map = (Dictionary<int, RuntimeObject>)catalog.Get("InfoDict")!.Scalar!;
            map[id] = RuntimeObject.Node(("Params", Numbers(numbers)),
                (kind is "Skill" or "Relic" ? "BuffId" : "BuffIds",
                    kind == "Relic" ? RuntimeObject.Number(buff) : Numbers(buff)));
        }
        try
        {
            // Fixtures checked against current original INT configuration and STRBuff.
            Catalog("Skill", 10712, 1071101, -99);
            Catalog("Skill", 10711, 1071102, -3);
            Catalog("Skill", 102611, 10261101, -2, 2, 20);
            Catalog("Skill", 105312, 10531201, 6, 1, -1);
            Catalog("Skill", 11011, 1101101, 2, 1);
            Catalog("Destiny", 40003, 4000301, -2);
            Catalog("Destiny", 40004, 4000401, 2);
            Catalog("Relic", 50060, 5006001, -2, 2);
            Catalog("Card", 20008, 2000801, 10, 1, 3, 1);
            Catalog("Skill", 106713, 10671302, 8, 4, 2, 2, 1, 2, 220, 3, 10, 5, -20, 0, -2, -1, 5);
            var skills = (Dictionary<int, RuntimeObject>)RuntimeObject.Tables["get_Skill"].Get("InfoDict")!.Scalar!;
            Catalog("Skill", 12912, 1291202, 3, 12904, 12912, 12922, 1, 0);
            skills[12912].Members["BuffId"] = Numbers(1291201, 1291202);
            var sykes = RuntimeObject.Node(("player", RuntimeObject.Node(
                ("GetBattlePassiveSkillId", Numbers(12912)),
                ("characterConfig", RuntimeObject.Node(("Id", RuntimeObject.Number(129)))))));
            foreach (var oldStacks in new[] { 0, 3 })
            {
                var property = RuntimeObject.Node(("buffId", RuntimeObject.Number(10006)),
                    ("property", RuntimeObject.Node(("Value", RuntimeObject.Number(2)))));
                var target = RuntimeObject.Node(("buffContainer", RuntimeObject.Node(("GetShowBuffs", RuntimeObject.Node(
                    ("Item1", RuntimeObject.List(oldStacks == 0 ? Array.Empty<RuntimeObject>() : new[] { Buff(1291202, oldStacks) })),
                    ("Item2", RuntimeObject.List(property)))))));
                var effect = PublicCombatEffects.Read(target, "replay", sykes)!.Value;
                Check(effect.Bonus == oldStacks + 1 && effect.OnHitBonus == 1, "separate existing and triggered erosion");
                var hp = oldStacks == 0 ? 17 : 105;
                Check(CombatAdvisor.RemainingHp(hp, 7, 5, false, 3, effect) == (oldStacks == 0 ? 13 : 98), "retained mismatches 120/113 replay");
                Check(CombatAdvisor.FinalDamage(hp, 7, 6, true, 3, effect) == 0, "dodge never triggers new erosion");
                Check(CombatAdvisor.HitDamage(2, effect with { Immune = true }, hp) == 0, "immune never triggers erosion");
                Check(CombatAdvisor.HitDamage(2, effect with { Bonus = -99 }, hp) == 0, "zero damage never triggers erosion");
                Check(CombatAdvisor.HitDamage(2, effect with { Cap = 1 }, hp) == 1, "trigger respects damage cap");
                var input = new PreRollCombat(4, hp, 4, 4, 4, 4) { Modifiers = effect };
                Check(CardKoMinimum.DamageRange(input, null, 3, 1) == (3L + oldStacks + 1, 3L + oldStacks + 1), "threshold shares hit modifier");
            }
            skills[106713].Members["BuffId"] = Numbers(10671301, 10671302, 10671303);
            var culprit = Read(Buff(10671302))!.Value;
            Check(culprit == new HitModifiers(2), "culprit is +2 even with zero Progress");
            foreach (var row in new[] { (10,11,8,5), (11,12,10,7), (12,16,22,9) })
                Check(CombatAdvisor.RemainingHp(row.Item1, row.Item2, row.Item3, false, 0, culprit) == row.Item4,
                    "culprit QA/local replay");
            Check(Read(Buff(10671302, 0, 1)) == new HitModifiers(), "delayed culprit excluded");
            skills[106713].Members["Params"] = Numbers(8,4,2,2,1,4,220,3,10,5,-20,0,-2,-1,5);
            Check(Read(Buff(10671302)) == new HitModifiers(4), "culprit reads live magnitude");
            Catalog("Skill", 100312, 10031201, 1);
            RuntimeObject Target(int type) => RuntimeObject.Node(("characterType", RuntimeObject.Number(type)),
                ("buffContainer", RuntimeObject.Node(("GetShowBuffs", RuntimeObject.Node(
                    ("Item1", RuntimeObject.List()), ("Item2", RuntimeObject.List()))))));
            var source = RuntimeObject.Node(("player", RuntimeObject.Node(("GetBattlePassiveSkillId", Numbers(100311,100312)))));
            var spared = PublicCombatEffects.Read(Target(1), "test.spare", source)!.Value;
            Check(spared.MinimumHp == 1, "native source passive preserves hero HP");
            Check(PublicCombatEffects.Read(Target(2), "test.spare", source)!.Value.MinimumHp == 0, "does not spare monsters");
            // Conditional replay: old logs lack source IDs, so these are compatible with
            // 100312, not proof it caused the five observed HP=1 results.
            foreach (var row in new[] { (4,9,0), (5,9,4), (5,9,3), (7,9,2), (9,13,2) })
                Check(CombatAdvisor.RemainingHp(row.Item1, row.Item2, row.Item3, false, 0, spared) == 1, "spared conditional replay");
            Check(CombatAdvisor.FinalDamage(1, 99, 0, false, 0, spared) == 0, "no healing at HP floor");
            Check(CombatAdvisor.Calculate(new(4,99,6,0) { Modifiers = spared }).Dodge.KnockoutChance == 0, "failed dodge respects floor");
            Check(CardAdvisor.BeforeRoll(4,99,0,false,spared).KnockoutChance == 0, "card path respects floor");
            Check(CardKoMinimum.Calculate(new(9,4,99,99,0,0) { Modifiers = spared }, null) == new KoPair(0,0), "KO threshold respects floor");
            Check(CardKoMinimum.Survival(new(9,4,99,99,0,0) { Modifiers = spared }, null) == new KoPair(6,1), "survival respects floor");
            Check(EncounterAdvisor.Calculate(new(9,4,9,0,10,99,99,true) { Modifiers = spared })!.Value.SelfKoMax == 0, "encounter respects floor");
            foreach (var hp in new[] { 1, 4, 12 })
            foreach (var bonus in new[] { -99, 0, 2 })
            for (var a = 1; a <= 6; a++)
            for (var d = 1; d <= 6; d++)
            {
                var effect = spared with { Bonus = bonus };
                var expected = Math.Min(hp - 1, Math.Max(0, Math.Max(1, 8 + a - 2 - d) + bonus));
                Check(CombatAdvisor.FinalDamage(hp, 8+a, 2+d, false, a, effect) == expected, "floor all defended dice");
                var escaped = d > a || a == 6 && d == 6;
                expected = escaped ? 0 : Math.Min(hp - 1, Math.Max(0, 8+a+bonus));
                Check(CombatAdvisor.FinalDamage(hp, 8+a, d, true, a, effect) == expected, "floor all dodge dice");
            }
            Console.WriteLine("QA/local replay: 9 confirmed outcomes, 5 conditional HP-floor outcomes, 648 floor/dodge checks passed.");
            // Nancy's 防火墙 (1201302): -1 only from a monster beyond two panels, by the game's CheckDistance.
            RuntimeObject Actor(int type, int? land, params RuntimeObject[] buffs) => RuntimeObject.Node(("characterType", RuntimeObject.Number(type)),
                ("CharacterInst", land == null ? RuntimeObject.Node() : RuntimeObject.Node(("standLand", RuntimeObject.Node(("Id", RuntimeObject.Number(land.Value)))))),
                ("buffContainer", RuntimeObject.Node(("GetShowBuffs", RuntimeObject.Node(("Item1", RuntimeObject.List(buffs)), ("Item2", RuntimeObject.List()))))));
            RuntimeObject.Tables["_inst"] = RuntimeObject.Node(("CheckDistance", RuntimeObject.Number(false)));
            var nancy = Actor(1, 7, Buff(1201302));
            Check(PublicCombatEffects.Read(nancy, "test.firewall", Actor(2, 30))!.Value.Bonus == -1, "firewall -1 from a far monster");
            Check(PublicCombatEffects.Read(nancy, "test.firewall", Actor(2, 7)) == new HitModifiers(), "firewall same land unchanged");
            Check(PublicCombatEffects.Read(nancy, "test.firewall", Actor(1, 30)) == new HitModifiers(), "firewall ignores players");
            var unread = PublicCombatEffects.Read(nancy, "test.firewall", Actor(2, null))!.Value;
            Check(unread.Bonus == 0 && unread.Unknown.Count == 1 && unread.Unknown.First == 1201302, "firewall without lands stays not counted");
            Check(PublicCombatEffects.Read(Actor(2, 30), "test.firewall", nancy) == new HitModifiers(), "firewall on the attacker changes nothing");
            RuntimeObject.Tables["_inst"] = RuntimeObject.Node(("CheckDistance", RuntimeObject.Number(true)));
            Check(PublicCombatEffects.Read(nancy, "test.firewall", Actor(2, 30)) == new HitModifiers(), "firewall within two panels unchanged");
            // 셰리's passive 30613: -1 for 한나 (305) within the Skill table's 4 panels of a standing 셰리 (306), after the minimum 1.
            RuntimeObject Hero(int id, int? land, int hp = 10, params int[] passives)
            {
                var hero = Actor(1, land);
                hero.Members["player"] = RuntimeObject.Node(("characterConfig", RuntimeObject.Node(("Id", RuntimeObject.Number(id)))),
                    ("GetBattlePassiveSkillId", RuntimeObject.List(passives.Select(passive => RuntimeObject.Number(passive)).ToArray())));
                hero.Members["Property"] = RuntimeObject.Node(("HP", RuntimeObject.Node(("Value", RuntimeObject.Number(hp)))));
                return hero;
            }
            void Skill30613(params int[] values) => RuntimeObject.Tables["get_Skill"] = RuntimeObject.Node(("InfoDict", new RuntimeObject { Scalar = new Dictionary<int, RuntimeObject> {
                [30613] = RuntimeObject.Node(("Params", RuntimeObject.List(values.Select(value => RuntimeObject.Number(value)).ToArray())), ("BuffId", RuntimeObject.List(RuntimeObject.Number(3061301)))) } }));
            HitModifiers? Guarded(RuntimeObject? sherry, bool near, RuntimeObject? target = null, RuntimeObject? source = null)
            {
                var battle = RuntimeObject.Node();
                if (sherry != null) battle.Members["GetPlayerDataByHeroId"] = sherry;
                RuntimeObject.Tables["_inst"] = RuntimeObject.Node(("CheckDistance", RuntimeObject.Number(near)), ("battle", battle));
                return PublicCombatEffects.Read(target ?? Hero(305, 7), "test.sherry", source ?? Actor(2, 7));
            }
            var table = RuntimeObject.Tables.GetValueOrDefault("get_Skill");
            Skill30613(305, 4, -1, 308, 3061201, 2);
            RuntimeObject Sherry(int? land = 30, int hp = 10) => Hero(306, land, hp, 30612, 30613);
            var guarded = Guarded(Sherry(), true)!.Value;
            Check(guarded.Bonus == -1 && guarded.Unknown.Count == 0, "한나 near 셰리 takes 1 less");
            Check(CombatAdvisor.FinalDamage(9, 8, 8, false, 3, guarded) == 0 && CombatAdvisor.FinalDamage(9, 8, 8, false, 3, default) == 1, "the logged hit: ATK 8 against DEF 8 does 0");
            Check(Guarded(Sherry(), false) == new HitModifiers(), "셰리 out of range changes nothing");
            Check(Guarded(Sherry(7), false)!.Value.Bonus == -1, "the same land is in range");
            Check(Guarded(null, true) == new HitModifiers(), "no 셰리 in the match");
            Check(Guarded(Hero(306, 30, 10, 30612), true) == new HitModifiers(), "셰리 without the passive");
            Check(Guarded(Sherry(hp: 0), true) == new HitModifiers(), "a KO'd 셰리 does not count");
            Check(Guarded(Sherry(null), true) == new HitModifiers() && Guarded(Sherry(), true, Hero(305, null)) == new HitModifiers(), "an unreadable land does not count");
            Check(Guarded(Sherry(), true, Hero(307, 7)) == new HitModifiers() && Guarded(Sherry(), true, Actor(2, 7), Hero(305, 7)) == new HitModifiers(), "only 한나, and only when she takes the hit");
            // One 셰리 through a match: the kept distance follows her land and her HP.
            var walking = Sherry();
            Check(Guarded(walking, true)!.Value.Bonus == -1 && Guarded(walking, false)!.Value.Bonus == -1, "the distance is kept while nobody moves");
            walking.Members["CharacterInst"] = Sherry(31).Members["CharacterInst"];
            Check(Guarded(walking, false) == new HitModifiers() && Guarded(walking, false, Hero(305, 8)) == new HitModifiers() && Guarded(walking, true, Hero(305, 9))!.Value.Bonus == -1, "a step by either reads it again");
            Thread.Sleep(1100);
            Check(Guarded(walking, false, Hero(305, 9)) == new HitModifiers() && Guarded(walking, false, Hero(305, 9)) == new HitModifiers(), "another fight reads it again on the same lands");
            Check(Guarded(walking, true, Hero(305, 10))!.Value.Bonus == -1, "back in range");
            walking.Members["Property"] = Sherry(hp: 0).Members["Property"];
            Check(Guarded(walking, true, Hero(305, 10)) == new HitModifiers(), "a KO on the spot ends it");
            foreach (var changed in new[] { new[] { 305, 4, -1 }, new[] { 305, 9, -1, 308, 3061201, 2 }, new[] { 305, 4, 1, 308, 3061201, 2 } })
            {
                Skill30613(changed);
                Check(Guarded(Sherry(), true) == null, "a changed table withholds");
                Check(Guarded(Sherry(), true, Hero(307, 7)) == new HitModifiers(), "and only for 한나");
            }
            if (table == null) RuntimeObject.Tables.Remove("get_Skill"); else RuntimeObject.Tables["get_Skill"] = table;
            RuntimeObject.Tables.Remove("_inst");
            foreach (var stacks in new[] { 0, 1, 2, 6 })
            {
                Check(ReadFrom(129, Buff(1291202, stacks)) == new HitModifiers(stacks), "Sykes erosion uses existing stacks");
                Check(ReadFrom(101, Buff(1291202, stacks)) == new HitModifiers(), "unrelated hero excluded");
                Check(ReadFrom(1001, Buff(1291202, stacks)) == new HitModifiers(), "unrelated monster excluded");
                Check(ReadFrom(129, Buff(1291202, stacks, 1)) == new HitModifiers(), "delayed erosion excluded");
            }
            Check(Read(Buff(1291202, 2)) == null, "unknown source must not silently ignore erosion");
            Check(Read(Buff(1291202, 0)) == new HitModifiers(), "zero stacks need no source");
            Check(ReadFrom(0, Buff(1291202, 2)) == null, "invalid source rejected");
            Check(ReadFrom(129, Buff(1291202, -1)) == null, "invalid erosion stacks rejected");
            Check(ReadFrom(129, Buff(1291202, 2), Buff(1291202, 2)) == new HitModifiers(2), "erosion deduplicated");
            Check(ReadFrom(129, Buff(1291202, 2), Buff(5006001, 1)) == new HitModifiers(), "erosion and reduction combine");
            Check(ReadFrom(129, Buff(1291202, 2), Buff(10591101)) == new HitModifiers(2, 1), "erosion respects cap");
            var erosion = ReadFrom(129, Buff(1291202, 2))!.Value;
            Check(CombatAdvisor.FinalDamage(9, 7, 3, false, 4, erosion) == 6, "two stacks add two damage");
            Check(CombatAdvisor.FinalDamage(9, 7, 6, true, 4, erosion) == 0, "successful dodge remains zero");
            var erosionInput = new PreRollCombat(9, 9, 4, 4, 0, 0) { Modifiers = erosion };
            // KO needs attack - defense >= 3: attack 4+ with defense 1 covers 3 faces, attack 5+ with defense 2- covers 4.
            Check(CardKoMinimum.Calculate(erosionInput, null) == new KoPair(5, 2), "erosion reaches KO thresholds (widest pair)");
            Check(CardKoMinimum.Survival(erosionInput, null, 6) == new KoPair(6, 4), "erosion reaches survival thresholds");
            Check(Read(Buff(1071101)) == new HitModifiers(-99) { ShushuShield = true }, "PvE Ren shield identity and reduction");
            Check(Read(Buff(1071101, 0, 1)) == new HitModifiers(), "delayed shield is inactive");
            Check(Read(Buff(1071102)) == new HitModifiers(-3), "skill 10711 shield uses its own catalog value without the Shushu Dodge override");
            Check(Read(Buff(1071101), Buff(4000401)) == new HitModifiers(-97) { ShushuShield = true }, "shield identity survives combined adjustments");
            foreach (var stacks in new[] { 0, 1, 3, 6 })
            {
                Check(Read(Buff(10261101, stacks)) == new HitModifiers(-2 * stacks), "existing scales only");
                Check(Read(Buff(10531201, stacks)) == new HitModifiers(-stacks), "ash stacks");
                Check(Read(Buff(5006001, stacks)) == new HitModifiers(-2 * stacks), "relic scalar association");
            }
            Check(Read(Buff(1101101)) == new HitModifiers(1), "incoming, not healing amount");
            Check(Read(Buff(4000301), Buff(4000401)) == new HitModifiers(), "fortune modifiers cancel");
            Check(Read(Buff(2000801), Buff(10531201, 3), Buff(10591101)) == new HitModifiers(-2, 1), "mixed snapshot");
            Check(Read(Buff(10331101), Buff(4000401)) == new HitModifiers(2), "boss targeting lock does not zero a hit once the boss is attackable");
            Check(Read(Buff(10531201, 3, 1), Buff(10331101, 0, 1)) == new HitModifiers(), "delayed inactive effects");
            Check(Read(Buff(10531201, 3), Buff(10531201, 3)) == new HitModifiers(-3), "deduplicate IDs");
            Check(Read(Buff(2000801), Buff(2000801)) == new HitModifiers(2) && Read(Buff(2000801), Buff(2000801, 0, 1)) == new HitModifiers(1),
                "every active Berserk card adds its own +1");
            Check(Read(Buff(10531201, -1)) == null, "invalid stacks");
            // 2026-12-08 (current INT config): chips, event 30020 and Meal Shield on the one hit; skill 30802 and Dessert
            // Banner on the one dealing it, kept out of a Let Go release.
            Catalog("Relic", 50082, 5008201, 50, 4, 1060102, -1, 5008202);
            Catalog("Relic", 50070, 5007001, 4, 5007002, 1, -1);
            Catalog("Relic", 50075, 5007501, 3, -1, 3, 2, 5007502, 5007503);
            Catalog("Event", 30020, 3002001, 1, -10);
            Catalog("Relic", 50102, 5010201, 1, 20002, 2, 1);
            Catalog("Skill", 30802, 3080101, 3, 2, 1, 2, 2);
            skills[30802].Members["BuffId"] = Numbers(3080101, 3080102);
            foreach (var id in new[] { 5008202, 5007002, 5007502 })
                Check(Read(Buff(id)) == new HitModifiers(-1), "chip damage taken -1");
            Check(Read(Buff(3002001)) == new HitModifiers(-10) && Read(Buff(6020102)) == new HitModifiers(-3), "event -10 and Meal Shield -3");
            Check(Read(Buff(5008202), Buff(5007002)) == new HitModifiers(-2), "two chips add");
            Check(CombatAdvisor.FinalDamage(10, 9, 5, false, 3, new HitModifiers(-1)) == 3
                && CombatAdvisor.FinalDamage(10, 5, 9, false, 3, new HitModifiers(-1)) == 0, "-1 after the minimum 1, as 8000001");
            var plain = Actor(1, null);
            HitModifiers? Dealt(params RuntimeObject[] buffs) => PublicCombatEffects.Read(plain, "test.dealt", Actor(1, null, buffs));
            Check(Dealt(Buff(3080101)) == new HitModifiers() { DealtBonus = 1 }, "skill 30802 damage dealt +1");
            Check(PublicCombatEffects.Read(Actor(1, null, Buff(3080101)), "test.dealt", plain) == new HitModifiers(), "the holder taking a hit gets nothing");
            Check(Dealt(Buff(3080101, 0, 1)) == new HitModifiers(), "delayed source buff inactive");
            foreach (var stacks in new[] { 0, 1, 3 })
                Check(Dealt(Buff(5010201, stacks)) == new HitModifiers() { DealtBonus = stacks }, "Dessert Banner per stack");
            Check(Dealt(Buff(5010201, -1)) == null, "invalid source stacks rejected");
            // Ceremonial Sword: the count is the whole bonus, 1 from the start and 2 after one KO.
            foreach (var stacks in new[] { 1, 2 })
                Check(Dealt(Buff(5010001, stacks)) == new HitModifiers() { DealtBonus = stacks }, "Ceremonial Sword deals its count");
            Check(Dealt(Buff(5010001, 2), Buff(5010201, 1)) == new HitModifiers() { DealtBonus = 3 }, "two chips' damage dealt add");
            Check(PublicCombatEffects.Read(Actor(1, null, Buff(5010001, 2)), "test.dealt", plain) == new HitModifiers(), "a sword holder taking a hit gets nothing");
            // The tags of the Battle Status row: the defender's effects by what it takes, the attacker's by what it deals.
            int Tag(bool attacker, int id, int stacks = 0, int delay = 0, bool property = false) => PublicCombatEffects.Change(attacker, property, id, stacks, delay, plain, plain);
            Check(Tag(false, 8000001) == -2 && Tag(false, 6020102) == -3 && Tag(false, 10006, 3, property: true) == 1 && Tag(true, 5010001, 2) == 2, "tags show what an effect alone changes");
            Check(Tag(true, 8000001) == 0 && Tag(false, 5010001, 2) == 0 && Tag(true, 10006, 3, property: true) == 0, "no tag on the side whose hit it does not change");
            Check(Tag(false, 8000001, delay: 1) == 0 && Tag(false, 10006, 0, property: true) == 0 && Tag(false, 2103201) == 0, "no tag on a delayed effect, an empty mark or a mere ATK buff");
            // Logged hits by a holder, 2026-12-17 to 19 (a marked defender has Bonus 1).
            foreach (var (atk, def, bonus, stacks, server) in new[] { (32, 9, 0, 1, 24), (17, 9, 0, 1, 9), (22, 7, 1, 1, 17), (69, 11, 0, 2, 60), (29, 6, 1, 2, 26), (30, 9, 0, 2, 23) })
                Check(CombatAdvisor.FinalDamage(999, atk, def, false, 3, new HitModifiers(bonus) { DealtBonus = stacks }) == server, "logged Ceremonial Sword hits");
            var cancel = PublicCombatEffects.Read(Actor(1, null, Buff(5008202)), "test.dealt", Actor(1, null, Buff(3080101)))!.Value;
            Check(cancel == new HitModifiers(-1) { DealtBonus = 1 } && CombatAdvisor.FinalDamage(10, 9, 5, false, 3, cancel) == 4, "dealt +1 and taken -1 cancel");
            // The four 2026-12-08 hits by a 3080101 holder (the first defender marked, Bonus 1): server 9, 14, 12 and 49.
            foreach (var (atk, def, bonus, server) in new[] { (12, 5, 1, 9), (17, 4, 0, 14), (15, 4, 0, 12), (49, 1, 0, 49) })
                Check(CombatAdvisor.FinalDamage(99, atk, def, false, 3, new HitModifiers(bonus) { DealtBonus = 1 }) == server, "logged 3080101 hits");
            Check(CombatAdvisor.FinalDamage(99, 9, 4, true, 3, new HitModifiers() { DealtBonus = 1 }) == 0, "a successful dodge stays zero");
            Check(ShootingStar.Calculate((2, 1), null, false, 0, new HitModifiers(1) { DealtBonus = 3 }) == ShootingStar.Calculate((2, 1), null, false, 0, new HitModifiers(1)),
                "a Let Go release takes the monster's incoming modifiers, not the local player's dice-hit damage");
            Catalog("Relic", 50102, 999, 1, 20002, 2, 1);
            Check(Dealt(Buff(5010201, 1)) == null, "wrong source association rejected");
            Catalog("Skill", 105312, 10531201, 6, 1, -4);
            Check(Read(Buff(10531201, 3)) == new HitModifiers(-12), "read live numbers, no cached magnitude");
            Catalog("Skill", 105312, 10531201, 6, 1);
            Check(Read(Buff(10531201, 3)) == null, "changed schema rejected");
            Catalog("Skill", 105312, 999, 6, 1, -1);
            Check(Read(Buff(10531201, 3)) == null, "wrong buff association rejected");
            Catalog("Relic", 50060, 999, -2, 2);
            Check(Read(Buff(5006001, 3)) == null, "wrong relic association rejected");
            RuntimeObject.Tables.Clear();
            Check(Read(Buff(1071101)) == null, "missing catalog rejected");
            Console.WriteLine("Original-config effect reader: stacks, immunity, expiry, live values and schema guards passed.");
        }
        finally { RuntimeObject.Tables.Clear(); }
    }
}
