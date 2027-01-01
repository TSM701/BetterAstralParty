using BetterAstralParty;

static void CheckSettingsMotion()
{
    var motion = new MenuLayout.Motion();
    var start = motion.At(0, true, .12f, .18f);
    var turn = motion.At(.06f, false, .12f, .18f);
    if (start != 0 || Math.Abs(turn - .875f) > .001f || motion.At(.06f, true, .12f, .18f) != turn
        || motion.At(.07f, false, .12f, .18f, snap: true) != 0 || motion.At(.4f, false, .12f, .18f) != 0)
        throw new Exception("Settings hover jumps on reversal or survives locking");
    motion.At(0, true, .12f, .12f, linear: true);
    if (motion.At(.06f, true, .12f, .12f, linear: true) != .5f || motion.At(.12f, true, .12f, .12f, linear: true) != 1
        || MenuLayout.ClickRing(.12f) != .75f || MenuLayout.ClickRing(.24f) != 0
        || MenuLayout.HelpAlpha(0, false) != .8f || MenuLayout.HelpAlpha(.14f, false) != 1 || MenuLayout.HelpAlpha(0, true) != 1)
        throw new Exception("Settings switch, ring or help timing");
    var value = MenuLayout.ValueWidth(364, 264, 125);
    if (Math.Abs((364 - value) / 266 - value / 127) > .001f || MenuLayout.ValueWidth(364, 120, 72) != 74)
        throw new Exception("Dropdown name and value must fit together");
    foreach (var width in new[] { 88, 89 })
        if (MenuLayout.TextLeft(212, width) % 1 != 0 || Math.Abs(MenuLayout.TextLeft(212, width) + width / 2f - 212) > .5f)
            throw new Exception("Card caption must stay centred on whole pixels");
    foreach (var slider in MenuLayout.Sliders)
    {
        var area = MenuLayout.SliderArea(slider);
        if (area.Y % 1 != 0 || MenuLayout.SettingY(slider) % 1 != 0 || MenuLayout.ToggleHeightFor(slider) % 2 != 0)
            throw new Exception("Slider text off pixel grid: " + slider);
        if (MenuLayout.SubParent(slider) is not { } head) continue;
        var lines = MenuLayout.Sliders.Where(item => MenuLayout.SubParent(item) == head).OrderBy(MenuLayout.SettingY).ToArray();
        var next = Array.IndexOf(lines, slider) + 1;
        var end = next < lines.Length ? MenuLayout.SliderArea(lines[next]).Y : MenuLayout.SettingY(head) + MenuLayout.HeadHeight(head);
        if ((area.X, area.Width) != MenuLayout.RowBox(head) || area.Y + area.Height != end
            || next == 1 && area.Y != MenuLayout.SettingY(head) + MenuLayout.ChildHeight)
            throw new Exception("Slider hover must cover the width and height below the divider: " + slider);
    }
}

if (args.Contains("--settings-only"))
{
    CheckSettingsMotion();
    LanguageCheck.Run();
    ResolutionCheck.Run();
    SettingsSearchCheck.Run();
    return;
}
if (args.Contains("--release-updates-only"))
{
    ReleaseUpdateCheck.Run();
    ManualInstallCheck.Run();
    return;
}
CheckSettingsMotion();
LanguageCheck.Run();
ReleaseUpdateCheck.Run();
ReleaseSessionCheck.Run();
CombatEffectsCheck.Run();
ReceivedLikesCheck.Run();
FightPipCheck.Run();
ReplayKeeperCheck.Run();
LoaderSwapCheck.Run();
CustomFrameRateCheck.Run();
BackgroundFrameLimitCheck.Run();
GameWindowCheck.Run();
BotMarkerCheck.Run();
RoomMemoryCheck.Run();
BlacklistKeeperCheck.Run();
AprilFoolsCheck.Run();
ThanksRangeCheck.Run();
ManualInstallCheck.Run();
PickBuyAllCheck.Run();
SkillCheckPlanCheck.Run();
PlateRestPlanCheck.Run();
SlowCoresCheck.Run();
LevelMoveCheck.Run();
CardPlanCheck.Run();
AirbagPlanCheck.Run();
DevMenuCheck.Run();
{
    // The collection line (development builds): none before the first collection seen, then one per tick that finds any.
    var collections = new GcProbe();
    if (collections.Tick(10, false, 1) != null || collections.Tick(2048, false, 1) is { } early && !early.Contains("count=")) throw new Exception("GC probe: first ticks");
    GC.Collect(1, GCCollectionMode.Forced, true);
    var line = collections.Tick(2048, true, 7.5) ?? throw new Exception("GC probe: a collection went unseen");
    if (!System.Text.RegularExpressions.Regex.IsMatch(line, @"\Aperformance_gc count=\d+; index=\d+; gen=[012]; gen1s=[1-9]\d*; gen2s=\d+; background=(True|False); compacted=(True|False); pause_ms=\d+\.\d{3}; in_tick=True; tick_ms=7\.500; since_ms=\d+; tick_kb=[2-4]; all_kb=\d+; heap_kb=\d+; .*g0_kb=\d+>\d+; g1_kb=.*g2_kb="))
        throw new Exception("GC probe: " + line);
}

if (Array.IndexOf(args, "--compare-assembly") is var comparison && comparison >= 0)
{
    var baseline = System.Reflection.Assembly.LoadFrom(Path.GetFullPath(args[comparison + 1]));
    var comparisons = 0;
    void Compare(string calculator, object expected, params object[] inputs)
    {
        var parameters = inputs.Select(input =>
        {
            var localType = input.GetType();
            var previousType = baseline.GetType(localType.FullName!, true)!;
            var constructor = localType.GetConstructors().Single();
            var values = constructor.GetParameters().Select(p => localType.GetProperty(p.Name!)!.GetValue(input)).ToArray();
            return Activator.CreateInstance(previousType, values)!;
        }).ToArray();
        var method = baseline.GetType("BetterAstralParty." + calculator, true)!
            .GetMethod("Calculate", parameters.Select(p => p.GetType()).ToArray())!;
        var actual = method.Invoke(null, parameters);
        if (actual == null) throw new Exception($"기존 DLL 계산 결과 누락: {calculator}");
        // Probability presentation intentionally changed; retain numeric bounds and recommendation comparisons.
        foreach (var property in expected.GetType().GetProperties().Where(p => p.Name is not ("Details" or "Defending" or "Evading")))
            if (property.GetValue(expected)?.ToString() != actual.GetType().GetProperty(property.Name)!.GetValue(actual)?.ToString())
                throw new Exception($"기존 DLL 계산 결과 불일치: {calculator}.{property.Name} / {string.Join(",", inputs)}");
        comparisons++;
    }
    foreach (var hp in new[] { 1, 9, 100 })
    foreach (var attack in new[] { 0, 5, 17 })
    foreach (var defense in new[] { -4, 0, 8 })
    foreach (var die in Enumerable.Range(1, 6))
    {
        var input = new CombatInput(hp, attack, die, defense, 0, 3);
        Compare(nameof(CombatAdvisor), CombatAdvisor.Calculate(input), input);
        var visible = new VisibleCombat(9, hp, attack, attack + 3, die, defense, defense + 3, true);
        Compare(nameof(VisibleCombatAdvisor), VisibleCombatAdvisor.Calculate(visible)!, visible);
    }
    Console.WriteLine($"기존 DLL과 {comparisons}개 수치·추천 일치 (확률 표시 UI 변경 제외)");
    return;
}

if (args.Contains("--benchmark"))
{
    foreach (var (label, run) in new (string, Action)[] {
        ("visible-wide", () => VisibleCombatAdvisor.Calculate(new(9, 10, 0, 40, 4, 0, 40, true))),
        ("card-plan", () => CardPlanner.Choose(new(true, 20, 5, new[] { 1d }, 2, 2), Enumerable.Range(0, 11).Select(i => (CardBonus?)new CardBonus(true, 1 + i % 3, 3 + 2 * (i % 4), 1 + i % 3)).ToArray(), 6)) })
    {
        for (var i = 0; i < 15; i++) run();
        var times = new List<double>(); var allocations = new List<long>();
        for (var sample = 0; sample < 7; sample++)
        {
            var bytes = GC.GetAllocatedBytesForCurrentThread();
            var timer = System.Diagnostics.Stopwatch.StartNew();
            for (var i = 0; i < 30; i++) run();
            timer.Stop();
            allocations.Add((GC.GetAllocatedBytesForCurrentThread() - bytes) / 30);
            times.Add(timer.Elapsed.TotalMilliseconds / 30);
        }
        times.Sort(); allocations.Sort();
        Console.WriteLine($"{label}: median={times[3]:F4} ms/call, managed={allocations[3]} bytes/call");
    }
    return;
}

var diagnosticTemp = Directory.CreateTempSubdirectory("BetterAstralParty-diagnostics-test-").FullName;
DiagnosticLog? diagnostic = null;
try
{
    var directory = Path.Combine(diagnosticTemp, "logs");
    var warnings = new List<string>();
    diagnostic = new DiagnosticLog(directory, warnings.Add);
    diagnostic.SetEnabled(false, "test");
    diagnostic.Write("must not be recorded");
    diagnostic.State("home", "hidden");
    diagnostic.Performance(0, 1, 0.4, 0.2, 0.3, 128, 16, 0.1, 4, 6);
    if (Directory.Exists(directory)) throw new Exception("진단 기본 OFF에서 파일 생성");
    diagnostic.SetEnabled(true, "test version");
    var bufferedPath = Path.Combine(directory, "current.log");
    var flushedSize = new FileInfo(bufferedPath).Length;
    diagnostic.Write("batched_marker");
    if (new FileInfo(bufferedPath).Length != flushedSize) throw new Exception("ordinary lines flush individually");
    diagnostic.Flush();
    if (new FileInfo(bufferedPath).Length <= flushedSize) throw new Exception("batch flush failed");
    diagnostic.Performance(0, 1, 0.4, 0.2, 0.3, 128, 16);
    diagnostic.Performance(5, 2, 0.8, 0.1, 0.5, 256, 60, 0.2, 4, 12, 0.2, 32);
    diagnostic.State("home", "visible");
    diagnostic.State("home", "visible");
    try { throw new InvalidOperationException("PRIVATE_ACCOUNT_OR_CHAT_TEXT"); }
    catch (Exception ex) { diagnostic.Error("test", ex); }
    var current = Path.Combine(directory, "current.log");
    string first;
    using (var reader = new StreamReader(new FileStream(current, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)))
        first = reader.ReadToEnd();
    if (first.Split("home=visible").Length != 2 || !first.Contains("System.InvalidOperationException")
        || first.Contains("PRIVATE_ACCOUNT_OR_CHAT_TEXT") || first.Contains("performance frames="))
        throw new Exception("진단 중복 억제/예외 기록/개인정보 제외/성능 로그 간격 실패");
    diagnostic.Performance(10, 3, 1, 0.3, 0.6, 384, 20, 0.4, 3, 3, 0.4, 64, monsterPlates: 47);
    diagnostic.SetEnabled(false, "");
    first = File.ReadAllText(current);
    if (!first.Contains("performance frames=3; ui_avg_ms=2.000; ui_max_ms=3.000")
        || !first.Contains("managed_bytes_per_frame=256; game_frame_max_ms=60.00; game_frames_ge50ms=1; game_frame_avg_ms=32.00"))
        throw new Exception("10초 성능 요약 평균·최대·할당 집계 실패");
    if (!first.Contains("performance_field tick_avg_ms=0.200; tick_max_ms=0.400; plates_max=4; effects_max=12; native_layout_excluded=True; monster_plates_max=47"))
        throw new Exception("필드 전용 시간·표시기·버프 수 집계 실패");
    if (!first.Contains("performance_hand tick_avg_ms=0.200; tick_max_ms=0.400; managed_bytes_per_frame=32; native_layout_excluded=True"))
        throw new Exception("Hand performance aggregation failed");
    diagnostic.Write("OFF ignored");
    diagnostic.Error("test", new Exception("OFF ignored"));
    diagnostic.Performance(30, 100, 100, 0, 0, 1024, 100);
    if (File.ReadAllText(current) != first) throw new Exception("OFF 이후 기록됨");
    diagnostic.SetEnabled(true, "second session");
    diagnostic.Performance(40, 1, 1, 0, 0, 16, 10);
    if (File.ReadAllText(Path.Combine(directory, "previous.log")) != first)
        throw new Exception("직전 진단 세션 보존 실패");
    // About 10 MB: more chunks than DiagnosticLog.OverflowChunks keeps, each line numbered to check their order.
    for (var i = 0; i < 800; i++) diagnostic.Write($"{i:D4} " + new string('가', 4096));
    diagnostic.Flush();
    if (new FileInfo(current).Length > DiagnosticLog.MaxBytes || warnings.Count != 0 || !diagnostic.IsRecording
        || new FileInfo(Path.Combine(directory, "previous.log")).Length > DiagnosticLog.MaxBytes)
        throw new Exception("진단 용량 제한/경고 중복 방지 실패");
    diagnostic.SetEnabled(false, "");
    diagnostic.SetEnabled(true, "third session");
    diagnostic.SetEnabled(false, "");
    // Five newest sessions are kept (KeptLogs); the long second session also left its seven newest older 1 MB chunks.
    var keptLogs = string.Join(",", Directory.GetFiles(directory).Select(Path.GetFileName).OrderBy(name => name, StringComparer.Ordinal));
    if (keptLogs != "current.log,previous-2.log," + string.Concat(Enumerable.Range(2, DiagnosticLog.OverflowChunks - 1).Select(chunk => $"previous-overflow-{chunk}.log,"))
        + "previous-overflow.log,previous.log" || !File.ReadAllText(current).Contains("third session"))
        throw new Exception("진단 재활성화/보관 개수 제한 실패: " + keptLogs);
    // Oldest chunk first: each starts after the one before it, and previous.log holds the newest lines.
    int FirstLine(string name) => int.Parse(System.Text.RegularExpressions.Regex.Match(File.ReadAllText(Path.Combine(directory, name)), @"\| (\d{4}) 가").Groups[1].Value);
    var order = Enumerable.Range(1, DiagnosticLog.OverflowChunks).Reverse().Select(chunk => FirstLine(DiagnosticLog.Chunk("previous", chunk))).Append(FirstLine("previous.log")).ToArray();
    if (order.Zip(order.Skip(1)).Any(pair => pair.First >= pair.Second) || order[0] == 0)
        throw new Exception("진단 overflow 조각 순서 실패: " + string.Join(",", order));
    // A session without overflow drops the older chunks, which must not pass as the start of previous.log; six sessions keep five.
    string Kept() => string.Join(",", Directory.GetFiles(directory).Select(Path.GetFileName).OrderBy(name => name, StringComparer.Ordinal));
    diagnostic.SetEnabled(true, "fourth session"); diagnostic.SetEnabled(false, "");
    if (Kept() != "current.log,previous-2.log,previous-3.log,previous.log") throw new Exception("이전 세션 overflow 조각 정리 실패: " + Kept());
    for (var session = 5; session <= 6; session++) { diagnostic.SetEnabled(true, "session " + session); diagnostic.SetEnabled(false, ""); }
    if (Kept() != "current.log,previous-2.log,previous-3.log,previous-4.log,previous.log") throw new Exception("다섯 세션 보관 상한 실패: " + Kept());
    // A file in place of the directory simulates an unwritable destination without permission changes.
    var blocked = Path.Combine(diagnosticTemp, "blocked");
    File.WriteAllText(blocked, "keep");
    var failed = new DiagnosticLog(blocked, warnings.Add);
    failed.SetEnabled(true, "test");
    failed.Write("ignored");
    failed.SetEnabled(false, "");
    if (warnings.Count != 1 || File.ReadAllText(blocked) != "keep")
        throw new Exception("진단 기록 실패 격리 실패");
    diagnostic.SetEnabled(true, "combat tests");
    if (!diagnostic.CombatPhase((IntPtr)111, (IntPtr)222, (IntPtr)333, 3, 9, 0)) throw new Exception("combat start");
    var combatId = diagnostic.CombatId;
    diagnostic.State("combat.actor.attacker", "heroId=127; type=1");
    diagnostic.State("combat.inputs", "hp=12; attackMin=4");
    diagnostic.State("combat.inputs", "hp=12; attackMin=4");
    if (diagnostic.CombatPhase((IntPtr)111, (IntPtr)222, (IntPtr)333, 3, 9, 0)) throw new Exception("duplicate phase");
    diagnostic.CombatPhase((IntPtr)111, (IntPtr)222, (IntPtr)333, 5, 9, 0);
    diagnostic.CombatEvent("prediction damage=11");
    diagnostic.CombatResult(12, 11, 2, new(2));
    var mismatch = Path.Combine(directory, "combat-mismatch.log");
    var evidence = File.ReadAllText(mismatch);
    if (!evidence.Contains(combatId) || !evidence.Contains("prediction damage=11")
        || !evidence.Contains("observedHP=2") || !evidence.Contains("heroId=127")
        || evidence.Contains("PRIVATE_ACCOUNT_OR_CHAT_TEXT")) throw new Exception("combat evidence incomplete");
    diagnostic.CombatPhase((IntPtr)111, (IntPtr)333, (IntPtr)222, 3, 9, 1);
    if (diagnostic.CombatId == combatId) throw new Exception("counterattack identity");
    diagnostic.CombatResult(12, 10, 2, new(1));
    if (File.ReadAllText(mismatch) != evidence) throw new Exception("matching result overwrote mismatch");
    // 0.30.7 local combats 41/59/61: monster defeat UI clamps HP to 1, not a survival rule.
    foreach (var row in new[] { (7,13,6,0), (9,17,9,2), (12,12,0,0) })
    {
        var damage = CombatAdvisor.FinalDamage(row.Item1,row.Item2,row.Item3,false,1,new(row.Item4));
        if (damage < row.Item1) throw new Exception("native display clamp must not alter KO damage");
        diagnostic.CombatResult(row.Item1,damage,1,new(row.Item4),true);
        if (File.ReadAllText(mismatch) != evidence) throw new Exception("monster defeat display false mismatch");
    }
    diagnostic.CombatResult(10,2,1,new(0),true);
    if (File.ReadAllText(mismatch) == evidence) throw new Exception("real nonlethal difference hidden by presentation clamp");
    diagnostic.CombatPhase((IntPtr)444, (IntPtr)222, (IntPtr)333, 5, 9, 2);
    diagnostic.State("combat.actor.attacker", "heroId=1067; type=2");
    for (var i=0; i<400; i++) diagnostic.CombatEvent("effect=" + i + new string('가', 2000));
    diagnostic.CombatResult(10, 2, 5, new(0));
    evidence = File.ReadAllText(mismatch);
    if (!evidence.Contains("truncated=True") || !evidence.Contains("heroId=1067")
        || evidence.Contains("heroId=127") || new FileInfo(mismatch).Length > 2 * DiagnosticLog.CombatMaxBytes + 4096
        || !File.Exists(Path.Combine(directory,"combat-mismatch-previous.log"))) throw new Exception("bounded isolated combat archive");
    diagnostic.SetEnabled(false, "");
    diagnostic.CombatPhase((IntPtr)555, (IntPtr)222, (IntPtr)333, 3, 9, 0);
    diagnostic.CombatResult(10, 2, 5, new(0));
    if (diagnostic.CombatId != "" || File.ReadAllText(mismatch) != evidence) throw new Exception("OFF combat collection");
    Console.WriteLine("Combat diagnostics: correlated phases, snapshot retention, bounded rotation, mismatch archives and OFF isolation passed.");
}
finally
{
    diagnostic?.SetEnabled(false, "");
    // Only the unique test-owned temporary directory is removed.
    if (!Path.GetFullPath(diagnosticTemp).StartsWith(Path.GetFullPath(Path.GetTempPath()), StringComparison.OrdinalIgnoreCase))
        throw new Exception("테스트 임시 경로 경계 오류");
    Directory.Delete(diagnosticTemp, true);
}
Console.WriteLine("충돌 진단 기본 OFF·즉시 ON/OFF·개인정보 제외·중복/용량 제한·직전 기록·쓰기 실패 격리 검증 통과");
Console.WriteLine("성능 진단 OFF 무기록·10초 집계·평균/최대/할당·긴 프레임 수 검증 통과");

foreach (var hp in new[] { 1, 9, 100 })
foreach (var attack in new[] { 0, 5, 17 })
foreach (var defense in new[] { -4, 0, 8 })
foreach (var die in Enumerable.Range(1, 6))
{
    var input = new CombatInput(hp, attack, die, defense, 0, 3);
    var detailed = CombatAdvisor.Calculate(input);
    var numeric = CombatAdvisor.Calculate(input, false);
    if (detailed.Defend != numeric.Defend || detailed.Dodge != numeric.Dodge
        || detailed.Recommendation != numeric.Recommendation || numeric.ReasonKo != "" || detailed.ReasonKo.Length == 0)
        throw new Exception("문자열 생략 계산 경로의 수치/추천 회귀");
}
Console.WriteLine("162개 입력에서 문자열 생략 경로의 피해·KO·추천 일치 검증 통과");

foreach (var action in new[] { "ActionAdvice", "PingDetails", "BattleStatus", "PlayerIndicators", "NameStyle", "Diagnostics", "MuteUnfocused", "InputAttention" })
{
    // Top rows are 480 wide; option rows in a parent's tray are ChildWidth (settings remake, 2026-11-01).
    if (MenuLayout.ToggleWidth(action) != (MenuLayout.Parent(action) == null ? 480 : MenuLayout.ChildWidth) || MenuLayout.ToggleHeight != 60)
        throw new Exception("토글 고정 크기 규칙 변경");
    var x = MenuLayout.SettingsX + MenuLayout.RowX;
    if (x + MenuLayout.ToggleWidth(action) > MenuLayout.Width - 24)
        throw new Exception("토글 폭이 설정창을 벗어남");
}
for (var row = 0; row < 7; row++)
    if (MenuLayout.ToggleY(row) + MenuLayout.ToggleHeight > MenuLayout.ToggleY(row + 1))
        throw new Exception("기능 토글 간격 침범");
// Half-pixel x positions blur every label sideways at scale 1 (2026.12.4-dev.21 and dev.22).
foreach (var x in new[] { MenuLayout.HelpX, MenuLayout.TabX, MenuLayout.SettingsX, MenuLayout.CloseX, MenuLayout.FooterTextX })
    if (x != Math.Round(x))
        throw new Exception("Settings window x positions must be whole pixels");
// The tabs' faces (7 in of 298, at 340 wide) start at the help box's left edge, and Back's face (centre 145 of 298, at 235
// wide) sits on the window's centre, 529.5 (user-requested 2026-12-14).
if (Math.Abs(MenuLayout.TabX + 7 * 340f / 298 - MenuLayout.HelpX) > 0.05f || Math.Abs(MenuLayout.CloseX + 145 * 235f / 298 - 529.5f) > 0.5f)
    throw new Exception("Tabs must start at the help box's left edge and Back must sit on the window's centre");
if (MenuLayout.Height != 948 || MenuLayout.SettingsY + MenuLayout.SettingsHeight >= MenuLayout.FooterY
    || MenuLayout.SearchY + MenuLayout.SearchHeight + 8 > MenuLayout.SettingsY || MenuLayout.SearchY < MenuLayout.HelpY - 5
    || MenuLayout.FooterY + 80 > MenuLayout.Height - 20 || MenuLayout.ContentHeight(0) != MenuLayout.SettingsHeight)
    throw new Exception("Settings viewport/footer must fit the native frame");
foreach (var content in new[] { 390f, 460f, 2000f })
{
    var top = MenuLayout.ScrollMarker(390, content, -10);
    var bottom = MenuLayout.ScrollMarker(390, content, content);
    if (top.Y != 0 || top.Height < 24 || top.Height > 390 || Math.Abs(bottom.Y + bottom.Height - 390) > 0.001f)
        throw new Exception("Scroll marker must stay within its track at both ends");
}
foreach (var rows in new[] { 0, 1, 7, 20 })
{
    var bottom = rows == 0 ? 0 : MenuLayout.ToggleY(rows - 1) + MenuLayout.ToggleHeight - MenuLayout.SettingsY;
    var height = MenuLayout.ContentHeight(bottom);
    if (height < bottom || height < MenuLayout.SettingsHeight || bottom - (height - MenuLayout.SettingsHeight) > MenuLayout.SettingsHeight)
        throw new Exception("Last settings row must remain reachable as the list grows");
}
if (!MenuLayout.InSettings(0, 0) || !MenuLayout.InSettings(200, 389)
    || MenuLayout.InSettings(-1, 20) || MenuLayout.InSettings(20, -1)
    || MenuLayout.InSettings(MenuLayout.SettingsWidth, 20) || MenuLayout.InSettings(20, MenuLayout.SettingsHeight)
    || !MenuLayout.FixedControl("Close") || !MenuLayout.FixedControl("IssueButton") || MenuLayout.FixedControl("GroupHand"))
    throw new Exception("Settings clipping must exclude offscreen controls, not fixed footer/tab controls");
foreach (var renderedHeight in new[] { 60f, 85f, 100f, 120f })
{
    // Three buttons: 모드 기능, 일반 설정 and 버그 제보 및 기능 요청 (2026-12-14).
    var next = MenuLayout.NextTabY(MenuLayout.TabY, renderedHeight);
    var third = MenuLayout.NextTabY(next, renderedHeight);
    if (next - (MenuLayout.TabY + renderedHeight) < 16 || third + renderedHeight > MenuLayout.Height - 24)
        throw new Exception("Native tab button height must leave a gap and stay inside the sheet");
}
if (MenuLayout.HelpY + MenuLayout.HelpHeight > MenuLayout.TabY || 255 + MenuLayout.ToggleHeight > 320 || 320 + MenuLayout.ToggleHeight > 390 || 455 + 60 > 520)
    throw new Exception("왼쪽 표시 설정·진단 로그 겹침/설정창 경계 침범");
if (MenuLayout.Parent("MonsterSkills") != null || MenuLayout.GeneralControl("MonsterSkills")
    || MenuLayout.SettingY("MonsterSkills") != MenuLayout.SettingY("IndicatorDetails") + MenuLayout.Default.Pitches["IndicatorDetails"]
    || MenuLayout.SettingY("MonsterSkills") >= MenuLayout.SettingY("WalkDirection")
    || MenuLayout.Help("PlayerIndicators").Body.Contains("몬스터"))
    throw new Exception("Monster skill cooldowns must have their own switch and help immediately below indicator details");
foreach (var action in new[] { "ActionAdvice", "PingDetails", "BattleStatus", "PlayerIndicators", "MonsterSkills", "NameStyle", "Diagnostics", "MuteUnfocused", "InputAttention",
    "WalkDirection", "Scale", "Opacity", "IndicatorFadeStrength", "FoldedHandOpacity", "FightPipOpacity", "MiniSlimeOpacity", "Close", "IssueButton" })
{
    var help = MenuLayout.Help(action);
    if (help == MenuLayout.Help("") || help.Title.Length == 0 || help.Body.Length == 0 || help.Body.Length > 80)
        throw new Exception($"호버 설명 누락/장문: {action}");
}
if (MenuLayout.SliderRange("Scale") != (75, 150) || MenuLayout.SliderRange("Opacity") != (0, 100) || MenuLayout.Percent(75) != "75%")
    throw new Exception("슬라이더 범위·표기 불일치");
// The zoomed-out slider shows opacity; the file keeps the fade strength (1 = down to 30 %).
if (MenuLayout.SliderRange("IndicatorFadeStrength") != (0, 100) || MenuLayout.SliderPercent("IndicatorFadeStrength", 1f) != 30 || MenuLayout.SliderPercent("IndicatorFadeStrength", 100f / 70f) != 0
    || MenuLayout.SliderPercent("IndicatorFadeStrength", 0f) != 100 || MenuLayout.SliderPercent("IndicatorFadeStrength", .8f) != 44
    || MenuLayout.SliderStored("IndicatorFadeStrength", 30) != 1f || MenuLayout.SliderStored("IndicatorFadeStrength", 100) != 0f
    || Enumerable.Range(0, 101).Any(percent => MenuLayout.SliderPercent("IndicatorFadeStrength", MenuLayout.SliderStored("IndicatorFadeStrength", percent)) != percent)
    || Enumerable.Range(0, 101).Any(percent => MenuLayout.SliderPercent("Opacity", MenuLayout.SliderStored("Opacity", percent)) != percent))
    throw new Exception("줌 아웃 불투명도 변환 불일치");
Console.WriteLine("고정 토글 크기·행 간격·좌우 경계·전체 버튼 호버 설명 검증 통과");
HandLayoutCheck.Run();
ShapeRasterCheck.Run();
ResolutionCheck.Run();
SettingsSearchCheck.Run();
FocusAudioCheck.Run();
foreach (var (old, expected) in new[] { ("true", "Taskbar"), ("True", "Taskbar"), ("false", "Off"),
    ("False", "Off"), ("Taskbar", "Taskbar"), ("Windows", "Windows"), ("Off", "Off"), ("invalid", "Taskbar") })
    if (InputAttentionState.Normalize(old) != expected) throw new Exception("Input alert config migration");
if (InputAttentionState.Next("Taskbar") != "Windows" || InputAttentionState.Next("Windows") != "Off"
    || InputAttentionState.Next("Off") != "Taskbar") throw new Exception("Input alert mode cycle");
if (System.Runtime.InteropServices.Marshal.SizeOf<WindowsInputNotification.NotifyIconData>() != 976
    || System.Runtime.InteropServices.Marshal.OffsetOf<WindowsInputNotification.NotifyIconData>("Info").ToInt32() != 304
    || System.Runtime.InteropServices.Marshal.OffsetOf<WindowsInputNotification.NotifyIconData>("Identity").ToInt32() != 952)
    throw new Exception("NOTIFYICONDATAW x64 layout mismatch");
for (var bits = 0; bits < 64; bits++)
foreach (var pending in new[] { 0, 1, 3 })
{
    var actual = InputAttentionState.ShouldFlash((bits & 1) != 0, (bits & 2) != 0,
        (bits & 4) != 0, (bits & 8) != 0, (bits & 16) != 0, (bits & 32) != 0, pending);
    if (actual != (bits == 45 && pending > 0)) throw new Exception("Input alert focus/role/room/settings gate");
}
// One alert a wait that began while the player was away (2026-12-05: twelve alerts in 25 s while EZ2ON and the game passed
// the focus back and forth). Each step is (leaving, waiting, alert expected).
{
    var seen = false;
    foreach (var (leaving, waiting, alert) in new[] { (true, false, false), (false, true, true), (true, true, false), (true, true, false),
        (false, true, false), (false, false, false), (false, true, true), (true, false, false), (true, true, false) })
    {
        seen = InputAttentionState.Seen(seen, leaving, waiting);
        if ((waiting && !seen) != alert) throw new Exception("Input alert once a wait, not on every focus change");
    }
}
// The match end alert replaces a wait's, stays until the player is back (InputAttention.Stop shows None again) and gives way
// to a new match that needs them. Each step is (waiting, ended, alert expected).
{
    // Match, room state, over: running then over, a replay of one, a room gone, the result screen left again (watched forgotten), and the next match.
    var watched = false;
    foreach (var (match, state, over) in new[] { (true, 5, false), (true, 4, false), (true, 5, true), (true, 5, true), (false, 5, false), (false, 0, false), (true, 4, false), (true, 5, true) })
        if (InputAttentionState.Ended(ref watched, match, state) != over) throw new Exception("Match end seen while away");
    watched = false;
    foreach (var (match, state) in new[] { (true, 5), (false, 4), (false, 5), (true, 5), (true, 3) })
        if (InputAttentionState.Ended(ref watched, match, state)) throw new Exception("Match end the player saw, or no own match");
    var shown = InputAlert.None;
    foreach (var (waiting, ended, alert) in new[] { (true, false, InputAlert.Wait), (false, true, InputAlert.End), (false, false, InputAlert.End), (true, false, InputAlert.Wait), (false, false, InputAlert.None) })
        if ((shown = InputAttentionState.Alert(shown, waiting, ended)) != alert) throw new Exception("Match end alert order");
}
foreach (var name in new[] { "RelicWindow", "LoseCardWindow", "LandShopWindow", "AssistVoteWindow", "LandBuildShopWindow" })
    if (!InputAttentionState.InputWindow(name)) throw new Exception("Untimed input dialog missing");
foreach (var name in new[] { "SettingWindow", "ChatWindow", "BattlePlayerInfoWindow", "ReplayWindow", "LandBuildingMissionWindow" })
    if (InputAttentionState.InputWindow(name)) throw new Exception("Non-input dialog alerts");
if (!MenuLayout.GeneralControl("InputAttention")) throw new Exception("Input alert settings tab");
// HomeEscQuit: ask the frame after an Esc, only when the home was idle around the key; an Esc that closes a window, a window
// opened for that Esc and skipped frames never ask.
{
    static int Asks(params (bool Idle, bool Escape)[] frames)
    {
        var state = new HomeEscape(); var asks = 0;
        for (var i = 0; i < frames.Length; i++) if (state.Step(i + 1, frames[i].Idle, frames[i].Escape)) asks++;
        return asks;
    }
    var gap = new HomeEscape();
    gap.Step(1, true, false);
    if (Asks((true, false), (true, true), (true, false), (true, false)) != 1 || Asks((true, false), (true, true), (true, true), (true, false)) != 1
        || Asks((false, false), (true, true), (true, false)) != 0 || Asks((true, false), (true, true), (false, false)) != 0
        || Asks((true, false), (false, true), (false, false)) != 0 || Asks((true, true), (true, false)) != 0
        || gap.Step(3, true, true) || gap.Step(4, true, false))
        throw new Exception("Home Esc asks once, only between idle frames, never for an Esc that closed or opened a window");
}
ModText.Select("English");
foreach (var mode in new[] { "Taskbar", "Windows", "Off" })
    if (ModText.Text(InputAttentionState.Label(mode)).Any(c => c is >= '\uAC00' and <= '\uD7A3'))
        throw new Exception("Input alert mode English label missing");
if (ModText.Text("게임에서 입력을 기다리고 있습니다.").Any(c => c is >= '\uAC00' and <= '\uD7A3'))
    throw new Exception("Windows notification English message missing");
if (ModText.Text(MenuLayout.Help("InputAttention").Title) != "Input Alert"
    || ModText.Text(MenuLayout.Help("InputAttention").Body).Any(c => c is >= '\uAC00' and <= '\uD7A3'))
    throw new Exception("Input alert English translation");
ModText.Select("한국어");
Console.WriteLine("Input alert: 192 focus/role/settings/timer cases and untimed dialog filters passed.");

foreach (var map in new[] { 0, 1, 2, 3, 4, 6, 9, 10, 12, 99 })
foreach (var step in Enumerable.Range(0, 9))
{
    if (BattleStatusLayout.Allowed(true, map, step) != (VisibleCombatAdvisor.IsPve(map) && step >= 1 && step <= 6)
        || BattleStatusLayout.Allowed(false, map, step)) throw new Exception("전투 공개 상태 PvE/단계/OFF 제한 실패");
}
if (BattleStatusLayout.Counters(3, 2, false) != "중첩·진행 3 · 남은 턴 2"
    || BattleStatusLayout.Counters(7, 0, true) != "현재 수치 7"
    || BattleStatusLayout.Counters(0, 0, false) != ""
    || BattleStatusLayout.Counters(0, -1, false) != "") throw new Exception("공식 진행/수치 구분 또는 미지정 지속시간 오표시");
Console.WriteLine("전투 공개 상태 범위·효과 페이지·중첩/남은 턴 표기 검증 통과");

foreach (var (w, h) in new[] { (1920f, 1080f), (1280f, 720f), (2560f, 1080f) })
{
    var foot = BattleStatusLayout.Project(0.35f, 0.3f, 10, 0, 0, 1, 1, w, h)!.Value;
    if (Math.Abs(foot.X - w * 0.35f) > 0.001 || Math.Abs(foot.Y - h * 0.7f) > 0.001)
        throw new Exception("캐릭터 발밑 투영: 배율/상하 반전 오류");
    var viewport = BattleStatusLayout.Project(0.5f, 0.25f, 10, 0.1f, 0.2f, 0.8f, 0.6f, w, h)!.Value;
    if (Math.Abs(viewport.X - w * 0.5f) > 0.001 || Math.Abs(viewport.Y - h * 0.65f) > 0.001)
        throw new Exception("전투 카메라 부분 뷰포트 좌표 오류");
}
foreach (var (x, y, z) in new[] { (-1f, 0.5f, 10f), (0.5f, 2f, 10f), (0.5f, 0.5f, -1f), (float.NaN, 0f, 10f) })
    if (BattleStatusLayout.Project(x, y, z, 0, 0, 1, 1, 1920, 1080) != null)
        throw new Exception("잘못된 투영점을 화면 모서리로 강제 배치함");
Console.WriteLine("전투 카메라 투영·해상도·뷰포트·화면 밖 숨김 검증 통과");

// Installed Fight_Com_Defenser: heart n0 x=295, number x=352 (background x=271).
Equal(-57, BattleStatusLayout.HpEdgeX(false, 352, 100, 295), "오른쪽 하트 왼쪽 정렬");
Equal(100, BattleStatusLayout.HpEdgeX(true, 87, 100, 6), "왼쪽 HP 기준점 유지");
Equal(-57, BattleStatusLayout.HpEdgeX(false, 442, 100, 385), "HP 전체 이동 시 정렬 유지");
var alignedRight = BattleStatusLayout.BelowHp(1344 - 57 * 0.8f, 728, 128, 52, 1, 1920, 1080, false)!.Value;
Equal(1298.4f, alignedRight.X, "오른쪽 줄을 배경 여백 대신 하트에 정렬");
Equal(1, alignedRight.Scale, "오른쪽 펼침 크기 유지");

foreach (var scale in new[] { 0.5f, 0.75f, 1f, 1.5f })
foreach (var (width, height) in new[] { (80f, 52f), (280f, 100f), (376f, 196f) })
foreach (var attacker in new[] { true, false })
{
    var hpX = attacker ? 800f : 1120f;
    var start = BattleStatusLayout.BelowHp(hpX, 728, width, height, scale, 1920, 1080, attacker)!.Value;
    var moved = BattleStatusLayout.BelowHp(hpX + 90, 688, width, height, scale, 1920, 1080, attacker)!.Value;
    Equal(hpX, attacker ? start.X + width * scale : start.X, "HP 바깥 방향 정렬");
    Equal(736, start.Y, "HP 아래 8px 간격");
    Equal(90, moved.X - start.X, "캐릭터 수평 이동 추적");
    Equal(-40, moved.Y - start.Y, "캐릭터 수직 이동 추적");
    foreach (var (x, y) in new[] { (50f, 20f), (1870f, 1000f) })
    {
        var edge = BattleStatusLayout.BelowHp(x, y, width, height, scale, 1920, 1080, attacker)!.Value;
        if (edge.X < 7.99f || edge.Y < 8 || edge.X + width * edge.Scale > 1912.01f
            || edge.Y + height * edge.Scale > 1072.01f
            || (attacker ? edge.X + width * edge.Scale > x + 0.01f : edge.X < x))
            throw new Exception("HP 아래 버프 표시 화면 경계/안쪽 침범 실패");
    }
}
foreach (var count in Enumerable.Range(0, 60))
foreach (var hand in new[] { false, true })
foreach (var attacker in new[] { false, true })
{
    var grid = BattleStatusLayout.Grid(count, hand);
    var (step, size, inset, padding) = (BattleStatusLayout.IconStep, BattleStatusLayout.IconSize, BattleStatusLayout.IconInset, BattleStatusLayout.EdgePadding);
    // At 100 % the row ends before the cost capsule (1583, the row from 1287), and up to 26 effects take no more height than three lines.
    if (grid.Width * grid.Scale > 286 || count <= 26 && grid.Height * grid.Scale > 148 || count <= 13 != (grid.Scale == 1) && hand
        || count <= 8 && hand && grid.Lines > 2 || count <= 3 && grid.Lines > 1) throw new Exception($"버프 캡슐 크기 오류: 효과 {count}개 {grid}");
    // The hand count, then the effects, by their own ground; no two of them may share any.
    var taken = new List<(float X, float Y, float W)>();
    if (hand) taken.Add((attacker ? grid.Width - padding - BattleStatusLayout.CardWidth : padding, 0, BattleStatusLayout.CardWidth));
    for (var i = 0; i < count; i++)
    {
        var (x, y) = BattleStatusLayout.Cell(i, grid.Places, grid.Width, attacker, hand);
        if (x < padding - .01f || x + step > grid.Width - padding + .01f || y < 0 || y + step > grid.Height
            || taken.Any(t => t.Y == y && x < t.X + t.W - .01f && t.X < x + step - .01f)) throw new Exception($"버프 캡슐 자리 겹침: {i + 1}/{count}");
        taken.Add((x, y, step));
        // Every corner of square artwork must be inside the capsule's fill, not on its 3px border.
        const float radius = BattleStatusLayout.Height / 2;
        foreach (var cornerX in new[] { x + inset, x + inset + size })
        foreach (var cornerY in new[] { y + 4, y + 4 + size })
        {
            var dx = cornerX - Math.Clamp(cornerX, radius, grid.Width - radius);
            var dy = cornerY - Math.Clamp(cornerY, radius, grid.Height - radius);
            if (dx * dx + dy * dy >= (radius - 3) * (radius - 3)) throw new Exception("버프 사각 아이콘이 캡슐 곡선/테두리를 침범함");
        }
    }
}
Console.WriteLine("양쪽 버프 0~59개 전부 표시·손패 칸 유무별 자리·캡슐 크기·아이콘 네 모서리 경계 검사 통과");
foreach (var desired in new[] { .75f, 1f, 1.25f, 1.5f })
{
    Equal(desired, BattleStatusLayout.RowScale(desired, 640, 280, 1920, true), "왼쪽 버프 캡슐 UI 크기 유지");
    var right = BattleStatusLayout.RowScale(desired, 1287, 280, 1920, false);
    if (right < Math.Min(desired, 1) || right > desired || desired > 1 && 1287 + 280 * right > 1583
        || BattleStatusLayout.RowScale(desired, 1287, 120, 1920, false) != desired) throw new Exception("오른쪽 버프 캡슐이 코스트 캡슐에 닿음");
}
// The tooltip lies beside the HP plate (145 wide, ending where the row begins) and above the row, wherever the camera puts them, and
// never leaves the screen, whatever its height.
foreach (var (rootWidth, rootHeight) in new[] { (1920f, 1080f), (2560f, 1080f), (1440f, 1080f) })
foreach (var attacker in new[] { false, true })
foreach (var hpX in new[] { 560f, 671f, 760f })
foreach (var height in new[] { 96f, 180f, 420f, 1400f })
{
    float edge = attacker ? hpX : rootWidth - hpX + 40, rowWidth = 280, rowX = attacker ? edge - rowWidth : edge, rowY = 742;
    var (cornerX, cornerY) = BattleStatusLayout.TipCorner(rowX, rowY, rowWidth, attacker);
    var (x, y, scale) = BattleStatusLayout.Tip(cornerX, cornerY, height, rootWidth, rootHeight, attacker);
    float right = x + BattleStatusLayout.TipWidth * scale, bottom = y + height * scale;
    if (x < 12 || right > rootWidth - 12 + .01f || y < 12 || bottom > rootHeight - 12 + .01f || scale is <= 0 or > 1) throw new Exception("버프 툴팁이 화면을 벗어남");
    var fits = attacker ? cornerX - BattleStatusLayout.TipWidth >= 12 : cornerX + BattleStatusLayout.TipWidth <= rootWidth - 12;
    if (fits && height < 700 && (scale != 1 || Math.Abs(bottom - (rowY - 10)) > .01f || (attacker ? right > edge - 144.9f : x < edge + 144.9f)))
        throw new Exception("버프 툴팁이 HP나 버프 캡슐을 가림");
}
// The row pops when its place comes into sight, stands at once when it was made with the place in sight, leaves as the attack begins
// (also when the cutscene takes the HP away), stays away to the end and pops again in the counterattack.
{
    const float come = BattleStatusLayout.ComeTime, leave = BattleStatusLayout.LeaveTime;
    void Row(RowShow row, bool placed, bool struck, float now, string? began, (float Scale, float Alpha)? shown, string what)
    {
        var motion = row.Step(placed, struck, now);
        if (row.Began != began || motion.HasValue != shown.HasValue || row.Shown != shown.HasValue
            || motion is { } m && (Math.Abs(m.Scale - shown!.Value.Scale) > .001f || Math.Abs(m.Alpha - shown.Value.Alpha) > .001f)) throw new Exception("버프 캡슐 " + what + " 실패: " + row.Began + " " + motion);
    }
    var row = new RowShow();
    Row(row, false, false, 10, null, null, "HP가 없을 때 숨김");
    Row(row, true, false, 11, "pops", (.55f, 0), "HP와 함께 나타나기 시작");
    Row(row, true, false, 11 + come, null, (1, 1), "제자리에 멈춤");
    Row(row, true, true, 20, "leaves", (1, 1), "공격 시작에 사라지기 시작");
    Row(row, false, true, 20 + leave / 2, null, (.945f, .75f), "HP가 먼저 사라져도 이어서 사라짐");
    Row(row, true, true, 20 + leave + .001f, null, null, "다 사라짐"); // Past the end: 20 + leave - 20 is a hair short of it as a float.
    Row(row, true, true, 25, null, null, "결과까지 숨은 채");
    Row(row, true, false, 30, "pops", (.55f, 0), "반격에서 다시 나타남");
    Row(row, false, false, 30.1f, null, null, "HP가 사라지면 바로 숨김");
    Row(new RowShow(), true, false, 5, "stands", (1, 1), "이미 HP가 보일 때는 움직임 없이");
    Row(new RowShow(), true, true, 5, null, null, "공격 중에 만들어지면 숨은 채");
    var peak = Enumerable.Range(0, 281).Max(i => BattleStatusLayout.Motion(i / 1000f, false).Scale);
    if (peak is < 1.04f or > 1.09f || BattleStatusLayout.Motion(come, false) != (1f, 1f) || BattleStatusLayout.Motion(leave, true).Alpha != 0) throw new Exception("버프 캡슐 움직임의 끝과 튀는 정도 실패: " + peak);
}
Console.WriteLine("버프 캡슐이 나타나고 사라지는 때와 움직임 검사 통과");
if (BattleStatusLayout.BelowHp(float.NaN, 300, 100, 52, 1, 1920, 1080, true) != null
    || BattleStatusLayout.BelowHp(500, 1080, 100, 52, 1, 1920, 1080, true) != null
    || BattleStatusLayout.BelowHp(-5, 400, 100, 52, 1, 1920, 1080, true) != null)
    throw new Exception("잘못된 HP 앵커 숨김 실패");
Console.WriteLine("HP 아래 바깥 정렬·한 줄 영역·8px 간격·HP 이동 추적·화면 경계 검증 통과");

foreach (var (w, h) in new[] { (1920f, 1080f), (1280f, 720f), (800f, 600f), (2560f, 1080f) })
foreach (var (x, y) in new[] { (0f, 0f), (w, h), (w / 2, h / 2), (w - 150, h - 80) })
foreach (var desired in new[] { 0.75f, 1f, 1.5f })
{
    var p = PingDetailsLayout.Place(w, h, x, y, desired);
    if (p.Scale <= 0 || p.X < 16 || p.Y < 16 || p.X + PingDetailsLayout.Width * p.Scale > w - 15.9f
        || p.Y + PingDetailsLayout.Height * p.Scale > h - 15.9f) throw new Exception("카드 팝업 화면 경계 실패");
}
var cardLookup = new Dictionary<string, int>();
PingDetailsLayout.AddUnique(cardLookup, "나 [color=#FF0000]공격(대)[/color] 있어", 123);
PingDetailsLayout.AddUnique(cardLookup, "중복", 1);
PingDetailsLayout.AddUnique(cardLookup, "중복", 2);
PingDetailsLayout.AddUnique(cardLookup, "중복", 1);
PingDetailsLayout.AddUnique(cardLookup, "", 123);
if (cardLookup.Count != 2 || cardLookup["중복"] != 0 || cardLookup.ContainsKey("공격(대)")
    || cardLookup["나 [color=#FF0000]공격(대)[/color] 있어"] != 123)
    throw new Exception("카드 핑 완전 일치·모호한 이름 차단 실패");
Console.WriteLine("카드 팝업 해상도·가장자리·배율·핑 완전 일치 검증 통과");

var relicLookup = new Dictionary<string, int>();
const string chipPing = "나 [color=#9700E6]휴대용 선풍기 - 대형[/color] 있어";
PingDetailsLayout.AddUnique(relicLookup, chipPing, 123); // Same numeric ID as a card is not the same item.
if (PingDetailsLayout.Resolve(cardLookup, relicLookup, chipPing) != (true, 123)
    || PingDetailsLayout.Resolve(cardLookup, relicLookup, "나 [color=#FF0000]공격(대)[/color] 있어") != (false, 123)
    || PingDetailsLayout.Resolve(cardLookup, relicLookup, "휴대용 선풍기").Id != 0)
    throw new Exception("카드/칩 종류 구분 또는 핑 완전 일치 실패");
PingDetailsLayout.AddUnique(cardLookup, chipPing, 999);
if (PingDetailsLayout.Resolve(cardLookup, relicLookup, chipPing).Id != 0)
    throw new Exception("카드와 칩의 동일 문구 충돌 차단 실패");
PingDetailsLayout.AddUnique(relicLookup, "중복 칩", 1);
PingDetailsLayout.AddUnique(relicLookup, "중복 칩", 2);
if (PingDetailsLayout.Resolve(cardLookup, relicLookup, "중복 칩").Id != 0)
    throw new Exception("중복 칩 문구 차단 실패");
foreach (var (w, h) in new[] { (800f, 600f), (1920f, 1080f), (2560f, 1080f) })
foreach (var chipHeight in new[] { 620f, 900f, 1400f })
foreach (var (x, y) in new[] { (0f, 0f), (w, h), (w / 2, h / 2) })
{
    var p = PingDetailsLayout.Place(w, h, x, y, 1.5f, 460, chipHeight);
    if (p.X < 16 || p.Y < 16 || p.X + 460 * p.Scale > w - 15.9f || p.Y + chipHeight * p.Scale > h - 15.9f)
        throw new Exception("칩 긴 설명 팝업 화면 경계 실패");
}
Console.WriteLine("칩 핑 완전 일치·카드/칩 ID 분리·문구 충돌·긴 설명 화면 경계 검증 통과");

var nameMap = CharacterNames.BuildMap(new (string, string)[]
{
    ("이명 A", "본명 A"), ("이명 A", "본명 A"), ("중복", "첫째"), ("중복", "둘째"),
    ("빈 이름", ""), ("", "이름"), ("동일", "동일")
});
if (nameMap.Count != 1 || nameMap["이명 A"] != "본명 A" || nameMap.ContainsKey("이명 A의 설명"))
    throw new Exception("본명 대응/중복·누락·부분 일치 안전 처리 실패");
if (CharacterNames.Restore("본명 A", "이명 A", "본명 A") != "이명 A"
    || CharacterNames.Restore("다른 캐릭터", "이명 A", "본명 A") != "다른 캐릭터")
    throw new Exception("이명 복원/재사용 라벨 보호 실패");
if (CharacterNames.LabelField("UIHero_Button_Hero") != "txt_chrname"
    || CharacterNames.LabelField("UIRoomHero_Com_CharacterName") != "txt_Title"
    || CharacterNames.LabelField("UIAccountInfo_Button_RankInfo") != "txt_HeroNick"
    || CharacterNames.LabelField("UIAccountInfo_Com_Main") != "txt_Hero"
    || CharacterNames.LabelProperty("UIAccountInfo_Com_Main") != "data"
    || CharacterNames.LabelProperty("UIAccountInfo_Button_RankInfo") != "text"
    || CharacterNames.LabelProperty("UIActivityStoreSeason_Button_Hero") != "title"
    || CharacterNames.LabelField("UIHero_Com_FileArchive") != null
    || CharacterNames.LabelField("UIChat_Com_ChatItem") != null
    || CharacterNames.LabelField("UIRoomHero_Com_Player") != null)
    throw new Exception("캐릭터 이름 칸 범위 제한 실패");
Console.WriteLine("본명/이명 대응·복원·계정/채팅/프로필 보호 검증 통과");
// Epithets inside sentences (2026-11-16): the achievements, item and emoji names, banners and the like.
var sentenceMap = CharacterNames.SentenceMap(new Dictionary<string, string>
{
    ["그림자 닌자"] = "코마치", ["초텐짱"] = "최고귀염뽀짝천사", ["소심한 수녀"] = "알라나", ["간판 소녀"] = "미미",
    ["질"] = "질 스팅레이", ["도로시"] = "도로시 헤이즈", ["Golden-Scaled Advisor"] = "Souri", ["게임 마스터"] = "렌", ["늪의 교룡"] = "마무시",
});
if (sentenceMap.ContainsKey("질") || sentenceMap.ContainsKey("도로시") || sentenceMap.ContainsKey("Golden-Scaled Advisor") || sentenceMap.Count != 6)
    throw new Exception("짧거나 본명에 포함되거나 번역되지 않은 이명 제외 실패");
foreach (var (text, expected) in new[]
{
    ("그림자 닌자(으)로 50회 플레이하기", "코마치(으)로 50회 플레이하기"),
    ("명함 - 그림자 닌자", "명함 - 코마치"),
    ("그림자 닌자 15 (애니메이션)", "코마치 15 (애니메이션)"),
    ("초텐짱을 공격할 때, 공격력 -1", "최고귀염뽀짝천사를 공격할 때, 공격력 -1"),
    ("게임 마스터는 늪의 교룡과 싸운다", "렌은 마무시와 싸운다"),
    ("늪의 교룡이 나타났다", "마무시가 나타났다"),
    ("늪의 교룡으로 승리", "마무시로 승리"),
    ("게임 마스터로 승리", "렌으로 승리"),
    ("게임 마스터로봇", "렌로봇"),
    ("소심한 수녀 - 알라나", "소심한 수녀 - 알라나"),
    ("이 게임의 간판 소녀 미미예요.", "이 게임의 간판 소녀 미미예요."),
    ("품질 좋은 질문", "품질 좋은 질문"),
    ("", ""),
})
{
    var actual = CharacterNames.Sentence(text, sentenceMap);
    if (actual != expected) throw new Exception($"문장 속 이명 교체 실패: {text} -> {actual}");
}
var untouched = "이명이 없는 문장";
if (!ReferenceEquals(CharacterNames.Sentence(untouched, sentenceMap), untouched)) throw new Exception("바꿀 것이 없는 문장은 그대로 반환해야 함");
if (CharacterNames.SentenceField("UITask_Com_AchieveLabel") != "txt_taskDesc" || CharacterNames.SentenceField("UIChat_Com_ExpressionPopup") != "txt_CurrentTitle"
    || CharacterNames.SentenceField("UIChat_Com_ChatItem") != null || CharacterNames.SentenceField("UIHero_Com_FileArchive") != null
    || CharacterNames.LabelField("UIAssistVote_Com_NPCInfo") != "txt_Title" || CharacterNames.LabelProperty("UIAssistVote_Com_RelicInfo") != "target"
    || CharacterNames.LabelProperty("UIAssistVoteWindow") != "target" || !CharacterNames.IsVar("target") || CharacterNames.IsVar("text"))
    throw new Exception("업적·이모티콘·투표 이름 칸 범위 실패");
Console.WriteLine("문장 속 이명·조사·제외 규칙 검증 통과");
if (!CharacterNames.SkipSubtree("UICom_AttrInfo") || !CharacterNames.SkipSubtree("UIButton_Buff")
    || CharacterNames.SkipSubtree("UIAccountInfo_Com_Main") || CharacterNames.SkipSubtree("UIHero_Button_Hero"))
    throw new Exception("필드 검색 제외/실제 본명 칸 유지 실패");

for (var step = 0; step <= 8; step++)
{
    if (BattleStatusLayout.RowInputOrder(step) != (step >= 4 && step <= 6 ? 1 : 0))
        throw new Exception("버프 캡슐 순서: 카드 단계에는 손패 아래, 주사위부터 위");
}
Console.WriteLine("전투 버프: 조우~결과 단계 준비 및 원본 컷신 입력 순서 검증 통과");

static void Equal(double expected, double actual, string name)
{
    if (Math.Abs(expected - actual) > 0.000_001)
        throw new Exception($"{name}: expected {expected}, got {actual}");
}

var lowRoll = CombatAdvisor.Calculate(new CombatInput(Hp: 10, FinalAttack: 6, AttackerDie: 1, BaseDefense: 2));
Equal(5d / 6d, lowRoll.Dodge.NoDamageChance, "공격 주사위 1 회피율");

var sixRoll = CombatAdvisor.Calculate(new CombatInput(Hp: 10, FinalAttack: 6, AttackerDie: 6, BaseDefense: 2));
Equal(1d / 6d, sixRoll.Dodge.NoDamageChance, "공격 주사위 6 회피율");

var hpOne = CombatAdvisor.Calculate(new CombatInput(Hp: 1, FinalAttack: 3, AttackerDie: 1, BaseDefense: 99));
if (hpOne.Recommendation != RecommendedAction.Dodge)
    throw new Exception("HP 1에서는 최소 피해 1 때문에 회피를 추천해야 합니다.");

var highAttack = CombatAdvisor.Calculate(new CombatInput(Hp: 5, FinalAttack: 10, AttackerDie: 5, BaseDefense: 4, DefenseBonusMin: 1, DefenseBonusMax: 3));
if (highAttack.Defend.ExpectedDamage <= 0 || highAttack.Dodge.ExpectedDamage <= 0)
    throw new Exception("피해 기대값은 양수여야 합니다.");

Console.WriteLine("BetterAstralParty 전투 계산기 자체 검증 통과");

foreach (var map in new[] { 0, 1, 2, 3, 5, 7, 8, 11, 99 })
    if (VisibleCombatAdvisor.Calculate(new(map, 10, 4, 4, 4, 4, 9, true)) != null)
        throw new Exception($"PvP/미확인 모드 {map}에서 추천 노출");
foreach (var map in new[] { 4, 6, 9, 10, 12 })
    if (VisibleCombatAdvisor.Calculate(new(map, 10, 4, 4, 4, 4, 9, true)) == null)
        throw new Exception($"PvE 모드 {map}에서 추천 없음");
var blockedDodge = VisibleCombatAdvisor.Calculate(new(4, 1, 4, 4, 1, 4, 9, false))!.Value;
if (blockedDodge.Recommendation != RecommendedAction.Defend || blockedDodge.Evading != null)
    throw new Exception("사용 불가능한 회피 추천");
if (VisibleCombatAdvisor.Calculate(new(4, 10, 4, 3, 4, 4, 9, true)) != null
    || VisibleCombatAdvisor.Calculate(new(4, 10, 4, 4, 7, 4, 9, true)) != null)
    throw new Exception("잘못된 범위/특수 주사위 입력 허용");
var uncertain = VisibleCombatAdvisor.Calculate(new(4, 2, 1, 10, 3, 0, 10, true))!.Value;
if (uncertain.Recommendation != RecommendedAction.Defend || uncertain.Defending is not { Damage: "1~12" }
    || uncertain.Evading is not { Damage: "4~13", Escapes: true } || CombatAdvisor.WholePercent(uncertain.Evading!.Value.Risk) != "50%")
    throw new Exception("불확실 범위 보존/방어가 더 잘 살 때 방어 추천 실패");
{
    var hold = new ChoiceHold();
    hold.Offer(1f, uncertain);
    if (hold.Phase(1) != 0 || hold.Phase(1.17f) != 1
        || !hold.Advance(1.1f, 5, true, false, true, false) || !hold.Advance(1.2f, 5, true, true, true, true)
        || !hold.Advance(1.25f, 5, true, true, false, false) || hold.Chosen != null)
        throw new Exception("Only an unambiguous public choice can select a side");
    if (!hold.Advance(1.3f, 5, true, true, false, true)) throw new Exception("Late choice between scans");
    hold.Offer(1.4f, blockedDodge);
    if (!hold.Advance(4.29f, 6, true, false, false, false) || hold.Chosen != RecommendedAction.Dodge
        || hold.Advice != uncertain || hold.Phase(4.29f) != 1 || hold.Phase(4.38f) is < .49f or > .51f
        || hold.Advance(4.47f, 6, true, true, true, false))
        throw new Exception("Keep the original recommendation through the public choice for three real seconds");
    hold.Offer(4.48f, uncertain);
    if (hold.Advice != null || !hold.Restarted(5) || hold.Restarted(6)
        || hold.Advance(4.5f, 5, true, true, true, false) || hold.Chosen != null)
        throw new Exception("Do not revive an expired panel or carry it into the same pair's next exchange");
    foreach (var (step, same) in new[] { (5, false), (2, true), (4, true) })
    {
        hold.Offer(5, uncertain);
        if (!hold.Advance(5, 5, true, true, true, false) || hold.Chosen != RecommendedAction.Defend
            || hold.Advance(5, step, same, true, true, false) || hold.Advice != null)
            throw new Exception("A context change must interrupt the hold immediately");
    }
    hold.Offer(6, uncertain);
    if (!hold.Advance(6.4f, 5, true, false, false, false) || !hold.Advance(6.6f, 6, true, true, false, true)
        || hold.Chosen != RecommendedAction.Dodge || hold.Revealed != 6.6f || hold.Advice != uncertain || !hold.Restarted(5)
        || hold.Advance(6.7f, 6, false, true, false, true) || hold.Advice != null)
        throw new Exception("A delayed reveal belongs only to the same verified exchange");
    hold.Offer(7f, uncertain);
    if (!hold.Advance(8f, 5, true, false, false, false) || hold.Advance(9f, 6, true, false, false, false)
        || hold.Advice != null)
        throw new Exception("Never keep an unconfirmed choice on the result screen");
    hold.Offer(9.5f, uncertain);
    if (hold.Advice != null || hold.Advance(10f, 6, true, true, true, false) || hold.Chosen != null)
        throw new Exception("A late offer must not revive the result");
    if (!hold.RetainContext || !hold.Restarted(5) || hold.Advance(10.05f, 5, true, false, false, false) || hold.RetainContext)
        throw new Exception("An unannounced result must still signal a new choice between scans");
    if (hold.Advance(11f, 6, true, true, true, false) || !hold.Restarted(5) || hold.Advice != null || hold.Chosen != null)
        throw new Exception("A result without a readable die must still signal the next choice");
    hold = default;
    if (hold.Advance(.05f, 5, true, true, true, false) || !hold.Offer(.2f, uncertain)
        || !hold.Advance(.2f, 5, true, false, false, false) || hold.Chosen != RecommendedAction.Defend
        || hold.Phase(3.13f) is < .49f or > .51f || hold.Advance(3.22f, 5, true, false, false, false)
        || hold.Offer(3.23f, uncertain))
        throw new Exception("A late die cannot shift the public choice deadline");
}
Console.WriteLine("PvE 제한·회피 불가·불확실 범위 검증 통과");

foreach (var (width, height) in new[] { (1920f, 1080f), (1280f, 720f), (1024f, 768f), (2560f, 1080f), (800f, 600f) })
{
    var scale = MenuLayout.FitScale(width, height);
    if (scale <= 0 || scale > 1 || MenuLayout.Width * scale > width - 47 || MenuLayout.Height * scale > height - 47)
        throw new Exception($"설정창이 화면을 벗어남: {width} x {height}");
}
Equal(1, MenuLayout.FitScale(1920, 1080), "기준 해상도 설정창 배율");
Console.WriteLine("모드 메뉴 해상도별 화면 경계 검증 통과");

var attackCard = CardAdvisor.Parse("전투 중 공격자 사용 가능\n공격력 +1~6", 2);
if (attackCard != new CardBonus(true, 1, 6, 2)) throw new Exception("공격 카드 범위 해석 실패");
if (CardAdvisor.Parse("전투 중 방어자 사용 가능\n[color=#fff]방어력 +2[/color]", 1) != new CardBonus(false, 2, 2, 1))
    throw new Exception("방어 카드/서식 해석 실패");
foreach (var description in new[] { "공격력 +1~6\n회피 불가", "공격력 +1\n체력 -1", "방어력 +6~1", "공격력 +999",
    "전투 중 방어자 사용 가능 공격력 +3", "공격력 +1%", "공격력 +1~6 이외 효과", "알 수 없음" })
    if (CardAdvisor.Parse(description, 1) != null) throw new Exception($"복합/잘못된 카드 허용: {description}");

static int Bits(params int[] faces) => faces.Aggregate(0, (bits, face) => bits | 1 << face);
// Public rolls fix the attack condition for every role; before revelation search all faces.
var requiredKo = new PreRollCombat(9, 9, 4, 4, 0, 0);
foreach (var role in new[] { 0, 1, 2 })
foreach (var revealed in Enumerable.Range(0, 7))
{
    var thresholdDie = revealed;
    var pair = role == 1 ? CardKoMinimum.Survival(requiredKo, null, thresholdDie)
        : CardKoMinimum.Calculate(requiredKo, null, thresholdDie);
    if (role != 1 && revealed == 0 && (pair != new KoPair(6, 1)
        || CardDiceLayout.Lit(pair, 0, false, default) != Bits(6) || CardDiceLayout.Lit(pair, 1, false, default) != Bits(1)))
        throw new Exception("Pre-roll minimum KO conditions");
    if (revealed > 0
        && CardDiceLayout.Lit(pair, 0, role == 1, default, revealed) != Bits(revealed))
        throw new Exception("Every role must light the revealed roll alone");
    if (role != 1 && revealed is > 0 and < 6 && pair != new KoPair(revealed, 0))
        throw new Exception("Impossible revealed rolls must not reuse pre-roll KO thresholds");
}
// 0.17.2 log at 03:17:47: public attack 5..14, roll 2, target HP9/DEF0.
// Random card gain is not yet resolved: KO can occur, but is not guaranteed.
var loggedRangedKo = new PreRollCombat(9, 9, 5, 14, 0, 0);
var loggedPair = CardKoMinimum.Calculate(loggedRangedKo, null, 2);
if (loggedPair != new KoPair(2, 0)
    || CardKoMinimum.Calculate(loggedRangedKo, null, 2, true) != new KoPair(2, 6))
    throw new Exception("Logged revealed roll must retain unresolved card bounds without claiming impossible KO");
// A higher revealed die relaxes the defender threshold instead of keeping the minimum pair.
if (CardKoMinimum.Calculate(new(9, 5, 4, 4, 0, 0), null, 6) != new KoPair(6, 5))
    throw new Exception("Revealed high roll must recompute defense limit");
Equal(14, CombatAdvisor.FinalDamage(10, 17, 4, false, 3, new(1)), "03:17:25 final damage");
Equal(10, CombatAdvisor.FinalDamage(9, 14, 4, false, 2, default), "03:17:50 final damage");
// A pair lights the faces that meet it on both sides, a rolled attack die its own face alone, and faces the dice cannot show stay dark.
foreach (var row in new[] { 0, 1 })
foreach (var survival in new[] { false, true })
foreach (var dice in new[] { default, DiceFaces.Range(3, 6), DiceFaces.Range(1, 3) })
foreach (var fixedDie in Enumerable.Range(0, 7))
foreach (var pair in new KoPair?[] { null, new(0, 0), new(fixedDie, 0), new(4, 1), new(1, 6), new(3, 5) })
{
    var expected = 0;
    if (row == 0 && fixedDie > 0) expected = Bits(fixedDie);
    else if (pair is { DefenseDie: not 0 } p)
        for (var face = 1; face <= 6; face++)
            if (dice.Contains(face) && (row == 0 ? survival ? face <= p.AttackDie : face >= p.AttackDie : survival ? face >= p.DefenseDie : face <= p.DefenseDie)) expected |= Bits(face);
    if (CardDiceLayout.Lit(pair, row, survival, dice, fixedDie) != expected) throw new Exception($"Lit faces of row {row}, {pair}, die {fixedDie}, survival {survival}");
}
if (CardDiceLayout.Status(null, null, 9) != "계산 정보 부족"
    || CardDiceLayout.Status(new(3, 0), (4, 8), 9) != "KO 불가"
    || CardDiceLayout.Status(new(3, 0), (4, 9), 9) != "보장 조건 없음"
    || CardDiceLayout.Status(new(3, 0), (0, 0), 9) != "KO 불가"
    || CardDiceLayout.Status(new(3, 0), (9, 12), 9, true) != "확정 KO"
    || CardDiceLayout.Status(new(3, 0), (8, 12), 9, true) != "보장 조건 없음"
    || CardDiceLayout.Status(new(3, 0), null, 9) != "계산 정보 부족"
    || CardDiceLayout.Status(new(3, 1), null, 9) != "")
    throw new Exception("Condition-only status or impossible/uncertain distinction mismatch");
var rangeInput = new PreRollCombat(9, 9, 1, 5, 2, 3);
// Certainty must cover every possible die, including unresolved card gains and immunity.
foreach (var hp in new[] { 1, 5, 20 })
foreach (var fixedRoll in Enumerable.Range(0, 7))
foreach (var modifiers in new HitModifiers[] { default, new(Immune: true), new(Bonus: -1), new(Cap: 2), new() { MinimumHp = 1 }, new() { OnHitBonus = 1 } })
foreach (var bonus in new CardBonus?[] { null, new(true, 1, 6, 1), new(false, 1, 6, 1) })
{
    var input = new PreRollCombat(9, hp, 2, 4, 1, 3) { Modifiers = modifiers };
    long min = long.MaxValue, max = long.MinValue;
    foreach (var atk in Enumerable.Range(1, 6).Where(d => fixedRoll == 0 || d == fixedRoll))
    foreach (var def in Enumerable.Range(1, 6))
    {
        var hit = CardKoMinimum.DamageRange(input, bonus, atk, def)!.Value;
        min = Math.Min(min, hit.Min); max = Math.Max(max, hit.Max);
    }
    var bounds = CardKoMinimum.OutcomeRange(input, bonus, fixedRoll);
    if (bounds != (min, max)) throw new Exception("Outcome bounds missed a die/card possibility");
    foreach (var survival in new[] { false, true })
    {
        var pair = survival ? CardKoMinimum.Survival(input, bonus, fixedRoll) : CardKoMinimum.Calculate(input, bonus, fixedRoll);
        var status = CardDiceLayout.Status(pair, bounds, hp, survival);
        if (min < hp && max >= hp && pair is { DefenseDie: 0 })
        {
            var candidate = survival ? CardKoMinimum.Survival(input, bonus, fixedRoll, true) : CardKoMinimum.Calculate(input, bonus, fixedRoll, true);
            if (candidate is not { DefenseDie: > 0 }) throw new Exception("Mixed outcome needs numeric possible conditions");
            var hit = CardKoMinimum.DamageRange(input, bonus, candidate.Value.AttackDie, candidate.Value.DefenseDie)!.Value;
            if (survival ? hit.Min >= hp : hit.Max < hp) throw new Exception("Possible threshold is not achievable");
            if (CardDiceLayout.Status(candidate, bounds, hp, survival) != "") throw new Exception("Possible conditions must not be withheld");
        }
        if ((status == "확정 KO") != (min >= hp) || (status == "KO 불가") != (max < hp))
            throw new Exception("Certain outcome differs by role or ignores immunity/card range");
        if (status is "확정 KO" or "KO 불가")
        {
            // The word needs no faces; on their way into it every defense face answers alike, and the rolled attack die stays.
            var view = CardDiceLayout.View(pair, status, false, survival, modifiers, fixedRoll);
            if (!view.Alone || view.Word != status || view.DefenseLit != ((status == "KO 불가") == survival ? CardDiceLayout.AllFaces : 0)
                || view.AttackLit != (fixedRoll > 0 ? Bits(fixedRoll) : 0) || view.Tone != (status == "확정 KO" ? KoTone.Ko : survival ? KoTone.Live : KoTone.Plain))
                throw new Exception("An unconditional outcome is a word of its own: " + view);
        }
    }
}
{
    // ATK 3 + revealed die 4 against DEF 0: open until the defense die shows, settled once it is public (2 -> 5 damage = KO on 5 HP).
    var open = new PreRollCombat(9, 5, 3, 3, 0, 0); var settled = open with { Modifiers = new HitModifiers { DefenseDice = DiceFaces.Range(2, 2) } };
    if (CardDiceLayout.Status(CardKoMinimum.Calculate(open, null, 4, possible: true), CardKoMinimum.OutcomeRange(open, null, 4), 5) is "확정 KO" or "KO 불가"
        || CardDiceLayout.Status(CardKoMinimum.Calculate(settled, null, 4, possible: true), CardKoMinimum.OutcomeRange(settled, null, 4), 5) != "확정 KO")
        throw new Exception("A revealed defense die must settle the KO status");
}
if (CardDiceLayout.Lit(new(6, 1), 0, true, default) != CardDiceLayout.AllFaces
    || CardDiceLayout.Lit(new(6, 1), 1, true, default) != CardDiceLayout.AllFaces
    || CardDiceLayout.View(new(5, 2), "", false, false, default) != new KoView("KO 가능", KoTone.Ko, CardDiceLayout.AllFaces, Bits(5, 6), CardDiceLayout.AllFaces, Bits(1, 2))
    || CardDiceLayout.View(new(5, 2), "", true, false, default) is not { Word: "KO 가능?", Tone: KoTone.MaybeKo, Alone: false }
    || CardDiceLayout.View(new(2, 4), "", false, true, default, 2) != new KoView("생존 가능", KoTone.Live, CardDiceLayout.AllFaces, Bits(2), CardDiceLayout.AllFaces, Bits(4, 5, 6))
    || CardDiceLayout.View(new(2, 0), "보장 조건 없음", false, true, default, 2) is not { Word: "생존 가능?", Tone: KoTone.MaybeLive, Alone: true }
    || CardDiceLayout.View(null, "계산 정보 부족", false, false, default) is not { Word: "계산 불가", Tone: KoTone.Plain, Alone: true, AttackLit: 0, DefenseLit: 0 }
    || CardKoMinimum.Survival(rangeInput with { MapType = 0 }, null) != null
    || CardKoMinimum.Survival(rangeInput, null, 7) != null
    || CardKoMinimum.Survival(rangeInput, new(false, 5, 1, 1)) != null)
    throw new Exception("Survival role, signs, fallback or validation mismatch");
if (CardKoMinimum.DamageRange(rangeInput, null, 6, 1) != (3L, 8L)
    || CardKoMinimum.DamageRange(rangeInput, new(true, 1, 6, 2), 6, 1) != (4L, 14L)
    || CardKoMinimum.DamageRange(rangeInput, new(false, 1, 6, 2), 6, 1) != (1L, 7L)
    || CardKoMinimum.DamageRange(rangeInput, null, 3, 1) != (1L, 5L)
    || CardKoMinimum.DamageRange(rangeInput with { MapType = 0 }, null, 6, 1) != null
    || CardKoMinimum.DamageRange(rangeInput, null, 0, 1) != null
    || CardKoMinimum.DamageRange(rangeInput, null, 6, 7) != null
    || CardKoMinimum.DamageRange(rangeInput, new(true, 6, 1, 2), 6, 1) != null)
    throw new Exception("Displayed-dice damage bounds/validation mismatch");
var beforeRoll = new PreRollCombat(9, 10, 3, 3, 1, 1);
// The word stays in the middle of the panel while the fighters part (user, 2026-12-23, after its motion had been reported twice): nothing of the
// headers but their height can move it. Beside it the two rows; once the fighters part, the defense faces under it, clear of the game's dice.
foreach (var tag in new[] { 70f, 150f, 200f })
{
    const float half = CardDiceLayout.Face / 2, large = half * CardDiceLayout.Large;
    if (CardDiceLayout.Word(1920, 300, 1) != (960f, 219f) || CardDiceLayout.Word(2560, 400, 4 / 3f) is not { X: 1280, Y: > 291.9f and < 292.1f }) throw new Exception("The word stands in the middle, over the headers");
    for (var face = 1; face <= 6; face++)
    {
        var attack = CardDiceLayout.Place(0, face, tag, 9, -1, 0); var defense = CardDiceLayout.Place(1, face, tag, 9, -1, 0); var parted = CardDiceLayout.Place(1, face, tag, 9, 9, 0);
        if (attack.Y != 0 || defense.Y != 0 || Math.Abs(attack.Scale - 1) > .001f || attack.X + half > -tag / 2 || defense.X - half < tag / 2 || CardDiceLayout.Place(0, face, tag, 9, 9, 0) != attack)
            throw new Exception("A row on either side of the word, the attacker's also once the fighters parted");
        if (Math.Abs(parted.Scale - CardDiceLayout.Large) > .001f || Math.Abs(parted.X) + large > 118 || parted.Y - large < CardDiceLayout.TagHeight / 2 + 12 || parted.Y + large > 151)
            throw new Exception("The defense faces stand under the word and between the dice, 121 from it on either side: " + parted);
        for (var other = 1; other < face; other++)
        {
            var next = CardDiceLayout.Place(1, other, tag, 9, 9, 0);
            if (Math.Abs(next.X - parted.X) < 2 * large && Math.Abs(next.Y - parted.Y) < 2 * large) throw new Exception("Faces under the word must not touch");
        }
        // They leave the row before they come again, and fold into the word from both places.
        if (CardDiceLayout.Place(1, face, tag, 9, CardDiceLayout.Away - .001f, 0) is not { Y: 0, Scale: < .01f } || CardDiceLayout.Place(1, face, tag, 9, CardDiceLayout.Away, 0) is not { Y: > 0, Scale: 0 }
            || CardDiceLayout.Place(1, face, tag, 9, 9, 1) is not { X: 0, Y: 0, Scale: < .001f } || CardDiceLayout.Place(1, face, tag, 9, -1, 1) is not { X: 0, Y: 0, Scale: < .001f })
            throw new Exception("The defense faces go from the row and come under the word");
    }
    if (CardDiceLayout.Place(1, 0, tag, 9, 9, 0) is not { X: 0, Y: 63 }) throw new Exception("A die that only shows 0 stands in the middle");
}
// Motion: from nothing to whole and back, the defense faces answering one after the other, a value gliding from where it is.
for (var side = 0; side < 2; side++)
    for (var face = 0; face <= 6; face++)
        if (CardDiceLayout.Grow(side, face, 0, 0) != 0 || Math.Abs(CardDiceLayout.Grow(side, face, 1, 0) - 1) > .001f || Math.Abs(CardDiceLayout.Grow(side, face, 1, 1)) > .001f) throw new Exception("Faces must come and fold in whole");
if (!(CardDiceLayout.AnswerDelay(4, Bits(1, 2, 3, 4), Bits(1, 2), false) < CardDiceLayout.AnswerDelay(3, Bits(1, 2, 3, 4), Bits(1, 2), false))
    || !(CardDiceLayout.AnswerDelay(3, Bits(1, 2), Bits(1, 2, 3, 4), false) < CardDiceLayout.AnswerDelay(4, Bits(1, 2), Bits(1, 2, 3, 4), false))
    || !(CardDiceLayout.AnswerDelay(3, Bits(3, 4, 5, 6), Bits(5, 6), true) < CardDiceLayout.AnswerDelay(4, Bits(3, 4, 5, 6), Bits(5, 6), true))
    || CardDiceLayout.AnswerDelay(6, Bits(1), CardDiceLayout.AllFaces, false) + .12f > .5f || CardDiceLayout.Answer + CardDiceLayout.Turn > .3f || CardDiceLayout.Kept <= 2.1f || CardDiceLayout.Said <= 2.1f // Read before the hit is decided, and still there then.
    || CardDiceLayout.Shake(0) != 0 || CardDiceLayout.Shake(.2f) != 0 || CardDiceLayout.Shake(.04f) <= 0 || CardDiceLayout.Shake(.12f) >= 0)
    throw new Exception("The answer goes from the band's end inwards and back outwards; the word shakes once");
{
    var fade = new Fade(); fade.Set(1); fade.Go(0, 10, 1, .5f);
    if (fade.Value(10.4f) != 1 || Math.Abs(fade.Value(11) - .5f) > .001f || fade.Value(12) != 0 || fade.End != 11.5f) throw new Exception("A fade waits, glides and ends");
    fade.Go(1, 11, 1);
    if (Math.Abs(fade.Value(11) - .5f) > .001f || fade.Value(12) != 1) throw new Exception("A turned fade goes on from where it is");
}
// The evade faces against a rolled attack die: higher than it, a 6 always; with an evade card's +1 one more; 7 at HP 8 never matters.
{
    var hit = new PreRollCombat(9, 5, 4, 4, 1, 1);
    if (CardDiceLayout.Evade(hit, 4) != new KoView("생존 가능", KoTone.Live, CardDiceLayout.AllFaces, Bits(4), CardDiceLayout.AllFaces, Bits(5, 6))
        || CardDiceLayout.Evade(hit with { Modifiers = new() { DodgeBonus = 1 } }, 4).DefenseLit != Bits(4, 5, 6)
        || CardDiceLayout.Evade(hit, 6).DefenseLit != Bits(6)
        || CardDiceLayout.Evade(hit with { Hp = 20 }, 4) is not { Word: "KO 불가", Tone: KoTone.Live, Alone: true, DefenseLit: CardDiceLayout.AllFaces }
        || CardDiceLayout.Evade(hit with { Modifiers = new() { DodgeDice = DiceFaces.Range(1, 3) } }, 4) is not { Word: "확정 KO", Tone: KoTone.Ko, Alone: true, DefenseLit: 0 }
        || CardDiceLayout.Evade(hit with { Hp = hit.AttackMax + 4, AttackMin = 0, Modifiers = new() { DodgeDice = DiceFaces.Range(1, 3) } }, 4) is not { Word: "생존 가능?", Tone: KoTone.MaybeLive, Alone: true, DefenseLit: 0 }
        || CardDiceLayout.Evade(hit with { Modifiers = new() { DiceUnsupported = true } }, 4) is not { Word: "계산 불가", Tone: KoTone.Plain, Alone: true, DefenseLit: 0 }
        || CardDiceLayout.Evade(hit with { Modifiers = new() { Airbag = true } }, 4) is not { Word: "KO 불가" })
        throw new Exception("The faces that evade");
}
if (CardDiceLayout.Final(true, false, "KO 가능?") != ("KO!", KoTone.Ko) || CardDiceLayout.Final(false, true, "생존 가능") != ("생존!", KoTone.Live)
    || CardDiceLayout.Final(false, false, "KO 가능") != ("KO 실패", KoTone.Plain) || CardDiceLayout.Final(false, false, "KO 불가") != ("KO 불가", KoTone.Plain))
    throw new Exception("The word of the decided hit");
// Independent exhaustive verification: every public outcome must KO for a pair.
for (var life = 1; life <= 15; life++)
foreach (var adjustment in new[] { -3, 0, 2 })
foreach (var cap in new[] { 0, 5 })
for (var fixedDie = 0; fixedDie <= 6; fixedDie++)
{
    var input = new PreRollCombat(9, life, 2, 5, -1, 3)
        { Modifiers = new(adjustment, cap) };
    var expected = new KoPair(fixedDie, 0);
    var widest = 0; // Draft A (2026-11-06): the guaranteed rectangle with the most faces, the lower attack die on a tie.
    for (var attackDie = fixedDie == 0 ? 1 : fixedDie; attackDie <= (fixedDie == 0 ? 6 : fixedDie); attackDie++)
    {
        var limit = 0;
        for (var defenseDie = 1; defenseDie <= 6; defenseDie++)
        {
            var allKo = true;
            for (var atk = 2; atk <= 5; atk++)
            for (var def = -1; def <= 3; def++)
            for (var gain = 1; gain <= 6; gain++)
            {
                var damage = Math.Max(0, Math.Max(1, atk + gain + attackDie - def - defenseDie) + adjustment);
                if (cap > 0) damage = Math.Min(cap, damage);
                allKo &= damage >= life;
            }
            if (allKo) limit = defenseDie;
        }
        var size = (fixedDie == 0 ? 7 - attackDie : 1) * limit;
        if (size > widest) { expected = new(attackDie, limit); widest = size; }
    }
    if (CardKoMinimum.Calculate(input, new(true, 1, 6, 2), fixedDie) != expected)
        throw new Exception("KO pair exhaustive mismatch");
}
if (CardKoMinimum.Calculate(beforeRoll, null) != CardKoMinimum.Calculate(beforeRoll, new(true, 0, 0, 0))
    || CardKoMinimum.Calculate(beforeRoll with { MapType = 0 }, null) != null
    || CardKoMinimum.Calculate(beforeRoll, new(false, 1, 3, 1))
        != CardKoMinimum.Calculate(beforeRoll with { DefenseMin = beforeRoll.DefenseMin + 3,
            DefenseMax = beforeRoll.DefenseMax + 3 }, null)
    || CardKoMinimum.Calculate(beforeRoll, null, 7) != null)
    throw new Exception("KO pair validity/baseline failed");
var pairInput = new PreRollCombat(9, 9, 4, 4, 0, 0);
if (CardKoMinimum.Calculate(pairInput, null) != new KoPair(6, 1)
    || CardKoMinimum.Calculate(pairInput, null, 5) != new KoPair(5, 0)
    || CardKoMinimum.Calculate(pairInput with { Hp = 8 }, null, 6) != new KoPair(6, 2))
    throw new Exception("KO pair preview/revealed transition failed");
if (!CardKoMinimum.RevealedDie(1, true, 6) || CardKoMinimum.RevealedDie(1, false, 6)
    || CardKoMinimum.RevealedDie(2, true, 6) || CardKoMinimum.RevealedDie(1, true, 7))
    throw new Exception("Hidden roll/final total mistaken for a revealed die");
// Rolled card values replace a side's range only from inside it.
var rangedInput = new PreRollCombat(9, 8, 4, 9, 1, 3) { Modifiers = new(0, 0) };
if (CardKoMinimum.WithRolled(rangedInput, (6, 2)) != rangedInput with { AttackMin = 6, AttackMax = 6, DefenseMin = 2, DefenseMax = 2 }
    || CardKoMinimum.WithRolled(rangedInput, (12, 2)) != rangedInput with { DefenseMin = 2, DefenseMax = 2 }
    || CardKoMinimum.WithRolled(rangedInput, (null, 5)) != rangedInput || CardKoMinimum.WithRolled(rangedInput, null) != rangedInput)
    throw new Exception("Rolled card values must narrow only from inside the public range");
// The information boundary: a local defender gets rolled values and a played Powerful Attack only once its choice is made;
// a local attacker gets rolled values only once its cards are locked (step 4 on); a spectator always.
for (var step = 0; step <= 6; step++)
    foreach (var chosen in new[] { false, true })
    if (CardKoMinimum.SeesRolled(0, step, chosen) != step >= 4 || CardKoMinimum.SeesRolled(1, step, chosen) != (chosen && step == 5) || !CardKoMinimum.SeesRolled(2, step, chosen))
        throw new Exception("Rolled card values reach only viewers with nothing left to choose, step " + step);
if (!CardKoMinimum.SeesBoost(0, false) || CardKoMinimum.SeesBoost(1, false) || !CardKoMinimum.SeesBoost(1, true) || !CardKoMinimum.SeesBoost(2, false) || CardKoMinimum.SeesRolled(3, 6, true) || CardKoMinimum.SeesBoost(3, true))
    throw new Exception("A played Powerful Attack reaches the attacker, spectators and a defender who has chosen; an unknown viewer sees neither");
// The fight of 2026-12-23, 22:28: HP 5, attack 12 and a 2, defense cards of 5 to 15 that had rolled 9, damage taken +2. A 1 was not sure
// to survive while the cards were a range, and it did survive.
var defended = rangedInput with { Hp = 5, AttackMin = 12, AttackMax = 12, DefenseMin = 10, DefenseMax = 20 }; defended = defended with { Modifiers = new HitModifiers(2) };
if (CardKoMinimum.Shown(defended, null, 2, true, false) is not { BestCase: false, Pair: { DefenseDie: 2 } }
    || CardKoMinimum.Shown(CardKoMinimum.WithRolled(defended, (12, 14)), null, 2, true, false) is not { BestCase: false, Pair: { DefenseDie: 1 } })
    throw new Exception("After the choice the rolled defense cards decide which faces survive");
Console.WriteLine("KO pairs: exhaustive worst-case outcomes, revealed rolls, caps and visibility guards passed.");
var shadow = CardAdvisor.FromConfig(10008, 1, 1, new[] { 3, 3, 1 }, 0, 0, 2)!.Value;
if (!shadow.PreventCounter || shadow.Min != 3 || shadow.Max != 3)
    throw new Exception("Native shadow effect missing");
if (CardAdvisor.FromConfig(10008, 1, 1, new[] { 7, 9, 1 }, 0, 0, 2) is not { Min: 7, Max: 9 }
    || CardAdvisor.FromConfig(99999, 2, 2, new[] { 2, 4 }, 0, 0, 1) != new CardBonus(false, 2, 4, 1))
    throw new Exception("Live values/new additive content must not be hard-coded");
if (CardAdvisor.FromConfig(10009, 1, 1, new[] { 5, 5, 10010 }, 0, 0, 2) != new CardBonus(true, 5, 5, 2)
    || CardAdvisor.FromConfig(10009, 1, 1, new[] { 7, 9, 10010 }, 0, 0, 2) != new CardBonus(true, 7, 9, 2)
    || CardAdvisor.FromConfig(10009, 2, 2, new[] { 5, 5, 10010 }, 0, 0, 2) != null
    || CardAdvisor.FromConfig(10010, 1, 1, new[] { 6, 6, 50 }, 0, 0, 2) != new CardBonus(true, 6, 6, 2) { FinalPercent = 50 }
    || CardAdvisor.FromConfig(10010, 1, 1, new[] { 6, 6, 0 }, 0, 0, 2) != null
    || CardAdvisor.FromConfig(10010, 1, 1, new[] { 6, 6, 101 }, 0, 0, 2) != null
    || CardAdvisor.FromConfig(10010, 2, 2, new[] { 6, 6, 50 }, 0, 0, 2) != null)
    throw new Exception("Known later-hand side effect must not suppress this hit, and the final-ATK percent must be kept");
foreach (var id in new[] { 10009, 99999 })
    if (CardAdvisor.FromConfig(id, 1, 1, new[] { 3, 3, 1 }, 0, 0, 2) != null)
        throw new Exception("Extra parameter semantics must not be guessed");
// Card 10013 (2026-11-14): ATK +3, no counter, the target's DEF -3; the logged hit, ATK 42 + 3 + die 2 against DEF 4 - 3 +
// die 3 with a mark (+1), dealt 44. A DEF below the debuff spans the stop at 0 (12) and no stop (14).
var roar = CardAdvisor.FromConfig(10013, 1, 1, new[] { 3, 3, 1, 1261203, -9, -3 }, 0, 0, 2);
if (roar != new CardBonus(true, 3, 3, 2) { PreventCounter = true, TargetDefense = 3 }
    || CardAdvisor.FromConfig(10013, 1, 1, new[] { 3, 3, 1, 1261299, -9, -3 }, 0, 0, 2) != null
    || CardAdvisor.FromConfig(10013, 1, 1, new[] { 3, 3, 1, 1261203, -9, 3 }, 0, 0, 2) != null
    || CardAdvisor.FromConfig(10013, 2, 2, new[] { 3, 3, 1, 1261203, -9, -3 }, 0, 0, 2) != null
    || CardAdvisor.FromConfig(10014, 1, 1, new[] { 3, 3, 1, 1261203, -9, -3 }, 0, 0, 2) != null
    || CardKoMinimum.DamageRange(new PreRollCombat(9, 40, 42, 42, 4, 4) { Modifiers = new HitModifiers(1) }, roar, 2, 3) != (44L, 44L)
    || CardKoMinimum.DamageRange(new PreRollCombat(9, 40, 10, 10, 1, 1), roar, 2, 3) != (12L, 14L)
    || CardKoMinimum.DamageRange(new PreRollCombat(9, 40, 10, 10, 1, 1), new CardBonus(false, 2, 2, 1) { TargetDefense = 3 }, 2, 3) != null
    || CardPlanner.Choose(new(true, 200, 42, new[] { 1d }, 4, 4), new CardBonus?[] { roar }, 2) is not { Kind: PlanKind.Damage } roared || Math.Abs(roared.Then.Damage - roared.Now.Damage - 6) > .1)
    throw new Exception("Card 10013's DEF debuff on its target");
// Card 10010: final ATK (die included) +50 %, a half rounded up as the server did on 2026-11-11 (27 -> 41, 21 -> 32);
// another percent spans half-up..ceiling, and a second card adds nothing (2026-12-23: ATK 34 + die 6 with two of them was 60).
var once = new FinalBoost(50, 1); var twice = once.Plus(50);
if (once.Apply(27) != (41L, 41L) || once.Apply(21) != (32L, 32L) || once.Apply(8) != (12L, 12L) || default(FinalBoost).Apply(7) != (7L, 7L)
    || new FinalBoost(30, 1).Apply(11) != (14L, 15L) || twice != once || twice.Apply(40) != (60L, 60L) || once.Plus(30) != once
    || default(FinalBoost).Plus(50) != once || once.Plus(0) != once || new FinalBoost(0, 1).Valid || new FinalBoost(50, 2).Valid || !default(FinalBoost).Valid
    || once.Before(41) != 27 || once.Before(32) != 21 || once.Before(40) != null
    || CardKoMinimum.DamageRange(new PreRollCombat(9, 20, 1, 1, 0, 0), new CardBonus(true, 0, 0, 2) { FinalPercent = 50 }, 6, 1) != (10L, 10L)
    || CardKoMinimum.DamageRange(new PreRollCombat(9, 20, 1, 1, 0, 0) { Boost = once }, null, 6, 1) != (10L, 10L)
    || CardKoMinimum.DamageRange(new PreRollCombat(9, 20, 1, 1, 0, 0) { Boost = once }, new CardBonus(true, 0, 0, 2) { FinalPercent = 50 }, 6, 1) != (10L, 10L)
    || CardKoMinimum.DamageRange(new PreRollCombat(9, 20, 1, 1, 0, 0) { Boost = new(0, 1) }, null, 6, 1) != null)
    throw new Exception("Final-ATK boost rounding or bounds");
// A rolled value after the thrown die is the one whose boosted total the server sent: 24 + die 3 = 27 -> 41.
if (CardKoMinimum.WithRolled(new PreRollCombat(9, 52, 22, 27, 2, 2) { Boost = once }, (once.Before(41) - 3, 2)) is not { AttackMin: 24, AttackMax: 24 })
    throw new Exception("A boosted rolled value must be recovered from the server's total");
{
    // Card advice: 3 + 6 + die 6 = 15 -> 22.5 rounds up to 23, which knocks out 22 HP; a boost already used counts for a plain card alike.
    var powerful = CardPlanner.Choose(new(true, 22, 3, new[] { 1d }, 0, 0), new CardBonus?[] { new CardBonus(true, 6, 6, 2) { FinalPercent = 50 } }, 2)!.Value;
    var plain = CardPlanner.Choose(new(true, 22, 3, new[] { 1d }, 0, 0) { Boost = once }, new CardBonus?[] { new CardBonus(true, 6, 6, 2) }, 2)!.Value;
    if (powerful.Cards != 1 || powerful.Then.Damage != CardAdvisor.BeforeRoll(22, 9, 0, false, default, once).ExpectedDamage || powerful.Then != plain.Then
        || CardAdvisor.BeforeRoll(22, 9, 0, false, default, once).KnockoutChance <= 0)
        throw new Exception("Final-ATK card advice must count the rounded-up total");
    // The boosted total is the damage, while the dodge roll still compares against the raw die.
    var six = new HitModifiers { AttackDice = DiceFaces.Range(6, 6) };
    foreach (var (boost, high, total) in new[] { (once, false, 23), (once, true, 23) })
    {
        var direct = CombatAdvisor.Calculate(new CombatInput(22, total, 6, 0) { Modifiers = six }, false);
        if (CardAdvisor.BeforeRoll(22, 9, 0, true, six, boost, high) != (direct.Recommendation == RecommendedAction.Dodge ? direct.Dodge : direct.Defend))
            throw new Exception("Final-ATK boost must damage with the boosted total and judge the dodge by the raw die: " + total);
    }
    // Defend/dodge advice for viewers who know the boost: 21 + die 6 = 27 -> 41, the same hit as a plain 35 + 6.
    if (VisibleCombatAdvisor.Calculate(new VisibleCombat(9, 30, 21, 21, 6, 2, 2, true) { Boost = once })
        != VisibleCombatAdvisor.Calculate(new VisibleCombat(9, 30, 35, 35, 6, 2, 2, true))
        || VisibleCombatAdvisor.Calculate(new VisibleCombat(9, 30, 21, 21, 6, 2, 2, true) { Boost = new(0, 1) }) != null)
        throw new Exception("Defend/dodge advice must count a known final-ATK boost");
}
if (CardAdvisor.FromConfig(10008, 1, 1, new[] { 3, 3, 1 }, 1, 0, 2) != null
    || CardAdvisor.FromConfig(10008, 1, 1, new[] { 3, 3, 2 }, 0, 0, 2) != null)
    throw new Exception("Unknown schema accepted");
if (typeof(VisibleAdvice).GetProperty("Details") != null) throw new Exception("방어 추가 설명 데이터가 남아 있음");
foreach (var map in new[] { 0, 1, 2, 3, 5, 7, 8, 11, 99 })
    if (CardAdvisor.Valid(beforeRoll with { MapType = map })) throw new Exception("PvP/미확인 모드 카드 추천 노출");
if (!CardAdvisor.Valid(beforeRoll) || CardAdvisor.Valid(beforeRoll with { Hp = 0 }) || CardAdvisor.Valid(beforeRoll with { AttackMax = 2 }))
    throw new Exception("잘못된 입력 상한 미적용");
Console.WriteLine("Native card schema, live values, compound protection and PvE limits passed.");

var quick = VisibleCombatAdvisor.Calculate(new(9, 8, 3, 3, 5, 4, 4, true))!.Value;
// The evade shows the HP a failed one loses, a range over the public ATK, and 0 when no dodge face can fail.
if (VisibleCombatAdvisor.Calculate(new(9, 20, 3, 5, 2, 0, 0, true))!.Value is not { Evading: { Damage: "5~7", Risk: 0, Escapes: true } }
    || VisibleCombatAdvisor.Calculate(new(9, 8, 3, 3, 3, 4, 4, true) { Modifiers = new() { DodgeDice = DiceFaces.Range(4, 6) } })!.Value
        is not { Evading: { Damage: "0", Risk: 0, Escapes: false } })
    throw new Exception("회피 실패 시 피해 표시 오류");
if (uncertain.Recommendation != RecommendedAction.Defend || blockedDodge.Recommendation != RecommendedAction.Defend)
    throw new Exception("불확실/회피 불가 상태의 단일 추천 누락");
var compact = AdviceText.Quick("예상 피해 1.5\nKO 0%");
if (compact.Contains("<b>"))
    throw new Exception("게임 POP 글꼴에 합성 굵기가 중복 적용됨");
if (compact.Contains("<img") || compact.Contains("♥") || compact.Split('\n').Length != 2)
    throw new Exception("핵심 수치가 두 줄을 넘거나 반복 아이콘이 삽입됨");
if (!AdviceText.Quick("예상 피해 8\nKO 83.33%").Contains("#B5163B") || compact.Contains("#B5163B") || compact.Contains("#FFFFFF"))
    throw new Exception("KO 위험 강조 오류");
Equal(0.5, AdviceText.RecommendationScale(0), "따봉 시작 배율");
Equal(1.1, AdviceText.RecommendationScale(11f / 60), "따봉 확대 정점");
Equal(0.95, AdviceText.RecommendationScale(20f / 60), "따봉 수축");
Equal(1, AdviceText.RecommendationScale(0.5f), "따봉 정착");
Equal(1, AdviceText.RecommendationScale(60), "반복 흔들림 없음");
Console.WriteLine("두 줄 요약·위험 강조·추천 제한·칩 추천 모션 키프레임 검증 통과");

// Highlight numbers in the original text, never inside encoded entities (e.g. · → &#183;).
foreach (var plain in new[] {
    "방어 추천 · 방어자 기준\n방어 예상 피해 5.5\n회피 예상 피해 7.5",
    "기본 규칙 · 특수 효과 제외\n내 KO 0% → 83.3%",
    "é © · ' \" & <img src='https://example.com/183'/> &#183; &#xB7; 😀",
    "피해 -1,2~3,4 · KO 0~100%" })
{
    var markup = AdviceText.Quick(plain);
    var parsed = System.Xml.Linq.XElement.Parse("<root>" + markup + "</root>");
    if (parsed.Value != plain || parsed.Descendants("img").Any())
        throw new Exception("빠른 요약의 엔티티/원문 보존 또는 마크업 주입 방지 실패");
}
if (!AdviceText.Quick("방어 추천 · 방어자 기준").Contains("추천 · 방어자")
    || !AdviceText.Quick("기본 규칙 · 특수 효과 제외 😀").Contains("· 특수 효과 제외 😀"))
    throw new Exception("유니코드 문자를 불필요한 숫자 엔티티로 변환함");
Console.WriteLine("가운데점·특수문자·숫자 엔티티 서식 회귀 검증 통과");

Equal(0, AdviceText.Reveal(-1), "등장 전 투명");
Equal(0, AdviceText.Reveal(0), "등장 시작");
Equal(0.75, AdviceText.Reveal(0.08f), "호버 감속");
Equal(1, AdviceText.Reveal(0.16f), "호버 종료");
Equal(1, AdviceText.Reveal(10, 0.22f), "메뉴 애니메이션 정착");
for (var i = 0; i < 100; i++)
    if (AdviceText.Reveal(i / 100f) > AdviceText.Reveal((i + 1) / 100f))
        throw new Exception("등장 모션이 역행함");
Console.WriteLine("메뉴·호버 등장 모션 경계 및 단조 증가 검증 통과");

var encounter = new EncounterInput(9, 10, 3, 2, 9, 0, 0, false);
var harmless = EncounterAdvisor.Calculate(encounter)!.Value;
if (harmless.Attack != true || harmless.SelfKoMin != 0 || harmless.SelfKoMax != 0)
    throw new Exception("반격 없는 상대의 공격 추천/자기 피해 오류");
var dangerous = EncounterAdvisor.Calculate(new(9, 1, 0, 0, 100, 20, 20, true))!.Value;
if (dangerous.Attack != false || dangerous.SelfKoMin <= 0 || dangerous.EnemyKoMax != 0)
    throw new Exception("치명적 반격 상대에게 놓아주기 추천 실패");
var defeated = EncounterAdvisor.Calculate(new(9, 1, 20, 0, 1, 20, 0, true))!.Value;
Equal(1, defeated.EnemyKoMax, "방어 시 상대 확정 KO");
Equal(0, defeated.SelfKoMin, "상대 KO 시 반격 없음");
// 15 strictly higher defending dice plus the game's 6/6 exception survive: 16/36.
Equal(16d / 36, defeated.SelfKoMax, "생존한 상대에게만 반격 확률 적용");
foreach (var myHp in new[] { 1, 3, 10 })
foreach (var enemyHp in new[] { 1, 4, 10 })
foreach (var myAtk in new[] { 0, 3, 10 })
foreach (var enemyAtk in new[] { 0, 3, 10 })
{
    var input = new EncounterInput(9, myHp, myAtk, 0, enemyHp, enemyAtk, 0, true);
    var result = EncounterAdvisor.Calculate(input)!.Value;
    if (result != EncounterAdvisor.Calculate(input) || result.SelfKoMin < 0 || result.SelfKoMax > 1
        || result.EnemyKoMin < 0 || result.EnemyKoMax > 1 || result.SelfKoMin > result.SelfKoMax
        || result.EnemyKoMin > result.EnemyKoMax) throw new Exception("조우 확률 범위/결정성 오류");
    if (result.Attack == null) throw new Exception("지원되는 조우에서 단일 추천 누락");
    foreach (var dodge in new[] { false, true })
    {
        var outgoing = CardAdvisor.BeforeRoll(enemyHp, myAtk, 0, dodge);
        if (outgoing.KnockoutChance < result.EnemyKoMin - 1e-6 || outgoing.KnockoutChance > result.EnemyKoMax + 1e-6)
            throw new Exception("회피 조건에 따른 조우 확률 범위 누락");
    }
}
var tiedEncounter = EncounterAdvisor.Calculate(encounter with {
    Counter = true, Modifiers = new(Immune: true), EnemyModifiers = new(Immune: true) })!.Value;
if (tiedEncounter.Attack != false) throw new Exception("조우 득실 동률에서 놓아주기 추천 누락");
foreach (var map in new[] { 0, 1, 2, 3, 5, 7, 8, 11, 99 })
    if (EncounterAdvisor.Calculate(encounter with { MapType = map }) != null)
        throw new Exception("PvP/알 수 없는 맵에서 조우 추천 허용");
foreach (var invalid in new[] { encounter with { Hp = 0 }, encounter with { EnemyHp = 0 },
    encounter with { Attack = -1 }, encounter with { EnemyAttack = 1001 },
    encounter with { Defense = -1001 }, encounter with { EnemyDefense = 1001 } })
    if (EncounterAdvisor.Calculate(invalid) != null) throw new Exception("조우 입력 범위 검증 실패");
if (harmless.Quick.Split('\n').Length != 2 || !harmless.Quick.EndsWith('%'))
    throw new Exception("조우 요약 두 줄/확률 뒤 부가 문구 제거 실패");
if (MenuLayout.Help("BattleStatus").Title != "전투 상태"
    || !MenuLayout.Help("ActionAdvice").Body.Contains("놓아주기")) throw new Exception("설정 기능 연결 안내 누락");
Console.WriteLine("조우 단일 공격·놓아주기/득실 동률·반격 생존 조건·PvE 제한 검증 통과");

// Independent 36-outcome oracle: first choose a response for each revealed attack die,
// then average its six defender dice. Never choose after seeing the defender's roll.
ChoiceStats EnumerateExchange(int hp, int attack, int defense, bool canDodge)
{
    double total = 0, ko = 0, safe = 0;
    for (var a = 1; a <= 6; a++)
    {
        var block = Enumerable.Range(1, 6).Select(d => Math.Min(hp, Math.Max(1, attack + a - defense - d))).ToArray();
        var evade = Enumerable.Range(1, 6).Select(d => d > a || d == 6 && a == 6 ? 0 : Math.Min(hp, attack + a)).ToArray();
        var blockKo = block.Count(d => d == hp);
        var evadeKo = evade.Count(d => d == hp);
        var chosen = canDodge && (evadeKo < blockKo || evade.Sum() == 0 && block.Sum() > 0) ? evade : block;
        total += chosen.Sum(); ko += chosen.Count(d => d == hp); safe += chosen.Count(d => d == 0);
    }
    return new(total / 36, ko / 36, safe / 36);
}
var oracleCases = 0;
foreach (var hp in new[] { 1, 2, 5, 10, 100 })
foreach (var atk in new[] { 0, 1, 4, 10, 20 })
foreach (var def in new[] { -4, 0, 3, 10 })
foreach (var dodge in new[] { false, true })
{
    var expected = EnumerateExchange(hp, atk, def, dodge);
    var actual = CardAdvisor.BeforeRoll(hp, atk, def, dodge);
    Equal(expected.ExpectedDamage, actual.ExpectedDamage, "36결과 체력 손실");
    Equal(expected.KnockoutChance, actual.KnockoutChance, "36결과 KO");
    Equal(expected.NoDamageChance, actual.NoDamageChance, "36결과 무피해");
    if (actual.ExpectedDamage > hp || actual.ExpectedDamage < 0) throw new Exception("초과 피해가 기대값에 포함됨");
    oracleCases++;
}
Console.WriteLine($"독립 36결과 열거 {oracleCases}개 조건: HP 제한·사전 선택·KO·무피해 일치");

Equal(2, CombatAdvisor.Calculate(new(2, int.MaxValue, 6, int.MinValue)).Defend.ExpectedDamage, "정수 오버플로 방지");
Equal(1, CombatAdvisor.Calculate(new(2, 0, 6, 0)).Dodge.NoDamageChance, "0공격 무피해");
foreach (var input in new[] { new CombatInput(1, 1, 1, 0, int.MinValue, int.MaxValue), new CombatInput(1, 1, 1, 0, 2, 1) })
{
    try { CombatAdvisor.Calculate(input); throw new Exception("과대/역전 보정 범위를 허용함"); }
    catch (ArgumentOutOfRangeException) { }
}
foreach (var (chance, expected) in new[] { (0d, "0%"), (1d, "100%"),
    (0.00001, "<1%"), (0.99999, ">99%"), (1d / 36, "3%"), (5d / 6, "83%") })
    if (CombatAdvisor.WholePercent(chance) != expected) throw new Exception("확률 반올림/경계 표기 오류");
Console.WriteLine("오버플로·확률 경계 검증 통과");

var tied = VisibleCombatAdvisor.Calculate(new(9, 100, 5, 5, 1, 4, 4, true))!.Value;
if (tied.Recommendation != RecommendedAction.Defend)
    throw new Exception("완전 동률 시 방어 추천 누락");
var weaklyBetter = VisibleCombatAdvisor.Calculate(new(9, 100, 5, 6, 1, 10, 10, true))!.Value;
if (weaklyBetter.Recommendation != RecommendedAction.Defend)
    throw new Exception("동률 시나리오가 포함된 일관된 방어 우위 누락");
var dodgeBetter = VisibleCombatAdvisor.Calculate(new(9, 1, 3, 3, 2, 20, 20, true))!.Value;
if (dodgeBetter.Recommendation != RecommendedAction.Dodge || quick.Recommendation != RecommendedAction.Defend
    || uncertain.Recommendation != RecommendedAction.Defend) throw new Exception("방어자 단일 추천/회피 불가 표제 오류");
// The buttons' and the observer panel's figures: a landing hit's damage with its overkill kept (2 to 9 at HP 5), 0 where the Airbag chip takes it, and whether an
// evade can come out of it.
{
    var figures = VisibleCombatAdvisor.Calculate(new(9, 5, 3, 5, 4, 0, 0, true))!.Value;
    if (figures.Defending is not { Low: 1, High: 8 } || Math.Abs(figures.Defending.Risk - 3d / 6) > 1e-9 /* 2, 3 or 4 faces of 6 by the ATK */ || figures.Evading != new ChoiceFigures(4d / 6, 7, 9, true))
        throw new Exception("Own choice figures: " + figures.Defending + " " + figures.Evading);
    var airbag = VisibleCombatAdvisor.Calculate(new(9, 5, 3, 5, 4, 0, 0, true) { Modifiers = new() { Airbag = true } })!.Value;
    if (airbag.Defending is not { Low: 0, High: 5 } || airbag.Evading is not { Risk: 0, Low: 0, High: 0 }) throw new Exception("The Airbag takes a hit over the HP: " + airbag.Defending + " " + airbag.Evading);
    if (VisibleCombatAdvisor.Calculate(new(9, 5, 3, 5, 4, 0, 0, false))!.Value.Evading != null
        || VisibleCombatAdvisor.Calculate(new(9, 5, 3, 5, 4, 0, 0, true) { Modifiers = new() { DodgeBonus = 4 } })!.Value.Evading is not { Escapes: false, Damage: "0", Risk: 0 }) throw new Exception("An evade that is not there, or never fails");
    // The user's fight of 2026-12-24: HP 6, ATK 10 and an attack die of 4 against DEF 1 with an unrolled +3~10. The card's rolls count
    // evenly (10 of 48 are a KO), where the best roll alone read 0 %; and an evade that fails on a 1 only is then the safer choice.
    var card = VisibleCombatAdvisor.Calculate(new(4, 6, 10, 10, 4, 4, 11, true))!.Value;
    var evade = VisibleCombatAdvisor.Calculate(new(4, 6, 13, 13, 1, 4, 11, true))!.Value;
    if (card is not { Recommendation: RecommendedAction.Defend, Defending: { Damage: "1~9" }, Evading: { Damage: "14", Escapes: true } }
        || CombatAdvisor.WholePercent(card.Defending.Risk) != "21%" || CombatAdvisor.WholePercent(card.Evading!.Value.Risk) != "67%"
        || evade.Recommendation != RecommendedAction.Dodge || CombatAdvisor.WholePercent(evade.Evading!.Value.Risk) != "17%")
        throw new Exception("An unrolled card counts by its best roll: " + card + " " + evade);
    // Two cards do not roll their sum evenly: +1~2 and +1~2 on DEF 0 are 2, 3, 3 or 4, and only the 2 with a 1 on the die loses HP 3 to a 6.
    var two = VisibleCombatAdvisor.Calculate(new(4, 3, 3, 3, 3, 2, 4, true), CardPlanner.Stat(2, 4, new CardBonus[] { new(false, 1, 2, 1), new(false, 1, 2, 1) }))!.Value;
    if (Math.Abs(two.Defending.Risk - 1d / 24) > 1e-9) throw new Exception("Two cards rolled as one even range: " + two.Defending.Risk);
}
if (quick.Defending is not { Damage: "1~3", Risk: 0 } || quick.Evading is not { Damage: "8" } || CombatAdvisor.WholePercent(quick.Evading!.Value.Risk) != "83%")
    throw new Exception("관전 패널 피해·KO 수치 오류");
// Defending survives only a 6 here (KO 5/6) while a dodge survives a 5 or 6 (KO 4/6), so dodge (2026-11-20); one more
// DEF makes defending survive a 5 too (KO 4/6), an equal chance, which defends.
var survivable = VisibleCombatAdvisor.Calculate(new(9, 5, 7, 7, 4, 1, 1, true))!.Value;
var equalChance = VisibleCombatAdvisor.Calculate(new(9, 5, 7, 7, 4, 2, 2, true))!.Value;
if (survivable.Recommendation != RecommendedAction.Dodge)
    throw new Exception("회피가 더 잘 사는데 방어 추천");
if (equalChance.Recommendation != RecommendedAction.Defend)
    throw new Exception("생존 확률이 같은데 회피 추천");
Console.WriteLine("방어자 단일 추천·양쪽 우위·동률 방어·회피 불가 표제 검증 통과");

// Independent integer six-roll oracle for uncertain stats: every ATK and DEF of the range counts the same.
var singleChoiceCases = 0;
foreach (var hp in new[] { 1, 2, 5, 10, 100 })
foreach (var atkMin in new[] { 0, 4, 10 })
foreach (var defMin in new[] { -2, 0, 8 })
foreach (var die in Enumerable.Range(1, 6))
foreach (var canDodge in new[] { false, true })
{
    int blockKo = 0, evadeKo = 0, blockLoss = 0, evadeLoss = 0;
    for (var atk = atkMin; atk <= atkMin + 3; atk++)
    for (var def = defMin; def <= defMin + 3; def++)
    {
        var block = Enumerable.Range(1, 6).Select(d => Math.Min(hp, Math.Max(1, atk + die - def - d))).ToArray();
        var evade = Enumerable.Range(1, 6).Select(d => d > die || d == 6 && die == 6 ? 0 : Math.Min(hp, atk + die)).ToArray();
        blockKo += block.Count(d => d >= hp); evadeKo += evade.Count(d => d >= hp); blockLoss += block.Sum(); evadeLoss += evade.Sum();
    }
    var expected = canDodge && (evadeKo < blockKo || evadeLoss == 0 && blockLoss > 0) ? RecommendedAction.Dodge : RecommendedAction.Defend;
    var actual = VisibleCombatAdvisor.Calculate(new(9, hp, atkMin, atkMin + 3, die, defMin, defMin + 3, canDodge))!.Value;
    if (actual.Recommendation != expected || Math.Abs(actual.Defending.Risk - blockKo / 96d) > 1e-9
        || canDodge != (actual.Evading != null) || canDodge && Math.Abs(actual.Evading!.Value.Risk - evadeKo / 96d) > 1e-9)
        throw new Exception($"단일 추천 독립 열거 불일치: {hp}/{atkMin}/{defMin}/{die}/{canDodge}");
    singleChoiceCases++;
}
Console.WriteLine($"방어·회피 {singleChoiceCases}개 조건: 독립 주사위 열거·회피가 더 잘 살 때만 회피·항상 한쪽 추천 검증 통과");

foreach (var scale in new[] { 0.75f, 1f, 1.5f })
{
    var size = 72 * scale;
    var anchor = BattleStatusLayout.CounterAnchor(-23, -16, 500, size);
    var moved = BattleStatusLayout.CounterAnchor(77, 34, 500, size);
    if (Math.Abs(moved.X - anchor.X - 100) > 0.001f || Math.Abs(moved.Y - anchor.Y - 50) > 0.001f)
        throw new Exception("반격 표시 이동 종속 실패");
    if (!(anchor.X < 477 && anchor.X + size > 477 && anchor.Y < -16 && anchor.Y + size > -16))
        throw new Exception("반격 아이콘이 DEFENSE 우상단 모서리에 겹치지 않음");
    var attack = BattleStatusLayout.CounterAnchor(-23, -16, 500, size, true);
    if (!(attack.X < -23 && attack.X + size > -23 && attack.Y == anchor.Y)
        || Math.Abs(attack.X + size / 2 + anchor.X + size / 2 - 2 * (-23 + 250)) > 0.001f)
        throw new Exception("공격자 반격 아이콘이 ATTACK 좌상단에 좌우 대칭으로 겹치지 않음");
}
Console.WriteLine("반격 아이콘 방어 우상단·공격 좌상단 대칭 겹침·배율·헤더 이동 종속 검증 통과");

float counterSince = -1;
foreach (var (visible, time, expected) in new[] {
    (false, 0f, false), (true, 1f, false), (true, 1.74f, false),
    (true, 1.75f, true), (true, 3f, true), // One uninterrupted visible period.
    (false, 3.1f, false), (true, 4f, false), (false, 4.5f, false), // Cancel while waiting.
    (true, 8f, false), (true, 8.74f, false), (true, 8.75f, true) })
    if (BattleStatusLayout.CounterReady(visible, time, ref counterSince) != expected)
        throw new Exception($"반격 등장 0.75초 지연/취소 오류: {visible}/{time}");
counterSince = -1; // Target change/cleanup starts a new wait even if the next header is visible.
if (BattleStatusLayout.CounterReady(true, 9f, ref counterSince))
    throw new Exception("반격 새 대상 대기 초기화 실패");
Console.WriteLine("반격 0.75초 지연·유지·대기 중 숨김 취소·재등장/대상 변경 검증 통과");
// Both fight actors' counters pop together: the second within the gap is silent, a later one sounds again.
if (!BattleStatusLayout.CounterSoundFree(10f, float.NegativeInfinity) || BattleStatusLayout.CounterSoundFree(10.4f, 10f)
    || BattleStatusLayout.CounterSoundFree(11.49f, 10f) || !BattleStatusLayout.CounterSoundFree(11.5f, 10f))
    throw new Exception("반격음 중복 방지 간격 오류");
Console.WriteLine("반격음 1.5초 안 중복 재생 방지 검증 통과");

foreach (var name in new[] { "折鶴", "漢字", "中文", "한글漢字", "Player鶴42", "〇", "\uF900", "\U00020000", "\U00030000" })
    if (!FieldNameText.HasHan(name)) throw new Exception("한자 닉네임 감지 실패");
foreach (var name in new[] { "", "Tse06", "DDockson", "한글닉", "ひらがな", "カタカナ", "123", "😀", "\U00017000", "\ud800" })
    if (FieldNameText.HasHan(name)) throw new Exception("한자 없는 닉네임의 기본 폰트 변경");
Console.WriteLine("필드 닉네임: 한자·호환/확장 한자·혼합 감지, 한글/영문/가나/이모지 제외 검사 통과");
