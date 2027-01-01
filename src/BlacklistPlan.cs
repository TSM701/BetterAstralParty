using System.Globalization;

namespace BetterAstralParty;

// A player blacklisted past the game's limit, with what the game's blacklist tab draws; Head and Label are the game's item
// IDs, 0 for its default picture.
internal readonly record struct BlacklistEntry(long Id, string Nick, int Level, int Head, int Label);

// Remove Blacklist Limit's file format and decisions, free of the game so the self-test checks them (BlacklistKeeperCheck);
// rules in .agents/skills/bap-guide/references/rules/blacklist.md.
internal static class BlacklistPlan
{
    // Bots use smaller IDs; the game's own block button skips them the same way (AccountInfoWindow.RendererRand).
    internal const long FirstPlayer = 100001;

    // One player a line: ID, level, head, label, nickname, parted by tabs. The nickname is the player's own text, so it comes
    // last and loses its control characters.
    internal static string Format(IEnumerable<BlacklistEntry> entries) => string.Concat(entries.Select(entry =>
        FormattableString.Invariant($"{entry.Id}\t{entry.Level}\t{entry.Head}\t{entry.Label}\t{Clean(entry.Nick)}\n")));

    // A line costs only itself when its ID is unreadable; a missing or odd detail falls back to the game's default, since
    // losing the block would be worse. The first of two lines for one player wins.
    internal static List<BlacklistEntry> Parse(IEnumerable<string> lines)
    {
        var entries = new List<BlacklistEntry>();
        foreach (var line in lines)
        {
            var parts = line.Split('\t', 5);
            if (!long.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var id) || id < FirstPlayer
                || entries.Exists(entry => entry.Id == id)) continue;
            int Number(int at) => parts.Length > at && int.TryParse(parts[at], NumberStyles.None, CultureInfo.InvariantCulture, out var value) ? value : 0;
            entries.Add(new(id, parts.Length > 4 ? Clean(parts[4]) : "", Number(1), Number(2), Number(3)));
        }
        return entries;
    }

    // The server counts only its own list, so the players the mod put into the game's list do not fill it.
    internal static int ServerCount(int listed, int inserted) => listed - inserted;

    private static string Clean(string? nick) => new((nick ?? "").Where(letter => !char.IsControl(letter)).ToArray());
}
