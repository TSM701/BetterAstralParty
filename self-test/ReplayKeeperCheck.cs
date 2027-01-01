using BetterAstralParty;
using System.Security.AccessControl;
using System.Security.Principal;

static class ReplayKeeperCheck
{
    internal static void Run()
    {
        void Check(bool value, string name) { if (!value) throw new Exception("Replay copies: " + name); }
        var partial = ReplayResult.Finish(2, 3);
        var failed = ReplayResult.Finish(0, 1);
        Check(partial.Phase == ReplayPhase.Partial && partial.Count == "2" && partial.Code == "R-02", "count successful restores only");
        Check(failed.Phase == ReplayPhase.Failed && failed.Count == "" && failed.Code == "R-02", "no count on failure");
        Check(ReplayResult.Finish(0, 0).Count == "0" && ReplayResult.Finish(99, 0).Count == "99"
            && ReplayResult.Finish(100, 1).Count == "99+", "visible count range");
        foreach (var width in new[] { 82f, 84f, 146f, 142f })
        {
            Check(partial.Hover(402 - width, 8, width) && failed.Hover(401, 39, width), "warning text in both languages");
            Check(!partial.Hover(401 - width, 20, width) && !partial.Hover(402, 20, width)
                && !failed.Hover(380, 7, width) && !failed.Hover(380, 40, width), "exclude title, count and margins");
        }
        foreach (var result in new[] { default, new ReplayResult(ReplayPhase.Queued), new ReplayResult(ReplayPhase.Restoring),
            ReplayResult.Finish(0, 0), ReplayResult.Finish(1, 0) })
            Check(result.Code == null && !result.Hover(360, 24, 82), "no stale warning on retry or success");
        var row = new ReplayRow();
        var empty = ReplayResult.Finish(0, 0);
        foreach (var result in new[] { empty, ReplayResult.Finish(2, 0), partial, failed })
        {
            row.Open(false);
            Check(row.Display(result) == default, "a new panel hides the previous result");
            Check(row.BeginRestore() && row.Display(result) == result, "show even an identical result on retry");
            row.Open(false);
            Check(row.Display(result) == result, "language rebuild retains the result");
            row = default;
        }
        foreach (var phase in new[] { ReplayPhase.Queued, ReplayPhase.Restoring })
        {
            row.Open(true);
            Check(row.Display(new(phase)).Phase == phase && row.Display(partial) == partial, "follow pending work after reopening");
            row = default;
            Check(row.Display(partial) == default, "completion while closed stays dismissed");
        }
        Check(row.BeginRestore(), "real request before preview");
        foreach (var expected in new[] { partial, new(ReplayPhase.Failed, Code: "R-01"), failed,
            new(ReplayPhase.Failed, Code: "R-03"), new(ReplayPhase.Failed, Code: "R-04") })
        {
            row.NextPreview();
            var shown = row.Display(empty);
            Check(shown == expected && shown.Hover(380, 24, 82) && !row.BeginRestore(), "preview uses the warning tooltip and blocks a real click");
        }
        row.NextPreview();
        Check(row.Display(empty) == empty && row.PreviewStep == 0, "sixth press returns to the actual result");
        row.NextPreview();
        row.EndPreview();
        Check(row.Display(empty) == empty && row.BeginRestore(), "closing the debug menu restores normal clicks");
        row.NextPreview();
        row = default;
        row.Open(false);
        Check(row.PreviewStep == 0 && row.Display(failed) == default && row.BeginRestore(), "closing settings clears a preview and the underlying result");
        var marks = new HashSet<string>();
        foreach (var phase in Enum.GetValues<ReplayPhase>())
        {
            var mask = ShapeRaster.ReplayMark(phase);
            var side = ShapeRaster.ReplaySize * ShapeRaster.Density;
            var alpha = mask.Where((_, i) => i % 4 == 3).ToArray();
            Check(alpha.Length == side * side && alpha.Contains((byte)255) && marks.Add(Convert.ToBase64String(alpha)), "distinct visible mark " + phase);
            Check(!alpha.Where((_, i) => i < side || i >= side * (side - 1) || i % side == 0 || i % side == side - 1).Any(a => a != 0), "unclipped " + phase);
        }
        var root = Path.Combine(Path.GetTempPath(), "BAP-replays-" + Guid.NewGuid().ToString("N"));
        var game = Path.Combine(root, "game");
        var backup = Path.Combine(root, "copies");
        var file = Path.Combine(game, "a", "a");
        var copy = Path.Combine(backup, "a", "a");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        try
        {
            File.WriteAllText(file, "saved");
            File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddMinutes(-1));
            Check(ReplayKeeperPlan.Copy(game, backup, false) == (1, 0), "saved replay copied");
            File.Delete(copy);
            Check(ReplayKeeperPlan.Copy(game, backup, false) == (1, 0) && File.ReadAllText(copy) == "saved",
                "fill an existing empty backup directory");
            var late = Path.Combine(game, "a", "meta");
            var lateCopy = Path.Combine(backup, "a", "meta");
            File.WriteAllText(late, "");
            Check(ReplayKeeperPlan.Copy(game, backup, false) == (0, 0) && !File.Exists(lateCopy), "wait for a new sibling");
            File.SetLastWriteTimeUtc(late, DateTime.UtcNow.AddMinutes(-1));
            Check(ReplayKeeperPlan.Copy(game, backup, false) == (0, 1) && !File.Exists(lateCopy), "refuse an empty sibling");
            File.WriteAllText(late, "late");
            File.SetLastWriteTimeUtc(late, DateTime.UtcNow.AddMinutes(-1));
            Check(ReplayKeeperPlan.Copy(game, backup, false) == (1, 0) && File.ReadAllText(lateCopy) == "late",
                "a new sibling is copied even when the main file is unchanged");
            File.WriteAllText(late, "edit");
            File.SetLastWriteTimeUtc(late, DateTime.UtcNow.AddMinutes(-2));
            Check(ReplayKeeperPlan.Copy(game, backup, false) == (1, 0) && File.ReadAllText(lateCopy) == "edit",
                "refresh a sibling on a timestamp change alone");
            File.WriteAllText(late, "");
            Check(ReplayKeeperPlan.Copy(game, backup, false) == (0, 0), "wait for a rewritten sibling");
            File.SetLastWriteTimeUtc(late, DateTime.UtcNow.AddMinutes(-1));
            File.WriteAllText(file, "newer replay");
            File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddMinutes(-1));
            Check(ReplayKeeperPlan.Copy(game, backup, false) == (0, 1) && File.ReadAllText(lateCopy) == "edit"
                && File.ReadAllText(copy) == "saved", "an empty sibling cannot retire a complete backup group");
            File.Delete(late);
            File.Delete(lateCopy);
            File.WriteAllText(file, "");
            Check(ReplayKeeperPlan.Copy(game, backup, false) == (0, 0), "wait for an empty save to settle");
            File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddMinutes(-1));
            Check(ReplayKeeperPlan.Copy(game, backup, false) == (0, 1) && File.ReadAllText(copy) == "saved",
                "an empty save cannot replace a good copy");
            Check(ReplayKeeperPlan.Copy(backup, game, true) == (0, 0) && new FileInfo(file).Length == 0,
                "leave an existing empty game file alone");
            File.Delete(file);
            Directory.Delete(Path.GetDirectoryName(file)!);
            Check(ReplayKeeperPlan.Copy(game, backup, false) == (0, 0) && !File.Exists(file)
                && File.ReadAllText(copy) == "saved", "no deletion or automatic restore");
            Directory.CreateDirectory(Path.Combine(game, "a"));
            Check(ReplayKeeperPlan.Copy(backup, game, true) == (0, 1), "incomplete destination left alone");
            Directory.Delete(Path.Combine(game, "a"));
            File.WriteAllText(Path.Combine(game, "a"), "unrelated");
            Check(ReplayKeeperPlan.Copy(backup, game, true) == (0, 1) && File.ReadAllText(Path.Combine(game, "a")) == "unrelated",
                "plain file at the target is preserved");
            File.Delete(Path.Combine(game, "a"));
            var unexpected = Directory.CreateDirectory(Path.Combine(backup, "a", "nested"));
            Check(ReplayKeeperPlan.Copy(backup, game, true) == (0, 1) && !Directory.Exists(Path.GetDirectoryName(file)),
                "do not restore part of a nested group");
            unexpected.Delete();
            using (File.Open(copy, FileMode.Open, FileAccess.Read, FileShare.None))
                Check(ReplayKeeperPlan.Copy(backup, game, true) == (0, 1) && !Directory.EnumerateDirectories(game).Any(), "failed restore leaves no staging folders");
            File.WriteAllText(copy, "");
            Check(ReplayKeeperPlan.Copy(backup, game, true) == (0, 1) && !Directory.EnumerateDirectories(game).Any(),
                "an empty copy leaves the game folder free for retry");
            File.WriteAllText(copy, "saved");
            Check(ReplayKeeperPlan.Copy(backup, game, true) == (1, 0) && File.ReadAllText(file) == "saved", "retry manual restore");
            File.WriteAllText(file, "new");
            Check(ReplayKeeperPlan.Copy(backup, game, true) == (0, 0) && File.ReadAllText(file) == "new", "never overwrite a save");
            Check(ReplayKeeperPlan.Copy(game, backup, false) == (0, 0), "wait for a fresh save to settle");
            File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddMinutes(-1));
            var nested = Directory.CreateDirectory(Path.Combine(backup, "a", "nested"));
            Check(ReplayKeeperPlan.Copy(game, backup, false) == (0, 1) && File.ReadAllText(copy) == "saved",
                "an unexpected subfolder blocks even a single-file refresh");
            nested.Delete();
            var nestedSource = Directory.CreateDirectory(Path.Combine(game, "a", "nested"));
            Check(ReplayKeeperPlan.Copy(game, backup, false) == (0, 1) && File.ReadAllText(copy) == "saved",
                "do not back up part of a nested group");
            nestedSource.Delete();
            var sibling = Path.Combine(backup, "a", "meta");
            File.WriteAllText(sibling, "old");
            File.WriteAllText(Path.Combine(game, "a", "meta"), "new");
            File.SetLastWriteTimeUtc(late, DateTime.UtcNow.AddMinutes(-1));
            File.Delete(copy);
            Check(ReplayKeeperPlan.Copy(game, backup, false) == (0, 1) && File.ReadAllText(sibling) == "old" && !File.Exists(copy),
                "a matching sibling name alone does not establish an owned group");
            File.WriteAllText(copy, "saved");
            using (File.Open(sibling, FileMode.Open, FileAccess.Read, FileShare.None))
                Check(ReplayKeeperPlan.Copy(game, backup, false) == (0, 1)
                    && File.ReadAllText(copy) == "saved", "locked sibling leaves the old replay eligible for retry");
            using (File.OpenRead(copy))
                Check(ReplayKeeperPlan.Copy(game, backup, false) == (0, 1) && File.ReadAllText(sibling) == "old",
                    "locked main file leaves every sibling at the old version");
            File.SetAttributes(sibling, FileAttributes.ReadOnly);
            try
            {
                Check(ReplayKeeperPlan.Copy(game, backup, false) == (0, 1) && File.ReadAllText(sibling) == "old"
                    && File.ReadAllText(copy) == "saved", "preserve the complete copy on a failed swap");
            }
            finally { File.SetAttributes(sibling, FileAttributes.Normal); }
            var keep = Path.Combine(backup, "a", "keep");
            File.WriteAllText(keep, "kept");
            Check(ReplayKeeperPlan.Copy(game, backup, false) == (0, 1) && File.ReadAllText(sibling) == "old"
                && File.ReadAllText(keep) == "kept", "keep unrelated files without mixing generations");
            File.SetAttributes(file, FileAttributes.ReadOnly);
            try
            {
                for (var i = 0; i < 2; i++)
                    Check(ReplayKeeperPlan.Copy(game, backup, false) == (0, 1) && new FileInfo(file).IsReadOnly
                        && !Directory.EnumerateDirectories(backup, ".bap-*").Any() && File.ReadAllText(keep) == "kept",
                        "failed read-only copies never accumulate on retry");
            }
            finally { File.SetAttributes(file, FileAttributes.Normal); }
            File.Delete(keep);
            File.Delete(Path.Combine(game, "a", "meta"));
            Check(ReplayKeeperPlan.Copy(game, backup, false) == (0, 1) && File.ReadAllText(sibling) == "old"
                && File.ReadAllText(copy) == "saved", "a one-file save cannot inherit an old sidecar");
            var abandoned = Directory.CreateDirectory(Path.Combine(backup, ".bap-previous-" + Guid.NewGuid().ToString("N"), "a")).FullName;
            File.WriteAllText(Path.Combine(abandoned, "a"), "older");
            var group = new DirectoryInfo(Path.GetDirectoryName(copy)!);
            if (OperatingSystem.IsWindows())
            {
                using var identity = WindowsIdentity.GetCurrent();
                var access = new DirectorySecurity();
                access.SetAccessRuleProtection(true, false);
                access.AddAccessRule(new FileSystemAccessRule(identity.User!, FileSystemRights.FullControl,
                    InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
                group.SetAccessControl(access);
                var restricted = new FileSecurity();
                restricted.SetAccessRuleProtection(true, false);
                restricted.AddAccessRule(new FileSystemAccessRule(identity.User!, FileSystemRights.FullControl, AccessControlType.Allow));
                new FileInfo(copy).SetAccessControl(restricted);
            }
            var streams = OperatingSystem.IsWindows() && new DriveInfo(Path.GetPathRoot(file)!).DriveFormat == "NTFS";
            if (streams)
            {
                File.WriteAllText(file + ":test", "source metadata");
                File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddMinutes(-1));
            }
            File.WriteAllText(Path.Combine(game, "a", "meta"), "new");
            File.SetLastWriteTimeUtc(late, DateTime.UtcNow.AddMinutes(-1));
            Check(ReplayKeeperPlan.Copy(game, backup, false) == (1, 0) && File.ReadAllText(sibling) == "new", "retry as a group");
            if (streams) Check(File.ReadAllText(copy + ":test") == "source metadata", "refresh all replay streams");
            if (OperatingSystem.IsWindows())
                Check(group.GetAccessControl().AreAccessRulesProtected && new FileInfo(copy).GetAccessControl().AreAccessRulesProtected,
                    "retain protected permissions on the backup group and individual files");
            var retired = Directory.GetDirectories(backup, ".bap-retired-*").Single();
            Check(File.ReadAllText(Path.Combine(retired, "a", "a")) == "older", "preserve an older cleanup remnant outside active recovery");
            var parked = Directory.CreateDirectory(Path.Combine(backup, ".bap-previous-" + Guid.NewGuid().ToString("N"))).FullName;
            Directory.Move(group.FullName, Path.Combine(parked, "a"));
            File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddMinutes(-5));
            var second = Directory.CreateDirectory(Path.Combine(parked, "b"));
            Check(ReplayKeeperPlan.Copy(game, backup, false) == (0, 1) && !Directory.Exists(group.FullName)
                && Directory.Exists(Path.Combine(parked, "a")) && second.Exists, "a mixed recovery folder must not be adopted");
            second.Delete();
            var parkedFolder = Path.Combine(parked, "a");
            var parkedMain = Path.Combine(parkedFolder, "a");
            var extra = Directory.CreateDirectory(Path.Combine(parkedFolder, "nested"));
            Check(ReplayKeeperPlan.Copy(game, backup, false) == (0, 1) && !Directory.Exists(group.FullName)
                && File.ReadAllText(parkedMain) == "new" && extra.Exists, "validate parked contents before moving anything");
            extra.Delete();
            var retained = Path.Combine(root, "retained");
            File.Move(parkedMain, retained);
            var notFile = Directory.CreateDirectory(parkedMain);
            Check(ReplayKeeperPlan.Copy(game, backup, false) == (0, 1) && !Directory.Exists(group.FullName)
                && notFile.Exists, "a directory cannot serve as the parked replay");
            notFile.Delete();
            File.Move(retained, parkedMain);
            Check(ReplayKeeperPlan.Copy(game, backup, false) == (1, 0) && !Directory.Exists(parked) && File.GetLastWriteTimeUtc(copy) == File.GetLastWriteTimeUtc(file),
                "resume an interrupted backup before refreshing it");
            if (OperatingSystem.IsWindows())
                Check(group.GetAccessControl().AreAccessRulesProtected && new FileInfo(copy).GetAccessControl().AreAccessRulesProtected,
                    "resume a protected group without adopting parent permissions");
            var prior = Directory.CreateDirectory(Path.Combine(backup, ".bap-previous-" + Guid.NewGuid().ToString("N"))).FullName;
            Directory.Move(Path.GetDirectoryName(copy)!, Path.Combine(prior, "a"));
            Directory.Delete(game, true);
            var stale = Directory.CreateDirectory(Path.Combine(backup, ".bap-previous-" + Guid.NewGuid().ToString("N"), "a")).FullName;
            File.WriteAllText(Path.Combine(stale, "a"), "stale");
            Check(ReplayKeeperPlan.Copy(backup, game, true).Failed > 0 && !File.Exists(file), "no arbitrary choice between old copies");
            File.Delete(Path.Combine(stale, "a"));
            File.WriteAllText(Path.Combine(stale, "meta"), "stale");
            Check(ReplayKeeperPlan.Copy(backup, game, true) == (1, 0) && File.ReadAllText(file) == "new"
                && File.ReadAllText(Path.Combine(game, "a", "meta")) == "new", "ignore retired siblings when restoring the last complete copy");
            Directory.Delete(Path.GetDirectoryName(stale)!, true);
            Directory.Move(Path.Combine(prior, "a"), Path.GetDirectoryName(copy)!);
            Directory.CreateDirectory(Path.Combine(prior, "a"));
            File.WriteAllText(Path.Combine(prior, "a", "a"), "stale");
            Directory.Delete(game, true);
            Check(ReplayKeeperPlan.Copy(game, backup, false) == (0, 0) && !Directory.Exists(game), "cache cleanup does not trigger restore");
            Check(ReplayKeeperPlan.Copy(backup, game, true) == (1, 0) && File.ReadAllText(file) == "new", "restore after cache cleanup");
            foreach (var id in new[] { "b", "c" })
            {
                Directory.CreateDirectory(Path.Combine(backup, id));
                File.WriteAllText(Path.Combine(backup, id, id), "saved");
            }
            Directory.CreateDirectory(Path.Combine(game, "b"));
            var mixed = ReplayKeeperPlan.Copy(backup, game, true);
            Check(ReplayResult.Finish(mixed.Copied, mixed.Failed) == new ReplayResult(ReplayPhase.Partial, 1, "R-02")
                && File.Exists(Path.Combine(game, "c", "c")) && !File.Exists(Path.Combine(game, "b", "b")), "partial restore with a conflict");
        }
        finally { Directory.Delete(root, true); }
    }
}
