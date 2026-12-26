namespace BetterAstralParty;

// The server adds a PvE character's level bonuses to the move roll but leaves them out of BattleProperty.ExtraMovePoint, the +N of a
// plate (a player's report, 2026-12-24; 551 rolls in research.md). The game holds them only as text, so the number is read from the
// source text, which every character writes alike and the Korean patch leaves as it is.
internal static class LevelMove
{
    private static readonly Dictionary<int, List<(int Level, int Star, int Move)>> Lines = new();
    private static IntPtr _config;
    private static bool _failed;

    // A failure leaves the plate the game's own number for the session, not the player without a plate.
    internal static int Of(RuntimeObject player, RuntimeObject property)
    {
        if (_failed) return 0;
        try
        {
            var star = property.Field("level")!.Get<int>("Value");
            if (star <= 0 || player.Field("player") is not { } owner || owner.Field("characterConfig")?.Field("Id") is not { } id) return 0;
            var hero = id.Value<int>();
            if (!Lines.TryGetValue(hero, out var lines)) Lines[hero] = lines = Read(hero);
            return LevelMovePlan.Sum(lines, owner.Get<int>("PVEHeroLV"), star);
        }
        catch (Exception ex) { _failed = true; Plugin.Diagnostics.Error("LevelMove", ex); return 0; }
    }

    private static List<(int Level, int Star, int Move)> Read(int hero)
    {
        var lines = new List<(int, int, int)>();
        if (_config == IntPtr.Zero) _config = RuntimeObject.FindClass("", "StaticConfigure");
        var table = RuntimeObject.StaticCall(_config, "get_PVENurturance")!.Get("EnhancementDict")!;
        if (!table.Result<bool, int>("ContainsKey", hero)) return lines;
        var texts = RuntimeObject.StaticCall(_config, "get_STRPVENurturance")!.Get("LocalDict")!;
        var items = table.Call("get_Item", hero)!.Get("PVENurturanceEnhancementConfigureItems")!;
        for (var i = 0; i < items.Get<int>("Count"); i++)
        {
            var item = items.Call("get_Item", i)!;
            var text = item.Get<int>("DescriptionID");
            if (texts.Result<bool, int>("ContainsKey", text) && LevelMovePlan.Parse(texts.Call("get_Item", text)!.Get("Simplified")?.String() ?? "") is { } line)
                lines.Add((item.Get<int>("Lv"), line.Star, line.Move));
        }
        Plugin.Diagnostics.Write($"level move hero={hero}; lines={string.Join(",", lines)}");
        return lines;
    }
}
