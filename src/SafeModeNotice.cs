using System.Runtime.InteropServices;
namespace BetterAstralParty;

// Safe mode has no game UI, and Windows Do Not Disturb drops notification-area balloons over a fullscreen game
// (observed 2026-10-29), so safe mode speaks through message boxes, and only when the player has to act.
// The mod language is unknown before the home menu, so each message carries Korean and English, like the safe-mode log lines.
internal static class SafeModeNotice
{
    // Asked after a failed start, before the game shows its first screen: Yes starts safe mode, No tries normally again.
    internal static string Choice(bool previousSafe) => (previousSafe
            ? "지난번에는 안전 모드로 실행했습니다.\r\n이번에도 안전 모드로 실행할까요?"
            : "지난번 실행에서 BetterAstralParty가 홈 화면까지 가지 못했습니다.\r\n안전 모드로 실행할까요?")
        + "\r\n\r\n예: 모드 기능을 끄고 업데이트만 확인합니다.\r\n아니요: 평소처럼 다시 시도합니다.\r\n\r\n"
        + (previousSafe ? "The game ran in safe mode last time.\r\nStart in safe mode again?" : "BetterAstralParty did not reach the home screen last time.\r\nStart in safe mode?")
        + "\r\n\r\nYes: mod features stay off and only updates run.\r\nNo: try again as usual.";

    // true: safe mode, false: another normal try, null: no answer. The game waits while the question is open.
    // BepInEx loads plugins when the first scene activates, so the (often fullscreen) game window may already exist.
    // An owned window always stays above its owner, but a hidden or minimized owner hides it too; then it stands alone.
    internal static bool? Ask(bool previousSafe, IntPtr window)
    {
        var owner = window != IntPtr.Zero && IsWindowVisible(window) && !IsIconic(window) ? window : IntPtr.Zero;
        StartupGuard.Stage("SafeModeQuestion", owner != IntPtr.Zero ? "OverGame" : window != IntPtr.Zero ? "GameHidden" : "NoGameWindow");
        // MB_YESNO | MB_ICONWARNING | MB_SETFOREGROUND | MB_TOPMOST; IDYES = 6, IDNO = 7.
        return MessageBoxW(owner, Choice(previousSafe), "BetterAstralParty", 0x4 | 0x30 | 0x10000 | 0x40000) switch { 6 => true, 7 => false, _ => null };
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int MessageBoxW(IntPtr owner, string text, string caption, uint type);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr window);

    // The box for the current update state, keyed so each one shows once; null says nothing new. Safe mode itself, a
    // download and its session-only stop stay silent: the player chose safe mode, and the next start downloads again.
    // automatic: a found update can download and apply by itself (no latch, both automatic settings ON).
    // manual: a release that cannot install automatically (ManualInstallPlan), held through rechecks.
    internal static (string Key, string Text)? Message(AutomaticUpdateStatus status, string target, bool available, bool automatic, bool loaderBroken = false, string manual = "")
    {
        if (target.Length == 0) return manual.Length == 0 ? null : ("manual:" + manual, ModText.ManualInstallBox(manual, null));
        if (loaderBroken && status == AutomaticUpdateStatus.Committed)
            return ("committed:" + target, $"BepInEx가 시작되지 않아 모드가 모두 꺼져 있습니다.\r\nBetterAstralParty {target} 업데이트를 적용했습니다. 게임을 다시 시작하세요.\r\n\r\n"
                + $"BepInEx did not start, so all mods are off.\r\nThe BetterAstralParty {target} update was applied. Restart the game.");
        if (status == AutomaticUpdateStatus.Committed)
            return ("committed:" + target, $"안전 모드에서 {target} 업데이트를 적용했습니다.\r\n게임을 다시 시작하면 새 버전으로 실행됩니다.\r\n\r\n"
                + $"The {target} update was applied in safe mode.\r\nRestart the game to use it.");
        // Before the blocked box: that one also fits, but only this one opens the download page.
        if (manual.Length != 0) return ("manual:" + manual, ModText.ManualInstallBox(manual, null));
        if (available && !automatic)
            return ("blocked:" + target, $"{target} 업데이트가 있지만 안전 모드에서 자동으로 적용할 수 없습니다.\r\n다운로드 페이지에서 설치 ZIP을 받아 Install.cmd로 설치하세요.\r\n\r\n"
                + $"The {target} update is available, but it cannot be applied automatically in safe mode.\r\nDownload the installation ZIP and run Install.cmd.");
        return null;
    }

    // LoaderRescue: BepInEx loads no plugin, and a newer build is known to work with this game.
    internal static string LoaderChoice(string version) => "BepInEx가 시작되지 않아 모드가 모두 꺼져 있습니다.\r\n새 BepInEx를 내려받아 바꿀까요? (" + version + ")\r\n\r\n"
        + "예: BepInEx만 바꾸고 설정과 다른 모드는 그대로 둡니다. 끝났다는 창이 뜰 때까지 게임을 켜 두세요.\r\n아니요: 아무것도 바꾸지 않고 다음 실행 때 다시 묻습니다.\r\n\r\n"
        + "BepInEx did not start, so all mods are off.\r\nDownload a newer BepInEx and replace it? (" + version + ")\r\n\r\n"
        + "Yes: only BepInEx is replaced; your settings and other mods stay. Keep the game open until a message says it is done.\r\nNo: nothing changes, and you will be asked again on the next launch.";
    internal const string LoaderReplaced = "BepInEx를 새 버전으로 바꿨습니다.\r\n게임을 다시 시작하면 모드가 켜집니다.\r\n\r\nBepInEx was replaced.\r\nRestart the game to run your mods.",
        LoaderKept = "BepInEx를 바꾸지 못해 그대로 뒀습니다.\r\n다운로드 페이지에서 설치 ZIP을 받아 Install.cmd로 설치하세요.\r\n\r\nBepInEx could not be replaced and was left unchanged.\r\nDownload the installation ZIP and run Install.cmd.";
    internal static bool AskLoader(string version) => MessageBoxW(IntPtr.Zero, LoaderChoice(version), "BetterAstralParty", 0x4 | 0x30 | 0x10000 | 0x40000) == 6;

    internal enum RecoveryStop { OtherInstance, Restart, Failed }

    // UpdateStartup kept BAP off for this start. The BepInEx console is off by default, so without this box the player
    // would see the game without BAP and no reason (2026-11-13 code review); each start that stops says it again.
    internal static string Recovery(RecoveryStop stop) => stop switch
    {
        RecoveryStop.OtherInstance => "다른 게임 창에서 업데이트가 진행 중이라 이 창에서는 BetterAstralParty를 켜지 않았습니다.\r\n업데이트가 끝나면 게임을 다시 시작하세요.\r\n\r\n"
            + "Another game window is updating BetterAstralParty, so it stays off in this one.\r\nRestart the game once the update has finished.",
        RecoveryStop.Restart => "중단된 업데이트를 정리했습니다.\r\n게임을 다시 시작하면 BetterAstralParty가 켜집니다.\r\n\r\n"
            + "An interrupted update was cleaned up.\r\nRestart the game to run BetterAstralParty.",
        _ => "업데이트 복구가 필요해 BetterAstralParty를 켜지 않았습니다.\r\n게임을 닫고 Install.cmd를 다시 실행하세요.\r\n\r\n"
            + "An update needs recovery, so BetterAstralParty is off.\r\nClose the game and run Install.cmd again."
    };

    // The manual install notice's box: Yes opens the download page. No is the default button, so an Enter or Space meant
    // for the game opens no browser. Like Tell it stands alone and topmost on its own thread; answered gets true (Yes),
    // false (No) or null (no box). MB_YESNO | MB_ICONWARNING | MB_DEFBUTTON2 | MB_SETFOREGROUND | MB_TOPMOST.
    internal static void AskPage(string text, Action<bool?> answered) => new Thread(() =>
    {
        bool? yes = null;
        try { yes = MessageBoxW(IntPtr.Zero, text, "BetterAstralParty", 0x4 | 0x30 | 0x100 | 0x10000 | 0x40000) switch { 6 => true, 7 => false, _ => null }; } catch { }
        try { answered(yes); } catch { }
    }) { IsBackground = true, Name = "BAP manual install notice" }.Start();

    // Its own thread keeps updates running while the box is open. No window owns it, so the game stays usable,
    // and topmost keeps it above the fullscreen game. MB_OK | MB_ICONINFORMATION | MB_SETFOREGROUND | MB_TOPMOST.
    internal static void Tell(string text) => new Thread(() => { try { MessageBoxW(IntPtr.Zero, text, "BetterAstralParty", 0x40 | 0x10000 | 0x40000); } catch { } })
        { IsBackground = true, Name = "BAP safe-mode notice" }.Start();
}
