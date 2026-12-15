using System.Text.RegularExpressions;

namespace BetterAstralParty.Development;

internal static partial class TestCommands
{
    // Remove Blacklist Limit (2026-12-15): the native names and effects BlacklistKeeper leans on, its place before the PvP
    // gate, and that its file only shrinks on the player's own unblock press. Part of the pvp-safety check.
    private static void Blacklist(DevContext context, string stage, Action<string> pin)
    {
        using var native = Native(context);
        var types = native.MainModule.GetTypes().ToDictionary(type => type.FullName, StringComparer.Ordinal);
        string Body(string type, string method) => Il(types[type].Methods.Single(candidate => candidate.Name == method));
        void Field(string type, string name, string fieldType) =>
            Check(types[type].Fields.Any(field => field.Name == name && field.FieldType.FullName == fieldType), "Native blacklist field " + type + "." + name);
        const string friend = "GameLogic.FriendLogic", window = "UI.AccountInfoWindow", ids = "System.Collections.Generic.List`1<System.Int64>";
        Field(friend, "_BlacksList", ids); Field(friend, "ShowBlacksList", ids); Field(friend, "ShowApplyList", ids);
        Field(friend, "ApplyDict", "System.Collections.Generic.Dictionary`2<System.Int64,GameLogic.FriendData>"); Field(friend, "applyStatus", "Tools.ReadOnlyReactiveProperty`1<System.Boolean>");
        Field(friend, "playersData", "System.Collections.Generic.Dictionary`2<System.Int64,GameLogic.FriendData>");
        Field(friend, "signal", "GameLogic.FriendSignal"); Field("GameLogic.FriendSignal", "refreshBlackFriends", "Tools.Signal");
        Field("GameLogic.FriendData", "playerId", "System.Int64"); Field("GameLogic.FriendData", "_nick", "System.String");
        foreach (var name in new[] { "LV", "headPropId", "labelPropId" }) Field("GameLogic.FriendData", name, "System.Int32");
        Field(window, "playerCareer", "GameLogic.PlayerCareer"); Field(window, "operatorData", "System.Collections.Generic.List`1<UI.FriendOperator>");
        Field("GameLogic.PlayerCareer", "playerId", "System.Int64"); Field("GameLogic.PlayerCareer", "_nick", "System.String"); Field("GameLogic.PlayerCareer", "_LV", "System.Int32");
        Field("UI.FriendOperator", "msgId", "System.Int32"); Field("UI.UIAccountInfoWindow", "list_Operate", "FairyGUI.GList");
        Field("UI.UIAccountInfo_Com_FightInfo", "btn_Block", "FairyGUI.GButton"); Field("FairyGUI.EventBridge", "_isLocking", "System.Boolean");
        foreach (var name in new[] { "HeadIcon", "Background", "PlayerLevel" })
            Check(types["party.model.PlayerFightData"].Properties.Any(property => property.Name == name && property.PropertyType.FullName == "System.Int32"), "Match record detail " + name);

        // What the mod's players get comes from the game's one list: whoever is in it is blacklisted.
        Check(Body(friend, "IsBlack").Contains(friend + "::_BlacksList", StringComparison.Ordinal) && Body(friend, "GetBlackCount").Contains(friend + "::_BlacksList", StringComparison.Ordinal),
            "The game reads its blacklist from one list");
        var start = types.Values.Single(type => type.FullName.StartsWith("GameLogic.BattleLogic/<BattleStart>", StringComparison.Ordinal));
        Contains(Il(start.Methods.Single(method => method.Name == "MoveNext")), new[] { friend + "::IsBlack", "GameLogicManager::SetLockChatPlayer" }, "A match's start mutes blacklisted players");
        Check(Body(friend, "PutInBlack").Contains("::refreshBlackFriends", StringComparison.Ordinal) && Body(friend, "PutOutBlack").Contains(friend + "::ShowBlacksList", StringComparison.Ordinal)
            && !Body(friend, "PutInBlack").Contains("RPC", StringComparison.Ordinal) && !Body(friend, "PutOutBlack").Contains("RPC", StringComparison.Ordinal), "Putting in and out is local and tells the tab");
        Check(Body(friend, "IsAddForMe").Contains(friend + "::ApplyDict", StringComparison.Ordinal) && Body(friend, "DeleteApply").Contains(friend + "::ShowApplyList", StringComparison.Ordinal)
            && !Body(friend, "DeleteApply").Contains("RPC", StringComparison.Ordinal), "Hiding a friend request is local");
        var answer = types.Values.Single(type => type.FullName.StartsWith(friend + "/<OnFriendOpS2CServerCallBack>", StringComparison.Ordinal));
        Contains(Il(answer.Methods.Single(method => method.Name == "MoveNext")), new[] { friend + "::PutInBlack", friend + "::PutOutBlack", "GameLogic.RoomLogic::signal", "::roomPlayerChange", "Signal::Dispatch" },
            "The server's answer changes the list, then has the room's seats drawn again");
        // The tab: index 3, its list, the count over the limit the mod reads too.
        Contains(Body("UI.FriendPanel", "OnRefreshBlackFriends"), new[] { "ldc.i4.3", friend + "::ShowBlacksList", friend + "::GetBlackCount", "StaticGlobalData::get_FRIEND_BLACKLIST_NUMBLIMIT" }, "The blacklist tab");
        Field("UI.UIFriendPanel", "com_BlackList", "UI.UIFriend_Com_BlackList"); Field("UI.UIFriend_Com_BlackList", "txt_blackNum", "FairyGUI.GTextField");
        Contains(Body("UI.FriendPanel", "OnRefreshBlackFriends"), new[] { "::txt_blackNum", "ldstr \"num\"", "ldstr \"{0}/{1}\"", "GTextField::SetVar", "GTextField::FlushVars" }, "The blacklist tab's count and limit");
        // Only these buttons block and unblock: the profile's, found by their message, and the match record's.
        var senders = types.Values.SelectMany(type => type.Methods).Where(method => method.HasBody && Il(method).Contains(friend + "::RequestFriendOpC2S", StringComparison.Ordinal))
            .Select(method => method.DeclaringType.FullName + "::" + method.Name).OrderBy(name => name, StringComparer.Ordinal).ToArray();
        Check(senders.Length == 4 && senders.All(name => name.StartsWith(window + "::", StringComparison.Ordinal)) && senders.Contains(window + "::OnBlackList")
            && senders.Any(name => name.Contains("GetPutInBlackOperator", StringComparison.Ordinal)) && senders.Any(name => name.Contains("GetPutOutBlackOperator", StringComparison.Ordinal)),
            "Block and unblock requests come only from the profile window: " + String.Join(", ", senders));
        Check(Body(window, "GetPutInBlackOperator").Contains("ldc.i4.4", StringComparison.Ordinal) && Body(window, "GetPutOutBlackOperator").Contains("ldc.i4.6", StringComparison.Ordinal), "Block and unblock message IDs");
        Check(Body("FairyGUI.EventBridge", "CallInternal").Contains("::_isLocking", StringComparison.Ordinal), "A locked listener drops the click");

        var source = ReadSource(context, "src/BlacklistKeeper.cs"); var driver = ReadSource(context, "src/ModUi.cs");
        var tick = driver.IndexOf("BlacklistKeeper.Tick();", StringComparison.Ordinal);
        Check(tick > driver.IndexOf("CustomFrameRate.TickUi();", StringComparison.Ordinal) && tick < driver.IndexOf("if (pauseGameplay)", StringComparison.Ordinal)
            && !Regex.Match(driver, @"(?s)Action\[\] PvpCleanup\s*=\s*\{.*?\};").Value.Contains("BlacklistKeeper", StringComparison.Ordinal), "Blacklisted players stay blacklisted in PvP");
        Check(Regex.Matches(source, @"\b_?extras!?\.(Remove\w*|Clear)\(").Count == 1 && MethodFragment(source, "private static void Unblock").Contains("extras.RemoveAll(", StringComparison.Ordinal),
            "Only the player's unblock press shortens the kept list");
        NoPattern(Regex.Replace(source, @"//[^\n]*", ""), @"Request\w*C2S|RPC", "The mod's blacklist asks the server nothing");
        const string identity = @"Diagnostics\.\w+\([^;\n]*(Nick|nick|\bid\b|\.Id\b|\b_?own\b|FilePath|ex\.Message)";
        NoPattern(source, identity, "The log holds counts only");

        // It runs against a stand-in game (2026-12-15, after dev.17 and dev.18 turned it off at every start: the source checks
        // above all passed). The fixture's own folder replaces the player's.
        const string local = "Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)";
        Check(source.Split(local).Length == 2, "One place names the blacklist's folder");
        var code = String.Join("\n", new[] { ReadSource(context, "src/BlacklistPlan.cs"), source.Replace(local, "World.Root", StringComparison.Ordinal) }.Select(WithoutImports));
        RunGeneralFixture(context, Path.Combine(stage, "blacklist"), Template(context, "focus-tests/blacklist/RuntimeFixture.template.cs", pin).Replace("__SOURCE__", code, StringComparison.Ordinal),
            "BapBlacklist.Check.Run()", pin);
    }
}
