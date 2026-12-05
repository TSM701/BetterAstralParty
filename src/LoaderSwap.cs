using System.IO.Compression;
namespace BetterAstralParty;

// Replaces the running BepInEx with the one in a ZIP. Its files are loaded, so they are renamed aside instead of overwritten;
// AstralParty-Vanilla.cmd can put them back from OldLoader. Loader settings, plugins and other patchers stay.
internal static class LoaderSwap
{
    internal const string OldLoader = @"BepInEx\BetterAstralParty-OldLoader";
    internal static void Replace(string game, byte[] zip)
    {
        var old = Path.Combine(game, OldLoader); var fresh = old + ".new";
        foreach (var folder in new[] { fresh, old }) if (Directory.Exists(folder)) Directory.Delete(folder, true);
        var files = new List<string>();
        using (var archive = new ZipArchive(new MemoryStream(zip)))
            foreach (var entry in archive.Entries)
            {
                var name = entry.FullName.Replace('/', '\\');
                if (name.EndsWith('\\') || name.Contains("..") || name is not ("winhttp.dll" or ".doorstop_version")
                    && !name.StartsWith(@"dotnet\", StringComparison.Ordinal) && !name.StartsWith(@"BepInEx\core\", StringComparison.Ordinal)) continue;
                var path = Path.Combine(fresh, name);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!); entry.ExtractToFile(path);
                var current = Path.Combine(game, name);
                if (name == "winhttp.dll" || !File.Exists(current) || !File.ReadAllBytes(current).AsSpan().SequenceEqual(File.ReadAllBytes(path))) files.Add(name);
            }
        // winhttp.dll starts BepInEx: it leaves first and arrives last, so a game closed halfway only starts without mods.
        if (!files.Remove("winhttp.dll")) throw new InvalidDataException("No BepInEx in the ZIP");
        files.Insert(0, "winhttp.dll");
        var interop = Path.Combine(game, @"BepInEx\interop\assembly-hash.txt");
        if (File.Exists(interop)) File.Delete(interop); // Every BepInEx build writes its own interop assemblies.
        var moved = new Stack<(string From, string To)>();
        void Move(string from, string to)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            try { File.Move(from, to); } catch (IOException ex) { throw new IOException(from[game.Length..] + ": " + ex.Message, ex); }
            moved.Push((from, to));
        }
        try
        {
            foreach (var file in files) if (File.Exists(Path.Combine(game, file))) Move(Path.Combine(game, file), Path.Combine(old, file));
            foreach (var file in Enumerable.Reverse(files)) Move(Path.Combine(fresh, file), Path.Combine(game, file));
        }
        catch
        {
            while (moved.TryPop(out var move)) File.Move(move.To, move.From);
            if (Directory.Exists(old)) Directory.Delete(old, true);
            throw;
        }
        finally { try { Directory.Delete(fresh, true); } catch (IOException) { } }
    }
}
