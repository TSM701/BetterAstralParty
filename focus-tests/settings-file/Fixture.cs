// BetterAstralParty.SettingsFile and SettingsBackup against the shipped BepInEx ConfigFile (audit 2026-12-22, core-1 and core-2).
using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Configuration;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;

__PRODUCTION_SOURCE__

public static class SettingsFileCheck
{
    public static int Assertions;
    private static void Assert(bool value, string message) { Assertions++; if (!value) throw new Exception("Settings file: " + message); }

    public static void Run()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "settings.cfg");
        const string Before = "[Room]\n\nLater = 7\n";
        File.WriteAllText(path, Before);
        string Text() => File.ReadAllText(path);
        bool Holds(string line) => Text().Replace("\r", "").Contains("\n" + line + "\n", StringComparison.Ordinal);
        var failures = 0;
        var config = new ConfigFile(path, false);
        var file = new SettingsFile(config, _ => failures++);
        var number = config.Bind("Room", "Number", 1); var other = config.Bind("Room", "Other", true);
        number.Value = 2; // As Plugin.LoadCore normalizes a value while it binds.
        Assert(Text() == Before, "binding writes nothing");
        file.Release();
        Assert(Holds("Number = 2") && Holds("Other = true") && Holds("Later = 7"), "one write at the end holds every setting, a value not bound yet included");

        var seen = false; number.SettingChanged += (_, _) => seen = Holds("Number = 3");
        number.Value = 3;
        Assert(seen, "a change is in the file before the setting's own handlers run");
        file.Hold(); number.Value = 4; number.Value = 5;
        Assert(Holds("Number = 3"), "held changes wait");
        file.Release();
        Assert(Holds("Number = 5") && !file.Unsaved && failures == 0, "a release writes the last value");

        // Another program holds the file without write sharing: nothing is thrown at the assignment, one failure is told, and the
        // retry comes round until a write lands.
        var now = Environment.TickCount64;
        while (SettingsBackup.AutoDue(now + 100000)) { }
        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            number.Value = 6; other.Value = false;
            Assert(number.Value == 6 && file.Unsaved && failures == 1, "a failed write leaves the value and is told once");
            for (var retry = 1; retry <= 3; retry++)
            {
                Assert(SettingsBackup.AutoDue(Environment.TickCount64 + SettingsBackup.AutoDelayMs), "retry " + retry + " is due");
                file.Save(); Assert(file.Unsaved && failures == 1, "retry " + retry + " fails quietly");
            }
        }
        Assert(SettingsBackup.AutoDue(Environment.TickCount64 + SettingsBackup.AutoDelayMs), "still due once the file is free");
        file.Save();
        Assert(!file.Unsaved && Holds("Number = 6") && Holds("Other = false") && !SettingsBackup.AutoDue(Environment.TickCount64 + 100000), "the retry lands and ends");

        StartupBackups();
        ManualBackups();

        // Why the class exists: BepInEx's own saving throws the failed write out of the assignment.
        config.SaveOnConfigSet = true; var thrown = false;
        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            try { number.Value = 8; } catch (IOException) { thrown = true; }
        Assert(thrown, "BepInEx itself throws; if it no longer does, this class can go");
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern bool CreateHardLinkW(string path, string existing, IntPtr security);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern SafeFileHandle CreateFileW(string path, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);

    private static void StartupBackups()
    {
        var dir = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "startup")).FullName;
        var path = Path.Combine(dir, "game", "live.cfg");
        var saved = Path.Combine(dir, SettingsBackup.SavedName);
        var auto = Path.Combine(dir, SettingsBackup.AutoName);
        const string good = "[일반]\n활성화 = false\nLegacy = kept\n";
        var file = new SettingsFile(new ConfigFile(path, false), _ => { });
        bool Restore() => file.RestoreIfMissing(dir, schema =>
        {
            schema.Bind("일반", "활성화", true);
            schema.Bind("General", "Count", 7);
        }, error => throw error);
        using var identity = WindowsIdentity.GetCurrent();
        var liveFile = new FileInfo(path);
        bool PrivateAccess()
        {
            var security = liveFile.GetAccessControl();
            var rules = security.GetAccessRules(true, true, typeof(SecurityIdentifier));
            return security.AreAccessRulesProtected && rules.Count == 1 && rules[0] is FileSystemAccessRule rule
                && rule.IdentityReference == identity.User && rule.AccessControlType == AccessControlType.Allow;
        }
        Assert(!Restore() && !File.Exists(path), "no backups on first run");
        File.WriteAllText(saved, good, new System.Text.UTF8Encoding(true));
        Assert(Restore() && File.ReadAllText(path) == good, "manual copy alone restores missing game settings");
        Assert(PrivateAccess(), "a missing file after interrupted recovery must not inherit broad folder permissions");
        File.WriteAllText(auto, "[General]\nCount = 19\n");
        File.SetLastWriteTimeUtc(auto, DateTime.UtcNow.AddMinutes(-2));
        File.Delete(path);
        Assert(Restore() && File.ReadAllText(path) == good, "newer manual copy wins");
        File.Delete(path);
        using (File.Open(saved, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            Assert(Restore() && File.ReadAllText(path) == File.ReadAllText(auto), "locked newest copy falls back to readable backup");
        File.WriteAllText(saved, "\0\0");
        File.WriteAllText(path, "");
        Assert(Restore() && File.ReadAllText(path) == File.ReadAllText(auto), "empty manual copy falls back to automatic");
        File.WriteAllText(saved, good, new System.Text.UTF8Encoding(true));
        File.SetLastWriteTimeUtc(saved, DateTime.UtcNow.AddMinutes(-5));
        foreach (var bad in new[] { "", "\0\0", " \r\n", "[General]\nCount = wrong", "[일반]\n활성화 = wrong",
            "[일반]\n활성", "[unknown]\nx = true", "[General]\nCount = 3\nCount = 2" })
        {
            File.WriteAllText(path, "\0\0");
            File.WriteAllText(auto, bad);
            Assert(Restore() && File.ReadAllText(path) == good && File.ReadAllText(auto) == bad,
                "reject broken automatic backup, restore old keys and preserve originals");
        }
        File.WriteAllText(path, "");
        File.WriteAllBytes(auto, new byte[] { 0xef, 0xbb, 0xbf, 0xff });
        Assert(Restore() && File.ReadAllText(path) == good, "reject invalid UTF-8 after BOM on startup");
        File.WriteAllText(auto, "[General]\nCount = 19\n");
        Assert(!Restore() && File.ReadAllText(path) == good, "leave existing live settings alone");
        File.Delete(path);
        Assert(Restore() && File.ReadAllText(path) == File.ReadAllText(auto), "restore newest valid copy when missing");
        File.WriteAllText(path, "");
        File.WriteAllText(saved, "[General]\nCount = invalid");
        File.SetLastWriteTimeUtc(auto, DateTime.UtcNow.AddMinutes(-2));
        Assert(Restore() && File.ReadAllText(path) == File.ReadAllText(auto), "fallback works in both directions");
        File.WriteAllText(path, "");
        File.WriteAllText(auto, "broken");
        try { Restore(); throw new Exception("Both damaged backups accepted"); }
        catch (InvalidDataException) { }
        catch (FormatException) { }
        Assert(File.ReadAllText(path) == "" && File.ReadAllText(auto) == "broken", "no broken copy promoted");

        File.WriteAllText(saved, "[일반]\n활성화 = true\n");
        foreach (var before in new[] { false, true })
        {
            File.Delete(path);
            var live = new ConfigFile(path, false);
            var race = new SettingsFile(live, error => throw error);
            if (before) File.WriteAllText(path, good);
            Assert(!race.RestoreIfMissing(dir, schema =>
            {
                schema.Bind("일반", "활성화", true);
                File.WriteAllText(path, good);
            }, error => throw error), "a newly populated live file wins over recovery");
            var enabled = live.Bind("일반", "활성화", true);
            race.Release();
            Assert(!enabled.Value && File.ReadAllText(path).Contains("활성화 = false"), "startup save keeps settings that appeared before or during recovery");
        }

        File.Delete(path);
        var blocked = new SettingsFile(new ConfigFile(path, false), error => throw error);
        FileStream? guard = null;
        try
        {
            blocked.RestoreIfMissing(dir, schema =>
            {
                schema.Bind("일반", "활성화", true);
                File.WriteAllText(path, good);
                guard = File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            }, _ => { });
            throw new Exception("Unreadable live settings allowed startup to save defaults");
        }
        catch (IOException) when (guard != null) { }
        finally { guard?.Dispose(); }
        Assert(blocked.Held && File.ReadAllText(path) == good, "failed reload stops before the startup save");

        File.WriteAllText(path, "");
        File.WriteAllText(saved, good);
        using (File.OpenRead(path))
        {
            try
            {
                blocked.RestoreIfMissing(dir, schema => schema.Bind("일반", "활성화", true), _ => { });
                throw new Exception("Read-only live file permitted defaults after a failed restore");
            }
            catch (IOException) { }
        }
        Assert(blocked.Held && File.ReadAllText(path) == "" && File.ReadAllText(saved) == good, "blocked restore leaves both files intact");
        var alias = Path.Combine(dir, "still-blank.cfg");
        var acl = liveFile.GetAccessControl();
        acl.SetAccessRuleProtection(true, false);
        acl.AddAccessRule(new FileSystemAccessRule(identity.User!, FileSystemRights.FullControl, AccessControlType.Allow));
        liveFile.SetAccessControl(acl);
        Assert(CreateHardLinkW(alias, path, IntPtr.Zero), "observe the original file across recovery");
        Assert(Restore() && File.ReadAllText(path) == good && new FileInfo(alias).Length == 0,
            "recovery promotes a complete file without writing through the old blank file");
        Assert(PrivateAccess(), "startup promotion keeps the restricted live ACL");
        File.WriteAllBytes(path, new byte[4]);
        using (var reader = CreateFileW(path, 0x80, 7, IntPtr.Zero, 3, 0, IntPtr.Zero))
            Assert(!reader.IsInvalid && Restore() && File.ReadAllText(path) == good && PrivateAccess(),
                "an attribute-only reader cannot hold the live name open during recovery");
        File.WriteAllBytes(path, new byte[4]);
        File.SetAttributes(path, FileAttributes.ReadOnly);
        try
        {
            try { Restore(); throw new Exception("Replaced read-only settings"); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        finally { File.SetAttributes(path, FileAttributes.Normal); }
        Assert(new FileInfo(path).Length == 4 && File.ReadAllText(saved) == good, "keep a read-only live file and its backup");

        foreach (var locked in new[] { auto, saved })
        foreach (var blank in new[] { false, true })
        {
            File.Delete(path);
            var other = locked == auto ? saved : auto;
            File.WriteAllText(locked, good);
            File.Delete(other);
            if (blank) { File.WriteAllText(path, ""); File.WriteAllText(other, "bad"); }
            var unbacked = new SettingsFile(new ConfigFile(path, false), error => throw error);
            var warned = false;
            using (File.Open(locked, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                Assert(!unbacked.RestoreIfMissing(dir, schema => schema.Bind("일반", "활성화", true), _ => warned = true)
                    && warned, "unavailable backup alone cannot stop startup");
                unbacked.Release();
            }
            Assert(File.ReadAllText(locked) == good && (!blank || File.ReadAllText(other) == "bad"), "unavailable backups remain intact");
        }
    }

    private static void ManualBackups()
    {
        var dir = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "manual")).FullName;
        var path = Path.Combine(dir, "live.cfg");
        var saved = Path.Combine(dir, SettingsBackup.SavedName);
        var auto = Path.Combine(dir, SettingsBackup.AutoName);
        File.WriteAllText(auto, "automatic");
        File.WriteAllText(path, "[General]\nLegacy = kept\n");
        var config = new ConfigFile(path, false);
        var file = new SettingsFile(config, _ => { });
        var count = config.Bind("General", "Count", 1);
        var toggle = config.Bind("General", "Toggle", true);
        var scale = config.Bind("General", "Scale", 1f);
        var name = config.Bind("General", "Name", "default");
        count.Value = 12; name.Value = "한글 = abc\nnext";
        file.Release();
        string Access(string target)
        {
            var security = new FileInfo(target).GetAccessControl();
            Assert(security.AreAccessRulesProtected, "protected destination access");
            var sddl = security.GetSecurityDescriptorSddlForm(AccessControlSections.Access);
            return sddl[sddl.IndexOf('(')..]; // NTFS may drop the auto-inherited flag on a protected ACL.
        }
        File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddMinutes(-5));
        var autoAccess = SettingsBackup.PrivateAccess();
        autoAccess.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
            FileSystemRights.Read, AccessControlType.Allow));
        new FileInfo(auto).SetAccessControl(autoAccess);
        Assert(new FileInfo(auto).GetAccessControl().AreAccessRulesProtected, "restricted automatic copy fixture");
        var priorAuto = Access(auto);
        SettingsBackup.Copy(path, auto);
        Assert(Access(auto) == priorAuto && File.GetLastWriteTimeUtc(auto) == File.GetLastWriteTimeUtc(path),
            "automatic copy retains protected access and file time");
        File.WriteAllText(auto, "automatic");
        file.BackUp(dir);
        var restricted = Access(saved);
        using var user = WindowsIdentity.GetCurrent();
        var rules = new FileInfo(saved).GetAccessControl().GetAccessRules(true, true, typeof(SecurityIdentifier));
        Assert(rules.Count == 1 && rules[0] is FileSystemAccessRule rule && rule.IdentityReference == user.User
            && rule.AccessControlType == AccessControlType.Allow && rule.FileSystemRights == FileSystemRights.FullControl,
            "new manual copy allows only the current user");
        var first = File.ReadAllText(saved);
        count.Value = 22; name.Value = "";
        void Reject(Action run, string reason)
        {
            try { run(); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or FormatException or ArgumentException)
            { Assert(!file.Held, reason); return; }
            throw new Exception("Unexpected success: " + reason);
        }
        using (File.OpenRead(saved)) Reject(() => file.BackUp(dir), "locked manual copy");
        Assert(File.ReadAllText(saved) == first, "failed replacement keeps manual copy");
        var intact = File.ReadAllText(path);
        foreach (var bad in new[] { "broken", "[General]\nCount = 22", intact.Replace("Count = 22", "Count = 2") })
        {
            File.WriteAllText(path, bad);
            Reject(() => file.BackUp(dir), "damaged live file");
            Assert(File.ReadAllText(saved) == first && File.ReadAllText(path) == bad, "bad input never overwrites the last backup");
        }
        File.WriteAllText(path, intact);
        using (File.OpenRead(path))
        {
            count.Value = 23;
            Reject(() => file.BackUp(dir), "unsaved live settings");
            Assert(file.Unsaved && File.ReadAllText(saved) == first, "never back up stale disk state");
        }
        File.WriteAllText(path, "broken");
        Reject(() => file.BackUp(dir), "pending save never rewrites live settings on a manual press");
        Assert(file.Unsaved && File.ReadAllText(path) == "broken" && File.ReadAllText(saved) == first, "both files survive a pending save");
        File.WriteAllText(path, intact);
        Assert(SettingsBackup.AutoDue(Environment.TickCount64 + SettingsBackup.AutoDelayMs), "original retry still scheduled");
        file.Save();
        file.BackUp(dir);
        Assert(Access(saved) == restricted, "manual refresh retains protected access");
        Assert(!file.Unsaved && File.ReadAllText(saved).Contains("Count = 23"), "retry manual backup after normal save");
        File.WriteAllText(saved, first);
        while (SettingsBackup.AutoDue(Environment.TickCount64 + 100000)) { }
        var live = File.ReadAllText(path);
        using (File.OpenRead(path)) Reject(() => file.LoadBackup(dir), "locked live file");
        using (File.Open(saved, FileMode.Open, FileAccess.Read, FileShare.None)) Reject(() => file.LoadBackup(dir), "locked backup");
        Assert(File.ReadAllText(saved) == first && File.ReadAllText(path) == live && count.Value == 23, "locked files unchanged");
        foreach (var bad in new[] { "", "\0\0", "broken", "[General]\nCount = 2\nToggle = bad", "[General]\nCount = bad", "[General]\nScale = NaN",
            "[General]\nCount = 2\nToggle bad", "[General]\nCount = 2\nInvalid[Key = bad", "[General]\nCount = bad\nCount = 12",
            "Count = 2\n[General]\nToggle = false", "[General]\nToggle = false\n[]\nCount = 2",
            "[General]\nCount = 12\\n", "[General]\nToggle = true\\t", "[General]\nScale = 1.5\\r" })
        {
            File.WriteAllText(saved, bad);
            Reject(() => file.LoadBackup(dir), "invalid backup");
            Assert(count.Value == 23 && toggle.Value && scale.Value == 1f && name.Value == "" && File.ReadAllText(path) == live
                && File.ReadAllText(saved) == bad && !file.Unsaved && !SettingsBackup.AutoDue(Environment.TickCount64 + 100000), "failed load is inert");
        }
        File.WriteAllText(saved, "[General]\nToggle = false");
        var badLive = live.Replace("Count = 23", "Count = bad");
        File.WriteAllText(path, badLive);
        Reject(() => file.LoadBackup(dir), "typed error in a key missing from the backup");
        Assert(count.Value == 23 && toggle.Value && File.ReadAllText(path) == badLive
            && File.ReadAllText(saved) == "[General]\nToggle = false", "no partial merge over a bad live value");
        File.WriteAllText(saved, first);
        foreach (var bad in new[] { "Malformed", "Invalid[Key = bad" })
        {
            File.WriteAllText(path, live + "\n" + bad);
            Reject(() => file.LoadBackup(dir), "unreadable existing record");
            Assert(count.Value == 23 && File.ReadAllText(path) == live + "\n" + bad && File.ReadAllText(saved) == first,
                "never discard an unreadable legacy entry");
        }
        File.WriteAllText(path, live);
        var listenerCalls = 0;
        EventHandler listener = (_, _) => { listenerCalls++; throw new InvalidOperationException("test listener"); };
        count.SettingChanged += listener;
        var liveAccess = SettingsBackup.PrivateAccess();
        liveAccess.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
            FileSystemRights.Read, AccessControlType.Allow));
        new FileInfo(path).SetAccessControl(liveAccess);
        var expectedAccess = Access(path);
        file.LoadBackup(dir);
        count.SettingChanged -= listener;
        Assert(expectedAccess != restricted && Access(path) == expectedAccess, "load retains protected live access");
        Assert(listenerCalls == 1 && !file.Held && !file.Unsaved && File.ReadAllText(path).Contains("Count = 12"), "BepInEx isolates a throwing listener");
        Assert(count.Value == 12 && name.Value == "한글 = abc\nnext" && File.ReadAllText(saved) == first, "retry loads the original backup");
        File.WriteAllText(saved, "[General]\nToggle = false\nScale = 1.5\nName = \n");
        file.LoadBackup(dir);
        Assert(count.Value == 12 && !toggle.Value && scale.Value == 1.5f && name.Value == "", "older backup overlays only present keys");
        Assert(File.ReadAllText(path).Contains("Count = 12") && File.ReadAllText(path).Contains("Legacy = kept")
            && File.ReadAllText(auto) == "automatic" && Directory.GetFiles(dir, "*.tmp").Length == 0, "merged file, automatic copy and staging");
        foreach (var bom in new[] { false, true })
        {
            var encoding = new System.Text.UTF8Encoding(bom);
            var expected = bom ? "정상 한글" : "이전 설정";
            File.WriteAllText(saved, "[General]\nName = " + expected, encoding);
            file.LoadBackup(dir);
            Assert(name.Value == expected && File.ReadAllText(path).Contains(expected), "Korean UTF-8, BOM=" + bom);
            var good = File.ReadAllBytes(saved);
            var before = File.ReadAllBytes(path);
            var broken = (byte[])good.Clone();
            broken[^1] = 0xff;
            File.WriteAllBytes(saved, broken);
            Reject(() => file.LoadBackup(dir), "bad UTF-8 in backup, BOM=" + bom);
            Assert(name.Value == expected && File.ReadAllBytes(path).AsSpan().SequenceEqual(before)
                && File.ReadAllBytes(saved).AsSpan().SequenceEqual(broken), "invalid text never replaces a setting");
            File.WriteAllBytes(saved, good);
            File.WriteAllBytes(path, broken);
            Reject(() => file.BackUp(dir), "bad UTF-8 in live file, BOM=" + bom);
            Assert(File.ReadAllBytes(saved).AsSpan().SequenceEqual(good) && File.ReadAllBytes(path).AsSpan().SequenceEqual(broken),
                "invalid text never replaces a backup");
            File.WriteAllBytes(path, before);
        }
        count.Value = 45;
        Assert(File.ReadAllText(path).Contains("Count = 45"), "normal writes resume");
        file.Hold();
        try { file.LoadBackup(dir); throw new Exception("Load while editing"); }
        catch (InvalidOperationException) { Assert(file.Held, "load cannot release a slider hold"); }
        file.Release();
        File.Move(path, path + ".before");
        File.WriteAllText(saved, "[General]\nName = \\");
        file.LoadBackup(dir);
        Assert(File.Exists(path) && name.Value == "\\" && count.Value == 45, "missing live file and literal backslash");
        var players = config.Bind("화면", "필드 버프 표시", true);
        var clocks = config.Bind("화면", "몬스터 스킬 쿨타임", true);
        players.Value = false;
        var reopened = new ConfigFile(path, false) { SaveOnConfigSet = false };
        Assert(!reopened.Bind("화면", "필드 버프 표시", true).Value && reopened.Bind("화면", "몬스터 스킬 쿨타임", false).Value,
            "Opposite indicator preferences survive a fresh configuration reader");
        players.Value = true;
        clocks.Value = false;
        File.WriteAllText(saved, "[화면]\n필드 버프 표시 = false\n");
        file.LoadBackup(dir);
        Assert(!players.Value && !clocks.Value, "An older player-only backup leaves the monster switch unchanged");
    }
}
