using UnityEngine;

namespace BetterAstralParty;

// KO Dice Target (user-settled 2026-12-23, drafts 가 and then 나 of artifacts/cc/ko-rework-drafts): the outcome's word in the middle over the
// fight's headers and the six faces of each side's die beside it, the ones that meet the condition lit and tied to it. As the fighters part
// the defense faces go under the word, between the game's dice. The attack roll rings its face, the defense faces answer it, and the
// server's decided hit settles the word. All parts are the mod's own and take no input.
internal static class CardDiceUi
{
    internal const string Feature = "KoDiceTarget"; // The settings row's action, so a tripped breaker grays it.
    private static readonly Color Ink = new(20 / 255f, 18 / 255f, 16 / 255f, 1f), White = new(1f, 1f, 1f, 1f), Cream = new(1f, 251 / 255f, 240 / 255f, 1f), Yellow = new(1f, 226 / 255f, 0f, 1f),
        Red = new(224 / 255f, 20 / 255f, 62 / 255f, 1f), Green = new(20 / 255f, 150 / 255f, 70 / 255f, 1f), Grey = new(96 / 255f, 92 / 255f, 96 / 255f, 1f);
    private const int DigitSize = 25;
    private const float Box = 60; // A disc's image, with its soft shadow.

    private sealed class DieFace
    {
        internal RuntimeObject? Off, On, Ring;
        internal RuntimeObject Digit = null!;
        internal float Tone = 1;
        internal Fade Lit, Hot;
        internal (float X, float Y, float Scale, float On, float Ring, float Alpha) Drawn = (0, 0, -1, 0, 0, 0);
    }

    private static RuntimeObject? _root, _bands, _tag, _word, _plainWord, _glow, _shadow, _body, _badge;
    private static UnknownEffectsHelp? _help;
    private static readonly RuntimeObject[] Rows = new RuntimeObject[2], Thick = new RuntimeObject[2], Thin = new RuntimeObject[2];
    private static readonly DieFace[,] Dice = new DieFace[2, 7];
    private static int _language;

    // What was asked for last, and what stands because of it.
    private static (PreRollCombat Input, CardBonus? Card, bool Hover, int Die, bool Rolled, bool Evade, bool Choosing, bool Best, int Role)? _key;
    private static KoView? _view;
    private static bool _survival;
    private static int[] _unknown = Array.Empty<int>();
    private static string _text = "";
    private static KoTone _tone;
    private static (string Word, KoTone Tone, float At, bool Turn)? _next;
    // Moments: when the view and its faces came, when the fighters parted, when the attack and the defense die landed, when the faces are to
    // fold in, how long the view moves.
    private static float _shownAt, _openAt, _partedAt, _rolledAt, _hitAt, _foldAt, _busyUntil, _hideAt;
    internal static float DamageAt { get; private set; } // When Final Damage may take the faces' place; 0: they are not in its way.
    private static int _rolled, _hit;
    private static bool _early; // The faces were folded in before the roll already.
    private static bool _fresh = true; // No frame of this view was drawn yet.
    private static bool _held; // The own choice is open and one of its buttons had a condition: the faces stay until it is made.
    private static float _headers = 300; // Where the two headers stand in the card step, in units of the panel at 1080; so in the captures.
    private static Fade _close, _band, _width;
    private static (float At, float Size, float Time, float Stay) _pop;
    private static float _shakeAt, _glowAt;
    private static (float, float, float, float)? _placed;

    // The fight on screen: its window's content, the two world-space panels and the camera that shows them.
    private static RuntimeObject? _ui, _attack, _defense;
    private static Camera? _camera;
    // The dice step: its actors and numbers, and the server's rolled card values for a viewer with nothing left to choose.
    private static RuntimeObject? _attacker, _defender;
    private static PreRollCombat _resolved;
    private static (int? Attack, int? Defense)? _cards;
    private static RuntimeObject? _director;
    private static bool _final; // The server's decided hit owns the word.
    private static bool _covered; // The attack die was seen unthrown in this exchange, so a number in step 4 is no earlier one left there.
    private static (int Step, bool Ended, bool Chosen) _moved;
    private static int Step => _ui!.Field("step")!.Get<int>("selectedIndex");
    private static int Role => _ui!.Field("playerState")!.Get<int>("selectedIndex");

    // ---- what the fight says

    // The card step: the local player's cards, or the wait for the others.
    internal static void Show(RuntimeObject ui, RuntimeObject attack, RuntimeObject defense, PreRollCombat input, CardBonus? card = null, bool hover = false)
    {
        if (!Plugin.KoDiceTarget.Value) { Clear(); return; }
        if (!Compatibility.Allowed(Feature)) return;
        try
        {
            if (_final || _rolledAt >= 0) Reset(); // The next exchange in the same window: a counterattack.
            _attacker = _defender = null;
            Bind(ui, attack, defense);
            Draw(input, card, hover, 0, false, false, false);
        }
        catch (Exception ex) { Compatibility.Block(Feature, ex, () => Clear()); }
    }

    // Between the card step and the dice a pointed card is no preview any more.
    internal static void Settle()
    {
        if (_key is { Hover: true } key && _ui != null) Show(_ui, _attack!, _defense!, key.Input);
    }

    // From step 4 on, in which the attack die is thrown; a local defender's from the dice step on, where its choice opens.
    internal static void BindResolved(RuntimeObject ui, RuntimeObject attacker, RuntimeObject defender, PreRollCombat input, (int? Attack, int? Defense)? cards = null)
    {
        if (!Plugin.KoDiceTarget.Value) { Clear(); return; }
        if (!Compatibility.Allowed(Feature)) return;
        // A counterattack swaps the director's actors: its roll starts a new exchange. So does step 4 after a decided hit, with the same ones.
        var another = _attacker != null && (_attacker.Pointer != attacker.Pointer || _defender!.Pointer != defender.Pointer);
        _attacker = attacker; _defender = defender; _resolved = input; _cards = cards;
        try { Bind(ui, attacker.Field("com_Attack")!, defender.Field("com_Defend")!); if (another || _final && Step == 4) Reset(); }
        catch (Exception ex) { Compatibility.Block(Feature, ex, () => Clear()); }
    }

    internal static void PollResolved()
    {
        if (_ui == null || !Compatibility.Allowed(Feature)) return;
        try
        {
            if (!Plugin.KoDiceTarget.Value || !GameUi.Visible(_ui)) { if (_attacker != null) Clear(); return; }
            // The step, the server's decision and the own choice are looked at each frame: what follows from them need not wait for the next scan.
            var step = Step;
            var moved = (step, step == 5 && (_final || ServerFight.Ended(_director)), ChoiceAdviceUi.Chosen);
            if (_moved != moved) { _moved = moved; GameUi.ScanSoon(); }
            if (_attack!.Field("showPoint")!.Get<int>("selectedIndex") != 1) _covered = true;
            if (_attacker != null) Poll(step);
        }
        catch (Exception ex) { Compatibility.Block(Feature, ex, () => Clear()); }
    }

    private static void Poll(int step)
    {
        var own = Role == 1;
        var rolling = step == 5 || step == 4 && !own;
        if (_final && rolling) return; // The outcome stays with the damage until the result step.
        if (step == 4 && rolling && (!GameUi.Visible(_attacker) || !GameUi.Visible(_defender))) return; // Not there yet.
        if (_final || !rolling || !GameUi.Visible(_attacker) || !GameUi.Visible(_defender)) { Hide(); return; }
        var evade = step == 5 && CombatAdvisor.IsDodge(_defense!.Field("changeState")!.Get<int>("selectedIndex"), _defense.Field("showResult")!.Get<int>("selectedIndex"));
        if (evade && !own) { Hide(); return; } // A condition for the defense die must not linger after somebody else's evade.
        var number = _attack!.Field("com_Point")!.Field("txt_Point")!;
        int.TryParse(number.Get("text")?.String(), out var die);
        var input = Current();
        // The game writes the thrown die as its movie starts and shows it as the movie ends. Whoever has nothing left to choose sees it at once
        // (user, 2026-12-23: as fast as the value is there), a local defender when the game shows it.
        var shown = (_covered || step == 5) && CardKoMinimum.RevealedDie(_attack.Field("showPoint")!.Get<int>("selectedIndex"), !own || GameUi.Visible(number), die, input.Modifiers.AttackDice.ZeroOnly);
        // Before the roll the condition of the card step stays; after it the same label turns to ATK + die, and the last answer stays.
        if (!shown) { if (_rolledAt < 0) Draw(input, null, false, 0, false, false, false); return; }
        // The own row follows the button pointed at, else the advised one, and after the choice the chosen one. The faces wait for it.
        Draw(input, null, false, die, true, evade || own && ChoiceAdviceUi.Evade, own && !evade && !ChoiceAdviceUi.Chosen);
    }

    private static PreRollCombat Current()
    {
        var (low, high) = PublicCombatEffects.Defense(_defender!.Field<int>("minDEF"), _defender.Field<int>("maxDEF"),
            _defender.Field("defenderData")?.Get("Property")?.Field("DEF")?.Get<int>("Value") ?? 0, _resolved.Modifiers.IgnoreDefense);
        return CardKoMinimum.WithRolled(_resolved with
            { AttackMin = _attacker!.Field<int>("minATK"), AttackMax = _attacker.Field<int>("maxATK"), DefenseMin = low, DefenseMax = high }, _cards);
    }

    // The server's decided hit: every effect counted. defenseDie: the die of the defender's choice, 0 when there is none to show.
    internal static void ShowFinal(RuntimeObject ui, int hp, int damage, int die, int defenseDie, bool evade)
    {
        DamageAt = 0;
        if (!Compatibility.Allowed(Feature) || _attacker == null || _ui?.Pointer != ui.Pointer || _view == null || die is < 0 or > 6 || die == 0 && !_resolved.Modifiers.AttackDice.ZeroOnly) return;
        if (evade && Role != 1) { Hide(); DamageAt = Time.time + .25f; return; } // Somebody else's evade: the view fades out first.
        try { Finish(Current() with { Hp = hp }, die, defenseDie, evade, damage >= hp); }
        catch (Exception ex) { Compatibility.Block(Feature, ex, () => Clear()); }
    }

    private static void Finish(PreRollCombat input, int die, int defenseDie, bool evade, bool ko)
    {
        Draw(input, null, false, die, true, evade, false);
        _final = true;
        var now = Time.time; // Game time, as the fight's own steps and die movies: a speed mod shortens both alike.
        // The faces are still out: the die rings its own, and once it is read they make room for the damage. Folded in, the word speaks alone.
        if (_close.To == 0 && (_foldAt < 0 || now < _foldAt))
        {
            var rings = defenseDie is >= 1 and <= 6 || _view!.Value.DefenseFaces == 1; // A die that only shows 0 has one face.
            if (rings) (_hit, _hitAt) = (defenseDie, now);
            _foldAt = FinalDamageUi.On ? now + (rings ? CardDiceLayout.Settled : 0) : -1;
            if (_foldAt >= 0) DamageAt = _foldAt + .3f; // The last of them is gone by then.
        }
        else DamageAt = _close.End; // On their way in, or long gone.
        var (word, tone) = CardDiceLayout.Final(ko, _survival, _next?.Word ?? _text);
        _next = (word, tone, now + CardDiceLayout.Outcome, false);
        _unknown = Array.Empty<int>(); // The server counts every effect.
        _busyUntil = now + 2;
        _hideAt = -1;
    }

    // ---- from the numbers to the view

    private static KoView Read(PreRollCombat input, CardBonus? card, bool known, int die, bool survival)
    {
        // Guaranteed thresholds (user-decided 2026-10-25): a met condition decides the outcome even at the worst public card roll. Best-case
        // thresholds assume the top of random card bonuses (+1~N) and can miss. A defender whose HP is locked (LockHP, its plate's 不受伤害)
        // gets no guaranteed KO until the server decides the hit (user-decided 2026-12-08): the best-case pair, and no "확정 KO".
        var locked = !survival && input.Modifiers.HpLocked;
        var (pair, best) = known ? CardKoMinimum.Shown(input, card, die, survival, Plugin.KoBestCase.Value || locked) : default;
        var status = CardDiceLayout.Status(pair, pair == null ? null : CardKoMinimum.OutcomeRange(input, card, die), input.Hp, survival, input.Modifiers.Airbag);
        return CardDiceLayout.View(pair, locked && status == "확정 KO" ? "" : status, best || locked, survival, input.Modifiers, die);
    }

    private static void Draw(PreRollCombat input, CardBonus? card, bool hover, int die, bool rolled, bool evade, bool choosing)
    {
        var role = Role;
        if (_language != ModText.Revision || _root == null || _root.Get<bool>("isDisposed") || _root.Get("parent")?.Pointer != _ui!.Pointer) Build();
        var key = (input, card, hover, die, rolled, evade, choosing, Plugin.KoBestCase.Value, role);
        _hideAt = -1;
        if (_key == key && _view != null) return;
        _key = key;
        // Local defenders and spectators of a defending player see survival; others see the KO view.
        _survival = role == 1 || role == 2 && input.DefenderPlayer;
        var view = evade ? CardDiceLayout.Evade(input, die) : Read(input, card, !hover || card != null, die, _survival);
        Apply(view, hover ? Read(input, null, true, die, _survival) : view, rolled, die, choosing);
        _unknown = input.Modifiers.Unknown.Shown;
        if (Plugin.Diagnostics.IsRecording)
            Plugin.Diagnostics.State("koMinimum.content", $"role={role}; revealed={die}; evade={evade}; choosing={choosing}; preview={hover}; word={view.Word}; attack={view.AttackLit:X2}; defense={view.DefenseLit:X2}; metadataOnly=True");
    }

    // bare: the view without the card pointed at, whose further faces are marked.
    private static void Apply(KoView view, KoView bare, bool rolled, int die, bool choosing)
    {
        var now = Time.time;
        var before = _view;
        var landed = rolled && _rolledAt < 0;
        if (before == null)
        {
            _shownAt = now; _openAt = now;
            _close.Set(view.Alone ? 1 : 0); _band.Set(0); _band.Go(1, now, .35f, .55f);
        }
        if (landed) (_rolled, _rolledAt, _early) = (die, now, _close.To == 1 || _foldAt >= 0);
        for (var side = 0; side < 2; side++)
        for (var face = 0; face <= 6; face++)
        {
            var dice = Dice[side, face];
            int lit = side == 0 ? view.AttackLit : view.DefenseLit, was = side == 0 ? before?.AttackLit ?? 0 : before?.DefenseLit ?? 0, plain = side == 0 ? bare.AttackLit : bare.DefenseLit;
            var on = (lit >> face & 1) != 0;
            if (before == null) dice.Lit.Set(on ? 1 : 0);
            else if (landed && side == 1) dice.Lit.Go(on ? 1 : 0, now, .12f, CardDiceLayout.AnswerDelay(face, was, lit, _survival));
            else if (!(landed && side == 0 && face != die)) dice.Lit.Go(on ? 1 : 0, now, .2f);
            dice.Hot.Go(on && (plain >> face & 1) == 0 ? 1 : 0, now, .25f);
        }
        var said = _next?.Word ?? _text;
        if (before == null) { _next = null; Say(view.Word, view.Tone, now, first: true); }
        else if (said != view.Word || (_next?.Tone ?? _tone) != view.Tone)
        {
            var at = landed || rolled && now < _rolledAt + CardDiceLayout.Answer + CardDiceLayout.Turn ? _rolledAt + CardDiceLayout.Answer + CardDiceLayout.Turn : now;
            _next = (view.Word, view.Tone, at, rolled && !choosing);
        }
        // Nothing left to roll for: the faces fold into the word, after a roll once it is read. Out for a button of the own choice, they
        // stay until it is made, so that pointing from one to the other moves nothing.
        _held = choosing && (_held || !view.Alone);
        if (view.Alone && !_held) { if (_close.To == 0 && _foldAt < 0) _foldAt = landed ? now + CardDiceLayout.Kept : rolled ? (_next?.At ?? now) + CardDiceLayout.Read : now; }
        else
        {
            _foldAt = -1;
            if (_close.To != 0) { if (rolled) _close.Go(0, now, .15f); else _close.Set(0); _openAt = rolled ? now - .25f : now; // After a roll nearly all at once.
                _band.Set(0); _band.Go(1, now, .3f, .3f); }
        }
        _view = view;
        _busyUntil = now + 4;
        _placed = null;
    }

    // ---- drawing

    private static void Bind(RuntimeObject ui, RuntimeObject attack, RuntimeObject defense)
    {
        (_ui, _attack, _defense) = (ui, attack, defense);
        _director = RuntimeObject.StaticField(RuntimeObject.FindClass("Core.Scene", "BattleSceneController"), "inst")?.Field("directorManager");
        var camera = _director?.Field("PKCamera")?.Field("PKMainCamera");
        if (camera == null) _camera = null;
        else if (_camera == null || _camera.Pointer != camera.Pointer) _camera = new Camera(camera.Pointer);
    }

    private static void Build()
    {
        Dispose();
        _language = ModText.Revision;
        _root = NativeUi.Component(_ui!, 0, 0); _root.Set("touchable", false);
        _bands = NativeUi.Component(_root, 0, 0);
        for (var side = 0; side < 2; side++)
        {
            Thin[side] = SmoothShape.Create(_bands, 0, -5.5f, 40, 11, Red, 5.5f, 5.5f, 5.5f, 5.5f, 3f, Ink);
            Thick[side] = SmoothShape.Create(_bands, 0, -13, 40, 26, Red, 13, 13, 13, 13, 3f, Ink);
        }
        for (var side = 0; side < 2; side++)
        {
            var row = Rows[side] = NativeUi.Component(_root, 0, 0);
            // The discs first and the figures over them, so that each layer draws in one go.
            for (var face = 0; face <= 6; face++)
                Dice[side, face] = new() { Ring = Disc(row, "ring", Yellow), Off = Disc(row, "off", new(78 / 255f, 78 / 255f, 78 / 255f, 1f)), On = side == 0 ? Disc(row, "red", new(1f, 70 / 255f, 70 / 255f, 1f)) : Disc(row, "cyan", new(0f, 222 / 255f, 232 / 255f, 1f)) };
            for (var face = 0; face <= 6; face++)
            {
                var digit = Dice[side, face].Digit = NativeUi.Label(row, face.ToString(), 0, 0, 60, 60, DigitSize, dark: true);
                digit.Set("singleLine", true); digit.Set("verticalAlign", 1);
                var format = digit.Get("textFormat")!;
                format.SetField("color", White); format.SetField("outlineColor", Ink); format.SetField("letterSpacing", 0);
                digit.Set("textFormat", format);
                digit.Call("SetPivot", .5f, .5f, true); // Until the font has drawn it (CentreDigits).
                digit.Set("visible", false);
            }
        }
        _tag = NativeUi.Component(_root, 0, 0);
        _glow = SmoothShape.StretchImage("koFaces.glow", 200, () => ShapeRaster.Contour(200, 50, 46, distance => MathF.Pow(.9f * MathF.Pow(ShapeRaster.Soft(distance - 20, 30), 2), 1.9f))); // The draft's, as it looks in linear light.
        if (_glow != null) { _tag.Call("AddChild", _glow); _glow.Set("alpha", 0f); }
        _shadow = SmoothShape.CapsuleShadow(_tag);
        _body = SmoothShape.Create(_tag, -50, -CardDiceLayout.TagHeight / 2, 100, CardDiceLayout.TagHeight, Red, 23, 23, 23, 23, 3f, Ink);
        _word = NativeUi.Label(_tag, "", 0, 0, 400, 80, CardDiceLayout.WordSize, dark: true);
        _word.Set("singleLine", true); _word.Set("verticalAlign", 1);
        var bold = _word.Get("textFormat")!;
        bold.SetField("color", White); bold.SetField("outlineColor", Ink);
        _word.Set("textFormat", bold);
        _plainWord = NoteUi.Text(_tag, "", 0, 0, 400, 80, CardDiceLayout.WordSize, Red, 1);
        _plainWord.Set("singleLine", true);
        _badge = NoteUi.Badge(_tag, 0, 0, 12);
        // The fight window sorts what it holds by material and keeps that order when a part moves or grows (FairyGUI.Container.DoFairyBatching):
        // faces sorted while the band was short lay under it once it had grown (user, 2026-12-23). As a batch of its own each layer stays whole.
        foreach (var layer in new[] { _root, _bands, Rows[0], Rows[1], _tag }) layer.Set("fairyBatching", true);
        _help = new UnknownEffectsHelp(_root);
        Reset();
    }

    private static RuntimeObject? Disc(RuntimeObject row, string name, Color fill)
    {
        const int size = (int)Box * ShapeRaster.Density;
        // The game's own disc (Fight/骰子底P1) at 42 of its 118 pixels.
        const float unit = CardDiceLayout.Face / 118f * ShapeRaster.Density;
        var image = SmoothShape.MaskImage("koFaces." + name, size, () => name == "ring" ? ShapeRaster.Contour(size, size / 2f - 26.5f * ShapeRaster.Density, 26.5f * ShapeRaster.Density, distance => Math.Clamp(.5f - distance, 0f, 1f))
            : ShapeRaster.Die(size, unit, (fill.r, fill.g, fill.b), name == "off" ? 0 : .16f));
        if (image == null) return null;
        row.Call("AddChild", image);
        image.Call("SetSize", Box, Box);
        image.Call("SetPivot", .5f, .5f, true);
        if (name == "ring") image.Set("color", fill);
        image.Set("visible", false);
        return image;
    }

    // Stands a label's own drawn shape on the point it is set to: the middle of its glyphs (their quads have the same margin all round), not
    // of the text box, which the face fills unevenly (user, 2026-12-23: the figures were off the middle of their discs). False while the
    // font has drawn nothing yet.
    private static bool Centre(RuntimeObject label)
    {
        var text = label.Get("displayObject")!;
        text.Call("Redraw");
        var mesh = new Mesh(text.Get("graphics")!.Get("mesh")!.Pointer);
        if (mesh.vertexCount == 0) return false;
        mesh.RecalculateBounds();
        var middle = mesh.bounds.center;
        float width = label.Get<float>("width"), height = label.Get<float>("height"), x = middle.x / width, y = -middle.y / height; // The mesh counts up, the panel down.
        if (x is not (> 0 and < 1) || y is not (> 0 and < 1)) return false;
        label.Call("SetPivot", x, y, true);
        return true;
    }

    private static readonly float[] Middles = new float[7];
    private static bool _centred;
    private static int _tries;
    private static void CentreDigits()
    {
        _centred = true;
        for (var side = 0; side < 2; side++)
        for (var face = 0; face <= 6; face++)
        {
            var digit = Dice[side, face].Digit;
            _centred &= Centre(digit);
            Middles[face] = (digit.Get<float>("pivotY") - .5f) * 60;
        }
        if (!_centred && ++_tries >= 60) _centred = true; // A font that never draws: the boxes' middles have to do.
        if (Plugin.Diagnostics.IsRecording) Plugin.Diagnostics.State("koMinimum.digits", "centred=" + _centred + "; tries=" + _tries + "; low=" + string.Join(",", Middles.Select(value => value.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture))));
    }

    private static void Say(string word, KoTone tone, float now, bool first = false, bool turn = false)
    {
        var final = word.EndsWith('!') || word == "KO 실패";
        _text = word; _tone = tone;
        var plain = tone is KoTone.MaybeKo or KoTone.MaybeLive;
        var (label, other) = plain ? (_plainWord!, _word!) : (_word!, _plainWord!);
        if (plain)
        {
            var format = label.Get("textFormat")!;
            format.SetField("color", tone == KoTone.MaybeKo ? Red : Green);
            label.Set("textFormat", format);
        }
        label.Set("text", ModText.Text(word));
        label.Set("visible", true); other.Set("visible", false);
        var width = label.Get<float>("textWidth") - 4 + CardDiceLayout.TagPadding; // Without the field's gutter of 2 on each side.
        if (!Centre(label)) label.Call("SetPivot", .5f, .5f + NoteUi.CentreLift * CardDiceLayout.WordSize / 80, true);
        label.Call("SetXY", 0f, 0f);
        var colour = tone is KoTone.Ko or KoTone.MaybeKo ? Red : tone is KoTone.Live or KoTone.MaybeLive ? Green : Grey;
        SmoothShape.Fill(_body!, plain ? Cream : colour);
        for (var side = 0; side < 2; side++) { SmoothShape.Fill(Thick[side], colour); SmoothShape.Fill(Thin[side], colour); }
        _glow?.Set("color", colour);
        _busyUntil = Math.Max(_busyUntil, now + 2);
        if (first) { _width.Set(width); _pop = (-9, 0, 1, 1); return; }
        _width.Go(width, now, .2f);
        var good = word.EndsWith('!') || turn && tone == (_survival ? KoTone.Live : KoTone.Ko);
        _pop = final && good ? (now, .4f, .22f, 1.12f) : final ? (now, .2f, .3f, 1) : turn ? (now, good ? .4f : .12f, good ? .22f : .2f, 1) : (now, .25f, .3f, 1);
        if (good) _glowAt = now;
        else if (turn) _shakeAt = now; // Once, then still (user, 2026-12-23).
        if (final && !good || turn && !good) _band.Go(0, now, .2f);
    }

    internal static void Animate()
    {
        if (_view == null || _root == null || !Compatibility.Allowed(Feature)) return;
        try { Frame(); }
        catch (Exception ex) { Compatibility.Block(Feature, ex, () => Clear()); }
    }

    private static void Frame()
    {
        if (_root!.Get<bool>("isDisposed")) { Clear(); return; }
        if (!Plugin.KoDiceTarget.Value) { Clear(); return; }
        var now = Time.time;
        var alpha = _hideAt < 0 || now < _hideAt ? 1 : 1 - CardDiceLayout.Smooth((now - _hideAt) / .25f);
        if (alpha <= 0) { _root.Set("visible", false); Reset(); return; }
        if (!GameUi.Visible(_ui) || !Follow(now)) { _root.Set("visible", false); _help!.Hide(); return; }
        _root.Set("visible", true);
        if (!_centred) CentreDigits();
        if (_next is { } next && now >= next.At) { _next = null; if (next.Word != _text || next.Tone != _tone) Say(next.Word, next.Tone, now, turn: next.Turn); }
        if (_foldAt >= 0 && now >= _foldAt) { _foldAt = -1; _close.Go(1, now, _rolledAt >= 0 ? CardDiceLayout.Fold : .25f); _busyUntil = Math.Max(_busyUntil, now + 1); }

        float scale = _ui!.Get<float>("height") / 1080f, k = Math.Min(Plugin.UiScale.Value, 1f) * scale, close = _close.Value(now), width = _width.Value(now);
        var (x, y) = CardDiceLayout.Word(_ui.Get<float>("width"), _headers * scale, scale);
        var pulse = false;
        foreach (var dice in Dice) pulse |= dice.Hot.To > 0;
        var placed = (x, y, k, alpha);
        if (now > _busyUntil && !pulse && _placed == placed) { Help(x, y, k, alpha); return; }
        _placed = placed;
        _root.Set("alpha", alpha);

        var shown = now - _shownAt;
        var pop = CardDiceLayout.Pop((shown - .3f) / .3f) * (_pop.Stay + _pop.Size * CardDiceLayout.Bump(now - _pop.At, _pop.Time));
        _tag!.Call("SetXY", x + CardDiceLayout.Shake(now - _shakeAt) * k, y);
        _tag.Call("SetScale", k * pop, k * pop);
        _tag.Set("visible", pop > 0);
        _body!.Call("SetSize", width, CardDiceLayout.TagHeight);
        _body.Call("SetXY", -width / 2, -CardDiceLayout.TagHeight / 2);
        SmoothShape.Lay(_shadow, width, CardDiceLayout.TagHeight);
        if (_glow != null)
        {
            var glow = now < _glowAt ? 0 : MathF.Exp(-4.9f * (now - _glowAt));
            _glow.Set("alpha", glow < .01f ? 0 : glow);
            _glow.Call("SetSize", width + 50, 100f);
            _glow.Call("SetXY", -width / 2 - 25, -50f);
        }
        _badge!.Set("visible", _unknown.Length > 0);
        _badge.Call("SetXY", width / 2 - 16, -CardDiceLayout.TagHeight / 2 - 10);

        _bands!.Call("SetXY", x, y);
        _bands.Call("SetScale", k, k);
        for (var side = 0; side < 2; side++)
        {
            Rows[side].Call("SetXY", x, y);
            Rows[side].Call("SetScale", k, k);
            var over = side == 0 ? _rolledAt : _partedAt; // The attack roll ends one band, the parting the other.
            Tie(side, CardDiceLayout.Reach(side, width), _band.Value(now) * (1 - close) * (over < 0 ? 1 : 1 - CardDiceLayout.Smooth((now - over) / CardDiceLayout.Away)), now);
            DrawRow(side, width, side == 0 && _rolledAt >= 0 ? _early ? 1 : 0 : close, now);
        }
        Help(x, y, k, alpha);
    }

    // Follows the two headers until the fighters part, by their plates' middles in the two panels (450 x 600 and 480 x 600): fixed points of
    // them, as the dice step hides the plates. The word keeps the height they have in the card step, since the camera moves for the show of the
    // dice. False while the headers cannot be seen.
    private static bool Follow(float now)
    {
        if (_partedAt >= 0 && _hideAt < 0 && _moved.Step is 2 or 3)
        {
            // Card selection resumed without a new window. Redraw even if the word hasn't moved.
            _partedAt = -1;
            _placed = null;
        }
        if (_partedAt >= 0) return true;
        if (Plate(_attack!) is not { } a || Plate(_defense!) is not { } d) return false;
        var scale = _ui!.Get<float>("height") / 1080f;
        var apart = CardDiceLayout.Apart(a.X, d.X, scale);
        if (_attacker == null && apart < .05f) _headers = Math.Min(a.Y, d.Y) / scale;
        // A wide projection while cards are still being chosen must not latch the grid over the headers.
        if (_moved.Step is 4 or 5 && apart > .3f)
        {
            _partedAt = _fresh ? now - 1 : now;
            _busyUntil = Math.Max(_busyUntil, now + 1);
        }
        _fresh = false;
        return true;
    }

    private static (float X, float Y)? Plate(RuntimeObject panel) =>
        _camera != null && !panel.Get<bool>("isDisposed") && NativeUi.ProjectBattlePoint(_ui!, panel.Get("displayObject")!, UnityMath.V3(227, 64, 0), _camera) is { } point ? (point.x, point.y) : null;

    // The band from the word to the lit faces: in one piece when they begin beside it, else a thin line up to the first of them.
    private static void Tie(int side, float reach, float grown, float now)
    {
        float near = float.NaN, far = 0, nearest = side == 0 ? 6 : 1;
        for (var step = 0; step <= 6; step++)
        {
            var face = step == 6 ? 0 : side == 0 ? 6 - step : 1 + step;
            var on = Dice[side, face].Lit.Value(now);
            if (on <= .02f) continue;
            var x = Math.Abs(reach + CardDiceLayout.At(face));
            if (float.IsNaN(near)) { near = x; if (face == 0) nearest = 0; if (face != nearest) nearest = -1; }
            far = Math.Max(far, x - CardDiceLayout.Step * (1 - on));
        }
        var there = grown > .01f && !float.IsNaN(near);
        Thick[side].Set("visible", there); Thin[side].Set("visible", there && nearest < 0);
        if (!there) return;
        var whole = nearest >= 0;
        float from = whole ? 0 : near - 13, to = whole ? Math.Max(26, far * grown) : far + 13;
        void Lay(RuntimeObject shape, float start, float end, float height) { shape.Call("SetSize", end - start, height); shape.Call("SetXY", side == 0 ? -end : start, -height / 2); }
        Lay(Thick[side], from, to, CardDiceLayout.Band + 6);
        if (!whole) Lay(Thin[side], 0, near, CardDiceLayout.ThinBand + 6);
        Thick[side].Set("alpha", whole ? 1f : grown); Thin[side].Set("alpha", grown);
    }

    private static void DrawRow(int side, float width, float close, float now)
    {
        var shown = side == 0 ? _view!.Value.AttackFaces : _view!.Value.DefenseFaces;
        var (rolled, since) = side == 0 ? (_rolled, _rolledAt < 0 ? -1 : now - _rolledAt) : (_hit, _hitAt < 0 ? -1 : now - _hitAt);
        var row = side == 0 && since >= 0 ? 1 - CardDiceLayout.Smooth((since - CardDiceLayout.Said) / CardDiceLayout.SaidTime) : 1;
        for (var face = 0; face <= 6; face++)
        {
            var dice = Dice[side, face];
            var (x, y, scale) = CardDiceLayout.Place(side, face, width, now - (side == 0 && _rolledAt >= 0 ? _shownAt : _openAt), _partedAt < 0 ? -1 : now - _partedAt, close);
            if ((shown >> face & 1) == 0) scale = 0;
            float on = dice.Lit.Value(now), alpha = row;
            float ring = dice.Hot.Value(now); if (ring > 0) ring *= .65f + .35f * MathF.Cos(Time.unscaledTime * 7); // The one real-time part: no flicker at five times the speed.
            if (since >= 0)
            {
                if (face == rolled) { ring = 1; scale *= 1 + .5f * CardDiceLayout.Bump(since, .4f) + .14f * CardDiceLayout.Clamp(since / .4f); }
                else { var gone = CardDiceLayout.Smooth(since / .28f); on *= 1 - .75f * gone; alpha *= 1 - .35f * gone; }
            }
            if (scale <= .02f || alpha <= .01f) scale = 0;
            var drawn = (x, y, scale, on, ring, alpha);
            if (dice.Drawn == drawn) continue;
            dice.Drawn = drawn;
            Put(dice.Ring, ring * alpha); Put(dice.Off, on >= .99f ? 0 : .95f * alpha); Put(dice.On, on * alpha); Put(dice.Digit, alpha);
            var tone = MathF.Round(on * 8) / 8; // A new colour draws the figure anew: in few steps.
            if (scale > 0 && dice.Tone != tone) { dice.Tone = tone; var grey = (125 + 130 * tone) / 255; dice.Digit.Set("color", new Color(grey, grey, grey, 1f)); }
            void Put(RuntimeObject? part, float strength)
            {
                if (part == null) return;
                part.Set("visible", scale > 0 && strength > .01f);
                if (scale <= 0 || strength <= .01f) return;
                part.Set("alpha", strength); part.Call("SetScale", scale, scale); part.Call("SetXY", x, y);
            }
        }
    }

    private static void Help(float x, float y, float k, float alpha)
    {
        // It follows the pointer only while the view stands; fading out closes it.
        if (alpha >= 1) _help!.Tick(_unknown, _badge!, x, y + (CardDiceLayout.TagHeight / 2 + 14) * k, k);
        else _help!.Hide();
    }

    // ---- away

    internal static void Hide()
    {
        if (_view == null || _hideAt >= 0) return;
        _hideAt = Time.time;
    }

    // The next view starts from nothing.
    private static void Reset()
    {
        _key = null; _view = null; _next = null; _text = ""; _placed = null; _close.Set(0); _unknown = Array.Empty<int>();
        _partedAt = _rolledAt = _hitAt = _foldAt = _hideAt = -1; _rolled = _hit = 0; _shakeAt = -9; _glowAt = float.MaxValue; _pop = (-9, 0, 1, 1);
        _centred = false; _tries = 0; _early = _held = _covered = _final = false; _fresh = true; // The font may have come since.
        if (_root == null || _root.Get<bool>("isDisposed")) return;
        _root.Set("visible", false); _help?.Hide(); // Until the next view: nothing else hides it without one.
        foreach (var dice in Dice) { dice.Lit.Set(0); dice.Hot.Set(0); dice.Drawn = (0, 0, -1, 0, 0, 0); }
    }

    private static void Dispose()
    {
        GameUi.Dispose(_root);
        _root = _bands = _tag = _word = _plainWord = _glow = _shadow = _body = _badge = null; _help = null;
    }

    internal static void Clear()
    {
        _ui = _attack = _defense = _attacker = _defender = _director = null; _camera = null; _final = false; _cards = null;
        if (_root == null && _view == null) return;
        Dispose(); Reset();
    }
}
