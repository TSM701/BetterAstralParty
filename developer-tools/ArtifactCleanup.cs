using System.Text.RegularExpressions;

namespace BetterAstralParty.Development;

// Deletes what earlier builds left once it is two days old (user-approved 2026-12-04, at 136 GB): scratch folders, the raw output
// of finished checks, and the four copies a finished package was made from. Every build runs it. Anything not named here stays,
// above all final packages, signatures, signing reservations, policies, build results and releases.
internal static class ArtifactCleanup
{
    private static readonly Regex Scratch = new(@"\A(?:developer-bootstrap|developer-host|ct|wct|native-install|native-steam|distribution-fixture)-", RegexOptions.CultureInvariant);
    // The Windows temporary folder also holds other programs' folders, so only the two names our tests create count there.
    private static readonly Regex Temporary = new(@"\A(?:BAP-Catalog-Test|bap-diag-net6)-[0-9a-f]+\z", RegexOptions.CultureInvariant);
    private static readonly string[] Copies = ["inputs", "signed-inputs", "unsigned-preview", "signed-preview"];

    internal static int Run(DevContext context, bool listOnly = false)
    {
        var found = Find(Path.Combine(context.Root, "artifacts"), Path.GetTempPath(), DateTime.UtcNow.AddDays(-2)).ToArray(); var kept = 0;
        foreach (var directory in found)
            if (listOnly) Console.WriteLine(directory);
            else try { Directory.Delete(directory, true); } catch (Exception error) when (error is IOException or UnauthorizedAccessException) { kept++; }
        if (found.Length != 0) Console.WriteLine("Old build leftovers: " + found.Length + (listOnly ? " found" : " deleted, " + kept + " still in use"));
        return 0;
    }

    internal static IEnumerable<string> Find(string artifacts, string temporary, DateTime before)
    {
        static string[] Folders(string path) => Directory.Exists(path) ? Directory.GetDirectories(path) : [];
        var stages = Folders(Path.Combine(artifacts, "automatic-update-development"));
        return Folders(artifacts).Concat(stages).Where(path => Scratch.IsMatch(Path.GetFileName(path)))
            .Concat(Folders(temporary).Where(path => Temporary.IsMatch(Path.GetFileName(path))))
            .Concat(stages.Where(stage => File.Exists(Path.Combine(stage, "final", "payload", "package-manifest.json"))).SelectMany(stage => Copies.Select(name => Path.Combine(stage, name))))
            .Concat(Folders(artifacts).Concat(Folders(Path.Combine(artifacts, "cc"))).Where(build => File.Exists(Path.Combine(build, "build-source.json"))).Select(build => Path.Combine(build, "checks")))
            .Where(path => Directory.Exists(path) && Directory.GetLastWriteTimeUtc(path) < before);
    }
}
