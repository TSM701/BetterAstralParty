using UnityEngine;

namespace BetterAstralParty;

// A card on screen in the local player's hand. Guid tells it apart: the game gives its button to another card after every play.
// Bonus is null for a card the model does not know; Blocked: Shiyu-Shiyu Shield Defend Lock holds it.
internal readonly record struct HandCard(RuntimeObject Button, RuntimeObject Face, int Guid, CardBonus? Bonus, int Cost, bool Usable, bool Blocked);

// Reads the local player's battle cards during the card step, for the KO dice's preview and for Card Advice (CardPlanUi).
internal static class CardUi
{
    private static readonly List<HandCard> Candidates = new(11);
    // Every card the own hand showed in this fight, by Guid: what the server took (BattleRole.UseCards lists Guids) is known by it, as its
    // CardCombatBonus, which ServerFight reads, stays empty while cards are played.
    private static readonly Dictionary<int, CardBonus?> Seen = new();
    internal static void Forget() => Seen.Clear();

    // own: the local player's side of the server's fight data.
    internal static List<CardBonus> Played(RuntimeObject own)
    {
        var played = new List<CardBonus>();
        var used = own.Get("UseCards")!;
        for (int i = 0, count = Math.Min(used.Get<int>("Count"), 20); i < count; i++)
            if (Seen.GetValueOrDefault(used.Call("get_Item", i)!.Value<int>()) is { } card) played.Add(card);
        return played;
    }

    // What the played cards of the local player do that no native number shows: Powerful Attack's percent and the evade bonus. Without them
    // a certain KO read as impossible for the two seconds until the server's data had the card (2026-12-23).
    internal static PreRollCombat WithPlayed(RuntimeObject fight, PreRollCombat input, int role)
    {
        if (Own(fight, role) is not { } own) return input;
        var boost = input.Boost;
        var dodge = 0;
        foreach (var card in Played(own)) { boost = boost.Plus(card.FinalPercent); dodge += card.Dodge; }
        return role == 0 ? input with { Boost = boost }
            : input with { Modifiers = input.Modifiers with { DodgeBonus = Math.Max(input.Modifiers.DodgeBonus, Math.Min(6, dodge)) } };
    }

    private static RuntimeObject? Own(RuntimeObject fight, int role)
    {
        if (role is not (0 or 1) || Seen.Count == 0) return null;
        var own = fight.Get("fightData")?.Field(role == 0 ? "attackerInfo" : "defenderInfo");
        return own != null && own.Get<long>("PlayerId") == fight.Field(role == 0 ? "_AttackerData" : "_DefenderData")?.Field("player")?.Get<long>("Id") ? own : null;
    }

    // How likely each DEF from Low up is for the local defender whose cards are not rolled yet: two cards do not roll their sum evenly. Null: even.
    internal static (int Low, double[] Rolls)? DefenseRolls(RuntimeObject fight, int role, int min, int max)
    {
        if (role != 1 || max == min || Own(fight, role) is not { } own) return null;
        var played = Played(own).Where(card => !card.Attack).ToArray();
        return played.Length < 2 ? null : CardPlanner.Stat(min, max, played);
    }

    private static bool CardAdviceOn => Plugin.ActionAdvice.Value && Plugin.CardAdvice.Value;
    // What Card Advice goes for on that side; the encounter counts cards the same way.
    internal static CardAim Aim(bool attack) => CardAdviceOn ? CardPlanner.Aim((attack ? Plugin.CardAdviceAttack : Plugin.CardAdviceDefend).Value) : CardAim.Best;

    internal static void Update(RuntimeObject fight, RuntimeObject ui, PreRollCombat input, RuntimeObject attack, RuntimeObject defense)
    {
        if (!CardAdvisor.Valid(input)) { Clear(); return; }
        var role = ui.Field("playerState")!.Get<int>("selectedIndex");
        // 0 = local attacker, 1 = local defender, 2 = audience. Never read audience hands.
        if (role == 2)
        {
            // Spectators have no local ready button. Use public actor stats only,
            // before accessing cardItemList or the local hand/hover path.
            Clear(keepDice: true);
            if (Plugin.KoDiceTarget.Value && Plugin.KoSpectator.Value) CardDiceUi.Show(ui, attack, defense, input);
            else CardDiceUi.Clear();
            return;
        }
        if (role is not (0 or 1)) { Clear(); return; }
        var ready = ui.Field("com_Card")!.Field("btn_FinishPkCard")!;
        if (!GameUi.Visible(ready))
        {
            Clear(keepDice: true);
            if (Plugin.KoDiceTarget.Value) CardDiceUi.Show(ui, attack, defense, input);
            else CardDiceUi.Clear();
            return;
        }
        if (!CardAdviceOn) Clear(keepDice: true);

        var cards = fight.Field("cardItemList");
        var candidates = Candidates;
        candidates.Clear();
        var count = cards == null ? 0 : Math.Min(11, cards.Get<int>("Count"));
        for (var i = 0; i < count; i++)
        {
            var card = cards!.Call("get_Item", i)!;
            if (!GameUi.Visible(card) || card.Field("IsRelease")!.Value<bool>()) continue;
            var face = card.Field("com_Card");
            if (!GameUi.Visible(face) || face!.TypeName != "UICom_Card" || !face.Get<bool>("opened")) continue;
            var cost = face.Field("com_CardIcon")!.Field("Cost")!.Get<int>("selectedIndex");
            var config = card.Get("_config")!;
            var parameters = config.Get("Params")!;
            var length = parameters.Get<int>("Count");
            // Card 10013 has six (CardAdvisor.FromConfig); other lengths above three fail closed there.
            var values = length is >= 2 and <= 6 ? new int[length] : Array.Empty<int>();
            for (var index = 0; index < values.Length; index++)
                values[index] = parameters.Call("get_Item", index)!.Value<int>();
            var bonus = CardAdvisor.FromConfig(config.Get<int>("Id"), config.Get<int>("EffectType"),
                config.Get<int>("CardType"), values, config.Get("BuffIds")!.Get<int>("Count"),
                config.Get("CardIds")!.Get<int>("Count"), cost);
            if (bonus is { } parsed && parsed.Attack != (role == 0)) bonus = null;
            var usable = card.Field("_EnableUse")!.Value<bool>(); var blocked = ShushuShieldUi.BlocksCard(card.Pointer);
            var guid = card.Get("CardData")!.Field("Guid")!.Value<int>();
            Seen[guid] = bonus;
            candidates.Add(new(card, face, guid, bonus, cost, usable && !blocked, blocked));
        }

        var hit = Plugin.KoDiceTarget.Value && Plugin.KoCardHover.Value
            ? GameUi.PointerPath().FirstOrDefault(item => item.TypeName == "UIHandCard_Button_Card") : null;
        var hovered = default(HandCard);
        foreach (var candidate in candidates)
            if (candidate.Button.Pointer == hit?.Pointer) { hovered = candidate; break; }
        if (Plugin.KoDiceTarget.Value)
        {
            var preview = hovered.Button != null && hovered.Usable && ready.Get<bool>("touchable");
            CardDiceUi.Show(ui, attack, defense, input, preview ? hovered.Bonus : null, preview);
        }
        else CardDiceUi.Clear();
        if (!CardAdviceOn) { candidates.Clear(); return; }
        CardPlanUi.Read(fight, ui, input, role, candidates);
        // Optional counts only; no card IDs, local hand effects or private preview structures.
        if (Plugin.MinimalDiagnostics?.Detailed == true)
        { var supported = 0; foreach (var candidate in candidates) if (candidate.Bonus != null) supported++; Plugin.MinimalDiagnostics.CardCoverage(supported, candidates.Count - supported); }
        candidates.Clear(); // Do not retain native cards between refreshes.
    }

    // Card Advice needs no hiding between two scans: it ends by itself when they stop.
    internal static void Hide(bool keepDice = false)
    {
        if (!keepDice) CardDiceUi.Hide();
    }

    internal static void Animate()
    {
        CardDiceUi.Animate();
        CardPlanUi.Tick();
    }

    internal static void Clear(bool keepDice = false)
    {
        Candidates.Clear();
        CardPlanUi.Clear();
        if (!keepDice) CardDiceUi.Clear();
    }
}
