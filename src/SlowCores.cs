using System.Runtime.InteropServices;

namespace BetterAstralParty;

// Whether this thread runs on an efficiency core of a hybrid CPU at this moment (FrameProbe, development builds; user-approved 2026-12-25,
// to learn whether holding the game to the performance cores could gain anything). No game object here, so the self-test runs it.
internal static class SlowCores
{
    // Bit n: logical processor n is of a lower efficiency class than the fastest one. 0: all alike. Null: Windows did not say.
    internal static readonly ulong? Mask = Read();

    internal static bool Here => Mask is > 0 and var mask && (mask >> (int)GetCurrentProcessorNumber() & 1) != 0;

    // SYSTEM_CPU_SET_INFORMATION rows: Size at 0, Type at 4 (0 is a CPU set, the only one so far), Group at 12, LogicalProcessorIndex at 14, EfficiencyClass at 18 (higher is faster).
    // The current processor's number counts within its group, so a CPU of more than one group is not told apart.
    internal static ulong? Parse(byte[] rows)
    {
        var classes = new Dictionary<int, byte>();
        for (var at = 0; at < rows.Length; at += BitConverter.ToInt32(rows, at))
        {
            if (rows.Length - at < 20 || BitConverter.ToInt32(rows, at) < 20) return null;
            if (BitConverter.ToInt32(rows, at + 4) != 0) continue;
            if (BitConverter.ToUInt16(rows, at + 12) != 0 || rows[at + 14] > 63) return null;
            classes[rows[at + 14]] = rows[at + 18];
        }
        if (classes.Count == 0) return null;
        var fastest = classes.Values.Max();
        return classes.Where(row => row.Value < fastest).Aggregate(0UL, (mask, row) => mask | 1UL << row.Key);
    }

    private static ulong? Read()
    {
        try
        {
            GetSystemCpuSetInformation(null, 0, out var length, IntPtr.Zero, 0);
            var rows = new byte[length];
            return GetSystemCpuSetInformation(rows, length, out _, IntPtr.Zero, 0) ? Parse(rows) : null;
        }
        catch (EntryPointNotFoundException) { return null; } // Before Windows 10.
    }

    [DllImport("kernel32.dll")] private static extern uint GetCurrentProcessorNumber();
    [DllImport("kernel32.dll")] private static extern bool GetSystemCpuSetInformation(byte[]? rows, uint length, out uint needed, IntPtr process, uint flags);
}
