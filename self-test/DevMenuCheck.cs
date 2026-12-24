using BetterAstralParty;
using static BetterAstralParty.DevMenuPlan.Where;

// The development menu's table (2026-12-15): every screen the menu can open on fits the ten digits, numbers its items from 1
// without gaps, shows only the items that can run there, and keeps the settings' item last.
static class DevMenuCheck
{
    internal static void Run()
    {
        void Check(bool value, string name) { if (!value) throw new Exception("Development menu regression: " + name); }
        string Ids(DevMenuPlan.Where now) => string.Join(",", DevMenuPlan.Shown(now).Select(item => item.Id));
        var full = Match | Fight | Settings | BotMarker | SoloPip;
        // Every combination DevMenu.Now can give: the home never with a match's flags.
        for (var flags = 0; flags <= (int)(Home | full); flags++)
            if ((flags & (int)Home) == 0 || (flags & (int)(Match | Fight | SoloPip)) == 0)
                Check(DevMenuPlan.Shown((DevMenuPlan.Where)flags).Length <= 10, "ten digits are enough on " + flags);
        Check(DevMenuPlan.Items.Select(item => item.Id).Distinct().Count() == DevMenuPlan.Items.Length, "ids are unique");
        const string anywhere = "uiMeasure,shapeGuard,shapeUnload", blacklist = "blacklistFull,";
        Check(Ids(Home) == "updatePreview,progressPreview,manualInstall,homePreview," + blacklist + anywhere, "the home's items, then every screen's");
        Check(Ids(Home | Settings) == "updatePreview,manualInstall,homePreview," + blacklist + anywhere + ",settingUnavailable",
            "the open settings hide the progress preview and add their item last");
        Check(Ids(Match) == "frameProbe,monsterPlates,pipGuide,airbagShow," + anywhere && Ids(Match | BotMarker) == "frameProbe,monsterPlates,botMarker,pipGuide,airbagShow," + anywhere,
            "the connection step only with BOT Marker on");
        Check(Ids(Match | Fight | BotMarker) == "frameProbe,monsterPlates,botMarker,pipGuide,airbagShow,fakeBuffs," + anywhere && Ids(Match | Fight | BotMarker | SoloPip) == "frameProbe,monsterPlates,botMarker,pipGuide,airbagShow,pipSolo,fakeBuffs," + anywhere
            && Ids(Match | SoloPip) == Ids(Match), "the solo bubble only in a solo practice fight with Fight PiP on, the fake buffs only in a fight");
        Check(Ids(Match | Fight | Settings) == Ids(Match) + ",settingUnavailable", "the open settings take the battle rows and with them the fake buffs away");
        Check(Ids(Anywhere) == blacklist + anywhere && Ids(full).Split(',').Length == 10, "outside a match the blacklist item and every screen's; the fullest screen uses all ten");
        Check(DevMenuPlan.Digit(0) == 1 && DevMenuPlan.Digit(8) == 9 && DevMenuPlan.Digit(9) == 0, "digits follow the keyboard's row");
        var home = DevMenuPlan.Shown(Home);
        Check(DevMenuPlan.Pick(home, 1) == "updatePreview" && DevMenuPlan.Pick(home, 5) == "blacklistFull" && DevMenuPlan.Pick(home, 8) == "shapeUnload"
            && DevMenuPlan.Pick(home, 9) == null && DevMenuPlan.Pick(home, 0) == null, "a digit picks the item at its place, a digit past the list nothing");
        Check(DevMenuPlan.Pick(DevMenuPlan.Shown(full), 0) == "settingUnavailable", "the fullest screen uses 0 last");
    }
}
