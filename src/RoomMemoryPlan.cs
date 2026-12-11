using System.Globalization;

namespace BetterAstralParty;

// 방 설정 기억 / Remember Room Settings (issue #23, user-decided 2026-12-10): the pure part, compiled into the self-test too.
// The game keeps the room-creation choices in RoomController.roomDefaultSetting for the session only. Each choice has an
// initialized flag the create screen sets on its first read, with the game's own default, so a choice counts once its flag
// is set; a choice the session never showed keeps its saved value. The saved text lives in the settings file (기억한 방 설정),
// one entry, keys in a fixed order; anything malformed reads as nothing saved.
internal readonly record struct RoomChoices(int? Map, int? Think, int? Speed, int? Label, int? Upgrade, int? Difficulty, string? Password)
{
    internal static readonly RoomChoices None = new(null, null, null, null, null, null, null);
}

internal static class RoomMemoryPlan
{
    private static readonly string[] Keys = { "map", "think", "speed", "label", "upgrade", "difficulty", "pw" };
    private const int MaxMap = 9_999_999, MaxIndex = 99, MaxPassword = 6; // the game's own password hint: 1 to 6 digits

    // A RoomDefaultSetting the create screen never read: every flag clear and no password. Restore into it, never save from it.
    internal static bool Fresh(RoomChoices observed) => observed with { Password = null } == RoomChoices.None && observed.Password is null or "";

    // The text to save after a look at the instance, or null: only on a change from what was last seen (not on a difference
    // from the entry, so Reset All Settings stays cleared), this session's choices over the saved ones.
    internal static string? Save(string? saved, RoomChoices last, RoomChoices now)
    {
        if (now == last) return null;
        var text = Format(Merge(Parse(saved), now));
        return text == (saved ?? "") ? null : text;
    }

    // What to save: this session's choices over the saved ones.
    internal static RoomChoices Merge(RoomChoices saved, RoomChoices observed) => new(observed.Map ?? saved.Map, observed.Think ?? saved.Think,
        observed.Speed ?? saved.Speed, observed.Label ?? saved.Label, observed.Upgrade ?? saved.Upgrade, observed.Difficulty ?? saved.Difficulty,
        observed.Password ?? saved.Password);

    internal static string Format(RoomChoices choices)
    {
        var values = Values(choices);
        var parts = new List<string>();
        for (var i = 0; i < Keys.Length; i++)
            if (values[i] != null) parts.Add(Keys[i] + "=" + values[i]);
        return string.Join(";", parts);
    }

    internal static RoomChoices Parse(string? text)
    {
        if (string.IsNullOrEmpty(text)) return RoomChoices.None;
        var values = new string?[Keys.Length];
        foreach (var part in text.Split(';'))
        {
            var equals = part.IndexOf('=');
            var index = equals < 0 ? -1 : Array.IndexOf(Keys, part[..equals]);
            if (index < 0 || values[index] != null) return RoomChoices.None;
            var value = part[(equals + 1)..];
            if (index == Keys.Length - 1 ? !Password(value) : Number(value, index == 0 ? MaxMap : MaxIndex) == null) return RoomChoices.None;
            values[index] = value;
        }
        int? Int(int i) => values[i] == null ? null : Number(values[i]!, i == 0 ? MaxMap : MaxIndex);
        return new(Int(0), Int(1), Int(2), Int(3), Int(4), Int(5), values[6]);
    }

    // Only what the game's own input accepts goes back into it: up to six ASCII digits, empty for a public room.
    internal static bool Password(string? value)
    {
        if (value == null || value.Length > MaxPassword) return false;
        foreach (var c in value) if (c is < '0' or > '9') return false;
        return true;
    }

    private static int? Number(string text, int max) =>
        text.Length is > 0 and <= 7 && int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value) && value <= max ? value : null;

    // A value Parse would refuse is left out, so one odd field never voids the rest on the next start.
    private static string?[] Values(RoomChoices c) => new[] { Text(c.Map, MaxMap), Text(c.Think, MaxIndex), Text(c.Speed, MaxIndex), Text(c.Label, MaxIndex),
        Text(c.Upgrade, MaxIndex), Text(c.Difficulty, MaxIndex), Password(c.Password) ? c.Password : null };

    private static string? Text(int? value, int max) => value is >= 0 && value <= max ? value.Value.ToString(CultureInfo.InvariantCulture) : null;

    // Field names only, for the log: never the values, the password above all.
    internal static string Names(RoomChoices choices)
    {
        var values = Values(choices);
        var names = new List<string>();
        for (var i = 0; i < Keys.Length; i++) if (values[i] != null) names.Add(Keys[i]);
        return names.Count == 0 ? "none" : string.Join(",", names);
    }
}
