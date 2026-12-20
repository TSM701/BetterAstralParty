namespace BetterAstralParty;

// Read-only, incremental coverage. Do not interpret arbitrary buff text as executable rules.
internal static class PublicCombatEffects
{
    // Called only after the caller's PvE gate. Ren's PvP -3 must not enter here.
    internal static HitModifiers? Read(RuntimeObject? player, string role, RuntimeObject? source)
    {
        var damageCap = 0;
        var immune = false;
        var shown = player?.Get("buffContainer")?.Call("GetShowBuffs", player, false);
        var buffs = shown?.Field("Item1");
        if (buffs == null) return null;
        var count = buffs.Get<int>("Count");
        if (count is < 0 or > 256) return null;
        var adjustment = 0;
        var mind = false;
        var precision = 0;
        var applied = new HashSet<int>();
        var evidence = Plugin.Diagnostics.IsRecording ? new List<string>(count) : null;
        var unknown = new SortedSet<int>();
        // Marks are public property effects (Item2), not ordinary buffs (Item1).
        // Read the same filtered list as BattleStatusUi; never inspect hidden effects.
        var properties = shown!.Field("Item2");
        if (properties == null) return null;
        var propertyCount = properties.Get<int>("Count");
        if (propertyCount is < 0 or > 256) return null;
        for (var i = 0; i < propertyCount; i++)
        {
            var property = properties.Call("get_Item", i)!;
            var id = property.Field("buffId")!.Value<int>();
            if (!CombatBuffAudit.Counted(id)) unknown.Add(id);
            // Every property's public stacks go to the evidence so combat-audit can tell when one (e.g. 10009) fires.
            if (id != 10006) { evidence?.Add($"property:{id}:{property.Field("property")!.Get<int>("Value")}"); continue; }
            var stacks = property.Field("property")!.Get<int>("Value");
            if (stacks is < 0 or > 100) return null;
            if (!applied.Add(id)) continue;
            // STRBuff 10006 says +1 while marked, not +1 per layer.
            adjustment = checked(adjustment + (stacks > 0 ? 1 : 0));
            evidence?.Add($"property:{id}:{stacks}");
        }
        for (var i = 0; i < count; i++)
        {
            var buff = buffs.Call("get_Item", i)!;
            var id = buff.Get<int>("BuffId");
            var delay = buff.Get<int>("DelayRound");
            evidence?.Add($"{id}:{buff.Get<int>("Progress")}:{buff.Get<int>("KeepRound")}:delay={delay}");
            if (delay > 0) continue;
            if (!CombatBuffAudit.Counted(id)) unknown.Add(id);
            // Progress is the public icon count. Only known per-stack rules multiply it.
            var stacks = buff.Get<int>("Progress");
            if (stacks is < 0 or > 10000) return null;
            if (id == 10012 && stacks > 0) mind = true;
            if (id == 1251201) precision = Math.Max(precision, stacks);
            // A stacking buff is one icon with a count. Card 20008 (Berserk) makes a new buff each time it is played, and
            // each adds: 2026-11-06, a hero with two shown took 8 from ATK 14 against DEF 8.
            if (!applied.Add(id) && id != 2000801) continue;
            var firewall = 0;
            if (id == 1201302)
            {
                // STRBuff 1201302 (Nancy's 防火墙): ATK +2 and DEF +2, already in the native totals, and "damage taken from
                // monsters more than two panels away -1". Lands that cannot be read keep it not counted.
                if (FarMonster(player, source) is not { } far) { unknown.Add(id); continue; }
                firewall = far ? -1 : 0;
            }
            int? value = id switch
            {
                1201302 => firewall,
                2000801 => Parameter("Card", 20008, 3, 4, id),
                1071101 => Parameter("Skill", 10712, 0, 1, id),
                // Skill 10711's -3 shield got its own buff in the 2026-10 tables; not the Shushu shield (no Dodge override).
                1071102 => Parameter("Skill", 10711, 0, 1, id),
                1140101 => Parameter("Skill", 11401, 0, 4, id),
                1140102 => Parameter("Skill", 11402, 0, 3, id),
                1261101 => Parameter("Skill", 12611, 0, 2, id) * stacks,
                10551101 => Parameter("Skill", 105511, 0, 1, id) * stacks,
                10141101 => Parameter("Skill", 101411, 0, 1, id) * stacks,
                // Existing public stacks only: never grant the stack earned by this hit.
                10261101 => Parameter("Skill", 102611, 0, 3, id) * stacks,
                10531201 => Parameter("Skill", 105312, 2, 3, id) * stacks,
                1101101 => Parameter("Skill", 11011, 1, 2, id),
                4000301 => Parameter("Destiny", 40003, 0, 1, id),
                4000401 => Parameter("Destiny", 40004, 0, 1, id),
                5006001 => Parameter("Relic", 50060, 0, 2, id) * stacks,
                1291202 => ErosionBonus(source, stacks),
                10671302 => Parameter("Skill", 106713, 5, 15, id, 3),
                10331101 or 10591101 => 0,
                // Sword in the Stone's Holy Sword's Protection (STRBuild 300002: "ATK +2 and damage taken -2 for 1 round",
                // the ATK already in the native total). No table holds the 2. 2026-11-15: a held one took 0 where the
                // model said 1 and 2, and 5 hits by a holder matched without it.
                8000001 => -2,
                // Chips whose shown buff is their condition met (STRRelic; any ATK is in the native totals): 숫돌 50082 "HP at
                // most 50 %: ATK +4, damage taken -1", 거대한 징 50070 "after an active skill, everyone within 4 panels: ATK +1,
                // damage taken -1", 적응형 코어 50075 "Mind 3 or less: damage taken -1". The chip's BuffId is its own carrier.
                5008202 => Parameter("Relic", 50082, 3, 5, 5008201),
                5007002 => Parameter("Relic", 50070, 3, 4, 5007001),
                5007502 => Parameter("Relic", 50075, 1, 6, 5007501),
                // News event 30020 모두 평등하게: "every player's HP becomes 1, next damage taken -10 (once)".
                3002001 => Parameter("Event", 30020, 1, 2, id),
                // Meal Shield (STRBuff 6020102): "damage taken -3, gone after one hit". No table names the buff or holds the 3.
                6020102 => -3,
                // Includes stat-only/unrelated buffs; this is not a coverage assertion.
                _ => 0
            };
            if (value == null)
            {
                Plugin.Diagnostics.State("combatEffects.schema." + role, id.ToString());
                return null;
            }
            adjustment = checked(adjustment + value.Value);
            evidence?.Add($"resolved:{id}:add={value.Value}");
            // Original public buff description: at most one damage per hit.
            if (id == 10591101) damageCap = 1;
            // STRBuff 10331101 (boss skill 103311) reads "ignores attacks, cannot be selected, takes 0 damage", but it is
            // a targeting lock: the boss cannot be attacked until its condition is met, and the icon stays (progress 0)
            // after that. A fight with it as defender means the lock is open; observed 2026-10-22, a 30-damage hit KO'd
            // the 9-HP boss with the icon shown. So it changes nothing in a hit. Never infer immunity from NotSelect,
            // a shield magnitude or a character ID.
        }
        if (SherryGuard(player, evidence) is not { } guard)
        {
            Plugin.Diagnostics.State("combatEffects.schema." + role, "passive:30613");
            return null;
        }
        adjustment = checked(adjustment + guard);
        // The attacker's own shown effects (dodge locks, extra attacks, conditional ATK) can change this hit too.
        var sourceBuffs = new Dictionary<int, int>();
        if (!AddUnknown(source, unknown, sourceBuffs)) return null;
        // Damage the attacker deals in a dice hit: skill 30802's battle-card branch (3080101, "ATK +2, damage dealt +1 for 1 turn";
        // the four 2026-12-08 hits by a holder each took the model's figure + 1) and Dessert Banner (chip 50102, 5010201: "damage
        // dealt +1 per stack"). Their ATK is in the native totals. Kept apart from Bonus, which a Let Go release also takes.
        // Ceremonial Sword (chip 50100: "damage dealt +1, +1 more for good each time you are KO'd") shows 5010001, whose text
        // is "total damage dealt increase": its count is the whole bonus (14 hits by holders, 2026-12-17 to 19: model + count).
        var dealtBonus = 0;
        foreach (var (id, stacks) in sourceBuffs)
        {
            int? dealt = id switch
            {
                3080101 => Parameter("Skill", 30802, 2, 5, id, 2),
                5010201 => Parameter("Relic", 50102, 3, 4, id) * stacks,
                5010001 => stacks,
                _ => 0
            };
            if (dealt == null)
            {
                Plugin.Diagnostics.State("combatEffects.schema." + role, "source:" + id);
                return null;
            }
            if (dealt == 0) continue;
            dealtBonus = checked(dealtBonus + dealt.Value);
            evidence?.Add($"source:{id}:dealt={dealt.Value}");
        }
        if (evidence != null)
        {
            Plugin.Diagnostics.State("combatEffects." + role, string.Join(",", evidence));
            Plugin.Diagnostics.State("combatEffects.resolver." + role,
                $"additive-before-cap; adjustment={adjustment}; dealt={dealtBonus}; cap={damageCap}; immune={immune}; single-hit");
            Plugin.Diagnostics.State("combatEffects.unknown." + role, string.Join(",", unknown));
        }
        // RoomPlayer selects the native passive list (including monster passives).
        // Skill 100312 preserves target heroes' HP; it is not defender immunity.
        var minimumHp = 0;
        var onHitBonus = 0;
        var passives = source?.Field("player")?.Call("GetBattlePassiveSkillId");
        if (passives != null)
        {
            var passiveCount = passives.Get<int>("Count");
            if (passiveCount is < 0 or > 256) return null;
            var ids = Plugin.Diagnostics.IsRecording ? new List<int>(passiveCount) : null;
            for (var i = 0; i < passiveCount; i++)
            {
                var id = passives.Call("get_Item", i)!.Value<int>();
                ids?.Add(id);
                if (id == 12912)
                {
                    // 0.22.4 nonlethal replays 113/120 include the newly applied erosion
                    // stack in this hit (+1), even when no old icon exists. Not a flat
                    // incoming modifier: a blocked hit/successful dodge cannot trigger it.
                    var gain = Parameter("Skill", id, 4, 6, 1291202, 2);
                    if (gain is null or < 0) return null;
                    onHitBonus = gain.Value;
                }
                if (id != 100312 || player?.Get("characterType")?.Value<int>() != 1) continue;
                var floor = Parameter("Skill", id, 0, 1, 10031201);
                if (floor is null or < 0) return null;
                minimumHp = floor.Value;
            }
            if (Plugin.Diagnostics.IsRecording)
                Plugin.Diagnostics.State("combatEffects.source." + role,
                    $"passives={string.Join(",", ids!)}; targetType={player?.Get("characterType")?.Value<int>()}; minimumHP={minimumHp}; onHitBonus={onHitBonus}");
        }
        // LockHP is public: UICom_AttrInfo.ShowAttrInfo shows it on the target's plate (isLockHp, 不受伤害).
        var locked = player!.Get("Property")?.Field("LockHP")?.Field("property")?.Get<int>("Value") == 1;
        var result = new HitModifiers(adjustment, damageCap, immune)
            { ShushuShield = applied.Contains(1071101), MinimumHp = minimumHp, OnHitBonus = onHitBonus, DealtBonus = dealtBonus, Unknown = Unknown(unknown),
                IgnoreDefense = sourceBuffs.ContainsKey(IgnoreDefenseBuff), HpLocked = locked };
        result = ApplyDice(result, player!, source, applied, mind, precision, role);
        return result.Valid ? result : null;
    }

    private static HitModifiers ApplyDice(HitModifiers result, RuntimeObject target, RuntimeObject? source,
        HashSet<int> targetBuffs, bool mind, int precision, string role)
    {
        // Only public profile passives and the same filtered native icon list as BattleStatusUi.
        // Final observed numbers still use HitDamage even if a pre-roll rule is unsupported.
        for (var side = 0; side < 2; side++)
        {
            var actor = side == 0 ? target : source;
            if (actor == null) continue;
            var capped = side == 0 && targetBuffs.Contains(1250101);
            var marked = side == 0 && targetBuffs.Contains(1250201);
            var unsupported = false;
            if (side == 1 && actor.Get("buffContainer") is { } container)
            {
                var buffs = container.Call("GetShowBuffs", actor, false)?.Field("Item1");
                var count = buffs?.Get<int>("Count") ?? -1;
                if (count is < 0 or > 256) return result with { AttackUnsupported = true };
                for (var i = 0; i < count; i++)
                {
                    var buff = buffs!.Call("get_Item", i)!;
                    if (buff.Get<int>("DelayRound") > 0) continue;
                    capped |= buff.Get<int>("BuffId") == 1250101;
                    marked |= buff.Get<int>("BuffId") == 1250201;
                }
            }
            // STRBuff 1250201 (Moses's 약점 반격): "모제스와 교전 시, 공격 및 방어 주사위가 0이 됩니다". Character 125 is Moses
            // (CharacterHandle.Id, independent of skins). Logged 2026-11-08: a marked monster's shown attack and defense
            // dice were 0 against Moses (fights 5, 6, 13, 23, 24) and ordinary against hero 102 (fight 43).
            var zeroed = false;
            if (marked)
            {
                var opponent = (side == 0 ? source : target)?.Field("player")?.Field("characterConfig")?.Field("Id")?.Value<int>();
                if (opponent is null or <= 0) unsupported = true;
                else zeroed = opponent == 125;
            }
            // A mark whose opponent cannot be told apart from Moses; on the attacker it only affects pre-roll views.
            if (unsupported) result = side == 0 ? result with { DiceUnsupported = true } : result with { AttackUnsupported = true };
            var faces = default(DiceFaces);
            if (capped)
            {
                var maximum = Parameter("Skill", 12501, 0, 1, 1250101);
                if (maximum is null) return side == 0 ? result with { DiceUnsupported = true } : result with { AttackUnsupported = true };
                faces = DiceFaces.Range(1, maximum.Value);
            }
            var passives = actor.Field("player")?.Call("GetBattlePassiveSkillId");
            var passiveCount = passives?.Get<int>("Count") ?? 0;
            if (passiveCount is < 0 or > 256) return side == 0 ? result with { DiceUnsupported = true } : result with { AttackUnsupported = true };
            for (var i = 0; i < passiveCount; i++)
            {
                var id = passives!.Call("get_Item", i)!.Value<int>();
                if (side == 0 && id == 104011)
                {
                    // Skill104011.Params: movement face, dodge face, pass-through damage, candy IDs/weights. Since the
                    // 2026-11-12 tables its BuffId also lists 20004 (闪身, "always chooses Evade"), a standard icon.
                    var fixedFace = Parameter("Skill", id, 1, 9, 10401101, 2);
                    if (fixedFace is null) return result with { DiceUnsupported = true };
                    result = result with { DodgeDice = DiceFaces.Range(fixedFace.Value, fixedFace.Value) };
                }
                if (side == 1 && id == 106311)
                {
                    // Original STRSkill106311: 3..6; without public Mind, Skill.Params[0] is the fixed face.
                    // No server roll or private buff parameters are read. Overlapping cap precedence is unknown.
                    if (capped) return result with { AttackUnsupported = true };
                    var maximum = Parameter("Skill", id, 0, 4, 10631101);
                    if (maximum is null) return result with { AttackUnsupported = true };
                    faces = DiceFaces.Range(mind ? 3 : maximum.Value, maximum.Value);
                }
            }
            // Moses's 정밀 기술 (buff 1251201, STRSkill 12512): "the dodge die always comes out above the current stack count";
            // Params [3 max stacks, ATK +2 per stack, dodge floor +1 per stack], the ATK already in the native total. Its
            // weighting is not observed: the faces above the floor count equally, as a die that never shows a lower face.
            if (side == 0 && precision > 0)
            {
                var step = Parameter("Skill", 12512, 2, 3, 1251201);
                if (step is null or < 0 || result.DodgeDice.Mask != 0) return result with { DiceUnsupported = true };
                result = result with { DodgeDice = DiceFaces.Range(Math.Min(6, 1 + precision * step.Value), 6) };
            }
            // The marked side's dice are 0 whatever else limits them; a defender's die serves its dodge too. Only a monster
            // carries the mark (skill 125020), so no hero dice passive meets it.
            if (zeroed)
            {
                faces = DiceFaces.Range(0, 0);
                if (side == 0) result = result with { DodgeDice = faces };
            }
            // The native catalogue proves support, not weighting/clamp/reroll semantics.
            // Keep thresholds usable; do not claim an exact pre-roll probability for restricted ranges.
            result = side == 0 ? result with { DefenseDice = faces, DefenseDistributionUnknown = faces.Mask != 0 && faces.Count > 1 }
                : result with { AttackDice = faces, AttackDistributionUnknown = faces.Mask != 0 && faces.Count > 1 };
        }
        if (!result.DiceValid) result = result with { DiceUnsupported = true };
        if (Plugin.Diagnostics.IsRecording)
            Plugin.Diagnostics.State("combatDice." + role, $"attack={result.AttackDice}; defense={result.DefenseDice}; dodge={result.DodgeDice}; unsupported={result.DiceUnsupported}; attackUnsupported={result.AttackUnsupported}; attackWeightUnknown={result.AttackDistributionUnknown}; defenseWeightUnknown={result.DefenseDistributionUnknown}");
        return result;
    }

    // Blooming Cactus (STRBuild 300051): "your next attack ignores the defender's DEF stat (dice rolls still take effect
    // normally)". On the attacker, the server's DEF total held only the die (2026-11-15: totals 4 and 5 for dice 4 and 5,
    // against monsters with DEF 1 and more).
    internal const int IgnoreDefenseBuff = 8000501;

    // The defender's DEF range without its stat. Whether a player's card DEF still counts is not observed, so it stays
    // as a bound: 0 up to what the cards could add. A monster has no cards, so its range is 0.
    internal static (int Min, int Max) Defense(int min, int max, int stat, bool ignored) =>
        ignored ? (0, Math.Max(0, max - Math.Max(0, stat))) : (min, max);

    // Same public lists as the target's (Item1 buffs, Item2 property effects); delayed buffs are not active yet. seen gets each
    // ID once with its shown count (Progress; 0 for a property effect).
    private static bool AddUnknown(RuntimeObject? actor, SortedSet<int> unknown, Dictionary<int, int>? seen = null)
    {
        var shown = actor?.Get("buffContainer")?.Call("GetShowBuffs", actor, false);
        if (shown == null) return true;
        for (var list = 0; list < 2; list++)
        {
            var items = shown.Field(list == 0 ? "Item1" : "Item2");
            var count = items?.Get<int>("Count") ?? -1;
            if (count is < 0 or > 256) return false;
            for (var i = 0; i < count; i++)
            {
                var item = items!.Call("get_Item", i)!;
                if (list == 0 && item.Get<int>("DelayRound") > 0) continue;
                var id = list == 0 ? item.Get<int>("BuffId") : item.Field("buffId")!.Value<int>();
                var stacks = list == 0 ? item.Get<int>("Progress") : 0;
                if (stacks is < 0 or > 10000) return false;
                seen?.TryAdd(id, stacks);
                if (!CombatBuffAudit.Counted(id)) unknown.Add(id);
            }
        }
        return true;
    }

    internal static UnknownEffects Unknown(SortedSet<int> ids)
    {
        var shown = ids.Take(4).ToArray();
        int At(int index) => index < shown.Length ? shown[index] : 0;
        return new(At(0), At(1), At(2), At(3), ids.Count);
    }

    // Whether the actor dealing the hit is a monster more than two panels from the one taking it; a player is never one.
    // null: a land or the distance cannot be read.
    private static bool? FarMonster(RuntimeObject? target, RuntimeObject? source)
    {
        var type = source?.Get("characterType")?.Value<int>();
        if (type == null) return null;
        return type == 2 ? !Within(Land(target), Land(source), 2) : false;
    }

    private static int? Land(RuntimeObject? actor) => actor?.Field("CharacterInst")?.Get("standLand")?.Get<int>("Id");

    // The game's own LandManager.CheckDistance(from, to, panels, 0), the range test cards use; it walks neighbours only, so the
    // same land is checked here.
    private static bool? Within(int? from, int? to, int panels) => from == null || to == null ? null : from == to ? true
        : RuntimeObject.StaticField(RuntimeObject.FindClass("Core.Unit", "LandManager"), "_inst")?.Call("CheckDistance", from.Value, to.Value, panels, 0)?.Value<bool>();

    // 셰리's passive 30613: "while 한나 is within 4 panels of 셰리, 한나 takes 1 less damage", Params [305 한나, 4, -1, ...]. After the
    // minimum 1, so a weak hit does 0 (2026-12-20: nine replayed hits, -1 at 1, 3 and 4 panels and none from 6 up). Nothing shows
    // it: its buff 3061301 is hidden and on 한나 at any distance. Whether a KO'd 셰리 still helps is not observed, so she does not
    // count, and an unreadable land does not either; the evidence line names both. null: the skill's table changed.
    private static int? SherryGuard(RuntimeObject? target, List<string>? evidence)
    {
        if (target?.Field("player")?.Field("characterConfig")?.Field("Id")?.Value<int>() != 305) return 0;
        // One of each character a match (15 of 15 replays), so the first 306 is the only one.
        var sherry = RuntimeObject.StaticField(RuntimeObject.FindClass("GameLogic", "GameLogicManager"), "_inst")?.Get("battle")?.Call("GetPlayerDataByHeroId", 306);
        var passives = sherry?.Field("player")?.Call("GetBattlePassiveSkillId");
        var count = passives?.Get<int>("Count") ?? 0;
        var held = false;
        for (var i = 0; i < count && !held; i++) held = passives!.Call("get_Item", i)!.Value<int>() == 30613;
        if (!held) return 0;
        var up = sherry!.Get("Property")?.Field("HP")?.Get<int>("Value") > 0;
        var key = (sherry.Pointer, Land(target), Land(sherry));
        // CheckDistance revisits lands, and this runs every frame of a fight. A pause is another fight, whose board may differ.
        var now = Environment.TickCount64;
        _sherryGuard = (key, _sherryGuard.Key == key && now - _sherryGuard.ReadAt < 1000 ? _sherryGuard.Value : Reduction(), now);
        var value = up ? _sherryGuard.Value : 0;
        evidence?.Add($"passive:30613:up={up}:lands={key.Item2}-{key.Item3}:add={value}");
        return value;

        int? Reduction()
        {
            var panels = Parameter("Skill", 30613, 1, 6, 3061301);
            var change = Parameter("Skill", 30613, 2, 6, 3061301);
            if (panels is not (>= 0 and <= 8) || change is not <= 0) return null;
            return Within(key.Item2, key.Item3, panels.Value) == true ? change : 0;
        }
    }
    private static ((IntPtr, int?, int?) Key, int? Value, long ReadAt) _sherryGuard;

    private static int? ErosionBonus(RuntimeObject? source, int stacks)
    {
        if (stacks == 0) return 0;
        // STRBuff 1291202: +1 per existing stack, only from Sykes or his tentacles.
        // Character 129 is Sykes; CharacterHandle.Id is independent of cosmetic skins.
        // Tentacles are land-summon damage, not actors in this dice-combat pipeline.
        // The +1 is specified by STRBuff, not Skill12912.Params[4] (stack application).
        var id = source?.Field("player")?.Field("characterConfig")?.Field("Id")?.Value<int>();
        if (id == null || id <= 0) return null;
        return id == 129 ? stacks : 0;
    }

    internal static int? Parameter(string kind, int id, int index, int expectedCount, int buffId, int expectedBuffCount = 1)
    {
        // Active catalog numbers, with a schema/buff association guard. No text parsing,
        // hidden Buff.Params, game-state writes, or persistent copies of catalog values.
        var configClass = RuntimeObject.FindClass("", "StaticConfigure");
        var table = RuntimeObject.StaticCall(configClass, "get_" + kind)?.Get("InfoDict");
        if (table?.Call("ContainsKey", id)?.Value<bool>() != true) return null;
        var config = table.Call("get_Item", id)!;
        var parameters = config.Get("Params")!;
        if (parameters.Get<int>("Count") != expectedCount) return null;
        // Relic uses a scalar BuffId, unlike Skill's repeated BuffId.
        if (kind == "Relic")
        {
            if (config.Get<int>("BuffId") != buffId) return null;
        }
        else
        {
            var ids = config.Get(kind == "Skill" ? "BuffId" : "BuffIds")!;
            if (ids.Get<int>("Count") != expectedBuffCount) return null;
            // expectedBuffCount 0: a config that grants no buff (card 10010's final-ATK percent).
            var associated = expectedBuffCount == 0;
            for (var i = 0; i < expectedBuffCount; i++)
                associated |= ids.Call("get_Item", i)!.Value<int>() == buffId;
            if (!associated) return null;
        }
        var bonus = parameters.Call("get_Item", index)!.Value<int>();
        return bonus is >= -100 and <= 100 ? bonus : null;
    }

    // A card's EffectType in the active Card table (the CardInfoConfigure the native CardLogic.cardActions hold), or null.
    internal static int? CardEffect(int id)
    {
        var table = RuntimeObject.StaticCall(RuntimeObject.FindClass("", "StaticConfigure"), "get_Card")?.Get("InfoDict");
        return table?.Call("ContainsKey", id)?.Value<bool>() == true ? table.Call("get_Item", id)!.Get<int>("EffectType") : null;
    }
}
