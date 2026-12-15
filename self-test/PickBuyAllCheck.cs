using BetterAstralParty;

// Pick & Buy All's remembered presets (issue #26, 2026-12-15): the card's presets are remembered as they show when it closes,
// a preset with no goods that day keeps what it had, and one turned yellow only by another preset's goods is never added.
static class PickBuyAllCheck
{
    internal static void Run()
    {
        void Check(bool value, string name) { if (!value) throw new Exception("Pick & Buy memory regression: " + name); }
        int[] None = Array.Empty<int>(), Every = { 1, 2, 3, 4 };
        string Remember(string saved, int[] usable, int[] shown, int[] pressed) =>
            PickBuyAllPlan.Write(PickBuyAllPlan.Remember(PickBuyAllPlan.Read(saved), usable, shown, pressed));
        Check(PickBuyAllPlan.Read("") is { Length: 0 } && PickBuyAllPlan.Read(null) is { Length: 0 }, "nothing saved ticks nothing");
        Check(PickBuyAllPlan.Read("2, 1,2") is [1, 2] && PickBuyAllPlan.Read("0,5,x,-1,3") is [3] && PickBuyAllPlan.Read("+1") is { Length: 0 }, "the saved text reads strictly");
        Check(PickBuyAllPlan.Write(new[] { 3, 1, 3, 9 }) == "1,3", "the saved text writes ascending, known tiers only");
        Check(Remember("", Every, new[] { 1, 2 }, new[] { 1, 2 }) == "1,2", "the presets pressed on are remembered");
        Check(Remember("1,2", Every, None, None) == "", "a card closed with nothing on forgets them");
        Check(Remember("1,3", new[] { 1, 2, 4 }, new[] { 1 }, None) == "1,3", "a day without a 50% sale keeps the sale preset");
        Check(Remember("1,3", new[] { 2, 3, 4 }, new[] { 3 }, None) == "1,3", "free goods already claimed keep the free preset");
        Check(Remember("1,3", new[] { 1, 3, 4 }, new[] { 1 }, None) == "1", "a sale preset unticked on a sale day is forgotten");
        Check(Remember("1,2", None, None, None) == "1,2", "an empty shelf changes nothing");
        Check(Remember("", new[] { 1 }, new[] { 2 }, new[] { 2 }) == "", "a preset without goods is never added");
        // Overlapping presets (2026-12-15): yellow only because another preset's goods are ticked adds nothing.
        Check(Remember("1", new[] { 1, 4 }, new[] { 1, 4 }, None) == "1", "free alone on a free-only shelf never saves All");
        Check(Remember("2", Every, new[] { 2, 3 }, None) == "2", "badges alone never save the sale when every sale goods is a badge");
        Check(Remember("", Every, new[] { 1 }, None) == "", "rows ticked by hand add no preset");
        Check(Remember("1", Every, Every, new[] { 4 }) == "1,4", "All pressed on is remembered, the presets it covers are not");
        // 구매 saves first; the card closed after the bought goods left the shelf keeps the presets the purchase emptied.
        var atBuy = Remember("", Every, new[] { 1, 2 }, new[] { 1, 2 });
        Check(atBuy == "1,2" && Remember(atBuy, new[] { 3, 4 }, None, new[] { 1, 2 }) == "1,2", "a purchase that empties its presets keeps them");
        // The card's size (2026-12-15): full rows while the card and the mascot fit, shorter rows only past that, and the card
        // centred below the mascot; free goods show 100 % off like the shelf.
        float Rows(int n, float panel = 1080f) => PickBuyAllPlan.RowHeight(n, panel, 74f, 250f, 75f, 8f);
        Check(Rows(4) == 74f && Rows(8) == 74f && Rows(9) == 74f, "rows stay full height for a day's shelf");
        Check(Rows(12) == 61f && 250f + 12 * Rows(12) <= 1080f - 16f - 75f && Rows(0) == 74f, "rows shrink only to fit the panel");
        Check(Rows(8, 900f) == 69f && Rows(40) >= 1f, "a shorter panel shrinks them sooner");
        Check(PickBuyAllPlan.CardTop(546f, 1080f, 75f, 8f) == 267f && PickBuyAllPlan.CardTop(982f, 1080f, 75f, 8f) == 83f, "the card is centred below the mascot");
        Check(PickBuyAllPlan.Off(0, 50) == 100 && PickBuyAllPlan.Off(25, 50) == 50 && PickBuyAllPlan.Off(30, 100) == 70, "discounts read as the shelf's");
        Check(PickBuyAllPlan.Off(50, 50) == 0 && PickBuyAllPlan.Off(0, 0) == 0 && PickBuyAllPlan.Off(60, 50) == 0, "no discount shows no tag");
    }
}
