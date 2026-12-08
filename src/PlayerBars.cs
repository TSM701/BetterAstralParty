namespace BetterAstralParty;

// Every visible Com_PlayerInfo copy of a field player bar with the BattlePlayerData it shows, for the player list tab and
// BOT Marker (shared since 2026-12-08). The list is reused: read it before the next call.
internal static class PlayerBars
{
    private static readonly List<(RuntimeObject Owner, RuntimeObject Player)> Found = new();

    internal static List<(RuntimeObject Owner, RuntimeObject Player)> Find(RuntimeObject logic)
    {
        Found.Clear();
        // No container gate: picking a player (sending coins) moves the selectable buttons into com_Empty
        // (AdjustPlayerParent) and hides the container (2026-10-25); each bar's own visibility decides.
        var container = logic.Get("battle")?.Field("battleInfo")?.Get("ui")?.Field("com_BattlePlayer")?.Field("com_Container");
        if (container != null)
            for (var slot = 1; slot <= 4; slot++)
            {
                var button = container.Field("com_Player_" + slot);
                Add(button?.Field("com_player"), button?.Field("PlayerData"));
            }
        // The encounter screen (Fight_LaunchPK) draws its own Com_PlayerInfo copies over the field list (2026-10-25:
        // the tabs vanished on the local player's encounter); FightWindow.RefreshPlayerInfo fills their _playerData.
        var launch = GameUi.Find(GameUi.Root!, "FightWindow", maxDepth: 1)?.Get("contentPane")?.Field("com_LaunchPK");
        if (GameUi.Visible(launch))
            for (var slot = 1; slot <= 4; slot++)
            {
                var owner = launch!.Field("com_P" + slot);
                Add(owner, owner?.Field("_playerData"));
            }
        // Sending coins (ATMWindow) lists its own copies too: each list_Players item's com_playerInfo, filled by
        // RendererTargetPlayers through RefreshData.
        var atm = GameUi.Find(GameUi.Root!, "ATMWindow", maxDepth: 1)?.Get("contentPane")?.Field("list_Players");
        if (GameUi.Visible(atm))
            for (int i = 0, count = atm!.Get<int>("numChildren"); i < count; i++)
            {
                var owner = atm.Call("GetChildAt", i)?.Field("com_playerInfo");
                Add(owner, owner?.Field("_playerData"));
            }
        return Found;
    }

    private static void Add(RuntimeObject? owner, RuntimeObject? player)
    {
        if (owner != null && player != null && GameUi.Visible(owner)) Found.Add((owner, player));
    }
}
