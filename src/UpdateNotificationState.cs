namespace BetterAstralParty;

// Session-only presentation state. No settings, IO or updater commands.
internal sealed record UpdateNotificationTarget(ReleaseUpdate Release, string Key)
{
    // A release that cannot install automatically (ManualInstallPlan): the window with its download page, never the toast.
    internal bool Manual { get; init; }
}
internal readonly record struct UpdateNotificationHome(bool Known, bool HomeVisible, bool CurrentHome,
    bool ControlsReady, bool Blocked, long TeamId, int RoomState, long ConnectRoomId)
{
    // The current home with nothing on top and no room, while its entrance motion (Cut_in, touch lock) may still run. The home Esc
    // quit question also asks while the player waits in a match team (user-decided 2026-11-14); the update toast waits for no team.
    internal bool QuitIdle => Known && HomeVisible && CurrentHome && !Blocked && RoomState == 0 && ConnectRoomId == 0;
    internal bool Idle => QuitIdle && TeamId == 0;
    internal bool Eligible => Idle && ControlsReady;
    // For diagnostics: which part is off, never the IDs themselves.
    internal string Why => $"known={Known}; visible={HomeVisible}; current={CurrentHome}; controls={ControlsReady}; blocked={Blocked}; team={TeamId != 0}; room={RoomState}; connect={ConnectRoomId != 0}";
}

internal sealed class UpdateNotificationState
{
    private readonly HashSet<string> _shown = new(StringComparer.Ordinal);
    private ReleaseChannel? _channel;
    private UpdateNotificationTarget? _pending;
    private bool _fresh;
    internal int ContextGeneration { get; private set; }
    internal UpdateNotificationTarget? Active { get; private set; }
    internal UpdateNotificationTarget? Next => Active == null && _fresh ? _pending : null;

    // manual: the manual install target's key; manualWindow: this run shows it in the window (an earlier run's warning box
    // announced it). Without the window the target gets no notice here at all: the warning box speaks instead.
    internal void Observe(ReleaseUpdateResult result, ReleaseChannel channel, int generation = -1, string? manual = null, bool manualWindow = false)
    {
        if (_channel != channel) { ClearContext(); ContextGeneration++; _channel = channel; }
        if (result.Status is ReleaseUpdateStatus.NotConfigured or ReleaseUpdateStatus.NotChecked
            or ReleaseUpdateStatus.AuthenticationRequired or ReleaseUpdateStatus.AccessUnavailable
            or ReleaseUpdateStatus.UpToDate
            || result.Failure is ReleaseUpdateStatus.AuthenticationRequired or ReleaseUpdateStatus.AccessUnavailable)
        { ClearContext(); return; }
        // Configure may retain backoff but clears private release data across accounts.
        if (result.Release == null && result.Status != ReleaseUpdateStatus.Checking)
        { ClearContext(); return; }
        _fresh = result.Status == ReleaseUpdateStatus.Available;
        if (!_fresh) return;
        if (result.Release is not { } release) { ClearContext(); return; }
        if (release.TransitionCandidate || generation >= 0 && release.Generation != generation
            || !ReleaseUpdates.TryVersion(release.Version, out _)) { ClearContext(); return; }
        var key = ReleaseUpdates.VersionKey(release.Version);
        _pending = _shown.Contains(key) || key == manual && !manualWindow ? null : new(release, key) { Manual = key == manual };
    }

    internal bool Shown(string key)
    {
        if (Next is not { } target || target.Key != key || !_shown.Add(key)) return false;
        Active = target; _pending = null; return true;
    }
    internal void Close() => Active = null;
    // The toast keeps its release through a recheck (Checking clears Next but keeps the pending release).
    internal bool Holds(string key) => Active?.Key == key || _pending?.Key == key;
    // A toast that ran its whole time or was closed: not announced again this session.
    internal void Done(string key)
    {
        if (_pending?.Key != key) return;
        _shown.Add(key); _pending = null;
    }
    // Update Settings showed this release: closing them must not announce it again. A manual install window still opens
    // after them, since it is that run's only notice.
    internal void Seen()
    {
        if (Next is not { Manual: false } target) return;
        _shown.Add(target.Key); _pending = null;
    }
    // A manual install warning box announced this release in this run.
    internal void Announced(string key)
    {
        _shown.Add(key); if (_pending?.Key == key) _pending = null;
    }
    private void ClearContext()
    {
        if (Active != null || _pending != null) ContextGeneration++;
        Active = _pending = null; _fresh = false;
    }
}

internal enum UpdateNoticeAction { None, Close, Settings, ConfirmTransition, ExitGame, Retry, DownloadPage }

// A press must start and finish on the same owned control. One dispatch per frame.
internal sealed class UpdateNotificationInput
{
    private UpdateNoticeAction _pressed;
    private IntPtr _pressedPointer;
    private int _lastFrame = -1;
    internal void Reset() { _pressed = UpdateNoticeAction.None; _pressedPointer = IntPtr.Zero; }
    internal UpdateNoticeAction Step(int frame, int openedFrame, UpdateNoticeAction hit,
        bool down, bool up, bool escape, bool enter, bool settingsKey, IntPtr control)
    {
        if (_lastFrame == frame) return UpdateNoticeAction.None;
        _lastFrame = frame;
        if (frame <= openedFrame) { Reset(); return UpdateNoticeAction.None; }
        if (escape || enter || settingsKey)
        { Reset(); return settingsKey ? UpdateNoticeAction.Settings : UpdateNoticeAction.Close; }
        if (down) { _pressed = hit; _pressedPointer = control; }
        if (!up) return UpdateNoticeAction.None;
        var action = hit != UpdateNoticeAction.None && hit == _pressed && control != IntPtr.Zero
            && control == _pressedPointer ? hit : UpdateNoticeAction.None;
        Reset(); return action;
    }
}
