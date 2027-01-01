using System.Security.AccessControl;
using System.Security.Principal;

namespace BetterAstralParty;

// Copies of the mod settings file kept in the per-user folder, so removal, reinstallation or a fresh game folder
// keep them. The game-side file is replaced only when it is missing or blank at start-up or on an explicit, confirmed load.
internal static class SettingsBackup
{
    internal const string AutoName = "auto.cfg", SavedName = "saved.cfg";
    internal const long AutoDelayMs = 1000; // A dragged slider settles before the automatic copy is written.
    internal static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BetterAstralParty", "Settings");
    private static long _changedAt = -1;

    // A power cut can leave a file just written empty or filled with NUL bytes.
    internal static bool Missing(string path)
    {
        if (!File.Exists(path)) return true;
        using var file = File.OpenRead(path);
        return Blank(file);
    }

    internal static bool Blank(Stream file)
    {
        for (var b = file.ReadByte(); b >= 0; b = file.ReadByte())
            if (b != 0) return false;
        return true;
    }

    internal static FileSecurity PrivateAccess()
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException();
        using var identity = WindowsIdentity.GetCurrent();
        var security = new FileSecurity();
        security.SetAccessRuleProtection(true, false);
        security.AddAccessRule(new FileSystemAccessRule(identity.User!, FileSystemRights.FullControl, AccessControlType.Allow));
        return security;
    }

    // Protect the staging file before writing any settings, including remembered room passwords.
    private static FileStream CreateSibling(string target, string temp)
    {
        if (!OperatingSystem.IsWindows()) return File.Open(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        FileSecurity security;
        try { security = new FileInfo(target).GetAccessControl(AccessControlSections.Access); }
        catch (FileNotFoundException) { security = PrivateAccess(); }
        return new FileInfo(temp).Create(FileMode.CreateNew, FileSystemRights.Write, FileShare.None, 4096, FileOptions.None, security);
    }

    internal static void Copy(string source, string target)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        using var input = File.OpenRead(source);
        var written = File.GetLastWriteTimeUtc(source);
        Replace(target, input, temp => File.SetLastWriteTimeUtc(temp, written));
    }

    // Clean up only a sibling created by this attempt. Never open an existing .tmp for writing.
    internal static void Replace(string path, Stream? source, Action<string>? prepare = null)
    {
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        var output = CreateSibling(path, temp);
        try
        {
            // Deny writers through preparation. Windows needs our read handle closed for the move.
            using (source)
            {
                using (output) source?.CopyTo(output);
                prepare?.Invoke(temp);
            }
            // If loading into a missing live file, never overwrite one that appeared during preparation.
            File.Move(temp, path, overwrite: source != null);
        }
        catch (Exception error)
        {
            try { File.Delete(temp); }
            catch (Exception cleanup) { error.Data["settingsCleanup"] = cleanup.GetType().Name; }
            throw;
        }
    }

    internal static DateTime? SavedAt(string folder)
    {
        var path = Path.Combine(folder, SavedName);
        return File.Exists(path) ? File.GetLastWriteTime(path) : null;
    }

    internal static void MarkChanged(long nowMs) => _changedAt = nowMs;

    // True once per burst of changes, AutoDelayMs after the last one.
    internal static bool AutoDue(long nowMs)
    {
        if (_changedAt < 0 || nowMs - _changedAt < AutoDelayMs) return false;
        _changedAt = -1;
        return true;
    }
}
