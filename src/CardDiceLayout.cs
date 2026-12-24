namespace BetterAstralParty;

// How the outcome of the KO view is drawn: KO red, a KO that also needs luck cream, a survival green, nothing to win grey.
internal enum KoTone { Ko, MaybeKo, Live, MaybeLive, Plain }

// What the KO view says: the outcome's word and, for each side, a bit for every die face it has and for every lit one (bit n = face
// n). Alone: no roll changes the outcome or it is unknown, so the word needs no faces.
internal readonly record struct KoView(string Word, KoTone Tone, int AttackFaces, int AttackLit, int DefenseFaces, int DefenseLit, bool Alone = false);

// The KO view's rules, places and motion (user-settled 2026-12-23: drafts 가, story.py, and 나, center.py, of artifacts/cc/ko-rework-drafts). Units of the
// 1920 x 1080 fight panel; no Unity types, so the self-test checks it.
internal static class CardDiceLayout
{
    internal const float Face = 42, Step = 44, TagHeight = 46, TagPadding = 30, Gap = 12, Band = 20, ThinBand = 5;
    internal const int WordSize = 26, AllFaces = 0b1111110;
    // After the attack roll: when the faces answer, one by one; when the word turns. The answer has to stand early (user, 2026-12-23: too
    // short to read when it took .83): the server decides the hit two seconds after the attack die is thrown, one of them in the dice step.
    internal const float Answer = .1f, Out = .06f, In = .05f, Turn = .15f;
    // How long faces with nothing left to roll for stay: after the attack roll until past the defense die, else until the word is read.
    internal const float Kept = 2.45f, Read = .62f, Fold = .45f;
    // How long a rolled attack row stays; after the defense roll, when the word turns and how long the faces stay before the damage takes their place.
    internal const float Said = 2.3f, SaidTime = .35f, Outcome = .1f, Settled = .7f;

    // airbag: the defender's Airbag chip takes every hit for more than its HP, so only one for exactly its HP knocks out. A KO view
    // then has no condition to show, as no two dice limits describe that hit; damage below the HP survives as ever.
    internal static string Status(KoPair? pair, (long Min, long Max)? damage, int hp, bool survival = false, bool airbag = false)
    {
        if (damage is { } bounds)
        {
            if (bounds.Max < hp || airbag && bounds.Min > hp) return "KO 불가";
            if (bounds.Min >= hp && (!airbag || bounds.Max == hp)) return "확정 KO";
            if (airbag && !survival) return "보장 조건 없음";
        }
        if (pair == null) return "계산 정보 부족";
        if (pair.Value.DefenseDie != 0) return "";
        if (damage == null) return "계산 정보 부족";
        // Possible but no roll guarantees it (only a lucky card roll reaches it): not impossible, not a threshold.
        return "보장 조건 없음";
    }

    // The faces one side can show. Moses's 약점 makes that side's dice 0 in this fight: one face, 0.
    internal static int Faces(DiceFaces dice) => dice.ZeroOnly ? 1 : AllFaces;

    // The faces that meet the pair's limit on one side (row 0 the attacker's); faces the dice cannot show stay unlit. A rolled
    // attack die is the one lit face.
    internal static int Lit(KoPair? pair, int row, bool survival, DiceFaces dice, int fixedDie = 0)
    {
        if (dice.ZeroOnly) return pair is { DefenseDie: not 0 } ? 1 : 0;
        if (row == 0 && fixedDie is >= 1 and <= 6) return 1 << fixedDie;
        if (pair is not { DefenseDie: not 0 } p) return 0;
        var lit = 0;
        for (var face = 1; face <= 6; face++)
            if (dice.Contains(face) && ((row == 0) != survival ? face >= Limit(p, row) : face <= Limit(p, row))) lit |= 1 << face;
        return lit;
    }
    private static int Limit(KoPair pair, int row) => row == 0 ? pair.AttackDie : pair.DefenseDie;

    // status: Status's answer; bestCase: the pair needs good card bonuses too (CardKoMinimum.Shown).
    internal static KoView View(KoPair? pair, string status, bool bestCase, bool survival, HitModifiers modifiers, int fixedDie = 0)
    {
        int attack = Faces(modifiers.AttackDice), defense = Faces(modifiers.DefenseDice), rolled = fixedDie is >= 1 and <= 6 ? 1 << fixedDie : 0;
        if (status == "계산 정보 부족") return new("계산 불가", KoTone.Plain, attack, rolled, defense, 0, true);
        // Every defense face does, or none: what the faces show on their way into the word.
        if (status == "KO 불가") return new(status, survival ? KoTone.Live : KoTone.Plain, attack, rolled, defense, survival ? Able(modifiers.DefenseDice) : 0, true);
        if (status == "확정 KO") return new(status, KoTone.Ko, attack, rolled, defense, survival ? 0 : Able(modifiers.DefenseDice), true);
        var word = survival ? "생존 가능" : "KO 가능";
        if (status == "보장 조건 없음") return new(word + "?", survival ? KoTone.MaybeLive : KoTone.MaybeKo, attack, rolled, defense, 0, true);
        return new(bestCase ? word + "?" : word, survival ? bestCase ? KoTone.MaybeLive : KoTone.Live : bestCase ? KoTone.MaybeKo : KoTone.Ko,
            attack, Lit(pair, 0, survival, modifiers.AttackDice, fixedDie), defense, Lit(pair, 1, survival, modifiers.DefenseDice));
    }
    private static int Able(DiceFaces dice) { var able = 0; for (var face = 0; face <= 6; face++) if (dice.Contains(face)) able |= 1 << face; return able; }

    // The local defender's evade against a rolled attack die: the evade faces that end with the defender standing, whatever the public
    // card bonus is. The faces are the die's own; an evade card's bonus is counted in.
    internal static KoView Evade(PreRollCombat input, int attackDie)
    {
        var modifiers = input.Modifiers;
        if (!CardAdvisor.Valid(input) || !modifiers.DiceValid) return new("계산 불가", KoTone.Plain, Faces(modifiers.AttackDice), 1 << attackDie, Faces(modifiers.DodgeDice), 0, true);
        bool stands = true, chance = false; // Whether every hit, or any, leaves the defender standing.
        for (var attack = input.AttackMin; attack <= input.AttackMax; attack++)
            foreach (var total in new[] { input.Boost.Apply(attack + attackDie).Low, input.Boost.Apply(attack + attackDie).High })
            {
                var damage = CombatAdvisor.HitDamage(total, modifiers, input.Hp);
                var survived = damage < input.Hp || modifiers.Airbag && damage > input.Hp;
                stands &= survived; chance |= survived;
            }
        int able = Able(modifiers.DodgeDice), lit = 0;
        for (var face = 0; face <= 6; face++)
            if ((able >> face & 1) != 0 && (stands || CombatAdvisor.Evades(face, modifiers.DodgeBonus, attackDie))) lit |= 1 << face;
        var (word, tone) = lit == able ? ("KO 불가", KoTone.Live) : lit == 0 ? chance ? ("생존 가능?", KoTone.MaybeLive) : ("확정 KO", KoTone.Ko) : ("생존 가능", KoTone.Live);
        return new(word, tone, Faces(modifiers.AttackDice), 1 << attackDie, Faces(modifiers.DodgeDice), lit, lit == able || lit == 0);
    }

    // The word once the server has decided the hit. A KO that was out of reach stays so.
    internal static (string Word, KoTone Tone) Final(bool ko, bool survival, string shown) =>
        ko ? ("KO!", KoTone.Ko) : survival ? ("생존!", KoTone.Live) : shown == "KO 불가" ? (shown, KoTone.Plain) : ("KO 실패", KoTone.Plain);

    // ---- places. The word stands in the middle of the panel, over the two headers, in every step (user-decided 2026-12-23, after it had gone
    // along with DEFENSE); so it takes nothing from the headers but their height. scale: of the panel.
    internal static (float X, float Y) Word(float width, float headersY, float scale) => (width / 2, headersY - 81 * scale);

    // How far the fighters have parted, by the middles of their header plates: 487 apart while cards are played, 1027 in the dice step.
    internal static float Apart(float a, float d, float scale) => Clamp(((d - a) / scale - 487) / 540);

    // From the word's middle to the middle of the row beside it.
    internal static float Reach(int side, float tagWidth) => (side == 0 ? -1 : 1) * (tagWidth / 2 + Gap + 3 * Step);

    // A face's place from the word's middle, and its size. A row stands on either side of the word; once the fighters part, the defense
    // faces leave theirs and come again under the word, between the game's two dice, larger and in two rows of three. shown: seconds since the
    // faces came; parted: since the fighters part, below 0 before; close: how far the faces are folded into the word.
    internal static (float X, float Y, float Scale) Place(int side, int face, float tagWidth, float shown, float parted, float close)
    {
        float x = Reach(side, tagWidth) + At(face), y = 0, scale;
        if (side == 0 || parted < Away) scale = Grow(side, face, shown, close) * (side == 0 ? 1 : 1 - Smooth(parted / Away));
        else
        {
            var n = Math.Max(face - 1, 0);
            (x, y) = (face == 0 ? 0 : (n % 3 - 1) * 62, 63 + n / 3 * 60);
            scale = Large * Grow(side, face, Math.Min(shown, parted - Away), close);
        }
        var stay = 1 - Smooth(close);
        return (x * stay, y * stay, scale);
    }
    internal const float Away = .2f, Large = 54 / Face;

    // A face's place from the middle of its row; a single face (0) stands in the middle.
    internal static float At(int face) => face == 0 ? 0 : (face - 3.5f) * Step;

    // ---- motion, all in seconds since the event.
    internal static float Clamp(float t) => Math.Clamp(t, 0f, 1f);
    internal static float Smooth(float t) { t = Clamp(t); return t * t * (3 - 2 * t); }
    internal static float Ease(float t) { t = 1 - Clamp(t); return 1 - t * t * t; }
    // In past its size by a little, then back.
    internal static float Pop(float t) { t = Clamp(t); return t <= 0 ? 0 : 1 + 2.7f * MathF.Pow(t - 1, 3) + 1.7f * MathF.Pow(t - 1, 2); }
    internal static float Bump(float t, float time) => t <= 0 || t >= time ? 0 : MathF.Sin(MathF.PI * t / time);

    // The faces come one after the other from the outcome outwards, and fold back into it.
    internal static float Grow(int side, int face, float shown, float close)
    {
        var near = face == 0 ? 0 : side == 0 ? 6 - face : face - 1;
        return Pop((shown - near * .05f) / .3f) * (close > 0 ? 1 - Ease(close * 1.4f - near * .07f) : 1);
    }

    // When a face starts to change after the attack roll, `from` and `to` the lit defense faces before and after: what goes out goes from
    // the band's end inwards, what lights up from it outwards.
    internal static float AnswerDelay(int face, int from, int to, bool survival)
    {
        int gone = from & ~to, come = to & ~from, set = (gone >> face & 1) != 0 ? gone : come;
        // The band's end is at the high faces of a KO condition and at the low ones of a survival.
        var outwards = (come >> face & 1) != 0;
        var order = 0;
        for (var other = 0; other <= 6; other++)
            if ((set >> other & 1) != 0 && (survival != outwards ? other < face : other > face)) order++;
        return Answer + order * (outwards ? In : Out);
    }

    // The outcome's push to the sides once nothing is left: one swing, then still (user, 2026-12-23).
    internal static float Shake(float t) => t is <= 0 or >= .16f ? 0 : 9 * MathF.Sin(2 * MathF.PI * t / .16f) * (1 - t / .16f);
}

// A value on its way: from where it was to where it goes, starting at a moment and taking a time.
internal struct Fade
{
    private float _from, _to, _at, _time;
    internal readonly float To => _to;
    internal readonly float End => _at + _time;
    internal readonly float Value(float now) => _time <= 0 || now >= _at + _time ? _to : now <= _at ? _from : _from + (_to - _from) * CardDiceLayout.Smooth((now - _at) / _time);
    internal void Set(float value) { _from = _to = value; _time = 0; }
    internal void Go(float to, float now, float time, float delay = 0)
    {
        if (to == _to) return;
        _from = Value(now); _to = to; _at = now + delay; _time = time;
    }
}
