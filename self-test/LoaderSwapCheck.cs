using System.IO.Compression;
using BetterAstralParty;

// The rescue part's BepInEx replacement (2026-12-05): only BepInEx's own files change, the old ones stay in one folder, and a
// file that cannot move leaves everything as it was.
static class LoaderSwapCheck
{
    internal static void Run()
    {
        void Check(bool value, string name) { if (!value) throw new Exception("BepInEx replacement regression: " + name); }
        var game = Path.Combine(Path.GetTempPath(), "bap-loader-" + Guid.NewGuid().ToString("N"));
        string[] changed = { "winhttp.dll", @"BepInEx\core\A.dll", @"dotnet\x.dll" };
        string[] kept = { "doorstop_config.ini", @"BepInEx\config\BepInEx.cfg", @"BepInEx\plugins\Other.dll", @"BepInEx\core\Extra.dll" };
        string Read(string file) => File.ReadAllText(Path.Combine(game, file));
        byte[] Package(string text)
        {
            using var memory = new MemoryStream();
            using (var archive = new ZipArchive(memory, ZipArchiveMode.Create, true))
                foreach (var name in new[] { "BepInEx/", "BepInEx/core/A.dll", "BepInEx/core/New.dll", "dotnet/x.dll", "winhttp.dll", "doorstop_config.ini", "changelog.txt", "BepInEx/plugins/Other.dll", "dotnet/../AstralParty_INT.exe" })
                {
                    using var stream = archive.CreateEntry(name).Open();
                    if (!name.EndsWith('/')) stream.Write(System.Text.Encoding.ASCII.GetBytes(text));
                }
            return memory.ToArray();
        }
        try
        {
            foreach (var file in changed.Concat(kept).Append(@"BepInEx\interop\assembly-hash.txt"))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(game, file))!);
                File.WriteAllText(Path.Combine(game, file), "old");
            }
            LoaderSwap.Replace(game, Package("new"));
            Check(changed.Append(@"BepInEx\core\New.dll").All(file => Read(file) == "new"), "BepInEx files are the new ones");
            Check(kept.All(file => Read(file) == "old") && !File.Exists(Path.Combine(game, "changelog.txt")) && !File.Exists(Path.Combine(game, "AstralParty_INT.exe")), "settings, other mods and the game stay");
            Check(changed.All(file => Read(Path.Combine(LoaderSwap.OldLoader, file)) == "old"), "the old files can be put back");
            Check(!File.Exists(Path.Combine(game, @"BepInEx\interop\assembly-hash.txt")) && !Directory.Exists(Path.Combine(game, LoaderSwap.OldLoader + ".new")), "interop is written again and no staging folder stays");
            var refused = false;
            using (File.Open(Path.Combine(game, @"dotnet\x.dll"), FileMode.Open, FileAccess.Read, FileShare.Read))
                try { LoaderSwap.Replace(game, Package("newer")); } catch (IOException) { refused = true; }
            Check(refused && changed.All(file => Read(file) == "new") && !Directory.Exists(Path.Combine(game, LoaderSwap.OldLoader)), "a file in use leaves the running BepInEx complete");
        }
        finally { try { Directory.Delete(game, true); } catch { } }
    }
}
