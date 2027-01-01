using System.Text.RegularExpressions;
using Mono.Cecil;

namespace BetterAstralParty.Development;

internal static partial class TestCommands
{
    private static void PlayerIndicators(DevContext context, string stage, Dictionary<string, string> options, Action<string> pin)
    {
        using var native = Native(context);
        string Il(string type, string method, int argc) => Body(NativeMethod(native, type, method, argc));
        Check((int)native.MainModule.GetType("CharacterType").Fields.Single(field => field.Name == "Hero").Constant == 1, "Native player character type");
        var factory = Il("UI.UICom_AttrInfo", "CreateInstance", 0); Pattern(factory, "\"Common_Internal\"", "Native monster nameplate package"); Pattern(factory, "\"Com_AttrInfo\"", "Native monster nameplate resource");
        var layout = Il("UI.UIBattleInfoPanel", "UpdateAttrInfoPosition", 0); Pattern(Il("UI.UIBattleInfoPanel", "OnUpdate", 0), "::UpdateAttrInfoPosition", "Native per-frame plate position hook");
        Contains(layout, new[] { "::com_AttrInfos", "::GetOwnerPos", "::WorldToScreenPoint", "::UpdateOffset", "::UpdateGuideLine" }, "Native plate tracking/layout");
        Contains(Il("UI.UICom_AttrInfo", "GetOwnerPos", 0), new[] { "BattleProperty::HP", "::CharacterInst", "::IsHide" }, "Death/hidden player protections");
        // Hero clones live in an owned layer: native layout must only walk direct UICom_AttrInfo children,
        // and the mod reuses its exact lifts and per-plate helpers.
        Pattern(layout, @"::get_Item\(System.Int32\)\nIL_[0-9a-f]+: isinst UI.UICom_AttrInfo", "Native plate pass skips non-plate children");
        Pattern(layout, @"ldc.r4 200\n[\s\S]*ldc.r4 120\n", "Native plate and marker lifts");
        foreach (var name in new[] { "UpdateOffset", "UpdateGuideLine" })
            Check(NativeMethod(native, "UI.UICom_AttrInfo", name, 1).Parameters[0].ParameterType.FullName == "UnityEngine.Vector2", "Native plate helper signature: " + name);
        Pattern(layout, @"::get_canStep\(\)[\s\S]*::graph_ShowBuff", "Native step-phase buff hint gate");
        var publicBuffs = Il("Core.Unit.BuffContainer", "GetShowBuffs", 2); Pattern(publicBuffs, @"::get_IsShow\(", "Public effect visibility"); Pattern(publicBuffs, @"::get_IsShowIconProgressZero\(", "Public zero-progress effect filter");
        var description = Il("UI.UICom_AttrInfo", "OpenBuffInfo", 1); Pattern(description, "::GetShowBuffs", "Native description public buffs"); Pattern(description, "::RefreshMonsterInfo", "Native monster info"); NoPattern(description, "Request|RPC", "Native description no RPC");
        var popupMethod = NativeAsyncMoveNext(native, "UI.BattlePlayerInfoWindow", "RefreshMonsterInfo"); var popup = Body(popupMethod); NoPattern(popup, "Request|RPC", "Popup no RPC"); Pattern(popup, "::RefreshMonsterBuffList", "Native monster buff list");
        foreach (var name in new[] { "UpdateHP", "UpdateATK", "UpdateDEF", "UpdateExtraMovePoint", "SwitchInfo", "Dispose" }) NoPattern(Il("UI.UICom_AttrInfo", name, name == "UpdateHP" ? 2 : name == "Dispose" ? 0 : 1), "Request|RPC|AddListener|Delegate::Combine", "No plate update/dispose side effects: " + name);
        // LevelMove: what it reads of a player, and the table and texts of the level bonuses.
        ExactField(native, "GameLogic.BattlePlayerData", "player", "GameLogic.RoomPlayer"); ExactField(native, "GameLogic.RoomPlayer", "characterConfig", "CharacterHandle"); ExactField(native, "CharacterHandle", "Id", "System.Int32");
        ExactField(native, "Core.Unit.BattleProperty", "level", "Tools.ReadOnlyReactiveProperty`1<System.Int32>"); ExactMethod(native, "GameLogic.RoomPlayer", "get_PVEHeroLV", "System.Int32");
        Pattern(Il("GameLogic.RoomPlayer", "UpdateBattleData", 0), @"::get_HeroId\(\)[\s\S]*::characterConfig[\s\S]*PveHeroStrengthen::get_Level\(\)[\s\S]*::UpdatePVEHeroLV", "A player's character and PvE level are the server's");
        Pattern(Il("Core.Unit.BattleProperty", "get_ExtraMovePoint", 0), @"::ExtraAddMovePoint[\s\S]*::ExtraMinusMovePoint[\s\S]*: sub\n", "The shown extra move is the server's own two numbers");
        foreach (var table in new[] { "PVENurturance", "STRPVENurturance" }) Check(NativeMethod(native, "StaticConfigure", "get_" + table, 0) is { IsStatic: true, IsPublic: true } getter && getter.ReturnType.FullName == table + "Configure", "Native table " + table);
        foreach (var (type, name) in new[] { ("PVENurturanceConfigure", "get_EnhancementDict"), ("PVENurturanceEnhancementConfigure", "get_PVENurturanceEnhancementConfigureItems"), ("PVENurturanceEnhancementConfigureItem", "get_Lv"),
            ("PVENurturanceEnhancementConfigureItem", "get_DescriptionID"), ("STRPVENurturanceConfigure", "get_LocalDict"), ("STRPVENurturanceLocalConfigure", "get_Simplified") }) _ = NativeMethod(native, type, name, 0);
        // MoveRestore: the server's list the game leaves the move out of, and the game's own way to set the number, which the plates alone read.
        ExactField(native, "GameLogic.RoomPlayer", "Property", "Core.Unit.BattleProperty"); ExactMethod(native, "GameLogic.RoomPlayer", "get_Hero", "party.model.Hero");
        ExactMethod(native, "party.model.Hero", "get_AdditionAttrs", "Google.Protobuf.Collections.MapField`2<System.Int64,party.model.AdditionAttribute>"); ExactMethod(native, "party.model.AdditionAttribute", "get_MovePoint", "System.Int32");
        foreach (var name in new[] { "ExtraAddMovePoint", "ExtraMinusMovePoint" }) ExactField(native, "Core.Unit.BattleProperty", name, "Tools.ReadOnlyReactiveProperty`1<System.Int32>");
        Pattern(Il("Core.Unit.BattleProperty", "OnChangeExtraMovePoint", 2), @"::ExtraAddMovePoint\nIL_[0-9a-f]+: ldarg.1\n[\s\S]*::ExtraMinusMovePoint\nIL_[0-9a-f]+: ldarg.2\n[\s\S]*UICom_AttrInfo::UpdateExtraMovePoint", "Native setter of the extra move: added, then taken off");
        Check(native.MainModule.GetTypes().SelectMany(type => type.Methods).Where(method => method.HasBody && method.Body.Instructions.Any(step => step.Operand is MethodReference { Name: "get_ExtraMovePoint" })).Select(method => method.Name).Order().SequenceEqual(new[] { "OnChangeExtraMovePoint", "ShowAttrInfo" }), "The plates alone read the extra move");
        // Native road teardown removes upgrade tips from com_UpgradeTips only, then clears its list, so the zoom layer
        // disposes adopted tips the list no longer holds.
        Pattern(Il("UI.BattleInfoPanel", "RemoveUpgradeTips", 1), @"::com_UpgradeTips\nIL_[0-9a-f]+: ldarg.1\nIL_[0-9a-f]+: ldc.i4.1\nIL_[0-9a-f]+: callvirt [^\n]*GComponent::RemoveChild", "Native upgrade tip removal");
        Pattern(Il("Core.RoadLineManager", "DestroyRoad", 0), @"::RemoveUpgradeTips[\s\S]*::UpgradeTips\nIL_[0-9a-f]+: callvirt [^\n]*UIBattleInfo_Com_UpgradeTips>::Clear", "Native road teardown clears its tip list");
        Contains(ReadSource(context, "src/FieldStatePlates.cs"), new[] { "FindClass(\"Core\", \"RoadLineManager\")", "Field(\"UpgradeTips\")", "GameUi.Dispose(tip)" }, "Adopted upgrade tips follow native removal");
        // Player list tabs also hang under the encounter screen's own Com_PlayerInfo copies, whose data RefreshPlayerInfo fills.
        var launchPk = native.MainModule.GetType("UI.UIFight_LaunchPK");
        Check(Enumerable.Range(1, 4).All(slot => launchPk.Fields.Single(field => field.Name == "com_P" + slot).FieldType.FullName == "FairyGUI.GButton")
            && native.MainModule.GetType("UI.UICom_PlayerInfo").Fields.Single(field => field.Name == "_playerData").FieldType.FullName == "GameLogic.BattlePlayerData", "Encounter screen player bars");
        Pattern(Il("UI.FightWindow", "RefreshPlayerInfo", 0), @"UIFight_LaunchPK::com_P1\nIL_[0-9a-f]+: castclass UI.UICom_PlayerInfo", "Encounter screen bars are Com_PlayerInfo");
        Pattern(Il("UI.FightWindow", "RefreshPlayerInfo", 2), @"UICom_PlayerInfo::RefreshData\(GameLogic.BattlePlayerData\)", "Encounter screen fills its player bars");
        // The coin transfer window lists its own Com_PlayerInfo copies.
        Check(native.MainModule.GetType("UI.UIATMWindow").Fields.Single(field => field.Name == "list_Players").FieldType.FullName == "FairyGUI.GList"
            && native.MainModule.GetType("UI.UIATM_Button_RoleHeadshot").Fields.Single(field => field.Name == "com_playerInfo").FieldType.FullName == "FairyGUI.GButton", "Coin transfer player list");
        Pattern(Body(NativeAsyncMoveNext(native, "UI.ATMWindow", "RendererTargetPlayers")), @"UIATM_Button_RoleHeadshot::com_playerInfo\nIL_[0-9a-f]+: castclass UI.UICom_PlayerInfo[\s\S]*UICom_PlayerInfo::RefreshData", "Coin transfer fills its player bars");
        Contains(ReadSource(context, "src/PlayerBars.cs"), new[] { "\"ATMWindow\"", "?.Field(\"list_Players\")", "?.Field(\"com_playerInfo\")" }, "Player bars follow the coin transfer copies");
        Contains(ReadSource(context, "src/PlayerTabUi.cs"), new[] { "foreach (var (owner, player) in PlayerBars.Find(logic!))" }, "Player list tabs hang under every player bar copy");
        // BOT Marker (2026-12-08): the native offline icon shows BattleProperty.Online, which the server player's OffLine sets, on
        // the bar's isOnline controller (index 3); RoomPlayer.IsBot is the server player's own flag.
        Contains(Il("UI.UICom_PlayerInfo", "SetOnlineStatus", 0), new[] { "UICom_PlayerInfo::isOnline", "BattlePlayerData::get_Property()", "BattleProperty::Online", "ReadOnlyReactiveProperty`1<System.Boolean>::get_Value()", "Controller::set_selectedIndex" }, "Native offline icon follows BattleProperty.Online");
        Pattern(Il("UI.UICom_PlayerInfo", "ConstructFromXML", 1), @"ldc.i4.3\nIL_[0-9a-f]+: call [^\n]*GetControllerAt\(System.Int32\)\nIL_[0-9a-f]+: stfld FairyGUI.Controller UI.UICom_PlayerInfo::isOnline", "The offline icon's controller");
        Pattern(Il("Core.Unit.BattleProperty", "UpdateBattleData", 2), @"BattleProperty::Online\nIL_[0-9a-f]+: ldarg.2\nIL_[0-9a-f]+: callvirt System.Boolean party.model.Player::get_OffLine\(\)\nIL_[0-9a-f]+: ldc.i4.0\nIL_[0-9a-f]+: ceq", "Online is the server player's OffLine inverted");
        Contains(Il("GameLogic.RoomPlayer", "get_IsBot", 0), new[] { "RoomPlayer::serverPlayer", "party.model.Player::get_IsBot()" }, "RoomPlayer.IsBot is the server player's flag");
        Contains(Il("GameLogic.RoomPlayer", "get_Id", 0), new[] { "RoomPlayer::serverPlayer", "party.model.Player::get_Id()" }, "Replacement keeps the server player identity");
        ExactMethod(native, "party.model.Room", "get_Id", "System.Int64");
        ExactMethod(native, "party.model.Room", "get_StartTime", "System.Int64");
        ExactMethod(native, "GameLogic.WatchLogic", "PlayerIsWatcher", "System.Boolean");
        ExactMethod(native, "GameLogic.Replay.ReplaySession", "get_IsReplay", "System.Boolean");
        var playerInfo = native.MainModule.GetType("UI.UICom_PlayerInfo");
        Check(playerInfo.Fields.Single(field => field.Name == "txt_PlayerName").FieldType.FullName == "FairyGUI.GTextField"
            && playerInfo.Fields.Single(field => field.Name == "isOnline").FieldType.FullName == "FairyGUI.Controller"
            && native.MainModule.GetType("Core.Unit.BattleProperty").Fields.Single(field => field.Name == "Online").FieldType.FullName == "Tools.ReadOnlyReactiveProperty`1<System.Boolean>", "BOT Marker native fields");
        Contains(ReadSource(context, "src/BotMarkerUi.cs"), new[] { "PlayerBars.Find(logic)", "player!.Get<bool>(\"IsBot\")", "Field(\"Online\")?.Get<bool>(\"Value\")",
            "Get<long>(\"StartTime\")", "Get<bool>(\"IsReplay\") == false", "Call(\"PlayerIsWatcher\")?.Value<bool>() == false",
            "_roster!.Marked(id, isBot, online)", "if (simulated >= 0) marked = simulated == 0", "Simulated.Clear()",
            "if (players.Count != 0) _roster!.Save();",
            "owner.Call(\"GetChild\", \"n85\")", "owner.Call(\"GetChild\", \"n86\")", "if (!Compatibility.Allowed(Feature)) { if (Bars.Count > 0) Clear(); return; }", "catch (Exception ex) { Compatibility.Block(Feature, ex, Clear); }" },
            "BOT Marker reads the native icon's source, latches people and gives the native icon back on a preview or failure");
        // Issue #17: a two-digit count wrapped in its narrow label and showed only "1".
        Contains(ReadSource(context, "src/PlayerTabUi.cs"), new[] { "foreach (var label in new[] { tab.Hand, tab.Role, tab.Skill }) { label.Set(\"singleLine\", true); label.Set(\"autoSize\", 3); }" }, "Player list tab count, role and turns stay on one line and shrink");
        // Skill cooldown (draft A5, 2026-10-31): the player info window's own values, its turn colour and its stopwatch.
        Contains(Il("UI.BattlePlayerInfoWindow", "GetSkillInfo", 1), new[] { "RoomPlayer::GetBattleActiveSkillId()", "SkillInfoConfigure::get_Round()", "BattleProperty::activeSkillCD" }, "Native skill cooldown values");
        Contains(Il("UI.UIHelper", "GetSkillConfigs", 3), new[] { "SkillConfigure::get_InfoDict()", "SkillInfoConfigure::get_IsShow()" }, "Native window lists shown skills only");
        Pattern(Il("UI.BattlePlayerInfoWindow", "RefreshActiveSkillCD", 2), @"::SkillType\nIL_[0-9a-f]+: ldc.i4.1\n[\s\S]*""\[color=#7FFD37\]""[\s\S]*UIBattlePlayerInfo_Com_Skill::txt_CD", "Native active skill countdown colour");
        Contains(ReadSource(context, "src/PlayerTabUi.cs"), new[] { "\"[color=#7FFD37]{0}[/color]/{1}\"", "Call(\"GetBattleActiveSkillId\")", "Field(\"activeSkillCD\")?.Get<int>(\"Value\")",
            "!config.Get<bool>(\"IsShow\") || config.Get<int>(\"SkillType\") != 1", "NativeUi.Icon(tab.Panel, \"时间\"" }, "Player list tab turns follow the native window");
        // Everybody's turns from the game's own countdown, nothing asked of the server (user-directed 2026-12-24): the tab's
        // request met the end of a match five times and the game showed error 11001. It rests on the game's 2026-12-08 update,
        // before which UpdateBaseAttr set the countdown only behind AccountLogic.IsSelf and a round start brought the
        // receiver's own map alone. If one of these fails after a game update, others' turns are late or wrong again.
        Contains(Body(NativeAsyncMoveNext(native, "GameLogic.BattleLogic", "OnRoundStartS2CServerCallBack")), new[] { "RoundStartS2C::get_PlayerSkillCds()", "HeroSkillCds::get_PlayerId()", "HeroSkillCds::get_SkillCds()", "Character::UpdateActiveSkillCD" }, "Round start gives each player its own skill map");
        Pattern(Il("Core.Unit.Character", "UpdateActiveSkillCD", 1), @"BattleLogic::GetPlayerDataById[\s\S]*ldc.i4.0\n[^\n]*::GetValueOrDefault<[^\n]*\n[^\n]*BattleProperty::UpdateSkillCD\(System.Int32\)", "A skill map sets the player's countdown, 0 when the skill is not in it");
        Contains(Body(NativeAsyncMoveNext(native, "GameLogic.CardLogic", "TriggerSkill")), new[] { "BattleLogic::GetPlayerDataById(System.Int64)", "Character::UpdateActiveSkillCD" }, "A skill use sets its user's countdown");
        Pattern(Body(NativeAsyncMoveNext(native, "GameLogic.BattleLogic", "UpdateBaseAttr")), @"HeroAttrEffect::get_Cd\(\)\n[^\n]*: brfalse[^\n]*\n(?:(?![^\n]*(?:IsSelf|: b[a-z.]+ IL_))[^\n]*\n)+[^\n]*BattleProperty::UpdateSkillCD\(System.Int32\)", "A cooldown change is applied to whichever player it names, not to the local one alone");
        foreach (var (type, label) in new[] { ("GameLogic.BattleLogic", "Cards, chips and buffs"), ("GameLogic.LandBuildingLogic", "Buildings") })
            Pattern(Body(NativeAsyncMoveNext(native, type, "UpdateAllHeroAttr")), @"HeroAttrEffect::get_PlayerId\(\)[\s\S]*BattleLogic::GetPlayerDataById[\s\S]*BattleLogic::UpdateBaseAttr\(", label + " change the player each effect names");
        Contains(Body(NativeAsyncMoveNext(native, "GameLogic.ActionLogic", "TryShowMoveSkillEffect")), new[] { "HeroSkillMoveEffectS2C::get_EffectData()", "ActionLogic::OnUpdateHeroAttrS2CServerCallBack" }, "Effects met on a move are applied like the others");
        string FieldType(TypeDefinition type, string name) => type.Fields.Single(field => field.Name == name).FieldType.FullName;
        Contains(ReadSource(context, "src/PlayerTabUi.cs"), new[] { "try { cooldown = Cooldown(player); }\n            catch (Exception ex) { Compatibility.Block(SkillFeature, ex); }",
            "return total > 0 && left >= 0 ? (left, total) : null;" }, "Player list tab shows the game's countdown as it is");
        foreach (var file in Directory.GetFiles(Path.Combine(context.Root, "src"), "*.cs"))
            NoPattern(File.ReadAllText(file), "GetHeroInfoC2S", "No request for a player's info, which the server refuses with 11001 once the match is over: " + Path.GetFileName(file));
        // A fight status a match left set (its stage open when it ended) is no fight once the fight window is gone (2026-12-13).
        Contains(ReadSource(context, "src/GameUi.cs"), new[] { "internal static bool FightOn(RuntimeObject? logic)", "Field<bool>(\"fightStatus\") != true) return false;",
            "Visible(RuntimeObject.StaticField(_windowsClass, \"_inst\")?.Field(\"_cachedFightWindow\"))" }, "A fight on screen needs the fight window");
        // Pick & Buy All (2026-12-08): the exchange shop becomes currentPanel when shown, its tab 2 is the Star Coin Store with Buy
        // All, and each purchase's reward waits in BagLogic's queue (ShowReward, then ApplyBagItemChange) behind the window on
        // screen. The first one-argument RewardWindow.ShowReward is the BagItemChangeS2C one, which RuntimeObject's lookup by name
        // and argument count picks when the feature hands it a waiting reward.
        var exchange = native.MainModule.GetType("UI.StoreExchangePanel"); var exchangeUi = native.MainModule.GetType("UI.UIStoreExchangePanel");
        Check(Body(NativeAsyncMoveNext(native, "UI.UIManager", "ShowPanel")).Contains("UIManager::set_currentPanel", StringComparison.Ordinal)
            && FieldType(exchange, "GoodsDatas") == "System.Collections.Generic.List`1<GameLogic.BaseGoodsData>" && FieldType(exchange, "curShopData") == "UI.ShopTypeData"
            && FieldType(native.MainModule.GetType("UI.ShopTypeData"), "tabType") == "ShopTabType"
            && FieldType(exchangeUi, "btn_BuyAll") == "UI.UIStoreExchange_Exchange_Button_BuyAll" && FieldType(exchangeUi, "list_ExchangeGoods") == "FairyGUI.GList"
            && FieldType(native.MainModule.GetType("GameLogic.BagLogic"), "_pendingRewardPresentations") == "System.Collections.Generic.Queue`1<System.ValueTuple`4<party.protocol.BagItemChangeS2C,party.protocol.UseTreasureAutoTransformS2C,System.Boolean,Cysharp.Threading.Tasks.UniTask`1<System.Boolean>>>"
            && native.MainModule.GetType("UI.RewardWindow").Methods.First(method => method.Name == "ShowReward" && method.Parameters.Count == 1).Parameters[0].ParameterType.FullName == "party.protocol.BagItemChangeS2C",
            "Pick & Buy All: the exchange shop panel, its tab and Buy All, the reward queue and the ShowReward overload");
        Pattern(Body(NativeAsyncMoveNext(native, "GameLogic.BagLogic", "ScheduleRewardPresentation")), @"RewardWindow::ShowReward\(party.protocol.BagItemChangeS2C\)[\s\S]*BagLogic::ApplyBagItemChange\(", "A shown reward applies its bag change after ShowReward");
        Contains(ReadSource(context, "src/PickBuyAllUi.cs"), new[] { "panel?.TypeName == \"StoreExchangePanel\" && panel.Field(\"curShopData\")?.Field<int>(\"tabType\") == StarShopTab",
            "if (change == null || next.Field(\"Item2\") != null || !next.Field<bool>(\"Item3\")) break;", "window.Call(\"ShowReward\", change);\n            pending.Call(\"Dequeue\");\n            bag.Call(\"ApplyBagItemChange\", change);" },
            "Pick & Buy All finds tab 2 and takes only shown bag changes, in the game's order");
        // Pick & Buy All's card holds the store's Esc (2026-12-15): StorePanel.OnKeyDown leaves the shop on Esc (27) only while its
        // _FocusStatus is set and it is UIManager.storePanel, and BasePanel.Show and ResumeFocus set the flag again.
        Pattern(Body(NativeMethod(native, "UI.StorePanel", "OnKeyDown")), @"ldfld System.Boolean UI.BasePanel`1<UI.UIStorePanel>::_FocusStatus\n[\s\S]*UIManager::get_storePanel\(\)[\s\S]*ldc.i4.s 27\n[\s\S]*UIStorePanel::btn_Return[\s\S]*StorePanel::ReturnPanel\(\)", "The store leaves on Esc only while its focus flag is set");
        Pattern(Body(NativeMethod(native, "UI.BasePanel`1", "ResumeFocus")), @"ldc.i4.1\nIL_[0-9a-f]+: stfld System.Boolean UI.BasePanel`1<T>::_FocusStatus", "A panel's ResumeFocus sets its focus flag");
        Contains(ReadSource(context, "src/PickBuyAllUi.cs"), new[] { "?.Get(\"storePanel\");", "store.SetField(\"_FocusStatus\", false);", "if (_card != null) HoldEsc(); else ReturnEsc();" },
            "Pick & Buy All holds the store's Esc while its card shows");
        Contains(ReadSource(context, "src/PickBuyAllUi.cs"), new[] { "if (_batch != null) _mergeUntil = Time.unscaledTime + 3f;\n        _batch = null;" }, "A purchase cut off by Clear stops merging rewards 3 s later, as Finish does");
        // Copy Room ID & Password and Remember Room Settings (issue #23, 2026-12-10).
        var roomDefaults = native.MainModule.GetType("GameLogic.RoomDefaultSetting"); var roomSetting = native.MainModule.GetType("UI.UICom_RoomSetting");
        Check(FieldType(native.MainModule.GetType("GameLogic.RoomLogic"), "roomController") == "GameLogic.RoomController"
            && FieldType(native.MainModule.GetType("GameLogic.RoomController"), "roomDefaultSetting") == "GameLogic.RoomDefaultSetting"
            && FieldType(roomDefaults, "RoomPassword") == "System.String", "Remember Room Settings: the session's room defaults and where they live");
        foreach (var (value, flag, setter) in new[] { ("RoomMapId", "_roomMapInitialized", "UpdateRoomMapId"), ("RoomThinkTimeIndex", "_roomThinkTimeInitialized", "UpdateRoomThinkTimeIndex"),
            ("RoomGameSpeedIndex", "_roomGameSpeedInitialized", "UpdateRoomGameSpeedIndex"), ("RoomLabelIndex", "_roomLabelInitialized", "UpdateRoomLabelIndex"),
            ("RoomUpgrade", "_roomUpgradeInitialized", "UpdateRoomUpgradeIndex"), ("RoomDifficulty", "_roomDifficultyInitialized", "UpdateRoomDifficulty") })
        {
            Check(FieldType(roomDefaults, value) == "System.Int32" && FieldType(roomDefaults, flag) == "System.Boolean", "Remember Room Settings: " + value + " and its flag");
            Pattern(Il("GameLogic.RoomDefaultSetting", setter, 1), @"stfld System.Int32 GameLogic.RoomDefaultSetting::" + value + @"\n[\s\S]*stfld System.Boolean GameLogic.RoomDefaultSetting::" + flag,
                "Remember Room Settings: " + setter + " sets the value and its flag");
        }
        Pattern(Il("GameLogic.RoomDefaultSetting", "UpdateRoomPassword", 1), "stfld System.String GameLogic.RoomDefaultSetting::RoomPassword", "Remember Room Settings: the password setter");
        // A restored index the list no longer offers falls back to the game's default; a missing map id to the first map.
        Pattern(Body(NativeMethod(native, "GameLogic.RoomDefaultSetting", "GetAvailableIndex")), @"RoomDefaultSetting::IsAvailableIndex[\s\S]*ldarg.2\n[^\n]*ret", "Remember Room Settings: unavailable index falls back");
        Pattern(Il("UI.UICom_RoomSetting", "GetMapIndexByMapId", 1), @"ldc.i4.0\n[^\n]*ret$", "Remember Room Settings: a missing map id shows the first map");
        Pattern(Body(NativeMethod(native, "UI.UICom_RoomSetting", "Create_Refresh")), @"RoomDefaultSetting::GetRoomPassword[\s\S]*RoomDefaultSetting::GetRoomMapId[\s\S]*RoomDefaultSetting::GetRoomThinkTimeIndex",
            "Remember Room Settings: the create screen fills itself from the room defaults");
        // com_SetRoom is declared a plain component; the panel's own GetRoomSetting casts it.
        Pattern(Body(NativeMethod(native, "UI.RoomWaitPanel", "GetRoomSetting")), @"UIRoomWaitPanel::com_SetRoom\n[^\n]*castclass UI.UICom_RoomSetting", "Copy Room ID & Password: the room screen's settings block");
        Check(FieldType(roomSetting, "txt_RoomId") == "FairyGUI.GTextField" && FieldType(roomSetting, "txtField_PSW") == "FairyGUI.GTextInput", "Copy Room ID & Password: the ID label and password input");
        Check(NativeMethod(native, "GameLogic.RoomInfo", "get_Id").ReturnType.FullName == "System.Int64" && NativeMethod(native, "GameLogic.RoomInfo", "get_Pwd").ReturnType.FullName == "System.String",
            "Copy Room ID & Password: the room's Id and Pwd");
        Pattern(Body(NativeMethod(native, "UI.UICom_RoomSetting", "Wait_Refresh")), @"RoomInfo::get_Id[\s\S]*RoomInfo::get_Pwd", "Copy Room ID & Password: the room screen shows the room's own Id and Pwd");
        Pattern(Body(NativeMethod(native, "UI.SettingWindow", "CopyUID")), @"GUIUtility::set_systemCopyBuffer[\s\S]*ldc.i4 1009\n[^\n]*ldc.i4.s 55\n[^\n]*UIHelper::GetLocal[\s\S]*ldc.r4 1.5\n[^\n]*SystemTipsWindow::ShowTips",
            "Copy Room ID & Password: the settings window's UID copy, whose clipboard call and tip the buttons reuse");
        // ShowTips(Int32, Single) comes before ShowTips(String, Single): a call by name and count bound the first and threw on the
        // string (found 2026-12-10 before the first in-game press), so the buttons name the string overload's types.
        Check(string.Join("|", native.MainModule.GetType("UI.SystemTipsWindow").Methods.Where(method => method.Name == "ShowTips")
            .Select(method => string.Join(",", method.Parameters.Select(parameter => parameter.ParameterType.FullName)))) == "System.Int32,System.Single|System.String,System.Single",
            "Copy Room ID & Password: the tip window's two ShowTips, the Int32 one first");
        Contains(ReadSource(context, "src/RoomCopyUi.cs"), new[] { "private static readonly string[] TipTypes = { \"System.String\", \"System.Single\" };",
            "?.CallOverload(\"ShowTips\", TipTypes, tip, 1.5f);" }, "Copy Room ID & Password shows the tip through the string overload");
        Contains(ReadSource(context, "src/RoomMemory.cs"), new[] { "if (RoomMemoryPlan.Fresh(first)) Restore(setting, RoomMemoryPlan.Parse(Plugin.RememberedRoom.Value));\n            _last = Read(setting);\n            return;",
            "int? Value(int i) => setting.Field<bool>(Fields[i].Flag) ? setting.Field<int>(Fields[i].Value) : null;" },
            "Remember Room Settings restores into a fresh instance, never saves from it, and reads a choice only once its flag is set");
        Contains(ReadSource(context, "src/RoomCopyUi.cs"), new[] { "panel?.TypeName == \"RoomWaitPanel\" ? panel.Get(\"ui\")?.Field(\"com_SetRoom\")", "var password = room.Get(\"Pwd\")?.String() ?? \"\";",
            "room.Get<long>(\"Id\").ToString(CultureInfo.InvariantCulture)", "Plugin.Diagnostics.Write(\"roomCopy.copy kind=\" + kind); // never the value" },
            "Copy Room ID & Password: the room screen only, values from the room, never logged");
        // Option 1 narrows the role label beside the skill part: the label hands its new size to its shrinking text, which
        // marks itself for a re-fit on its next redraw.
        Pattern(Il("FairyGUI.GTextField", "HandleSizeChanged", 0), @"ldc.i4.2\nIL_[0-9a-f]+: bne.un.s (IL_[0-9a-f]+)\n[\s\S]*\n\1: ldarg.0\nIL_[0-9a-f]+: call FairyGUI.DisplayObject FairyGUI.GObject::get_displayObject\(\)\n(IL_[0-9a-f]+: [^\n]*\n){4}IL_[0-9a-f]+: callvirt System.Void FairyGUI.DisplayObject::SetSize\(System.Single,System.Single\)", "Shrinking label passes a new size to its text");
        Pattern(Il("FairyGUI.TextField", "OnSizeChanged", 0), @"TextField::_autoSize\nIL_[0-9a-f]+: ldc.i4.3\nIL_[0-9a-f]+: beq.s (IL_[0-9a-f]+)\n[\s\S]*\n\1: ldarg.0\nIL_[0-9a-f]+: ldc.i4.1\nIL_[0-9a-f]+: stfld System.Boolean FairyGUI.TextField::_textChanged", "Shrinking text re-fits after a size change");
        Contains(ReadSource(context, "src/PlayerTabUi.cs"), new[] { "tab.Role.Call(\"SetSize\", RolePart(skill) - Inset * 2, Height);" }, "Player list tab role label follows its part's width");
        Contains(ReadSource(context, "src/PlayerTabUi.cs"), new[] { "Color.Lerp(roleFormat.Field<Color>(\"color\"), Color.white, RoleLighten)", "roleFormat.SetField(\"outlineColor\", Color.black);", "roleFormat.SetField(\"bold\", true);", "roleFormat.SetField(\"outline\", RoleStroke);", "RoleLighten = 0.6f, RoleStroke = 1.6f" },
            "Player list tab role: player colour lightened 60 % with a black outline (option C)");
        var common = Path.Combine(context.Root, ".research/ui-assets/Common_fui.bytes"); pin(common);
        Check(System.Text.Encoding.UTF8.GetString(File.ReadAllBytes(common)).Contains("时间", StringComparison.Ordinal), "Native stopwatch art (Common/时间)");
        // Picking a player moves the selectable buttons out of com_Container into com_Empty.
        Pattern(Il("UI.UIBattleInfo_Com_Player", "AdjustPlayerParent", 2), @"UIBattleInfo_Com_Player::com_Empty\nIL_[0-9a-f]+: ldarg.1\nIL_[0-9a-f]+: callvirt [^\n]*GComponent::AddChild", "Player selection moves bars into com_Empty");
        Contains(ReadSource(context, "src/PlayerBars.cs"), new[] { "if (container != null)", "?.Field(\"com_LaunchPK\")", "launch!.Field(\"com_P\" + slot)", "owner?.Field(\"_playerData\")" }, "Player bars follow the encounter screen copies");
        var source = ReadSource(context, "src/PlayerIndicatorUi.cs"); var list = Il("UI.BattlePlayerInfoWindow", "RefreshMonsterBuffList", 3);
        Contains(source, new[] { "Call(\"UpdateOffset\", target)", "Call(\"UpdateGuideLine\", point)", "PlateLift = 200f, MarkerLift = 120f", "FieldZoomUi.IndicatorScale", "Plugin.IndicatorHeight.Value" }, "Owned hero plate layout");
        // Monster plate zoom-follow: native plates move into an owned layer the native pass skips; a hidden owned
        // direct child keeps receiving the native long-press SwitchMonsterInfo state.
        Pattern(Il("UI.UIBattleInfoPanel", "SwitchMonsterInfo", 1), @"::com_AttrInfos\n[\s\S]*::_children[\s\S]*isinst UI.UICom_AttrInfo[\s\S]*::SwitchInfo\(System.Boolean\)", "Native long-press info walks direct plate children");
        Contains(Il("UI.UICom_AttrInfo", "SwitchInfo", 1), new[] { "::ShowInfo", "set_selectedIndex" }, "Native plate info state is the ShowInfo controller");
        Pattern(Il("UI.UICom_AttrInfo", "get_PlayerData", 0), @"::_PlayerId\n[\s\S]*::GetPlayerDataById\(System.Int64\)", "Plate owner resolves from _PlayerId");
        Check(native.MainModule.GetType("UI.UICom_AttrInfo").Fields.Single(field => field.Name == "_PlayerId").FieldType.FullName == "System.Int64", "Native plate owner id is Int64");
        var monsters = ReadSource(context, "src/FieldMonsterPlates.cs");
        Contains(monsters, new[] { "PlateLift = 200f, MarkerLift = 120f", "Call(\"UpdateOffset\", target)", "Call(\"UpdateGuideLine\", point)", "Math.Abs(scale - 1f) > 0.01f", "_parent!.Call(\"AddChild\", ui)", "ui.Call(\"SwitchInfo\", info == 1)" }, "Monster plates follow zoom and return to com_AttrInfos");
        NoPattern(monsters, "IndicatorHeight", "Monster dot height stays native");
        Contains(ReadSource(context, "src/FieldZoomUi.cs"), new[] { "FieldMonsterPlates.Tick(IndicatorScale);", "Attempt(FieldMonsterPlates.Clear);" }, "Zoom drives and clears the monster plate layer");
        // Settings marker slider: exact native GSlider members the mod writes (value/max are properties, changeOnClick a field).
        var slider = native.MainModule.GetType("FairyGUI.GSlider");
        foreach (var name in new[] { "set_max", "set_value" })
            Check(slider.Methods.Single(method => method.Name == name).Parameters.Single().ParameterType.FullName == "System.Double", "Native slider setter ABI: " + name);
        Check(slider.Methods.Single(method => method.Name == "get_value").ReturnType.FullName == "System.Double", "Native slider value getter ABI");
        Check(slider.Fields.Single(field => field.Name == "changeOnClick") is { IsPublic: true, IsStatic: false } click && click.FieldType.FullName == "System.Boolean"
            && !slider.Methods.Any(method => method.Name == "set_changeOnClick"), "Native slider changeOnClick is a public field");
        Check(slider.Fields.Single(field => field.Name == "_barMaxWidth") is { IsStatic: false } barWidth && barWidth.FieldType.FullName == "System.Single", "Native slider bar width field");
        Check(slider.Fields.Single(field => field.Name == "_gripObject") is { IsStatic: false } gripField && gripField.FieldType.FullName == "FairyGUI.GObject", "Native slider grip field");
        // Default markers are translucent copies of the star grip where the grip would sit at the default, under the real grip.
        Check(slider.Fields.Single(field => field.Name == "_barObjectH").FieldType.FullName == "FairyGUI.GObject", "Native slider bar field");
        var markSource = ReadSource(context, "src/ModUi.cs");
        Contains(markSource, new[] { "NativeUi.Create(\"Setting\", \"Setting_Com_Slider_grip\")", "SliderEntry(action).DefaultValue", "mark.Set(\"alpha\", DefaultMarkAlpha);",
            "grip.Get<float>(\"x\") - bar.Get<float>(\"width\") + ratio * slider.Field<float>(\"_barMaxWidth\"), grip.Get<float>(\"y\")",
            "slider.Call(\"AddChildAt\", mark, slider.Call(\"GetChildIndex\", grip)!.Value<int>());" }, "Settings sliders mark their default with a ghost grip");
        Check(markSource.IndexOf("slider.Set(\"value\", (double)(SliderValue(action) - min));", StringComparison.Ordinal)
            < markSource.IndexOf("AddDefaultMark(slider, action, min, max);", StringComparison.Ordinal), "Default marker is placed after the slider shows its value");
        // Drags follow the pointer 1:1 and snap to the default nearby; the native grip drag stays off meanwhile.
        Check(slider.Fields.Single(field => field.Name == "canDrag").FieldType.FullName == "System.Boolean", "Native slider canDrag field");
        Pattern(Il("FairyGUI.GSlider", "__gripTouchBegin", 1), @"ldc.i4.1\nIL_[0-9a-f]+: stfld System.Boolean FairyGUI.GSlider::canDrag", "Native grip press re-enables its drag");
        Pattern(Il("FairyGUI.GSlider", "__gripTouchMove", 1), @"^IL_[0-9a-f]+: ldarg.0\nIL_[0-9a-f]+: ldfld System.Boolean FairyGUI.GSlider::canDrag\nIL_[0-9a-f]+: brtrue", "Native grip drag stops while canDrag is off");
        Contains(markSource, new[] { "slider.SetField(\"canDrag\", false);", "var step = range / pixels;", "var next = _dragStart + (TouchX() - _dragX) * step;", "Math.Abs(next - fallback) <= DefaultSnapPixels * step ? fallback : Math.Round(next)" }, "Slider drags keep the grip under the pointer and snap to the default");
        Contains(markSource, new[] { "NudgeSlider(slider, max - min);", "Input.GetKeyDown(left ? KeyCode.LeftArrow : KeyCode.RightArrow)", "GameUi.PointerPath(hitTest: true).All(item => item.Pointer != slider.Pointer && item.Pointer != area)", "SliderAreas[action] = area;" }, "Arrow keys move the hovered slider one step, anywhere on its row");
        Pattern(Il("FairyGUI.GSlider", "__barTouchBegin", 1), @"::_gripObject[\s\S]*::GlobalToLocal[\s\S]*::_barMaxWidth", "Native bar press measures from the grip over the bar width");
        // A slider press holds the settings list still by turning its ScrollPane's touch effect off until the button is up.
        Pattern(Il("FairyGUI.ScrollPane", "__touchBegin", 1), @"^IL_[0-9a-f]+: ldarg.0\nIL_[0-9a-f]+: ldfld System.Boolean FairyGUI.ScrollPane::_touchEffect\nIL_[0-9a-f]+: brtrue", "Native list press ignores touches while its touch effect is off");
        Pattern(Il("FairyGUI.ScrollPane", "__touchMove", 1), @"^IL_[0-9a-f]+: ldarg.0\nIL_[0-9a-f]+: ldfld System.Boolean FairyGUI.ScrollPane::_touchEffect\nIL_[0-9a-f]+: brfalse", "Native list drag ignores moves while its touch effect is off");
        Contains(markSource, new[] { "_settingsScroll.SetField(\"_touchEffect\", false);", "if (_scrollTouch != null && !Input.GetMouseButton(0)) ReleaseScroll();" }, "Slider presses hold the settings list still");
        // A new slider must hold the saved value before anything reads it back, or the setting is overwritten with the minimum.
        var sliderSource = ReadSource(context, "src/ModUi.cs");
        var reset = sliderSource.IndexOf("slider.Set(\"value\", -1d);", StringComparison.Ordinal);
        var load = sliderSource.IndexOf("slider.Set(\"value\", (double)(SliderValue(action) - min));", reset + 1, StringComparison.Ordinal);
        var poll = sliderSource.IndexOf("var value = min + (int)Math.Round(Math.Clamp(slider.Get<double>(\"value\")", StringComparison.Ordinal);
        Check(reset >= 0 && load > reset && load < sliderSource.IndexOf("Sliders[action] = slider;", reset, StringComparison.Ordinal) && poll > load
            && sliderSource.IndexOf("return; // Read user input back only from the next frame", load, StringComparison.Ordinal) is var skip && skip > load && skip < poll,
            "New settings sliders load the saved value before any read-back");
        Contains(ReadSource(context, "src/ModUi.cs"), new[] { "slider.SetField(\"changeOnClick\", true);", "slider.Set(\"max\", (double)(max - min));", "slider.Get<double>(\"value\")" }, "Settings sliders use native member kinds");
        Pattern(list, "::set_numItems", "Native full-data list");
        Pattern(list, @"::buffs[\s\S]*::get_Count\(\)[\s\S]*::propertyBuffs[\s\S]*::get_Count\(\)\nIL_[0-9a-f]+: add[\s\S]*::buffCount[\s\S]*::buffCount[\s\S]*::set_numItems", "Native list retains every public buff and property");
        var nativeResize = native.MainModule.GetType("UI.BattlePlayerInfoWindow").Methods.Where(method => method.Name == "ResizeAndPlaceMonsterInfo").ToArray();
        if (nativeResize.Length == 0) Pattern(list, @"ldc.i4.4[\s\S]*::Clamp[\s\S]*::ResizeToFit", "Historical native four-item viewport");
        else {
            Check(nativeResize.Length == 1 && nativeResize[0].HasBody && nativeResize[0].IsStatic && nativeResize[0].FullName == "System.Void UI.BattlePlayerInfoWindow::ResizeAndPlaceMonsterInfo(UI.UICom_BuffInfo,FairyGUI.GObject,System.Nullable`1<System.Boolean>)", "Exact native adaptive popup geometry signature");
            var calls = Calls(popupMethod); var resize = Array.IndexOf(calls, nativeResize[0].FullName); var fill = Array.FindIndex(calls, call => call.Contains("::RefreshMonsterBuffList(", StringComparison.Ordinal));
            Check(fill >= 0 && resize > fill, "Native popup fills its complete data before adaptive geometry");
            var geometry = Body(nativeResize[0]);
            Check((int)native.MainModule.GetType("FairyGUI.ListLayoutType").Fields.Single(field => field.Name == "FlowVertical").Constant == 3, "Native vertical-flow layout enum");
            Pattern(geometry, @"ldc.i4.3\nIL_[0-9a-f]+: callvirt System.Void FairyGUI.GList::set_layout", "Native adaptive popup uses its vertical-flow layout");
            Pattern(geometry, @"ldc.i4.4\nIL_[0-9a-f]+: callvirt System.Void FairyGUI.GList::set_lineCount", "Native adaptive popup keeps four lines per column");
            Pattern(geometry, @"::get_numChildren\(\)[\s\S]*Mathf::Min[\s\S]*::GetChildAt[\s\S]*::get_width[\s\S]*Mathf::Max[\s\S]*::get_height[\s\S]*::get_numChildren\(\)\nIL_[0-9a-f]+: blt", "Native adaptive popup measures every child rather than truncating its data");
            Contains(geometry, new[] { "::sourceWidth", "::sourceHeight", "::get_lineGap", "::get_columnGap", "::SetSize", "::LocalToRoot", "::RootToLocal", "::Clamp", "::SetXY" }, "Native adaptive popup owns authored sizing and bounded root/local placement");
        }
        NoPattern(MethodFragment(source, "private static void UpdateBuffPopup"), "ResizeToFit|SetSize|SetXY|set_layout|set_lineCount", "Mod popup input repair preserves native geometry in both layout generations");
        Contains(source, new[] { "UpdateBuffPopup();", "RestoreBuffPopup();", "GameUi.Visible(panel)", "list.Get(\"scrollPane\")", "list.Set(\"touchable\", true)", "scroll.Set(\"mouseWheelEnabled\", true)", "_popupList.Set(\"touchable\", _popupTouchable)", "_popupScroll!.Set(\"mouseWheelEnabled\", _popupWheel)" }, "Buff popup scroll and ownership restoration");
        foreach (var name in new[] { "get_mouseWheelEnabled", "set_mouseWheelEnabled" }) Check(native.MainModule.GetType("FairyGUI.ScrollPane").Methods.Any(method => method.Name == name), "Native scroll API: " + name);
        foreach (var name in new[] { "txt_Name", "txt_HP", "graph_Line", "graph_Guide", "graph_Sign" }) Check(native.MainModule.GetType("UI.UICom_AttrInfo").Fields.Any(field => field.Name == name) && source.Contains("\"" + name + "\"", StringComparison.Ordinal), "Ally color field: " + name);
        Contains(source, new[] { "new Color(0.35f, 0.8f, 1f)", "Ui.Field(field)!.Set(\"color\", allyColor)" }, "Owned ally sky-blue style");
        Contains(source, new[] {
            "playerUi && Plugin.PlayerIndicators.Value", "Plugin.MonsterSkills.Value",
            "VisibleCombatAdvisor.IsPve",
            "GameUi.FightOn(logic) && !FightPip.ShowsField",
            "Get<int>(\"characterType\") != 1",
            "Field(\"CharacterInst\")",
            "Field(\"com_AttrInfos\")",
            "StaticCall(_plateClass, \"CreateInstance\")",
            "SetField(\"_PlayerId\", roomPlayer.Get<long>(\"Id\"))",
            "parent.Call(\"AddChild\", Ui)",
            "\"GetShowBuffs\", player, false",
            "\"RefreshProperty\", data, false",
            "Time.unscaledTime + 0.2f",
            "if (_effects[i] == state) continue",
            "if (_stats != stats)",
            "List.Set(\"numItems\", 0)",
            "Plates.Remove(key)",
            "GameUi.Dispose(plate.Ui)",
            "Plates.Clear()",
            "hit.Call(\"OpenBuffInfo\", (object?)null)",
        }, "Public read/native UI/cache/lifetime guards");
        var nickname = Il("GameLogic.RoomPlayer", "GetNick", 1); Pattern(nickname, "IncoverMode", "Native display-name privacy"); Pattern(nickname, "GetDisplayNick", "Native display-name mapping"); Contains(source, new[] { "Call(\"GetNick\", false)" }, "Native displayed player nickname");
        Check(!source.Contains("Count\") == 0) continue", StringComparison.Ordinal), "Players without public buffs retain name/HP plate");
        NoPattern(source, "GetCharacterName|new Material|renderQueue\\s*=|\"_ZTest\"|StyleWorldGraphics|SortingGroup|_world|ScreenToWorldPoint|DelegateSupport|Il2CppSystem.Action|beforeUpdate|PositionAboveHeads|NativeUi.OutlineTree", "No unsafe custom positioning/native callback/world renderer");
        // The 0.4.30 renderer's bytecode pin (Plate.Refresh against artifacts/backup-before-0.4.30) was retired on 2026-11-20 at the
        // user's decision: it guarded nothing that cannot be undone, and a Debug build always failed it.
        var scanAt = source.IndexOf("Scan(showPlayers, showSkills);", StringComparison.Ordinal);
        Check(!source.Contains("Clear(\"unfocused\")", StringComparison.Ordinal) && source.Contains("if (!Application.isFocused) { _pressed = IntPtr.Zero; return; }", StringComparison.Ordinal) && scanAt >= 0 && scanAt < source.IndexOf("if (!Application.isFocused)", StringComparison.Ordinal), "Focus loss preserves plates and cancels click only");
        foreach (var reason in new[] { "setting-off", "settings-open", "fight-active", "parent-hidden", "parent-changed", "not-pve", "exception" }) Check(source.Contains("Clear(\"" + reason + "\")", StringComparison.Ordinal), "Plate hide diagnostic: " + reason);
        Contains(source, new[] { "ClearPlayers(\"players-unavailable\")", "ClearPlayers(\"exception\")" }, "Player failures preserve monster cooldowns");
        Contains(source, new[] { "if (!Plugin.Diagnostics.IsRecording || Time.unscaledTime < _diagnoseAt) return;", "_diagnoseAt = Time.unscaledTime + 1f;", "ownerMatches=", "ownerZero=", "animatorHidden=", "attached=", "if (state == _diagnosticState) return;", "Error(\"FieldBuff.inspect\", ex)" }, "Isolated deduplicated plate diagnostics");
        NoPattern(source, "Call\\(\"(ShowAttrInfo|RendererBuff|RefreshBuff)\"\\s*\\)|Call\\(\"ShowAttrInfo\"|HandCards|RequestGetHeroInfo|SetField\\(\"Com_AttrInfo\"|SetField\\(\"UpdateAction\"", "No native subscription/private data/existing object mutation");
        Contains(ReadSource(context, "src/ModUi.cs"), new[] { "PlayerIndicatorUi.Tick();", "Plugin.PlayerIndicators.Value = !Plugin.PlayerIndicators.Value", "\"PlayerIndicators\" => Plugin.PlayerIndicators.Value" }, "Independent field indicator setting/tick");
        FieldInput(context, stage, pin);
    }
}
