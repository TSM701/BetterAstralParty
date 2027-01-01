using UnityEngine;

namespace BetterAstralParty;

// 카드 추천 / Card Advice (rework user-settled 2026-12-23; rules in .agents/skills/bap-guide/references/rules/combat.md, drafts in artifacts/cc/card-combo-drafts):
// the cards CardPlanner advises stand in a yellow outline (white where the plan is about damage), the others under a dark film,
// and cords tie them to one capsule with the chance as it stands and as it would be with them. With 둘 다 표시 the cards beyond the
// saving set have a dashed outline, a dashed cord and a dashed pill in the capsule. CardUi hands over the hand five
// times a second; the frames between only move what follows a card. The game gives a card's button to another card after every
// play, so everything here goes by the card's Guid. All parts are the mod's own and take no input; no native card is changed.
internal static class CardPlanUi
{
    internal const string Feature = "CardAdvice"; // The settings row's action, so a tripped breaker grays it.
    private const int Pieces = 14;
    private const float PieceLength = 32, Flight = 3f, Stale = .6f;
    private static readonly Color Yellow = new(1f, 226 / 255f, 0f, 1f), White = new(1f, 1f, 1f, 1f), Ink = new(20 / 255f, 18 / 255f, 16 / 255f, 1f),
        PaleCord = new(236 / 255f, 214 / 255f, 140 / 255f, 1f), PaleInk = new(92 / 255f, 74 / 255f, 60 / 255f, 1f), Film = new(8 / 255f, 8 / 255f, 12 / 255f, 1f),
        Red = new(224 / 255f, 20 / 255f, 62 / 255f, 1f), Teal = new(0f, 150 / 255f, 160 / 255f, 1f),
        PaleRed = new(176 / 255f, 128 / 255f, 112 / 255f, 1f), PaleTeal = new(120 / 255f, 150 / 255f, 146 / 255f, 1f);

    // A value on its way to another one.
    private struct Slide
    {
        private float _from, _at, _time;
        internal float To { get; private set; }
        internal void Set(float value) { _from = To = value; _time = 0; }
        internal void Go(float to, float now, float delay, float time, bool back = false)
        { if (to == To) return; _from = At(now, back); To = to; _at = now + delay; _time = time; }
        internal bool Moving(float now) => _time > 0 && now < _at + _time;
        internal float At(float now, bool back = false) => !Moving(now) ? To : now <= _at ? _from
            : _from + (To - _from) * (back ? CardPlanLayout.Back((now - _at) / _time) : CardPlanLayout.Ease((now - _at) / _time));
    }

    // What the capsule says and which cards it is tied to. Core: those of the saving set, Split where there are others besides
    // them. Done: the plan was followed to its end.
    private sealed record Shown(PlanKind Kind, PlanOutcome Now, PlanOutcome Middle, PlanOutcome Then, HashSet<int> Cards, HashSet<int> Core, bool Done = false)
    {
        internal Shown(CardPlan plan) : this(plan.Kind, plan.Now, plan.Middle, plan.Then, Guids(plan.Cards), Guids(plan.Core)) { }
        internal bool Split { get; } = Core.Count < Cards.Count;
        // The figure that stands large: the saving set's beside a pill, else the plan's.
        internal PlanOutcome Main => Split ? Middle : Then;
        // Nothing to compare it with: no cards to play, all played, or only further ones left.
        internal bool Folded { get; } = Done || Cards.Count == 0 || Core.Count == 0;
    }

    private sealed class Cord
    {
        internal readonly RuntimeObject[] Inks = new RuntimeObject[Pieces], Fills = new RuntimeObject[Pieces];
        internal float Part, Tone, HomeAt = -1;
        internal bool FromCard, Fed, Dashed; // Fed: its card was seen this frame.
        internal int Used = Pieces; // How many of the pieces are visible.
        internal (float X, float Y, float Angle, float Held, float LagX, float LagY) End;
        internal (float Capsule, float Down, float X, float Y, float Angle, float Held, float LagX, float LagY, float From, float To) Drawn;
        internal (Color Ink, Color Fill)? Tint;
    }
    private sealed class Look { internal float On, Dark; internal bool Unknown, Dashed; internal Cord? Cord; }
    // The parts on one card's face, and what they show now.
    private sealed class Dress
    {
        internal RuntimeObject Button = null!, Face = null!;
        internal RuntimeObject? Under, Over, Dark, Mark, Dashes;
        internal readonly List<RuntimeObject?> Solid = new(); // The glow, the rim and the ring.
        internal float Rest, Zoomed, On = -1, Film = -1;
        internal bool Plain, Marked, Dashed;
    }

    private static readonly Dictionary<IntPtr, Dress> Dresses = new(); // By the card's button.
    private static readonly Dictionary<int, Look> Looks = new();
    private static readonly List<int> Hand = new(), Stable = new();
    private static readonly List<IntPtr> Gone = new();
    private static readonly List<int> GoneLooks = new();

    private static RuntimeObject? _com, _layer, _inks, _fills, _light;
    private static PlanCapsule? _capsule;
    private static (float X, float Y, float Width, float Height) _zone;
    private static int _role;

    // The numbers of the last scan, for the preview of another card, and the key that says they are still the same.
    private static (PlanFight Fight, CardBonus?[] Cards, int Cost, bool NoCounter)? _numbers;
    private static (PreRollCombat Input, int Role, int Cost, int Played, int Hand)? _key;
    private static Shown? _plan, _preview, _drawn;
    private static (int Guid, int Revision) _previewOf;
    private static int _revision;
    private static PlanKind _led;
    private static CardAim _aim;
    private static (int Guid, float At) _flight, _dropped;
    private static int _dragged;
    private static float _readAt, _idle, _shownAt, _finishAt = -1, _bumpAt = -10, _lastX;
    private static bool _hidden;
    private static Slide _x, _now, _main, _best, _fold, _open;
    private static float _wide = 240, _size; // The capsule's width once its figures have settled, and its scale, on its way to the one that fits.
    private static Shown? _measured;
    private static (float X, float Y, int Step) _aside; // How far the capsule has gone out of an enlarged card's way.

    // One scan of the local player's card step (CardUi.Update). hand: the cards on screen, in the hand's order.
    internal static void Read(RuntimeObject fight, RuntimeObject ui, PreRollCombat input, int role, List<HandCard> hand)
    {
        if (!Compatibility.Allowed(Feature)) return;
        try { Scan(fight, ui, input, role, hand); }
        catch (Exception ex) { Compatibility.Block(Feature, ex, Clear); }
    }

    internal static void Tick()
    {
        if (_com == null) return;
        try { if (Compatibility.Allowed(Feature)) Draw(); else Clear(); }
        catch (Exception ex) { Compatibility.Block(Feature, ex, Clear); }
    }

    private static void Scan(RuntimeObject fight, RuntimeObject ui, PreRollCombat input, int role, List<HandCard> hand)
    {
        var com = ui.Field("com_Card")!;
        if (_com?.Pointer != com.Pointer || _role != role) Clear();
        // Every reading here is the local player's own side of the fight on screen.
        var actor = fight.Field(role == 0 ? "_AttackerData" : "_DefenderData")!;
        var own = fight.Get("fightData")?.Field(role == 0 ? "attackerInfo" : "defenderInfo");
        if (own == null || own.Get<long>("PlayerId") != actor.Field("player")!.Get<long>("Id") || own.Get<int>("MaxCost") <= 0 || !input.Modifiers.PreRollDiceKnown) { Clear(); return; }
        if (_com == null)
        {
            (_com, _role) = (com, role);
            var hot = com.Field("com_CardHot")!;
            _zone = (hot.Get<float>("x"), hot.Get<float>("y"), hot.Get<float>("width"), hot.Get<float>("height"));
        }
        _readAt = Time.unscaledTime; _idle = 0;

        // The cards the server took, by Guid.
        var used = own.Get("UseCards")!;
        var played = new HashSet<int>();
        for (int i = 0, count = Math.Min(used.Get<int>("Count"), 20); i < count; i++) played.Add(used.Call("get_Item", i)!.Value<int>());
        Follow(_readAt); // First: a card may have been let go of since the last frame was drawn.
        hand = hand.Where(card => !played.Contains(card.Guid) && !Leaving(card.Button, card.Face)).ToList();
        // A card gone from the hand that the server has not taken yet is on its way, also if Follow missed it.
        if (_flight.Guid == 0 && _plan != null)
            foreach (var guid in Hand) if (!played.Contains(guid) && !hand.Any(card => card.Guid == guid)) _flight = (guid, _readAt);
        Hand.Clear();
        foreach (var card in hand) { Hand.Add(card.Guid); Wear(card); }
        Undress(hand);
        if (_dropped.Guid != 0) return; // Played or put back: Follow knows in a moment.
        // Until the server has answered for a card, the hand is already without it and the cost still with it.
        if (_flight.Guid != 0)
        {
            if (!played.Contains(_flight.Guid) && !Hand.Contains(_flight.Guid) && _readAt - _flight.At < Flight) return;
            _flight = default;
        }
        // The hand is dealt one card at a time: the first plan waits for two equal scans.
        var same = Hand.SequenceEqual(Stable);
        if (!same) { Stable.Clear(); Stable.AddRange(Hand); }
        if (!same && _plan == null) return;

        var cost = own.Get<int>("Cost");
        var hash = new HashCode();
        foreach (var card in hand) { hash.Add(card.Guid); hash.Add(card.Bonus); hash.Add(card.Cost); hash.Add(card.Blocked); }
        hash.Add(CardUi.Aim(true)); hash.Add(CardUi.Aim(false)); // Settings loaded or reset during the fight.
        var key = (input, role, cost, played.Count, hash.ToHashCode());
        if (_key == key) return;
        _key = key;

        var attack = role == 0;
        _aim = CardUi.Aim(attack);
        var bonuses = CardUi.Played(own).Where(card => card.Attack == attack).ToArray();
        var noCounter = input.Modifiers.NoCounter || bonuses.Any(card => card.PreventCounter);
        var (low, rolls) = attack ? CardPlanner.Stat(input.AttackMin, input.AttackMax, bonuses) : CardPlanner.Stat(input.DefenseMin, input.DefenseMax, bonuses);
        var numbers = new PlanFight(attack, input.Hp, low, rolls, attack ? input.DefenseMin : input.AttackMin, attack ? input.DefenseMax : input.AttackMax)
            { Modifiers = input.Modifiers, Boost = input.Boost, Incoming = attack && !noCounter && input.CounterAvailable == true ? Incoming(fight, input, own.Get<int>("MaxCost")) : 0 };
        // By cost, as the game itself decides it: while a card is on its way it marks the whole hand unusable.
        var cards = hand.Select(card => !card.Blocked && card.Cost <= cost ? card.Bonus : null).ToArray();
        _numbers = (numbers, cards, cost, noCounter); _revision++;

        CardPlan? before = null;
        if (_plan != null)
        {
            int kept = 0, core = 0;
            for (var i = 0; i < hand.Count; i++) { if (_plan.Cards.Contains(hand[i].Guid)) kept |= 1 << i; if (_plan.Core.Contains(hand[i].Guid)) core |= 1 << i; }
            before = new(_plan.Kind, kept, _plan.Now, _plan.Then) { Core = core };
        }
        // Once a plan for a KO was followed, the last cards are not advised for damage alone.
        var plan = CardPlanner.Choose(numbers, cards, cost, noCounter, before, damage: _led is not (PlanKind.Ko or PlanKind.SelfKo), aim: _aim)!.Value;
        foreach (var card in hand) Seat(card.Guid).Unknown = card.Bonus == null && !card.Blocked;
        if (plan.Cards != 0) { _led = plan.Kind; _plan = new(plan); }
        else if (_led != PlanKind.None) _plan = _plan is { Done: true } ? _plan : new(_led, plan.Now, plan.Now, plan.Now, new(), new(), Done: true);
        else _plan = plan.Kind == PlanKind.NoCards && cards.Any(card => card != null) ? new(plan) : null;
        _preview = null;
        if (Plugin.Diagnostics.IsRecording)
            Plugin.Diagnostics.State("fightPlan", FormattableString.Invariant($"role={role}; aim={_aim}; kind={plan.Kind}; take={System.Numerics.BitOperations.PopCount((uint)plan.Cards)}; core={System.Numerics.BitOperations.PopCount((uint)plan.Core)}; known={cards.Count(card => card != null)}; of={hand.Count}; used={played.Count}; cost={cost}; ")
                + FormattableString.Invariant($"now={plan.Now.EnemyKo:0.###}/{plan.Now.SelfKo:0.###}/{plan.Now.Damage:0.#}; middle={plan.Middle.EnemyKo:0.###}/{plan.Middle.SelfKo:0.###}; then={plan.Then.EnemyKo:0.###}/{plan.Then.SelfKo:0.###}/{plan.Then.Damage:0.#}; back={numbers.Incoming:0.###}"));
    }

    private static HashSet<int> Guids(int cards) => Enumerable.Range(0, Hand.Count).Where(i => (cards >> i & 1) != 0).Select(i => Hand[i]).ToHashSet();
    private static Look Seat(int guid) => Looks.TryGetValue(guid, out var look) ? look : Looks[guid] = new();

    // The own KO chance if the enemy survives and strikes back, read as at the encounter (GameUi.UpdateEncounter).
    private static double Incoming(RuntimeObject fight, PreRollCombat input, int limit)
    {
        var self = fight.Field("_AttackerData")!; var enemy = fight.Field("_DefenderData")!;
        if (input.AttackerHp <= 0 || PublicCombatEffects.Read(self, "encounter.self", enemy) is not { PreRollDiceKnown: true } modifiers) return 0;
        return CardPlanner.Incoming(input.AttackerHp, Math.Max(0, enemy.Get("Property")!.Field("ATK")!.Get<int>("Value")) + PublicCombatEffects.OnAttack(enemy, self).Attack, self.Get("Property")!.Field("DEF")!.Get<int>("Value"),
            modifiers, GameUi.ReadEncounterHand(fight)?.Cards ?? Array.Empty<CardBonus>(), limit, CardUi.Aim(false));
    }

    private static void Draw()
    {
        float now = Time.unscaledTime, step = Math.Min(Time.unscaledDeltaTime, .1f);
        _idle += step;
        // The fight left the card step on a way that does not clear, or the scan stopped: never leave the parts on pooled cards.
        if (_idle > Stale || _com!.Get<bool>("isDisposed")) { Clear(); return; }
        Follow(now);
        var show = _preview ?? _plan;
        if (show != null && !ReferenceEquals(show, _drawn)) Retarget(show, now);
        else if (show == null && _drawn != null) { _drawn = null; _hidden = true; }
        var faint = _preview != null;
        var active = _drawn is { Done: false } && !_hidden;

        // Cards.
        var com = _com.Pointer;
        float heads = 0; var headCount = 0;
        (float X, float Y, float Half, float Held) big = default; // The card that stands enlarged.
        foreach (var dress in Dresses.Values)
        {
            if (dress.Button.Get<bool>("isDisposed")) continue; // And its parts with it.
            var button = dress.Button.Pointer;
            var data = RuntimeObject.GetPointerOf(button, "CardData");
            // Back in the pool, or gone after its play.
            if (data == IntPtr.Zero || RuntimeObject.GetPointerOf(button, "parent") != com || !dress.Button.Get<bool>("visible")
                || !Looks.TryGetValue(RuntimeObject.FieldOf<int>(data, "Guid"), out var look)) { Apply(dress, 0, 0, false, false, dress.Dashed); continue; }
            var guid = RuntimeObject.FieldOf<int>(data, "Guid");
            var held = CardPlanLayout.Held(dress.Face.Get<float>("scaleX"), dress.Rest, dress.Zoomed);
            if (held > Math.Max(big.Held, .01f) && dress.Face.Get<bool>("visible")) big = (dress.Button.Get<float>("x"), dress.Button.Get<float>("y"), dress.Zoomed / dress.Rest / 2, held);
            var planned = active && _drawn!.Cards.Contains(guid);
            if (planned) look.Dashed = !_drawn!.Core.Contains(guid); // A card that leaves the plan keeps its look while it fades.
            var firm = planned && (!faint || _plan?.Cards.Contains(guid) == true);
            look.On = Toward(look.On, planned ? firm ? 1 : .55f : 0, step / .2f);
            look.Dark = Toward(look.Dark, active && !planned && _drawn!.Kind != PlanKind.NoCards ? 1 : 0, step / .2f);
            Apply(dress, look.On, .6f * look.Dark * (1 - held), look.Unknown && active, _drawn?.Kind == PlanKind.Damage, look.Dashed);
            if (planned)
            {
                look.Cord ??= NewCord(fromCard: now - _shownAt < CardPlanLayout.CordDelay + CardPlanLayout.CordGrow);
                var seat = dress.Button.Field<Vector2>("CustomPosition");
                heads += CardPlanLayout.Head(seat.x, seat.y, dress.Button.Field<float>("CustomRotation"), CardPlanLayout.CardHeight / 2).X; headCount++;
            }
            if (look.Cord is not { HomeAt: < 0 } cord) continue;
            cord.Fed = true;
            if (cord.Dashed != look.Dashed) { cord.Dashed = look.Dashed; cord.Drawn = default; }
            if (now - _shownAt >= CardPlanLayout.CordDelay || !planned) cord.Part = Toward(cord.Part, planned ? 1 : 0, step / CardPlanLayout.CordGrow);
            cord.Tone = Toward(cord.Tone, planned && !firm ? 1 : 0, step / CardPlanLayout.Peek);
            float cardX = dress.Button.Get<float>("x"), cardY = dress.Button.Get<float>("y"), keep = MathF.Exp(-step / .09f);
            // The place it was at a moment ago, which only a held card's cord trails behind.
            cord.End = (cardX, cardY, dress.Button.Get<float>("rotation"), held, held > 0 ? (cord.End.LagX + cord.End.X - cardX) * keep : 0, held > 0 ? (cord.End.LagY + cord.End.Y - cardY) * keep : 0);
        }

        // The capsule as wide as it is going to be, and small enough for its room.
        Compose(now);
        var size = CardPlanLayout.Fit(_wide, Plugin.UiScale.Value, _role == 0);
        // It glides to the middle of the cards still in the hand and stays there after the last one.
        if (headCount > 0)
        {
            var target = CardPlanLayout.CapsuleX(heads, headCount, _com.Get<float>("width"), _wide * size, _role == 0);
            if (_lastX == 0) _x.Set(target);
            else if (Math.Abs(target - _lastX) > .5f) _x.Go(target, now, faint ? 0 : CardPlanLayout.GlideDelay, CardPlanLayout.Glide, back: true);
            if (_lastX == 0 || Math.Abs(target - _lastX) > .5f) _lastX = target;
        }
        else if (_lastX == 0) _x.Set(_lastX = CardPlanLayout.CapsuleX(_com.Get<float>("width") / 2, 1, _com.Get<float>("width"), _wide * size, _role == 0));
        float x = _x.At(now, back: true), rest = _com.Get<float>("height") - CardPlanLayout.CapsuleLift;
        var (toX, toY, away) = big.Held == 0 ? (x, rest, 0) : CardPlanLayout.Aside(x, _wide * size, CardPlanLayout.CapsuleHeight * size,
            _com.Get<float>("width"), _com.Get<float>("height"), big.X, big.Y, CardPlanLayout.CardWidth * big.Half, CardPlanLayout.CardHeight * big.Half, _role == 0, _aside.Step);
        var near = now == _shownAt ? 1 : 1 - MathF.Exp(-step / CardPlanLayout.Follow); // It appears in its place.
        _aside = (_aside.X + (toX - x - _aside.X) * near, _aside.Y + (toY - rest - _aside.Y) * near, away);
        DrawCords(x + _aside.X, _aside.Y, now, step);
        _size += (size - _size) * near;
        DrawCapsule(x + _aside.X, rest + _aside.Y, _size, now);
    }

    // What the player does with a card between two scans: holding one over the drop zone, letting one go.
    private static void Follow(float now)
    {
        var drag = GameUi.LiveDrag()?.Pointer ?? IntPtr.Zero;
        var dress = drag != IntPtr.Zero && Dresses.TryGetValue(drag, out var found) ? found : null;
        var guid = dress == null ? 0 : GuidOf(dress);
        if (_dragged != 0 && guid != _dragged) _dropped = (_dragged, now);
        _dragged = guid;
        if (_dropped.Guid != 0)
        {
            if (!Dresses.Values.Any(card => GuidOf(card) == _dropped.Guid && !Leaving(card.Button, card.Face)))
            { Play(_dropped.Guid, now); _dropped = default; }
            else if (now - _dropped.At > .6f) _dropped = default;
        }

        // A card outside the plan over the drop zone, where letting go plays it: the plan that would then follow.
        if (guid == 0 || _flight.Guid != 0 || _numbers is not { } numbers || _plan is not { Done: false, Cards.Count: > 0 } || _plan.Cards.Contains(guid) || !OverZone(dress!))
        { if (_dropped.Guid == 0) (_preview, _previewOf) = (null, default); return; }
        if (_previewOf == (guid, _revision)) return;
        _previewOf = (guid, _revision); _preview = null;
        var index = Hand.IndexOf(guid);
        if (index < 0 || index >= numbers.Cards.Length || numbers.Cards[index] == null) return;
        if (CardPlanner.Choose(numbers.Fight, numbers.Cards, numbers.Cost, numbers.NoCounter, must: index, damage: _plan.Kind == PlanKind.Damage, aim: _aim) is { } plan)
            _preview = new(plan);
    }

    // The game takes a card it plays out of input as it is let go of, hides its face 0.1 s later and asks the server after 0.5 s,
    // when the button goes back too (FightWindow.DragEndEvent); a card that is not played goes back to the hand as it was.
    private static bool Leaving(RuntimeObject button, RuntimeObject face) => !button.Get<bool>("touchable") || !button.Get<bool>("visible") || !face.Get<bool>("visible");

    private static int GuidOf(Dress dress) => !dress.Button.Get<bool>("isDisposed") && RuntimeObject.GetPointerOf(dress.Button.Pointer, "CardData") is var data && data != IntPtr.Zero
        ? RuntimeObject.FieldOf<int>(data, "Guid") : 0;

    private static bool OverZone(Dress dress)
    {
        float x = dress.Button.Get<float>("x") - _zone.X, y = dress.Button.Get<float>("y") - _zone.Y;
        return x > 0 && y > 0 && x < _zone.Width && y < _zone.Height;
    }

    // The cord lets go and a light runs home; the figures wait for the server's answer (Scan).
    private static void Play(int guid, float now)
    {
        if (_plan == null) return;
        if (_preview?.Cards.Contains(guid) == true) { _plan = _preview; _led = _plan.Kind; _drawn = _plan; }
        _preview = null; _previewOf = default;
        _plan.Core.Remove(guid);
        if (_plan.Cards.Remove(guid) && Looks.TryGetValue(guid, out var look))
        {
            look.On = 0;
            if (look.Cord is { HomeAt: < 0 } cord) { cord.HomeAt = now; _bumpAt = now; }
        }
        _flight = (guid, now); _key = null; // A refused card comes back to the same numbers.
        if (Plugin.Diagnostics.IsRecording) Plugin.Diagnostics.Write($"fightPlan.play left={_plan.Cards.Count}");
    }

    private static double Value(PlanOutcome outcome, PlanKind kind) => kind == PlanKind.Damage ? outcome.Damage
        : kind == PlanKind.Ko || kind == PlanKind.NoCards && _role == 0 ? outcome.EnemyKo : outcome.SelfKo;

    private static void Retarget(Shown next, float now)
    {
        var fresh = _drawn == null || _hidden;
        if (next.Done && fresh) { _drawn = next; _hidden = true; return; } // Nothing to end.
        float from = (float)Value(next.Now, next.Kind), to = (float)Value(next.Main, next.Kind), top = (float)Value(next.Then, next.Kind), fold = next.Folded ? 1 : 0, open = next.Split ? 1 : 0;
        if (fresh || _drawn!.Kind != next.Kind)
        {
            _now.Set(from); _main.Set(fresh ? from : to); _best.Set(fresh ? from : top); _fold.Set(fold); _open.Set(open);
            if (fresh) { _shownAt = now; _lastX = 0; _main.Go(to, now, CardPlanLayout.FigureDelay, CardPlanLayout.FigureTime); _best.Go(top, now, CardPlanLayout.FigureDelay, CardPlanLayout.FigureTime); }
        }
        else
        {
            _now.Go(from, now, 0, .35f); _main.Go(to, now, 0, .35f); _best.Go(top, now, 0, .35f);
            _fold.Go(fold, now, 0, CardPlanLayout.Collapse); _open.Go(open, now, 0, CardPlanLayout.Collapse);
        }
        _finishAt = next.Done ? now : -1; _hidden = false; _drawn = next;
    }

    private static float Toward(float value, float target, float step) => value < target ? Math.Min(target, value + step) : Math.Max(target, value - step);

    // ---- on the cards ----

    private static void Wear(HandCard card)
    {
        if (Dresses.TryGetValue(card.Button.Pointer, out var dress) && dress.Face.Pointer == card.Face.Pointer) return;
        if (dress != null) Strip(dress);
        var rest = card.Button.Field<Vector2>("zoomOutScale").x;
        Dresses[card.Button.Pointer] = new() { Button = card.Button, Face = card.Face, Rest = rest > 0 ? rest : card.Face.Get<float>("scaleX"), Zoomed = card.Button.Field<Vector2>("zoomInScale").x };
    }

    private static void Undress(List<HandCard> hand)
    {
        Gone.Clear();
        foreach (var pointer in Dresses.Keys) if (!hand.Any(card => card.Button.Pointer == pointer)) Gone.Add(pointer);
        foreach (var pointer in Gone) { Strip(Dresses[pointer]); Dresses.Remove(pointer); }
        GoneLooks.Clear();
        foreach (var (guid, look) in Looks) if (!Hand.Contains(guid) && look.Cord == null) GoneLooks.Add(guid);
        foreach (var guid in GoneLooks) Looks.Remove(guid);
    }

    private static void Strip(Dress dress) { GameUi.Dispose(dress.Under); GameUi.Dispose(dress.Over); dress.Under = dress.Over = dress.Dark = dress.Mark = dress.Dashes = null; dress.Solid.Clear(); dress.On = dress.Film = -1; }

    // The outline and its glow lie under the card's own art, the film and the mark over it, all sized for the card at rest.
    private static void Apply(Dress dress, float on, float film, bool marked, bool plain, bool dashed)
    {
        if (on > 0 && dress.Under == null)
        {
            dress.Under = OnFace(dress, 0);
            Frame(dress, "glow", 25, 34, distance => distance < -4 ? 0 : distance <= 12 ? .8f : .8f * MathF.Pow(Math.Max(0, 1 - (distance - 12) / 36), 2), Yellow, solid: true);
            Frame(dress, "rim", 10, 22, ShapeRaster.Between(11, 16), Ink, solid: true);
            Frame(dress, "ring", 10, 22, ShapeRaster.Between(-3, 12), Yellow, solid: true);
            dress.On = -1; dress.Plain = dress.Dashed = false;
        }
        if (on > 0 && dress.Dashed != dashed)
        {
            dress.Dashed = dashed;
            if (dashed) dress.Dashes ??= DashedFrame(dress);
            dress.Dashes?.Set("visible", dashed);
            dress.Solid[0]?.Set("alpha", dashed ? .55f : 1f);
            // Without the dashes' mask the card keeps its solid outline.
            for (var i = 1; i < dress.Solid.Count; i++) dress.Solid[i]?.Set("visible", !dashed || dress.Dashes == null);
        }
        if (dress.Under != null && dress.On != on) { dress.On = on; dress.Under.Set("alpha", on); dress.Under.Set("visible", on > 0); }
        if (on > 0 && dress.Plain != plain) { dress.Plain = plain; foreach (var i in new[] { 0, 2 }) dress.Solid[i]?.Set("color", plain ? White : Yellow); }
        if ((film > 0 || marked) && dress.Over == null)
        {
            dress.Over = OnFace(dress, -1);
            dress.Dark = Frame(dress, "film", 1, 12, ShapeRaster.Between(-9999, 0), Film);
            dress.Mark = NoteUi.Badge(dress.Over, Size(dress).Width - 24, 24, 15);
            dress.Mark.Set("visible", false); dress.Film = -1; dress.Marked = false;
        }
        if (dress.Dark != null && dress.Film != film) { dress.Film = film; dress.Dark.Set("alpha", film); dress.Dark.Set("visible", film > 0); }
        if (dress.Mark != null && dress.Marked != marked) { dress.Marked = marked; dress.Mark.Set("visible", marked); }
    }

    private static (float Width, float Height) Size(Dress dress) => (dress.Face.Get<float>("width") * dress.Rest, dress.Face.Get<float>("height") * dress.Rest);

    private static RuntimeObject OnFace(Dress dress, int index)
    {
        var part = RuntimeObject.New(RuntimeObject.FindClass("FairyGUI", "GComponent"));
        part.Set("touchable", false);
        if (index < 0) dress.Face.Call("AddChild", part); else dress.Face.Call("AddChildAt", part, index);
        part.Call("SetScale", 1 / dress.Rest, 1 / dress.Rest);
        return part;
    }

    // A contour of the card (ShapeRaster.Contour): margin units of see-through edge, corner units kept unstretched past them.
    private static RuntimeObject? Frame(Dress dress, string key, float margin, float corner, Func<float, float> alpha, Color color, bool solid = false)
    {
        var size = (int)(2 * (margin + corner) * ShapeRaster.Density);
        var image = SmoothShape.StretchImage("cardPlan." + key, size, () => ShapeRaster.Contour(size, margin * ShapeRaster.Density, 10 * ShapeRaster.Density, alpha));
        if (solid) dress.Solid.Add(image); else if (image == null) return null;
        if (image == null) return null;
        (solid ? dress.Under : dress.Over)!.Call("AddChild", image);
        var (width, height) = Size(dress);
        image.Call("SetSize", width + 2 * margin, height + 2 * margin);
        image.Call("SetXY", -margin, -margin);
        image.Set("color", color);
        return image;
    }

    // Dashes do not stretch, so this mask holds the whole card, 290 units across, just small enough for an atlas page.
    private static RuntimeObject? DashedFrame(Dress dress)
    {
        const int size = 506; const float across = 290, density = size / across;
        var image = SmoothShape.MaskImage("cardPlan.dashed", size, () => ShapeRaster.Dashed(size, (CardPlanLayout.CardWidth / 2 + 4) * density, (CardPlanLayout.CardHeight / 2 + 4) * density, 13 * density,
            21 * density, 15 * density, (10 * density, 2 * density, Ink.r, Ink.g, Ink.b), (6 * density, 0, Yellow.r, Yellow.g, Yellow.b)));
        if (image == null) return null;
        dress.Under!.Call("AddChild", image);
        var (width, height) = Size(dress);
        float wide = across * width / CardPlanLayout.CardWidth, high = across * height / CardPlanLayout.CardHeight;
        image.Call("SetSize", wide, high);
        image.Call("SetXY", (width - wide) / 2, (height - high) / 2);
        return image;
    }

    // ---- cords ----

    private static Cord NewCord(bool fromCard)
    {
        if (_layer == null)
        {
            // Under every card: the first card of the hand has sorting order 0, like the panel's own children.
            _layer = RuntimeObject.New(RuntimeObject.FindClass("FairyGUI", "GComponent"));
            _layer.Set("touchable", false); _layer.Set("fairyBatching", true); // As in CardDiceUi: its fills never go under its inks.
            _com!.Call("AddChildAt", _layer, 1);
            _inks = NativeUi.Component(_layer, 0, 0); _fills = NativeUi.Component(_layer, 0, 0); _light = NativeUi.Component(_layer, 0, 0);
            SmoothShape.Create(_light, -15, -15, 30, 30, new(1f, .94f, .55f, .4f), 15, 15, 15, 15);
            SmoothShape.Create(_light, -8, -8, 16, 16, White, 8, 8, 8, 8);
            _light.Set("visible", false);
        }
        var cord = new Cord { FromCard = fromCard };
        for (var i = 0; i < Pieces; i++) { cord.Inks[i] = Piece(_inks!, "cardPlan.cord.dark", 12); cord.Fills[i] = Piece(_fills!, "cardPlan.cord", 7); }
        return cord;
    }

    internal static RuntimeObject Piece(RuntimeObject parent, string key, float width)
    {
        var piece = SmoothShape.MaskImage(key, 32, () => ShapeRaster.Band(32, width * ShapeRaster.Density)) ?? throw new TypeLoadException("SmoothShape masks unavailable");
        parent.Call("AddChild", piece);
        piece.Call("SetSize", PieceLength, 32f / ShapeRaster.Density);
        piece.Call("SetPivot", 0f, .5f, true);
        return piece;
    }

    private static void DrawCords(float capsule, float down, float now, float step)
    {
        Span<(float X, float Y)> path = stackalloc (float, float)[Pieces + 1];
        Span<(float X, float Y, float EndX, float EndY)> dashes = stackalloc (float, float, float, float)[Pieces];
        var height = _com!.Get<float>("height") + down;
        var lit = false;
        foreach (var (guid, look) in Looks)
        {
            if (look.Cord is not { } cord) continue;
            var home = cord.HomeAt < 0 ? 0 : (now - cord.HomeAt) / CardPlanLayout.Home;
            var fed = cord.Fed; cord.Fed = false;
            if (!fed && cord.HomeAt < 0) cord.Part = Toward(cord.Part, 0, step / CardPlanLayout.CordGrow);
            if (home >= 1 || cord.HomeAt < 0 && cord.Part <= 0 && (!fed || _drawn?.Cards.Contains(guid) != true)) { Cut(cord); look.Cord = null; continue; }
            var end = cord.End;
            float from = 0, to = cord.Part;
            if (cord.HomeAt >= 0) to = CardPlanLayout.Rest(home);
            else if (cord.FromCard && cord.Part < 1) (from, to) = (1 - cord.Part, 1);
            else cord.FromCard = false;
            if (to - from <= .01f) { Use(cord, 0); cord.Drawn = default; continue; }
            var fill = _drawn?.Kind == PlanKind.Damage ? White : Yellow;
            var tint = (Mix(Ink, PaleInk, cord.Tone), Mix(fill, PaleCord, cord.Tone));
            if (cord.Tint != tint) { cord.Tint = tint; foreach (var piece in cord.Inks) piece.Set("color", tint.Item1); foreach (var piece in cord.Fills) piece.Set("color", tint.Item2); }
            var drawn = (capsule, down, end.X, end.Y, end.Angle, end.Held, end.LagX, end.LagY, from, to);
            if (cord.HomeAt < 0 && Near(drawn, cord.Drawn)) continue;
            cord.Drawn = drawn;
            CardPlanLayout.Cord(path, capsule, height, end.X, end.Y, end.Angle, end.Held, end.LagX, end.LagY, from, to);
            if (cord.HomeAt >= 0)
            {
                CardPlanLayout.Swing(path, home);
                lit = true; _light!.Call("SetXY", path[Pieces].X, path[Pieces].Y);
            }
            var used = Pieces;
            if (cord.Dashed) used = CardPlanLayout.Dashes(path, dashes);
            else for (var i = 0; i < Pieces; i++) dashes[i] = (path[i].X, path[i].Y, path[i + 1].X, path[i + 1].Y);
            Use(cord, used);
            // Each piece reaches a little into its neighbours, so no gap shows on a bend; a dash has its dark rim at both ends.
            for (var i = 0; i < used; i++) { Place(cord.Inks[i], dashes[i], cord.Dashed ? 2 : 1); Place(cord.Fills[i], dashes[i], cord.Dashed ? 0 : 1); }
        }
        if (_light != null && _light.Get<bool>("visible") != lit) _light.Set("visible", lit);
    }

    private static void Use(Cord cord, int pieces)
    {
        for (var i = Math.Min(pieces, cord.Used); i < Math.Max(pieces, cord.Used); i++) { cord.Inks[i].Set("visible", i < pieces); cord.Fills[i].Set("visible", i < pieces); }
        cord.Used = pieces;
    }

    // A piece of a cord from one point to another, `longer` at both ends.
    internal static void Place(RuntimeObject piece, (float X, float Y, float EndX, float EndY) at, float longer)
    {
        float dx = at.EndX - at.X, dy = at.EndY - at.Y, length = MathF.Max(.01f, MathF.Sqrt(dx * dx + dy * dy));
        piece.Call("SetXY", at.X - dx / length * longer, at.Y - dy / length * longer);
        piece.Set("rotation", MathF.Atan2(dy, dx) * 180 / MathF.PI);
        piece.Call("SetScale", (length + 2 * longer) / PieceLength, 1f);
    }

    private static bool Near((float, float, float, float, float, float, float, float, float, float) a, (float, float, float, float, float, float, float, float, float, float) b) =>
        Math.Abs(a.Item1 - b.Item1) + Math.Abs(a.Item2 - b.Item2) + Math.Abs(a.Item3 - b.Item3) + Math.Abs(a.Item4 - b.Item4) + Math.Abs(a.Item5 - b.Item5) + Math.Abs(a.Item7 - b.Item7) + Math.Abs(a.Item8 - b.Item8) < .1f
        && Math.Abs(a.Item6 - b.Item6) + Math.Abs(a.Item9 - b.Item9) + Math.Abs(a.Item10 - b.Item10) < .001f;

    private static Color Mix(Color a, Color b, float t)
    { a.r += (b.r - a.r) * t; a.g += (b.g - a.g) * t; a.b += (b.b - a.b) * t; return a; }

    private static void Cut(Cord cord) { foreach (var piece in cord.Inks) GameUi.Dispose(piece); foreach (var piece in cord.Fills) GameUi.Dispose(piece); }

    // ---- the capsule ----

    // The capsule's words, figures and layout, before its place is worked out from its width.
    private static void Compose(float now)
    {
        if (_drawn == null || _hidden) return;
        if (_capsule == null)
        {
            _capsule = new(_com!);
            _capsule.Root.Set("sortingOrder", 99); // Over the hand, under the enlarged card (100), which it gets out of the way of (Aside).
        }
        var one = _drawn.Kind == PlanKind.NoCards;
        _capsule.Write(PlanCapsule.Lead, one ? ModText.Korean ? "카드 없이" : "No cards:" : "");
        _capsule.Write(PlanCapsule.Word, ModText.Text(_drawn.Kind == PlanKind.Damage ? "평균 피해" : _drawn.Kind == PlanKind.Ko || one && _role == 0 ? "KO" : "내 KO"));
        if (!ReferenceEquals(_measured, _drawn))
        {
            // From the figures it ends at, so that counting does not move it.
            _measured = _drawn;
            _capsule.Write(PlanCapsule.Now, Figure(default, _drawn.Now, now)); _capsule.Write(PlanCapsule.Main, Figure(default, _drawn.Main, now)); _capsule.Write(PlanCapsule.Best, Figure(default, _drawn.Then, now));
            _wide = MathF.Ceiling(_capsule.Width(_fold.To, _open.To) / 24) * 24;
        }
        _capsule.Write(PlanCapsule.Now, Figure(_now, _drawn.Now, now));
        _capsule.Write(PlanCapsule.Main, Figure(_main, _drawn.Main, now));
        _capsule.Write(PlanCapsule.Best, Figure(_best, _drawn.Then, now));
        var good = _drawn.Kind == PlanKind.SelfKo;
        _capsule.Paint(_drawn.Kind == PlanKind.Damage ? Ink : _preview != null ? good ? PaleTeal : PaleRed : good ? Teal : Red);
        _capsule.LayOut(_fold.At(now), _open.At(now));
    }

    private static void DrawCapsule(float x, float y, float size, float now)
    {
        if (_capsule == null) return;
        float finished = _finishAt < 0 ? 0 : now - _finishAt, pop = now - _shownAt - CardPlanLayout.CapsuleDelay;
        if (finished > CardPlanLayout.Leave + CardPlanLayout.LeaveTime) _hidden = true;
        var shown = _drawn != null && !_hidden && pop > 0;
        _capsule.Root.Set("visible", shown);
        if (!shown) return;
        var bump = CardPlanLayout.Bump(now - _bumpAt);
        var leaving = 1 - CardPlanLayout.Ease((finished - CardPlanLayout.Leave) / CardPlanLayout.LeaveTime);
        var scale = size * AdviceText.RecommendationScale(pop) * (1 + .13f * bump) * (.85f + .15f * leaving);
        _capsule.Root.Call("SetXY", x, y);
        _capsule.Root.Call("SetScale", scale, scale);
        _capsule.Root.Set("alpha", leaving);
        _capsule.Glow(bump);
        _capsule.Refresh();
    }

    // The exact figure once it has settled, so that a chance short of certain never reads 0 % or 100 %.
    private static string Figure(Slide slide, PlanOutcome outcome, float now)
    {
        var value = Value(outcome, _drawn!.Kind);
        if (_drawn.Kind == PlanKind.Damage) return ((int)Math.Round(slide.Moving(now) ? slide.At(now) : value, MidpointRounding.AwayFromZero)).ToString(System.Globalization.CultureInfo.InvariantCulture);
        return slide.Moving(now) ? (int)MathF.Round(Math.Clamp(slide.At(now), 0f, 1f) * 100) + "%" : CombatAdvisor.WholePercent(value);
    }

    internal static void Clear()
    {
        if (_com == null) return;
        _com = null;
        try { foreach (var dress in Dresses.Values) Strip(dress); }
        finally
        {
            var (layer, capsule) = (_layer, _capsule);
            _layer = _inks = _fills = _light = null; _capsule = null;
            Dresses.Clear(); Looks.Clear(); Hand.Clear(); Stable.Clear();
            _numbers = null; _key = null; _plan = _preview = _drawn = _measured = null;
            _previewOf = default; _flight = _dropped = default; _dragged = 0; _led = PlanKind.None;
            _finishAt = -1; _bumpAt = -10; _lastX = 0; _hidden = false; _aside = default;
            try { GameUi.Dispose(layer); } finally { GameUi.Dispose(capsule?.Root); }
        }
    }
}
