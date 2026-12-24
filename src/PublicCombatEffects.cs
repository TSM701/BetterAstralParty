namespace BetterAstralParty;

// Read-only, incremental coverage. Do not interpret arbitrary buff text as executable rules.
internal static class PublicCombatEffects
{
    private static readonly string[] IntType = { "System.Int32" };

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
            var value = Taken(id, stacks, player, source);
            if (value == null && id == 1201302) { unknown.Add(id); continue; } // Lands that cannot be read keep it not counted.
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
            var dealt = Dealt(id, stacks);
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
        // The Airbag chip's buff has no icon, but the game's player info window lists every player's chips. As AirbagShow reads it,
        // the energy first: it is the cheaper read and usually settles it for monsters.
        var airbag = player.Get("Property")?.Field("EnergyNum")?.Field("property")?.Get<int>("Value") >= AirbagPlan.Energy
            && player.Get("buffContainer")?.CallOverload("Contain", IntType, AirbagPlan.Buff)?.Value<bool>() == true;
        var result = new HitModifiers(adjustment, damageCap, immune)
            { ShushuShield = applied.Contains(1071101), MinimumHp = minimumHp, OnHitBonus = onHitBonus, DealtBonus = dealtBonus, Unknown = Unknown(unknown),
                IgnoreDefense = sourceBuffs.ContainsKey(IgnoreDefenseBuff), HpLocked = locked, Airbag = airbag };
        result = ApplyDice(result, player!, source, applied, mind, precision, role);
        return result.Valid ? result : null;
    }

    // What one shown buff of the defender changes in the damage of a hit it takes; null: its table changed or a land cannot be read.
    private static int? Taken(int id, int stacks, RuntimeObject? target, RuntimeObject? source) => id switch
    {
        // STRBuff 1201302 (Nancy's 防火墙): ATK +2 and DEF +2, already in the native totals, and "damage taken from monsters more
        // than two panels away -1".
        1201302 => FarMonster(target, source) is { } far ? far ? -1 : 0 : null,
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

    // What one shown buff of the attacker adds to the damage of its hit.
    private static int? Dealt(int id, int stacks) => id switch
    {
        3080101 => Parameter("Skill", 30802, 2, 5, id, 2),
        5010201 => Parameter("Relic", 50102, 3, 4, id) * stacks,
        5010001 => stacks,
        _ => 0
    };

    // For a shown effect's place and tooltip (BattleStatusUi): what it alone changes in this hit's damage, by the rules Read adds up.
    // ATK and DEF are no such change, as the fight shows them; a cap or an ignored DEF has no figure of its own.
    internal static int Change(bool attacker, bool property, int id, int stacks, int delay, RuntimeObject? target, RuntimeObject? source) =>
        property ? !attacker && id == 10006 && stacks > 0 ? 1 : 0
        : delay > 0 ? 0 : (attacker ? Dealt(id, stacks) : Taken(id, stacks, target, source)) ?? 0;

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
            var even = false;
            if (actor.Get("characterType")?.Value<int>() == 1)
            {
                if (ChipDice(actor, attacking: side == 1) is not { } chip) return side == 0 ? result with { DiceUnsupported = true } : result with { AttackUnsupported = true };
                if (chip.Faces.Mask != 0)
                {
                    // Which rule wins over another one on the same dice is not known.
                    if (faces.Mask != 0 || side == 0 && result.DodgeDice.Mask != 0) return side == 0 ? result with { DiceUnsupported = true } : result with { AttackUnsupported = true };
                    (faces, even) = (chip.Faces, true);
                    if (side == 0) result = result with { DodgeDice = faces };
                }
                if (chip.NoCounter) result = result with { NoCounter = true };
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
            result = side == 0 ? result with { DefenseDice = faces, DefenseDistributionUnknown = faces.Mask != 0 && faces.Count > 1 && !even }
                : result with { AttackDice = faces, AttackDistributionUnknown = faces.Mask != 0 && faces.Count > 1 && !even };
        }
        if (!result.DiceValid) result = result with { DiceUnsupported = true };
        if (Plugin.Diagnostics.IsRecording)
            Plugin.Diagnostics.State("combatDice." + role, $"attack={result.AttackDice}; defense={result.DefenseDice}; dodge={result.DodgeDice}; unsupported={result.DiceUnsupported}; attackUnsupported={result.AttackUnsupported}; attackWeightUnknown={result.AttackDistributionUnknown}; defenseWeightUnknown={result.DefenseDistributionUnknown}");
        return result;
    }

    // Chips that work without an icon, by their texts alone (no fight of a holder of the first two was seen, 2026-12-23; the game's
    // player info window lists every player's chips): 50057 "your battle dice only show 1 or 6" (Params: 1, its weight, 6, its
    // weight), 50059 "your attack die is always 6 and you are not counterattacked", 50024 Adrenaline "at 50 % HP or less ATK +8
    // and not counterattacked", its ATK in the native totals. Faces as even dice; null: a chip's table changed.
    internal const int TwoFaces = 5005701, AlwaysSix = 5005901, Adrenaline = 5002401;
    private static (DiceFaces Faces, bool NoCounter)? ChipDice(RuntimeObject player, bool attacking)
    {
        bool Holds(int buff) => player.Get("buffContainer")?.CallOverload("Contain", IntType, buff)?.Value<bool>() == true;
        if (attacking && Holds(AlwaysSix)) // Which of the two would win over the other is not known.
            return !Holds(TwoFaces) && Parameter("Relic", 50059, 0, 1, AlwaysSix) is { } six and >= 1 and <= 6 ? (DiceFaces.Range(six, six), true) : null;
        var faces = default(DiceFaces);
        if (Holds(TwoFaces))
        {
            var chip = new int?[4];
            for (var i = 0; i < 4; i++) chip[i] = Parameter("Relic", 50057, i, 4, TwoFaces);
            if (chip[0] is not ({ } low and >= 1 and <= 6) || chip[2] is not ({ } high and >= 1 and <= 6) || chip[1] is not > 0 || chip[1] != chip[3]) return null;
            faces = new((byte)(1 << low | 1 << high));
        }
        if (!attacking || !Holds(Adrenaline)) return (faces, false);
        if (Parameter("Relic", 50024, 0, 3, Adrenaline) is not { } percent) return null;
        var property = player.Get("Property")!;
        return (faces, property.Field("HP")!.Get<int>("Value") * 100L <= property.Field("maxHP")!.Value<int>() * (long)percent);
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
                var stacks = list == 0 ? item.Get<int>("Progress") : item.Field("property")!.Get<int>("Value");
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

    // What an actor gains only as it attacks, so that neither its shown ATK nor the target's marks have it before (user-requested 2026-12-24).
    // For forecasts only, the encounter's own attack and a monster's counterattack: once the fight is open, the native ATK and marks have it.
    // Attack: the fight's opening ATK over the shown one. Damage: +1 where the attack marks an unmarked target. Every effect here was
    // seen in replays or logs (research.md, ATK gained by attacking), 은신 with one mark and the 해머 with one count of coins only; effects known by
    // their text alone are left out. The target is a monster in both.
    private const int Cure = 10004, Starlight = 10005, Mark = 10006, Evidence = 10013, Incorrect = 3071402, Hidden = 1270202;
    internal const int BasicKnife = 5001001, SharpKnife = 5001101, Flashlight = 5001301, Hammer = 5004301, EagleEye = 5004401, Scope = 5005201;
    internal static (int Attack, int Damage) OnAttack(RuntimeObject? attacker, RuntimeObject? target)
    {
        if (attacker == null || target == null) return default;
        Dictionary<int, int>? own = null, foe = null; // Read when a rule asks for them; one that cannot be read adds nothing.
        Dictionary<int, int> Shown(ref Dictionary<int, int>? list, RuntimeObject actor)
        {
            if (list == null && !AddUnknown(actor, new SortedSet<int>(), list = new())) list.Clear();
            return list;
        }
        int Own(int id) => Math.Min(Shown(ref own, attacker).GetValueOrDefault(id), 1000);
        int Foe(int id) => Math.Min(Shown(ref foe, target).GetValueOrDefault(id), 1000);
        bool Holds(int buff) => attacker.Get("buffContainer")?.CallOverload("Contain", IntType, buff)?.Value<bool>() == true;

        int gain = 0, marks = 0;
        var hero = attacker.Get("characterType")?.Value<int>() == 1;
        if (hero)
        {
            // 이글 아이 조준경 and 표준 조준경 mark the target first, and what reads its marks counts the new ones.
            var eagle = Holds(EagleEye) ? Parameter("Relic", 50044, 1, 2, EagleEye) : null;
            if (eagle != null) marks += Parameter("Relic", 50044, 0, 2, EagleEye) ?? 0;
            if (Holds(Scope)) marks += Parameter("Relic", 50052, 1, 2, Scope) ?? 0;
            if (eagle is { } twice) gain += twice * (Foe(Mark) + marks);
            // 커터칼: at full HP, each of the two adds the holder's 치유. Its flat ATK is in the native total.
            var knives = (Holds(BasicKnife) ? 1 : 0) + (Holds(SharpKnife) ? 1 : 0);
            var property = attacker.Get("Property")!;
            if (knives > 0 && property.Field("HP")!.Get<int>("Value") >= property.Field("maxHP")!.Value<int>()) gain += knives * Own(Cure);
            if (Holds(Flashlight) && Parameter("Relic", 50013, 1, 3, Flashlight) is { } step and > 0) gain += Own(Starlight) / step * (Parameter("Relic", 50013, 0, 3, Flashlight) ?? 0);
            // 스타 코인 해머: more than 20 coins, 30 % of them, before it takes its 6. 43 coins gave 13; a half up, as the server rounds elsewhere.
            if (Holds(Hammer) && Parameter("Relic", 50043, 1, 4, Hammer) is { } over && Parameter("Relic", 50043, 3, 4, Hammer) is { } percent
                && property.Field("gold")!.Get<int>("Value") is var coins && coins > over) gain += (int)((coins * (long)percent + 50) / 100);
            if (Holds(Hidden)) gain += Foe(Mark) + marks; // 은신, on any hero (셰리 had it too): per mark, gone after this attack.
        }
        var passives = attacker.Field("player")?.Call("GetBattlePassiveSkillId");
        var count = passives?.Get<int>("Count") ?? 0;
        for (var i = 0; i < count && count <= 256; i++)
            gain += passives!.Call("get_Item", i)!.Value<int>() switch
            {
                // 교도소장 1067 and 간수 1068: per stack of 증거 on the target.
                106712 => (Parameter("Skill", 106712, 0, 1, 10671201) ?? 0) * Foe(Evidence),
                106812 => (Parameter("Skill", 106812, 2, 3, 10681201, 2) ?? 0) * Foe(Evidence),
                // 127 against a marked monster; 히로 307 against one that shows 올바르지 않음.
                12712 when Foe(Mark) + marks > 0 => Parameter("Skill", 12712, 0, 4, 1271201) ?? 0,
                30714 when Shown(ref foe, target).ContainsKey(Incorrect) => Parameter("Skill", 30714, 2, 3, 3071401) ?? 0,
                _ => 0
            };
        return (gain, marks > 0 && Foe(Mark) == 0 ? 1 : 0);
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
