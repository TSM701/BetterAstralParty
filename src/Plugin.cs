using BetterAstralParty.Observability;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace BetterAstralParty;

[BepInPlugin(Guid, Name, Version)]
public sealed class Plugin : BasePlugin
{
    public const string Guid = "kr.betterastralparty.mod";
    public const string Name = "BetterAstralParty";
    public const string Version = "2027.1.0-dev.5";
    public const int InstallBundleProtocol = 1;
    public const string UpdateProtocol = "5";
    public const string SettingsSchema = "1";

    internal static ConfigEntry<bool> ActionAdvice { get; private set; } = null!;
    internal static ConfigEntry<bool> KoDiceTarget { get; private set; } = null!;
    internal static ConfigEntry<bool> UseRealNames { get; private set; } = null!;
    internal static ConfigEntry<bool> PingDetails { get; private set; } = null!;
    internal static ConfigEntry<bool> GroupHand { get; private set; } = null!;
    internal static ConfigEntry<bool> BattleStatus { get; private set; } = null!;
    internal static ConfigEntry<bool> ShushuShield { get; private set; } = null!;
    internal static ConfigEntry<bool> ShushuDefendLock { get; private set; } = null!;
    internal static ConfigEntry<bool> AutoThanks { get; private set; } = null!;
    internal static ConfigEntry<bool> AutoThanksDelay { get; private set; } = null!;
    internal static ConfigEntry<float> AutoThanksMinDelay { get; private set; } = null!;
    internal static ConfigEntry<float> AutoThanksMaxDelay { get; private set; } = null!;
    internal static ConfigEntry<bool> CustomFrameOn { get; private set; } = null!;
    internal static ConfigEntry<int> CustomFrame { get; private set; } = null!;
    internal static ConfigEntry<bool> SendAllLikes { get; private set; } = null!;
    internal static ConfigEntry<bool> PickBuyAll { get; private set; } = null!;
    internal static ConfigEntry<string> PickBuyAllPresets { get; private set; } = null!;
    internal static ConfigEntry<bool> RoomCopy { get; private set; } = null!;
    internal static ConfigEntry<bool> RememberRoom { get; private set; } = null!;
    internal static ConfigEntry<bool> InviteGuard { get; private set; } = null!;
    internal static ConfigEntry<string> RememberedRoom { get; private set; } = null!;
    internal static ConfigEntry<bool> AutoLanguageKorean { get; private set; } = null!;
    internal static ConfigEntry<bool> ReceivedLikes { get; private set; } = null!;
    internal static ConfigEntry<bool> PrepSkillInfo { get; private set; } = null!;
    internal static ConfigEntry<bool> PlayerTab { get; private set; } = null!;
    internal static ConfigEntry<bool> PlayerTabHand { get; private set; } = null!;
    internal static ConfigEntry<bool> PlayerTabRole { get; private set; } = null!;
    internal static ConfigEntry<bool> PlayerTabSkill { get; private set; } = null!;
    internal static ConfigEntry<bool> BotMarker { get; private set; } = null!;
    internal static ConfigEntry<bool> CharacterRoles { get; private set; } = null!;
    internal static ConfigEntry<bool> IndicatorFade { get; private set; } = null!;
    internal static ConfigEntry<bool> IndicatorHide { get; private set; } = null!;
    internal static ConfigEntry<string> IndicatorDisplay { get; private set; } = null!;
    internal static ConfigEntry<bool> IndicatorDetails { get; private set; } = null!;
    internal static ConfigEntry<bool> DicePin { get; private set; } = null!;
    internal static ConfigEntry<bool> UnknownHelpSeen { get; private set; } = null!;
    internal static ConfigEntry<string> HomeMenuPosition { get; private set; } = null!;
    internal static ConfigEntry<bool> EncounterAdvice { get; private set; } = null!;
    internal static ConfigEntry<bool> DefenseAdvice { get; private set; } = null!;
    internal static ConfigEntry<bool> CardAdvice { get; private set; } = null!;
    internal static ConfigEntry<string> CardAdviceAttack { get; private set; } = null!; // CardAim's names.
    internal static ConfigEntry<string> CardAdviceDefend { get; private set; } = null!;
    internal static ConfigEntry<bool> ShootingStarShow { get; private set; } = null!;
    internal static ConfigEntry<bool> KoCardHover { get; private set; } = null!;
    internal static ConfigEntry<bool> KoSpectator { get; private set; } = null!;
    internal static ConfigEntry<bool> KoBestCase { get; private set; } = null!;
    internal static ConfigEntry<bool> StatusHand { get; private set; } = null!;
    internal static ConfigEntry<bool> StatusEffects { get; private set; } = null!;
    internal static ConfigEntry<bool> CounterIcons { get; private set; } = null!;
    internal static ConfigEntry<bool> ShushuMaster { get; private set; } = null!;
    internal static ConfigEntry<bool> CounterSound { get; private set; } = null!;
    internal static ConfigEntry<bool> CounterAnimation { get; private set; } = null!;
    internal static ConfigEntry<bool> SuppressNotices { get; private set; } = null!;
    internal static ConfigEntry<bool> PingFocus { get; private set; } = null!;
    internal static ConfigEntry<bool> ReplaySaveLimit { get; private set; } = null!;
    internal static ConfigEntry<bool> BlacklistLimit { get; private set; } = null!;
    internal static ConfigEntry<bool> SkillCheck { get; private set; } = null!;
    internal static ConfigEntry<bool> OldReplays { get; private set; } = null!;
    internal static ConfigEntry<bool> FreeCameraRotation { get; private set; } = null!;
    internal static ConfigEntry<bool> FightPip { get; private set; } = null!;
    internal static ConfigEntry<bool> FightPipStartFull { get; private set; } = null!;
    internal static ConfigEntry<bool> FightPipOwnStartFull { get; private set; } = null!;
    internal static ConfigEntry<string> FightPipPlace { get; private set; } = null!;
    internal static ConfigEntry<bool> FightPipTutorialDone { get; private set; } = null!;
    internal static ConfigEntry<float> FightPipOpacity { get; private set; } = null!;
    internal static ConfigEntry<float> MiniSlimeOpacity { get; private set; } = null!;
    internal static ConfigEntry<bool> UpdateNotifications { get; private set; } = null!;
    internal static ConfigEntry<bool> AutomaticChecks { get; private set; } = null!;
    internal static ConfigEntry<bool> FinalDamage { get; private set; } = null!;
    internal static ConfigEntry<bool> AirbagShow { get; private set; } = null!;
    internal static ConfigEntry<bool> AirbagStand { get; private set; } = null!;
    internal static ConfigEntry<bool> PlayerIndicators { get; private set; } = null!;
    internal static ConfigEntry<bool> MonsterSkills { get; private set; } = null!;
    internal static ConfigEntry<string> WalkDirection { get; private set; } = null!;
    internal static ConfigEntry<bool> FieldZoom { get; private set; } = null!;
    internal static ConfigEntry<bool> DiagnosticLogging { get; private set; } = null!;
    internal static ConfigEntry<bool> MuteUnfocused { get; private set; } = null!;
    internal static ConfigEntry<bool> SettingsAutoKeep { get; private set; } = null!;
    internal static ConfigEntry<float> IndicatorFadeStrength { get; private set; } = null!;
    internal static ConfigEntry<float> IndicatorFadeDistance { get; private set; } = null!;
    internal static ConfigEntry<float> FoldedHandOpacity { get; private set; } = null!;
    internal static ConfigEntry<float> ZoomSensitivity { get; private set; } = null!;
    internal static ConfigEntry<float> IndicatorHideDistance { get; private set; } = null!;
    internal static ConfigEntry<float> ZoomOutLimit { get; private set; } = null!;
    internal static ConfigEntry<float> FreeCameraSpeed { get; private set; } = null!;
    internal static BepInEx.Configuration.ConfigFile Settings { get; private set; } = null!;
    internal static SettingsFile SettingsFile { get; private set; } = null!;

    // Every setting back to its first-install value. A few defaults were derived at bind time from older
    // settings for upgrades; recompute those from the reset values, as a fresh installation would.
    internal static void ResetAllSettings()
    {
        SettingsFile.Hold();
        try
        {
            // The language last read at the home is no choice of the player's.
            foreach (var entry in Settings.Values) if (entry != AutoLanguageKorean) entry.BoxedValue = entry.DefaultValue;
            FinalDamage.Value = ActionAdvice.Value;
            KoDiceTarget.Value = ActionAdvice.Value;
            ShushuShield.Value = BattleStatus.Value;
            ShushuDefendLock.Value = ShushuShield.Value;
            IndicatorDisplay.Value = IndicatorHide.Value ? "HideFar" : "Native";
        }
        finally { SettingsFile.Release(); }
    }
    internal static ConfigEntry<bool> MatchFocus { get; private set; } = null!;
    internal static ConfigEntry<string> InputAttention { get; private set; } = null!;
    internal static ConfigEntry<bool> InputAttentionSound { get; private set; } = null!;
    internal static ConfigEntry<bool> WindowRatio { get; private set; } = null!;
    internal static ConfigEntry<bool> WindowSize { get; private set; } = null!;
    internal static ConfigEntry<bool> BackgroundFrameLimit { get; private set; } = null!;
    internal static ConfigEntry<string> WindowSizeSaved { get; private set; } = null!;
    internal static DiagnosticLog Diagnostics { get; private set; } = null!;
    internal static ConfigEntry<float> UiScale { get; private set; } = null!;
    internal static ConfigEntry<float> Opacity { get; private set; } = null!;
    internal static ConfigEntry<float> IndicatorHeight { get; private set; } = null!;
    internal static ConfigEntry<string> Language { get; private set; } = null!;
    internal static ConfigEntry<string> UpdateChannel { get; private set; } = null!;
    internal static ConfigEntry<bool> AutoDownload { get; private set; } = null!;
    internal static ConfigEntry<bool> ApplyAfterExit { get; private set; } = null!;
    private static UpdatePreferencesBridge? _updatePreferences;
    internal static void PollUpdatePreferences() => _updatePreferences?.Poll(Automatic);
    internal static AutomaticUpdates Automatic { get; private set; } = new(Updating.UpdateDownloads.Production());
    internal static ReleaseUpdates Updates { get; } = ReleaseUpdates.Production(Version, ReleaseChannel.Stable);
    internal static PrivateReleaseSession? UpdateSession { get; private set; }
    internal static BepInEx.Logging.ManualLogSource Logger { get; private set; } = null!;
    internal static CatalogGuard? Catalogs { get; private set; }
    private static bool _catalogWarningShown;

    internal static MinimalEventLog? MinimalDiagnostics { get; private set; }
    private DiagnosticPhase _diagnosticLoadPhase;

    // Main-thread JIT time and methods at the start of Load, so the load's own share is logged (2026-11-18).
    private static (TimeSpan Time, long Methods) _loadJit;

    public override void Load()
    {
        _loadJit = (System.Runtime.JitInfo.GetCompilationTime(true), System.Runtime.JitInfo.GetCompiledMethodCount(true));
        if (!StartupGuard.TryClaimLaunch()) return;
        // BAP runs on every launch the shared loader makes, so mods that select themselves by their own launch entry can
        // still run together with it (user-decided 2026-11-07). AstralParty-Vanilla.cmd leaves a short-lived request to
        // start once without BAP; other mods are never touched. Mod.cmd's request only names the route now.
        var vanilla = StartupGuard.ConsumeLaunchRequest(StartupGuard.VanillaRequestName);
        var modRequest = StartupGuard.ConsumeLaunchRequest(StartupGuard.LaunchRequestName);
        if (vanilla == "request-fresh")
        {
            StartupGuard.RecordLaunchDecision(false, "vanilla", vanilla);
            Log.LogInfo("BAP OFF for this launch (AstralParty-Vanilla.cmd); shared loader and other mods are unchanged.");
            return;
        }
        var route = modRequest == "request-fresh" ? "mod-request"
            : Environment.GetCommandLineArgs().Contains("--bap-compatibility-checked", StringComparer.Ordinal) ? "arguments" : "steam";
        StartupGuard.RecordLaunchDecision(true, route, modRequest);
        Log.LogInfo("BAP ON for this launch (" + route + ").");
        StartupGuard.Begin(Version, Path.GetDirectoryName(Paths.BepInExRootPath)!, previousSafe => SafeModeNotice.Ask(previousSafe, global::BetterAstralParty.InputAttention.FindWindow()));
        Run();
    }

    internal void Run()
    {
        try
        {
            MinimalDiagnostics = DiagnosticOwner.Start(
                Path.GetDirectoryName(Paths.BepInExRootPath)!, false,
                Version, typeof(Plugin).Module.ModuleVersionId.ToString("N"), () => Diagnostics?.Flush());
            if (!DiagnosticHub.Bind(MinimalDiagnostics)) { MinimalDiagnostics.Dispose(); MinimalDiagnostics = null; }
            AppDomain.CurrentDomain.ProcessExit += (_, _) => MinimalDiagnostics?.Stop(DiagnosticEndReason.ProcessExitCallback);
            AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            {
                DiagnosticHub.Failure(DiagnosticFeature.Loader, DiagnosticPhase.None, args.IsTerminating ? DiagnosticCode.UnhandledTerminating : DiagnosticCode.UnhandledNonTerminating, args.ExceptionObject as Exception);
                DiagnosticHub.FlushSoon();
            };
            System.Threading.Tasks.TaskScheduler.UnobservedTaskException += (_, args) =>
                DiagnosticHub.Failure(DiagnosticFeature.Loader, DiagnosticPhase.None, DiagnosticCode.UnobservedManaged, args.Exception);
        }
        catch { Log.LogWarning("Minimal local diagnostic setup unavailable."); }
        try { LoadCore(); }
        catch (Exception ex)
        {
            DiagnosticHub.Failure(DiagnosticFeature.Loader, _diagnosticLoadPhase, DiagnosticCode.Unknown, ex);
            DiagnosticHub.FlushSoon();
            throw; // Preserve the loader's existing failure handling.
        }
    }

    private void LoadStage(DiagnosticPhase phase)
    {
        _diagnosticLoadPhase = phase;
        DiagnosticHub.Stage(DiagnosticFeature.Loader, phase, DiagnosticOutcome.Begin);
    }

    private static void BindSettings(ConfigFile Config)
    {
        ActionAdvice = Config.Bind("일반", "활성화", true, "[설정 창: 행동 추천 / Settings: Action Advice] PvE 공격·놓아주기, 방어·회피와 카드 조합을 추천합니다. / Recommends Attack or Let Go, Defend or Evade, and card combinations in PvE.");
        FinalDamage = Config.Bind("화면", "최종 피해 표시", ActionAdvice.Value, "[설정 창: 최종 피해 / Settings: Final Damage] 양쪽 선택이 끝나면 서버가 정한 피해를 보여줍니다. / Shows the final damage from the server once both sides have chosen.");
        // Preserve the previously effective indicator state on the first upgrade only.
        KoDiceTarget = Config.Bind("화면", "KO 최소 조건 표시", ActionAdvice.Value,
            "[설정 창: KO 주사위 조건 / Settings: KO Dice Target] KO·생존에 필요한 주사위 눈을 밝게 보여줍니다. / Lights up the dice faces needed to KO or survive.");
        UseRealNames = Config.Bind("화면", "캐릭터 본명 표시", true, "[설정 창: 이름 표기 / Settings: Name Style] 캐릭터를 본명으로 표시합니다. OFF는 이명입니다. / Shows characters by name; OFF shows them by title.");
        PingDetails = Config.Bind("화면", "카드 확대 팝업", true, "[설정 창: 핑 상세 보기 / Settings: Ping Details] 카드·칩 핑을 클릭하면 이미지와 설명을 엽니다. / Click a card or chip ping to open its image and details.");
        GroupHand = Config.Bind("화면", "손패 기능별 정렬", false, "[설정 창: 손패 묶기 / Settings: Group Hand] 필드 손패를 기능별로 모읍니다. OFF는 기본 배치입니다. / Groups field cards by function; OFF uses the game's default layout.");
        BattleStatus = Config.Bind("화면", "전투 공개 상태", true, "[설정 창: 전투 상태 / Settings: Battle Status] 전투 HP 아래에 공개 손패 장수·효과와 플레이어·몬스터의 반격 가능 여부를 표시합니다. / Shows public hand counts and effects below HP in battle, and whether players and monsters can counterattack.");
        ShushuShield = Config.Bind("화면", "슈슈 쉴드 표시", BattleStatus.Value, "[설정 창: 슈슈 쉴드 효과 / Settings: Shiyu-Shiyu Shield Effect] 전투 중 캐릭터에 슈슈 쉴드 효과를 표시합니다. / Shows Shiyu-Shiyu Shield effects on characters in battle.");
        ShushuDefendLock = Config.Bind("화면", "슈슈 쉴드 방어 제한", ShushuShield.Value, "[설정 창: 슈슈 쉴드 방어 잠금 / Settings: Shiyu-Shiyu Shield Defend Lock] 쉴드가 있는 내가 방어자이면 방어 버튼·방어 카드를 잠급니다. / Locks Defend and defense cards when you are the defender and have a shield.");
        AutoThanks = Config.Bind("편의", "자동 감사합니다", true, "[설정 창: 감사합니다 자동 전송 / Settings: Auto Thanks] 게임 기본 감사합니다 추천을 추천마다 한 번 전송합니다. / Sends the game's Thanks suggestion once each time it appears.");
        CustomFrameOn = Config.Bind("화면", "사용자 정의 프레임 사용", false, "[게임 설정: 화면 설정 > 주사율 > 사용자 정의 / Game settings: Display > Refresh Rate > Custom] V-Sync가 꺼져 있을 때 게임 프레임을 아래 수로 제한합니다. 게임이 저장하는 선택은 바꾸지 않습니다. / While V-Sync is off, limits the game's frame rate to the number below without changing the choice the game saves.");
        CustomFrame = Config.Bind("화면", "사용자 정의 프레임", 240, new ConfigDescription("사용자 정의 프레임 수(30~999)입니다. / The custom frame rate (30-999).", new AcceptableValueRange<int>(CustomFrameRatePlan.Min, CustomFrameRatePlan.Max)));
        AutoThanksDelay = Config.Bind("편의", "자동 감사합니다 무작위 지연", true, "[설정 창: 감사합니다 자동 전송 > 무작위 지연 / Settings: Auto Thanks > Random Delay] 자동 전송을 지연 범위 안에서 무작위로 늦춥니다. / Delays each automatic send by a random time within the Delay Range.");
        // The Delay Range (user-chosen 2026-12-13, draft 다 with the paper plane in artifacts/cc/thanks-range-drafts): seconds from
        // the frame the recommendation is first seen, 0-4.8 in 0.1 steps; AutoThanksUi.Range clamps and orders what it reads.
        AutoThanksMinDelay = Config.Bind("편의", "자동 감사합니다 최소 지연", 0.8f, new ConfigDescription(
            "[설정 창: 무작위 지연 > 지연 범위 / Settings: Random Delay > Delay Range] 감사 핑이 뜬 뒤 자동 전송까지 기다리는 가장 짧은 시간(초)입니다. / The shortest wait in seconds from the Thanks ping to the automatic send.",
            new AcceptableValueRange<float>(0f, 4.8f)));
        AutoThanksMaxDelay = Config.Bind("편의", "자동 감사합니다 최대 지연", 3f, new ConfigDescription(
            "[설정 창: 무작위 지연 > 지연 범위 / Settings: Random Delay > Delay Range] 감사 핑이 뜬 뒤 자동 전송까지 기다리는 가장 긴 시간(초)입니다. 감사 핑은 5초 뒤 사라집니다. / The longest wait in seconds from the Thanks ping to the automatic send; the ping disappears after 5 seconds.",
            new AcceptableValueRange<float>(0f, 4.8f)));
        SendAllLikes = Config.Bind("편의", "좋아요 일괄 전송", true, "[설정 창: 좋아요 일괄 전송 / Settings: Send All Likes] 게임 결과 화면의 확인 버튼 위 버튼을 누르면 다른 플레이어 모두에게 좋아요를 보냅니다. / A button above Confirm on the results screen sends likes to every other player when pressed.");
        ReceivedLikes = Config.Bind("편의", "받은 좋아요 표시", true, "[설정 창: 받은 좋아요 표시 / Settings: Received Likes] 게임 결과 화면 카드마다 받은 좋아요를 보낸 사람의 캐릭터 아이콘으로 표시합니다. / Shows received likes on each results card as the senders' character icons.");
        PickBuyAll = Config.Bind("편의", "스타 코인 상점 일괄 구매", true, "[설정 창: 골라서 일괄 구매 / Settings: Pick & Buy All] 스타 코인 상점 오른쪽 아래에 무료 일괄 수령과 골라서 구매 버튼을 둡니다. 골라서 구매는 상품 목록에서 고른 상품을 한 번에 사고, 무료 일괄 수령은 무료 상품을 바로 받습니다. / Adds Claim All Free and Pick & Buy at the bottom right of the Star Coin Store. Pick & Buy buys every item you select at once, and Claim All Free collects the free ones.");
        PickBuyAllPresets = Config.Bind("편의", "골라서 구매 기억", "", "[내부 / Internal] 골라서 구매 카드에서 켜 둔 프리셋(1 무료, 2 배지, 3 50% 이상 할인, 4 전부)입니다. 다음 카드는 이 프리셋의 상품을 미리 체크합니다. 그날 상품이 없는 프리셋은 그대로 둡니다. 비어 있으면 아무것도 체크하지 않습니다. 모든 설정 초기화 때 비워집니다. / The presets (1 Free, 2 Badges, 3 50%+ Off, 4 All) turned on in the Pick & Buy window; their items are already selected the next time it opens. A preset with no items that day stays on. If empty, nothing is selected. Reset All Settings clears it.");
        RoomCopy = Config.Bind("편의", "방 ID·비밀번호 복사", true, "[설정 창: 방 ID·비밀번호 복사 / Settings: Copy Room ID & Password] 방 대기 화면의 방 ID와 비밀번호 옆에 복사 버튼을 둡니다. / Puts copy buttons next to the room ID and the password on the room screen.");
        RememberRoom = Config.Bind("편의", "방 설정 기억", true, "[설정 창: 방 설정 기억 / Settings: Remember Room Settings] 방을 만들 때 고른 비밀번호, 맵, 생각 시간, 난이도, 방 태그를 기억해 다음 실행 때 채웁니다. / Remembers the password, map, time limit, difficulty and room tag of your last room and fills them in on the next launch.");
        InviteGuard = Config.Bind("편의", "초대 후 시작 버튼 잠금", true, "[설정 창: 초대 후 시작 버튼 잠금 / Settings: Lock Start After Inviting] PvE에서 초대를 보내고 창이 닫힐 때 마우스가 ‘게임 시작’이나 ‘매칭 시작’ 버튼 위에 있으면 최대 3초간 클릭을 막습니다. 마우스를 버튼 밖으로 옮기면 바로 풀립니다. / In PvE, if the pointer is over ‘Start’ or ‘Start Matchmaking’ when the window closes after an invite, clicks are blocked for up to 3 seconds. Moving the pointer off the button unlocks it immediately.");
        RememberedRoom = Config.Bind("편의", "기억한 방 설정", "", "[내부 / Internal] 방 설정 기억이 저장한 마지막 방 설정(맵, 생각 시간, 게임 속도, 방 태그, 강화, 난이도, 비밀번호)입니다. 비어 있으면 게임 기본값입니다. 모든 설정 초기화 때 비워집니다. / The last room settings Remember Room Settings saved (map, time limit, game speed, room tag, upgrade, difficulty, password). If empty, the game's defaults are used. Reset All Settings clears it.");
        PrepSkillInfo = Config.Bind("화면", "캐릭터 준비 설명", true, "[설정 창: 준비 화면 스킬 설명 / Settings: Prep Screen Skill Info] 준비 화면의 초상화 호버에 공개 스킬·잠재 능력 설명을 표시합니다. / Hover a portrait on the preparation screen to see public skill and Potential descriptions.");
        PlayerTab = Config.Bind("화면", "플레이어 목록 탭", true, "[설정 창: 플레이어 목록 탭 / Settings: Player List Tab] 필드 플레이어 목록 바 아래 탭에 손패 장수·역할·스킬 쿨타임을 표시합니다. / Shows hand count, role and skill cooldown in a tab under each player's bar in the field player list.");
        PlayerTabHand = Config.Bind("화면", "플레이어 목록 탭 손패 장수", true, "[설정 창: 플레이어 목록 탭 > 손패 장수 / Settings: Player List Tab > Hand Count] 플레이어마다 공개 손패 장수를 표시합니다. / Shows each player's public hand count.");
        PlayerTabRole = Config.Bind("화면", "플레이어 목록 탭 역할", true, "[설정 창: 플레이어 목록 탭 > 역할 / Settings: Player List Tab > Role] 게임 내부 분류로 캐릭터 역할을 표시합니다. / Shows character roles from the game's own classification.");
        PlayerTabSkill = Config.Bind("화면", "플레이어 목록 탭 스킬 쿨타임", true, "[설정 창: 플레이어 목록 탭 > 스킬 쿨타임 / Settings: Player List Tab > Skill Cooldown] 액티브 스킬의 남은 턴/전체 턴을 표시합니다. / Shows each active skill's cooldown as turns left/total.");
        BotMarker = Config.Bind("화면", "BOT 표시", true, "[설정 창: BOT 표시 / Settings: BOT Marker] 연결이 끊긴 플레이어의 바에 BOT과 연결 끊김 아이콘을 표시합니다. / Marks a disconnected player's bar with BOT and a disconnect icon.");
        CharacterRoles = Config.Bind("화면", "캐릭터 역할 표시", true, "[설정 창: 역할 표시 / Settings: Role Labels] 게임 내부 분류로 캐릭터 역할을 표시합니다. / Shows character roles from the game's own classification.");
        IndicatorFade = Config.Bind("화면", "줌 아웃 인디케이터 반투명", true, "[설정 창: 줌 아웃 시 불투명도 / Settings: Opacity When Zoomed Out] 필드 줌 아웃 시 플레이어·몬스터 인디케이터의 불투명도를 낮춥니다. / Lowers field player/monster indicator opacity when zoomed out.");
        // Hide When Far became a choice of Indicator Display (2026-11-20); its key stays only to carry the old choice over.
        IndicatorHide = Config.Bind("화면", "원거리 인디케이터 숨김", true, "[이전 설정: 멀면 숨기기 / Old setting: Hide When Far] 인디케이터 표시 방식이 처음 생길 때 그 값을 정합니다. ON은 멀면 숨기기, OFF는 기본입니다. / Sets Indicator Display once when it first appears: ON becomes Hide When Far, OFF Default.");
        IndicatorDisplay = Config.Bind("화면", "인디케이터 표시 방식", IndicatorHide.Value ? "HideFar" : "Native",
            "[설정 창: 인디케이터 표시 방식 / Settings: Indicator Display] 필드 인디케이터를 보여주는 방식입니다. Native: 기본, HideFar: 멀면 숨기기. / How player and monster indicators appear on the field. Native (Default) or HideFar (Hide When Far).");
        IndicatorDisplay.Value = MenuLayout.IndicatorDisplayMode(IndicatorDisplay.Value);
        IndicatorDetails = Config.Bind("화면", "인디케이터 상세 정보 항상 표시", true, "[설정 창: 인디케이터 상세 정보 항상 표시 / Settings: Always Show Indicator Details] 몬스터·플레이어 인디케이터에 공격력·방어력·추가 이동 거리를 항상 표시합니다. OFF는 필드를 길게 누를 때만 표시합니다. / Monster and player indicators always show ATK, DEF and bonus movement; OFF shows them only while you press and hold the field.");
        DicePin = Config.Bind("화면", "주사위 화면 고정", true, "[설정 창: 주사위 화면 고정 / Settings: Pin Dice to Screen] 줌·자유 시점에서도 굴린 주사위를 기본 시점과 같은 화면 위치·크기로 보여줍니다. OFF는 게임 기본처럼 필드 위에 둡니다. / Keeps rolled dice at the default view's position and size while zoomed or in Free Camera; OFF leaves them on the field as in the base game.");
        EncounterAdvice = Config.Bind("전투 추천", "인카운트 추천", true, "[설정 창: 인카운트 추천 / Settings: Encounter Advice] 인카운트 화면에서 손패 카드까지 계산해 공격·놓아주기를 추천합니다. / Recommends Attack or Let Go on the encounter screen, taking the cards in your hand into account.");
        DefenseAdvice = Config.Bind("전투 추천", "방어·회피 추천", true, "[설정 창: 방어·회피 추천 / Settings: Defend/Evade Advice] 방어를 추천하고, 회피로 살 확률이 더 높을 때는 회피를 추천합니다. / Recommends Defend, or Evade when evading gives a better chance to survive.");
        CardAdvice = Config.Bind("전투 추천", "카드 추천", true, "[설정 창: 카드 추천 / Settings: Card Advice] 낼 카드 조합을 추천하고 KO 확률·피해 변화를 보여줍니다. / Recommends which cards to play and shows how they change the KO chance or damage.");
        CardAdviceAttack = Config.Bind("전투 추천", "카드 추천 공격 기준", "Save", "[설정 창: 카드 추천 > 공격할 때 / Settings: Card Advice > When Attacking] 공격할 때 카드를 추천하는 방식입니다. Best: 확률 우선, Save: 카드 아끼기, Both: 둘 다 표시. / How cards are recommended when you attack: Best (Best Chance), Save (Save Cards) or Both (Show Both).");
        CardAdviceDefend = Config.Bind("전투 추천", "카드 추천 방어 기준", "Save", "[설정 창: 카드 추천 > 방어할 때 / Settings: Card Advice > When Defending] 방어할 때 카드를 추천하는 방식입니다. Best: 확률 우선, Save: 카드 아끼기, Both: 둘 다 표시. / How cards are recommended when you defend: Best (Best Chance), Save (Save Cards) or Both (Show Both).");
        foreach (var aim in new[] { CardAdviceAttack, CardAdviceDefend }) aim.Value = CardPlanner.Aim(aim.Value).ToString();
        ShootingStarShow = Config.Bind("전투 추천", "슈팅 스타 표시", true, "[설정 창: 슈팅 스타 표시 / Settings: Shooting Star] 놓아줄 때 몬스터에게 주는 피해와 얻는 스타라이트를 보여줍니다. / Shows the damage dealt to the monster and the Starlight gained if you let it go.");
        KoCardHover = Config.Bind("화면", "KO 카드 호버 조건", true, "[설정 창: 카드 호버 조건 / Settings: Preview on Card Hover] 카드에 마우스를 올리면 카드 사용 후 조건으로 보여줍니다. / Hover a card to see the target as if you had played it.");
        KoSpectator = Config.Bind("화면", "KO 관전 전투 표시", true, "[설정 창: 관전 전투 표시 / Settings: Spectated Battles] 다른 사람 전투에서도 조건을 보여줍니다. / Also shows the target in battles you spectate.");
        KoBestCase = Config.Bind("화면", "KO 최선 표시", false, "[설정 창: 표시할 조건 / Settings: Target to Show] ON은 항상 최선 조건, OFF는 확정 조건을 먼저 보여줍니다. / ON always shows the best-case target; OFF shows the guaranteed one first.");
        StatusHand = Config.Bind("화면", "전투 상태 손패 장수", true, "[설정 창: 손패 장수 / Settings: Hand Count] 양쪽의 공개 손패 장수를 보여줍니다. / Shows the public hand counts of both sides.");
        StatusEffects = Config.Bind("화면", "전투 상태 공개 효과", true, "[설정 창: 공개 효과 아이콘 / Settings: Effect Icons] 양쪽의 공개 효과를 아이콘으로 보여줍니다. 아이콘에 마우스를 올리면 설명이 나옵니다. / Shows the public effects of both sides as icons. Hover an icon for its description.");
        CounterIcons = Config.Bind("화면", "반격 아이콘", true, "[설정 창: 반격 아이콘 / Settings: Counterattack Icons] 인카운트·전투에서 반격 가능 여부를 아이콘으로 보여줍니다. / Shows whether a counterattack is possible in encounters and battles.");
        ShushuMaster = Config.Bind("화면", "슈슈 쉴드 전체", true, "[설정 창: 슈슈 쉴드 / Settings: Shiyu-Shiyu Shield] 슈슈 쉴드 효과와 방어 잠금을 사용합니다. / Turns on the Shiyu-Shiyu Shield effect and Defend Lock.");
        UnknownHelpSeen = Config.Bind("화면", "미반영 효과 도움말 확인함", false, "[내부 / Internal] 미반영 효과 도움말을 한 번 저절로 보여 줬는지 기록합니다. 모든 설정 초기화 때 처음 상태로 돌아갑니다. / Records whether the uncounted-effects help has opened automatically once. Reset All Settings clears it.");
        HomeMenuPosition = Config.Bind("화면", "모드 설정 버튼 위치", "", "[내부 / Internal] 홈 화면 배경 조정 모드에서 옮긴 모드 설정 버튼의 자리(기본 자리에서 떨어진 거리, 홈 화면 단위 x,y)입니다. 비어 있으면 기본 자리입니다. 모든 설정 초기화 때 기본 자리로 돌아갑니다. / Where the Mod Settings button on the home screen was moved in background adjustment mode, as an x,y offset from its default position in home units. If empty, it is at the default position. Reset All Settings clears it.");
        CounterSound = Config.Bind("화면", "반격 표시 소리", true, "[설정 창: 반격 아이콘 > 소리 / Settings: Counterattack Icons > Sound] 인카운트·전투 반격 아이콘에 알림음을 재생합니다. / Plays sounds for the counterattack icons in encounters and battles.");
        CounterAnimation = Config.Bind("화면", "반격 표시 애니메이션", true, "[설정 창: 반격 아이콘 > 애니메이션 / Settings: Counterattack Icons > Animation] 반격 아이콘을 애니메이션으로 표시합니다. OFF는 정적인 아이콘입니다. / Animates the counterattack icons; OFF shows static icons.");
        SuppressNotices = Config.Bind("편의", "시작 공지 자동 열기 방지", true, "[설정 창: 시작 공지 끄기 / Settings: Skip Startup Notice] 로그인 공지가 자동으로 열리지 않게 합니다. / Prevents login notices from opening automatically.");
        ReplaySaveLimit = Config.Bind("편의", "리플레이 보관", true, "[설정 창: 리플레이 저장 한도 해제 / Settings: Remove Replay Save Limit] 리플레이를 개수 제한 없이 저장하고, 저장한 리플레이 사본을 %LOCALAPPDATA%\\BetterAstralParty\\Replays에 따로 둡니다. 게임에서 지워도 사본은 남으며 리플레이 복원으로 되살릴 수 있습니다. / Saves any number of replays and keeps copies in %LOCALAPPDATA%\\BetterAstralParty\\Replays. Copies survive deletion in the game. Use Restore Replays to recover missing replays.");
        BlacklistLimit = Config.Bind("편의", "차단 목록 한도 해제", true, "[설정 창: 차단 목록 한도 해제 / Settings: Remove Blacklist Limit] 차단 목록이 가득 차도 차단할 수 있게 합니다. 추가로 차단한 사람은 %LOCALAPPDATA%\\BetterAstralParty\\Blacklist에 계정별로 저장합니다. / Lets you blacklist players past the game's limit; the extra players are kept per account in %LOCALAPPDATA%\\BetterAstralParty\\Blacklist.");
        SkillCheck = Config.Bind("편의", "이동 전 스킬 확인", false, "[설정 창: 이동 전 스킬 확인 / Settings: Skill Check Before Moving] 스킬을 쓸 수 있는데 이동을 누르면 굴리지 않고 스킬 버튼을 강조합니다. 한 번 더 누르면 이동하며, 한 턴에 한 번만 알려줍니다. / Pressing Move while your skill can still be used highlights the skill button instead of rolling. Press again to move. Reminds you once per turn.");
        PingFocus = Config.Bind("편의", "창 전환 후 핑 모드 해제", true, "[설정 창: Alt+Tab 핑 모드 해제 / Settings: Cancel Ping Mode on Alt+Tab] Alt+Tab 후 남은 핑 선택 모드를 전송 없이 해제합니다. / Cancels ping mode if it is still on after Alt+Tab, without sending a ping.");
        OldReplays = Config.Bind("실험", "구버전 리플레이 재생", false, "[설정 창: 구버전 리플레이 재생 / Settings: Old Version Replays] 전적의 버전이 다른 리플레이도 재생 버튼을 켭니다. 규칙이 달라 도중에 멈추거나 화면이 틀릴 수 있습니다. / Enables the play button for replays from other game versions; the rules have changed since, so they may stop midway or show the wrong outcome.");
        FreeCameraRotation = Config.Bind("실험", "자유 시점 회전", false, "[설정 창: 자유 시점 회전 / Settings: Free Camera Rotation] 자유 시점에서 휠 버튼을 누른 채 끌면 시점을 좌우로 돌리거나 위아래로 기울입니다. 턴 바의 '회전 시점 초기화'나 자유 시점 종료로 원래 각도로 돌아갑니다. / In Free Camera, hold the wheel button and drag to turn the view or tilt it up and down. Reset Angle on the turn bar or leaving Free Camera returns to the default angle.");
        AirbagStand = Config.Bind("화면", "에어백 준비 표시", true, "[설정 창: 에어백 준비 표시 / Settings: Air Bag Indicator] PvE 전투에서 에어백 칩이 있고 에너지가 6 이상인 방어자 앞에 에어백을 보여줍니다. / Shows an airbag in front of the defending character in PvE battles while they have the Air Bag chip and at least 6 energy.");
        AirbagShow = Config.Bind("화면", "에어백 발동 연출", true, "[설정 창: 에어백 발동 연출 / Settings: Air Bag Effect] PvE 전투에서 에어백이 KO를 막으면 KO 대신 하얗게 빛나며 버티는 연출을 보여줍니다. / When Air Bag prevents a KO in a PvE battle, the character glows white and stays standing instead of falling.");
        FightPip = Config.Bind("화면", "전투 PIP", true, "[설정 창: 전투 PIP / Settings: Fight PiP] 전투를 작은 창으로 보여주고 필드는 계속 보고 조작할 수 있게 합니다. 창은 끌어서 옮기고 모서리를 끌어 크기를 바꾸며, 누르면 전체 화면이 됩니다. / Shows fights in a small window so you can keep watching and controlling the field. Drag to move it, drag a corner to resize it, or click it for full screen.");
        FightPipStartFull = Config.Bind("화면", "전투 PIP 전체 화면으로 시작", true, "[설정 창: 관전 전투 시작 화면 / Settings: Spectated Fight Start View] 켜면 경기마다 관전 전투를 전체 화면으로, 끄면 작은 창으로 시작합니다. / ON starts each match with spectated fights in full screen, OFF in the small window.");
        FightPipOwnStartFull = Config.Bind("화면", "전투 PIP 내 전투 전체 화면으로 시작", true, "[설정 창: 내 전투 시작 화면 / Settings: My Fight Start View] 켜면 경기마다 내가 공격하거나 방어하는 전투를 전체 화면으로, 끄면 작은 창으로 시작합니다. / ON starts each match with your own fights in full screen, OFF in the small window.");
        FightPipTutorialDone = Config.Bind("화면", "전투 PIP 안내 완료", false, "[내부 / Internal] 전투 PIP 첫 안내를 끝냈거나 PIP를 이미 쓰는지입니다. 모든 설정 초기화로 다시 나옵니다. / Whether you have finished the first Fight PiP tutorial or already used the PiP. Reset All Settings shows it again.");
        FightPipPlace = Config.Bind("화면", "전투 PIP 자리", "", "[내부 / Internal] 옮기고 크기를 바꾼 전투 PIP 창의 자리(화면 비율로 x,y와 너비)입니다. 비어 있으면 오른쪽 위 처음 자리입니다. 모든 설정 초기화 때 처음 자리로 돌아갑니다. / Position and size of the Fight PiP window after you move or resize it, as x, y and width relative to the screen. If empty, it is at its default position at the top right. Reset All Settings clears it.");
        MiniSlimeOpacity = Config.Bind("화면", "미니 슬라임 불투명도", 1f, new ConfigDescription(
            "[설정 창: 미니 슬라임 불투명도 / Settings: Mini Slime Opacity] 루루의 잠재 능력으로 칸 위에 생기는 미니 슬라임의 불투명도입니다. 100%는 원래대로 보입니다. / Opacity of the Mini Slimes that Lulu's Potential puts on panels; 100% leaves them unchanged.",
            new AcceptableValueRange<float>(0.2f, 1f)));
        FightPipOpacity = Config.Bind("화면", "전투 PIP 불투명도", 1f, new ConfigDescription(
            "[설정 창: PIP 불투명도 / Settings: PiP Opacity] 작은 창 안 전투 장면의 불투명도입니다. 100%는 원래대로 보입니다. / Opacity of the fight inside the small window; 100% leaves it unchanged.",
            new AcceptableValueRange<float>(0.2f, 1f)));
        UpdateNotifications = Config.Bind("업데이트", "업데이트 알림 팝업", true, "새 버전 알림과 변경 내역을 표시합니다. 자동으로 설치할 수 없는 새 버전은 처음 한 번 윈도우 경고창으로 알립니다. / Shows new-version alerts and release notes. A new version that cannot be installed automatically is announced once in a Windows warning.");
        AutomaticChecks = Config.Bind("업데이트", "자동 업데이트 확인", true, "주기적으로 새 버전을 확인합니다. / Periodically checks for new versions.");
        PlayerIndicators = Config.Bind("화면", "필드 버프 표시", true, "[설정 창: 플레이어 인디케이터 / Settings: Player Indicators] 플레이어 이름·HP·공개 효과와 반격 아이콘을 보여줍니다. 효과 아이콘을 클릭하면 설명이 열립니다. / Shows player names, HP, public effects and counterattack icons. Click an effect icon for details.");
        MonsterSkills = Config.Bind("화면", "몬스터 스킬 쿨타임", true, "[설정 창: 몬스터 스킬 쿨타임 / Settings: Monster Skill Cooldowns] 몬스터 이름 옆 시계에 스킬별 쿨타임을 표시합니다. 마우스를 올리면 해당 스킬의 설명이 나옵니다. / Clocks beside monster names show each skill's cooldown. Hover over a clock for that skill's description.");
        WalkDirection = Config.Bind("화면", "이동 방향 강조", "Arrows",
            "[설정 창: 이동 방향 강조 / Settings: Move Direction Highlight] 발밑 이동 방향을 캐릭터보다 위에 그립니다. Off: 끄기, Arrows: 화살표만, Circles: 원과 화살표. / Draws the move directions on top of characters. Off, Arrows (arrows only) or Circles (circles and arrows).");
        WalkDirection.Value = MenuLayout.WalkDirectionMode(WalkDirection.Value);
        FieldZoom = Config.Bind("화면", "필드 휠 줌", true,
            "[설정 창: 휠 줌·자유 시점 / Settings: Wheel Zoom and Free Camera] 필드 휠 줌과 자유 시점 이동을 사용합니다. ‘자유 시점 카메라 종료’로 기본 시점에 돌아갑니다. / Turns on wheel zoom and Free Camera on the field. Exit Free Camera returns to the default view.");
        // 1 keeps the native marker height (face level at the native camera distance); 0 is the character's base.
        IndicatorHeight = Config.Bind("화면", "필드 인디케이터 점 높이", 1f, new ConfigDescription("[설정 창: 인디케이터 높이 / Settings: Indicator Height] 필드 플레이어 인디케이터 점의 높이입니다. 100%는 원래 위치입니다. / Height of the field player indicator marker; 100% is the original position.", new AcceptableValueRange<float>(0f, 1f)));
        UiScale = Config.Bind("화면", "UI 배율", 1.0f, new ConfigDescription("추천·전투 상태 표시의 크기를 조절합니다. / Scales advice and battle status panels.", new AcceptableValueRange<float>(0.75f, 1.5f)));
        // New fill-only setting starts at 100%; do not carry over the old whole-panel opacity.
        Opacity = Config.Bind("화면", "배경 불투명도", 1f, new ConfigDescription("전투 패널 바탕의 불투명도를 0~100%로 조절합니다. / Sets battle panel background opacity from 0% to 100%.", new AcceptableValueRange<float>(0f, 1f)));
        Language = Config.Bind("일반", "언어", "Auto", "모드 안내 언어를 선택합니다. Auto는 게임 메뉴 언어를 따릅니다. / Selects the mod text language. Auto follows the game menu language.");
        AutoLanguageKorean = Config.Bind("일반", "마지막 자동 언어 한국어", false, "[내부 / Internal] 자동 언어가 홈 화면에서 마지막으로 읽은 언어가 한국어인지 기록합니다. 홈 화면을 거치지 않는 재접속에 씁니다. / Whether Auto last read Korean on the home screen, for reconnects that skip the home screen.");
        UpdateChannel = Config.Bind("일반", "업데이트 채널", "Stable",
            "Stable: 릴리즈, PreRelease: 프리 릴리즈, Beta: 비공개 베타. 선택한 채널의 최신 버전을 확인합니다. 비공개 베타는 토큰이 필요합니다. / Stable: Release, PreRelease: Pre-release, Beta: Private Beta. Checks the latest version on the selected channel. Private Beta requires a token.");
        AutoDownload = Config.Bind("업데이트", "자동 다운로드", true, "검증한 새 버전을 자동으로 다운로드합니다. / Automatically downloads verified new versions.");
        // Same key keeps each player's saved choice; protocol 5 applies in game and takes effect at the next launch.
        ApplyAfterExit = Config.Bind("업데이트", "종료 후 적용", true, "다운로드한 업데이트를 바로 적용하고 다음 실행부터 사용합니다. / Applies downloaded updates right away; they take effect on the next launch.");
        DiagnosticLogging = Config.Bind("진단", "충돌 진단 로그", false,
            "[설정 창: 진단 로그 / Settings: Diagnostic Log] 오류·성능·공개 전투 계산의 상세 로그를 기록합니다. / Records detailed error, performance and public battle calculation logs.");

        // Keep the saved key so upgrades preserve each user's existing choice.
        // Default 1: down to 30 % (user-decided 2026-11-20 after testing the even fade, from their own setting).
        IndicatorFadeStrength = Config.Bind("화면", "줌 아웃 반투명 정도", 1f, new ConfigDescription(
            "[설정 창: 줌 아웃 시 불투명도 슬라이더 / Settings: Opacity When Zoomed Out slider] 저장값 0은 가장 흐려졌을 때 불투명도 100%, 1은 30%, 1.43은 0%입니다. / Stored value for the lowest opacity: 0 is 100%, 1 is 30%, 1.43 is 0%.",
            new AcceptableValueRange<float>(0f, 100f / 70f)));
        // Where the zoom-out opacity starts (user-requested 2026-11-20); default 0, from the first zoom-out (user-decided the same
        // day after testing, from their own setting, with a 30 % hide distance and 30 % opacity).
        IndicatorFadeDistance = Config.Bind("화면", "줌 아웃 불투명도 시작 거리", 0f, new ConfigDescription(
            "[설정 창: 적용 거리 / Settings: Start Distance] 줌 아웃 시 불투명도가 낮아지기 시작하는 줌 아웃 거리입니다. 0은 줌 아웃하자마자 낮아집니다. / How far you zoom out before the opacity starts to drop; at 0, it drops as soon as you zoom out.",
            new AcceptableValueRange<float>(0f, 1f)));
        FoldedHandOpacity = Config.Bind("화면", "접힌 손패 불투명도", 0.75f, new ConfigDescription(
            "[설정 창: 접힌 카드 불투명도 / Settings: Folded Card Opacity] 묶여 접힌 카드의 불투명도입니다. / Opacity of the folded cards in a group.",
            new AcceptableValueRange<float>(0f, 1f)));
        ZoomSensitivity = Config.Bind("화면", "휠 줌 감도", 1f, new ConfigDescription(
            "[설정 창: 줌 감도 / Settings: Zoom Sensitivity] 휠 한 칸에 확대·축소되는 양입니다. 100%가 기본입니다. / How much each wheel step zooms in or out; 100% is the default.",
            new AcceptableValueRange<float>(0.1f, 3f)));
        // Default 30 % (user-decided 2026-11-20 after testing the even fade into hiding, from their own setting; 20 % before).
        IndicatorHideDistance = Config.Bind("화면", "인디케이터 숨김 거리", 0.3f, new ConfigDescription(
            "[설정 창: 숨김 거리 / Settings: Hide Distance] 멀면 숨기기에서 인디케이터가 숨는 줌 아웃 거리입니다. / How far you zoom out before Hide When Far hides indicators.",
            new AcceptableValueRange<float>(0f, 1f)));
        ZoomOutLimit = Config.Bind("화면", "최대 줌 아웃", 1f, new ConfigDescription(
            "[설정 창: 최대 줌 아웃 / Settings: Max Zoom-Out] 휠로 멀어질 수 있는 최대 거리입니다. 100%는 필드 전체가 보이는 거리입니다. / How far you can zoom out with the wheel; 100% shows the whole field.",
            new AcceptableValueRange<float>(0f, 1f)));
        FreeCameraSpeed = Config.Bind("화면", "자유 시점 WASD 속도", 1f, new ConfigDescription(
            "[설정 창: WASD 속도 / Settings: WASD Speed] WASD로 자유 시점을 움직이는 속도입니다. 100%가 기본입니다. / How fast WASD moves the Free Camera; 100% is the default.",
            new AcceptableValueRange<float>(0.1f, 3f)));
        SettingsAutoKeep = Config.Bind("일반", "설정 자동 보관", true,
            "[설정 창: 자동 보관 / Settings: Automatic Backup] 설정을 바꿀 때마다 사용자 폴더에 보관합니다. / Backs up settings to the user folder whenever they change.");
        MuteUnfocused = Config.Bind("환경", "비활성 창 음소거", true,
            "[설정 창: 백그라운드 음소거 / Settings: Mute in Background] 다른 창으로 전환하면 소리를 끄고 게임으로 돌아오면 복원합니다. / Mutes the game when you switch to another window and restores the sound when you return.");
        MatchFocus = Config.Bind("환경", "매칭 성사 시 창 포커스", true,
            "[설정 창: 매칭 시 게임 창 띄우기 / Settings: Bring Game to Front on Match] PvE 매칭 성사·방 시작 시 게임 창을 앞으로 가져옵니다. / Brings the game to the front when a PvE match is found or the host starts the game.");
        InputAttention = Config.Bind("환경", "입력 대기 알림", "Taskbar",
            "PvE에서 게임 창이 비활성 상태일 때 입력 대기와 경기 종료를 알립니다. Taskbar: 작업 표시줄, Windows: 알림, Off: 끔. / Alerts you in PvE when your input is needed or the match ends while the game is in the background: Taskbar, Windows or Off.");
        // Same key: migrate 0.18's serialized true/false without losing an OFF preference.
        InputAttention.Value = InputAttentionState.Normalize(InputAttention.Value);
        InputAttentionSound = Config.Bind("환경", "입력 대기 알림 소리", true, "[설정 창: 알림음 / Settings: Alert Sound] 입력 대기나 경기 종료를 알릴 때 Windows 알림음을 한 번 냅니다. / Plays the Windows notification sound once with an input or match-end alert.");
        WindowRatio = Config.Bind("화면", "창 비율 16:9 고정", true, "[설정 창: 창 비율 16:9 고정 / Settings: Lock Window to 16:9] 창모드에서 창 테두리를 끌어도 16:9 비율을 유지합니다. / Keeps the window at 16:9 when you drag its edges.");
        WindowSize = Config.Bind("화면", "창 크기 기억", true, "[설정 창: 창 크기 기억 / Settings: Remember Window Size] 끌어서 바꾼 창 크기를 다음 실행 때 되살립니다. / Restores your resized window on the next launch.");
        BackgroundFrameLimit = Config.Bind("화면", "백그라운드 프레임 제한", false, "[설정 창: 백그라운드 프레임 제한 / Settings: Limit FPS in Background] 다른 창을 쓰는 동안 게임 프레임을 30fps로 제한하고 돌아오면 원래대로 되돌립니다. / Limits the game's frame rate to 30 FPS while another window is active and restores it when you return.");
        WindowSizeSaved = Config.Bind("화면", "마지막 창 크기", "", "창 크기 기억이 되살리는 크기(가로x세로)입니다. 게임 설정이 창 크기를 바꾸면 비워집니다. / The size Remember Window Size restores (width x height); cleared when the game's settings resize the window.");
    }

    private void LoadCore()
    {
        VisibleCombatAdvisor.PveClassifier = RuntimeObject.IsPve;
        LoadStage(DiagnosticPhase.BootstrapGate);
        Logger = Log;
        if (!UpdateStartup.Recover(Path.GetDirectoryName(Paths.BepInExRootPath)!, Version, Updating.UpdateTrust.Production())) { StartupGuard.Stage("BootstrapGate", "Failed"); StartupGuard.Stage("SafeModeNotice", "Recovery" + UpdateStartup.Stop); SafeModeNotice.Tell(SafeModeNotice.Recovery(UpdateStartup.Stop)); StartupGuard.Stopped(); return; }
        DiagnosticHub.Stage(DiagnosticFeature.Loader, DiagnosticPhase.BootstrapGate, DiagnosticOutcome.Completed);
        StartupGuard.Stage("BootstrapGate");
        LoadStage(DiagnosticPhase.Configuration);
        Settings = Config;
        SettingsFile = new SettingsFile(Config, ex => Log.LogWarning("[설정] 저장 실패, 저장될 때까지 다시 시도함 / Settings not saved, trying again: " + ex.GetType().Name));
        if (SettingsFile.RestoreIfMissing(SettingsBackup.Folder, BindSettings,
            ex => Log.LogWarning((ex.Data.Contains("settingsRestored") ? "[설정 보관] 복원 후 정리 실패: " : "[설정 보관] 복원 실패: ")
                + ex.GetType().Name + $" 0x{ex.HResult:X8}"
                + (ex.Data["settingsRollback"] is int rollback ? $" rollback=0x{rollback:X8}" : "")
                + (ex.Data["settingsCleanup"] is int cleanup ? $" cleanup=0x{cleanup:X8}" : ""))))
            Log.LogInfo("[설정 보관] 게임 쪽 설정 파일이 없어 보관본을 복원함");
        BindSettings(Config);
        ModText.Remember(AutoLanguageKorean.Value);
        ModText.Select(Language.Value);
        DiagnosticHub.Stage(DiagnosticFeature.Loader, DiagnosticPhase.Configuration, DiagnosticOutcome.Completed);
        LoadStage(DiagnosticPhase.UpdateReadiness);
        UpdateSession?.Dispose(); UpdateSession = null;
        Automatic.Dispose();
        var updateRoot = Path.GetDirectoryName(Paths.BepInExRootPath)!;
        _updatePreferences = new UpdatePreferencesBridge(Config, AutoDownload, ApplyAfterExit);
        var updateHandoff = new UpdateHandoff(updateRoot, Updating.UpdateTrust.Production());
        Automatic = new(Updating.UpdateDownloads.Production(), updateHandoff, new FileUpdateSafety(updateRoot, _updatePreferences.Save, readiness: updateHandoff.Initialize));
        Automatic.Preferences(AutoDownload.Value, ApplyAfterExit.Value);
        Automatic.Configure(null);
        UpdateSession = PrivateReleaseSession.Production(Updates, Automatic);
        void SelectUpdateChannel()
        {
            var channel = UpdateChannel.Value switch { "Beta" => ReleaseChannel.Beta, "PreRelease" => ReleaseChannel.PreRelease, _ => ReleaseChannel.Stable };
            Updates.SetChannel(channel); Automatic.SetChannel(channel); Automatic.Context(null, Updates.Generation);
        }
        SelectUpdateChannel();
        UpdateChannel.SettingChanged += (_, _) => SelectUpdateChannel();

        DiagnosticHub.Stage(DiagnosticFeature.Loader, DiagnosticPhase.UpdateReadiness, DiagnosticOutcome.Completed);
        StartupGuard.Stage("Updates");
        AppDomain.CurrentDomain.ProcessExit += (_, _) => StartupGuard.SessionEnd();
        if (StartupGuard.SafeMode)
        {
            // Repeated failed starts: no game hooks or UI, only update check/download/apply.
            if (!LoaderRescue.Running) Log.LogWarning($"안전 모드: 시작이 {StartupGuard.Failures}번 연속 실패해 모드 기능을 끄고 업데이트만 확인합니다. / Safe mode after {StartupGuard.Failures} failed starts: features off, updates only.");
            AppDomain.CurrentDomain.ProcessExit += (_, _) => { UpdateSession?.ProcessExiting(); Updates.Dispose(); };
            SafeModeUpdater.Start();
            SettingsFile.Release();
            return;
        }
        System.Threading.Tasks.Task.Run(LoaderRescue.Place);
        // Every setting is bound: the one write of a start, which also gives the file the options it did not have yet.
        SettingsFile.Release();
        // Per-user folder: removal or reinstallation of the mod keeps the evidence. Legacy game-folder copies are still collected.
        Diagnostics = new DiagnosticLog(Path.Combine(StartupGuard.Directory, "Logs"),
            message => Log.LogWarning(message));
        var crashScanStarted = false;
        void UpdateDiagnostics()
        {
            Diagnostics.SetEnabled(DiagnosticLogging.Value,
                $"mod={Version}; runtime={Environment.Version}; loader=ON; executable={Path.GetFileName(Environment.ProcessPath)}");
            MinimalDiagnostics?.SetDetailed(DiagnosticLogging.Value);
            RecordSettings();
            if (Diagnostics.IsRecording) StallWatch.Start();
            if (Diagnostics.IsRecording && !crashScanStarted)
            {
                crashScanStarted = true;
                _ = System.Threading.Tasks.Task.Run(() =>
                {
                    try
                    {
                        Diagnostics.Write("nativeCrash scan begin; historical reports from last 7 days; not a live crash handler");
                        foreach (var line in NativeCrashReport.Read(
                            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Microsoft", "Windows", "WER", "ReportArchive"),
                            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CrashDumps"),
                            Path.GetDirectoryName(Paths.BepInExRootPath)!, DateTime.UtcNow.AddDays(-7)))
                            Diagnostics.Write(line);
                        Diagnostics.Write("nativeCrash scan complete");
                    }
                    catch (Exception ex) { Diagnostics.Error("nativeCrashScan", ex); }
                });
            }
        }
        Config.SettingChanged += (_, _) => UpdateDiagnostics();
        Config.SettingChanged += (_, _) => SettingsBackup.MarkChanged(Environment.TickCount64);
        UpdateDiagnostics();
        AppDomain.CurrentDomain.ProcessExit += (_, _) => { RuntimeObject.FlushLedger(); Diagnostics.SetEnabled(false, ""); };
        AppDomain.CurrentDomain.ProcessExit += (_, _) => { UpdateSession?.ProcessExiting(); Updates.Dispose(); };
        // The verified engine driver keeps updates alive without touching incompatible game UI.
        LoadStage(DiagnosticPhase.PatchRegistration);
        PatchFeature("CoreUi", typeof(EventSystemUpdatePatch));
        try
        {
            LoadStage(DiagnosticPhase.Catalog);
            var gameRoot = Path.GetDirectoryName(Paths.BepInExRootPath)!;
            Catalogs = new CatalogGuard(Path.Combine(gameRoot, "BetterAstralParty.compatibility.json"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    "AppData", "LocalLow", "feimo", "AstralParty_INT", "com.unity.addressables"));
            Catalogs.Verify(DateTime.UtcNow);
            PollCatalogs(DateTime.UtcNow);
            DiagnosticHub.Stage(DiagnosticFeature.Loader, DiagnosticPhase.Catalog, Catalogs == null ? DiagnosticOutcome.Unavailable : Catalogs.Changed ? DiagnosticOutcome.Partial : DiagnosticOutcome.Completed);
        }
        catch (Exception ex)
        {
            Catalogs = null;
            try { DiagnosticHub.Failure(DiagnosticFeature.Loader, DiagnosticPhase.Catalog, DiagnosticCode.Unknown, ex); } catch { }
            try { Diagnostics.Error("catalog", ex); } catch { }
            try { Log.LogWarning($"카탈로그 관찰 불가 · 기능별 검증 유지 / Catalog observation unavailable; feature guards remain active: {ex}"); } catch { }
        }
        LoadStage(DiagnosticPhase.PatchRegistration);
        Diagnostics.Write("patches begin");
        PatchFeature("Notices", typeof(StartupNoticePatch), typeof(LauncherNoticePatch));
        UnityLogTap.Register();
        Diagnostics.Write("patches complete");
        Diagnostics.Write(FormattableString.Invariant($"startup jit_ms={(System.Runtime.JitInfo.GetCompilationTime(true) - _loadJit.Time).TotalMilliseconds:F1}; jit_methods={System.Runtime.JitInfo.GetCompiledMethodCount(true) - _loadJit.Methods}; thread_jit_ms_before_load={_loadJit.Time.TotalMilliseconds:F1}"));
        DiagnosticHub.Stage(DiagnosticFeature.Loader, DiagnosticPhase.PatchRegistration, Compatibility.Allowed("CoreUi") && Compatibility.Allowed("Notices") ? DiagnosticOutcome.Completed : DiagnosticOutcome.Partial);
        StartupGuard.Stage("Patches", Compatibility.Allowed("CoreUi") && Compatibility.Allowed("Notices") ? "Completed" : "Partial");
        Log.LogInfo($"{Name} {Version} 로드됨 — Korean/English, INT/PvE");
    }

    internal static void PollCatalogs(DateTime now)
    {
        if (Catalogs == null) return;
        try
        {
            Catalogs.Poll(now);
            if (!Catalogs.Changed || _catalogWarningShown) return;
            _catalogWarningShown = true;
            Logger.LogWarning("게임 카탈로그 변경 감지 · 실행 유지 / Game catalog changed; continuing with per-feature API guards.");
            DiagnosticHub.Stage(DiagnosticFeature.Loader, DiagnosticPhase.Catalog, DiagnosticOutcome.Partial);
            Diagnostics.Write("catalog changed; advisory only; native feature guards remain active");
        }
        catch (Exception ex)
        {
            Catalogs = null;
            try { DiagnosticHub.Failure(DiagnosticFeature.Loader, DiagnosticPhase.Catalog, DiagnosticCode.Unknown, ex); } catch { }
            try { Diagnostics.Error("catalog", ex); } catch { }
            try { Logger.LogWarning($"카탈로그 관찰 중단 · 실행 유지 / Catalog observation stopped; other features remain active: {ex}"); } catch { }
        }
    }

    private static void PatchFeature(string feature, params Type[] patches)
    {
        var harmony = new Harmony(Guid + "." + feature);
        DiagnosticHook Hook(Type patch) => patch == typeof(EventSystemUpdatePatch) ? DiagnosticHook.CoreUi
            : patch == typeof(StartupNoticePatch) ? DiagnosticHook.StartupNotice : DiagnosticHook.LauncherNotice;
        try
        {
            foreach (var patch in patches) harmony.CreateClassProcessor(patch).Patch();
            foreach (var patch in patches) DiagnosticHub.Registered(Hook(patch), true);
        }
        catch (Exception ex)
        {
            DiagnosticHub.Failure(feature == "CoreUi" ? DiagnosticFeature.CoreUi : DiagnosticFeature.Notices,
                DiagnosticPhase.PatchRegistration, DiagnosticCode.CompatibilityBlocked, ex);
            foreach (var patch in patches) DiagnosticHub.Registered(Hook(patch), false);
            Compatibility.Block(feature, ex, () => harmony.UnpatchSelf());
        }
    }

    internal static bool RequireHook(Type type, string method, Type result, bool isStatic = false)
    {
        var target = AccessTools.DeclaredMethod(type, method, Type.EmptyTypes);
        if (target == null || target.ReturnType != result || target.IsStatic != isStatic)
            throw new MissingMethodException(type.FullName, method + "() -> " + result.Name);
        return true;
    }

    private static void RecordSettings()
    {
        bool[] enabled = { ActionAdvice.Value, true, KoDiceTarget.Value, UseRealNames.Value, PingDetails.Value,
            GroupHand.Value, BattleStatus.Value, ShushuShield.Value, PlayerIndicators.Value, MuteUnfocused.Value,
            DiagnosticLogging.Value, AutoDownload.Value, ApplyAfterExit.Value,
            InputAttentionState.Normalize(InputAttention.Value) == "Taskbar",
            InputAttentionState.Normalize(InputAttention.Value) == "Windows" };
        // The second flag was Advice Details, always on since 2026.12.7: the records keep its place.
        uint flags = 0; for (var i = 0; i < enabled.Length; i++) if (enabled[i]) flags |= 1u << i;
        var language = Language.Value == "한국어" ? DiagnosticLanguage.Korean : Language.Value == "English" ? DiagnosticLanguage.English
            : Language.Value == "Auto" ? DiagnosticLanguage.Auto : DiagnosticLanguage.Unknown;
        var channel = UpdateChannel.Value switch { "Stable" => DiagnosticChannel.Stable, "PreRelease" => DiagnosticChannel.PreRelease, "Beta" => DiagnosticChannel.Beta, _ => DiagnosticChannel.Unknown };
        // Click is the only expansion since 2026.11.2-dev.3; Hover stays in the schema for older records.
        var hand = DiagnosticHandMode.Click;
        MinimalDiagnostics?.Settings(new DiagnosticSettings(flags, language, channel, hand,
            (int)Math.Round(UiScale.Value * 100), (int)Math.Round(Opacity.Value * 100)));
         Diagnostics.State("settings",
        FormattableString.Invariant($"advice={ActionAdvice.Value}; koMinimum={KoDiceTarget.Value}; names={UseRealNames.Value}; cardPopups={PingDetails.Value}; battleStatus={BattleStatus.Value}; shushuShield={ShushuShield.Value}; fieldBuffs={PlayerIndicators.Value}; fieldZoom={FieldZoom.Value}; matchFocus={MatchFocus.Value}; muteUnfocused={MuteUnfocused.Value}; inputAttention={InputAttention.Value}; scale={UiScale.Value:F2}; opacity={Opacity.Value:F2}"));
        Diagnostics.State("settings.features",
            FormattableString.Invariant($"autoThanks={AutoThanks.Value}; autoThanksDelay={AutoThanksDelay.Value}; autoThanksRange={AutoThanksMinDelay.Value:0.0}-{AutoThanksMaxDelay.Value:0.0}; customFrame={(CustomFrameOn.Value ? CustomFrame.Value : 0)}; backgroundFrameLimit={BackgroundFrameLimit.Value}; sendAllLikes={SendAllLikes.Value}; shopBulkBuy={PickBuyAll.Value}; receivedLikes={ReceivedLikes.Value}; keepReplays={ReplaySaveLimit.Value}; blacklistLimit={BlacklistLimit.Value}; skillCheck={SkillCheck.Value}; airbagShow={AirbagShow.Value}; airbagStand={AirbagStand.Value}; characterGuide={PrepSkillInfo.Value}; characterRoles={CharacterRoles.Value}; indicatorFade={IndicatorFade.Value}; indicatorHide={IndicatorHide.Value}; indicatorDisplay={IndicatorDisplay.Value}; diceLock={DicePin.Value}; counterSound={CounterSound.Value}; counterAnimation={CounterAnimation.Value}; suppressNotices={SuppressNotices.Value}; pingFocus={PingFocus.Value}; oldReplays={OldReplays.Value}; fightPip={FightPip.Value}; fightPipStartFull={FightPipStartFull.Value}; fightPipOwnStartFull={FightPipOwnStartFull.Value}; updateNotifications={UpdateNotifications.Value}; automaticChecks={AutomaticChecks.Value}; shushuShieldRestrictions={ShushuDefendLock.Value}; finalDamage={FinalDamage.Value}; encounterAdvice={EncounterAdvice.Value}; defenseAdvice={DefenseAdvice.Value}; cardAdvice={CardAdvice.Value}; cardAdviceAttack={CardAdviceAttack.Value}; cardAdviceDefend={CardAdviceDefend.Value}; shootingStar={ShootingStarShow.Value}; koCardPreview={KoCardHover.Value}; koSpectator={KoSpectator.Value}; statusHand={StatusHand.Value}; statusEffects={StatusEffects.Value}; counterIcons={CounterIcons.Value}; shushuMaster={ShushuMaster.Value}; playerTab={PlayerTab.Value}; playerTabHand={PlayerTabHand.Value}; playerTabRole={PlayerTabRole.Value}; playerTabSkill={PlayerTabSkill.Value}; botMarker={BotMarker.Value}; walkDirection={WalkDirection.Value}; roomCopy={RoomCopy.Value}; rememberRoom={RememberRoom.Value}; inviteGuard={InviteGuard.Value}"));
    }

    private static ReleaseUpdateResult? _diagnosticRelease;
    private static ReleaseSessionStatus? _diagnosticAuthentication;
    internal static void ObserveUpdateDiagnostics()
    {
        // Enum names are allowlisted by SafeEnum.Parse; never pass request/auth cache identities.
        if (DiagnosticHub.Sink == null) return;
        var result = Updates.Result; var target = result.Release?.Version;
        if (!ReferenceEquals(_diagnosticRelease, result))
        { _diagnosticRelease = result; DiagnosticHub.Status(DiagnosticFeature.ReleaseCheck, SafeEnum.Parse<DiagnosticUpdateState>(result.Status.ToString()), target); }
        if (UpdateSession != null && _diagnosticAuthentication != UpdateSession.Status)
        { _diagnosticAuthentication = UpdateSession.Status; DiagnosticHub.Status(DiagnosticFeature.Authentication, SafeEnum.Parse<DiagnosticUpdateState>(UpdateSession.Status.ToString())); }
    }

}

// Only the login auto-open gate; manual NOTICE actions bypass this method.
[HarmonyPatch(typeof(UGUIController), nameof(UGUIController.IsNeedOpenNoticeWindow))]
internal static class StartupNoticePatch
{
    [HarmonyPrepare]
    private static bool Prepare() => Plugin.RequireHook(typeof(UGUIController), nameof(UGUIController.IsNeedOpenNoticeWindow), typeof(bool), true);
    [HarmonyPrefix]
    private static bool Prefix(ref bool __result)
    {
        DiagnosticHub.ObserveHook(DiagnosticHook.StartupNotice);
        if (PvpSafety.Suspended || !Plugin.SuppressNotices.Value) return true;
        __result = false;
        return false;
    }
}

// The launcher opens notices before LoginSceneController runs. Keep its NOTICE button
// activation, but skip the automatic OpenNotice async invocation (before any rendering).
[HarmonyPatch(typeof(UGUILoginController), nameof(UGUILoginController.TryShowNoticeWin))]
internal static class LauncherNoticePatch
{
    [HarmonyPrepare]
    private static bool Prepare() => Plugin.RequireHook(typeof(UGUILoginController), nameof(UGUILoginController.TryShowNoticeWin), typeof(void));
    [HarmonyPrefix]
    private static bool Prefix(UGUILoginController __instance)
    {
        DiagnosticHub.ObserveHook(DiagnosticHook.LauncherNotice);
        if (PvpSafety.Suspended || !Plugin.SuppressNotices.Value || !Compatibility.Allowed("Notices")) return true;
        try
        {
            var button = __instance.btn_Notices;
            if (button != null) button.gameObject.SetActive(true);
            return false;
        }
        catch (Exception ex)
        {
            Compatibility.Block("Notices", ex, () => new Harmony(Plugin.Guid + ".Notices").UnpatchSelf());
            return true; // Leave the original notice behavior intact on failure.
        }
    }
}
