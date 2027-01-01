namespace BetterAstralParty;

internal static class MenuLayout
{
    internal const float Width = 1060;
    // The settings window grows the native Common/Com_PopUpWindow_Bottom (620 high) so the list shows more rows;
    // the update notice keeps the native frame height. The search row (2026-11-02) sits above the list, so the window
    // grew by its 50 and the list kept its 530. A third left button (버그 제보 및 기능 요청, 2026-12-14) grew it again by one
    // tab step, 138, rather than shortening the help box its pictures fill; the list and the footer took the 138.
    internal const float Height = 948;
    // Everything under the title bar sits 31 right of where it first was, so the margins left of the help box and right
    // of the scroll track are equal, 67 pixels each at 1920 x 1080 (user-chosen 2026-12-14, draft r4-a in
    // artifacts/cc/issue-link-drafts; they were 36 and 98). Keep it whole: 31.5 (dev.21, dev.22) put every label on a
    // half pixel and blurred it.
    internal const float HelpX = 45 + 31, FooterTextX = 675 + 31;
    // The three left buttons keep their size and move so their faces start at the help box's left edge, and Back's face is
    // centred on the window (user-requested 2026-12-14). Button_ReturnRounded's face starts 7 in, its centre at 145 of
    // 298: 68 + 7 * 340 / 298 = 75.99, and the frame measured 439 to 1480 on screen, 9 to 1050 here, so its centre is
    // 529.5 and 415 + 145 * 235 / 298 = 529.35.
    internal const float TabX = 68, CloseX = 415;
    internal const float SettingsX = 430 + 31, SettingsY = 170, SettingsWidth = 530, SettingsHeight = 668;
    internal const float SearchY = 120, SearchHeight = 42;
    internal const float FooterY = 848;
    // Left column: help box, then the two tab buttons, grown with the window in proportion (help box +25, the gap to the
    // tabs +3, between the tabs +5, the rest under them), and the dark 버그 제보 및 기능 요청 button one tab step below.
    internal const float HelpY = 125, HelpHeight = 355, TabY = 498;
    internal const float SectionHeight = 36;
    // Category band spanning the switch column.
    internal const float SectionBandX = 10, SectionBandY = 2, SectionBandWidth = 480, SectionBandHeight = 26;
    internal const int SectionTitleSize = 16;
    // Categories whose features may break with game changes carry a BETA chip on their band.
    internal static bool Experimental(int section) => Sections[section].Title == "실험 기능";
    internal const float HelpTagMaxWidth = 324, HelpTagHeight = 26;
    internal static readonly (string Title, bool General, string[] Actions)[] Sections =
    {
        ("전투 추천", false, new[] { "ActionAdvice", "EncounterAdvice", "DefenseAdvice", "CardAdvice", "CardAdviceAttack", "CardAdviceDefend", "ShootingStarShow", "KoDiceTarget", "KoCardHover", "KoSpectator", "KoShownTarget", "FinalDamage" }),
        ("전투 표시", false, new[] { "BattleStatus", "StatusHand", "StatusEffects", "CounterIcons", "CounterAnimation", "CounterSound", "ShushuMaster", "ShushuShield", "ShushuDefendLock", "AirbagStand", "AirbagShow", "FightPip", "FightPipStart", "FightPipOwnStart", "FightPipOpacity" }),
        // 필드·카메라 split in two (user-decided 2026-11-20, plan 나): what the field draws, and the camera.
        ("필드 표시", false, new[] { "PlayerIndicators", "IndicatorHeight", "IndicatorDisplay", "IndicatorHideDistance", "IndicatorFade", "IndicatorFadeStrength", "IndicatorFadeDistance", "IndicatorDetails", "MonsterSkills", "WalkDirection", "MiniSlimeOpacity" }),
        ("카메라", false, new[] { "FieldZoom", "ZoomSensitivity", "ZoomOutLimit", "FreeCameraSpeed", "DicePin" }),
        ("손패·카드", false, new[] { "GroupHand", "FoldedHandOpacity", "PingDetails" }),
        ("캐릭터", false, new[] { "NameStyle", "CharacterRoles", "PrepSkillInfo", "PlayerTab", "PlayerTabHand", "PlayerTabRole", "PlayerTabSkill", "BotMarker" }),
        ("편의 기능", false, new[] { "AutoThanks", "AutoThanksDelay", "AutoThanksRange", "SkillCheck", "SendAllLikes", "ReceivedLikes", "PickBuyAll", "RoomCopy", "RememberRoom", "InviteGuard", "ReplaySaveLimit", "ReplayRestore", "BlacklistLimit", "PingFocus" }),
        ("실험 기능", false, new[] { "OldReplays", "FreeCameraRotation" }),
        ("언어", true, new[] { "Language" }),
        ("화면", true, new[] { "Scale", "Opacity", "WindowRatio", "WindowSize" }),
        // The last two only say what the mod has made lighter, for players to see (user-decided 2026-12-25). Actions named as their breakers.
        ("성능", true, new[] { "BackgroundFrameLimit", "PlateRest", "PanelSort" }),
        ("알림·소리", true, new[] { "MuteUnfocused", "InputAttention", "InputAttentionSound", "MatchFocus", "SuppressNotices" }),
        ("진단", true, new[] { "Diagnostics", "DiagnosticsCollect", "IssueReport" }),
        ("설정 보관", true, new[] { "SettingsAutoKeep", "SettingsSave", "SettingsLoad", "SettingsReset" }),
        // Last on its tab: the Beta sign-in rows under the channel show only for the Beta channel, leaving no gap.
        ("업데이트", true, new[] { "Update", "AutoUpdate", "UpdateNotifications", "UpdateDownload", "UpdateChannel", "UpdateAuth", "UpdateSignOut" })
    };
    internal static float SectionY(int index) => Default.Bands[index];
    // Scroll position that puts a category band at the top of the list, clamped to the scrollable range.
    internal static float JumpTarget(int section, float content, float view) => JumpTarget(Default, section, content, view);
    internal static float JumpTarget(Arrangement arrangement, int section, float content, float view) =>
        Math.Clamp(arrangement.Bands[section] - 5, 0, Math.Max(0, content - view));

    // Where each shown row and category band sits, in settings-content y. The default holds every setting, each tab's
    // list starting at the top; a search keeps its rows from both tabs in one list, and a row whose name does not hold
    // the query grows by a match box (Grow), a head by match lines under its options (Notes).
    internal sealed class Arrangement
    {
        internal readonly Dictionary<string, float> Rows = new(), Pitches = new(), Grow = new(), Notes = new();
        internal readonly Dictionary<int, float> Bands = new();
        internal float Y(string action) => Rows[action];
        internal float Extra(string action) => Grow.GetValueOrDefault(action);
        internal float Note(string head) => Notes.GetValueOrDefault(head);
    }

    private static Arrangement? _default;
    internal static Arrangement Default => _default ??= Arrange(Sections.Select((section, index) => (index, section.Actions)));

    // Sections in the given order, each tab's starting at the top, or all in one list (a search).
    internal static Arrangement Arrange(IEnumerable<(int Section, string[] Actions)> shown, bool oneList = false,
        IReadOnlyDictionary<string, float>? grow = null, IReadOnlyDictionary<string, float>? notes = null)
    {
        var arrangement = new Arrangement();
        foreach (var (key, value) in grow ?? new Dictionary<string, float>()) arrangement.Grow[key] = value;
        foreach (var (key, value) in notes ?? new Dictionary<string, float>()) arrangement.Notes[key] = value;
        var tops = new Dictionary<bool, float> { [false] = 5f, [true] = 5f };
        foreach (var (section, actions) in shown.Where(section => section.Actions.Length > 0))
        {
            var tab = !oneList && Sections[section].General;
            var y = tops[tab];
            arrangement.Bands[section] = y;
            y += SectionHeight;
            for (var i = 0; i < actions.Length; i++)
            {
                var pitch = Pitch(actions, i, arrangement);
                arrangement.Rows[actions[i]] = y; arrangement.Pitches[actions[i]] = pitch;
                y += pitch;
            }
            tops[tab] = y + 4;
        }
        return arrangement;
    }
    // Category dots on the scroll track (from its top): proportional to each jump target, pushed at least
    // minGap apart, then pulled back inside the track from the bottom.
    internal static float[] TickYs(float[] targets, float maxScroll, float view, float minGap = 16)
    {
        var ys = targets.Select(t => (maxScroll <= 0 ? 0 : Math.Clamp(t / maxScroll, 0, 1)) * (view - 12) + 6).ToArray();
        for (var i = 1; i < ys.Length; i++) ys[i] = Math.Max(ys[i], ys[i - 1] + minGap);
        for (var i = ys.Length - 1; i >= 0; i--) ys[i] = Math.Min(ys[i], i == ys.Length - 1 ? view - 6 : ys[i + 1] - minGap);
        return ys;
    }
    // Each bubble sits at its own dot. Inside a run of dots closer than BubbleGap the sides alternate right/left
    // (true = left), so same-side neighbours are at least two dot gaps (2 x 16) apart and never overlap.
    internal static bool[] BubbleSides(float[] dots)
    {
        var left = new bool[dots.Length];
        for (int i = 1, run = 0; i < dots.Length; i++) { run = dots[i] - dots[i - 1] < BubbleGap ? run + 1 : 0; left[i] = run % 2 == 1; }
        return left;
    }
    // A press that moves this far on the track becomes a drag instead of a category jump.
    internal const float TickSlop = 5, TickHit = 13, BubbleGap = 31, BubbleHeight = 28;
    internal static float SettingY(string action)
    {
        var row = action switch
        {
            _ when action.EndsWith("Value", StringComparison.Ordinal) && IsSlider(action[..^5]) => action[..^5],
            _ => action
        };
        return Default.Rows.TryGetValue(row, out var y) ? y : throw new ArgumentException("Settings category missing: " + action);
    }
    internal static (float Height, float Y) ScrollMarker(float viewHeight, float contentHeight, float position)
    {
        if (contentHeight <= viewHeight) return (viewHeight, 0);
        var height = Math.Clamp(viewHeight * viewHeight / contentHeight, 24, viewHeight);
        return (height, Math.Clamp(position / (contentHeight - viewHeight), 0, 1) * (viewHeight - height));
    }
    // The marker sits at SettingsX + 505 (12 wide) and itself takes the press, so the band matches it exactly.
    // The track is 18 wide at SettingsX + 505; presses and hovers reach TrackPad further on each side.
    internal const float TrackX = 505, TrackWidth = 18, TrackPad = 8;
    internal static bool OnScrollTrack(float x, float y, float viewHeight) =>
        x >= SettingsX + TrackX - TrackPad && x <= SettingsX + TrackX + TrackWidth + TrackPad && y >= SettingsY && y <= SettingsY + viewHeight;
    internal static float ScrollFromMarker(float thumbTop, float viewHeight, float contentHeight, float thumbHeight, float trackTop = SettingsY) =>
        contentHeight <= viewHeight ? 0 : Math.Clamp((thumbTop - trackTop) / Math.Max(1f, viewHeight - thumbHeight), 0f, 1f) * (contentHeight - viewHeight);
    internal static bool FixedControl(string action) => action is "Close" or "Features" or "General" or "IssueButton" or "Search" or "SearchClear";
    internal static bool InSettings(float x, float y) => x >= 0 && y >= 0 && x < SettingsWidth && y < SettingsHeight;
    internal static float ContentHeight(float bottom) => Math.Max(SettingsHeight, bottom + 5);

    internal static float ToggleY(int row) => 125 + 65 * row;
    internal const float ToggleHeight = 60;
    // Return buttons keep their native aspect ratio; they are taller than switch toggles.
    internal static float NextTabY(float top, float renderedHeight) => top + renderedHeight + 21f;
    internal static float HelpScrollOffset(float elapsed, float overflow, float lineHeight)
    {
        if (overflow <= 0 || lineHeight <= 0 || elapsed <= 0) return 0;
        var speed = lineHeight / 2f; // One line every two seconds, independent of UI scale.
        var travel = overflow / speed;
        var phase = elapsed % (1.5f + travel * 2 + 2f);
        return phase <= 1.5f + travel
            ? Math.Clamp((phase - 1.5f) * speed, 0, overflow)
            : overflow - Math.Clamp((phase - 1.5f - travel - 2f) * speed, 0, overflow);
    }
    // Options that only act while another option is ON sit in a tray under it, joined by a guide line, and dim while it is OFF.
    internal static string? Parent(string action) => action switch
    {
        "EncounterAdvice" or "DefenseAdvice" or "CardAdvice" or "CardAdviceAttack" or "CardAdviceDefend" or "ShootingStarShow" => "ActionAdvice",
        "KoCardHover" or "KoSpectator" or "KoShownTarget" => "KoDiceTarget",
        "StatusHand" or "StatusEffects" or "CounterIcons" or "CounterAnimation" or "CounterSound" => "BattleStatus",
        "ShushuShield" or "ShushuDefendLock" => "ShushuMaster",
        "IndicatorHeight" => "PlayerIndicators",
        // Where far starts, and how indicators fade while zoomed out: the indicators' zoom settings in one tray (user-decided
        // 2026-11-20, plan 가; Opacity When Zoomed Out sat in the Wheel Zoom tray before). ModUi.Locked locks them while the
        // wheel zoom is OFF, not by the display mode, since the fade also acts on the native plates.
        "IndicatorHideDistance" or "IndicatorFade" or "IndicatorFadeStrength" or "IndicatorFadeDistance" => "IndicatorDisplay",
        "ZoomSensitivity" or "ZoomOutLimit" or "FreeCameraSpeed" or "DicePin" => "FieldZoom",
        "FoldedHandOpacity" => "GroupHand",
        "PlayerTabHand" or "PlayerTabRole" or "PlayerTabSkill" => "PlayerTab",
        "FightPipStart" or "FightPipOwnStart" or "FightPipOpacity" => "FightPip",
        "AutoThanksDelay" or "AutoThanksRange" => "AutoThanks",
        "InputAttentionSound" => "InputAttention",
        "UpdateAuth" or "UpdateSignOut" => "UpdateChannel",
        _ => null
    };
    // A slider or switch tuning a child switch sits in a smaller, darker capsule under that switch inside the parent tray.
    internal static string? SubParent(string action) => action switch
    {
        "IndicatorFadeStrength" or "IndicatorFadeDistance" => "IndicatorFade",
        "CardAdviceAttack" or "CardAdviceDefend" => "CardAdvice", // What it goes for on either side (2026-12-23).
        "CounterAnimation" or "CounterSound" => "CounterIcons", // Both only shape the counter icon (2026-10-23).
        "AutoThanksRange" => "AutoThanksDelay", // The range Random Delay draws from (2026-12-13).
        _ => null
    };
    // Settings rows (draft B, 2026-11-01): one grid. Top rows span the column at 48 high; their options sit 40 high in a
    // tray inset 8 + 14. Two visible levels only (hierarchy draft 3, 2026-11-01): a child's own options sit on lines
    // inside its row under a divider, a slider on a whole line, switches as chips, two to a line, 192 wide each, and a choice as
    // a chip over the whole line, since it holds a value besides its name.
    internal const float RowX = 10, RowWidth = 480, TopHeight = 48, ChildHeight = 40, ChildX = 32, ChildWidth = 436;
    internal const float RowGap = 8, TrayPad = 10, LineHeight = 38, LinesTop = 6, LinesBottom = 2;
    internal const float ChipX = ChildX + 30, ChipHeight = 30, ChipGap = 8, ChipWidth = (ChildWidth - 30 - 14 - ChipGap) / 2;
    private static readonly HashSet<string> Heads = Sections.SelectMany(section => section.Actions).Select(SubParent).OfType<string>().ToHashSet();
    // A child switch whose own options sit on lines inside its row.
    internal static bool Head(string action) => Heads.Contains(action);
    private static bool Chip(string action) => SubParent(action) != null && !IsSlider(action);
    internal static bool IsChip(string action) => Chip(action) && !IsDropdown(action);
    internal static bool IsStatus(string action) => action is "PlateRest" or "PanelSort";
    private static bool WideChip(string action) => Chip(action) && IsDropdown(action);
    // A chip's column: switches under one head fill two columns left to right; a slider line restarts at column 0.
    internal static int ChipColumn(string action)
    {
        var (actions, index) = Locate(action);
        if (WideChip(action)) return 0;
        var column = 0;
        for (var i = index - 1; i >= 0 && Chip(actions[i]) && SubParent(actions[i]) == SubParent(action); i--) column++;
        return column % 2;
    }
    // Left edge (settings-content x) and width of a row; a sub slider's line starts 12 in so its label sits under the chips.
    internal static (float X, float Width) RowBox(string action) =>
        Parent(action) == null ? (RowX, RowWidth)
        : WideChip(action) ? (ChipX, 2 * ChipWidth + ChipGap)
        : Chip(action) ? (ChipX + ChipColumn(action) * (ChipWidth + ChipGap), ChipWidth)
        : SubParent(action) != null ? (ChildX + 12, ChildWidth - 12)
        : (ChildX, ChildWidth);
    internal static float ToggleWidth(string action) => RowBox(action).Width;
    internal static float Indent(string action) => RowBox(action).X - RowX;
    // The update row is taller: its state and last check time sit under its name (draft 2+3, 2026-11-01).
    internal static float ToggleHeightFor(string action) => action == "Update" ? UpdateHeight : Parent(action) == null ? TopHeight
        : Chip(action) ? ChipHeight : SubParent(action) != null ? LineHeight : ChildHeight;
    internal const float UpdateHeight = 60;
    // Chips sit centred on their line.
    internal static float ChildOffsetY(string action) => Chip(action) ? (LineHeight - ChipHeight) / 2 : 0;
    // Name text starts 18 inside a row (12 inside a chip); switch tracks sit 14 inside a row's right edge (6 in a chip).
    internal static float TextX(string action) => Chip(action) ? 12 : 18;
    internal static int TextSize(string action) => Parent(action) == null ? 21 : SubParent(action) != null ? 16 : 18;
    internal static (float Width, float Height) TrackSize(string action) => Parent(action) == null ? (64, 32) : Chip(action) ? (42, 21) : (54, 27);
    internal static float TrackInset(string action) => Chip(action) ? 6 : 14;
    internal static float RowRadius(string action) => Chip(action) ? ChipHeight / 2 : Parent(action) == null ? 13 : 12;

    // Retarget from the displayed value, including a reversal between two paint frames.
    internal struct Motion
    {
        private float _from, _to, _start, _duration;
        internal float At(float now, bool on, float enter, float leave, bool snap = false, bool linear = false)
        {
            var target = on ? 1f : 0f;
            var t = _duration <= 0 ? 1f : Math.Clamp((now - _start) / _duration, 0f, 1f);
            var value = t >= 1 ? _to : _from + (_to - _from) * (linear ? t : Ease(t));
            if (snap) { _duration = 0; return _to = target; }
            if (target != _to) (_from, _to, _start, _duration) = (value, target, now, on ? enter : leave);
            return value;
        }
    }

    internal static float Ease(float t) => 1 - (1 - t) * (1 - t) * (1 - t);
    internal static float HelpAlpha(float elapsed, bool rapid) => rapid ? 1 : 0.8f + 0.2f * Ease(Math.Clamp(elapsed / 0.14f, 0, 1));
    internal static float ClickRing(float elapsed) => elapsed is <= 0 or >= 0.24f ? 0 : 0.75f * MathF.Pow(Math.Max(0, MathF.Sin(MathF.PI * (elapsed / 0.24f))), 0.65f);
    internal static float ValueWidth(float available, float name, float value) =>
        (value + 2) * Math.Min(1, available / (name + value + 4));
    // FairyGUI preserves fractional origins even when the glyph advances are whole pixels.
    internal static float TextLeft(float centre, float width) => MathF.Round(centre - width / 2);
    // Pitch from a row's slot to the next one. A top row with options leaves the tray's padding under it; the last row
    // of a tray adds the padding and the gap. A head leaves its divider gap; each of its lines is one LineHeight, a chip
    // in column 0 shares its line with a following column-1 chip, and the last line adds the row's bottom padding.
    internal static float RowHeight(string action) => Default.Pitches[action];
    // Neighbours are the shown rows (a search keeps a head with all its options); a grown row adds its match box, and a
    // head's last option line adds the head's match lines.
    private static float Pitch(string[] actions, int index, Arrangement arrangement)
    {
        var action = actions[index];
        var next = index + 1 < actions.Length ? actions[index + 1] : null;
        if (Parent(action) == null) return ToggleHeightFor(action) + arrangement.Extra(action) + (next != null && Parent(next) == action ? TrayPad : RowGap);
        if (Head(action)) return ChildHeight + arrangement.Extra(action) + LinesTop;
        var owner = SubParent(action);
        var sameRow = next != null && owner != null && SubParent(next) == owner;
        var height = owner == null ? ChildHeight + arrangement.Extra(action)
            : sameRow && Chip(action) && !WideChip(action) && Chip(next!) && ChipColumn(action) == 0 ? 0 : LineHeight;
        if (sameRow) return height;
        if (owner != null) height += LinesBottom + arrangement.Note(owner);
        return height + (next != null && Parent(next) == Parent(action) ? RowGap : TrayPad + RowGap);
    }
    private static (string[] Actions, int Index) Locate(string action)
    {
        foreach (var section in Sections)
            if (Array.IndexOf(section.Actions, action) is var index and >= 0) return (section.Actions, index);
        throw new ArgumentException("Settings category missing: " + action);
    }
    // Pale tray behind a parent's options, from the parent's middle (its round ends hide the tray's square corners) to
    // TrayPad under the last option.
    internal const float TrayX = RowX + 8, TrayWidth = RowWidth - 16, TrayTop = -(TrayPad + TopHeight / 2);
    internal static float TrayHeight(string first, string last) => SettingY(last) + RowHeight(last) - RowGap - SettingY(first) - TrayTop;
    // The same for a parent and its last shown option, starting at the parent's middle however tall it grew.
    internal static float TrayY(Arrangement arrangement, string parent) => arrangement.Y(parent) + (TopHeight + arrangement.Extra(parent)) / 2;
    internal static float TrayHeight(Arrangement arrangement, string parent, string last) =>
        arrangement.Y(last) + arrangement.Pitches[last] - RowGap - TrayY(arrangement, parent);
    // A head's row reaches LinesBottom (and its match lines) under its last option line.
    internal static float HeadHeight(string head) => HeadHeight(Default, head);
    internal static float HeadHeight(Arrangement arrangement, string head)
    {
        var (actions, index) = Locate(head);
        var last = head;
        for (var i = index + 1; i < actions.Length && SubParent(actions[i]) == head; i++) last = actions[i];
        return last == head ? ChildHeight + arrangement.Extra(head)
            : arrangement.Y(last) + LineHeight + LinesBottom + arrangement.Note(head) - arrangement.Y(head);
    }
    // Short "where / what" tag shown above the hover help body.
    // Round folder buttons inside a row, left of its switch (user-chosen 2026-11-18, 2안 and the 설정 보관/진단 A drafts of
    // artifacts/cc/replay-folder-drafts): each opens a folder, and the rows that only did that are gone. They take the
    // pointer before their row (ModUi.Inline) and their texts find the row in a search.
    internal static readonly (string Row, string Action)[] InlineButtons =
        { ("ReplaySaveLimit", "ReplayCopiesFolder"), ("BlacklistLimit", "BlacklistFolder"), ("SettingsAutoKeep", "SettingsFolder"), ("Diagnostics", "DiagnosticsOpen") };

    internal static string? Subtitle(string action) => action switch
    {
        "ActionAdvice" => "전투·인카운트 선택 버튼",
        "EncounterAdvice" => "인카운트 선택 버튼",
        "DefenseAdvice" => "방어·회피 버튼",
        "CardAdvice" or "CardAdviceAttack" or "CardAdviceDefend" => "전투 손패 카드",
        "ShootingStarShow" => "인카운트 놓아주기 버튼",
        "KoCardHover" => "전투 손패 카드",
        "KoSpectator" => "다른 사람 전투",
        "KoShownTarget" => "전투 화면 위쪽 가운데",
        "StatusHand" => "전투 HP 아래",
        "StatusEffects" => "전투 HP 아래",
        "CounterIcons" => "인카운트·전투 반격 아이콘",
        "ShushuMaster" => "전투 캐릭터",
        "KoDiceTarget" => "전투 화면 위쪽 가운데",
        "FinalDamage" => "전투 화면 위쪽 가운데",
        "BattleStatus" => "전투 HP 아래",
        "ShushuShield" => "전투 캐릭터",
        "ShushuDefendLock" => "내 방어·회피 선택",
        "CounterAnimation" => "인카운트·전투 반격 아이콘",
        "CounterSound" => "인카운트·전투 반격 아이콘",
        "PlayerIndicators" => "필드 캐릭터 위",
        "MonsterSkills" => "몬스터 이름 옆",
        "IndicatorHeight" => "필드 캐릭터 위",
        "WalkDirection" => "필드 캐릭터 발밑",
        "FieldZoom" => "필드",
        "FreeCameraRotation" => "자유 시점",
        "IndicatorFade" => "필드 인디케이터",
        "IndicatorDisplay" or "IndicatorDetails" => "필드 인디케이터",
        "DicePin" => "필드 주사위",
        "GroupHand" => "내 필드 손패",
        "PingDetails" => "카드·칩 핑 말풍선",
        "NameStyle" => "캐릭터 이름이 나오는 곳",
        "CharacterRoles" => "준비 화면 초상화",
        "PrepSkillInfo" => "준비 화면 초상화에 마우스",
        "PlayerTab" or "PlayerTabHand" or "PlayerTabRole" or "PlayerTabSkill" or "BotMarker" => "필드 플레이어 목록",
        "AutoThanks" or "AutoThanksDelay" or "AutoThanksRange" => "PvE 빠른 답장",
        "SkillCheck" => "필드 이동 버튼",
        "SendAllLikes" or "ReceivedLikes" => "게임 결과 화면",
        "PickBuyAll" => "스타 코인 상점",
        "RoomCopy" => "방 대기 화면",
        "RememberRoom" => "방 생성 화면",
        "InviteGuard" => "방·매칭 대기 화면",
        "PingFocus" => "핑 선택 모드",
        "OldReplays" or "ReplaySaveLimit" or "ReplayCopiesFolder" or "ReplayRestore" => "전적 리플레이",
        "BlacklistLimit" or "BlacklistFolder" => "친구 화면 차단 목록",
        "FightPip" or "FightPipOpacity" or "AirbagStand" or "AirbagShow" => "전투 화면",
        "FightPipStart" => "관전 전투",
        "FightPipOwnStart" => "내 전투",
        "Language" => "모드 글자 전체",
        "Scale" => "모드 전투 패널",
        "IndicatorFadeStrength" or "IndicatorFadeDistance" or "IndicatorHideDistance" => "필드 인디케이터",
        "ZoomSensitivity" or "ZoomOutLimit" or "FreeCameraSpeed" or "MiniSlimeOpacity" => "필드",
        "FoldedHandOpacity" => "내 필드 손패",
        "Opacity" => "모드 전투 패널",
        "MuteUnfocused" or "BackgroundFrameLimit" => "다른 창을 쓰는 동안",
        "InputAttention" or "InputAttentionSound" => "게임 창이 뒤에 있을 때",
        "WindowRatio" or "WindowSize" => "창모드 게임 창",
        "PlateRest" or "PanelSort" => "PvE 경기",
        "MatchFocus" => "PvE 매칭·방 시작",
        "SuppressNotices" => "로그인 직후",
        "UpdateChannel" => "모드 업데이트",
        "Update" or "AutoUpdate" => "모드 업데이트",
        "SettingsAutoKeep" or "SettingsFolder" => "내 PC",
        "UpdateNotifications" => "홈 화면",
        "Diagnostics" or "DiagnosticsOpen" => "내 PC",
        _ => null
    };
    // Native Setting_Com_Slider is 1010x68 (bar 997x54, grip 100x100 at y -16); placed in settings-content units.
    // A slider row is a switch row with its name at the left, the native bar after the 98-wide label (as on the draft,
    // 128 in) and the value right-aligned 18 inside the row; bar and label are centred on the row.
    internal static float SliderCenterY(string action) => ToggleHeightFor(action) / 2;
    internal static float SliderOffsetY(string action) => SliderCenterY(action) - 8;
    internal static (float X, float Y, float Width, float Height) SliderArea(string action)
    {
        var (x, width) = RowBox(action);
        var y = SettingY(action);
        if (SubParent(action) is not { } head) return (x, y, width, ToggleHeightFor(action));
        // Share the full interior below the divider without overlapping the adjacent slider.
        var (actions, i) = Locate(action);
        var top = i > 0 && actions[i - 1] == head ? LinesTop : 0;
        var bottom = i + 1 < actions.Length && SubParent(actions[i + 1]) == head ? 0 : LinesBottom;
        return (ChildX, y - top, ChildWidth, top + LineHeight + bottom);
    }
    internal static float SliderLabelX(string action) => RowBox(action).X + TextX(action);
    // The name's box; a long name widens it and shortens the bar instead of shrinking the text (2026-11-18: "미니 슬라임
    // 불투명도" shrank to about 12 px in the 98-wide box).
    // A name the game font draws wider than its box widens it, as measured when the settings are built (ModUi), and the bar
    // shortens to no less than 100 instead of the name shrinking (user-reported 2026-11-22: English "Start Distance").
    internal static readonly Dictionary<string, float> MeasuredSliderLabels = new();
    internal static float SliderLabelWidth(string action) => Math.Max(action == "MiniSlimeOpacity" ? 200 : 98,
        Math.Min(MeasuredSliderLabels.GetValueOrDefault(action), RowBox(action).Width - 158 - SliderValueWidth(action)));
    internal static float SliderBarX(string action) => RowBox(action).X + 30 + SliderLabelWidth(action);
    internal static float SliderValueX(string action) => RowBox(action).X + RowBox(action).Width - 18 - SliderValueWidth(action);
    // "150%" is the widest percent; the Delay Range's "0.8~3.0초" takes a wider box from its bar.
    internal static float SliderValueWidth(string action) => action == "AutoThanksRange" ? 84 : 58;
    // Every slider uses the top-level scale, so bar thickness and grip size match; narrower rows get a shorter bar
    // (the native GSlider recomputes its bar from its width). The grip overhangs the bar end, so leave room before the value.
    internal const float SliderScale = 250f / 1010f;
    internal static float SliderBarWidth(string action) => RowBox(action).Width - 58 - SliderValueWidth(action) - SliderLabelWidth(action);
    internal static readonly string[] Sliders = { "IndicatorHeight", "ZoomSensitivity", "ZoomOutLimit", "FreeCameraSpeed", "IndicatorFadeStrength", "IndicatorFadeDistance", "IndicatorHideDistance", "FoldedHandOpacity", "FightPipOpacity", "MiniSlimeOpacity", "AutoThanksRange", "Scale", "Opacity" };
    internal static bool IsSlider(string action) => Array.IndexOf(Sliders, action) >= 0;
    internal static (int Min, int Max) SliderRange(string action) => action switch
    {
        "Scale" => (75, 150), "ZoomSensitivity" or "FreeCameraSpeed" => (10, 300), "ZoomOutLimit" => (0, 100), "IndicatorHideDistance" => (0, 100), "FightPipOpacity" or "MiniSlimeOpacity" => (20, 100), "AutoThanksRange" => (0, ThanksRangePlan.Steps), _ => (0, 100)
    };
    // The zoomed-out slider shows the indicators' opacity at the farthest zoom-out. The file keeps the fade strength it always
    // stored (0 = no fade, 1 = down to 30 %, 100/70 down to 0 %), so saved values and backups keep their value.
    internal static int SliderPercent(string action, float stored) =>
        action == "IndicatorFadeStrength" ? 100 - (int)Math.Round(70 * stored) : (int)Math.Round(100 * stored);
    internal static float SliderStored(string action, int percent) =>
        action == "IndicatorFadeStrength" ? (100 - percent) / 70f : percent * 0.01f;
    internal static string SliderLabel(string action) => action switch
    {
        "IndicatorHeight" => "위치 조정", "IndicatorFadeStrength" or "FoldedHandOpacity" or "FightPipOpacity" => "불투명도",
        "ZoomSensitivity" => "줌 감도", "ZoomOutLimit" => "최대 줌 아웃", "FreeCameraSpeed" => "WASD 속도", "IndicatorHideDistance" => "숨김 거리", "IndicatorFadeDistance" => "적용 거리",
        "Scale" => "표시 크기", "MiniSlimeOpacity" => "미니 슬라임 불투명도", "AutoThanksRange" => "지연 범위", _ => "배경 불투명도"
    };
    // Culture P0 can insert a space ("50 %") that wraps the sign; always "50%".
    internal static string Percent(int value) => value.ToString(System.Globalization.CultureInfo.InvariantCulture) + "%";
    internal static string[] Options(string action) => action switch
    {
        "Language" => new[] { "Auto", "한국어", "English" },
        "NameStyle" => new[] { "Real", "Title" }, // A two-way style, not ON/OFF (dropdown since 2026-11-15).
        "GroupHand" => new[] { "Native", "Click" },
        "WalkDirection" => new[] { "Off", "Arrows", "Circles" },
        "IndicatorDisplay" => new[] { "Native", "HideFar" },
        "InputAttention" => new[] { "Taskbar", "Windows", "Off" },
        "UpdateChannel" => new[] { "Stable", "PreRelease", "Beta" },
        "AutoUpdate" => new[] { "Off", "Check", "Download", "Apply" },
        // The view each match starts the role's fights in (watched, own); both choices look ON.
        "FightPipStart" or "FightPipOwnStart" => new[] { "Small", "Full" },
        "CardAdviceAttack" or "CardAdviceDefend" => new[] { "Best", "Save", "Both" }, // CardAim's names; equal choices too.
        "KoShownTarget" => new[] { "Sure", "Best" }, // An equal choice too (issue #21).
        _ => Array.Empty<string>()
    };
    // Any row with choices opens a dropdown, two choices included (Group Hand since Hover was removed, 2026-11-15).
    internal static bool IsDropdown(string action) => Options(action).Length > 0;
    // Move Direction Highlight's saved value; anything else (a hand edit, an unknown value) is the default, Arrows.
    internal static string WalkDirectionMode(string? value) => value is "Off" or "Circles" ? value : "Arrows";
    // Indicator Display's saved value; anything else is the default, Capsules When Far (Hide When Far before 2026-11-20).
    internal static string IndicatorDisplayMode(string? value) => value == "Native" ? value : "HideFar";
    // The modes that act at the switch distance (its slider locks under the others).
    internal static bool UsesDistance(string? value) => IndicatorDisplayMode(value) == "HideFar";
    internal static string OptionLabel(string action, string value) => action switch
    {
        "Language" => value == "Auto" ? "자동" : value,
        "NameStyle" => value == "Title" ? "이명" : "본명",
        "GroupHand" => value == "Click" ? "클릭 펼치기" : "기본",
        "WalkDirection" => value switch { "Off" => "끄기", "Circles" => "원과 화살표", _ => "화살표만" },
        "IndicatorDisplay" => IndicatorDisplayMode(value) == "Native" ? "기본" : "멀면 숨기기",
        "InputAttention" => InputAttentionState.Label(value),
        "UpdateChannel" => value switch { "PreRelease" => "프리 릴리즈", "Beta" => "비공개 베타", _ => "릴리즈" },
        "AutoUpdate" => value switch { "Off" => "끄기", "Check" => "확인만", "Download" => "자동 받기", "Apply" => "자동 적용", _ => "사용자 지정" },
        "FightPipStart" or "FightPipOwnStart" => value == "Full" ? "전체 화면" : "작은 창",
        "CardAdviceAttack" or "CardAdviceDefend" => value switch { "Save" => "카드 아끼기", "Both" => "둘 다 표시", _ => "확률 우선" },
        "KoShownTarget" => value == "Best" ? "최선" : "확정 우선",
        _ => value
    };
    // Automatic update steps over the three saved switches; other saved combinations show as Custom until changed.
    internal static string AutoUpdateMode(bool check, bool download, bool apply) => (check, download, apply) switch
    {
        (false, false, false) => "Off", (true, false, false) => "Check", (true, true, false) => "Download", (true, true, true) => "Apply", _ => "Custom"
    };
    internal static (bool Check, bool Download, bool Apply) AutoUpdateValues(string mode) => mode switch
    {
        "Off" => (false, false, false), "Check" => (true, false, false), "Download" => (true, true, false), _ => (true, true, true)
    };
    // A white card with 6 of padding around 44-high choices, 4 apart (dropdown draft 1, 2026-11-01).
    internal const float ChoiceHeight = 44, ChoicePitch = 48;
    internal static float DropdownHeight(string action) => Options(action).Length * ChoicePitch + 8;
    internal static float DropdownY(float top, float buttonHeight, float height, float bottom = FooterY) =>
        top + buttonHeight + height + 4 <= bottom ? top + buttonHeight + 4 : Math.Max(8, top - height - 4);
    internal static string OptionHelp(string action, string value) =>
        StateHelp(action, value is not ("Native" or "Off"), value);
    internal static bool GeneralControl(string action) => action is "Language" or "Diagnostics" or "DiagnosticsOpen" or "DiagnosticsCollect" or "IssueReport" or "MuteUnfocused" or "InputAttention" or "InputAttentionSound" or "MatchFocus"
        or "WindowRatio" or "WindowSize" or "BackgroundFrameLimit" or "PlateRest" or "PanelSort"
        or "UpdateAuth" or "UpdateSignOut"
        or "Update" or "AutoUpdate" or "UpdateChannel" or "UpdateSwitch" or "UpdateCheck" or "UpdateDownload" or "UpdateGet" or "UpdateCancel"
        or "SuppressNotices" or "UpdateNotifications" or "SettingsAutoKeep" or "SettingsSave" or "SettingsLoad" or "SettingsFolder" or "SettingsReset"
        or "Scale" or "Opacity";

    internal static string StateHelp(string action, bool enabled, string mode) => action switch
    {
        "Language" => mode switch { "한국어" => "모드 안내를 한국어로 표시합니다.", "English" => "모드 안내를 영어로 표시합니다.", _ => "모드 안내 언어를 게임 메뉴에 맞춥니다." },
        "NameStyle" => mode == "Title" ? "이명으로 표시합니다." : "본명으로 표시합니다.",
        "CardAdviceAttack" or "CardAdviceDefend" when mode == "Both" => "카드를 아끼는 조합은 실선,\n더 내면 유리한 카드는 점선입니다.",
        "CardAdviceAttack" when mode == "Save" => "KO 확률이 크게 떨어지지 않게\n카드를 덜 쓰는 조합을 추천합니다.",
        "CardAdviceDefend" when mode == "Save" => "내 KO 확률이 크게 오르지 않게\n카드를 덜 쓰는 조합을 추천합니다.",
        "KoShownTarget" when mode != "" => mode == "Best" ? "항상 최선 조건을 보여줍니다." : "확정 조건을 보여주고, 없으면\n최선 조건을 보여줍니다.", // The row itself (no mode) explains both kinds.
        "FightPipStart" => mode == "Full" ? "경기를 시작하면 관전 전투를\n전체 화면으로 보여줍니다." : "경기를 시작하면 관전 전투를\n작은 창으로 보여줍니다.",
        "FightPipOwnStart" => mode == "Full" ? "경기를 시작하면 내 전투를\n전체 화면으로 보여줍니다." : "경기를 시작하면 내 전투를\n작은 창으로 보여줍니다.",
        "GroupHand" => !enabled ? "게임 기본 배치로 보여줍니다." : "클릭한 묶음을 가로로 펼치고\n다른 곳을 클릭하면 접습니다.",
        "WalkDirection" => mode switch
        {
            "Off" => "게임 기본 표시만 보여줍니다.",
            "Circles" => "발밑 원과 이동 방향 화살표를\n캐릭터보다 위에 그립니다.\n캐릭터 뒤쪽 원은 점선입니다.",
            _ => "발밑 원의 이동 방향 화살표를\n캐릭터보다 위에 그립니다."
        },
        "IndicatorDisplay" => IndicatorDisplayMode(mode) switch
        {
            "Native" => "거리와 상관없이\n게임 인디케이터를 보여줍니다.",
            _ => "멀리 줌 아웃하면 숨기고\n다시 확대하면 보여줍니다."
        },
        "ShushuShield" when !enabled => "쉴드 효과를 그리지 않습니다.",
        "ShushuDefendLock" when !enabled => "방어 버튼과 카드를 잠그지 않습니다.",
        "AutoThanks" when !enabled => "자동으로 보내지 않습니다.",
        "AutoThanksDelay" when !enabled => "추천이 뜨면 바로 보냅니다.",
        "SendAllLikes" when !enabled => "버튼을 보여주지 않습니다.",
        "ReceivedLikes" when !enabled => "받은 좋아요를 보여주지 않습니다.",
        "PickBuyAll" when !enabled => "버튼을 보여주지 않습니다.",
        "RoomCopy" when !enabled => "버튼을 보여주지 않습니다.",
        "RememberRoom" when !enabled => "게임을 켤 때마다\n게임 기본값으로 시작합니다.",
        "InviteGuard" when !enabled => "초대를 보낸 직후에도\n시작 버튼을 누를 수 있습니다.",
        "CharacterRoles" when !enabled => "역할을 보여주지 않습니다.",
        "PrepSkillInfo" when !enabled => "설명을 보여주지 않습니다.",
        "PlayerTab" when !enabled => "탭을 보여주지 않습니다.",
        "PlayerTabHand" when !enabled => "손패 장수를 보여주지 않습니다.",
        "PlayerTabRole" when !enabled => "역할을 보여주지 않습니다.",
        "PlayerTabSkill" when !enabled => "스킬 쿨타임을 보여주지 않습니다.",
        "BotMarker" when !enabled => "게임 기본 오프라인 아이콘만\n보여줍니다.",
        "IndicatorFade" when !enabled => "줌 아웃해도 그대로 보여줍니다.",
        "DicePin" when !enabled => "게임 기본처럼 필드 위에 두어\n줌에 따라 크기가 바뀝니다.",
        "IndicatorDetails" when !enabled => "필드를 길게 누를 때만\n공격력·방어력·추가 이동 거리를 보여줍니다.",
        "CounterSound" when !enabled => "알림음을 내지 않습니다.",
        "CounterAnimation" when !enabled => "반격 아이콘을 멈춘 채 보여줍니다.",
        "PingFocus" when !enabled => "핑 선택 모드를 그대로 둡니다.",
        "ReplaySaveLimit" when !enabled => "게임 기본 개수까지만 저장하고\n사본을 만들지 않습니다.",
        "BlacklistLimit" when !enabled => "게임 기본 한도까지만 차단합니다.\n추가로 차단한 사람은\n다시 켤 때까지 차단되지 않습니다.",
        "SkillCheck" when !enabled => "스킬을 쓰지 않고 이동을 눌러도\n알려주지 않고 바로 이동합니다.",
        "OldReplays" when !enabled => "버전이 다른 리플레이는\n게임 기본처럼 재생하지 않습니다.",
        "FreeCameraRotation" when !enabled => "자유 시점을 게임 기본 각도로만 봅니다.",
        "FightPip" when !enabled => "전투를 게임 기본처럼\n전체 화면으로 보여줍니다.",
        "AirbagStand" when !enabled => "전투에서 캐릭터 앞에\n에어백을 보여주지 않습니다.",
        "AirbagShow" when !enabled => "에어백이 KO를 막아도\n게임의 KO 연출이 나옵니다.",
        "FinalDamage" when !enabled => "피해 숫자를 보여주지 않습니다.",
        "SuppressNotices" when !enabled => "공지가 자동으로 열립니다.",
        "UpdateNotifications" when !enabled => "새 버전 알림을 띄우지 않고\n모드 설정 버튼에 표시합니다.\n자동 설치가 안 되는 버전은 경고창으로 한 번 알립니다.",
        "InputAttention" => mode switch { "Off" => "알리지 않습니다.", "Windows" => "내 입력을 기다리거나 경기가 끝나면\nWindows 알림을 보냅니다.", _ => "내 입력을 기다리거나 경기가 끝나면\n작업 표시줄 아이콘을 깜빡입니다." },
        "AutoUpdate" => mode switch
        {
            "Off" => "새 버전을 자동으로\n확인하지 않습니다.",
            "Check" => "새 버전을 주기적으로\n확인만 합니다.",
            "Download" => "새 버전을 확인하고\n자동으로 받습니다.",
            "Apply" => "새 버전을 받아서\n바로 적용합니다.",
            _ => "단계에 없는 조합입니다.\n단계를 고르면 그 단계로 바뀝니다."
        },
        "UpdateChannel" => mode switch { "PreRelease" => "프리 릴리즈와\n더 새로운 정식 릴리즈를 받습니다.", "Beta" => "비공개 베타 버전을 받습니다.\n토큰 인증이 필요합니다.", _ => "정식 릴리즈만 받습니다." },
        "ActionAdvice" when !enabled => "추천을 표시하지 않습니다.",
        "EncounterAdvice" when !enabled => "인카운트 화면에서 추천하지 않습니다.",
        "DefenseAdvice" when !enabled => "방어·회피를 추천하지 않습니다.",
        "CardAdvice" when !enabled => "카드를 추천하지 않습니다.",
        "ShootingStarShow" when !enabled => "놓아주기 버튼에 표시하지 않습니다.",
        "KoCardHover" when !enabled => "카드에 마우스를 올려도\n지금 조건을 그대로 보여줍니다.",
        "KoSpectator" when !enabled => "내 전투에서만 보여줍니다.",
        "StatusHand" when !enabled => "손패 장수를 보여주지 않습니다.",
        "StatusEffects" when !enabled => "효과 아이콘을 보여주지 않습니다.",
        "CounterIcons" when !enabled => "반격 아이콘을 보여주지 않습니다.",
        "ShushuMaster" when !enabled => "슈슈 쉴드 효과와 방어 잠금을\n모두 쓰지 않습니다.",
        "KoDiceTarget" when !enabled => "주사위 조건을 보여주지 않습니다.",
        "PingDetails" when !enabled => "클릭해도 열지 않습니다.",
        "BattleStatus" when !enabled => "추가 정보를 보여주지 않습니다.",
        "PlayerIndicators" when !enabled => "플레이어 인디케이터를 보여주지 않습니다.",
        "MonsterSkills" when !enabled => "몬스터 스킬 쿨타임을 보여주지 않습니다.",
        "FieldZoom" when !enabled => "휠 줌과 자유 시점을 쓰지 않습니다.",
        "MatchFocus" when !enabled => "창을 가져오지 않습니다.",
        "Diagnostics" when !enabled => "기록하지 않습니다.",
        "SettingsAutoKeep" when !enabled => "설정을 자동으로 보관하지 않습니다.",
        "MuteUnfocused" when !enabled => "소리를 그대로 둡니다.",
        "BackgroundFrameLimit" when !enabled => "프레임을 그대로 둡니다.",
        "InputAttentionSound" when !enabled => "알림음을 내지 않습니다.",
        "WindowRatio" when !enabled => "창 테두리를 끄는 대로\n모양이 바뀝니다.",
        "WindowSize" when !enabled => "게임이 정한 크기로 시작합니다.",
        _ => Help(action).Body
    };

    internal static (string Title, string Body) Help(string action) => action switch
    {
        "Language" => ("언어", "모드 안내 언어를 선택합니다.\n자동은 게임 메뉴 언어를 따릅니다."),
        "Features" => ("모드 기능", "기능별 표시 설정을 변경합니다."),
        "General" => ("일반 설정", "언어·음소거·알림·진단을 설정합니다."),
        "ActionAdvice" => ("행동 추천", "공격·놓아주기, 방어·회피와\n카드 조합을 추천합니다."),
        "KoDiceTarget" => ("KO 주사위 조건", "KO·생존에 필요한 주사위 눈을\n밝게 보여줍니다."),
        "PingDetails" => ("핑 상세 보기", "카드·칩 핑 말풍선을 클릭하면\n원본 이미지와 설명이 열립니다."),
        "GroupHand" => ("손패 묶기", "손패를 기능별로 모아\n클릭하면 펼칩니다."),
        "BattleStatus" => ("전투 상태", "양쪽의 손패 장수·공개 효과와\n반격 가능 여부를 보여줍니다.\n아이콘에 마우스를 올리면 설명이 나옵니다."),
        "ShushuShield" => ("슈슈 쉴드 효과", "슈슈 쉴드가 있는 전투 캐릭터에\n쉴드 효과를 그립니다."),
        "ShushuDefendLock" => ("슈슈 쉴드 방어 잠금", "내가 쉴드를 가진 방어자이면\n방어 버튼과 방어 카드를 잠급니다.\n누르면 그 전투만 풀립니다."),
        "AutoThanks" => ("감사합니다 자동 전송", "게임 기본 감사합니다 추천을\n추천마다 한 번 보냅니다."),
        "AutoThanksDelay" => ("무작위 지연", "자동 전송을 지연 범위 안에서\n무작위로 늦춥니다."),
        // The help box shows the saved range instead (ModText.ThanksRangeHelp); this text is what a search finds.
        "AutoThanksRange" => ("지연 범위", "감사 핑이 뜬 뒤 자동 전송까지\n기다리는 시간의 범위입니다."),
        "SendAllLikes" => ("좋아요 일괄 전송", "확인 버튼 위의 버튼을 누르면\n다른 플레이어 모두에게 좋아요를 보냅니다."),
        "ReceivedLikes" => ("받은 좋아요 표시", "결과 화면 카드마다 받은 좋아요를\n보낸 사람의 캐릭터 아이콘으로 보여줍니다."),
        "PickBuyAll" => ("골라서 일괄 구매", "상점 오른쪽 아래 골라서 구매 버튼으로 고른\n상품을 한 번에 사고, 무료 일괄 수령으로 무료 상품을 받습니다."),
        "RoomCopy" => ("방 ID·비밀번호 복사", "방 ID와 비밀번호 옆 복사 버튼을 누르면\n그 값을 복사합니다."),
        "RememberRoom" => ("방 설정 기억", "방을 만들 때 고른 비밀번호, 맵, 생각 시간,\n난이도, 방 태그를 다음 실행 때 채웁니다."),
        "InviteGuard" => ("초대 후 시작 버튼 잠금", "초대를 보내고 창이 닫힐 때\n마우스가 시작 버튼 위에 있으면\n최대 3초간 클릭을 막습니다.\n마우스를 버튼 밖으로 옮기면\n잠금이 바로 풀립니다."),
        "CharacterRoles" => ("역할 표시", "게임 내부 분류로\n캐릭터 역할을 보여줍니다."),
        "PlayerTab" => ("플레이어 목록 탭", "필드 플레이어 목록 바 아래에\n손패 장수·역할·스킬 쿨타임을 보여줍니다."),
        "PlayerTabHand" => ("손패 장수", "플레이어마다 공개 손패 장수를\n보여줍니다."),
        "PlayerTabRole" => ("역할", "게임 내부 분류로\n캐릭터 역할을 보여줍니다."),
        "PlayerTabSkill" => ("스킬 쿨타임", "액티브 스킬의 남은 턴/전체 턴을\n보여줍니다."),
        "BotMarker" => ("BOT 표시", "연결이 끊긴 플레이어의 바에\nBOT과 연결 끊김 아이콘을 보여줍니다."),
        "PrepSkillInfo" => ("준비 화면 스킬 설명", "준비 화면 초상화에 마우스를 올리면\n스킬·쿨타임·잠재 능력이 나옵니다."),
        "IndicatorFade" => ("줌 아웃 시 불투명도", "줌 아웃할수록 플레이어·몬스터\n인디케이터의 불투명도를 낮춥니다."),
        "IndicatorDisplay" => ("인디케이터 표시 방식", "필드 플레이어·몬스터 인디케이터를\n보여주는 방식입니다."),
        "IndicatorDetails" => ("인디케이터 상세 정보 항상 표시", "몬스터·플레이어의 공격력·방어력·\n추가 이동 거리를 항상 보여줍니다."),
        "DicePin" => ("주사위 화면 고정", "줌·자유 시점에서도 굴린 주사위를\n기본 시점과 같은 위치·크기로 보여줍니다."),
        "CounterSound" => ("소리", "반격 아이콘이 나타날 때\n알림음을 냅니다."),
        "CounterAnimation" => ("애니메이션", "인카운트·전투 반격 아이콘을\n움직여 보여줍니다."),
        "FreeCameraRotation" => ("자유 시점 회전", "자유 시점에서 휠 버튼을 누른 채 끌면\n좌우로 돌리거나 위아래로 기울입니다.\n턴 바의 '회전 시점 초기화'로\n원래 각도로 돌아갑니다."),
        "OldReplays" => ("구버전 리플레이 재생", "버전이 다른 리플레이도 재생합니다.\n지금 게임과 규칙이 달라 도중에\n멈추거나 화면이 틀릴 수 있습니다."),
        "FightPip" => ("전투 PIP", "전투를 작은 창으로 보여줍니다.\n끌어서 옮기고 모서리로 크기를 바꾸며\n누르면 전체 화면이 됩니다.\n전체 화면에서 Esc를 누르면\n작은 창으로 돌아갑니다."),
        // Each row is only the view a match starts that role's fights in: Esc or a click changes it for the rest of the match
        // (user-asked 2026-12-13, so the role name alone did not read as a fixed view).
        "FightPipStart" => ("관전 전투 시작 화면", "경기를 시작할 때 관전 전투를\n보여줄 화면입니다.\n경기 중 Esc나 클릭으로 바꾸면\n그 경기 동안 이어집니다."),
        "FightPipOwnStart" => ("내 전투 시작 화면", "경기를 시작할 때 내가 공격하거나\n방어하는 전투를 보여줄 화면입니다.\n경기 중 Esc나 클릭으로 바꾸면\n그 경기 동안 이어집니다."),
        "FightPipOpacity" => ("PIP 불투명도", "작은 창 안 전투 장면의 불투명도입니다.\n100%는 원래대로 보입니다."),
        "MiniSlimeOpacity" => ("미니 슬라임 불투명도", "루루의 잠재 능력으로 칸 위에 생기는\n미니 슬라임의 불투명도입니다.\n100%는 원래대로 보입니다."),
        "ReplaySaveLimit" => ("리플레이 저장 한도 해제", "리플레이를 개수 제한 없이 저장하고\n사본을 따로 보관합니다.\n게임에서 리플레이를 지워도\n사본은 남습니다.\n사본 위치:\n%LOCALAPPDATA%\\\nBetterAstralParty\\Replays"),
        "ReplayRestore" => ("리플레이 복원", "게임에 없는 리플레이를\n사본에서 모두 복원합니다."),
        "BlacklistLimit" => ("차단 목록 한도 해제", "30명을 넘어도 차단할 수 있습니다.\n추가로 차단한 사람도 채팅이 꺼지고\n방 목록에 차단 표시가 나옵니다."),
        "SkillCheck" => ("이동 전 스킬 확인", "스킬을 쓸 수 있는데 이동을 누르면\n이동하지 않고 스킬 버튼을 강조합니다.\n한 번 더 누르면 이동합니다.\n한 턴에 한 번만 알려줍니다."),
        "ReplayCopiesFolder" => ("사본 폴더 열기", "리플레이 사본이 있는 폴더를\n파일 탐색기로 엽니다.\n%LOCALAPPDATA%\\\nBetterAstralParty\\Replays"),
        "BlacklistFolder" => ("차단 목록 폴더 열기", "추가로 차단한 사람을 저장한 폴더를\n파일 탐색기로 엽니다.\n모드를 제거해도 남습니다.\n%LOCALAPPDATA%\\\nBetterAstralParty\\Blacklist"),
        "PingFocus" => ("Alt+Tab 핑 모드 해제", "Alt+Tab 후 남은 핑 선택 모드를\n핑을 보내지 않고 끕니다."),
        "AirbagStand" => ("에어백 준비 표시", "에어백 칩이 있고 에너지가 6 이상인\n방어자 앞에 에어백을 보여줍니다."),
        "AirbagShow" => ("에어백 발동 연출", "전투에서 에어백이 KO를 막으면\n쓰러지지 않고 하얗게 빛나며\n버티는 모습을 보여줍니다."),
        "FinalDamage" => ("최종 피해", "양쪽 선택이 끝나면\n서버가 정한 피해를 보여줍니다."),
        "SuppressNotices" => ("시작 공지 끄기", "공지가 자동으로 열리지 않습니다."),
        "UpdateNotifications" => ("업데이트 알림 팝업", "새 버전이 나오면 홈 화면 위쪽에\n잠깐 알림을 띄웁니다.\n누르면 변경 내역이 열립니다."),
        "PlayerIndicators" => ("플레이어 인디케이터", "플레이어 이름·HP·공개 효과와\n반격 아이콘을 보여줍니다.\n효과 아이콘을 클릭하면\n설명이 열립니다."),
        "MonsterSkills" => ("몬스터 스킬 쿨타임", "몬스터 이름 옆 시계에\n스킬별 쿨타임을 표시합니다.\n마우스를 올리면\n해당 스킬의 설명이 나옵니다."),
        "IndicatorHeight" => ("인디케이터 높이", "점을 캐릭터 발밑(0%)부터\n원래 위치(100%) 사이로 옮깁니다."),
        "WalkDirection" => ("이동 방향 강조", "플레이어·몬스터 발밑의 이동 방향을\n가려지지 않게 그립니다."),
        "FieldZoom" => ("휠 줌·자유 시점", "휠로 확대·축소하고 드래그로 시점을 옮깁니다.\n턴 바의 '자유 시점 카메라 종료'로\n기본 시점에 돌아갑니다."),
        "MatchFocus" => ("매칭 시 게임 창 띄우기", "PvE 매칭 성사나 방 시작 때\n게임 창을 한 번 앞으로 가져옵니다.\n전체 화면 앱이 앞에 있으면\n알림음만 냅니다."),
        "NameStyle" => ("이름 표기", "본명 또는 이명으로 표시합니다."),
        "Diagnostics" => ("진단 로그", "공개 전투 계산까지 자세히 기록합니다.\n내 PC에만 저장됩니다."),
        "SettingsAutoKeep" => ("자동 보관", "설정을 바꿀 때마다 보관합니다.\n게임 쪽 설정 파일이 없거나 비었을 때만 되살립니다."),
        "SettingsSave" => ("지금 보관", "지금 설정을 보관본으로 남깁니다.\n자동 보관은 이 보관본을 덮어쓰지 않습니다."),
        "SettingsLoad" => ("보관본 불러오기", "남겨 둔 보관본으로 지금 설정을 바꿉니다.\n한 번 더 눌러야 적용됩니다."),
        "SettingsReset" => ("모든 설정 초기화", "모든 설정을 처음 설치한 상태로 되돌립니다.\n한 번 더 눌러야 적용됩니다."),
        "SettingsFolder" => ("보관 폴더 열기", "보관 파일이 있는 폴더를 엽니다.\n다른 PC로 옮길 때 쓰세요."),
        "DiagnosticsOpen" => ("진단 폴더 열기", "진단 ZIP이 저장된 폴더를 엽니다."),
        "DiagnosticsCollect" => ("진단 ZIP 만들기", "진단 로그를 ZIP으로 모읍니다."),
        "IssueReport" or "IssueButton" => ("버그 제보 및 기능 요청", "버그 제보와 기능 요청을 받는\nGitHub 이슈 페이지를 엽니다."),
        "MuteUnfocused" => ("백그라운드 음소거", "게임 소리를 끄고\n돌아오면 다시 켭니다."),
        "InputAttentionSound" => ("알림음", "알림을 보낼 때\nWindows 알림음을 한 번 냅니다."),
        "BackgroundFrameLimit" => ("백그라운드 프레임 제한", "게임 프레임을 30fps로 제한하고\n돌아오면 원래대로 되돌립니다."),
        "PlateRest" => ("인디케이터 갱신 최적화", "인디케이터마다 초당 약 7회,\n하나씩 번갈아 갱신합니다."),
        "PanelSort" => ("UI 렌더링 순서 최적화", "UI 애니메이션 재생 중에도\n초당 20회만 계산합니다."),
        "WindowRatio" => ("창 비율 16:9 고정", "창 테두리를 끌어도\n16:9 비율을 유지합니다."),
        "WindowSize" => ("창 크기 기억", "끌어서 바꾼 창 크기를\n다음 실행 때 되살립니다.\n게임 설정에서 해상도를 바꾸면\n그 크기를 따릅니다."),
        "InputAttention" => ("입력 대기 알림", "게임 창이 비활성 상태일 때\n입력 대기와 경기 종료를 알립니다."),
        "UpdateChannel" => ("업데이트 채널", "선택한 채널의 최신 버전을 확인합니다.\n설치된 채널과 다르면 채널 전환에서 승인합니다."),
        "UpdateSwitch" => ("채널 전환", "선택한 채널의 대상 버전을 확인하고\n설치된 채널을 전환합니다."),
        "Update" => ("업데이트", "지금 할 수 있는 업데이트 작업을 실행합니다."),
        "AutoUpdate" => ("자동 업데이트", "새 버전을 확인하고 받아서 바로 적용합니다.\n다음 실행부터 새 버전을 사용합니다."),
        "UpdateCheck" => ("업데이트 확인", "선택한 채널의 새 버전을 확인합니다."),
        "UpdateDownload" => ("다운로드 페이지", "선택한 채널의 GitHub 릴리즈 목록을 엽니다."),
        "UpdateGet" => ("업데이트 받기", "선택한 채널의 검증된 업데이트를 받습니다.\n비공개 베타만 토큰 인증이 필요합니다."),
        "UpdateApply" => ("업데이트 적용", "받아 둔 업데이트를 적용합니다.\n다음 실행부터 새 버전을 사용합니다."),
        "UpdateCancel" => ("업데이트 취소", "다운로드 또는 적용 대기를 취소합니다."),
        "ZoomSensitivity" => ("줌 감도", "휠 한 칸에 확대·축소되는 양입니다."),
        "ZoomOutLimit" => ("최대 줌 아웃", "휠로 멀어질 수 있는 최대 거리입니다.\n100%는 필드 전체가 보이는 거리입니다."),
        "FreeCameraSpeed" => ("WASD 속도", "WASD로 자유 시점을 움직이는 속도입니다."),
        "IndicatorHideDistance" => ("숨김 거리", "인디케이터가 숨는 줌 아웃 거리입니다.\n값이 작을수록 더 일찍 숨습니다."),
        "IndicatorFadeStrength" => ("줌 아웃 시 불투명도", "가장 흐려졌을 때의 불투명도입니다.\n멀면 숨기기는 숨기 직전에 닿습니다.\n100%는 원래대로, 0%는 보이지 않습니다."),
        "IndicatorFadeDistance" => ("적용 거리", "불투명도가 낮아지기 시작하는\n줌 아웃 거리입니다.\n0%는 줌 아웃하자마자 낮아집니다."),
        "FoldedHandOpacity" => ("접힌 카드 불투명도", "묶여 접힌 카드의 불투명도입니다.\n100%는 원래대로, 0%는 보이지 않습니다."),
        "Scale" => ("표시 크기", "75%부터 150%까지 조절합니다."),
        "Opacity" => ("배경 불투명도", "0%에서도 글자·아이콘·테두리는\n그대로 보입니다."),
        "Close" => ("돌아가기", "설정을 닫고 돌아갑니다.\n변경 사항은 자동 저장됩니다."),
        "EncounterAdvice" => ("인카운트 추천", "인카운트 화면에서 손패 카드까지 계산해\n공격·놓아주기를 추천합니다."),
        "DefenseAdvice" => ("방어·회피 추천", "방어를 추천하고, 회피로 살 확률이\n더 높을 때는 회피를 추천합니다."),
        "CardAdvice" => ("카드 추천", "낼 카드 조합을 추천하고\nKO 확률·피해 변화를 보여줍니다."),
        "CardAdviceAttack" => ("공격할 때", "KO 확률이 가장 높은\n카드 조합을 추천합니다."),
        "CardAdviceDefend" => ("방어할 때", "내 KO 확률이 가장 낮은\n카드 조합을 추천합니다."),
        "ShootingStarShow" => ("슈팅 스타 표시", "놓아줄 때 몬스터에게 주는 피해와\n얻는 스타라이트를 보여줍니다."),
        "KoCardHover" => ("카드 호버 조건", "카드에 마우스를 올리면\n카드 사용 후 조건으로 보여줍니다."),
        "KoSpectator" => ("관전 전투 표시", "다른 사람 전투에서도\n조건을 보여줍니다."),
        "KoShownTarget" => ("표시할 조건", "확정은 보너스와 상관없이 되고,\n최선(KO 가능?)은 잘 나와야 됩니다."),
        "StatusHand" => ("손패 장수", "양쪽의 공개 손패 장수를\n보여줍니다."),
        "StatusEffects" => ("공개 효과 아이콘", "양쪽의 공개 효과를 아이콘으로 보여줍니다.\n아이콘에 마우스를 올리면 설명이 나옵니다."),
        "CounterIcons" => ("반격 아이콘", "인카운트·전투에서 반격 가능 여부를\n아이콘으로 보여줍니다."),
        "ShushuMaster" => ("슈슈 쉴드", "슈슈 쉴드 효과와 방어 잠금을\n사용합니다."),
        "CategoryJump" => ("카테고리 이동", "스크롤바에 마우스를 올리면 카테고리 이름이 모두 보이고,\n점이나 이름을 누르면 그 카테고리로 이동합니다."),
        "Search" => ("설정 검색", "이름·설명·위치 태그에서 찾습니다.\n이름 밖에서 찾은 설정은\n이름 아래에 그 이유가 나옵니다."),
        "SearchClear" => ("검색 지우기", "검색어를 지우고\n전체 목록으로 돌아갑니다."),
        _ => ("기능 안내", "설정 버튼에 마우스를 올리면\n해당 기능을 안내합니다.")
    };

    internal static float FitScale(float width, float height, float windowHeight = Height) =>
        Math.Max(0.1f, Math.Min(1f, Math.Min((width - 48f) / Width, (height - 48f) / windowHeight)));
}
