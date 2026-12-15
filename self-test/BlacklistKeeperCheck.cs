using BetterAstralParty;

// Remove Blacklist Limit (2026-12-15): the file keeps every player it can, whatever a nickname or a damaged line holds, and
// only the server's own players fill the server's list.
static class BlacklistKeeperCheck
{
    internal static void Run()
    {
        void Check(bool value, string name) { if (!value) throw new Exception("Blacklist limit regression: " + name); }
        List<BlacklistEntry> Read(string text) => BlacklistPlan.Parse(text.Split('\n'));

        var players = new[] { new BlacklistEntry(200001, "가나 다", 37, 5001, 6001), new BlacklistEntry(9007199254740993, "", 0, 0, 0) };
        Check(BlacklistPlan.Format(players) == "200001\t37\t5001\t6001\t가나 다\n9007199254740993\t0\t0\t0\t\n" && Read(BlacklistPlan.Format(players)).SequenceEqual(players),
            "players round-trip, one a line");
        var odd = new BlacklistEntry(200002, "a\tb\r\n200003\t1\t1\t1\tc", 1, 2, 3);
        Check(Read(BlacklistPlan.Format(new[] { odd, players[0] })).SequenceEqual(new[] { odd with { Nick = "ab200003111c" }, players[0] }),
            "a nickname can neither break its line nor add a player");
        Check(Read("broken\n\0\0\0\n-200001\t1\n100000\t1\t1\t1\tbot\n\n200001\t37\t5001\t6001\t가나 다\r").SequenceEqual(new[] { players[0] }),
            "an unreadable line costs only itself");
        Check(Read("200001\n200002\tx\t-1\t 7\tn").SequenceEqual(new[] { new BlacklistEntry(200001, "", 0, 0, 0), new BlacklistEntry(200002, "n", 0, 0, 0) }),
            "a player with missing or odd details stays blacklisted");
        Check(Read("200001\t1\t0\t0\tfirst\n200001\t2\t0\t0\tsecond") is { Count: 1 } once && once[0].Nick == "first", "a player is kept once");
        Check(Read("").Count == 0 && BlacklistPlan.Format(Array.Empty<BlacklistEntry>()) == "", "an empty file is an empty list");

        Check(BlacklistPlan.ServerCount(35, 5) == 30 && BlacklistPlan.ServerCount(34, 5) == 29, "only the server's own players count for its limit");

    }
}
