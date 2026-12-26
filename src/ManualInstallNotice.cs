using System.Text;
using UnityEngine;
namespace BetterAstralParty;

// The manual install notice (designed and approved 2026-12-14): a newer release that cannot install automatically
// (ManualInstallPlan) gets one notice a run until it is installed. The run that first announces a version shows a
// Windows warning box whose Yes opens the release page, later runs the in-game window (UpdateNotificationUi), and a run
// that cannot use the home screen or the window shows the box again. The record, box and page work touch no Unity API,
// so safe mode (SafeModeUpdater) calls them from its own thread; only Tick reads Unity and the home.
internal static class ManualInstallNotice
{
    internal const string Feature = "ManualInstallNotice";
    private const string RecordName = "manual-install-notice.state";
    private static readonly object Gate = new();
    private static string? _recorded;
    private static bool _recordRead, _announced;
    private static ManualInstallTarget? _target;
    private static int _revision = -1;
    private static AutomaticUpdateStatus _automatic;
    private static string _logged = "";
    internal static ManualInstallTarget? Target => _target;
    // Development builds only (user-approved 2026-12-15): the development menu's manualInstall makes the update check's answer, for this notice and
    // the notice window, the next public version with its update files missing (ManualInstallPlan.SimulatedReply, read by
    // ReleaseUpdates.Parse). Everything after it is the product's own: the target, the choice, the box and its record, the
    // window, the settings row and the home tooltip. A second press ends it and deletes the record it left. The real check,
    // the automatic updater and safe mode never see it.
    private static readonly bool DevelopmentBuild = Plugin.Version.Contains("-dev.", StringComparison.Ordinal);
    internal static ReleaseUpdateResult? Simulated { get; private set; }
    internal static string? SimulatedVersion => Simulated?.Release?.Version;
    // For UpdateNotificationUi: the target's key, and whether this run shows it in the window (an earlier run's box
    // announced it and no notice has started yet). The popup setting and the window's breaker are the window's own checks.
    internal static string? Key => _target?.Key;
    internal static bool Window => _target is { } target && !_announced && Recorded() == target.Key;

    // Normal mode, every frame before UpdateNotificationUi.Observe, outside the shared UI gate (CoreUi's breaker spares it).
    internal static void Tick()
    {
        if (DevelopmentBuild && SimulatePressed()) Simulate();
        var updates = Plugin.Updates; var automatic = Plugin.Automatic.Status;
        if (updates.Revision != _revision || automatic != _automatic)
        {
            _revision = updates.Revision; _automatic = automatic;
            var target = ManualInstallPlan.Hold(_target, Simulated ?? updates.Result, updates.Generation, Plugin.Version, updates.Channel, automatic);
            if (target != null && target.Key != _target?.Key) StartupGuard.Stage(Feature, "Found");
            _target = target;
        }
        // A run that cannot use the home screen never reaches a home entry, so it asks again on safe mode's interval.
        // A room holds the box back, as a reconnect can skip the home, which then comes some seconds after the match (2026-12-25). For ten
        // minutes at most: a home a game update broke never comes, and a player who goes from room to room has to hear of the install.
        var menu = Compatibility.Allowed("HomeMenu"); var waited = Time.realtimeSinceStartup >= Math.Min(PvpSafety.InRoomAt + StartupGuard.HealthySeconds, 600f);
        if (Plugin.Updates.RepeatEvery == null && (!menu || !GameUi.HomeSeen && waited)) Plugin.Updates.RepeatEvery = TimeSpan.FromMinutes(10);
        if (!_recordRead) Recorded(); // retires the record of a version installed since
        if (_target is not { } found || _announced) return;
        var home = ReadHome(menu, waited);
        if (home.Missing) Plugin.Updates.RepeatEvery ??= TimeSpan.FromMinutes(10);
        var notice = ManualInstallPlan.Choose(_announced, Recorded() == found.Key, home, Compatibility.Allowed(UpdateNotificationUi.Feature), Plugin.UpdateNotifications.Value);
        var line = "manualInstall target=" + found.Key + "; home=" + home.Token + "; notice=" + notice.ToString().ToLowerInvariant();
        if (line != _logged) { _logged = line; Plugin.Diagnostics.Write(line); }
        if (notice != ManualNotice.Box) return; // Window: UpdateNotificationUi opens it and calls Shown.
        _announced = true;
        UpdateNotificationUi.Announced(found.Key);
        StartupGuard.Stage(Feature, "Box");
        Ask(found, ModText.ManualInstallBox(found.Key, ModText.BoxLanguage));
    }

    private static ManualHome ReadHome(bool menu, bool waited)
    {
        var seen = GameUi.HomeSeen;
        bool failed = false, idle = false, eligible = false;
        if (seen && menu)
        {
            // Right after a game update this read is what throws; it counts as an unusable home and trips no breaker.
            try { var home = GameUi.NotificationHome(); idle = home.Idle; eligible = home.Eligible; }
            catch { failed = true; }
        }
        return new(seen, menu, failed, waited, idle, eligible);
    }

    // UpdateNotificationUi drew the window for this target.
    internal static void Shown(string key)
    {
        if (_target?.Key != key || _announced) return;
        _announced = true; StartupGuard.Stage(Feature, "Window");
    }

    internal static void Clear() => _target = null;

    // The box for a target, here or in safe mode; an answer records the version, so a game closed at the box asks again.
    internal static void Ask(ManualInstallTarget target, string text)
    {
        var page = target.Release.Page; // Parse checked its repository and tag (ReleaseUpdates.TryReleasePage).
        SafeModeNotice.AskPage(text, yes =>
        {
            if (yes == null) return;
            StartupGuard.Stage(Feature, yes.Value ? "BoxYes" : "BoxNo");
            if (yes.Value) OpenPage(page);
            Remember(target.Key);
        });
    }

    private static bool SimulatePressed() => DevMenu.Pressed("manualInstall");

    private static void Simulate()
    {
        _revision = -1; // the target is chosen again from the simulated answer, or the real one once it ends
        if (Simulated?.Release is { } ended)
        {
            Simulated = null;
            var key = ReleaseUpdates.VersionKey(ended.Version);
            lock (Gate)
            {
                try
                {
                    if (Recorded() == key) { File.Delete(Path.Combine(StartupGuard.Directory, RecordName)); _recorded = null; }
                }
                catch { StartupGuard.Stage(Feature, "RecordFailed"); }
            }
            Plugin.Diagnostics.Write("manualInstall simulate=off");
            DevMenu.Toggled("manualInstall", false);
            return;
        }
        var version = ManualInstallPlan.SimulatedVersion(Plugin.Version);
        if (version == null) return;
        var repository = Updating.ReleaseFeedPolicy.For(Plugin.Updates.Channel.ToString()).Repository;
        var release = ReleaseUpdates.Parse(ManualInstallPlan.SimulatedReply(version, repository), repository).Single() with { Generation = Plugin.Updates.Generation };
        Simulated = new ReleaseUpdateResult(ReleaseUpdateStatus.Available, release, DateTimeOffset.UtcNow);
        Plugin.Diagnostics.Write("manualInstall simulate=" + version + "; files=" + release.UpdateFiles.ToString().ToLowerInvariant());
        DevMenu.Toggled("manualInstall", true);
    }

    // The development menu's update preview (updatePreview), second press: the box with a made-up release, recording nothing.
    internal static void Preview(string version, Uri page)
    {
        Plugin.Diagnostics.Write("manualInstall preview");
        SafeModeNotice.AskPage(ModText.ManualInstallBox(version, ModText.BoxLanguage), yes => { if (yes == true) OpenPage(page); });
    }

    // As the settings' download page row opens its page; a failure is only recorded and leaves the window as it is.
    internal static void OpenPage(Uri page)
    {
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(page.AbsoluteUri) { UseShellExecute = true }); }
        catch { StartupGuard.Stage(Feature, "PageFailed"); }
    }

    // The last announced version, read once a run; an installed version at or above it deletes the record.
    private static string? Recorded()
    {
        lock (Gate)
        {
            if (_recordRead) return _recorded;
            _recordRead = true;
            try
            {
                var path = Path.Combine(StartupGuard.Directory, RecordName);
                var info = new FileInfo(path);
                if (!info.Exists) return null;
                _recorded = info.Length > ManualInstallPlan.MaxRecordBytes ? null : ManualInstallPlan.Recorded(File.ReadAllBytes(path));
                if (_recorded != null && ManualInstallPlan.Retired(_recorded, Plugin.Version)) { File.Delete(path); _recorded = null; }
            }
            catch { _recorded = null; }
            return _recorded;
        }
    }

    // A failed write only costs one more box next run.
    private static void Remember(string key)
    {
        lock (Gate)
        {
            try
            {
                System.IO.Directory.CreateDirectory(StartupGuard.Directory);
                var path = Path.Combine(StartupGuard.Directory, RecordName); var temporary = path + ".tmp";
                File.WriteAllText(temporary, ManualInstallPlan.Record(key), Encoding.ASCII); File.Move(temporary, path, true);
                _recorded = key; _recordRead = true;
            }
            catch { StartupGuard.Stage(Feature, "RecordFailed"); }
        }
    }
}
