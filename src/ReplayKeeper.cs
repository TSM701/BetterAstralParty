using System.Threading.Tasks;
using UnityEngine;

namespace BetterAstralParty;

// 리플레이 저장 한도 해제 / Remove Replay Save Limit (편의 기능, Keep Replays until 2026.11.2-dev.44; default ON; user-requested 2026-11-18, rules in .agents/skills/bap-guide/references/rules/replays.md). The game
// saves a replay by downloading it into persistentDataPath/Temp/Replay/<id>/<id> (ReplayLogic.TryLoadReplayFile with
// needSave) and refuses once that folder holds StaticGlobalData.MAX_BATTLE_RECORDS replays (10 in the Global table), a check
// only the client makes. While ON:
// - the limit in the table's cache (StaticGlobalData._cachedIntDict, read only by that check) is int.MaxValue, and the table's
//   own value comes back on OFF, PvP and the breaker (InitData rebuilds the cache from the table, so it is checked again
//   every pass);
// - every saved replay is copied to %LOCALAPPDATA%\BetterAstralParty\Replays, since the login screen's 캐시 정리 deletes the
//   whole Temp folder. Only the restore button copies replays back.
internal static class ReplayKeeper
{
    internal const string Feature = "ReplaySaveLimit"; // The settings row's action, so a tripped breaker grays it.
    private const string LimitKey = "MAX_BATTLE_RECORDS";
    private const float Interval = 5f;
    internal static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BetterAstralParty", "Replays");
    private static IntPtr _globalClass, _logicClass;
    private static int? _native;
    private static bool _noKey;
    private static float _next;
    private static Task<(int Copied, int Failed)>? _pass;
    private static bool _restoring, _restoreQueued;
    internal static bool RestoreBusy => _restoring || _restoreQueued;
    internal static ReplayResult RestoreStatus { get; private set; }

    private static void Failed(string code)
    {
        RestoreStatus = new(ReplayPhase.Failed, Code: code);
        Plugin.Diagnostics.State("replayKeeper", "restore failed; code=" + code);
    }

    internal static void Restore()
    {
        if (RestoreBusy) return;
        if (!Compatibility.Allowed(Feature) || PvpSafety.Suspended) { Failed("R-01"); return; }
        if (_pass != null) { _restoreQueued = true; RestoreStatus = new(ReplayPhase.Queued); return; }
        try { StartPass(true); }
        catch (Exception ex) { Failed("R-01"); Plugin.Diagnostics.Error("replayKeeper", ex); }
    }

    internal static void Tick()
    {
        if (!Compatibility.Allowed(Feature)) return;
        try { TickCore(); }
        catch (Exception ex) { Compatibility.Block(Feature, ex, Clear); }
    }

    // OFF, PvP, breaker: the table's limit back. Copies stay; a pass already running finishes.
    internal static void Clear()
    {
        if (_restoreQueued) { _restoreQueued = false; Failed("R-04"); }
        _next = 0;
        Limit(false);
    }

    private static void TickCore()
    {
        if (_pass is { IsCompleted: true } done)
        {
            _pass = null;
            if (done.IsFaulted)
            {
                if (_restoring) Failed("R-03");
                Plugin.Diagnostics.State("replayKeeper", "failed: " + done.Exception?.GetBaseException().GetType().Name);
            }
            else
            {
                var (copied, failed) = done.Result;
                if (_restoring) RestoreStatus = ReplayResult.Finish(copied, failed);
                if (_restoring || copied + failed > 0)
                    Plugin.Diagnostics.State("replayKeeper", (_restoring ? "restored=" : "copied=") + copied + "; failed=" + failed
                        + (_restoring && RestoreStatus.Code != null ? "; code=" + RestoreStatus.Code : ""));
            }
            _restoring = false;
            if (_restoreQueued) { _restoreQueued = false; Restore(); }
        }
        var now = Time.unscaledTime;
        if (now < _next) return;
        _next = now + Interval;
        Limit(Plugin.ReplaySaveLimit.Value);
        if (_pass == null && Plugin.ReplaySaveLimit.Value) StartPass(false);
    }

    private static void StartPass(bool restore)
    {
        if (_logicClass == IntPtr.Zero) _logicClass = RuntimeObject.FindClass("GameLogic", "GameLogicManager");
        var root = RuntimeObject.StaticField(_logicClass, "_inst")?.Get("replay")?.Field("_replayRoot")?.String();
        if (string.IsNullOrEmpty(root) || !Path.IsPathFullyQualified(root))
        {
            if (restore) Failed("R-01");
            return;
        }
        _pass = Task.Run(() => restore ? ReplayKeeperPlan.Copy(Folder, root!, true) : ReplayKeeperPlan.Copy(root!, Folder, false));
        _restoring = restore;
        if (restore) RestoreStatus = new(ReplayPhase.Restoring);
    }

    // The save limit the game reads (StaticGlobalData.FindValue_Int), raised or put back.
    private static void Limit(bool raise)
    {
        if (!raise && _native == null) return;
        if (_globalClass == IntPtr.Zero) _globalClass = RuntimeObject.FindClass("", "StaticGlobalData");
        var cache = RuntimeObject.StaticField(_globalClass, "_cachedIntDict");
        if (cache == null || cache.Call("ContainsKey", LimitKey)?.Value<bool>() != true)
        {
            if (raise && !_noKey) { _noKey = true; Plugin.Diagnostics.State("replayKeeper.limit", "no " + LimitKey); }
            return;
        }
        var value = cache.Call("get_Item", LimitKey)!.Value<int>();
        if (raise && value != int.MaxValue)
        {
            _native = value;
            cache.Call("set_Item", LimitKey, int.MaxValue);
            Plugin.Diagnostics.State("replayKeeper.limit", FormattableString.Invariant($"raised from {value}"));
        }
        else if (!raise && value == int.MaxValue)
        {
            cache.Call("set_Item", LimitKey, _native!.Value);
            Plugin.Diagnostics.State("replayKeeper.limit", FormattableString.Invariant($"back to {_native}"));
            _native = null;
        }
        else if (!raise) _native = null;
    }
}
