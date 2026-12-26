using System.Text.RegularExpressions;

namespace BetterAstralParty;

// The move a PvE character's level bonuses add from a star level on, read from their text ("达到3星时攻击力+1、移动速度+2").
internal static class LevelMovePlan
{
    private static readonly Regex Line = new(@"^达到(\d)星时.*移动速度\+(\d)", RegexOptions.CultureInvariant);

    // The star level a bonus comes with and the move it adds, or null for a text without one.
    internal static (int Star, int Move)? Parse(string text) =>
        Line.Match(text) is { Success: true } match ? (match.Groups[1].Value[0] - '0', match.Groups[2].Value[0] - '0') : null;

    internal static int Sum(List<(int Level, int Star, int Move)> lines, int level, int star)
    {
        var sum = 0;
        foreach (var line in lines) if (level >= line.Level && star >= line.Star) sum += line.Move;
        return sum;
    }
}
