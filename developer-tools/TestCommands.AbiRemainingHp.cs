using System.Text.RegularExpressions;
using Mono.Cecil;

namespace BetterAstralParty.Development;

internal static partial class TestCommands
{
    private static void RemainingHpProjection(DevContext context, string stage, Action<string> pin)
    {
        var view = ReadSource(context, "src/FinalDamageUi.cs"); var game = ReadSource(context, "src/GameUi.cs"); var dice = ReadSource(context, "src/CardDiceUi.cs");
        Contains(view, new[] { "GameUi.Visible(parent.Field(\"txt_Failure\"))", "fight.Field(\"_AttackerData\")?.Get<int>(\"characterType\") == 2", "if (step == 6 && !_resultLogged && _prediction >= 0" }, "Monster defeat result gates");
        using var native = Native(context);
        var result = Il(NativeAsyncMoveNext(native, "BattleShowDirector", "PlayDefenderDead"));
        Check(Regex.IsMatch(result, "get_characterType\\(\\)") && result.Contains("ldc.i4.2", StringComparison.Ordinal) && Regex.IsMatch(result, @"ldc.i4.1\r?\n[^\n]*Mathf::Max") && result.Contains("UIFight_PlayerInfo::RefreshLife", StringComparison.Ordinal), "Native monster defeat HP display clamp");
        // Since the 2026-12-08 update Dice_Show hands a dodge to Dodge_Show, which shows the failed dodge.
        var showDice = Il(NativeAsyncMoveNext(native, "BattleShowDirector", "Dice_Show"));
        var showDodge = Il(NativeAsyncMoveNext(native, "BattleShowDirector", "Dodge_Show"));
        var refresh = Il(native.MainModule.GetType("UI.UIFight_PlayerInfo").Methods.Single(method => method.Name == "RefreshPoint_Defender"));
        Check(Regex.IsMatch(showDice, @"BattleRole::get_Dodge\(\)[\s\S]*BattleShowDirector::Dodge_Show\(\)")
            && Regex.IsMatch(showDodge, @"UIFight_Com_Defenser::showResult\r?\n[^\n]*ldc.i4.2\r?\n[^\n]*Controller::set_selectedIndex")
            && Regex.IsMatch(showDodge, @"ldc.i4.2\r?\n[^\n]*ldc.i4.0\r?\n[^\n]*ldc.i4.0\r?\n[^\n]*UIFight_PlayerInfo::RefreshPoint_Defender")
            && Regex.IsMatch(refresh, @"UIFight_Com_Defenser::changeState\r?\n[^\n]*ldarg.3\r?\n[^\n]*brtrue[^\n]*\r?\n[^\n]*ldc.i4.0"), "Native failed dodge has zero total and clears its icon");
        // The decided fight (ServerFight): the BattleS2C that ends a fight updates FightLogic.battleFightData and then, on
        // IsEnd, starts PlayBattleResult; the director reads that data, adds the defender's IncHp to its HP for VictimDead and
        // shows IncHp as the hit value. Since 2026-12-08 a dodge is decided by the attack die against the choice reply's value
        // (BattleChoiceS2C.Val, kept as defendDiceResult). Dodge_Show compares it with the dodge die plus the defender's
        // DodgePoint, at most 6, and shows it instead when they differ; what feeds DodgePoint is the server's.
        var ended = Il(NativeAsyncMoveNext(native, "GameLogic.FightLogic", "OnBattleS2CServerCallBack"));
        var showDirector = native.MainModule.GetType("BattleShowDirector");
        string DirectorIl(string name) => Il(showDirector.Methods.Single(method => method.Name == name));
        var victimHp = DirectorIl("VictimHp"); var dodgeSuccess = DirectorIl("DefendDiceSuccess");
        var hit = Il(native.MainModule.GetType("Core.Unit.HitBehaviour").Methods.Single(method => method.Name == "Play"));
        Check(Regex.IsMatch(ended, @"FightLogic::UpdateFightData[\s\S]*Battle::get_IsEnd\(\)[\s\S]*BattleShowDirector::PlayBattleResult")
            && DirectorIl("get_fightData").Contains("GameLogic.FightLogic::battleFightData", StringComparison.Ordinal)
            && Regex.IsMatch(victimHp, @"BattleProperty::HP[\s\S]*BattleFightData::defenderInfo\r?\n[^\n]*BattleRole::get_IncHp\(\)\r?\n[^\n]*add")
            && Regex.IsMatch(DirectorIl("VictimDead"), @"BattleShowDirector::VictimHp\(\)\r?\n[^\n]*ldc.i4.0\r?\n[^\n]*cgt")
            && Regex.IsMatch(dodgeSuccess, @"attackerInfo\r?\n[^\n]*BattleRole::get_Point\(\)[\s\S]*BattleShowDirector::defendDiceResult")
            && Regex.IsMatch(Il(NativeAsyncMoveNext(native, "BattleShowDirector", "RefreshDice_Defender")), @"::modelVal\r?\n[^\n]*stfld [^\n]*BattleShowDirector::defendDiceResult")
            && Regex.IsMatch(showDodge, @"defenderInfo\r?\n[^\n]*BattleRole::get_Point\(\)[\s\S]{0,300}?defenderInfo\r?\n[^\n]*BattleRole::get_DodgePoint\(\)\r?\n[^\n]*add\r?\n[^\n]*ldc.i4.6\r?\n[^\n]*Mathf::Min")
            && Regex.IsMatch(hit, @"BattleShowDirector::VictimIncHp\(\)\r?\n[^\n]*UIFight_PlayerInfo::ShowHitValue")
            && Regex.IsMatch(DirectorIl("ActiveBattlePlatform"), @"stfld [^\n]*BattleShowDirector::attackerId[\s\S]*stfld [^\n]*BattleShowDirector::defendeId"),
            "Native decided fight: updated before the result show, IncHp is the shown hit and decides the KO, players bound per fight");
        // LockHP (2026-12-08 update): public on the target's attribute plate (isLockHp, 不受伤害); the KO view then claims no
        // guaranteed KO until the server decides the hit (user-decided 2026-12-08).
        var attrShow = string.Join("\n", native.MainModule.GetType("UI.UICom_AttrInfo").Methods.Where(method => method.Name == "ShowAttrInfo").Select(Il));
        Check(native.MainModule.GetType("Core.Unit.BattleProperty").Fields.Single(field => field.Name == "LockHP").FieldType.FullName == "Core.PropertyData`1<System.Int32>"
            && native.MainModule.GetType("Core.PropertyData`1").Fields.Single(field => field.Name == "property").FieldType.FullName == "Tools.ReactiveProperty`1<T>"
            && Regex.IsMatch(attrShow, @"BattleProperty::LockHP[\s\S]*?UICom_AttrInfo::TryUpdateLockHP"), "Native LockHP is what the target's plate shows");
        Contains(ReadSource(context, "src/PublicCombatEffects.cs"), new[] { "player!.Get(\"Property\")?.Field(\"LockHP\")?.Field(\"property\")?.Get<int>(\"Value\") == 1" }, "Locked HP is read from the plate's own source");
        Contains(dice, new[] { "var locked = !survival && input.Modifiers.HpLocked;", "Plugin.KoBestCase.Value || locked) : default;", "locked && status == \"확정 KO\" ? \"\" : status, best || locked, survival" },
            "A locked defender gets the best-case pair and no guaranteed KO before the server decides");
        Contains(ReadSource(context, "src/ServerFight.cs"), new[] { "if (Shown(director) is not { } fight || !fight.Data.Field<bool>(\"isEnd\")) return null;", "boost.Count == 0 || point == 0 ? atk - point : boost.Before(atk) - point,",
            "attacker.Get<long>(\"PlayerId\") != director.Field<long>(\"attackerId\")", "defender.Get<long>(\"PlayerId\") != director.Field<long>(\"defendeId\")",
            "_failed = true;" }, "Server fight data is read only after both choices, only for the shown fight, behind its own breaker");
        // The dodge cards (user-decided 2026-12-08, counted): the native dodge show's EffectType test and CardBonus sum, in the defend/dodge advice
        // for the local defender's own cards and for viewers who see rolled values; a dodge face counts as min(face + bonus, 6).
        Contains(ReadSource(context, "src/ServerFight.cs"), new[] { "try { return Shown(director) is { } fight ? DodgeCardBonus(fight.Defender) : 0; }",
            "if (PublicCombatEffects.CardEffect(card.Get<int>(\"CardId\")) == DodgeEffect) sum += card.Get<int>(\"CardBonus\");" }, "A dodge card is the shown defender's card of EffectType 9, its bonus summed");
        Contains(game, new[] { "var chosen = step == 5 && ChoiceAdviceUi.Chosen && !ChoiceAdviceUi.Open(ui.Field(\"btn_Defend\")!, ui.Field(\"btn_Dodge\")!);", "var seesRolled = CardKoMinimum.SeesRolled(viewer, step, chosen);", "CardKoMinimum.SeesBoost(viewer, chosen) ? ServerFight.Boost(director)", "incomingBonus.Value with { DodgeBonus = viewer == 1 || seesRolled ? ServerFight.DodgeBonus(director) : 0 }",
            "{ Modifiers = resolved.Modifiers, Boost = resolved.Boost };", "CounterAvailable = counter?.Get<bool>(\"Value\") == true && !answering", "var answering = ServerFight.Counterattack(director);" }, "The defend/dodge advice counts the dodge cards the viewer may know");
        Contains(ReadSource(context, "src/CombatAdvisor.cs"), new[] { "var value = die == 0 ? 0 : Math.Min(die + bonus, 6);",
            "return value > attackerDie || value == 6 && attackerDie == 6;", "Evades(die, input.Modifiers.DodgeBonus, input.AttackerDie)) successes++;", "DodgeBonus is >= 0 and <= 6" }, "A dodge face plus its bonus, at most 6, against the attack die");
        var pointInfos = native.MainModule.GetType("BattleShowDirector").Methods.Single(method => method.Name == "GetPointInfos").Body.Instructions;
        Check(pointInfos.Any(instruction => instruction.Operand is MethodReference method && method.Name == "get_EffectType" && method.DeclaringType.Name == "CardInfoConfigure")
            && pointInfos.Any(instruction => instruction.Operand is MethodReference method && method.Name == "get_CardBonus" && method.DeclaringType.Name == "cardCombat")
            && native.MainModule.GetType("CardConfigure").Fields.Single(field => field.Name == "infoDict_").FieldType.FullName.Contains("CardInfoConfigure", StringComparison.Ordinal),
            "The native dodge show finds its cards by the Card table's EffectType and sums their CardBonus");
        // Chip, news-event and skill damage changes (2026-12-08) read their numbers through StaticConfigure's tables.
        var configure = native.MainModule.GetType("StaticConfigure");
        Check(new[] { ("Relic", "RelicInfoConfigure"), ("Event", "EventInfoConfigure"), ("Skill", "SkillInfoConfigure") }.All(table =>
                configure.Methods.Any(method => method.Name == "get_" + table.Item1 && method.IsStatic && method.Parameters.Count == 0)
                && native.MainModule.GetType(table.Item1 + "Configure").Fields.Single(field => field.Name == "infoDict_").FieldType.FullName.Contains(table.Item2, StringComparison.Ordinal))
            && new[] { "params_", "buffIds_" }.All(name => native.MainModule.GetType("EventInfoConfigure").Fields.Single(field => field.Name == name).FieldType.FullName
                == "Google.Protobuf.Collections.RepeatedField`1<System.Int32>")
            && native.MainModule.GetType("RelicInfoConfigure").Fields.Single(field => field.Name == "buffId_").FieldType.FullName == "System.Int32",
            "Chip, news-event and skill damage changes read the active Relic, Event and Skill tables");
        Contains(ReadSource(context, "src/PublicCombatEffects.cs"), new[] { "3002001 => Parameter(\"Event\", 30020, 1, 2, id),",
            "5008202 => Parameter(\"Relic\", 50082, 3, 5, 5008201),", "3080101 => Parameter(\"Skill\", 30802, 2, 5, id, 2),",
            "5010201 => Parameter(\"Relic\", 50102, 3, 4, id) * stacks,", "5010001 => stacks,", "DealtBonus = dealtBonus" }, "Damage changes come from their tables, the attacker's apart from Bonus");
        // 셰리's passive 30613 (2026-12-20): 한나 by character ID, 셰리 by the battle's own lookup, the distance by the game's range test.
        Check(native.MainModule.GetType("GameLogic.BattleLogic").Methods.Single(method => method.Name == "GetPlayerDataByHeroId") is { IsStatic: false } lookup
            && lookup.ReturnType.FullName == "GameLogic.BattlePlayerData" && lookup.Parameters.Single().ParameterType.FullName == "System.Int32"
            && native.MainModule.GetType("Core.Unit.LandManager").Methods.Single(method => method.Name == "CheckDistance") is { IsStatic: false } distance
            && distance.ReturnType.FullName == "System.Boolean" && distance.Parameters.Count == 4 && distance.Parameters.All(parameter => parameter.ParameterType.FullName == "System.Int32"),
            "Native character lookup and land distance for a passive that works by range");
        Contains(ReadSource(context, "src/PublicCombatEffects.cs"), new[] { "Call(\"GetPlayerDataByHeroId\", 306)", "Parameter(\"Skill\", 30613, 1, 6, 3061301)", "Parameter(\"Skill\", 30613, 2, 6, 3061301)" },
            "Range and amount come from the Skill table");
        Contains(ReadSource(context, "src/ShootingStar.cs"), new[] { "incoming = incoming with { OnHitBonus = 0, DealtBonus = 0 };" }, "A Let Go release leaves out the attacker's dice-hit damage");
        // The director binds a fight's players in ActiveBattlePlatform before refreshing its actors' panels.
        var director = native.MainModule.GetType("BattleShowDirector");
        Check(new[] { "_attackerData", "_defenderData" }.All(name => director.Fields.Single(field => field.Name == name).FieldType.FullName == "GameLogic.BattlePlayerData")
            && Regex.IsMatch(Il(director.Methods.Single(method => method.Name == "ActiveBattlePlatform")), @"stfld [^\n]*BattleShowDirector::_attackerData[\s\S]*stfld [^\n]*BattleShowDirector::_defenderData[\s\S]*BattleActor::RefreshUI"),
            "Director binds the fight's players before refreshing its panels");
        // Release diagnostics find the released monster by pointer in BattleLogic.PlayerDatas, not by its (shared) hero ID.
        Check(native.MainModule.GetType("GameLogic.BattleLogic").Fields.Single(field => field.Name == "PlayerDatas").FieldType.FullName
            == "System.Collections.Generic.List`1<GameLogic.BattlePlayerData>", "Native battle player list");
        Contains(ReadSource(context, "src/ReleaseWatch.cs"), new[] { "Find(logic?.Get(\"battle\")?.Field(\"PlayerDatas\"))", "player.Pointer == _monster", "hits={string.Join(\",\", Hits)}" },
            "Release diagnostics follow the same monster through every hit");
        Check(!view.Contains(".Get(\"name\")", StringComparison.Ordinal) && view.Contains("child.Field(\"name\")", StringComparison.Ordinal), "Final artwork reads actual native name field");
        Check(!view.Contains("unscaledTime", StringComparison.Ordinal) && Regex.Matches(dice, "unscaledTime").Count == 1 && dice.Contains("MathF.Cos(Time.unscaledTime * 7)", StringComparison.Ordinal), "KO view and final damage run in the fight's own time, which a speed mod shortens; only the ring's blink does not");
        Check(!Regex.IsMatch(view, "PKMainCamera|ProjectBattlePoint|LocalToGlobal|GlobalToLocal"), "Final damage artwork is screen-fixed");
        Contains(view, new[] { "Ensure(root)", "AdviceText.DamageEnd(_resultAt < 0 ? -1 : _resultAt - _shownAt)", "AdviceText.DamageAlpha(elapsed, end, _lethal)", "if (step == 6 && _showing && _resultAt < 0) _resultAt = Time.time;", "_shownAt = Time.time; _resultAt = -1;", "AdviceText.RecommendationScale", "damage.layout", 
            "step == 6 && !_resultLogged && _prediction >= 0", "Plugin.Diagnostics.CombatResult(_hp, _prediction, hp, _modifiers, monsterDefeat, changeHp)", "_resultLogged = false;",
            "PublicCombatEffects.Read(defender, \"remainingHP\", fight.Field(\"_AttackerData\"))", "RefreshArtwork(a)", "_pointContext == _parent?.Pointer",
            "_point.Get(\"parent\")?.Pointer == parent.Pointer", "image.Set(\"texture\", texture)", "damage.artwork", "if (_layout != layout)", "if (_alpha != alpha)",
            "decided is not { } server) return;", "_prediction = Math.Max(0, -server.HpChange);", "if (_modifiers.Airbag && _prediction > _hp) _prediction = 0;", "if (!Plugin.FinalDamage.Value) return; // Retain public final evidence",
            "damage.server before=", "incHp={server.Airbag ?? server.HpChange}; model={model}", "if (model >= 0 && server.Airbag == null)" }, "Final evidence from the server, modifiers, artwork caching and independent lifetime");
        Check(view.IndexOf("?? _modifiers;", StringComparison.Ordinal) < view.IndexOf("LogModel(server);", StringComparison.Ordinal), "Final modifiers refreshed before the model check and the KO view");
        Check(!Regex.IsMatch(view, "&& elapsed >= 0.5f"), "Damage does not wait for the entrance fade");
        NoPattern(view, @"com_value|FinalDamageReady|int\.TryParse|""PointChange""\)!\.Get<bool>|UnknownEffectsRow", "Damage figure reads no dice, totals or arithmetic text, and the server's figure leaves no effect uncounted");
        Contains(game, new[] { "CardKoMinimum.RevealedDie(attackerUi.Field(\"showPoint\")", "PublicCombatEffects.Read(fight.Field(\"_DefenderData\"), \"defender\", fight.Field(\"_AttackerData\"))",
            "PublicCombatEffects.Read(fight.Field(\"_AttackerData\"), \"encounter.self\", enemy)", "PublicCombatEffects.Read(enemy, \"encounter.enemy\", fight.Field(\"_AttackerData\"))",
            "var gain = PublicCombatEffects.OnAttack(self, enemy); var back = PublicCombatEffects.OnAttack(enemy, self).Attack;", "player.Field(\"ATK\")!.Get<int>(\"Value\") + gain.Attack,", "Bonus = enemyBonus.Value.Bonus + gain.Damage",
            "FinalDamageUi.Update(fight, ui, attackerUi, defenderUi, step, hp, step == 5 ? ServerFight.Decided(director) : null);", "FinalDamageUi.Animate();", "FinalDamageUi.ResetCapture();", "CardDiceUi.PollResolved();", "if (step == 4 && !spectating) { CardDiceUi.Settle(); FinalDamageUi.ResetCapture(); if (viewer != 0) return; }", "if (step == 4) return;", "CardUi.Clear(keepDice: step is 4 or 5 or 6 || spectatorCards)", "CardDiceUi.BindResolved",
            "(viewer is 0 or 1 || viewer == 2 && Plugin.KoSpectator.Value)", "director!.Field(\"_attackerData\")?.Pointer != fight.Field(\"_AttackerData\")?.Pointer" }, "Advice direction, final evidence polling and revealed-roll lifecycle");
        Check(game.IndexOf("CardKoMinimum.RevealedDie(attackerUi.Field(\"showPoint\")", StringComparison.Ordinal) < game.IndexOf("var input = new VisibleCombat(", StringComparison.Ordinal), "Advice rejects final totals before constructing raw-die input");
        Contains(ReadSource(context, "src/NativeUi.cs"), new[] { "LocalToWorld", "WorldToViewportPoint", "BattleStatusLayout.Project", "RootToLocal" }, "Shared world-space buff projection");
        Check(ReadSource(context, "src/BattleStatusUi.cs").Contains("NativeUi.ProjectBattlePoint", StringComparison.Ordinal), "Buff rows retain world-space projection");
        Contains(dice, new[] { "CombatAdvisor.IsDodge(_defense!.Field(\"changeState\")", "_defense.Field(\"showResult\")" }, "Public announced dodge after native icon reset");
        Contains(dice, new[] { "CardKoMinimum.Shown(input, card, die, survival, Plugin.KoBestCase.Value || locked)", "pair == null ? null : CardKoMinimum.OutcomeRange(input, card, die), input.Hp, survival, input.Modifiers.Airbag)",
            "_survival = role == 1 || role == 2 && input.DefenderPlayer;", "koMinimum.content", "metadataOnly=True", "_ui?.Pointer != ui.Pointer", "if (!Plugin.KoDiceTarget.Value) { Clear(); return; }",
            "GameUi.Visible(number), die, input.Modifiers.AttackDice.ZeroOnly)", "if (_final && rolling) return;", "var rolling = step == 5 || step == 4 && !own;", "if (another || _final && Step == 4) Reset();", "_early = _held = _covered = _final = false;", "var shown = (_covered || step == 5) && CardKoMinimum.RevealedDie(", "!own || GameUi.Visible(number), die", "if (!Plugin.KoDiceTarget.Value || !GameUi.Visible(_ui)) { if (_attacker != null) Clear(); return; }", "if (_moved != moved) { _moved = moved; GameUi.ScanSoon(); }", "if (_final || !rolling || !GameUi.Visible(_attacker) || !GameUi.Visible(_defender)) { Hide(); return; }", "_unknown = Array.Empty<int>(); // The server counts every effect.",
            "if (!shown) { if (_rolledAt < 0) Draw(input, null, false, 0, false, false, false); return; }", "if (evade && !own) { Hide(); return; }",
            "evade || own && ChoiceAdviceUi.Evade, own && !evade && !ChoiceAdviceUi.Chosen);", "catch (Exception ex) { Compatibility.Block(Feature, ex, () => Clear()); }" }, "Minimum-condition policy, the last answer kept, the own choice followed, its own breaker");
        // A figure stands in its disc by its drawn glyph (user, 2026-12-23), and an empty mesh is never taken for one.
        Contains(dice, new[] { "text.Call(\"Redraw\");", "if (mesh.vertexCount == 0) return false;", "label.Call(\"SetPivot\", x, y, true);", "if (!_centred) CentreDigits();" }, "Die faces are centred by their glyphs");
        // The fight window's batching reorders loose parts, which put the band over the faces (user, 2026-12-23).
        Contains(dice, new[] { "foreach (var layer in new[] { _root, _bands, Rows[0], Rows[1], _tag }) layer.Set(\"fairyBatching\", true);" }, "The KO view's layers are batches of their own");
        // The word stays in the middle (user, 2026-12-23), and the damage waits for the faces that stand in its place.
        Contains(dice, new[] { "CardDiceLayout.Word(_ui.Get<float>(\"width\"), _headers * scale, scale);", "if (_partedAt >= 0) return true;", "if (_attacker == null && apart < .05f) _headers = Math.Min(a.Y, d.Y) / scale;", "DamageAt = 0;", "if (_foldAt >= 0) DamageAt = _foldAt + .3f;" }, "The KO view's fixed word and its place for the damage");
        Contains(view, new[] { "_shownAt = Math.Max(_shownAt, CardDiceUi.DamageAt);", "if (_resultAt >= 0) _shownAt = Math.Min(_shownAt, _resultAt);", "if (_lethal && !_animated && elapsed >= 0)" }, "Final damage waits for the KO view's faces, never past the result step");
        // Before the server decides, only the attack die is read, at showPoint 1; the decided hit settles the view (ShowFinal).
        NoPattern(dice, @"com_value|""PointChange""\)|RevealedDefenseDie|FightValues|defensePoint", "KO view reads no arithmetic panel, totals or defense die text");
        Check(!Regex.IsMatch(dice, "ThresholdRange|DefenseThresholds|생존 가능 조건|KO 가능 조건|rangeText") && !dice.Contains("공격 눈 공개", StringComparison.Ordinal), "No mixed threshold policy or redundant revealed subtitle");
        var layout = ReadSource(context, "src/CardDiceLayout.cs");
        Check(!layout.Contains("피해량", StringComparison.Ordinal) && !layout.Contains("/ HP", StringComparison.Ordinal) && !dice.Contains("방어 선택 시 피해량", StringComparison.Ordinal), "Minimum conditions never become a damage presentation");
        foreach (var forbidden in new[] { "\"이상\"", "\"이하\"", "\"확정\"", "\"Fight_Com_Point\"", "Set(\"visible\", possible)", "hpTop", "Local(life,", "NativeUi.Surface", "HigherAlsoPossible", "Plugin.ActionAdvice.Value" })
            Check(!dice.Contains(forbidden, StringComparison.Ordinal), "Dice preserve numeric semantics without legacy presentation " + forbidden);
        Check(view.Contains("try { CardDiceUi.ShowFinal(parent, _hp, _prediction, server.AttackDie, server.DefenseDie, server.Dodge); }", StringComparison.Ordinal)
            && view.IndexOf("CardDiceUi.ShowFinal(", StringComparison.Ordinal) > view.IndexOf("_prediction = Math.Max(0, -server.HpChange);", StringComparison.Ordinal)
            && view.IndexOf("_prediction = Math.Max(0, -server.HpChange);", StringComparison.Ordinal) > view.IndexOf("decided is not { } server) return;", StringComparison.Ordinal)
            && view.IndexOf("if (!Plugin.FinalDamage.Value) return;", StringComparison.Ordinal) > view.IndexOf("CardDiceUi.ShowFinal(", StringComparison.Ordinal)
            && view.IndexOf("if (!Plugin.FinalDamage.Value) return;", StringComparison.Ordinal) < view.IndexOf("            Ensure(root);", StringComparison.Ordinal), "Final certainty follows the server's decided hit and precedes the independent artwork gate");
        var animate = MethodFragment(view, "internal static void Animate"); var displayClear = MethodFragment(view, "internal static void ClearDisplay");
        Contains(animate, new[] { "if (!Plugin.FinalDamage.Value) { ClearDisplay(); return; }", "if (GameUi.HomeAvailable || root == null", "{ Clear(); return; }" }, "Display-only setting cleanup remains distinct from scene cleanup");
        NoPattern(animate, @"Plugin\.(ActionAdvice|KoDiceTarget)\.Value", "Final damage artwork is independent of advice and KO settings");
        NoPattern(displayClear, @"ResetCapture|_hp|_die|_prediction|_captured|_resultLogged", "Display cleanup retains public hit evidence");
        Check(ReadSource(context, "src/ModUi.cs").Contains("case \"FinalDamage\": Plugin.FinalDamage.Value = !Plugin.FinalDamage.Value; FinalDamageUi.ClearDisplay(); break;", StringComparison.Ordinal), "Final damage toggle uses display-only cleanup rather than resetting the in-flight hit");
        var cards = ReadSource(context, "src/CardUi.cs"); var observerStart = cards.IndexOf("        if (role == 2)", StringComparison.Ordinal); var observerEnd = cards.IndexOf("        if (role is not (0 or 1)) {", StringComparison.Ordinal);
        Check(observerStart >= 0 && observerEnd > observerStart && observerEnd < cards.IndexOf("var ready =", StringComparison.Ordinal) && observerEnd < cards.IndexOf("var cards =", StringComparison.Ordinal), "Spectator branch precedes ready and private-hand access");
        RunGeneralFixture(context, Path.Combine(stage, "spectator"), GeneralRemainingHp0.Replace("__OBSERVER__", cards[observerStart..observerEnd], StringComparison.Ordinal), "SpectatorKoProbe.Run()", pin);
        Contains(cards, new[] { "var hit = Plugin.KoDiceTarget.Value && Plugin.KoCardHover.Value", "preview ? hovered.Bonus : null", "parsed.Attack != (role == 0)", "if (!CardAdviceOn) { candidates.Clear(); return; }" }, "Local defender card validation and conditions-only observation");
        var adviceAt = game.IndexOf("        if (!advised && (viewer != 1 || !Plugin.KoDiceTarget.Value)) { ChoiceAdviceUi.Clear(); return; }", game.IndexOf("CardDiceUi.BindResolved", StringComparison.Ordinal), StringComparison.Ordinal);
        Check(adviceAt >= 0 && adviceAt < game.IndexOf("var input = new VisibleCombat(", StringComparison.Ordinal), "Advice OFF keeps public dice observation without recommendation art");
        Contains(game, new[] { "var advised = Plugin.ActionAdvice.Value && Plugin.DefenseAdvice.Value;", "ChoiceAdviceUi.Show(defend, dodge, advice.Value, advised);" }, "Without Defend/Evade Advice the own choice is only followed for the KO view");
        Contains(ReadSource(context, "src/ChoiceAdviceUi.cs"), new[] { "if (!drawn) return;", "_advised = drawn && advice.Recommendation == RecommendedAction.Dodge && advice.Evading != null;", "if ((index == 0 ? advice.Defending : advice.Evading) is not { } figure || index == 0 && locked) return;" }, "Own choice capsules only where the advice is on and the button works");
        var entryStart = game.IndexOf("        if (!Plugin.ActionAdvice.Value && !Plugin.KoDiceTarget.Value && !Plugin.FinalDamage.Value)", StringComparison.Ordinal); var entryEnd = game.IndexOf("        if (HomeAvailable) RuntimeObject.RequireClasses(\"ActionAdvice\"", StringComparison.Ordinal);
        Check(entryStart >= 0 && entryEnd > entryStart && entryEnd < game.IndexOf("FinalDamageUi.Update(", StringComparison.Ordinal), "Three independent combat settings guard only the all-OFF entry boundary");
        RunGeneralFixture(context, Path.Combine(stage, "combat-entry"), GeneralRemainingHp1.Replace("__ENTRY__", game[entryStart..entryEnd], StringComparison.Ordinal), "CombatSettingEntryProbe.Run()", pin);
        var update = MethodFragment(view, "internal static void Update");
        var renderStart = update.IndexOf("            Ensure(root);", StringComparison.Ordinal); var updateCatch = update.LastIndexOf("        catch (Exception ex)", StringComparison.Ordinal);
        var animateLayout = animate.IndexOf("            var elapsed =", StringComparison.Ordinal); var animateCatch = animate.LastIndexOf("        catch (Exception ex)", StringComparison.Ordinal);
        var fieldsStart = view.IndexOf("    private static RuntimeObject? _point, _parent;", StringComparison.Ordinal); var fieldsEnd = view.IndexOf("    internal static void Update(", StringComparison.Ordinal);
        Check(renderStart > 0 && updateCatch > renderStart && animateLayout > 0 && animateCatch > animateLayout && fieldsStart >= 0 && fieldsEnd > fieldsStart,
            "Capture fixture replaces optional rendering only after the actual public-evidence and cleanup guards");
        var capture = GeneralRemainingHp2.Replace("__FIELDS__", view[fieldsStart..fieldsEnd], StringComparison.Ordinal)
            .Replace("__UPDATE__", update[..renderStart] + "            Rendered++;\n        }\n" + update[updateCatch..], StringComparison.Ordinal)
            .Replace("__ANIMATE__", animate[..animateLayout] + "            return;\n        }\n" + animate[animateCatch..], StringComparison.Ordinal)
            .Replace("__LOG__", MethodFragment(view, "private static void LogModel"), StringComparison.Ordinal)
            .Replace("__SERVER__", WithoutImports(ReadSource(context, "src/ServerFight.cs")), StringComparison.Ordinal)
            .Replace("__RESET__", MethodFragment(view, "internal static void ResetCapture"), StringComparison.Ordinal)
            .Replace("__DISPLAY_CLEAR__", displayClear, StringComparison.Ordinal)
            .Replace("__CLEAR__", Fragment(view, @"(?m)^    internal static void Clear\(\) \{ ClearDisplay\(\); ResetCapture\(\); \}", "scene clear resets display and capture"), StringComparison.Ordinal)
            .Replace("__COMBAT__", WithoutImports(ReadSource(context, "src/CombatAdvisor.cs")), StringComparison.Ordinal);
        RunGeneralFixture(context, Path.Combine(stage, "capture-lifetime"), capture, "FinalDamageUi.Run()", pin);
        Airbag(context, stage, native, pin);
        Console.WriteLine("Historical five-argument Content assertion superseded by the approved achievable-defense-face input; old raw damage-log strings superseded by current support/reason/status metadata. Public final-number and spectator privacy gates are unchanged.");
    }
}
