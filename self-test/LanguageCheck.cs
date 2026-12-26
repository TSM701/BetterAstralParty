using BetterAstralParty;

internal static class LanguageCheck
{
    internal static void Run()
    {
        static void Check(bool valid, string message)
        {
            if (!valid) throw new Exception(message);
        }
        // Auto before the home title is read: the last run's answer, which this run's title then overrules (2026-12-25).
        Check(ModText.HomeKorean == null, "No home title read yet");
        ModText.Remember(true); ModText.Select("Auto"); Check(ModText.Korean && ModText.BoxLanguage == null, "Auto keeps the last run's Korean");
        ModText.Remember(false); ModText.Select("Auto"); Check(!ModText.Korean, "Auto keeps the last run's English");
        ModText.Select("Auto", "이벤트"); ModText.Remember(false); ModText.Select("Auto"); Check(ModText.Korean && ModText.HomeKorean == true, "This run's title overrules the last run's");
        ModText.Select("Auto", "Event"); Check(ModText.HomeKorean == false, "An English title is remembered as English");
        Check(ModText.Text(MenuLayout.Help("MuteUnfocused").Title + ": ON") == "Mute in Background: ON", "Mute label and separator in English");
        var ys = MenuLayout.TickYs(new[] { 0f, 100f, 200f, 210f, 215f }, 215f, 400f);
        Check(ys[0] == 6 && ys[^1] <= 394 && ys.Zip(ys.Skip(1)).All(pair => pair.Second - pair.First >= 16 - 0.001f), "Category dots stay apart and inside the track");
        Check(MenuLayout.JumpTarget(0, 2000, 400) == 0 && MenuLayout.JumpTarget(MenuLayout.Sections.Length - 1, 500, 400) <= 100, "Category jump targets stay inside the scroll range");
        Check(ModText.Text(MenuLayout.Help("CategoryJump").Title) == "Jump to Category", "Category jump help in English");
        // Received Likes' muted note (2026-11-16): the capsule and both cases' rows have English.
        Check(ModText.Text(MutedSenders.Note) == "Likes From This Player Hidden", "Muted note in English");
        foreach (var kind in new[] { MutedSender.Match, MutedSender.Friend })
            foreach (var row in MutedSenders.Rows(kind))
                Check(ModText.Text(row) != row && !ModText.Text(row).Any(c => c is >= '가' and <= '힣'), "Muted note row in English: " + row);
        // Custom Frame Rate's parts in the game's settings window (2026-11-19).
        foreach (var text in new[] { "사용자 정의", "프레임 직접 입력", "30~999 · Enter 적용", "30~999 사이로 입력하세요", "확인" })
            Check(ModText.Text(text) != text && !ModText.Text(text).Any(c => c is >= '가' and <= '힣'), "Custom frame text in English: " + text);
        // The development frame test's capsule (2026-11-20).
        foreach (var text in new[] { ModText.FrameTestStatus(2, 7, "scale50", 8, null), ModText.FrameTestStatus(5, 7, "msaa1", 0, "fight"),
                     ModText.FrameTestEnd("done"), ModText.FrameTestEnd("no diagnostics"), ModText.FrameTestEnd("no field"), ModText.FrameTestEnd("scene changed") })
            Check(!text.Any(c => c is >= '가' and <= '힣') && !text.Contains("scale50", StringComparison.Ordinal) && !text.Contains("scene changed:", StringComparison.Ordinal),
                "Frame test capsule in English: " + text);
        var dots = MenuLayout.TickYs(new[] { 0f, 10f, 20f, 300f, 890f, 900f, 905f }, 905f, 400f);
        var sides = MenuLayout.BubbleSides(dots);
        Check(new[] { false, true }.All(side =>
            {
                var ys = dots.Where((_, i) => sides[i] == side).ToArray();
                return ys.Zip(ys.Skip(1)).All(pair => pair.Second - pair.First >= MenuLayout.BubbleHeight);
            }) && !sides[0] && !sides[3] && sides[1] && sides.Count(left => left) >= 2, "Crowded category bubbles alternate sides and never overlap");
        Check(!MenuLayout.BubbleSides(new[] { 6f, 60f, 120f, 394f }).Any(left => left), "Spread category bubbles all sit right of the track");
        Check(MenuLayout.Parent("ShootingStarShow") == "ActionAdvice" && MenuLayout.Parent("ShushuShield") == "ShushuMaster"
            && MenuLayout.Parent("CounterSound") == "BattleStatus" && MenuLayout.Parent("ZoomSensitivity") == "FieldZoom"
            && MenuLayout.Parent("FreeCameraSpeed") == "FieldZoom", "Feature switches sit under their master switch");
        Check(MenuLayout.SubParent("CounterAnimation") == "CounterIcons" && MenuLayout.SubParent("CounterSound") == "CounterIcons"
            && MenuLayout.Head("CounterIcons") && MenuLayout.ToggleHeightFor("CounterSound") == MenuLayout.ChipHeight
            && MenuLayout.ChipColumn("CounterAnimation") == 0 && MenuLayout.ChipColumn("CounterSound") == 1
            && MenuLayout.SettingY("CounterSound") == MenuLayout.SettingY("CounterAnimation")
            && MenuLayout.SettingY("CounterAnimation") == MenuLayout.SettingY("CounterIcons") + MenuLayout.ChildHeight + MenuLayout.LinesTop
            && MenuLayout.RowBox("CounterSound").X + MenuLayout.ToggleWidth("CounterSound") == MenuLayout.ChildX + MenuLayout.ChildWidth - 14
            && MenuLayout.HeadHeight("CounterIcons") == MenuLayout.ChildHeight + MenuLayout.LinesTop + MenuLayout.LineHeight + MenuLayout.LinesBottom
            && MenuLayout.HeadHeight("IndicatorFade") == MenuLayout.ChildHeight + MenuLayout.LinesTop + 2 * MenuLayout.LineHeight + MenuLayout.LinesBottom
            && MenuLayout.SettingY("IndicatorFadeDistance") == MenuLayout.SettingY("IndicatorFadeStrength") + MenuLayout.LineHeight
            && MenuLayout.SettingY("IndicatorDetails") == MenuLayout.SettingY("IndicatorFade") + MenuLayout.HeadHeight("IndicatorFade") + MenuLayout.TrayPad + MenuLayout.RowGap,
            "Counter animation and sound are two chips on one line inside Counterattack Icons' row; each tuning slider is a line of its own (Opacity When Zoomed Out has two since 2026-11-20)");
        Check(MenuLayout.Parent("PlayerTabHand") == "PlayerTab" && MenuLayout.Parent("PlayerTabRole") == "PlayerTab" && MenuLayout.Parent("PlayerTabSkill") == "PlayerTab" && MenuLayout.Parent("PlayerTab") == null,
            "Player list tab parts sit under their master switch");
        Check(ModText.Text(MenuLayout.Help("ActionAdvice").Title + ": OFF") == "Action Advice: OFF", "Toggle separator in English");
        var checkedAt = new DateTimeOffset(2026, 11, 1, 8, 53, 0, TimeSpan.Zero);
        var stalePills = ModText.CheckPills(new ReleaseUpdateResult(ReleaseUpdateStatus.Stale, null, checkedAt, ReleaseUpdateStatus.RateLimited), checkedAt.AddMinutes(2));
        var freshPills = ModText.CheckPills(new ReleaseUpdateResult(ReleaseUpdateStatus.UpToDate, null, checkedAt), checkedAt.AddMinutes(2));
        Check(stalePills.First.StartsWith("Rate", StringComparison.Ordinal) && stalePills.Second!.Contains(" as of ", StringComparison.Ordinal) && freshPills.Second!.StartsWith("checked ", StringComparison.Ordinal)
            && ModText.CapsuleLabel(true, false, false) == "Check Again" && ModText.CapsuleLabel(false, true, false) == "Switch" && ModText.CapsuleLabel(false, false, true) == "Waiting"
            && MenuLayout.SettingY("AutoUpdate") - MenuLayout.SettingY("Update") == MenuLayout.UpdateHeight + MenuLayout.RowGap,
            "Update row names a failed recheck with the result it still shows, and the next row starts below its full height");
        ModText.Select("한국어");
        Check(ModText.Text(MenuLayout.Help("MuteUnfocused").Title + ": ON") == "백그라운드 음소거: ON", "Mute label and separator in Korean");
        ModText.Select("Auto", "Event");
        Check(MenuLayout.HelpScrollOffset(10, 0, 26) == 0, "Short help must stay still");
        Check(MenuLayout.HelpScrollOffset(1.5f, 52, 26) == 0, "Help initial reading pause");
        Check(MenuLayout.HelpScrollOffset(3.5f, 52, 26) == 26, "Help moves one line in two seconds");
        Check(MenuLayout.HelpScrollOffset(7, 52, 26) == 52, "Help bottom reading pause");
        Check(MenuLayout.HelpScrollOffset(7.5f, 52, 26) == 52, "Help starts return without jumping");
        Check(MenuLayout.HelpScrollOffset(9.5f, 52, 26) == 26, "Help returns at the same speed");
        Check(MenuLayout.HelpScrollOffset(11.5f, 52, 26) == 0, "Help finishes return at loop boundary");
        Check(MenuLayout.HelpScrollOffset(12.5f, 52, 26) == 0, "Help top reading pause repeats");
        for (var t = 0f; t < 24f; t += 0.01f)
        {
            var current = MenuLayout.HelpScrollOffset(t, 52, 26);
            var next = MenuLayout.HelpScrollOffset(t + 0.01f, 52, 26);
            Check(current is >= 0 and <= 52 && Math.Abs(next - current) < 0.14f,
                "Help remains bounded and continuous at reversals and loop boundary");
        }
        Check(MenuLayout.HelpScrollOffset(0, 52, 26) == 0, "New hover reset");
        Check(MenuLayout.HelpScrollOffset(3.5f, 104, 52) == 52, "Help speed follows font size");
        Check(!ModText.Korean && ModText.Text("모드 설정") == "Mod Settings", "Unpatched Auto");
        ModText.Select("Auto", "이벤트");
        Check(ModText.Korean, "Patched Auto");
        ModText.Select("English", "이벤트");
        Check(!ModText.Korean, "Manual English overrides patch");
        ModText.Select("한국어", "Event");
        Check(ModText.Korean, "Manual Korean without patch");
        ModText.Select("invalid", "活动");
        Check(ModText.Mode == "Auto" && !ModText.Korean, "Unknown modes/locales safely use English");
        ModText.Select("Auto", "이벤트");
        ModText.Select("Auto");
        Check(ModText.Korean, "Missing sample must not flip auto language");
        ModText.Select("English");
        Check(ModText.Text("KO 주사위 조건") == "KO Dice Target", "KO title matches its setting");
        // Every word the KO view and the own choice's capsules can say; their widths are drawn from the words, so none may stay Korean.
        foreach (var (word, english) in new[] { ("KO", "KO"), ("KO 가능", "Can KO"), ("KO 가능?", "Can KO?"), ("KO!", "KO!"), ("확정 KO", "Sure KO"), ("KO 불가", "No KO"), ("KO 실패", "Missed KO"),
            ("생존 가능", "Can Survive"), ("생존 가능?", "Can Survive?"), ("생존!", "Survived!"), ("계산 불가", "Unknown"), ("내 KO", "KO Risk"), ("피해", "DMG"), ("또는", "or") })
            Check(ModText.Text(word) == english, "Battle word in English: " + word + " -> " + ModText.Text(word));
        ModText.Select("한국어");
        Check(ModText.Text("KO 주사위 조건") == "KO 주사위 조건"
            && ModText.Text("KO 불가") == "KO 불가", "Condition status in Korean");
        ModText.Select("English");
        foreach (var action in new[] { "", "ActionAdvice", "KoDiceTarget", "PingDetails", "BattleStatus", "ShushuShield", "PlayerIndicators",
            "NameStyle", "Diagnostics", "MuteUnfocused", "InputAttentionSound", "WindowRatio", "WindowSize", "BackgroundFrameLimit", "PlateRest", "PanelSort", "FieldZoom", "MatchFocus", "Scale", "Opacity", "IndicatorFadeStrength", "IndicatorFadeDistance", "FoldedHandOpacity", "FightPipOpacity", "MiniSlimeOpacity", "FreeCameraSpeed", "Close", "Language", "General", "Features",
            "UpdateChannel", "UpdateCheck", "UpdateDownload", "FightPip", "FightPipStart", "FightPipOwnStart", "ShushuDefendLock" })
        {
            var (title, body) = MenuLayout.Help(action);
            var localized = ModText.Text(title + "\n" + body);
            Check(!localized.Any(c => c is >= '가' and <= '힣'), "Untranslated help: " + action);
        }
        Check(AdviceText.Quick("예상 피해 1~6\nKO 20%").Contains("Damage"), "Quick advice localization");
        Check(BattleStatusLayout.Counters(2, 3, false).Contains("Turns left"), "Effect counters localization");
        Check(MenuLayout.GeneralControl("Language") && !MenuLayout.GeneralControl("PlayerIndicators"), "Tab membership");
        Check(MenuLayout.GeneralControl("MatchFocus") && !MenuLayout.GeneralControl("FieldZoom")
            && !MenuLayout.FixedControl("MatchFocus") && !MenuLayout.FixedControl("FieldZoom"), "Focus is General; wheel zoom is Features");
        foreach (var (action, korean, english) in new[] {
            ("MatchFocus", "매칭 시 게임 창 띄우기", "Bring Game to Front on Match"),
            ("FieldZoom", "휠 줌·자유 시점", "Wheel Zoom and Free Camera"),
            ("PlayerIndicators", "플레이어 인디케이터", "Player Indicators") })
        {
            Check(MenuLayout.Options(action).Length == 0, "New preference remains binary: " + action);
            foreach (var enabled in new[] { false, true })
            {
                var state = enabled ? "ON" : "OFF";
                var help = MenuLayout.StateHelp(action, enabled, "");
                ModText.Select("한국어");
                Check(ModText.Text(MenuLayout.Help(action).Title + ": " + state) == korean + ": " + state,
                    "New setting Korean title/state: " + action);
                Check(ModText.Text(help) == help && help.Any(c => c is >= '가' and <= '힣'), "New setting Korean current-state help: " + action);
                ModText.Select("English");
                Check(ModText.Text(MenuLayout.Help(action).Title + ": " + state) == english + ": " + state,
                    "New setting English title/state: " + action);
                Check(ModText.Text(help) != help && !ModText.Text(help).Any(c => c is >= '가' and <= '힣'),
                    "New setting English current-state help: " + action);
            }
        }
        Check(MenuLayout.StateHelp("MatchFocus", true, "").Contains("PvE"), "Focus help retains the PvE scope");
        Check(MenuLayout.StateHelp("FieldZoom", true, "").Contains("휠")
            && MenuLayout.StateHelp("FieldZoom", true, "").Contains("자유 시점"), "Camera help covers zoom and free movement");
        Check(MenuLayout.StateHelp("PlayerIndicators", true, "").Contains("HP")
            && MenuLayout.StateHelp("PlayerIndicators", true, "").Contains("공개 효과")
            && MenuLayout.StateHelp("PlayerIndicators", true, "").Contains("클릭"), "Player indicator help retains public information and detail access");
        Check(CardAdvisor.Parse("ATK +1~6.\n(Only for attacker)", 2) == new CardBonus(true, 1, 6, 2), "English ATK");
        Check(CardAdvisor.Parse("DEF +2\n(Only for defender)", 1) == new CardBonus(false, 2, 2, 1), "English DEF");
        foreach (var text in new[] { "ATK +2 (Only for defender)", "ATK +2 and draw a card", "DEF +9~2", "ATK +999" })
            Check(CardAdvisor.Parse(text, 1) == null, "Unsafe English card: " + text);
        ModText.Select("한국어"); // Existing calculation/presentation regression tests retain their baseline.
        var booleanActions = new[] { "ActionAdvice", "KoDiceTarget", "PingDetails", "BattleStatus", "ShushuShield", "ShushuDefendLock",
            "PlayerIndicators", "FieldZoom", "MatchFocus", "Diagnostics", "MuteUnfocused", "AutoThanks", "AutoThanksDelay", "SendAllLikes", "ReceivedLikes", "PickBuyAll", "CharacterRoles", "PrepSkillInfo",
            "IndicatorFade", "DicePin", "CounterSound", "CounterAnimation", "PingFocus", "FinalDamage", "AirbagStand", "AirbagShow", "SuppressNotices", "UpdateNotifications", "EncounterAdvice", "DefenseAdvice", "CardAdvice", "ShootingStarShow", "KoCardHover", "KoSpectator", "StatusHand", "StatusEffects", "CounterIcons", "ShushuMaster", "PlayerTab", "PlayerTabHand", "PlayerTabRole", "PlayerTabSkill", "OldReplays", "FreeCameraRotation", "FightPip", "ReplaySaveLimit", "IndicatorDetails", "InputAttentionSound", "WindowRatio", "WindowSize", "BackgroundFrameLimit", "BotMarker", "RoomCopy", "RememberRoom", "BlacklistLimit", "SkillCheck" };
        var padding = new[] { "이 기능을 끕니다", "다른 설정", "별도", "independent", "other settings" };
        foreach (var action in booleanActions)
        {
            Check(MenuLayout.Options(action).Length == 0, "Boolean preference remains a toggle: " + action);
            foreach (var language in new[] { "한국어", "English" })
            {
                ModText.Select(language);
                var title = ModText.Text(MenuLayout.Help(action).Title);
                var bodies = new[] { false, true }.Select(enabled => ModText.Text(MenuLayout.StateHelp(action, enabled, ""))).ToArray();
                Check(!string.IsNullOrWhiteSpace(title) && bodies.All(body => !string.IsNullOrWhiteSpace(body))
                    && bodies[0] != bodies[1], "Nonempty distinct current-state help: " + language + "/" + action);
                foreach (var body in bodies)
                    Check(!padding.Any(phrase => body.Contains(phrase, StringComparison.OrdinalIgnoreCase)), "No generic state-help padding: " + language + "/" + action);
                Check(language == "한국어" ? bodies.All(body => body.Any(c => c is >= '가' and <= '힣'))
                    : !title.Any(c => c is >= '가' and <= '힣') && bodies.All(body => !body.Any(c => c is >= '가' and <= '힣')),
                    "Boolean title and state help translated: " + language + "/" + action);
            }
        }
        var sections = MenuLayout.Sections;
        Check(sections.Any(section => section.General) && sections.Any(section => !section.General)
            && sections.Select(section => section.Title).Distinct().Count() == sections.Length, "Both settings tabs have distinct category titles");
        var categoryActions = sections.SelectMany(section => section.Actions).ToArray();
        // Every settings row in English, not a hand-kept list: 숨김 거리 and its help stayed Korean (user-reported 2026-11-22).
        var languageMode = ModText.Mode;
        ModText.Select("English");
        var untranslated = new List<string>();
        // The help box wraps by itself: a line break inside a sentence leaves one or two words on a line (user-reported 2026-12-20).
        var broken = new List<string>();
        foreach (var action in categoryActions)
        {
            var (helpTitle, helpBody) = MenuLayout.Help(action);
            var texts = new List<string> { helpTitle, helpBody, MenuLayout.StateHelp(action, true, ""), MenuLayout.StateHelp(action, false, "") };
            if (MenuLayout.IsSlider(action)) texts.Add(MenuLayout.SliderLabel(action));
            if (action != "Language") // Language names show in their own language.
                foreach (var option in MenuLayout.Options(action))
                    texts.Add(MenuLayout.OptionLabel(action, option));
            foreach (var option in MenuLayout.Options(action)) texts.Add(MenuLayout.OptionHelp(action, option));
            foreach (var text in texts)
            {
                if (ModText.Text(text).Any(c => c is >= '가' and <= '힣')) untranslated.Add(action + " / " + text.Replace("\n", " "));
                if (System.Text.RegularExpressions.Regex.IsMatch(ModText.Text(text), @"(?<![.!?:;\\])\n(?!%)")) broken.Add(action + " / " + ModText.Text(text).Replace("\n", "|"));
            }
        }
        ModText.Select(languageMode);
        Check(untranslated.Count == 0, "Untranslated settings text: " + string.Join(" | ", untranslated));
        Check(broken.Count == 0, "English settings text broken inside a sentence: " + string.Join(" / ", broken));
        Check(sections.Single(section => section.Title == "손패·카드").Actions.SequenceEqual(new[] { "GroupHand", "FoldedHandOpacity", "PingDetails" })
            && sections.Single(section => section.Title == "캐릭터").Actions.SequenceEqual(new[] { "NameStyle", "CharacterRoles", "PrepSkillInfo", "PlayerTab", "PlayerTabHand", "PlayerTabRole", "PlayerTabSkill", "BotMarker" })
            && !categoryActions.Contains("CardTargetButtons"), "Cards and characters are separate; target button priority is always applied");
        Check(MenuLayout.SectionBandX + MenuLayout.SectionBandWidth <= 490 && MenuLayout.SectionBandHeight < MenuLayout.SectionHeight, "Category band stays inside the switch column and header row");
        foreach (var action in categoryActions)
        {
            if (MenuLayout.Parent(action) is { } parent)
                Check(categoryActions.Contains(parent) && MenuLayout.Parent(parent) == null && MenuLayout.RowBox(action).X >= MenuLayout.ChildX
                    && MenuLayout.RowBox(action).X + MenuLayout.ToggleWidth(action) <= MenuLayout.ChildX + MenuLayout.ChildWidth
                    && MenuLayout.ChildX + MenuLayout.ChildWidth - MenuLayout.TrayX - MenuLayout.TrayWidth == MenuLayout.TrayX - MenuLayout.ChildX,
                    "Dependent option sits indented under a top-level parent, inside the tray's even margins: " + action);
            if (MenuLayout.Subtitle(action) is not { } subtitle) continue;
            ModText.Select("English");
            var english = ModText.Text(subtitle);
            Check(english != subtitle && !english.Any(c => c is >= '가' and <= '힣'), "Subtitle translated: " + action);
            ModText.Select("한국어");
        }
        Check(categoryActions.Distinct().Count() == categoryActions.Length && booleanActions.All(categoryActions.Contains), "Every boolean preference belongs to exactly one category");
        foreach (var section in sections)
        foreach (var language in new[] { "한국어", "English" })
        {
            ModText.Select(language);
            var title = ModText.Text(section.Title);
            Check(!string.IsNullOrWhiteSpace(title) && (language == "한국어" ? title == section.Title
                : title != section.Title && !title.Any(c => c is >= '가' and <= '힣')), "Category title translation: " + language + "/" + section.Title);
        }
        ModText.Select("English");
        foreach (var action in new[] { "Language", "InputAttention", "GroupHand", "UpdateChannel", "WalkDirection", "NameStyle", "FightPipStart", "FightPipOwnStart", "IndicatorDisplay", "KoShownTarget", "CardAdviceAttack", "CardAdviceDefend" })
        {
            var modes = action == "Language" ? new[] { "Auto", "한국어", "English" }
                : action == "NameStyle" ? new[] { "Real", "Title" }
                : action is "FightPipStart" or "FightPipOwnStart" ? new[] { "Small", "Full" }
                : action == "KoShownTarget" ? new[] { "Sure", "Best" }
                : action is "CardAdviceAttack" or "CardAdviceDefend" ? new[] { "Best", "Save", "Both" }
                : action == "InputAttention" ? new[] { "Off", "Windows", "Taskbar" }
                : action == "WalkDirection" ? new[] { "Off", "Arrows", "Circles" }
                : action == "IndicatorDisplay" ? new[] { "Native", "HideFar" }
                : action == "UpdateChannel" ? new[] { "Stable", "PreRelease", "Beta" } : new[] { "Native", "Click" };
            var bodies = modes.Select(mode => MenuLayout.OptionHelp(action, mode)).ToArray();
            Check(bodies.Distinct().Count() == modes.Length, "Separate descriptions for every mode: " + action);
            foreach (var body in bodies)
                Check(!string.IsNullOrWhiteSpace(body) && !ModText.Text(body).Any(c => c is >= '가' and <= '힣')
                    && !padding.Any(phrase => ModText.Text(body).Contains(phrase, StringComparison.OrdinalIgnoreCase)), "Specific translated mode help: " + action);
        }
        foreach (var action in new[] { "Language", "GroupHand", "InputAttention", "WalkDirection", "NameStyle", "FightPipStart", "FightPipOwnStart", "IndicatorDisplay", "KoShownTarget", "CardAdviceAttack", "CardAdviceDefend" })
        {
            var options = MenuLayout.Options(action);
            var count = action is "GroupHand" or "NameStyle" or "FightPipStart" or "FightPipOwnStart" or "IndicatorDisplay" or "KoShownTarget" ? 2 : 3; // Hover expansion removed and Name Style a dropdown, 2026-11-15.
            Check(options.Length == count && options.Distinct().Count() == count, "Explicit choices: " + action);
            foreach (var option in options)
                Check(action == "Language" && option == "한국어"
                    || !ModText.Text(MenuLayout.OptionLabel(action, option)).Any(c => c is >= '가' and <= '힣'), "Choice translation");
        }
        Check(MenuLayout.Options("ActionAdvice").Length == 0, "Binary settings remain toggles");
        Check(MenuLayout.Options("NameStyle").SequenceEqual(new[] { "Real", "Title" }), "Name Style dropdown order");
        // Two choices open a dropdown too: Group Hand's did not open once Hover left it (2026.11.2-dev.3).
        Check(new[] { "Language", "NameStyle", "GroupHand", "WalkDirection", "InputAttention", "UpdateChannel", "AutoUpdate", "IndicatorDisplay" }.All(MenuLayout.IsDropdown)
            && !MenuLayout.IsDropdown("ActionAdvice"), "Every row with choices opens its dropdown");
        Check(MenuLayout.Options("GroupHand").SequenceEqual(new[] { "Native", "Click" }), "Hand dropdown order");
        Check(MenuLayout.DropdownY(125, 60, 180) == 189, "Dropdown below");
        Check(MenuLayout.DropdownY(648, 60, 180) == 464, "Dropdown above footer");
        Check(MenuLayout.DropdownY(220, 60, 180, 450) == 36, "Dropdown follows actual footer boundary");
        foreach (var action in new[] { "Language", "NameStyle", "GroupHand", "InputAttention", "WalkDirection", "FightPipStart", "FightPipOwnStart", "IndicatorDisplay", "KoShownTarget", "CardAdviceAttack", "CardAdviceDefend" })
        foreach (var option in MenuLayout.Options(action))
        {
            Check(MenuLayout.OptionHelp(action, option) == MenuLayout.StateHelp(action,
                option is not ("Native" or "Off"), option), "Preview is selected-value help: " + option);
            Check(!ModText.Text(MenuLayout.OptionHelp(action, option)).Any(c => c is >= '가' and <= '힣'),
                "Preview description localization");
        }
        Check(MenuLayout.OptionHelp("GroupHand", "Native").Contains("기본 배치"), "Native preview ignores active grouped mode");
        Check(MenuLayout.OptionHelp("InputAttention", "Off").Contains("알리지 않습니다"), "Off alert preview");
        // Move Direction Highlight (2026-11-06): Off, Arrows Only, Circles and Arrows; an unknown saved value is Arrows.
        Check(MenuLayout.Options("WalkDirection").SequenceEqual(new[] { "Off", "Arrows", "Circles" })
            && MenuLayout.WalkDirectionMode("Circles") == "Circles" && MenuLayout.WalkDirectionMode("Off") == "Off" && MenuLayout.WalkDirectionMode("x") == "Arrows" && MenuLayout.WalkDirectionMode(null) == "Arrows"
            && MenuLayout.OptionLabel("WalkDirection", "Arrows") == "화살표만" && MenuLayout.OptionLabel("WalkDirection", "Circles") == "원과 화살표"
            && MenuLayout.OptionHelp("WalkDirection", "Circles").Contains("점선") && !MenuLayout.OptionHelp("WalkDirection", "Arrows").Contains("점선"),
            "Move direction choices, labels and help");
        // Indicator Display (2026-11-20): Hide When Far became one of its choices; an unknown saved value, the archived capsule
        // choices included, is Hide When Far, and the hide distance sits under it, acting only there.
        Check(MenuLayout.Options("IndicatorDisplay").SequenceEqual(new[] { "Native", "HideFar" })
            && MenuLayout.IndicatorDisplayMode("CapsuleFar") == "HideFar" && MenuLayout.IndicatorDisplayMode("x") == "HideFar" && MenuLayout.IndicatorDisplayMode(null) == "HideFar" && MenuLayout.IndicatorDisplayMode("Native") == "Native"
            && MenuLayout.UsesDistance("HideFar") && !MenuLayout.UsesDistance("Native")
            && MenuLayout.OptionLabel("IndicatorDisplay", "Native") == "기본" && MenuLayout.OptionLabel("IndicatorDisplay", "HideFar") == "멀면 숨기기"
            && MenuLayout.Parent("IndicatorHideDistance") == "IndicatorDisplay" && MenuLayout.Parent("IndicatorDisplay") == null
            && MenuLayout.Parent("IndicatorFade") == "IndicatorDisplay" && MenuLayout.SubParent("IndicatorFadeDistance") == "IndicatorFade"
            && MenuLayout.Parent("DicePin") == "FieldZoom"
            && !MenuLayout.OptionHelp("IndicatorDisplay", "HideFar").Contains("캡슐") && MenuLayout.SliderLabel("IndicatorHideDistance") == "숨김 거리",
            "Indicator display choices, labels, help and distance");
        Check(!MenuLayout.OptionHelp("NameStyle", "Real").Contains("이명")
            && !MenuLayout.OptionHelp("NameStyle", "Title").Contains("본명"), "Names help must not describe the other choice");
        Check(MenuLayout.OptionLabel("NameStyle", "Real") == "본명" && MenuLayout.OptionLabel("NameStyle", "Title") == "이명", "Name Style choice labels");
        // The KO dice target's shown condition (issue #21, 2026-12-05): in its tray; the row's help says what the two kinds are.
        Check(MenuLayout.Options("KoShownTarget").SequenceEqual(new[] { "Sure", "Best" }) && MenuLayout.IsDropdown("KoShownTarget") && MenuLayout.Parent("KoShownTarget") == "KoDiceTarget"
            && MenuLayout.OptionLabel("KoShownTarget", "Sure") == "확정 우선" && MenuLayout.OptionLabel("KoShownTarget", "Best") == "최선"
            && MenuLayout.StateHelp("KoShownTarget", true, "").Contains("확정은 ") && MenuLayout.StateHelp("KoShownTarget", true, "").Contains("최선(KO 가능?)은 "), "KO shown target choices, place and help");
        // Card Advice's kinds, chosen apart for attacking and defending (2026-12-23): two lines inside its row, each a choice over the
        // whole line, equal choices whose help tells of their own side only.
        foreach (var (action, name, own) in new[] { ("CardAdviceAttack", "공격할 때", false), ("CardAdviceDefend", "방어할 때", true) })
        {
            Check(MenuLayout.Options(action).SequenceEqual(new[] { "Best", "Save", "Both" }) && MenuLayout.Options(action).All(option => CardPlanner.Aim(option).ToString() == option)
                && MenuLayout.Options(action).Select(option => MenuLayout.OptionLabel(action, option)).SequenceEqual(new[] { "확률 우선", "카드 아끼기", "둘 다 표시" })
                && MenuLayout.Help(action).Title == name && MenuLayout.SubParent(action) == "CardAdvice" && MenuLayout.Parent(action) == "ActionAdvice" && MenuLayout.ToggleHeightFor(action) == MenuLayout.ChipHeight
                && MenuLayout.RowBox(action).X == MenuLayout.ChipX && MenuLayout.RowBox(action).X + MenuLayout.ToggleWidth(action) == MenuLayout.ChildX + MenuLayout.ChildWidth - 14, "Card Advice choices, names and place: " + action);
            Check(new[] { "Best", "Save" }.All(option => MenuLayout.OptionHelp(action, option).Contains("내 KO") == own) && MenuLayout.OptionHelp(action, "Both").Contains("실선") && MenuLayout.OptionHelp(action, "Both").Contains("점선"), "Card Advice help tells of its own side: " + action);
        }
        Check(MenuLayout.Head("CardAdvice") && MenuLayout.SettingY("CardAdviceAttack") == MenuLayout.SettingY("CardAdvice") + MenuLayout.ChildHeight + MenuLayout.LinesTop
            && MenuLayout.SettingY("CardAdviceDefend") == MenuLayout.SettingY("CardAdviceAttack") + MenuLayout.LineHeight
            && MenuLayout.HeadHeight("CardAdvice") == MenuLayout.ChildHeight + MenuLayout.LinesTop + 2 * MenuLayout.LineHeight + MenuLayout.LinesBottom
            && MenuLayout.SettingY("ShootingStarShow") == MenuLayout.SettingY("CardAdvice") + MenuLayout.HeadHeight("CardAdvice") + MenuLayout.RowGap, "Card Advice's choices are two lines of its row");
        foreach (var language in new[] { "한국어", "English" })
        {
            ModText.Select(language);
            var groups = Enumerable.Range(0, 4).Select(ModText.CardGroup).ToArray();
            Check(groups.Distinct().Count() == 4 && groups.All(group => group.Length > 0 && group.Any(c => c is >= '가' and <= '힣') == (language == "한국어")), "Card Advice picture words: " + language);
        }
        ModText.Select("English");
        // Fight PiP's start view (2026-11-17; full screen by default since 2026-11-18): in the PiP's tray, and its help names
        // only its own view.
        Check(MenuLayout.Options("FightPipStart").SequenceEqual(new[] { "Small", "Full" }) && MenuLayout.Parent("FightPipStart") == "FightPip"
            && MenuLayout.OptionLabel("FightPipStart", "Small") == "작은 창" && MenuLayout.OptionLabel("FightPipStart", "Full") == "전체 화면"
            && !MenuLayout.OptionHelp("FightPipStart", "Small").Contains("전체") && !MenuLayout.OptionHelp("FightPipStart", "Full").Contains("작은"),
            "Fight PiP start view choices, place and help");
        // Watched and own fights each have a start view (user-decided 2026-12-13), named as the view a match starts them in,
        // since a click or Esc changes it for the rest of the match.
        Check(MenuLayout.Options("FightPipOwnStart").SequenceEqual(new[] { "Small", "Full" }) && MenuLayout.Parent("FightPipOwnStart") == "FightPip"
            && MenuLayout.Help("FightPipStart").Title == "관전 전투 시작 화면" && MenuLayout.Help("FightPipOwnStart").Title == "내 전투 시작 화면"
            && MenuLayout.OptionHelp("FightPipOwnStart", "Small").Contains("내 전투") && !MenuLayout.OptionHelp("FightPipOwnStart", "Full").Contains("작은"),
            "Own-fight start view choices, place and help");
        Check(!MenuLayout.Help("EncounterAdvice").Body.Contains("KO·생존")
            && MenuLayout.StateHelp("KoDiceTarget", true, "").Contains("KO")
            && MenuLayout.StateHelp("KoDiceTarget", true, "").Contains("생존")
            && MenuLayout.Options("KoDiceTarget").Length == 0, "Separate binary indicator help");
        foreach (var mode in MenuLayout.Options("AutoUpdate"))
        {
            var (check, download, apply) = MenuLayout.AutoUpdateValues(mode);
            Check(MenuLayout.AutoUpdateMode(check, download, apply) == mode, "Automatic update step round-trips: " + mode);
        }
        Check(MenuLayout.AutoUpdateMode(false, true, true) == "Custom" && MenuLayout.OptionLabel("AutoUpdate", "Custom") == "사용자 지정", "Saved combinations outside the steps stay visible as Custom");
        Check(MenuLayout.ScrollFromMarker(MenuLayout.SettingsY, 390, 1000, 100) == 0 && MenuLayout.ScrollFromMarker(MenuLayout.SettingsY + 290, 390, 1000, 100) == 610            && MenuLayout.ScrollFromMarker(MenuLayout.SettingsY + 999, 390, 1000, 100) == 610 && MenuLayout.ScrollFromMarker(MenuLayout.SettingsY + 50, 390, 300, 100) == 0
            && MenuLayout.ScrollFromMarker(110 + 290, 390, 1000, 100, 110) == 610, "Dragged scroll marker maps to the clamped list position, from its own track top");
        var backupRoot = Path.Combine(Path.GetTempPath(), "bap-settings-backup-" + Guid.NewGuid().ToString("N"));
        try
        {
            var folder = Path.Combine(backupRoot, "keep"); var config = Path.Combine(backupRoot, "game", "mod.cfg");
            Check(!SettingsBackup.RestoreIfMissing(config, folder) && !File.Exists(config), "Nothing to restore leaves the game folder untouched");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, SettingsBackup.SavedName), "saved");
            Check(SettingsBackup.RestoreIfMissing(config, folder) && File.ReadAllText(config) == "saved", "Saved copy restores a missing settings file");
            File.WriteAllText(Path.Combine(folder, SettingsBackup.AutoName), "auto");
            File.WriteAllText(config, "current");
            Check(!SettingsBackup.RestoreIfMissing(config, folder) && File.ReadAllText(config) == "current", "An existing settings file is never overwritten");
            File.Delete(config);
            Check(SettingsBackup.RestoreIfMissing(config, folder) && File.ReadAllText(config) == "auto", "The newest automatic copy wins over the saved one");
            File.Delete(config); File.SetLastWriteTimeUtc(Path.Combine(folder, SettingsBackup.SavedName), DateTime.UtcNow.AddMinutes(5));
            Check(SettingsBackup.RestoreIfMissing(config, folder) && File.ReadAllText(config) == "saved", "A newer manual copy wins over an older automatic one");
            foreach (var blank in new[] { "", "    " })
            {
                File.WriteAllText(config, blank);
                Check(SettingsBackup.RestoreIfMissing(config, folder) && File.ReadAllText(config) == "saved", "A settings file emptied by a power cut is restored");
            }
            File.WriteAllText(Path.Combine(folder, SettingsBackup.SavedName), "  "); File.SetLastWriteTimeUtc(Path.Combine(folder, SettingsBackup.SavedName), DateTime.UtcNow.AddMinutes(5)); File.Delete(config);
            Check(SettingsBackup.RestoreIfMissing(config, folder) && File.ReadAllText(config) == "auto", "An emptied copy is not restored over a good one");
            File.WriteAllText(config, "auto");
            SettingsBackup.Copy(config, Path.Combine(folder, SettingsBackup.SavedName));
            Check(File.ReadAllText(Path.Combine(folder, SettingsBackup.SavedName)) == "auto" && !File.Exists(Path.Combine(folder, SettingsBackup.SavedName) + ".tmp"), "Manual save replaces the saved copy without leftovers");
            SettingsBackup.MarkChanged(1000);
            Check(!SettingsBackup.AutoDue(1500) && SettingsBackup.AutoDue(2000) && !SettingsBackup.AutoDue(3000), "Automatic copy waits for changes to settle and writes once");
        }
        finally { try { Directory.Delete(backupRoot, true); } catch { } }
        Check(MenuLayout.Parent("UpdateAuth") == "UpdateChannel" && MenuLayout.Sections[^1].Actions[^1] == "UpdateSignOut", "Beta sign-in rows sit last under the channel");
        ModText.Select("한국어");
        Console.WriteLine("Korean/English auto/manual modes, UI coverage, tabs and English card parsing passed.");
    }
}
