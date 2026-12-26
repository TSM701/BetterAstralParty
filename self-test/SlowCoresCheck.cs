using BetterAstralParty;

// Which processors of a hybrid CPU are its efficiency cores (2026-12-25): the frame log counts the frames that ran there.
static class SlowCoresCheck
{
    internal static void Run()
    {
        void Check(bool value, string name) { if (!value) throw new Exception("Slow cores regression: " + name); }
        byte[] Rows(params (int Group, int Processor, int Class)[] sets)
        {
            var rows = new byte[sets.Length * 32];
            for (var i = 0; i < sets.Length; i++)
            {
                rows[i * 32] = 32; rows[i * 32 + 12] = (byte)sets[i].Group; rows[i * 32 + 14] = (byte)sets[i].Processor; rows[i * 32 + 18] = (byte)sets[i].Class;
            }
            return rows;
        }
        Check(SlowCores.Parse(Rows((0, 0, 1), (0, 1, 1), (0, 2, 0), (0, 3, 0))) == 0b1100, "the lower class is the slow one");
        Check(SlowCores.Parse(Rows((0, 0, 2), (0, 1, 1), (0, 63, 0))) == (1UL << 63 | 0b10), "every class under the fastest counts, up to processor 63");
        Check(SlowCores.Parse(Rows((0, 0, 0), (0, 1, 0))) == 0, "a CPU of one class has none");
        Check(SlowCores.Parse(Rows((0, 0, 1), (1, 0, 0))) == null, "processor numbers of two groups cannot be told apart");
        Check(SlowCores.Parse(Array.Empty<byte>()) == null && SlowCores.Parse(new byte[32]) == null && SlowCores.Parse(Rows((0, 0, 1))[..16]) == null, "an empty, zeroed or cut answer is unknown");
        Check(SlowCores.Mask != null || !OperatingSystem.IsWindowsVersionAtLeast(10), "Windows tells the classes");
        _ = SlowCores.Here;
    }
}
