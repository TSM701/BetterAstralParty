using System.Text.RegularExpressions;

namespace BetterAstralParty.Development;

internal static partial class TestCommands
{
    // Card Advice's plan and the moved cost capsule (2026-12-23): what they read of the game's card step, and how the game lets go
    // of a card it plays. Part of the card-target-buttons check.
    private static void CardPlanNative(DevContext context)
    {
        using var native = Native(context);
        var types = native.MainModule.GetTypes().ToDictionary(type => type.FullName, StringComparer.Ordinal);
        const string window = "UI.FightWindow", button = "UI.UIHandCard_Button_Card";
        string Body(string type, string method) => Il(NativeMethod(native, type, method));

        // One button shows one card after another: it is taken from the list, put on the panel and filled again.
        Contains(Body(window, "RendererCard"), new[] { "FightWindow::GetCardItem", "CardPool::Get(", "CardPool::Release(", "::InitData_BattleCard(", "::UpdateCustomPosition(", "::UpdateCustomRotation(" }, "The hand reuses its buttons");
        Contains(Body(button, "InitData_BattleCard"), new[] { "::set_sortingOrder(", "::set_visible(", "::set_touchable(", "UIHandCard_Button_Card::com_Card" }, "A filled button is shown and takes input again");
        Pattern(Body(button, "ZoomInCard"), @"ldc\.i4\.s 100\n[^\n]*set_sortingOrder[\s\S]*?::zoomInScale", "A card pointed at or held lies at sorting order 100, enlarged");
        // Playing a card: out of input, its face hidden 0.1 s later, the server asked after 0.4 s more.
        var played = Il(NativeAsyncMoveNext(native, window, "DragEndEvent"));
        Pattern(played, @"FightWindow::GetCost[\s\S]*?FightWindow::SetCardUseless[\s\S]*?ldc\.i4\.0\n[^\n]*GObject::set_touchable[\s\S]*?DelaySignalManager::Delay[\s\S]*?::com_Card\n[^\n]*ldc\.i4\.0\n[^\n]*GObject::set_visible[\s\S]*?DelaySignalManager::Delay[\s\S]*?HandCardData::Guid\n[^\n]*FightLogic::RequestBattleUseCardC2S",
            "The order in which a played card leaves");
        Contains(played, new[] { "GObject::GlobalToLocal", "GObject::get_actualWidth", "GObject::get_actualHeight" }, "The drop zone's bounds");
        Pattern(Il(NativeAsyncMoveNext(native, button, "UpdateUsableState")), @"ldc\.i4\.1\n[^\n]*GObject::set_touchable[\s\S]*?::enableUse\n[^\n]*::_EnableUse", "A card that cannot be played now still takes input");
        // The cost: a point turns to state 0 as it is spent.
        Pattern(Il(NativeAsyncMoveNext(native, window, "ShowCost")), @"UICom_CostPoint::CpTyper\n[^\n]*ldc\.i4\.0\n[^\n]*set_selectedIndex", "A spent point's state");
        Contains(Body(window, "get_AttackerResidueCost"), new[] { "BattleFightData::attackerInfo" }, "The cost left is the server's");

        // Every name the files read by reflection is there, as the kind of member they take it for (GObject.name was once a field read as a property).
        var owners = new[] { window, button, "UI.UIFightWindow", "UI.UIFight_Card", "UI.UIFight_Com_Cost", "UI.UIFight_Com_CardHotZone", "UI.UICom_Card", "UI.UICom_CostPoint", "FairyGUI.GObject", "FairyGUI.GComponent", "FairyGUI.Window",
            "UI.UIManager", "UI.UIExpressionListWindow", "BattleShowDirector", "Core.Unit.PKCameraManager", "UI.UIFight_PlayerInfo", "UI.UIFight_Com_Attacker", "UI.UIFight_Com_Defenser", "FairyGUI.DisplayObject", "FairyGUI.TextField", "FairyGUI.NGraphics", "FairyGUI.GTextField", "FairyGUI.GList", "FairyGUI.GImage", "FairyGUI.Controller", "FairyGUI.TextFormat", "FairyGUI.UIPackage" }.Select(name => types[name]).ToList();
        owners.AddRange(types.Values.Where(type => type.Name is "BattleFightData" or "BattleRole" or "HandCardData" or "BattlePlayerData" or "RoomPlayer" or "UICom_Card_Icon" or "UICom_CardIcon" or "BattleProperty" or "UIFight_Com_CardHotZone" or "BattleSceneController" or "UIFight_Com_Point"));
        owners.AddRange(owners.SelectMany(type => type.Fields).Where(field => field.Name == "com_CardIcon").Select(field => field.FieldType.Resolve()).ToArray());
        var stats = types["GameLogic.BattlePlayerData"].Properties.Single(property => property.Name == "Property").PropertyType.Resolve();
        owners.Add(stats); owners.AddRange(stats.Fields.Where(field => field.Name is "ATK" or "DEF").Select(field => field.FieldType.Resolve()));
        var inList = new[] { "Count", "get_Item" };
        var names = 0; var missing = new List<string>();
        foreach (var file in new[] { "src/CardPlanUi.cs", "src/PlanCapsule.cs", "src/CostCapsuleUi.cs", "src/CardDiceUi.cs", "src/ChoiceAdviceUi.cs" })
            foreach (Match read in Regex.Matches(ReadSource(context, file), @"\.(Field|SetField|Get|Set|Call|Result|FieldOf|GetPointerOf)(?:<[^>(]+>)?\((?:[a-z]+, )?""([A-Za-z_]+)"""))
            {
                var (kind, name) = (read.Groups[1].Value switch { "FieldOf" => "Field", "GetPointerOf" => "Get", "Result" => "Call", var other => other }, read.Groups[2].Value);
                if (inList.Contains(name, StringComparer.Ordinal)) continue;
                names++;
                if (!owners.Any(type => kind switch {
                    "Field" or "SetField" => type.Fields.Any(field => field.Name == name),
                    "Call" => type.Methods.Any(method => method.Name == name),
                    "Get" => type.Properties.Any(property => property.Name == name && property.GetMethod != null),
                    _ => type.Properties.Any(property => property.Name == name && property.SetMethod != null) })) missing.Add($"{Path.GetFileName(file)}: {kind} {name}");
            }
        Check(missing.Count == 0, "Native members behind the reads: " + String.Join(", ", missing.Distinct()));
        Check(names > 80, "The member scan saw the files");

        var driver = ReadSource(context, "src/ModUi.cs"); var hand = ReadSource(context, "src/CardUi.cs");
        Check(driver.Contains("CardResultClicks.Tick(); CostCapsuleUi.Tick();", StringComparison.Ordinal) && driver.Split("CardResultClicks.Clear, CostCapsuleUi.Clear,").Length == 3, "The cost capsule ticks in PvE and is given back with PvP and the core breaker");
        Check(Regex.IsMatch(MethodFragment(hand, "internal static void Clear"), @"CardPlanUi\.Clear\(\)") && hand.Contains("CardPlanUi.Tick();", StringComparison.Ordinal), "The card step's end takes the plan with it");
        foreach (var file in new[] { "src/CardPlanUi.cs", "src/PlanCapsule.cs", "src/CostCapsuleUi.cs", "src/CardPlan.cs" })
            NoPattern(ReadSource(context, file), @"RequestBattleUseCard|DragEndEvent""|""Call""|Set\(""(draggable|selected)""", "No card is played for the player: " + file);
    }
}
