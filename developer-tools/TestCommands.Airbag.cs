using Mono.Cecil;

namespace BetterAstralParty.Development;

internal static partial class TestCommands
{
    // Air Bag Effect (2026-12-19): what the game's show reads, since the effect sets that field, and the feature against a
    // stand-in fight. The pins of VictimHp, VictimDead and the shown hit are in remaining-hp-projection, which runs this.
    private static void Airbag(DevContext context, string stage, AssemblyDefinition native, Action<string> pin)
    {
        var types = native.MainModule.GetTypes().ToDictionary(type => type.FullName, StringComparer.Ordinal);
        string Body(string type, string method) => Il(types[type].Methods.Single(candidate => candidate.Name == method));
        const string director = "BattleShowDirector", role = "party.model.BattleRole";
        var readers = types.Values.SelectMany(type => type.Methods).Where(method => method.HasBody && method.DeclaringType.FullName != role && Il(method).Contains(role + "::get_IncHp", StringComparison.Ordinal))
            .Select(method => method.DeclaringType.FullName + "." + method.Name).Where(name => !name.Contains("Tutorial", StringComparison.Ordinal)).OrderBy(name => name, StringComparer.Ordinal).ToArray();
        Check(readers.SequenceEqual(new[] { director + ".VictimHp", director + ".VictimIncHp" }), "Only the show reads a fight's HP change: " + string.Join(", ", readers));
        Contains(Body("GameLogic.BattleFightData", "UpdateData"), new[] { "Battle::get_Defender", "BattleFightData::defenderInfo", "Battle::get_IsEnd" }, "Each fight message brings its own defender");
        // The dice step comes first, and what the hit decides only after the attack.
        var dice = Il(NativeAsyncMoveNext(native, director, "Dice_Show")); var show = Il(NativeAsyncMoveNext(native, director, "PK_SHow"));
        Pattern(dice, @"ldc\.i4\.1\n[^\n]*" + director + "::_pkShowProcess", "The dice step opens the result show");
        Check(!dice.Contains(director + "::VictimDead", StringComparison.Ordinal) && !dice.Contains(director + "::VictimIncHp", StringComparison.Ordinal), "The dice step reads no HP change");
        Pattern(show, @"ldc\.i4\.2\n[^\n]*_pkShowProcess[\s\S]*?BattleActor::PlayAttack\(\)[\s\S]*?" + director + @"::VictimDead\(\)[\s\S]*?" + director + @"::PlayDefenderDead[\s\S]*?BattleRole::get_ChainAttacker\(\)[\s\S]*?" + director + @"::PlayChainHit\(\)[\s\S]*?" + director + @"::PlayBattleDraw\(\)",
            "The attack, then the KO or the chain attack or the survived show");
        foreach (var (name, value) in new[] { ("ShowDice", 1), ("AttackerHit", 2), ("DefenderDead", 3), ("ChainHit", 4), ("BattleDraw", 5) })
            Check(types[director + "/PKShowProcess"].Fields.Single(field => field.Name == name).Constant is int constant && constant == value, "Native show step " + name);
        Pattern(Body("UI.UIFight_PlayerInfo", "ShowHitValue"), @"UIFight_Com_Defenser::HugeDamage[\s\S]*?Transition::Play[\s\S]*?UIFight_Com_Defenser::DamgeFloat[\s\S]*?Transition::Play", "The hit plays the damage number");
        Contains(Body("Core.Unit.BattleActor", "SetSortingOrder"), new[] { "BattleActor::actorRenderer", "GetComponent<UnityEngine.SpriteRenderer>" }, "A fighter is one sprite renderer");
        Contains(Body("FairyGUI.ShaderConfig", ".cctor"), new[] { "\"FairyGUI/Text\"", "\"FairyGUI/Image\"", "\"_ColorMatrix\"", "\"_ColorOption\"" }, "The game keeps the two shaders the glow uses and their filter");
        Check(Body("FairyGUI.MaterialManager", ".cctor").Contains("\"COLOR_FILTER\"", StringComparison.Ordinal), "The filter's keyword");
        Check(types["Core.Unit.BuffContainer"].Methods.Any(method => method.Name == "Contain" && method.Parameters.Count == 1 && method.Parameters[0].ParameterType.FullName == "System.Int32" && Il(method).Contains("BuffContainer::_buffDict", StringComparison.Ordinal)), "Held buffs, the hidden ones too");
        foreach (var (type, field) in new[] { ("Core.Unit.BattleProperty", "EnergyNum"), (director, "PKCamera"), ("Core.Unit.PKCameraManager", "PKMainCamera"), (director, "defendeId"), (director, "_defenderData"), ("GameLogic.FightLogic", "fightStatus") })
            Check(types[type].Fields.Any(candidate => candidate.Name == field), "Native field " + type + "." + field);

        var source = ReadSource(context, "src/AirbagShow.cs"); var art = ReadSource(context, "src/AirbagArt.cs"); var driver = ReadSource(context, "src/ModUi.cs");
        Check(source.Split(".Set(\"").Length == 2 && source.Contains("role.Set(\"IncHp\", 0);", StringComparison.Ordinal) && !source.Contains("SetField", StringComparison.Ordinal), "One field of the fight's message is all it sets");
        NoPattern(art, @"_native!?\.(sprite|color|sharedMaterial|material|sortingOrder|enabled|flipX|flipY)\s*=[^=]", "The game's renderer is only read");
        NoPattern(source + art, @"Request\w*\(|C2S", "Nothing is sent");
        Check(driver.IndexOf("AirbagShow.Tick();", StringComparison.Ordinal) > driver.IndexOf("PvpSafety.Poll()", StringComparison.Ordinal)
            && driver.Contains("AirbagShow.Tick(); GameUi.Tick();", StringComparison.Ordinal) && driver.Split("AirbagShow.Clear,").Length == 3, "It ticks in PvE before the damage view and goes with PvP and the core breaker");
        var code = String.Join("\n", new[] { ReadSource(context, "src/AirbagPlan.cs"), source }.Select(WithoutImports));
        RunGeneralFixture(context, Path.Combine(stage, "airbag"), Template(context, "focus-tests/airbag/RuntimeFixture.template.cs", pin).Replace("__SOURCE__", code, StringComparison.Ordinal), "BapAirbag.Check.Run()", pin);
    }
}
