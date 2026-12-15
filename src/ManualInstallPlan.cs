using System.Text;
using System.Text.Json;
namespace BetterAstralParty;

// A release the installed client cannot take automatically: its installation ZIP is up and an update file is missing
// (ReleaseUpdateFiles.Missing). Pure decisions only (no Unity, files, network or Plugin), so self-test covers every case;
// ManualInstallNotice and SafeModeUpdater carry them out.
internal sealed record ManualInstallTarget(ReleaseUpdate Release, string Key);
internal enum ManualNotice { Wait, None, Box, Window }

// Seen: this run found the home panel; MenuAllowed: the home menu breaker is up (it also falls with CoreUi);
// ReadFailed: the home state threw; Waited: StartupGuard.HealthySeconds have passed; Idle/Eligible as UpdateNotificationHome.
internal readonly record struct ManualHome(bool Seen, bool MenuAllowed, bool ReadFailed, bool Waited, bool Idle, bool Eligible)
{
    internal bool Usable => Seen && MenuAllowed && !ReadFailed;
    // Known unusable: found but unusable, blocked, or still not found after the healthy-start time.
    internal bool Missing => !Usable && (Seen || !MenuAllowed || ReadFailed || Waited);
    internal string Token => Usable ? "usable" : Missing ? "missing" : "waiting";
}

internal static class ManualInstallPlan
{
    internal static ManualInstallTarget? Find(ReleaseUpdateResult result, int generation, string current, ReleaseChannel channel, AutomaticUpdateStatus automatic)
    {
        // The automatic state only says whether this run already applied an update.
        if (automatic == AutomaticUpdateStatus.Committed) return null;
        if (result.Status != ReleaseUpdateStatus.Available || result.Release is not { TransitionCandidate: false } release
            || release.Generation != generation) return null;
        if (!ReleaseUpdates.TryVersion(release.Version, out var target) || !ReleaseUpdates.TryVersion(current, out var installed)
            || target.CompareTo(installed) <= 0) return null;
        // Only a release read as missing an update file; odd replies and other channels end here.
        if (release.UpdateFiles != ReleaseUpdateFiles.Missing || release.DownloadRequest(current, channel) != null) return null;
        return new(release, ReleaseUpdates.VersionKey(release.Version));
    }

    // A recheck first reports Checking (no release), and failures keep showing the last result, so only a new answer
    // replaces the target: another Available, up to date, or no access. An installed version at or above it ends it.
    internal static ManualInstallTarget? Hold(ManualInstallTarget? held, ReleaseUpdateResult result, int generation, string current,
        ReleaseChannel channel, AutomaticUpdateStatus automatic)
    {
        if (automatic == AutomaticUpdateStatus.Committed) return null;
        if (held != null && (!ReleaseUpdates.TryVersion(held.Key, out var target) || !ReleaseUpdates.TryVersion(current, out var installed)
            || target.CompareTo(installed) <= 0)) held = null;
        return result.Status switch
        {
            ReleaseUpdateStatus.Available => Find(result, generation, current, channel, automatic),
            ReleaseUpdateStatus.UpToDate or ReleaseUpdateStatus.NotChecked or ReleaseUpdateStatus.NotConfigured
                or ReleaseUpdateStatus.AuthenticationRequired or ReleaseUpdateStatus.AccessUnavailable => null,
            _ => held
        };
    }

    // One notice a run until installed: the run that first announces a version shows the Windows warning box, later runs
    // the in-game window, and a run that cannot use the home screen or the window shows the box again.
    // recorded: an earlier run announced this version; windowAllowed: the update notice breaker is up.
    internal static ManualNotice Choose(bool announcedThisRun, bool recorded, ManualHome home, bool windowAllowed, bool popupOn)
    {
        if (announcedThisRun) return ManualNotice.None;
        if (!home.Usable && !home.Missing) return ManualNotice.Wait; // the first 90 s, still looking for the home
        if (recorded && !popupOn) return ManualNotice.None; // popups OFF: only the first run's box
        if (recorded && windowAllowed && home.Usable) return home.Eligible ? ManualNotice.Window : ManualNotice.Wait;
        // A first announcement, or a run whose window cannot show.
        return home.Missing || home.Idle ? ManualNotice.Box : ManualNotice.Wait;
    }

    // The record file (Runtime\manual-install-notice.state) holds the last announced version as one key=value line,
    // the form the diagnostics collector keeps. Anything else reads as no record.
    internal const int MaxRecordBytes = 256;
    internal static string Record(string key) => "version=" + key + "\n";
    internal static string? Recorded(byte[] bytes)
    {
        if (bytes.Length is 0 or > MaxRecordBytes) return null;
        var text = Encoding.ASCII.GetString(bytes).Replace("\r", "").TrimEnd('\n');
        if (!text.StartsWith("version=", StringComparison.Ordinal) || text.Contains('\n')) return null;
        var key = text["version=".Length..];
        return ReleaseUpdates.TryVersion(key, out _) && ReleaseUpdates.VersionKey(key) == key ? key : null;
    }
    // Installing the announced version, or a newer one, retires the record.
    internal static bool Retired(string recorded, string current) => ReleaseUpdates.TryVersion(recorded, out var version)
        && ReleaseUpdates.TryVersion(current, out var installed) && installed.CompareTo(version) >= 0;

    // Development builds' simulation (user-approved 2026-12-15): the next public version (a development build's own number
    // without -dev.N) as the release list would show it with its installation ZIP up and two of the three update files
    // missing, for ReleaseUpdates.Parse to read like a real reply. Null for a build without a suffix.
    internal static string? SimulatedVersion(string installed)
    {
        var dash = installed.IndexOf('-');
        return dash > 0 && ReleaseUpdates.TryVersion(installed[..dash], out _) ? installed[..dash] : null;
    }
    internal static byte[] SimulatedReply(string version, string repository)
    {
        var install = "BetterAstralParty-" + version + "-install.zip";
        var notes = "## 한국어\n\n- feat: 수동 설치 알림 모의 실험 (개발 빌드 전용)\n\n설치할 때는 `" + install + "`만 받으세요.\n\n"
            + "## English\n\n- feat: Manual install notice simulation (development builds only)\n\nTo install, download only `" + install + "`.";
        return JsonSerializer.SerializeToUtf8Bytes(new[] { new
        {
            tag_name = version, draft = false, prerelease = false, name = version, body = notes, id = 1L,
            html_url = "https://github.com/" + repository + "/releases/tag/" + version,
            assets = new[] { new { name = install, id = 2L, state = "uploaded", size = 1000L },
                new { name = "BetterAstralParty-" + version + "-update.zip", id = 3L, state = "uploaded", size = 1000L } }
        } });
    }
}
