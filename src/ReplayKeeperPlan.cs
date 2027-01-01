using System.Security.AccessControl;

namespace BetterAstralParty;

internal enum ReplayPhase { Ready, Queued, Restoring, Empty, Done, Partial, Failed }

// One main-thread snapshot keeps the label, count and warning in step, including consecutive attempts.
internal readonly record struct ReplayResult(ReplayPhase Phase, int Restored = 0, string? Code = null)
{
    internal static ReplayResult Finish(int copied, int failed) => failed > 0
        ? new(copied > 0 ? ReplayPhase.Partial : ReplayPhase.Failed, copied, "R-02")
        : new(copied > 0 ? ReplayPhase.Done : ReplayPhase.Empty, copied);

    internal string Count => Phase is ReplayPhase.Empty or ReplayPhase.Done or ReplayPhase.Partial
        ? Restored > 99 ? "99+" : Restored.ToString(System.Globalization.CultureInfo.InvariantCulture) : "";

    internal bool Hover(float x, float y, float width) => Phase is ReplayPhase.Partial or ReplayPhase.Failed
        && Code != null && x >= 402 - width && x < 402 && y >= 8 && y < 40;
}

// The worker outlives the settings window. Only show results requested or still running in this opening.
internal struct ReplayRow
{
    private bool _follow;
    internal int PreviewStep { get; private set; }

    internal void Open(bool busy)
    {
        if (busy) { EndPreview(); _follow = true; }
    }

    internal bool BeginRestore()
    {
        if (PreviewStep != 0) return false;
        _follow = true;
        return true;
    }

    internal void NextPreview() => PreviewStep = (PreviewStep + 1) % 6;
    internal void EndPreview() => PreviewStep = 0;

    internal readonly ReplayResult Display(ReplayResult live) => PreviewStep switch
    {
        1 => ReplayResult.Finish(2, 1),
        2 => new(ReplayPhase.Failed, Code: "R-01"),
        3 => ReplayResult.Finish(0, 1),
        4 => new(ReplayPhase.Failed, Code: "R-03"),
        5 => new(ReplayPhase.Failed, Code: "R-04"),
        _ => _follow ? live : default
    };
}

// A missing replay is never evidence of a confirmed delete. Only a settings click copies back to the game.
internal static class ReplayKeeperPlan
{
    private const string Previous = ".bap-previous-";

    internal static (int Copied, int Failed) Copy(string source, string destination, bool restore)
    {
        try { RequireOrdinary(source); }
        catch (Exception ex) when (ex is DirectoryNotFoundException or FileNotFoundException) { return (0, 0); }
        Directory.CreateDirectory(destination);
        RequireOrdinary(destination);
        int copied = 0, failed = 0;
        var cutoff = DateTime.UtcNow.AddSeconds(-5);
        foreach (var entry in Directory.EnumerateDirectories(source))
        {
            try
            {
                var folder = entry;
                RequireOrdinary(folder);
                var id = Path.GetFileName(folder);
                // A stop between the two directory renames leaves the complete old copy here.
                if (restore && IsPrevious(entry))
                {
                    var prior = PreviousGroup(entry);
                    if (prior == null) continue;
                    folder = prior;
                    id = Path.GetFileName(folder);
                    if (Present(Path.Combine(source, id)) || !Present(Path.Combine(folder, id))) continue;
                    if (PriorCopies(source, id).Any(other => !StringComparer.OrdinalIgnoreCase.Equals(entry, other)))
                        throw new IOException("Ambiguous replay recovery");
                }
                var file = new FileInfo(Path.Combine(folder, id));
                if (!file.Exists) continue;
                RequireOrdinary(file.FullName);
                var target = Path.Combine(destination, id);
                var refresh = Present(target);
                var hadMain = refresh && Present(Path.Combine(target, id));
                if (refresh && restore)
                {
                    if (!hadMain || !File.Exists(Path.Combine(target, id))) failed++;
                    continue;
                }
                if (!restore && !NeedsCopy(folder, target, refresh, cutoff)) continue;
                if (file.Length == 0) { failed++; continue; }
                if (Directory.EnumerateDirectories(folder).Any()) throw new IOException("Unexpected replay subfolder");
                if (!restore && !refresh)
                {
                    // Resume only inside the backup folder, before inheriting the parked access rules.
                    var parked = PriorCopies(destination, id).Take(2).ToArray();
                    if (parked.Length > 1) throw new IOException("Ambiguous replay recovery");
                    if (parked.Length == 1)
                    {
                        var previous = Path.Combine(parked[0], id);
                        CheckedFiles(previous, folder, id);
                        Directory.Move(previous, target);
                        refresh = true;
                        hadMain = true;
                        try { Directory.Delete(parked[0]); }
                        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { failed++; }
                    }
                }
                CopyFolder(folder, target, id, refresh, hadMain, restore ? null : cutoff, ref copied);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { failed++; }
        }
        return (copied, failed);
    }

    private static bool IsPrevious(string folder)
    {
        var name = Path.GetFileName(folder);
        return name.StartsWith(Previous, StringComparison.Ordinal) && Guid.TryParseExact(name[Previous.Length..], "N", out _);
    }

    private static string? PreviousGroup(string entry)
    {
        var items = Directory.GetFileSystemEntries(entry);
        if (items.Length == 0) return null;
        if (items.Length != 1 || !Directory.Exists(items[0])) throw new IOException("Unexpected replay recovery contents");
        RequireOrdinary(items[0]);
        return items[0];
    }

    private static IEnumerable<string> PriorCopies(string parent, string id)
    {
        foreach (var entry in Directory.EnumerateDirectories(parent, Previous + "*"))
        {
            if (!IsPrevious(entry)) continue;
            RequireOrdinary(entry);
            var prior = Path.Combine(entry, id);
            if (!Present(prior)) continue;
            var main = Path.Combine(prior, id);
            if (!Present(main) || PreviousGroup(entry) == null) continue;
            if (new FileInfo(main).Length == 0) throw new IOException("Empty replay recovery");
            yield return entry;
        }
    }

    // Directory.Exists also returns false for access errors. Only confirmed absence allows fallback.
    private static bool Present(string path)
    {
        try { RequireOrdinary(path); return true; }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException) { return false; }
    }

    private static void RequireOrdinary(string path)
    {
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) throw new IOException("Linked replay path");
    }

    private static bool NeedsCopy(string folder, string target, bool refresh, DateTime cutoff)
    {
        if (refresh) RequireOrdinary(target);
        var changed = !refresh;
        foreach (var file in new DirectoryInfo(folder).EnumerateFiles())
        {
            RequireOrdinary(file.FullName);
            if (file.LastWriteTimeUtc > cutoff) return false;
            if (changed) continue;
            var copy = new FileInfo(Path.Combine(target, file.Name));
            changed = file.Length == 0 || !copy.Exists || copy.Length != file.Length || copy.LastWriteTimeUtc != file.LastWriteTimeUtc;
        }
        return changed;
    }

    private static void CopyFolder(string folder, string target, string id, bool refresh, bool hadMain, DateTime? cutoff, ref int copied)
    {
        // Stage beside the destination. A concurrent save wins the rename, even if it starts mid-copy.
        var staging = Path.Combine(Path.GetDirectoryName(target)!, ".bap-" + Guid.NewGuid().ToString("N"));
        var staged = new List<FileInfo>();
        if (refresh && OperatingSystem.IsWindows())
            new DirectoryInfo(staging).Create(new DirectoryInfo(target).GetAccessControl(AccessControlSections.Access));
        else Directory.CreateDirectory(staging);
        try
        {
            foreach (var file in Directory.EnumerateFiles(folder))
            {
                RequireOrdinary(file);
                var name = Path.GetFileName(file);
                var next = Path.Combine(staging, name);
                var old = Path.Combine(target, name);
                if (refresh && OperatingSystem.IsWindows() && Present(old))
                {
                    var security = new FileInfo(old).GetAccessControl(AccessControlSections.Access);
                    // Pin both paths while File.Copy transfers all streams into the access-controlled staging file.
                    using var input = File.OpenRead(file);
                    var copy = new FileInfo(next);
                    using var output = copy.Create(FileMode.CreateNew, FileSystemRights.Write, FileShare.Write, 4096, FileOptions.None, security);
                    staged.Add(copy);
                    File.Copy(file, next, overwrite: true);
                }
                else staged.Add(new FileInfo(file).CopyTo(next));
            }
            if (!File.Exists(Path.Combine(staging, id))) throw new IOException("Missing replay file");
            foreach (var copy in staged)
            {
                copy.Refresh();
                // File.Copy preserves the source time, including writes after the first scan.
                if (cutoff is { } limit && copy.LastWriteTimeUtc > limit) return;
                if (copy.Length == 0) throw new IOException("Empty replay file");
            }
            if (refresh)
            {
                var existing = CheckedFiles(target, staging, id);
                if (!hadMain && existing.Length != 0) throw new IOException("Replay appeared during backup");
                if (Directory.EnumerateFiles(staging).Skip(1).Any() || existing.Length > 1)
                {
                    ReplaceGroup(staging, target, id, existing.Length, ref copied);
                    return;
                }
                var current = Path.Combine(target, id);
                File.Move(Path.Combine(staging, id), current, overwrite: existing.Length != 0);
            }
            else Directory.Move(staging, target);
            copied++;
        }
        finally
        {
            if (Directory.Exists(staging))
            {
                // File.Copy carries the source's read-only flag. Only clear it on our unpublished copies.
                foreach (var copy in staged)
                {
                    copy.Refresh();
                    if (!copy.Exists) continue;
                    if (copy.IsReadOnly) copy.IsReadOnly = false;
                    copy.Delete();
                }
                Directory.Delete(staging);
            }
        }
    }

    private static string[] CheckedFiles(string folder, string staging, string id)
    {
        RequireOrdinary(folder);
        if (Directory.EnumerateDirectories(folder).Any()) throw new IOException("Unexpected replay subfolder");
        var files = Directory.GetFiles(folder);
        var main = new FileInfo(Path.Combine(folder, id));
        if (files.Length != 0 && (!main.Exists || files.Length > 1 && main.Length == 0))
            throw new IOException("Unowned replay siblings");
        foreach (var file in files)
        {
            RequireOrdinary(file);
            if ((File.GetAttributes(file) & FileAttributes.ReadOnly) != 0) throw new IOException("Read-only replay copy");
            // A backup-only file may be unrelated or stale. Do not discard or carry it forward.
            if (!Present(Path.Combine(staging, Path.GetFileName(file)))) throw new IOException("Unmatched replay file");
        }
        return files;
    }

    private static void ReplaceGroup(string staging, string target, string id, int expectedFiles, ref int copied)
    {
        // Never publish new siblings alongside an old main file if a move fails.
        var parent = Path.GetDirectoryName(target)!;
        var rollback = Path.Combine(parent, Previous + Guid.NewGuid().ToString("N"));
        var prior = Path.Combine(rollback, id);
        Directory.CreateDirectory(rollback);
        try
        {
            // A cleanup interrupted before the old main was removed must not compete with this rollback.
            var main = Path.Combine(target, id);
            if (Present(main) && new FileInfo(main).Length > 0)
                foreach (var stale in PriorCopies(parent, id).ToArray())
                {
                    CheckedFiles(Path.Combine(stale, id), staging, id);
                    Directory.Move(stale, Path.Combine(parent, ".bap-retired-" + Guid.NewGuid().ToString("N")));
                }
            Directory.Move(target, prior);
            string[] old;
            try
            {
                old = CheckedFiles(prior, staging, id);
                if (old.Length != expectedFiles) throw new IOException("Replay group changed during backup");
                Directory.Move(staging, target);
                copied++; // A later cleanup failure does not undo publication.
            }
            catch { Directory.Move(prior, target); throw; }
            // An interrupted cleanup must never leave a restorable main file with missing siblings.
            foreach (var file in old.OrderBy(f => !StringComparer.OrdinalIgnoreCase.Equals(Path.GetFileName(f), id))) File.Delete(file);
            Directory.Delete(prior);
        }
        finally { if (!Directory.Exists(prior)) Directory.Delete(rollback); }
    }
}
