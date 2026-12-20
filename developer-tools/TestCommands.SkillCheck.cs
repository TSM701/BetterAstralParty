namespace BetterAstralParty.Development;

internal static partial class TestCommands
{
    // Skill Check Before Moving (issue #27, 2026-12-16): the native steps its lock leans on, and the feature against a stand-in
    // hand panel, since a lock left on would leave the player unable to move. Part of the card-target-buttons check.
    private static void SkillCheck(DevContext context, string stage, Action<string> pin)
    {
        using var native = Native(context);
        var types = native.MainModule.GetTypes().ToDictionary(type => type.FullName, StringComparer.Ordinal);
        const string panel = "UI.HandCardPanel", skill = "UI.UIHandCard_Com_Skill";
        string Body(string type, string method, int parameters) => Il(types[type].Methods.Single(candidate => candidate.Name == method && candidate.Parameters.Count == parameters));
        void Field(string type, string name, string fieldType) =>
            Check(types[type].Fields.Any(field => field.Name == name && field.FieldType.FullName == fieldType), "Native skill check field " + type + "." + name);
        Field("UI.UIHandCardPanel", "btn_Move", "FairyGUI.GButton"); Field("UI.UIHandCardPanel", "com_Skill", skill);
        Field(skill, "btn_Skill", "UI.UIHandCard_Button_Skill"); Field(skill, "image_Hover", "FairyGUI.GImage");
        Field("FairyGUI.EventListener", "_bridge", "FairyGUI.EventBridge"); Field("FairyGUI.EventBridge", "_isLocking", "System.Boolean");
        Check(Body("FairyGUI.EventBridge", "CallInternal", 1).Contains("::_isLocking", StringComparison.Ordinal), "A locked listener drops the click");

        // The button and its key end in the same listener, so one lock holds both.
        Pattern(Body(panel, "AddEvent", 0), @"UIHandCardPanel::btn_Move[\s\S]*?GObject::get_onClick[\s\S]*?HandCardPanel::OperatorDice\(\)[\s\S]*?EventListener::Add", "이동 rolls from its click listener");
        Pattern(Body(panel, "OnShortcutKeyDown", 1), @"ldc\.i4\.s 15\n[^\n]*GameSettings::GetShortcutKey[\s\S]*?UIHandCardPanel::btn_Move[\s\S]*?GObject::get_touchable[\s\S]*?GObject::get_onClick[\s\S]*?EventListener::Call", "Its key calls the same listener");
        Check(types["KeyboardType"].Fields.Single(field => field.Name == "Move").Constant is 15 && types["Core.GameSettings"].Methods.Single(method => method.Name == "GetShortcutKey").IsStatic, "이동's key binding");
        var rollers = types.Values.SelectMany(type => type.Methods).Where(method => method.HasBody && Il(method).Contains(panel + "::OperatorDice", StringComparison.Ordinal)).Select(method => method.Name).OrderBy(name => name, StringComparer.Ordinal);
        Check(rollers.SequenceEqual(new[] { "AddEvent", "RemoveEvent" }), "Nothing else rolls through the button");

        // What "the skill can still be used" reads, and the two locks the game keeps itself.
        Pattern(Body(panel, "DealUseEffectCard", 1), @"btn_Move[\s\S]*?set_touchable[\s\S]*?btn_Move[\s\S]*?EventListener::Release[\s\S]*?btn_Skill[\s\S]*?EventListener::Release[\s\S]*?Skill::SkillUsable[\s\S]*?btn_Skill[\s\S]*?set_touchable", "A turn opens with both buttons unlocked and the skill touchable only while usable");
        Pattern(Body(panel, "DealUseEffectCard", 1), @"ActionLogic::NotMove\n[^\n]*set_grayed[\s\S]*?btn_Skill[\s\S]*?set_touchable[\s\S]*?btn_Skill[\s\S]*?set_grayed", "And with the gray taken off what can be pressed");
        Contains(Body(panel, "OperatorDice", 0), new[] { "ActionLogic::get_playerAction", "ActionLogic::CardSN", "ActionLogic::throwDiceSn" }, "The game ignores 이동 until its turn is open");
        Pattern(Body(panel, "ForbidOperate", 0), @"btn_Skill[\s\S]*?EventListener::Retain[\s\S]*?btn_Move[\s\S]*?EventListener::Retain", "A card or the skill in use locks both buttons");
        Pattern(Body(panel, "OperatorDice", 0), @"btn_Skill[\s\S]*?set_touchable[\s\S]*?btn_Move[\s\S]*?set_touchable[\s\S]*?RequestThrowDiceC2S", "Rolling takes both buttons out of input first");
        Check(!Body(panel, "OnCompleteUseEffectC2S", 0).Contains("get_onClick", StringComparison.Ordinal) && !Body(panel, "OnCompleteThrowDiceC2S", 0).Contains("get_onClick", StringComparison.Ordinal), "The turn's time running out does not go through the button");
        Check(types["GameLogic.BattleLogic"].Properties.Any(property => property.Name == "curPlayerId" && property.PropertyType.FullName == "System.Int64")
            && types["GameLogic.RoomInfo"].Properties.Any(property => property.Name == "Round" && property.PropertyType.FullName == "System.Int32"), "The turn's player and round");
        Contains(Il(types["FairyGUI.Image"].Methods.Single(method => method.Name == "OnPopulateMesh")), new[] { "FairyGUI.Image::_fillMesh", "FairyGUI.FillMesh::OnPopulateMesh" }, "An image fills along its method");
        foreach (var name in new[] { "fillMethod", "fillAmount" }) Check(types["FairyGUI.GImage"].Methods.Any(method => method.Name == "set_" + name), "Native fill " + name);

        var source = ReadSource(context, "src/SkillCheckUi.cs"); var driver = ReadSource(context, "src/ModUi.cs");
        NoPattern(source, @"Call\(""Call""|OperatorDice|RequestThrowDice|FireClick", "The mod never moves for the player");
        Check(driver.IndexOf("SkillCheckUi.Tick();", StringComparison.Ordinal) > driver.IndexOf("PvpSafety.Poll()", StringComparison.Ordinal)
            && driver.Split("SkillCheckUi.Clear,").Length == 3, "It ticks in PvE and lets the button go with PvP and the core breaker");
        var code = String.Join("\n", new[] { ReadSource(context, "src/SkillCheckPlan.cs"), source }.Select(WithoutImports));
        RunGeneralFixture(context, Path.Combine(stage, "skill-check"), Template(context, "focus-tests/skill-check/RuntimeFixture.template.cs", pin).Replace("__SOURCE__", code, StringComparison.Ordinal), "BapSkillCheck.Check.Run()", pin);
    }
}
