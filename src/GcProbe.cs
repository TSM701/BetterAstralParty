using System.Diagnostics;

namespace BetterAstralParty;

// One line per managed collection, for development builds while diagnostics record (user-approved 2026-12-22). The slowest mod
// tick of two windows in three holds one, about 7 ms for the 12 MB it clears: these figures tell its generation, whether the
// pause is the collection's own, what it kept, and how much of the garbage the mod's tick made.
internal sealed class GcProbe
{
    private int _seen = -1, _gen1, _gen2;
    private long _called, _at, _allocated, _tickBytes;

    // After each measured tick; null while no collection came since the last call.
    internal string? Tick(long tickBytes, bool inTick, double tickMs)
    {
        // Recording turned off or a PvP match in between: what fell there is not this tick's to tell.
        var now = Stopwatch.GetTimestamp();
        if (now - _called > 5 * Stopwatch.Frequency) _seen = -1;
        _called = now; _tickBytes += tickBytes;
        var seen = GC.CollectionCount(0);
        if (seen == _seen) return null;
        var gen1 = GC.CollectionCount(1); var gen2 = GC.CollectionCount(2);
        var allocated = GC.GetTotalAllocatedBytes();
        string? line = null;
        if (_seen >= 0)
        {
            var info = GC.GetGCMemoryInfo(GCKind.Any);
            var pause = TimeSpan.Zero;
            foreach (var part in info.PauseDurations) pause += part;
            static long Kb(long bytes) => bytes / 1024;
            line = FormattableString.Invariant($"performance_gc count={seen - _seen}; index={info.Index}; gen={info.Generation}; gen1s={gen1 - _gen1}; gen2s={gen2 - _gen2}; background={info.Concurrent}; compacted={info.Compacted}; pause_ms={pause.TotalMilliseconds:F3}; in_tick={inTick}; tick_ms={tickMs:F3}; since_ms={(now - _at) * 1000 / Stopwatch.Frequency}; ")
                + FormattableString.Invariant($"tick_kb={Kb(_tickBytes)}; all_kb={Kb(allocated - _allocated)}; heap_kb={Kb(info.HeapSizeBytes)}; promoted_kb={Kb(info.PromotedBytes)}; fragmented_kb={Kb(info.FragmentedBytes)}; pinned={info.PinnedObjectsCount}; finalizers={info.FinalizationPendingCount}");
            for (var i = 0; i < info.GenerationInfo.Length; i++)
                line += FormattableString.Invariant($"; g{i}_kb={Kb(info.GenerationInfo[i].SizeBeforeBytes)}>{Kb(info.GenerationInfo[i].SizeAfterBytes)}");
        }
        _seen = seen; _gen1 = gen1; _gen2 = gen2; _at = now; _allocated = allocated; _tickBytes = 0;
        return line;
    }
}
