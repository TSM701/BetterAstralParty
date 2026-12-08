using UnityEngine;

namespace BetterAstralParty;

internal static class CardDiceUi
{
    private static RuntimeObject? _panel, _title, _state, _status;
    // Effects the calculation does not count: native icons, a short label and the "?" hover help.
    private static UnknownEffectsRow? _unknownRow;
    private static UnknownEffectsHelp? _help;
    private static readonly List<(RuntimeObject Disc, RuntimeObject Number, RuntimeObject Comparison, RuntimeObject Empty)> Rows = new();
    private static (PreRollCombat Input, CardBonus? Card, bool Hover, bool Unsupported, int FixedDie, int Language, int Role, int? FinalDamage, bool Revealed)? _key;
    private static float _shownAt, _hideAt = -1, _holdUntil;
    private static float _x, _y, _scale = 1;
    private static RuntimeObject? _resolvedUi, _attacker, _defender;
    private static PreRollCombat _resolvedInput;
    // The rolled card values for a viewer with nothing left to choose (ServerFight.Rolled), or null.
    private static (int? Attack, int? Defense)? _rolled;
    // The server's decided hit owns the display (ShowFinal).
    private static bool _final;
    private const float Width = CardDiceLayout.Width, Height = CardDiceLayout.Height;

    internal static void Show(RuntimeObject ui, RuntimeObject attackPoint,
        PreRollCombat input, CardBonus? card, bool hover, bool unsupported, int fixedDie = 0, int? finalDamage = null, int fixedDefense = 0,
        bool revealed = false)
    {
        if (!Plugin.KoDiceTarget.Value) { Clear(); return; }
        // revealed: fixedDie is a shown roll, which is 0 for a 0-only attacker (Moses's 약점), so 0 alone cannot mean "no roll yet".
        if (!revealed) { _resolvedUi = _attacker = _defender = null; _final = false; } // New card phase/hover owns the display.
        if (_key is { } old && old.Language != ModText.Revision) Clear(keepObservation: true);
        if (_panel == null || _panel.Get<bool>("isDisposed") || _panel.Get("parent")?.Pointer != ui.Pointer
            || Rows.Any(row => row.Disc.Get("texture") == null))
        {
            Clear(keepObservation: true);
            _panel = NativeUi.Component(ui, Width, Height); _panel.Set("touchable", false);
            _panel.Set("visible", false);
            _title = NativeUi.Label(_panel, "", 8, 6, Width - 16, 28, 17, dark: true);
            _state = NativeUi.Label(_panel, "", 8, 34, Width - 16, 24, 15, dark: true);
            _status = NativeUi.Label(_panel, "", 8, 198, Width - 16, 28, 16, dark: true);
            _unknownRow = new UnknownEffectsRow(_panel, Width, CardDiceLayout.UnknownRowY, help: true);
            _help = new UnknownEffectsHelp(_panel, Width / 2, CardDiceLayout.UnknownRowY + UnknownEffectsRow.Height + 10);
            for (var row = 0; row < 2; row++)
            {
                NativeUi.Label(_panel, ModText.Text(row == 0 ? "공격자" : "방어자"),
                    row * CardDiceLayout.ColumnWidth, 166, CardDiceLayout.ColumnWidth, 28, 18, dark: true);
                // No Fight_Com_Point controllers/groups/transitions: they can hide cloned artwork.
                // Standalone native images keep the circles visible even when no KO pair exists.
                var point = NativeUi.Component(_panel, 160, 160);
                point.Set("touchable", false);
                var disc = NativeUi.Create("Fight", row == 0 ? "骰子底P1" : "骰子底P3")!;
                disc.Set("touchable", false); point.Call("AddChild", disc);
                if (row == 1) TintArtwork(disc, Color.cyan);
                // Fight_Com_Point's separate FightDiceBG image (a90c4x), without its controllers.
                var diamond = NativeUi.Create("Fight", "修改为 90-90")!;
                diamond.Set("touchable", false); point.Call("AddChild", diamond);
                diamond.Call("SetXY", 35f, 35f);
                diamond.Set("alpha", 0.25f); // Decoration only; keep the disc and glyphs fully opaque.
                point.Call("SetScale", 0.625f, 0.625f);
                NativeUi.Position(point, CardDiceLayout.Row(row), 62, 0.625f);
                var number = NativeUi.Label(point, "", 76, 30, 56, 100, 70, dark: true);
                var comparison = NativeUi.Label(point, "", 38, 30, 36, 100, 36, dark: true);
                var empty = NativeUi.Label(point, "", 20, 30, 120, 100, 60, dark: true);
                foreach (var label in new[] { number, comparison, empty })
                {
                    label.Set("verticalAlign", 1);
                    label.Set("singleLine", true);
                }
                Rows.Add((disc, number, comparison, empty));
            }
        }
        var role = ui.Field("playerState")!.Get<int>("selectedIndex");
        // Local defenders and spectators of a defending player see survival; others see the KO view.
        var survival = role == 1 || role == 2 && input.DefenderPlayer;
        var key = (input, card, hover, unsupported, fixedDie, ModText.Revision, role, finalDamage, revealed);
        if (_key != key)
        {
            if (revealed && (_key == null || !_key.Value.Revealed || _key.Value.FixedDie != fixedDie))
                _holdUntil = Time.unscaledTime + CardDiceLayout.ResolvedHold;
            if (!revealed) _holdUntil = 0;
            _key = key;
            // All roles use the publicly revealed roll. Zero means it is still unknown, or a 0-only attacker's only face.
            var thresholdDie = fixedDie;
            // Guaranteed thresholds (user-decided 2026-10-25): a met condition decides the outcome even at the worst
            // public card roll. Best-case thresholds assume the top of random card bonuses (+1~N) and can miss.
            // A defender whose HP is locked (LockHP, its plate's 不受伤害) gets no guaranteed KO until the server decides the hit
            // (user-decided 2026-12-08): the best-case pair, and no "확정 KO".
            var locked = !survival && input.Modifiers.HpLocked && finalDamage is not >= 0;
            var (pair, bestCase) = unsupported ? default : CardKoMinimum.Shown(input, card, thresholdDie, survival, Plugin.KoBestCase.Value || locked);
            var damage = pair == null ? null : CardKoMinimum.OutcomeRange(input, card, thresholdDie);
            // Supplied only by FinalDamageUi from the server's decided hit (ServerFight).
            if (finalDamage is >= 0) damage = ((long)finalDamage.Value, (long)finalDamage.Value);
            var status = CardDiceLayout.Status(pair, damage, input.Hp, survival);
            if (locked && status == "확정 KO") status = "";
            var unconditional = status is "KO 불가" or "확정 KO";
            _title!.Set("text", ModText.Text(CardDiceLayout.Title(survival)));
            _state!.Set("text", ModText.Text(revealed ? "" : hover ? "카드 사용 후" : "현재 상태"));
            _status!.Set("text", ModText.Text(status == "" && bestCase ? "최선" : status));
            // The server's decided hit counts every effect, so nothing is left uncounted once it is shown.
            _unknownRow!.Show(finalDamage is >= 0 ? default : input.Modifiers.Unknown);
            for (var index = 0; index < Rows.Count; index++)
            {
                var row = Rows[index];
                var content = CardDiceLayout.Content(pair, thresholdDie, index, survival, unconditional, input.Modifiers.DefenseDice, fixedDefense, input.Modifiers.AttackDice);
                // Number font follows the live dice; symbols use normal UI typography/fallback.
                NativeUi.CopyTextFormat(row.Number, attackPoint.Field("txt_Point")!);
                var color = index == 0 ? Color.red : Color.cyan;
                foreach (var label in new[] { row.Number, row.Comparison, row.Empty })
                {
                    var format = label.Get("textFormat")!;
                    format.SetField("color", Color.black);
                    format.SetField("outlineColor", color);
                    // Native dice use negative tracking; keep our single-glyph cells centred.
                    format.SetField("letterSpacing", 0);
                    if (label == row.Empty) format.SetField("size", 60);
                    label.Set("textFormat", format);
                }
                row.Number.Set("text", content.Die > 0 || content.Symbol == "=" ? content.Die.ToString() : "");
                row.Comparison.Set("text", content.Symbol);
                row.Empty.Set("text", content.Empty);
                // Never hide the disc or its parent on an unavailable threshold.
            }
            if (Plugin.Diagnostics.IsRecording)
                Plugin.Diagnostics.State("koMinimum.content", $"role={role}; revealed={fixedDie}; revealedDefense={fixedDefense}; preview={hover}; rows={Rows.Count}; supported={pair != null}; reason={(unsupported ? "card-effect" : pair == null ? "public-input" : "none")}; status={status}; metadataOnly=True");

        }
        var scaleUi = Math.Max(0.1f, Math.Min(Plugin.UiScale.Value, ui.Get<float>("height") / 1080f));
        var position = CardDiceLayout.Place(ui.Get<float>("width"), ui.Get<float>("height"),
            Width * scaleUi, Height * scaleUi);
        if (Plugin.Diagnostics.IsRecording)
            Plugin.Diagnostics.State("koMinimum.layout",
                $"screen={ui.Get<float>("width"):F0}x{ui.Get<float>("height"):F0}; scale={scaleUi:F2}; "
                + (position is { } p ? $"shown={p.X:F0},{p.Y:F0}" : "hidden=no-space"));
        if (position == null) { Hide(); return; }
        _scale = scaleUi; _x = position.Value.X; _y = position.Value.Y;
        if (!_panel.Get<bool>("visible")) _shownAt = Time.unscaledTime;
        _hideAt = -1;
        _panel.Set("visible", true);
        Animate();
    }

    private static void TintArtwork(RuntimeObject image, Color color)
    {
        // Native filter recolours baked pixels; vertex tint alone cannot turn cyan into red.
        // Owned images only. Keep shared textures and all native UI instances untouched.
        var filter = RuntimeObject.New(RuntimeObject.FindClass("FairyGUI", "ColorFilter"));
        filter.Call("Tint", color, 1f);
        image.Set("filter", filter);
    }

    internal static void BindResolved(RuntimeObject ui, RuntimeObject attacker, RuntimeObject defender, PreRollCombat input,
        (int? Attack, int? Defense)? rolled = null)
    {
        if (!Plugin.KoDiceTarget.Value) { Clear(); return; }
        // A counterattack swaps the director's actors: its roll starts a new exchange.
        if (_attacker?.Pointer != attacker.Pointer || _defender?.Pointer != defender.Pointer) _final = false;
        _resolvedUi = ui; _attacker = attacker; _defender = defender; _resolvedInput = input; _rolled = rolled;
    }

    internal static void ShowFinal(RuntimeObject ui, RuntimeObject point, int hp, int damage,
        HitModifiers modifiers, int die, int defenseDie = 0)
    {
        if (_resolvedUi?.Pointer != ui.Pointer || _key == null || die is < 0 or > 6 || die == 0 && !modifiers.AttackDice.ZeroOnly) return;
        _final = true;
        Show(ui, point, _resolvedInput with { Hp = hp, Modifiers = modifiers }, null, false, false, die, damage,
            defenseDie is >= 1 and <= 6 ? defenseDie : 0, revealed: true);
        _holdUntil = Time.unscaledTime + CardDiceLayout.ResolvedHold;
    }

    // The attack roll is written before its movie ends; only group_Point/number visibility reveals it publicly.
    internal static void PollResolved()
    {
        if (_resolvedUi == null) return;
        if (!Plugin.KoDiceTarget.Value || !GameUi.Visible(_resolvedUi))
        { Clear(); return; }
        if (!GameUi.Visible(_attacker) || !GameUi.Visible(_defender)
            || _resolvedUi.Field("step")!.Get<int>("selectedIndex") != 5 || _final)
        { Hide(); return; }
        var attack = _attacker!.Field("com_Attack")!;
        var defense = _defender!.Field("com_Defend")!;
        var point = attack.Field("com_Point")!;
        var number = point.Field("txt_Point")!;
        int.TryParse(number.Get("text")?.String(), out var die);
        if (CombatAdvisor.IsDodge(defense.Field("changeState")!.Get<int>("selectedIndex"),
            defense.Field("showResult")!.Get<int>("selectedIndex")))
        { Clear(); return; } // Defense-only conditions must not linger after choosing dodge.
        var attackState = attack.Field("showPoint")!.Get<int>("selectedIndex");
        if (!CardKoMinimum.RevealedDie(attackState, GameUi.Visible(number), die, _resolvedInput.Modifiers.AttackDice.ZeroOnly))
        { Hide(); return; } // Retain the last revealed condition briefly; the server's decided hit settles it (ShowFinal).
        var (defenseMin, defenseMax) = PublicCombatEffects.Defense(_defender.Field("minDEF")!.Value<int>(), _defender.Field("maxDEF")!.Value<int>(),
            _defender.Field("defenderData")?.Get("Property")?.Field("DEF")?.Get<int>("Value") ?? 0, _resolvedInput.Modifiers.IgnoreDefense);
        var input = CardKoMinimum.WithRolled(_resolvedInput with {
            AttackMin = _attacker.Field("minATK")!.Value<int>(),
            AttackMax = _attacker.Field("maxATK")!.Value<int>(),
            DefenseMin = defenseMin,
            DefenseMax = defenseMax
        }, _rolled);
        Show(_resolvedUi, point, input, null, false, false, die, revealed: true);
    }

    internal static void Animate()
    {
        if (_panel == null || _panel.Get<bool>("isDisposed") || !_panel.Get<bool>("visible")) return;
        if (!Plugin.KoDiceTarget.Value)
        { Clear(); return; }
        var now = Time.unscaledTime;
        var alpha = CardDiceLayout.Alpha(now, _shownAt, _hideAt);
        _panel.Set("alpha", alpha);
        _panel.Call("SetScale", _scale, _scale);
        _panel.Call("SetXY", _x, _y + (1 - alpha) * 8 * _scale);
        if (_hideAt >= 0 && alpha <= 0) _panel.Set("visible", false);
        // Help follows the pointer only while the indicator is fully shown; fading out closes it.
        if (_unknownRow != null && _help != null) { if (_hideAt < 0 && alpha >= 0.99f) _help.Tick(_unknownRow); else _help.Hide(); }
    }
    internal static void Hide()
    {
        if (_panel == null || _panel.Get<bool>("isDisposed") || !_panel.Get<bool>("visible") || _hideAt >= 0) return;
        _hideAt = Math.Max(Time.unscaledTime, _holdUntil);
    }
    internal static void Clear(bool keepObservation = false)
    {
        if (!keepObservation) { _resolvedUi = _attacker = _defender = null; _final = false; _rolled = null; }
        _hideAt = -1; _holdUntil = 0;
        GameUi.Dispose(_panel); _panel = _title = _state = _status = null; _unknownRow = null; _help = null; _key = null; Rows.Clear();
    }
}
