using System.Text.RegularExpressions;

namespace BetterAstralParty;

// Only mod-owned presentation strings. Never translate player input or native descriptions.
internal static class ModText
{
    internal static string ChannelName(string channel) => channel switch { "Stable" => Text("릴리즈"), "PreRelease" => Text("프리 릴리즈"), "Beta" => Text("비공개 베타"), _ => "—" };
    // Switch Channel row state: the target when confirmable, otherwise why there is nothing to confirm.
    internal static string SwitchState(bool required, bool waiting, string? target) => target != null ? target
        : !required ? Korean ? "필요 없음" : "Not Needed" : waiting ? Korean ? "새 버전 대기" : "Waiting for a Release" : Korean ? "확인 중" : "Checking";
    internal static string InstalledChannelSuffix(string channel) => " (" + (Korean ? "설치: " : "Installed: ") + ChannelName(channel) + ")";
    internal static string ChannelTransitionTitle => Korean ? "채널 전환 확인" : "Confirm Channel Switch";
    internal static string ChannelTransitionConfirm => Korean ? "전환 시작" : "Start Switch";
    internal static string ChannelTransitionExit => Korean ? "종료 및 전환" : "Exit and Switch";
    internal static string ChannelTransitionUnavailable => Korean ? "채널 전환 확인을 멈췄습니다." : "Could not finish checking the channel switch.";
    internal static string ChannelTransitionReason(string reason, int seconds = 0) => Korean ? reason switch
    {
        "retry" => $"방금 확인을 시도했습니다. {seconds}초 뒤 다시 시도하세요.",
        "changed" => "확인하는 동안 업데이트 정보가 바뀌었습니다. 다시 시도하세요.",
        "verify" => "서명된 업데이트 정보를 확인하지 못했습니다.",
        "install" => "설치 상태가 전환 조건과 맞지 않습니다. 원인은 진단 로그에 기록됩니다.",
        _ => "GitHub에 연결하지 못했습니다. 잠시 후 다시 시도하세요."
    } : reason switch
    {
        "retry" => $"A check just ran. Try again in {seconds} seconds.",
        "changed" => "Update information changed during the check. Try again.",
        "verify" => "The signed update information could not be verified.",
        "install" => "The installation does not meet the switch requirements. The reason is recorded in the diagnostic log.",
        _ => "Could not reach GitHub. Try again shortly."
    };
    // Shown after approval: the switch downloads and applies in this game session, so the game must stay open.
    internal static string ChannelTransitionProgress(string version, AutomaticUpdateStatus status) => Korean
        ? $"{version} 전환 중: {AutomaticStatus(status)}\n\n받기와 적용이 끝날 때까지 게임을 끄지 마세요. 끝나면 '종료 및 전환' 버튼이 켜집니다."
        : $"Switching to {version}: {AutomaticStatus(status)}\n\nKeep the game open until the update is downloaded and applied. You can then press Exit and Switch.";
    internal static string ChannelTransitionReady(string version) => Korean
        ? $"{version} 전환 준비가 끝났습니다.\n\n'종료 및 전환'을 누르면 게임이 종료되고, 다음 실행부터 새 버전을 사용합니다."
        : $"{version} is ready.\n\nPress Exit and Switch to close the game. The new version takes effect on the next launch.";
    internal static string UpdateProgressTitle => Korean ? "업데이트 진행" : "Update Progress";
    internal static string UpdateProgressExit => Korean ? "게임 종료" : "Exit Game";
    internal static string UpdateProgressBody(string version, AutomaticUpdateStatus status) => Korean
        ? $"{version} 업데이트 중: {AutomaticStatus(status)}\n\n받기와 적용이 끝날 때까지 게임을 끄지 마세요. 끝나면 '게임 종료' 버튼이 켜집니다."
        : $"Updating to {version}: {AutomaticStatus(status)}\n\nKeep the game open until the update is downloaded and applied. You can then press Exit Game.";
    internal static string UpdateProgressReady(string version) => Korean
        ? $"{version} 업데이트 준비가 끝났습니다.\n\n'게임 종료'를 누르면 게임이 종료되고, 다음 실행부터 새 버전을 사용합니다."
        : $"{version} is ready.\n\nPress Exit Game to close the game. The new version takes effect on the next launch.";
    internal static string UpdateProgressStopped(AutomaticUpdateStatus status) => Korean
        ? $"업데이트를 끝내지 못했습니다: {AutomaticStatus(status)}\n\n업데이트 설정에서 다시 시도하세요. 지금 버전은 그대로 사용할 수 있습니다."
        : $"The update did not finish: {AutomaticStatus(status)}\n\nTry again in Update Settings. You can keep using the current version.";
    // Home capsule under the Mod Settings button while an update runs.
    internal static string UpdateProgressCapsule(string version, AutomaticUpdateStatus status, int step, bool stopped, bool done) => $"{version} " + (Korean
        ? done ? "적용 완료" : stopped ? "오류" : step == 1 ? "확인 중" : status == AutomaticUpdateStatus.Downloading ? "받는 중" : AutomaticStatus(status)
        : done ? "Ready" : stopped ? "Error" : step == 1 ? "Checking" : AutomaticStatus(status));
    internal static string UpdatePercent(int percent, long read, long total) =>
        total > 0 ? $"{percent}% · {(read + 1023) / 1024} / {(total + 1023) / 1024}KB" : $"{percent}%";
    internal static string UpdateRetry => Korean ? "다시 시도" : "Try Again";
    // Short reason (capsule) and what to do (window) for a stopped update, keyed by the recorded failure reason.
    internal static string UpdateStopReason(string key) => Korean ? key switch
    {
        "network" => "GitHub에 연결하지 못했습니다", "timeout" => "연결 시간이 초과됐습니다", "ratelimited" => "GitHub 요청 한도에 걸렸습니다",
        "integrity" => "받은 파일의 서명이 맞지 않습니다", "storage" => "게임 폴더에 쓰지 못했습니다", "preparation" => "적용 준비에 실패했습니다",
        "apply" => "파일 교체에 실패해 되돌렸습니다", "interrupted" => "적용 중에 중단됐습니다", "recovery" => "업데이트 복구가 필요합니다",
        "authentication" or "access" => "비공개 베타 인증이 필요합니다", "manualupgrade" => "수동 다운로드가 필요합니다", _ => "업데이트를 끝내지 못했습니다"
    } : key switch
    {
        "network" => "Could not reach GitHub", "timeout" => "The connection timed out", "ratelimited" => "GitHub's request limit was reached",
        "integrity" => "The downloaded file's signature did not match", "storage" => "Could not write to the game folder", "preparation" => "Could not prepare the update",
        "apply" => "File replacement failed and was undone", "interrupted" => "The update was interrupted", "recovery" => "Update recovery is required",
        "authentication" or "access" => "Private Beta sign-in is required", "manualupgrade" => "A manual download is required", _ => "The update did not finish"
    };
    internal static string UpdateStopAdvice(string key) => Korean ? key switch
    {
        "network" => "인터넷 연결을 확인하고 다시 시도하세요.", "timeout" => "연결을 확인하고 잠시 뒤 다시 시도하세요.", "ratelimited" => "잠시 뒤 다시 시도하세요.",
        "integrity" => "적용하지 않았습니다. 다시 시도하고, 계속되면 진단 ZIP을 보내 주세요.", "storage" => "게임 폴더 권한이나 백신 차단을 확인한 뒤 다시 시도하세요.",
        "apply" => "원래 버전 그대로입니다. 다시 시도하세요.", "interrupted" => "게임을 다시 실행하면 정리됩니다. 계속되면 Install.cmd를 실행하세요.",
        "recovery" => "게임을 닫고 Install.cmd를 다시 실행하세요.", "authentication" or "access" => "업데이트 설정에서 베타 인증을 다시 하세요.",
        "manualupgrade" => "다운로드 페이지에서 설치 ZIP을 받아 Install.cmd로 설치하세요.", _ => "다시 시도하고, 계속되면 진단 ZIP을 보내 주세요."
    } : key switch
    {
        "network" => "Check your internet connection and try again.", "timeout" => "Check the connection and try again shortly.", "ratelimited" => "Try again shortly.",
        "integrity" => "Nothing was applied. Try again. If it keeps happening, send a diagnostics ZIP.", "storage" => "Check the game folder's permissions and whether your antivirus is blocking it, then try again.",
        "apply" => "The current version is unchanged. Try again.", "interrupted" => "Restart the game to clean this up. If it keeps happening, run Install.cmd.",
        "recovery" => "Close the game and run Install.cmd again.", "authentication" or "access" => "Sign in to the Private Beta again in Update Settings.",
        "manualupgrade" => "Download the installation ZIP from the download page and install it with Install.cmd.", _ => "Try again. If it keeps happening, send a diagnostics ZIP."
    };
    internal static string UpdateStopDetails(string version, int percent, string key, string code) => Korean
        ? $"{version} 업데이트 중 오류가 발생했습니다 ({percent}%).\n\n이유: {UpdateStopReason(key)}\n할 일: {UpdateStopAdvice(key)}\n오류 코드: {code}\n\n지금 버전은 그대로 사용할 수 있습니다. 문의할 때는 오류 코드와 진단 ZIP을 함께 보내 주세요."
        : $"The {version} update stopped at {percent}%.\n\nReason: {UpdateStopReason(key)}\nWhat to do: {UpdateStopAdvice(key)}\nError code: {code}\n\nYou can keep using the current version. When asking for help, include the error code and a diagnostics ZIP.";
    internal static string ChannelTransitionStopped(AutomaticUpdateStatus status) => Korean
        ? $"전환을 끝내지 못했습니다: {AutomaticStatus(status)}\n\n업데이트 설정에서 다시 시도하세요. 지금 버전은 그대로 사용할 수 있습니다."
        : $"The switch did not finish: {AutomaticStatus(status)}\n\nTry again in Update Settings. You can keep using the current version.";
    internal static string ChannelTransitionDetails(string source, string current, string target, string kind, string version, string repository) => Korean
        ? $"전환할 채널: {ChannelName(target)}\n현재: {ChannelName(source)} {current}\n대상: {ChannelName(kind)} {version}\n저장소: {repository}\n\n선택한 채널의 서명된 최신 대상을 확인했습니다. '전환 시작'을 누르면 게임 안에서 바로 받아 적용합니다. 끝날 때까지 게임을 끄지 마세요. 설정과 저장된 자동 업데이트 선택은 바꾸지 않습니다."
        : $"Switch to: {ChannelName(target)}\nInstalled: {ChannelName(source)} {current}\nTarget: {ChannelName(kind)} {version}\nRepository: {repository}\n\nThe latest signed version on the selected channel has been verified. Press Start Switch to download and apply it now, without closing the game. Keep the game open until it finishes. Your settings and automatic update choices stay the same.";
    internal static string SessionTitle(string action) => Korean ? (action == "UpdateAuth" ? "업데이트 인증" : "업데이트 로그아웃") : (action == "UpdateAuth" ? "Sign In for Updates" : "Sign Out of Updates");
    internal static string SessionDetails(ReleaseSessionStatus status) => (Korean ? "비공개 베타 인증: " : "Private Beta access: ") + (Korean ? status switch {
        ReleaseSessionStatus.NotConfigured => "업데이트 인증이 준비되지 않았습니다.",
        ReleaseSessionStatus.SignedOut => "로그아웃됨", ReleaseSessionStatus.AwaitingInput => "Windows 입력 창에서 PAT를 입력하세요.",
        ReleaseSessionStatus.Connected => "토큰이 연결되었습니다.",
        ReleaseSessionStatus.Restoring => "저장된 인증을 불러오는 중입니다.",
        ReleaseSessionStatus.StorageFailed => "Windows 인증 저장소 작업에 실패했습니다. 인증 또는 로그아웃을 다시 시도하세요.",
        ReleaseSessionStatus.InvalidInput => "입력 형식을 확인하세요.", ReleaseSessionStatus.Cancelled => "입력 취소됨",
        ReleaseSessionStatus.Expired => "세션 만료됨", ReleaseSessionStatus.AuthenticationRequired => "다시 인증하세요.",
        ReleaseSessionStatus.AccessUnavailable => "저장소에 접근할 수 없습니다.", _ => "입력을 완료하지 못했습니다."
    } : status switch {
        ReleaseSessionStatus.NotConfigured => "Update authentication is not configured.",
        ReleaseSessionStatus.SignedOut => "Signed out", ReleaseSessionStatus.AwaitingInput => "Enter the PAT in the Windows prompt.",
        ReleaseSessionStatus.Connected => "Token connected.",
        ReleaseSessionStatus.Restoring => "Restoring saved authentication.",
        ReleaseSessionStatus.StorageFailed => "Windows credential storage failed. Try signing in or out again.",
        ReleaseSessionStatus.InvalidInput => "Check the input format.", ReleaseSessionStatus.Cancelled => "Input cancelled",
        ReleaseSessionStatus.Expired => "Session expired", ReleaseSessionStatus.AuthenticationRequired => "Sign in again.",
        ReleaseSessionStatus.AccessUnavailable => "The repository cannot be accessed.", _ => "Input could not be completed."
    }) + (Korean ? "\n토큰은 Windows 자격 증명 관리자에 저장됩니다. 로그아웃하면 삭제되며, 만료·철회 시 재인증이 필요합니다." : "\nTokens are saved in Windows Credential Manager. Signing out deletes them. If a token expires or is revoked, sign in again.");
    internal static bool Korean { get; private set; } = true;
    internal static int Revision { get; private set; }
    private static bool _automaticKorean;
    // The home menu title decided Auto in this run; until then a Windows box writes both languages.
    private static bool _titleRead;
    internal static string Mode { get; private set; } = "Auto";
    internal static string Normalize(string? mode) => mode switch
    {
        "한국어" or "Korean" or "ko" => "한국어",
        "English" or "en" => "English",
        _ => "Auto"
    };
    internal static void Select(string? mode, string? nativeMenuTitle = null)
    {
        Mode = Normalize(mode);
        if (!string.IsNullOrWhiteSpace(nativeMenuTitle))
        { _automaticKorean = nativeMenuTitle.Any(c => c is >= '\uAC00' and <= '\uD7A3'); _titleRead = true; }
        var korean = Mode == "한국어" || Mode == "Auto" && _automaticKorean;
        if (Korean == korean) return;
        Korean = korean;
        Revision++;
    }
    // A Windows box's language: the mod language once it is known, null (both) while Auto has no home title yet.
    internal static bool? BoxLanguage => Mode == "Auto" && !_titleRead ? null : Korean;
    // Auto's answer from this run's home title, null until it is read. The last run's stands until then (Remember): a reconnect
    // can lead into a match past the home, which left Auto in English (user-reported 2026-12-25).
    internal static bool? HomeKorean => _titleRead ? _automaticKorean : null;
    internal static void Remember(bool korean) { if (!_titleRead) _automaticKorean = korean; }
    internal static string LanguageState => Mode == "Auto" ? Text("자동") + (Korean ? " (한국어)" : " (EN)") : Mode;
    private static readonly Dictionary<string, string> English = new(StringComparer.Ordinal)
    {
        ["새 업데이트"] = "New Update",
        ["업데이트 설정"] = "Update Settings",
        ["닫기"] = "Close",
        ["현재 업데이트 상태"] = "Current Update Status",
        ["업데이트 채널"] = "Update Channel",
        ["자동 다운로드"] = "Download Automatically",
        ["자동 적용"] = "Apply Automatically",
        ["업데이트 받기"] = "Get Update",
        ["채널 전환"] = "Switch Channel",
        ["업데이트 취소"] = "Cancel Update",
        ["업데이트 확인"] = "Check for Updates",
        ["다운로드 페이지"] = "Download Page",
        ["릴리즈"] = "Release",
        ["프리 릴리즈"] = "Pre-release",
        ["비공개 베타"] = "Private Beta",
        ["미확인"] = "Not checked",
        ["확인 중"] = "Checking",
        ["확인 대기"] = "Waiting to check",
        ["최신 버전"] = "Up to date",
        ["새 버전 있음"] = "Update available",
        ["인증 필요"] = "Authentication required",
        ["접근할 수 없음"] = "Access unavailable",
        ["요청 제한"] = "Rate limited",
        ["확인 실패"] = "Check failed",
        ["이전 확인 결과"] = "Previous check result",
        ["일부만 확인됨"] = "Incomplete check",
        ["확인 취소됨"] = "Check cancelled",
        ["현재 버전"] = "Current version",
        ["새 버전"] = "New version",
        ["마지막 확인"] = "Last checked",
        ["다음 확인"] = "Next check",
        ["변경 사항"] = "Changes",
        ["변경 사항 없음"] = "No release notes",
        ["정식 릴리즈만 받습니다."] = "Receives full releases only.",
        ["프리 릴리즈와\n더 새로운 정식 릴리즈를 받습니다."] = "Receives pre-releases and newer full releases.",
        ["비공개 베타 버전을 받습니다.\n토큰 인증이 필요합니다."] = "Receives private beta versions.\nRequires token authentication.",
        ["선택한 채널의 최신 버전을 확인합니다.\n설치된 채널과 다르면 채널 전환에서 승인합니다."] = "Checks the selected channel's latest version.\nIf it is not the installed channel, confirm the change in Switch Channel.",
        ["선택한 채널의 대상 버전을 확인하고\n설치된 채널을 전환합니다."] = "Checks the selected channel's version, then switches to that channel.",
        ["선택한 채널의 새 버전을 확인합니다."] = "Checks for updates on the selected channel.",
        ["선택한 채널의 GitHub 릴리즈 목록을 엽니다."] = "Opens GitHub releases for the selected channel.",
        ["모드 안내 언어를 게임 메뉴에 맞춥니다."] = "Uses the game menu language for mod text.",
        ["모드 안내를 한국어로 표시합니다."] = "Displays mod text in Korean.",
        ["모드 안내를 영어로 표시합니다."] = "Displays mod text in English.",
        ["본명으로 표시합니다."] = "Shows characters by name.",
        ["이명으로 표시합니다."] = "Shows characters by title.",
        ["게임 기본 배치로 보여줍니다."] = "Uses the game's default hand layout.",
        ["클릭한 묶음을 가로로 펼치고\n다른 곳을 클릭하면 접습니다."] = "Click a group to expand it sideways. Click elsewhere to fold it.",
        ["슈슈 쉴드가 있는 전투 캐릭터에\n쉴드 효과를 그립니다."] = "Shows the shield effect on characters with a Shiyu-Shiyu Shield in battle.",
        ["쉴드 효과를 그리지 않습니다."] = "Does not show the shield effect.",
        ["내가 쉴드를 가진 방어자이면\n방어 버튼과 방어 카드를 잠급니다.\n누르면 그 전투만 풀립니다."] = "Locks Defend and defense cards when you are the defender and have a shield.\nClick one of them to unlock them for that battle.",
        ["누르면 잠금 해제"] = "Click to unlock",
        ["이번 전투만 잠금 해제"] = "Unlocked for this battle",
        ["방어 버튼과 카드를 잠그지 않습니다."] = "Does not lock Defend or defense cards.",
        ["자동으로 보내지 않습니다."] = "Does not send Thanks automatically.",
        ["추천이 뜨면 바로 보냅니다."] = "Sends Thanks as soon as the suggestion appears.",
        ["역할을 보여주지 않습니다."] = "Does not show roles.",
        ["설명을 보여주지 않습니다."] = "Does not show descriptions.",
        ["줌 아웃해도 그대로 보여줍니다."] = "Keeps indicators opaque when zoomed out.",
        ["알림음을 내지 않습니다."] = "Does not play a sound.",
        ["반격 아이콘을 멈춘 채 보여줍니다."] = "Shows the counterattack icons without animation.",
        ["핑 선택 모드를 그대로 둡니다."] = "Leaves ping mode on after Alt+Tab.",
        ["피해 숫자를 보여주지 않습니다."] = "Does not show the damage number.",
        ["공지가 자동으로 열립니다."] = "Login notices open automatically.",
        ["업데이트 확인을 눌렀을 때만 찾습니다."] = "Checks only when you press Check for Updates.",
        ["자동으로 받지 않습니다."] = "Does not download updates automatically.",
        ["자동으로 적용하지 않습니다."] = "Does not apply updates automatically.",
        ["슈슈 쉴드 방어 잠금"] = "Shiyu-Shiyu Shield Defend Lock",
        ["감사합니다 자동 전송"] = "Auto Thanks",
        ["무작위 지연"] = "Random Delay",
        ["사용자 정의"] = "Custom",
        ["프레임 직접 입력"] = "Custom Frame Rate",
        ["30~999 · Enter 적용"] = "30-999 · Enter to apply",
        ["30~999 사이로 입력하세요"] = "Enter a number from 30 to 999",
        ["역할 표시"] = "Role Labels",
        ["역할"] = "Role",
        ["플레이어 목록 탭"] = "Player List Tab",
        ["필드 플레이어 목록 바 아래에\n손패 장수·역할·스킬 쿨타임을 보여줍니다."] = "Shows hand count, role and skill cooldown under each player's bar in the field player list.",
        ["스킬 쿨타임"] = "Skill Cooldown",
        ["액티브 스킬의 남은 턴/전체 턴을\n보여줍니다."] = "Shows the active skill's cooldown as turns left/total.",
        ["스킬 쿨타임을 보여주지 않습니다."] = "Skill cooldowns are hidden.",
        ["스킬 쿨타임: 남은 턴/전체 턴"] = "Skill cooldown: turns left/total",
        ["BOT 표시"] = "BOT Marker",
        ["연결이 끊긴 플레이어의 바에\nBOT과 연결 끊김 아이콘을 보여줍니다."] = "Marks a disconnected player's bar with BOT and a disconnect icon.",
        ["게임 기본 오프라인 아이콘만\n보여줍니다."] = "Shows only the game's own offline icon.",
        ["탭을 보여주지 않습니다."] = "The tab is hidden.",
        ["필드 플레이어 목록"] = "Field player list",
        ["플레이어마다 공개 손패 장수를\n보여줍니다."] = "Shows each player's public hand count.",
        ["준비 화면 스킬 설명"] = "Prep Screen Skill Info",
        ["줌 아웃 시 불투명도"] = "Opacity When Zoomed Out",
        ["멀면 숨기기"] = "Hide When Far",
        ["인디케이터 표시 방식"] = "Indicator Display",
        ["인디케이터 상세 정보 항상 표시"] = "Always Show Indicator Details",
        ["몬스터·플레이어의 공격력·방어력·\n추가 이동 거리를 항상 보여줍니다."] = "Monster and player indicators always show ATK, DEF and bonus movement.",
        ["필드를 길게 누를 때만\n공격력·방어력·추가 이동 거리를 보여줍니다."] = "Shows ATK, DEF and bonus movement only while you press and hold the field.",
        ["필드 플레이어·몬스터 인디케이터를\n보여주는 방식입니다."] = "How player and monster indicators appear on the field.",
        ["거리와 상관없이\n게임 인디케이터를 보여줍니다."] = "Shows the game's indicators at any distance.",
        ["주사위 화면 고정"] = "Pin Dice to Screen",
        ["줌·자유 시점에서도 굴린 주사위를\n기본 시점과 같은 위치·크기로 보여줍니다."] = "Keeps rolled dice at the default view's position and size while zoomed or in Free Camera.",
        ["게임 기본처럼 필드 위에 두어\n줌에 따라 크기가 바뀝니다."] = "Leaves dice on the field as in the base game, so their size changes with zoom.",
        ["소리"] = "Sound",
        ["애니메이션"] = "Animation",
        ["Alt+Tab 핑 모드 해제"] = "Cancel Ping Mode on Alt+Tab",
        ["최종 피해"] = "Final Damage",
        ["시작 공지 끄기"] = "Skip Startup Notice",
        ["자동 업데이트 확인"] = "Automatic Update Checks",
        ["업데이트 알림 팝업"] = "Update Notification Popups",
        ["게임 기본 감사합니다 추천을\n추천마다 한 번 보냅니다."] = "Sends the game's Thanks suggestion once each time it appears.",
        ["자동 전송을 지연 범위 안에서\n무작위로 늦춥니다."] = "Delays each automatic send by a random time within the Delay Range.",
        ["지연 범위"] = "Delay Range",
        ["감사 핑이 뜬 뒤 자동 전송까지\n기다리는 시간의 범위입니다."] = "How long Auto Thanks waits after the Thanks ping appears.",
        ["감사 핑 범위"] = "Thanks Ping",
        ["자동 전송 범위"] = "Auto Send",
        ["좋아요 일괄 전송"] = "Send All Likes",
        ["게임 결과 화면"] = "Match results screen",
        ["확인 버튼 위의 버튼을 누르면\n다른 플레이어 모두에게 좋아요를 보냅니다."] = "Press the button above Confirm to send likes to every other player.",
        ["버튼을 보여주지 않습니다."] = "Does not show the button.",
        ["받은 좋아요 표시"] = "Received Likes",
        ["결과 화면 카드마다 받은 좋아요를\n보낸 사람의 캐릭터 아이콘으로 보여줍니다."] = "Shows received likes on each results card as the senders' character icons.",
        ["받은 좋아요를 보여주지 않습니다."] = "Does not show received likes.",
        ["리플레이 저장 한도 해제"] = "Remove Replay Save Limit",
        ["미니 슬라임 불투명도"] = "Mini Slime Opacity",
        ["루루의 잠재 능력으로 칸 위에 생기는\n미니 슬라임의 불투명도입니다.\n100%는 원래대로 보입니다."] = "Opacity of the Mini Slimes that Lulu's Potential puts on panels.\n100% leaves them unchanged.",
        ["리플레이를 개수 제한 없이 저장하고\n사본을 따로 보관합니다.\n게임에서 리플레이를 지워도\n사본은 남습니다.\n사본 위치:\n%LOCALAPPDATA%\\\nBetterAstralParty\\Replays"] = "Saves any number of replays and keeps separate copies.\nDeleting a replay in the game keeps its copy.\nCopies are in\n%LOCALAPPDATA%\\\nBetterAstralParty\\Replays",
        ["리플레이 복원"] = "Restore Replays",
        ["오류 코드"] = "Error code",
        ["게임에 없는 리플레이를\n사본에서 모두 복원합니다."] = "Restores all missing replays from copies.",
        ["복사 중"] = "Copying",
        ["복원 중"] = "Restoring",
        ["복원 실패"] = "Restore failed",
        ["일부 복원"] = "Some restored",
        ["복원 완료"] = "Restored",
        ["복원할 항목 없음"] = "Nothing to restore",
        ["사본 폴더 열기"] = "Open Copies Folder",
        ["리플레이 사본이 있는 폴더를\n파일 탐색기로 엽니다.\n%LOCALAPPDATA%\\\nBetterAstralParty\\Replays"] = "Opens the folder with the replay copies in File Explorer.\n%LOCALAPPDATA%\\\nBetterAstralParty\\Replays",
        ["게임 기본 개수까지만 저장하고\n사본을 만들지 않습니다."] = "Saves only as many replays as the game allows, without copies.",
        // The game's own English says Blacklist, never Block (user-decided 2026-12-15); it has no Korean, and 차단 is the Korean patch's word.
        ["차단 목록 한도 해제"] = "Remove Blacklist Limit",
        ["친구 화면 차단 목록"] = "Friends screen blacklist",
        ["30명을 넘어도 차단할 수 있습니다.\n추가로 차단한 사람도 채팅이 꺼지고\n방 목록에 차단 표시가 나옵니다."] = "Lets you blacklist more players than the game's limit of 30.\nThe extra players are also muted and marked in the room list.",
        ["게임 기본 한도까지만 차단합니다.\n추가로 차단한 사람은\n다시 켤 때까지 차단되지 않습니다."] = "Keeps the game's blacklist limit.\nExtra players are not blacklisted until this is ON again.",
        ["에어백 준비 표시"] = "Air Bag Indicator",
        ["에어백 칩이 있고 에너지가 6 이상인\n방어자 앞에 에어백을 보여줍니다."] = "Shows an airbag in front of the defending character while they have the Air Bag chip and at least 6 energy.",
        ["전투에서 캐릭터 앞에\n에어백을 보여주지 않습니다."] = "Does not show an airbag in front of characters in battle.",
        ["에어백 발동 연출"] = "Air Bag Effect",
        ["전투에서 에어백이 KO를 막으면\n쓰러지지 않고 하얗게 빛나며\n버티는 모습을 보여줍니다."] = "When Air Bag prevents a KO in battle, the character glows white and stays standing instead of falling.",
        ["에어백이 KO를 막아도\n게임의 KO 연출이 나옵니다."] = "Plays the game's KO animation even when Air Bag prevents the KO.",
        ["이동 전 스킬 확인"] = "Skill Check Before Moving",
        ["필드 이동 버튼"] = "Field Move button",
        ["스킬을 쓸 수 있는데 이동을 누르면\n이동하지 않고 스킬 버튼을 강조합니다.\n한 번 더 누르면 이동합니다.\n한 턴에 한 번만 알려줍니다."] = "If your skill is still available, pressing Move highlights the skill button instead. Press again to move.\nReminds you once per turn.",
        ["스킬을 쓰지 않고 이동을 눌러도\n알려주지 않고 바로 이동합니다."] = "Pressing Move moves you right away, even if you have not used your skill.",
        ["차단 목록 폴더 열기"] = "Open Blacklist Folder",
        ["추가로 차단한 사람을 저장한 폴더를\n파일 탐색기로 엽니다.\n모드를 제거해도 남습니다.\n%LOCALAPPDATA%\\\nBetterAstralParty\\Blacklist"] = "Opens the folder with the extra blacklisted players in File Explorer.\nThe folder stays after you remove the mod.\n%LOCALAPPDATA%\\\nBetterAstralParty\\Blacklist",
        ["골라서 일괄 구매"] = "Pick & Buy All",
        ["스타 코인 상점"] = "Star Coin Store",
        ["방 ID·비밀번호 복사"] = "Copy Room ID & Password",
        ["방 대기 화면"] = "Room screen",
        ["방 ID와 비밀번호 옆 복사 버튼을 누르면\n그 값을 복사합니다."] = "Click the button next to the room ID or password to copy it.",
        ["초대 후 시작 버튼 잠금"] = "Lock Start After Inviting",
        ["방·매칭 대기 화면"] = "Room and matchmaking lobbies",
        ["초대를 보내고 창이 닫힐 때\n마우스가 시작 버튼 위에 있으면\n최대 3초간 클릭을 막습니다.\n마우스를 버튼 밖으로 옮기면\n잠금이 바로 풀립니다."] = "If your pointer is over the start button when the window closes after an invite, clicks are blocked for up to 3 seconds.\nMove the pointer off the button to unlock it immediately.",
        ["초대를 보낸 직후에도\n시작 버튼을 누를 수 있습니다."] = "You can click the start button right after sending an invite.",
        ["방 설정 기억"] = "Remember Room Settings",
        ["방 생성 화면"] = "Create Room screen",
        ["방을 만들 때 고른 비밀번호, 맵, 생각 시간,\n난이도, 방 태그를 다음 실행 때 채웁니다."] = "Fills in your last room's password, map, time limit, difficulty and room tag on the next launch.",
        ["게임을 켤 때마다\n게임 기본값으로 시작합니다."] = "Starts with the game's defaults on every launch.",
        ["상점 오른쪽 아래 골라서 구매 버튼으로 고른\n상품을 한 번에 사고, 무료 일괄 수령으로 무료 상품을 받습니다."] = "At the bottom right of the store, Pick & Buy buys every item you select at once, and Claim All Free collects the free ones.",
        ["게임 내부 분류로\n캐릭터 역할을 보여줍니다."] = "Shows character roles from the game's own classification.",
        ["준비 화면 초상화에 마우스를 올리면\n스킬·쿨타임·잠재 능력이 나옵니다."] = "Hover a portrait on the preparation screen to see skills, cooldowns and Potential.",
        ["줌 아웃할수록 플레이어·몬스터\n인디케이터의 불투명도를 낮춥니다."] = "Lowers player and monster indicator opacity as you zoom out.",
        ["멀리 줌 아웃하면 숨기고\n다시 확대하면 보여줍니다."] = "Hides indicators when you zoom far out and shows them again when you zoom back in.",
        ["반격 아이콘이 나타날 때\n알림음을 냅니다."] = "Plays a chime when a counterattack icon appears.",
        ["인카운트·전투 반격 아이콘을\n움직여 보여줍니다."] = "Animates the counterattack icons in encounters and battles.",
        ["Alt+Tab 후 남은 핑 선택 모드를\n핑을 보내지 않고 끕니다."] = "Cancels ping mode if it is still on after Alt+Tab, without sending a ping.",
        ["양쪽 선택이 끝나면\n서버가 정한 피해를 보여줍니다."] = "Shows the final damage from the server once both sides have chosen.",
        ["공지가 자동으로 열리지 않습니다."] = "Login notices do not open automatically.",
        ["새 버전이 나오면 홈 화면 위쪽에\n잠깐 알림을 띄웁니다.\n누르면 변경 내역이 열립니다."] = "Briefly shows a notice at the top of the home screen when a new version is out.\nClick it to see the release notes.",
        ["새 버전 알림을 띄우지 않고\n모드 설정 버튼에 표시합니다.\n자동 설치가 안 되는 버전은 경고창으로 한 번 알립니다."] = "Marks the Mod Settings button instead of showing a notice.\nA version that cannot be installed automatically still shows a Windows warning once.",
        ["새 버전이 나왔습니다 · 눌러서 변경 내역 보기"] = "A new version is out · Click to see what's new",
        ["새 버전을 자동으로 받습니다.\n서명이 확인된 버전만 받습니다."] = "Downloads new versions automatically once their signature is verified.",
        ["선택한 채널의 검증된 업데이트를 받습니다.\n비공개 베타만 토큰 인증이 필요합니다."] = "Downloads verified updates for the selected channel.\nOnly Private Beta needs a token.",
        ["다운로드 또는 적용 대기를 취소합니다."] = "Cancels the download, or an update waiting to be applied.",
        ["추천을 표시하지 않습니다."] = "Does not show advice.",
        ["주사위 조건을 보여주지 않습니다."] = "Does not show dice targets.",
        ["KO 주사위 조건"] = "KO Dice Target",
        ["KO·생존에 필요한 주사위 눈을\n밝게 보여줍니다."] = "Lights up the dice faces needed to KO or survive.",
        ["클릭해도 열지 않습니다."] = "Clicking a ping does not open anything.",
        ["추가 정보를 보여주지 않습니다."] = "Does not show extra information.",
        ["플레이어 인디케이터를 보여주지 않습니다."] = "Hides player indicators.",
        ["몬스터 스킬 쿨타임을 보여주지 않습니다."] = "Hides monster skill cooldowns.",
        ["기록하지 않습니다."] = "Does not record logs.",
        ["소리를 그대로 둡니다."] = "Leaves the game sound on.",
        ["프레임을 그대로 둡니다."] = "Leaves the frame rate unchanged.",
        ["창 테두리를 끄는 대로\n모양이 바뀝니다."] = "Lets you resize the window to any shape.",
        ["게임이 정한 크기로 시작합니다."] = "Starts at the size the game sets.",
        ["알리지 않습니다."] = "Does not alert you.",
        ["내 입력을 기다리거나 경기가 끝나면\nWindows 알림을 보냅니다."] = "Sends a Windows notification when your input is needed or the match ends.",
        ["내 입력을 기다리거나 경기가 끝나면\n작업 표시줄 아이콘을 깜빡입니다."] = "Flashes the taskbar icon when your input is needed or the match ends.",
        ["모드 설정"] = "Mod Settings",
        ["WorseAstralParty 설정"] = "WorseAstralParty Settings",
        ["만우절!"] = "April Fools!",
        ["피해량"] = "Damage",
        ["BetterAstralParty · 모드 설정 (F8)"] = "BetterAstralParty · Mod Settings (F8)",
        ["드래그해서 배경 위치 및 모드 설정 위치 조정"] = "Drag to move the background and Mod Settings",
        ["모드 설정 위치 초기화"] = "Reset Mod Settings Position",
        ["배경 초기화"] = "Reset Background",
        ["✓ 저장됨"] = "Saved",
        ["돌아가기"] = "Back",
        ["표시 크기"] = "UI Scale",
        ["배경 불투명도"] = "Panel Opacity",
        ["본명"] = "Name",
        ["이명"] = "Title",
        ["모드 기능"] = "Mod Features",
        ["일반 설정"] = "General",
        ["언어"] = "Language",
        ["자동"] = "Auto",
        ["전투 추천"] = "Battle Advice",
        ["행동 추천"] = "Action Advice",
        ["전투 표시"] = "Battle Display",
        ["필드 표시"] = "Field Display",
        ["카메라"] = "Camera",
        ["카드"] = "Cards",
        ["손패·카드"] = "Hand and Cards",
        ["자동 업데이트"] = "Automatic Updates",
        ["줌 감도"] = "Zoom Sensitivity",
        ["적용 거리"] = "Start Distance",
        ["숨김 거리"] = "Hide Distance",
        ["인디케이터가 숨는 줌 아웃 거리입니다.\n값이 작을수록 더 일찍 숨습니다."] = "How far you zoom out before indicators are hidden.\nLower values hide them sooner.",
        ["불투명도가 낮아지기 시작하는\n줌 아웃 거리입니다.\n0%는 줌 아웃하자마자 낮아집니다."] = "How far you zoom out before the opacity starts to drop.\nAt 0%, it drops as soon as you zoom out.",
        ["최대 줌 아웃"] = "Max Zoom-Out",
        ["WASD 속도"] = "WASD Speed",
        ["WASD로 자유 시점을 움직이는 속도입니다."] = "How fast WASD moves the Free Camera.",
        ["휠 한 칸에 확대·축소되는 양입니다."] = "How much each wheel step zooms in or out.",
        ["휠로 멀어질 수 있는 최대 거리입니다.\n100%는 필드 전체가 보이는 거리입니다."] = "How far you can zoom out with the wheel.\n100% shows the whole field.",
        ["접힌 카드 불투명도"] = "Folded Card Opacity",
        ["불투명도"] = "Opacity",
        ["가장 흐려졌을 때의 불투명도입니다.\n멀면 숨기기는 숨기 직전에 닿습니다.\n100%는 원래대로, 0%는 보이지 않습니다."] = "The lowest opacity indicators fade to.\nWith Hide When Far, they reach it just before hiding.\n100% is unchanged; 0% hides them.",
        ["묶여 접힌 카드의 불투명도입니다.\n100%는 원래대로, 0%는 보이지 않습니다."] = "Opacity of the folded cards in a group.\n100% is unchanged; 0% hides them.",
        ["설정 보관"] = "Settings Backup",
        ["모든 설정 초기화"] = "Reset All Settings",
        ["모든 설정을 처음 설치한 상태로 되돌립니다.\n한 번 더 눌러야 적용됩니다."] = "Resets every setting to its default.\nPress twice to apply.",
        ["자동 보관"] = "Automatic Backup",
        ["지금 보관"] = "Back Up Now",
        ["보관본 불러오기"] = "Load Backup",
        ["보관 실패"] = "Backup failed",
        ["불러오기 실패"] = "Load failed",
        ["보관 폴더 열기"] = "Open Backup Folder",
        ["한 번 더 누르세요"] = "Press Again",
        ["먼저 지금 보관을 누르세요"] = "Press Back Up Now First",
        ["설정을 자동으로 보관하지 않습니다."] = "Does not back up settings automatically.",
        ["설정을 바꿀 때마다 보관합니다.\n게임 쪽 설정 파일이 없거나 비었을 때만 되살립니다."] = "Backs up settings whenever they change.\nRestores the backup only when the settings file is missing or empty.",
        ["지금 설정을 보관본으로 남깁니다.\n자동 보관은 이 보관본을 덮어쓰지 않습니다."] = "Saves the current settings as a backup.\nAutomatic backups never overwrite it.",
        ["남겨 둔 보관본으로 지금 설정을 바꿉니다.\n한 번 더 눌러야 적용됩니다."] = "Replaces the current settings with the saved backup.\nPress twice to apply.",
        ["보관 파일이 있는 폴더를 엽니다.\n다른 PC로 옮길 때 쓰세요."] = "Opens the folder with the backup files.\nUse them to move your settings to another PC.",
        ["업데이트 적용"] = "Apply Update",
        ["받아 둔 업데이트를 적용합니다.\n다음 실행부터 새 버전을 사용합니다."] = "Applies the downloaded update.\nThe new version takes effect on the next launch.",
        ["확인만"] = "Check Only",
        ["자동 받기"] = "Download Automatically",
        ["사용자 지정"] = "Custom",
        ["끄기"] = "Off",
        ["지금 할 수 있는 업데이트 작업을 실행합니다."] = "Runs the next available update step.",
        ["새 버전을 자동으로\n확인하지 않습니다."] = "Does not check for new versions automatically.",
        ["새 버전을 주기적으로\n확인만 합니다."] = "Checks for new versions regularly, but does not download them.",
        ["새 버전을 확인하고\n자동으로 받습니다."] = "Checks for new versions and downloads them automatically.",
        ["새 버전을 받아서\n바로 적용합니다."] = "Downloads new versions and applies them right away.",
        ["새 버전을 확인하고 받아서 바로 적용합니다.\n다음 실행부터 새 버전을 사용합니다."] = "Checks for new versions, then downloads and applies them right away.\nThe new version takes effect on the next launch.",
        ["단계에 없는 조합입니다.\n단계를 고르면 그 단계로 바뀝니다."] = "A combination that matches none of the other options.\nPick one of them to switch to it.",
        ["전투·인카운트 선택 버튼"] = "Battle and encounter choice buttons",
        ["전투 화면 위쪽 가운데"] = "Top center of the battle screen",
        ["전투 HP 아래"] = "Below HP in battle",
        ["전투 캐릭터"] = "Characters in battle",
        ["내 방어·회피 선택"] = "Your Defend/Evade choice",
        ["인카운트·전투 반격 아이콘"] = "Encounter and battle counterattack icons",
        ["필드 캐릭터 위"] = "Above field characters",
        ["필드"] = "Field",
        ["필드 인디케이터"] = "Field indicators",
        ["필드 주사위"] = "Field dice",
        ["내 필드 손패"] = "Your hand on the field",
        ["카드·칩 핑 말풍선"] = "Card and chip ping bubbles",
        ["캐릭터 이름이 나오는 곳"] = "Wherever character names appear",
        ["준비 화면 초상화"] = "Preparation screen portraits",
        ["준비 화면 초상화에 마우스"] = "Hovering a preparation screen portrait",
        ["PvE 빠른 답장"] = "PvE Quick Reply",
        ["핑 선택 모드"] = "Ping mode",
        ["모드 글자 전체"] = "All mod text",
        ["모드 전투 패널"] = "Mod battle panels",
        ["다른 창을 쓰는 동안"] = "While another window is active",
        ["게임 창이 뒤에 있을 때"] = "While the game is in the background",
        ["창모드 게임 창"] = "Windowed mode",
        ["PvE 매칭·방 시작"] = "PvE match or room start",
        ["로그인 직후"] = "Right after login",
        ["모드 업데이트"] = "Mod updates",
        ["홈 화면"] = "Home screen",
        ["사용 불가 미리보기 · 디버깅 모드에서 다시 눌러 복구"] = "Unavailable preview · press it again in Debug Mode",
        ["내 PC"] = "This PC",
        ["캐릭터"] = "Characters",
        ["편의 기능"] = "Quality of Life",
        ["실험 기능"] = "Experimental",
        ["구버전 리플레이 재생"] = "Old Version Replays",
        ["자유 시점 회전"] = "Free Camera Rotation",
        ["자유 시점에서 휠 버튼을 누른 채 끌면\n좌우로 돌리거나 위아래로 기울입니다.\n턴 바의 '회전 시점 초기화'로\n원래 각도로 돌아갑니다."] = "In Free Camera, hold the wheel button and drag to turn or tilt the view.\nReset Angle on the turn bar returns to the default angle.",
        ["회전 시점 초기화"] = "Reset Angle",
        ["자유 시점을 게임 기본 각도로만 봅니다."] = "Keeps Free Camera at the game's default angle.",
        ["자유 시점"] = "Free Camera",
        ["버전이 다른 리플레이도 재생합니다.\n지금 게임과 규칙이 달라 도중에\n멈추거나 화면이 틀릴 수 있습니다."] = "Plays replays from other game versions.\nThe rules have changed since, so they may stop midway or show the wrong outcome.",
        ["버전이 다른 리플레이는\n게임 기본처럼 재생하지 않습니다."] = "Replays from other versions cannot be played, as in the base game.",
        ["전적 리플레이"] = "Match record replays",
        ["전투 PIP"] = "Fight PiP",
        ["전투를 작은 창으로 보여줍니다.\n끌어서 옮기고 모서리로 크기를 바꾸며\n누르면 전체 화면이 됩니다.\n전체 화면에서 Esc를 누르면\n작은 창으로 돌아갑니다."] = "Shows fights in a small window.\nDrag to move it, drag a corner to resize it, or click it for full screen.\nIn full screen, press Esc to return to the small window.",
        ["관전 전투 시작 화면"] = "Spectated Fight Start View",
        ["내 전투 시작 화면"] = "My Fight Start View",
        ["경기를 시작할 때 관전 전투를\n보여줄 화면입니다.\n경기 중 Esc나 클릭으로 바꾸면\n그 경기 동안 이어집니다."] = "The starting view for spectated fights in each match.\nEsc or a click changes it for the rest of that match.",
        ["경기를 시작할 때 내가 공격하거나\n방어하는 전투를 보여줄 화면입니다.\n경기 중 Esc나 클릭으로 바꾸면\n그 경기 동안 이어집니다."] = "The starting view for your own fights in each match.\nEsc or a click changes it for the rest of that match.",
        ["경기를 시작하면 내 전투를\n작은 창으로 보여줍니다."] = "Starts each match with your own fights in the small window.",
        ["경기를 시작하면 내 전투를\n전체 화면으로 보여줍니다."] = "Starts each match with your own fights in full screen.",
        ["전투를 게임 기본처럼\n전체 화면으로 보여줍니다."] = "Shows fights in full screen, as in the base game.",
        ["전투 화면"] = "Battle screen",
        ["내 전투"] = "Your fights",
        ["PIP 불투명도"] = "PiP Opacity",
        ["작은 창 안 전투 장면의 불투명도입니다.\n100%는 원래대로 보입니다."] = "Opacity of the fight inside the small window.\n100% leaves it unchanged.",
        ["작은 창"] = "Small Window",
        ["전체 화면"] = "Full Screen",
        ["경기를 시작하면 관전 전투를\n작은 창으로 보여줍니다."] = "Starts each match with spectated fights in the small window.",
        ["경기를 시작하면 관전 전투를\n전체 화면으로 보여줍니다."] = "Starts each match with spectated fights in full screen.",
        ["관전 전투"] = "Spectated fights",
        ["전투 중계"] = "Live Fight",
        ["PIP 모드"] = "PiP Mode",
        ["관전하는 전투를 작은 창으로 보면서"] = "Watch spectated fights in a small window",
        ["필드를 계속 볼 수 있습니다."] = "while keeping the field in view.",
        ["이 버튼 또는 Esc"] = "This button or Esc",
        ["작은 창 클릭"] = "Click the small window",
        ["확인"] = "OK",
        ["화면"] = "Display",
        ["알림·소리"] = "Alerts and Sound",
        ["업데이트"] = "Updates",
        ["비공개 베타 인증"] = "Private Beta Access",
        ["진단"] = "Diagnostics",
        ["핑 상세 보기"] = "Ping Details",
        ["손패 묶기"] = "Group Hand",
        ["기본"] = "Default",
        ["클릭 펼치기"] = "Click to Expand",
        ["손패를 기능별로 모아\n클릭하면 펼칩니다."] = "Groups cards by function. Click a group to expand it.",
        ["전투 상태"] = "Battle Status",
        ["플레이어 인디케이터"] = "Player Indicators",
        ["이동 방향 강조"] = "Move Direction Highlight",
        ["필드 캐릭터 발밑"] = "Under field characters",
        ["화살표만"] = "Arrows Only",
        ["원과 화살표"] = "Circles and Arrows",
        ["플레이어·몬스터 발밑의 이동 방향을\n가려지지 않게 그립니다."] = "Draws the move directions under players and monsters so that nothing covers them.",
        ["게임 기본 표시만 보여줍니다."] = "Shows only the game's own marks.",
        ["발밑 원과 이동 방향 화살표를\n캐릭터보다 위에 그립니다.\n캐릭터 뒤쪽 원은 점선입니다."] = "Draws the circles and move arrows on top of characters.\nThe far half of a circle is dashed.",
        ["발밑 원의 이동 방향 화살표를\n캐릭터보다 위에 그립니다."] = "Draws only the move arrows on top of characters.",
        ["휠 줌·자유 시점"] = "Wheel Zoom and Free Camera",
        ["인디케이터 높이"] = "Indicator Height",
        ["위치 조정"] = "Position",
        ["점을 캐릭터 발밑(0%)부터\n원래 위치(100%) 사이로 옮깁니다."] = "Moves the marker between the character's base (0%) and its original height (100%).",
        ["매칭 시 게임 창 띄우기"] = "Bring Game to Front on Match",
        ["휠 줌과 자유 시점을 쓰지 않습니다."] = "Turns off wheel zoom and Free Camera.",
        ["창을 가져오지 않습니다."] = "Leaves the window where it is.",
        ["휠로 확대·축소하고 드래그로 시점을 옮깁니다.\n턴 바의 '자유 시점 카메라 종료'로\n기본 시점에 돌아갑니다."] = "Zoom with the wheel and drag to move.\nPress Exit Free Camera on the turn bar to return to the default view.",
        ["자유 시점 카메라 종료"] = "Exit Free Camera",
        ["PvE 매칭 성사나 방 시작 때\n게임 창을 한 번 앞으로 가져옵니다.\n전체 화면 앱이 앞에 있으면\n알림음만 냅니다."] = "Brings the game to the front once when a PvE match is found or the host starts the game.\nIf a full-screen app is in front, it only plays the notification sound.",
        ["이름 표기"] = "Name Style",
        ["진단 로그"] = "Diagnostic Log",
        ["진단 폴더 열기"] = "Open Diagnostics Folder",
        ["진단 ZIP 만들기"] = "Create Diagnostics ZIP",
        ["버그 제보 및 기능 요청"] = "Bug Report & Feature Request",
        ["진단 ZIP 만드는 중"] = "Creating ZIP",
        ["진단 ZIP 생성됨"] = "ZIP Created",
        ["진단 ZIP 생성 실패"] = "ZIP Failed",
        ["진단 폴더 열기 실패"] = "Could Not Open Folder",
        ["진단 ZIP이 저장된 폴더를 엽니다."] = "Opens the folder containing diagnostics ZIPs.",
        ["진단 로그를 ZIP으로 모읍니다."] = "Collects diagnostic logs into a ZIP.",
        ["버그 제보와 기능 요청을 받는\nGitHub 이슈 페이지를 엽니다."] = "Opens the GitHub Issues page for bug reports and feature requests.",
        ["백그라운드 음소거"] = "Mute in Background",
        ["입력 대기 알림"] = "Input Alert",
        ["알림음"] = "Alert Sound",
        ["알림을 보낼 때\nWindows 알림음을 한 번 냅니다."] = "Plays the Windows notification sound once with the alert.",
        ["창 비율 16:9 고정"] = "Lock Window to 16:9",
        ["창 테두리를 끌어도\n16:9 비율을 유지합니다."] = "Keeps the window at 16:9 when you drag its edges.",
        ["창 크기 기억"] = "Remember Window Size",
        ["끌어서 바꾼 창 크기를\n다음 실행 때 되살립니다.\n게임 설정에서 해상도를 바꾸면\n그 크기를 따릅니다."] = "Restores your resized window on the next launch.\nChoosing a resolution in the game's settings replaces it.",
        ["작업 표시줄"] = "Taskbar",
        ["Windows 알림"] = "Windows",
        ["경기가 끝났습니다."] = "Your match has ended.",
        ["게임에서 입력을 기다리고 있습니다."] = "The game is waiting for your input.",
        ["게임 창이 비활성 상태일 때\n입력 대기와 경기 종료를 알립니다."] = "Alerts you when your input is needed or the match ends while the game is in the background.",
        ["기능 안내"] = "Help",
        ["공격·놓아주기, 방어·회피와\n카드 조합을 추천합니다."] = "Recommends Attack or Let Go, Defend or Evade, and card combinations.",
        ["카드·칩 핑 말풍선을 클릭하면\n원본 이미지와 설명이 열립니다."] = "Clicking a card or chip ping opens its image and description.",
        ["양쪽의 손패 장수·공개 효과와\n반격 가능 여부를 보여줍니다.\n아이콘에 마우스를 올리면 설명이 나옵니다."] = "Shows both sides' hand counts and public effects, and whether they can counterattack.\nHover an icon for its description.",
        ["슈슈 쉴드 효과"] = "Shiyu-Shiyu Shield Effect",
        ["플레이어 이름·HP·공개 효과와\n반격 아이콘을 보여줍니다.\n효과 아이콘을 클릭하면\n설명이 열립니다."] = "Shows player names, HP, public effects and counterattack icons.\nClick an effect icon for details.",
        ["몬스터 스킬 쿨타임"] = "Monster Skill Cooldowns",
        ["몬스터 이름 옆"] = "Beside monster names",
        ["몬스터 이름 옆 시계에\n스킬별 쿨타임을 표시합니다.\n마우스를 올리면\n해당 스킬의 설명이 나옵니다."] = "Clocks beside monster names show each skill's cooldown.\nHover over a clock for that skill's description.",
        ["본명 또는 이명으로 표시합니다."] = "Displays character names or titles.",
        ["공개 전투 계산까지 자세히 기록합니다.\n내 PC에만 저장됩니다."] = "Records detailed logs, including public battle calculations. Saved on this PC only.",
        ["게임 소리를 끄고\n돌아오면 다시 켭니다."] = "Mutes the game in the background and restores the sound when you return.",
        ["75%부터 150%까지 조절합니다."] = "Adjusts from 75% to 150%.",
        ["0%에서도 글자·아이콘·테두리는\n그대로 보입니다."] = "Text, icons and borders stay visible even at 0%.",
        ["설정을 닫고 돌아갑니다.\n변경 사항은 자동 저장됩니다."] = "Closes settings.\nChanges are saved automatically.",
        ["설정 버튼에 마우스를 올리면\n해당 기능을 안내합니다."] = "Hover over a setting for a short description.",
        ["모드 안내 언어를 선택합니다.\n자동은 게임 메뉴 언어를 따릅니다."] = "Selects the language for mod text.\nAuto follows the game menu language.",
        ["기능별 표시 설정을 변경합니다."] = "Configure mod features.",
        ["언어·음소거·알림·진단을 설정합니다."] = "Configure language, audio, alerts and diagnostics.",
        ["공개 손패 장수"] = "Public hand count",
        ["KO 불가"] = "No KO",
        ["확정 KO"] = "Sure KO",
        ["KO 실패"] = "Missed KO",
        ["KO 가능"] = "Can KO",
        ["KO 가능?"] = "Can KO?",
        ["생존 가능"] = "Can Survive",
        ["생존 가능?"] = "Can Survive?",
        ["생존!"] = "Survived!",
        ["계산 불가"] = "Unknown",
        ["공격자"] = "Attacker",
        ["방어자"] = "Defender",
        ["미반영 효과"] = "Effects not counted",
        ["카테고리 이동"] = "Jump to Category",
        ["인카운트 추천"] = "Encounter Advice",
        ["인카운트 화면에서 손패 카드까지 계산해\n공격·놓아주기를 추천합니다."] = "Recommends Attack or Let Go on the encounter screen, taking the cards in your hand into account.",
        ["인카운트 화면에서 추천하지 않습니다."] = "Does not show advice on the encounter screen.",
        ["인카운트 선택 버튼"] = "Encounter choice buttons",
        ["방어·회피 추천"] = "Defend/Evade Advice",
        ["방어를 추천하고, 회피로 살 확률이\n더 높을 때는 회피를 추천합니다."] = "Recommends Defend, or Evade when evading gives a better chance to survive.",
        ["방어·회피를 추천하지 않습니다."] = "Does not recommend Defend or Evade.",
        ["방어·회피 버튼"] = "Defend and Evade buttons",
        ["카드 추천"] = "Card Advice",
        ["낼 카드 조합을 추천하고\nKO 확률·피해 변화를 보여줍니다."] = "Recommends which cards to play and shows how they change the KO chance or damage.",
        ["공격할 때"] = "When Attacking",
        ["방어할 때"] = "When Defending",
        ["확률 우선"] = "Best Chance",
        ["카드 아끼기"] = "Save Cards",
        ["둘 다 표시"] = "Show Both",
        ["KO 확률이 가장 높은\n카드 조합을 추천합니다."] = "Recommends the cards with the best chance to KO.",
        ["내 KO 확률이 가장 낮은\n카드 조합을 추천합니다."] = "Recommends the cards with the lowest KO Risk.",
        ["KO 확률이 크게 떨어지지 않게\n카드를 덜 쓰는 조합을 추천합니다."] = "Recommends fewer cards with a similar KO chance.",
        ["내 KO 확률이 크게 오르지 않게\n카드를 덜 쓰는 조합을 추천합니다."] = "Recommends fewer cards with similar KO Risk.",
        ["카드를 아끼는 조합은 실선,\n더 내면 유리한 카드는 점선입니다."] = "Solid for fewer cards.\nAdd dashed to boost odds.",
        ["코스트"] = "Cost",
        ["카드를 추천하지 않습니다."] = "Does not recommend cards.",
        ["전투 손패 카드"] = "Your hand in battle",
        ["슈팅 스타 표시"] = "Shooting Star",
        ["놓아줄 때 몬스터에게 주는 피해와\n얻는 스타라이트를 보여줍니다."] = "Shows the damage dealt to the monster and the Starlight gained if you let it go.",
        ["놓아주기 버튼에 표시하지 않습니다."] = "Does not show anything on the Let Go button.",
        ["인카운트 놓아주기 버튼"] = "Encounter Let Go button",
        ["카드 호버 조건"] = "Preview on Card Hover",
        ["카드에 마우스를 올리면\n카드 사용 후 조건으로 보여줍니다."] = "Hover a card to see the target as if you had played it.",
        ["카드에 마우스를 올려도\n지금 조건을 그대로 보여줍니다."] = "Hovering a card does not change the target.",
        ["관전 전투 표시"] = "Spectated Battles",
        ["다른 사람 전투에서도\n조건을 보여줍니다."] = "Also shows the target in battles you spectate.",
        ["내 전투에서만 보여줍니다."] = "Shown only in your own battles.",
        ["표시할 조건"] = "Target to Show",
        ["확정은 보너스와 상관없이 되고,\n최선(KO 가능?)은 잘 나와야 됩니다."] = "Guaranteed: works with any card bonus.\nBest Case (Can KO?): needs a good card bonus.",
        ["확정 우선"] = "Guaranteed First",
        ["최선"] = "Best Case",
        ["항상 최선 조건을 보여줍니다."] = "Always shows the best-case target.",
        ["확정 조건을 보여주고, 없으면\n최선 조건을 보여줍니다."] = "Shows the guaranteed target, or the best-case one if there is none.",
        ["다른 사람 전투"] = "Battles you spectate",
        ["손패 장수"] = "Hand Count",
        ["양쪽의 공개 손패 장수를\n보여줍니다."] = "Shows the public hand counts of both sides.",
        ["손패 장수를 보여주지 않습니다."] = "Hand counts are hidden.",
        ["공개 효과 아이콘"] = "Effect Icons",
        ["양쪽의 공개 효과를 아이콘으로 보여줍니다.\n아이콘에 마우스를 올리면 설명이 나옵니다."] = "Shows the public effects of both sides as icons.\nHover an icon for its description.",
        ["효과 아이콘을 보여주지 않습니다."] = "Effect icons are hidden.",
        ["반격 아이콘"] = "Counterattack Icons",
        ["인카운트·전투에서 반격 가능 여부를\n아이콘으로 보여줍니다."] = "Shows whether a counterattack is possible in encounters and battles.",
        ["반격 아이콘을 보여주지 않습니다."] = "Counterattack icons are hidden.",
        ["슈슈 쉴드"] = "Shiyu-Shiyu Shield",
        ["슈슈 쉴드 효과와 방어 잠금을\n사용합니다."] = "Turns on the Shiyu-Shiyu Shield effect and Defend Lock.",
        ["슈슈 쉴드 효과와 방어 잠금을\n모두 쓰지 않습니다."] = "Turns off both the Shiyu-Shiyu Shield effect and Defend Lock.",
        ["몬스터 피해"] = "Monster damage",
        ["스타라이트"] = "Starlight",
        ["피해"] = "DMG",
        ["또는"] = "or",
        ["스크롤바에 마우스를 올리면 카테고리 이름이 모두 보이고,\n점이나 이름을 누르면 그 카테고리로 이동합니다."] = "Hover the scroll bar to see every category.\nClick a dot or name to jump there.",
        ["설정 검색"] = "Search Settings",
        ["이름·설명·위치 태그에서 찾습니다.\n이름 밖에서 찾은 설정은\n이름 아래에 그 이유가 나옵니다."] = "Finds settings by name, description or location tag. If the match is not in the name, the matching text appears below it.",
        ["검색 지우기"] = "Clear Search",
        ["검색어를 지우고\n전체 목록으로 돌아갑니다."] = "Clears the search and returns to the full list.",
        ["이름·설명·위치로 찾기"] = "Name, description or location",
        ["이름·설명·위치 글자로 찾습니다"] = "Searches names, descriptions and locations",
        ["모드 계산에 넣지 않은 효과입니다."] = "Not counted in the mod's calculation.",
        ["KO 확률과 피해가 실제와 다를 수 있습니다."] = "Actual KO chance and damage may differ.",
        ["이번 공격으로 받는 피해"] = "Damage taken from this attack",
        ["이번 공격으로 주는 피해"] = "Damage dealt by this attack",
        // Received Likes' note on a muted sender's card (2026-11-16). Official terms: 이모티콘 차단 = Block Emojis; the
        // friend screen's 차단 = Blacklist.
        ["보낸 좋아요 미표시"] = "Likes From This Player Hidden",
        ["이번 경기에서 이 플레이어의 이모티콘을 차단했습니다."] = "You blocked this player's emojis in this match.",
        ["친구 목록에서 차단한 플레이어라 경기마다 이모티콘이 자동으로 차단됩니다."] = "You blacklisted this player, so their emojis are blocked in every match.",
        ["좋아요 알림은 채팅 메시지로 오는데, 게임이 차단한 플레이어의 메시지를 받자마자 버려서 도장으로 셀 수 없습니다."] = "Like notifications arrive as chat messages, and the game discards messages from blocked players, so their likes cannot be shown here.",
        ["다른 플레이어가 보낸 좋아요는 그대로 표시되고, 이 차단은 이번 경기에만 적용됩니다."] = "Likes from other players still show. This block lasts for this match only.",
        ["다른 플레이어가 보낸 좋아요는 그대로 표시되고, 친구 목록에서 차단을 풀기 전까지 계속 적용됩니다."] = "Likes from other players still show. This block stays until you remove them from your blacklist.",
        ["이 효과는 아직 모드 계산에 들어가지 않습니다. 위 조건은 이 효과를 빼고 계산해서 실제 결과와 다를 수 있습니다."] = "These effects are not part of the mod's calculation yet. The targets above are worked out without them, so the actual result may differ.",
        ["정보 부족"] = "Unknown",
        ["불가"] = "None",
        ["추천"] = "Recommended",
        ["놓아주기"] = "Let Go",
        ["사용 불가"] = "Unavailable",
        ["성능"] = "Performance",
        ["적용됨"] = "Active",
        ["PvE 경기"] = "PvE matches",
        ["인디케이터 갱신 최적화"] = "Indicator Optimization",
        ["백그라운드 프레임 제한"] = "Limit FPS in Background",
        ["게임 프레임을 30fps로 제한하고\n돌아오면 원래대로 되돌립니다."] = "Limits the game to 30 FPS until you return.",
        ["인디케이터마다 초당 약 7회,\n하나씩 번갈아 갱신합니다."] = "Updates each indicator in turn, about 7 times a second.",
        ["UI 렌더링 순서 최적화"] = "UI Draw Order Optimization",
        ["UI 애니메이션 재생 중에도\n초당 20회만 계산합니다."] = "Only 20 updates a second, even during animations.",
        ["회피 불가"] = "Cannot evade",
        ["방어"] = "Defend",
        ["회피"] = "Evade",
        ["예상 피해"] = "Damage",
        ["평균 피해"] = "Avg DMG",
        ["실패 시 피해"] = "Damage if hit",
        ["카드 없이"] = "No cards",
        ["카드 사용"] = "Cards",
        ["상대 KO"] = "Enemy KO",
        ["내 KO"] = "KO Risk",
        ["현재 수치"] = "Value",
        ["중첩·진행"] = "Stacks/progress",
        ["남은 턴"] = "Turns left",
        ["게임 필드 변경 · 로그 확인"] = "Game fields changed; check log.",
        ["게임 함수 변경 · 로그 확인"] = "Game methods changed; check log.",
        ["게임 API 타입 변경 · 로그 확인"] = "Game API changed; check log.",
        ["필수 타입·UI 없음 · 로그 확인"] = "Required type/UI missing; check log.",
        ["호환성 오류 · 재시작 필요"] = "Compatibility error; restart required.",
    };
    private static readonly Regex Phrases = new(string.Join("|",
        English.Keys.OrderByDescending(k => k.Length).Select(Regex.Escape)), RegexOptions.CultureInvariant);
    internal static string SearchCount(int count) =>
        count.ToString(System.Globalization.CultureInfo.InvariantCulture) + (Korean ? "개" : " found");
    // The development-only frame test's capsule (FrameProbe).
    internal static string FrameTestStatus(int step, int steps, string name, int seconds, string? paused)
    {
        var stepName = Korean
            ? name switch { "base" => "기준", "sortsNative" => "그리기 순서 원래대로", "platesNative" => "이름표 원래대로", "scale50" => "렌더 크기 50%", "noShadows" => "그림자 끔", "noPost" => "후처리 끔", "msaa1" => "MSAA 1x", "modPaused" => "BAP 멈춤", "base2" => "기준 다시", _ => name }
            : name switch { "base" => "Base", "sortsNative" => "Game Draw Order", "platesNative" => "Game-drawn Plates", "scale50" => "Render Scale 50%", "noShadows" => "Shadows Off", "noPost" => "Post-processing Off", "msaa1" => "MSAA 1x", "modPaused" => "BAP Paused", "base2" => "Base Again", _ => name };
        if (paused != null) return Korean ? $"프레임 측정 {step}/{steps} · {stepName} · 일시정지: {FrameTestReason(paused)}" : $"Frame test {step}/{steps} · {stepName} · paused: {FrameTestReason(paused)}";
        return Korean ? $"프레임 측정 {step}/{steps} · {stepName} · {seconds}초" : $"Frame test {step}/{steps} · {stepName} · {seconds} s";
    }
    internal static string FrameTestEnd(string reason) => reason switch
    {
        "done" => Korean ? "프레임 측정 완료 · 결과는 진단 로그에 있습니다" : "Frame test done · results are in the diagnostics log",
        "no diagnostics" => Korean ? "프레임 측정은 진단 로그가 켜져 있어야 합니다" : "The frame test needs the diagnostics log on",
        "no field" => Korean ? "프레임 측정은 필드에서만 할 수 있습니다" : "The frame test runs on the field only",
        _ => (Korean ? "프레임 측정 중단: " : "Frame test stopped: ") + FrameTestReason(reason),
    };
    // The development menu (DevMenu, Ctrl+`): its title and its items, by DevMenuPlan's ids.
    // The development menu and its capsules are Korean only (user-decided 2026-12-15): only the developer sees them.
    internal static string DevMenuTitle => "디버깅 모드 · 숫자 키로 실행 · Ctrl+`로 닫기";
    internal static string DevMenuItem(string id) => id switch
    {
        "updatePreview" => "업데이트 알림 미리보기",
        "progressPreview" => "업데이트 진행 표시 미리보기",
        "manualInstall" => "수동 설치 모의 실험 켜기/끄기",
        "homePreview" => "특별 홈 버튼 미리보기 켜기/끄기",
        "blacklistFull" => "서버 차단 목록 가득 찬 상태 켜기/끄기",
        "frameProbe" => "프레임 병목 측정 시작/중단",
        "monsterPlates" => "몬스터 이름표 직접 배치 켜기/끄기",
        "botMarker" => "포인터 아래 플레이어 연결 상태 넘기기",
        "pipGuide" => "Fight PiP 안내 다시 보기",
        "airbagShow" => "모든 전투에서 에어백 연출 보기 켜기/끄기",
        "pipSolo" => "Fight PiP 혼자 시험: 상대 말풍선",
        "fakeBuffs" => "버프 캡슐에 가짜 버프 채우기/제거",
        "inviteGuard" => "초대 후 시작 버튼 잠금 테스트",
        "replayErrors" => "리플레이 복원 오류 미리보기",
        "settingUnavailable" => "포인터 아래 설정 '사용 불가' 보기/복구",
        "uiMeasure" => "UI 측정 모드 켜기/끄기",
        "shapeGuard" => "둥근 도형 보호 켜기/끄기",
        "shapeUnload" => "미사용 리소스 해제 재현",
        _ => id,
    };
    // An on/off item's capsule (DevMenu.Toggled): its label with the new state.
    internal static string DevMenuToggled(string id, bool on) => DevMenuItem(id).Replace("켜기/끄기", on ? "켜짐" : "꺼짐");
    internal static string DevMenuFakeBuffs(int count) => count == 0 ? "버프 캡슐 · 가짜 버프 제거" : $"버프 캡슐 · 가짜 버프로 {count}개까지 채움";
    internal static string DevMenuReplayErrors(int step) => DevMenuItem("replayErrors") + (step == 0 ? " 종료" : $" · {step}/5");
    internal static string DevMenuInviteBusy => "이미 잠겨 있습니다";
    internal static string DevMenuReplayBusy => "복원 중에는 미리보기를 사용할 수 없습니다";
    // A pick its action could not run: what it needs.
    internal static string DevMenuMiss(string id) => DevMenuItem(id) + " · " + (id switch
    {
        "botMarker" => "포인터를 플레이어 바 위에 두고 누르세요",
        "settingUnavailable" => "포인터를 설정 줄 위에 두고 누르세요",
        "inviteGuard" => "시작 버튼에 마우스를 올리세요",
        "replayErrors" => "복원 줄에 마우스를 올리세요",
        _ => "지금은 실행되지 않음",
    });
    // pipGuide outside a watched fight that started full screen.
    internal static string DevMenuGuideLater(bool fullStart) => fullStart
        ? "Fight PiP 안내 · 다음 관전 전투에서 표시"
        : "Fight PiP 안내 · 관전 시작 화면이 작은 창이라 표시되지 않음";
    // The development-only click measure's capsule (UiMeasure, the development menu's uiMeasure).
    internal static string UiMeasureMode(bool on) => on ? "UI 측정 모드 켜짐 · 클릭마다 화면도 저장합니다" : "UI 측정 모드 꺼짐 · 클릭 수치만 저장합니다";
    private static string FrameTestReason(string reason) => Korean
        ? reason switch { "fight" => "전투", "settings" => "모드 설정", "game settings" => "게임 설정", "unfocused" => "창 전환", "cancelled" => "다시 누름", "scene changed" => "장면 전환", "pvp" => "PvP", _ => reason }
        : reason switch { "fight" => "battle", "settings" => "mod settings", "game settings" => "game settings", "unfocused" => "window switched", "cancelled" => "pressed again", "scene changed" => "scene changed", "pvp" => "PvP", _ => reason };
    // The Delay Range in tenths of a second: the row's value and the help box's body, which follow the grips.
    internal static string ThanksRangeValue(int lo, int hi) => lo == hi ? Korean ? $"{Tenths(lo)}초" : $"{Tenths(lo)} s"
        : Korean ? $"{Tenths(lo)}~{Tenths(hi)}초" : $"{Tenths(lo)}-{Tenths(hi)} s";
    // Two lines that fit the help box's 324 at the game's size 22 (round 7, user-chosen 2026-12-13), above its time line.
    internal static string ThanksRangeHelp(int lo, int hi) => hi == 0 ? Korean ? "감사 핑이 뜨면 바로 보냅니다." : "Sends as soon as\nthe Thanks ping appears."
        : lo == hi ? Korean ? $"감사 핑이 뜬 뒤 {Tenths(lo)}초\n기다렸다가 보냅니다." : $"Sends {Tenths(lo)} s after\nthe Thanks ping."
        : Korean ? $"감사 핑이 뜬 뒤 {Tenths(lo)}~{Tenths(hi)}초 사이\n무작위로 기다렸다 보냅니다." : $"Waits a random {Tenths(lo)}-{Tenths(hi)} s\nafter the Thanks ping.";
    // The time line's ends and the word between them; spelled here, not in the English table, which also replaces phrases.
    internal static string ThanksRangeEnd(bool deadline) => deadline ? Korean ? "전송 마감" : "Deadline" : Korean ? "전송 가능" : "Available";
    internal static string ThanksRangeTime => Korean ? "시간" : "Time";
    // The help pictures of Automatic Updates and Target to Show (round 8, 2026-12-13); short words stay out of the dictionary,
    // whose phrases would also replace them inside other texts.
    internal static string UpdateStep(int step) => step switch { 0 => Korean ? "확인" : "Check", 1 => Korean ? "받기" : "Download", _ => Korean ? "적용" : "Apply" };
    internal static string UpdateStepBy(bool automatic) => automatic ? Korean ? "자동" : "Auto" : Korean ? "업데이트 버튼" : "Update button";
    internal static string UpdateNextLaunch => Korean ? "다음 실행부터" : "On next launch";
    internal static string KoExample => Korean ? "예: 방어 주사위 2 이하, 카드 보너스 +1~3" : "e.g. defense die 2 or less, bonus +1~3";
    internal static string KoDieGroup(int group) => group switch { 0 => Korean ? "KO 안 됨" : "No KO", 1 => Korean ? "보너스 따라" : "Depends on bonus", _ => Korean ? "항상 KO" : "Always KO" };
    // Under the groups of cards in Card Advice's picture: the cards to play, those in a solid outline, with those in a dashed one, the one left.
    internal static string CardGroup(int group) => group switch { 0 => Korean ? "추천 조합" : "Play these", 1 => Korean ? "실선만 내면" : "Solid only", 2 => Korean ? "점선도 내면" : "Plus dashed", _ => Korean ? "아낀 카드" : "Card saved" };
    // A failed setting's word; a chip has no room for the whole English one beside its name and switch.
    internal static string Closed(bool chip) => chip && !Korean ? "Broken" : Text("사용 불가");
    // The pictures of the performance rows.
    internal static string OptimizationTag(bool after) => after ? Korean ? "적용 후" : "After" : Korean ? "적용 전" : "Before";
    // The rows of 성능 in ModUi.OptimizationPicture's order: the indicators, the drawing order, the game behind another window.
    internal static string OptimizationRate(int kind, bool after) => kind == 2 ? Korean ? after ? "30fps" : "120fps" : after ? "30 FPS" : "120 FPS"
        : !after ? Korean ? "매 프레임" : "Every frame" : kind == 1 ? Korean ? "초당 20회" : "20/s" : Korean ? "초당 약 7회" : "~7/s";
    internal static string Milliseconds(int time) => Korean ? $"{time}ms" : $"{time} ms";
    internal static string Times(int count) => Korean ? "회" : count == 1 ? "time" : "times";
    internal static string KoKindNote(bool best) => best ? Korean ? "보너스 +3이면 KO" : "KO with +3" : Korean ? "보너스 +1이어도 KO" : "KO even with +1";
    internal static string ThanksRangeSecond(int second) => second is 0 or 5 ? Korean ? $"{second}초" : $"{second} s" : second.ToString(System.Globalization.CultureInfo.InvariantCulture);
    private static string Tenths(int tenths) => (tenths / 10f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
    internal static string SearchEmpty(string query) => Korean ? $"‘{query}’에 맞는 설정이 없습니다" : $"No settings match ‘{query}’";

    internal static string Text(string text)
    {
        if (Korean || text.Length == 0) return text;
        if (English.TryGetValue(text, out var english)) return english;
        return Phrases.Replace(text, match => English[match.Value]);
    }

    internal static string AutomaticStatus(AutomaticUpdateStatus status, bool transitionWaiting) => transitionWaiting && status == AutomaticUpdateStatus.TransitionRequired
        ? Korean ? "채널 전환 대기" : "Waiting for Channel Switch" : AutomaticStatus(status);
    internal static string AutomaticStatus(AutomaticUpdateStatus status) => Korean ? status switch
    {
        AutomaticUpdateStatus.NotConfigured => "업데이트 미설정", AutomaticUpdateStatus.Idle => "대기",
        AutomaticUpdateStatus.MissingAssets => "수동 다운로드 필요", AutomaticUpdateStatus.Downloading => "다운로드 중",
        AutomaticUpdateStatus.Preparing => "검증 중", AutomaticUpdateStatus.Ready => "준비됨", AutomaticUpdateStatus.Queued => "적용 중",
        AutomaticUpdateStatus.Cancelling => "취소 기록 중", AutomaticUpdateStatus.CancelFailed => "취소 기록 실패",
        AutomaticUpdateStatus.CheckingInstallation => "설치 상태 확인 중", AutomaticUpdateStatus.RecoveryRequired => "복구 필요",
        AutomaticUpdateStatus.FilesBusy => "업데이트 파일 사용 중", AutomaticUpdateStatus.AlreadyClaimed => "처리된 업데이트 요청",
        AutomaticUpdateStatus.Cancelled => "취소됨", AutomaticUpdateStatus.ManualUpgradeRequired => "수동 업그레이드 필요",
        AutomaticUpdateStatus.RetryWaiting => "재시도 대기", AutomaticUpdateStatus.FaultDisabled => "실패로 자동 OFF", AutomaticUpdateStatus.FaultStorageFailed => "실패 기록/설정 저장 확인 필요", AutomaticUpdateStatus.Reactivating => "다시 사용 준비 중",
        AutomaticUpdateStatus.TransitionRequired => "채널 전환 확인 필요", AutomaticUpdateStatus.Committed => "적용 완료", _ => "업데이트 실패"
    } : status switch
    {
        AutomaticUpdateStatus.NotConfigured => "Not Configured", AutomaticUpdateStatus.Idle => "Idle",
        AutomaticUpdateStatus.MissingAssets => "Manual Download Required", AutomaticUpdateStatus.Downloading => "Downloading",
        AutomaticUpdateStatus.Preparing => "Verifying", AutomaticUpdateStatus.Ready => "Ready", AutomaticUpdateStatus.Queued => "Applying",
        AutomaticUpdateStatus.Cancelling => "Cancelling", AutomaticUpdateStatus.CancelFailed => "Cancellation Not Confirmed",
        AutomaticUpdateStatus.CheckingInstallation => "Checking Installation", AutomaticUpdateStatus.RecoveryRequired => "Recovery Required",
        AutomaticUpdateStatus.FilesBusy => "Update Files In Use", AutomaticUpdateStatus.AlreadyClaimed => "Already Being Processed",
        AutomaticUpdateStatus.Cancelled => "Cancelled", AutomaticUpdateStatus.ManualUpgradeRequired => "Manual Upgrade Required",
        AutomaticUpdateStatus.RetryWaiting => "Waiting to Retry", AutomaticUpdateStatus.FaultDisabled => "Disabled After Failure", AutomaticUpdateStatus.FaultStorageFailed => "Could Not Save Failure State", AutomaticUpdateStatus.Reactivating => "Re-enabling Updates",
        AutomaticUpdateStatus.TransitionRequired => "Confirm Channel Switch", AutomaticUpdateStatus.Committed => "Applied", _ => "Update Failed"
    };
    internal static string AutomaticDetails(AutomaticUpdateStatus status, string? recoveryStage = null, Updating.UpdateFault? fault = null, ReleaseChannel? channel = null, bool transitionWaiting = false) => AutomaticStatus(status, transitionWaiting) + "\n" + (transitionWaiting && status == AutomaticUpdateStatus.TransitionRequired
        ? Korean ? "선택한 채널에는 설치된 버전보다 새 버전이 아직 없습니다. 새 버전이 나오면 이곳에서 전환을 확인할 수 있습니다." : "The selected channel has no version newer than the installed one yet. When one is released, you can confirm the switch here."
        : status == AutomaticUpdateStatus.NotConfigured
        ? channel is ReleaseChannel.Stable or ReleaseChannel.PreRelease
            ? Korean ? "업데이트 설정과 설치 상태를 확인하세요. 공개 채널은 토큰이 필요 없습니다." : "Check update settings and installation. Public channels need no token."
            : Korean ? "업데이트 설정과 설치 상태를 확인하세요. 비공개 베타는 토큰 인증이 필요합니다." : "Check update settings and installation. Private Beta requires a token."
        : status == AutomaticUpdateStatus.TransitionRequired ? Korean ? "대상 채널과 버전을 확인한 뒤 전환을 승인하세요. 업데이트 채널을 설치된 채널로 되돌리면 그 채널의 업데이트를 계속 받습니다." : "Review the target channel and version, then confirm the switch. Select the installed channel again to keep receiving its updates."
        : status == AutomaticUpdateStatus.RecoveryRequired ? Korean ? "미완료 업데이트를 확인했습니다. 게임을 다시 시작하면 자동으로 복구합니다. 계속 이 상태이면 게임을 닫고 Install.cmd를 다시 실행하세요. 백업은 보존됩니다." : "An unfinished update needs recovery. Restart the game to recover it automatically. If this status remains, close the game and run Install.cmd again. Backups are preserved."
        : status == AutomaticUpdateStatus.FaultStorageFailed ? Korean ? "실패 기록이나 설정을 저장하지 못했습니다. 자동 실행을 차단했습니다. 저장 위치와 복구 상태를 확인한 뒤 상태를 다시 확인하세요." : "The failure record or settings could not be saved, so automatic updates are blocked. Check the storage location and recovery state, then use Recheck Installation."
        : status == AutomaticUpdateStatus.CancelFailed ? Korean ? "취소 완료를 확인하지 못했습니다. 업데이트를 다시 실행하지 말고 복구 안내를 확인하세요." : "The cancellation could not be confirmed. Check the recovery guidance before trying again."
        : status == AutomaticUpdateStatus.Cancelling ? Korean ? "취소를 기록하고 있습니다." : "Cancelling the update."
        : status == AutomaticUpdateStatus.ManualUpgradeRequired ? Korean ? "설치를 자동으로 변경할 수 없습니다. 수동 업그레이드가 필요합니다." : "This installation requires a manual upgrade."
        : Korean ? "다운로드·적용 상태를 표시합니다." : "Shows the update's download and install status.")
        + (fault == null ? "" : "\n" + (Korean ? "자동 다운로드와 자동 적용을 OFF로 저장합니다. 원인을 해결하고 ‘다시 사용’을 선택하면 두 옵션을 ON으로 복원합니다.\n실패 단계/원인: " : "Automatic downloading and applying were turned OFF. Fix the cause, then select Re-enable Updates to turn both back ON.\nFailed step/reason: ") + FaultPhaseText(fault.Phase) + "/" + FaultReasonText(fault.Reason)
            + (fault.PreferencesSaveFailed ? Korean ? "\n설정 저장에 실패했습니다. 실패 표지가 자동 실행을 계속 차단합니다." : "\nSettings could not be saved. The saved failure record keeps automatic updates blocked." : ""))
        + (status == AutomaticUpdateStatus.RetryWaiting ? Korean ? "\n최대 두 번 시도합니다. 대기 중에는 네트워크 요청을 보내지 않습니다." : "\nTries at most twice. Sends no network requests while waiting." : "")
        + (status == AutomaticUpdateStatus.Committed ? Korean ? "\n게임을 다시 시작하면 새 버전을 사용합니다." : "\nRestart the game to use the new version." : "");

    private static string FaultPhaseText(Updating.FaultPhase phase) => Korean ? phase switch {
        Updating.FaultPhase.Download => "다운로드", Updating.FaultPhase.Verification => "서명/파일 검증", Updating.FaultPhase.Preparation => "준비", Updating.FaultPhase.Apply => "적용", _ => "복구"
    } : phase.ToString();
    private static string FaultReasonText(Updating.FaultReason reason) => Korean ? reason switch {
        Updating.FaultReason.Network => "네트워크 오류", Updating.FaultReason.Timeout => "시간 초과", Updating.FaultReason.Authentication => "인증 오류", Updating.FaultReason.Access => "접근 오류", Updating.FaultReason.RateLimited => "요청 제한",
        Updating.FaultReason.Integrity => "검증 실패", Updating.FaultReason.Preparation => "준비 실패", Updating.FaultReason.Apply => "적용 실패", Updating.FaultReason.Recovery => "복구 실패", Updating.FaultReason.Interrupted => "작업 중단",
        Updating.FaultReason.Storage => "저장 실패", _ => "수동 업그레이드 필요"
    } : reason switch {
        Updating.FaultReason.Network => "Network error", Updating.FaultReason.Timeout => "Timed out", Updating.FaultReason.Authentication => "Sign-in error", Updating.FaultReason.Access => "Access error", Updating.FaultReason.RateLimited => "Rate limited",
        Updating.FaultReason.Integrity => "Verification failed", Updating.FaultReason.Preparation => "Preparation failed", Updating.FaultReason.Apply => "Apply failed", Updating.FaultReason.Recovery => "Recovery failed", Updating.FaultReason.Interrupted => "Interrupted",
        Updating.FaultReason.Storage => "Could not save", _ => "Manual upgrade required"
    };

    internal static string UpdateStatus(ReleaseUpdateStatus status) => Text(status switch
    {
        ReleaseUpdateStatus.NotConfigured => Korean ? "업데이트 미설정" : "Update Not Configured",
        ReleaseUpdateStatus.NotChecked => "미확인",
        ReleaseUpdateStatus.Checking => "확인 중",
        ReleaseUpdateStatus.RetryWaiting => "확인 대기",
        ReleaseUpdateStatus.UpToDate => "최신 버전",
        ReleaseUpdateStatus.Available => "새 버전 있음",
        ReleaseUpdateStatus.AuthenticationRequired => "인증 필요",
        ReleaseUpdateStatus.AccessUnavailable => "접근할 수 없음",
        ReleaseUpdateStatus.RateLimited => "요청 제한",
        ReleaseUpdateStatus.Stale => "이전 확인 결과",
        ReleaseUpdateStatus.Incomplete => "일부만 확인됨",
        ReleaseUpdateStatus.Cancelled => "확인 취소됨",
        _ => "확인 실패"
    });

    internal static string UpdateNotificationDetails(ReleaseUpdate release, string current,
        AutomaticUpdateStatus automatic, ReleaseUpdateStatus check, bool matchingTarget = true)
    {
        var status = !matchingTarget || automatic == AutomaticUpdateStatus.NotConfigured ? UpdateStatus(check) : AutomaticStatus(automatic);
        var guidance = !matchingTarget ? Korean ? "이 릴리즈와 일치하는 작업 상태가 없습니다. 업데이트 설정에서 현재 작업을 확인하세요." : "This release is not the one being updated to. Check the current update in Update Settings." : automatic switch
        {
            AutomaticUpdateStatus.Downloading or AutomaticUpdateStatus.Preparing or AutomaticUpdateStatus.RetryWaiting =>
                Korean ? "준비가 끝나면 자동 적용 설정에 따라 바로 적용합니다." : "Once ready, it is applied right away if Apply Automatically is on.",
            AutomaticUpdateStatus.TransitionRequired => Korean ? "채널 전환은 업데이트 설정에서 별도로 확인하고 승인해야 합니다." : "Channel switches are confirmed separately in Update Settings.",
            // Ready waits for the player's own apply when automatic apply is off (user-reported 2026-12-14: a restart there
            // left the update unapplied), so the line names the button.
            AutomaticUpdateStatus.Ready => Korean ? "업데이트 설정에서 '업데이트 적용'을 눌러야 다음 실행부터 새 버전을 사용합니다." : "Press Apply Update in Update Settings. The new version then takes effect on the next launch.",
            AutomaticUpdateStatus.Queued => Korean ? "업데이트를 적용하고 있습니다. 다음 실행부터 새 버전을 사용합니다." : "Applying the update. The new version takes effect on the next launch.",
            AutomaticUpdateStatus.Cancelled or AutomaticUpdateStatus.Cancelling => Korean ? "취소 상태는 업데이트 설정에서 확인할 수 있습니다." : "Check the cancellation status in Update Settings.",
            AutomaticUpdateStatus.FaultDisabled or AutomaticUpdateStatus.FaultStorageFailed or AutomaticUpdateStatus.RecoveryRequired or AutomaticUpdateStatus.CancelFailed or AutomaticUpdateStatus.Failed =>
                Korean ? "업데이트 설정에서 실패 또는 복구 상태를 확인하세요." : "Check Update Settings for failure or recovery status.",
            _ => Korean ? "업데이트 설정에서 자세한 내용을 확인하세요." : "Open Update Settings for details."
        };
        // Release text is never translated or parsed as markup; only its Markdown marks are dropped.
        var notes = ReleaseUpdates.DisplayNotes(ReleaseUpdates.PlainText(release.Notes, ReleaseUpdates.MaxNotes), Korean);
        return Text("현재 버전") + ": " + current + "\n" + Text("새 버전") + ": " + release.Version
            + "\n\n" + Text("현재 업데이트 상태") + ": " + status
            + (check == ReleaseUpdateStatus.Available ? "" : "\n" + UpdateStatus(check)) + "\n\n" + guidance
            + "\n\n" + Text("변경 사항") + ":\n"
            + (notes.Length == 0 ? Text("변경 사항 없음") : notes);
    }

    // The manual install notice (2026-12-14) says only that this version cannot install itself, never why, so it also
    // fits a release that lost a file by mistake. korean null writes both languages, as safe mode's boxes do.
    internal static string ManualInstallBox(string version, bool? korean)
    {
        var ko = $"BetterAstralParty {version} 업데이트는 자동으로 설치할 수 없습니다.\r\n직접 설치하지 않으면 이후 업데이트도 자동으로 받지 못할 수 있습니다.\r\n\r\n"
            + "게임을 닫은 뒤 다운로드 페이지에서 설치 ZIP을 받아 Install.cmd를 실행하세요.\r\n\r\n예: 다운로드 페이지 열기\r\n아니요: 닫기";
        var en = $"The BetterAstralParty {version} update cannot be installed automatically.\r\nUntil you install it manually, you may not receive later updates automatically either.\r\n\r\n"
            + "Close the game, then download the installation ZIP from the download page and run Install.cmd.\r\n\r\nYes: open the download page\r\nNo: close";
        return korean switch { true => ko, false => en, null => ko + "\r\n\r\n" + en };
    }
    internal static string ManualInstallStatus => Korean ? "수동 설치 필요" : "Manual Install Required";
    internal static string ManualInstallMark => Korean ? "(수동 설치 필요)" : "(manual install required)";
    internal static string ManualInstallHelp(string current, string version) => ManualInstallStatus + "\n" + (Korean
        ? "이 버전은 자동으로 설치할 수 없습니다. 다운로드 페이지에서 설치 ZIP을 받아 Install.cmd로 설치하세요."
        : "This version cannot be installed automatically. Download the installation ZIP from the download page and install it with Install.cmd.")
        + "\n\n" + Text("현재 버전") + ": " + current + "\n" + Text("새 버전") + ": " + version;
    // The window keeps the notes' closing install line, which names the exact ZIP.
    internal static string ManualInstallDetails(ReleaseUpdate release, string current)
    {
        var notes = ReleaseUpdates.DisplayNotes(ReleaseUpdates.PlainText(release.Notes, ReleaseUpdates.MaxNotes), Korean, installLine: true);
        return Text("현재 버전") + ": " + current + "\n" + Text("새 버전") + ": " + release.Version + "\n\n" + (Korean
            ? "이 버전은 게임 안에서 자동으로 설치할 수 없습니다.\n설치하지 않으면 이후 업데이트도 자동으로 받지 못할 수 있습니다.\n\n설치 방법\n1. 게임을 닫습니다.\n2. 다운로드 페이지에서 설치 ZIP을 받아 압축을 풉니다.\n3. Install.cmd를 실행합니다."
            : "This version cannot be installed automatically in the game.\nUntil you install it, you may not receive later updates automatically either.\n\nHow to install\n1. Close the game.\n2. Download the installation ZIP from the download page and extract it.\n3. Run Install.cmd.")
            + "\n\n" + Text("변경 사항") + ":\n" + (notes.Length == 0 ? Text("변경 사항 없음") : notes);
    }

    // A lower or equal release on another channel is a switch target, not a new version.
    internal static string CheckStatus(ReleaseUpdateResult result) => result.Status == ReleaseUpdateStatus.Available && result.Release is { TransitionCandidate: true } target
        ? (Korean ? "전환 대상 " : "Switch target ") + target.Version : UpdateStatus(result.Status);
    // The player's own clock, minutes only: checks run at least a minute apart.
    internal static string LocalTime(DateTimeOffset time) => time.ToLocalTime().ToString("MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture);
    // The settings update row's pills: the check result and when it ran (today: time only). After a failed check the last
    // good result stays (Stale), so the first pill names the failure and the second the result it still shows.
    internal static (string First, string? Second) CheckPills(ReleaseUpdateResult result, DateTimeOffset now)
    {
        if (result.CheckedAt is not { } time) return (CheckStatus(result), null);
        var local = time.ToLocalTime();
        var clock = local.Date == now.ToLocalTime().Date ? local.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture) : LocalTime(time);
        if (result.Status == ReleaseUpdateStatus.Stale)
        {
            var earlier = UpdateStatus(result.Release == null ? ReleaseUpdateStatus.UpToDate : ReleaseUpdateStatus.Available);
            return (UpdateStatus(result.Failure ?? ReleaseUpdateStatus.Failed), Korean ? clock + " 기준 " + earlier : earlier + " as of " + clock);
        }
        return (CheckStatus(result), Korean ? clock + " 확인" : "checked " + clock);
    }
    // The channel switch row's first pill: the installed channel and version.
    internal static string InstalledPill(string channel, string version) => ChannelName(channel) + " " + version;
    internal static string CapsuleLabel(bool check, bool confirmable, bool waiting) => check ? Korean ? "다시 확인" : "Check Again"
        : confirmable ? Korean ? "전환" : "Switch" : waiting ? Korean ? "대기" : "Waiting" : Korean ? "확인 중" : "Checking";
    internal static string UpdateDetails(ReleaseUpdateResult result, string current)
    {
        var body = Text("현재 버전") + ": " + current + "\n" + CheckStatus(result);
        if (result.Failure is { } failure) body += " · " + UpdateStatus(failure);
        if (result.CheckedAt is { } time) body += "\n" + Text("마지막 확인") + ": " + LocalTime(time);
        if (result.RetryAt is { } retryAt) body += "\n" + Text("다음 확인") + ": " + LocalTime(retryAt);
        if (result.Release is not { } release) return body;
        body += "\n" + Text("새 버전") + ": " + release.Version;
        return body;
    }
}
