using System;
using System.Linq;

namespace BetterAstralParty;

// The development menu's items (DevMenu, Ctrl+`; user-chosen 2026-12-15 when the Ctrl+Shift+F keys ran out). An item shows
// only where its action can run (user-requested after dev.10, when a listed item did nothing): the screen, and for some the
// setting or room it needs; one that needs the pointer over something stays listed and says so when it cannot run. The
// shown items take the digits 1-9 in this order (user-requested after dev.8,
// whose fixed digits left gaps): the home's or the match's own first, then every screen's, and the open settings' last, so
// opening the settings renumbers nothing. A test step names an item by its label, since its digit follows the screen. No
// unity types, so the self-test checks the table.
internal static class DevMenuPlan
{
    [Flags]
    internal enum Where { Anywhere = 0, Home = 1, Match = 2, Fight = 4, Settings = 8, BotMarker = 16, SoloPip = 32, Lobby = 64 }

    // Needs: every flag must hold. Hides: none may.
    internal readonly record struct Item(string Id, Where Needs, Where Hides = Where.Anywhere);

    internal static readonly Item[] Items =
    {
        // The progress capsule takes no press while the settings block the home's menu.
        new("updatePreview", Where.Home), new("progressPreview", Where.Home, Where.Settings), new("manualInstall", Where.Home), new("homePreview", Where.Home),
        new("inviteGuard", Where.Lobby, Where.Settings | Where.Home | Where.Match),
        // Also on the friend screen, where the list itself is (user-reported 2026-12-15): anywhere but a match.
        new("blacklistFull", Where.Anywhere, Where.Match),
        new("frameProbe", Where.Match), new("monsterPlates", Where.Match), new("botMarker", Where.Match | Where.BotMarker), new("pipGuide", Where.Match),
        new("airbagShow", Where.Match),
        new("pipSolo", Where.Match | Where.Fight | Where.SoloPip),
        // The rows it fills go away while the settings are open.
        new("fakeBuffs", Where.Match | Where.Fight, Where.Settings),
        new("uiMeasure", Where.Anywhere), new("shapeGuard", Where.Anywhere), new("shapeUnload", Where.Anywhere),
        new("replayErrors", Where.Home | Where.Settings),
        new("settingUnavailable", Where.Settings),
    };

    internal static Item[] Shown(Where now) => Items.Where(item => (item.Needs & now) == item.Needs && (item.Hides & now) == 0).ToArray();

    // The keyboard's row: the first shown item is 1, the tenth would be 0.
    internal static int Digit(int index) => (index + 1) % 10;

    internal static string? Pick(Item[] shown, int digit) => (digit + 9) % 10 is var index && index < shown.Length ? shown[index].Id : null;
}
