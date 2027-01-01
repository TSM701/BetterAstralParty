using BepInEx.Configuration;
using Microsoft.Win32.SafeHandles;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Security.AccessControl;

namespace BetterAstralParty;

// Writes the settings file. BepInEx's own SaveOnConfigSet wrote it on every Bind, about 90 times a start, and threw a failed
// write out of the assignment into the feature that changed the setting, whose breaker then closed it (the settings window,
// say) until the restart (audit 2026-12-22, core-1 and core-2).
internal sealed class SettingsFile
{
    private readonly ConfigFile _config;
    private readonly Action<Exception> _failed;

    // Made before the first Bind, so that a change is written before the setting's own handlers run, as BepInEx did.
    internal SettingsFile(ConfigFile config, Action<Exception> failed)
    {
        _config = config; _failed = failed;
        config.SaveOnConfigSet = false;
        config.SettingChanged += (_, _) => { if (!Held) Save(); };
    }

    // Changes wait for Release: while the settings are bound, during a slider drag and while many change at once.
    internal bool Held { get; private set; } = true;
    // The file does not hold the current values: its last write failed.
    internal bool Unsaved { get; private set; }

    internal void Hold() => Held = true;
    internal void Release() { Held = false; Save(); }

    internal bool RestoreIfMissing(string folder, Action<ConfigFile> bind, Action<Exception> warn)
    {
        var path = _config.ConfigFilePath;
        var restored = false;
        try { restored = SettingsBackup.Missing(path) && RestoreCopy(folder, bind, path, warn); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            warn(error);
            if (SettingsBackup.Missing(path)) throw;
        }

        // Do not save defaults after a failed live read or a blocked restore of a valid backup.
        try { _config.Reload(); }
        catch (FileNotFoundException) { }
        catch (DirectoryNotFoundException) { }
        return restored;
    }

    private static bool RestoreCopy(string folder, Action<ConfigFile> bind, string path, Action<Exception> warn)
    {
        static DateTime Modified(string file)
        {
            try { return File.GetLastWriteTimeUtc(file); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return DateTime.MinValue; }
        }

        var first = Path.Combine(folder, SettingsBackup.AutoName);
        var second = Path.Combine(folder, SettingsBackup.SavedName);
        if (Modified(second) > Modified(first)) (first, second) = (second, first);

        // Use the real setting types before Bind can silently substitute defaults for invalid values.
        var schema = new ConfigFile(path + "." + Guid.NewGuid().ToString("N"), false) { SaveOnConfigSet = false };
        bind(schema);
        Exception? rejected = null;
        foreach (var candidate in new[] { first, second })
        {
            var validated = false;
            try
            {
                using var source = File.OpenRead(candidate);
                var values = ReadSettings(candidate);
                var recognized = false;
                foreach (var entry in schema.Values)
                    if (ReadValue(values, entry) != null) recognized = true;
                if (!recognized) throw new InvalidDataException("No recognized settings");
                validated = true;
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                return Recover(path, source, warn);
            }
            catch (Exception ex) when (!validated && ex is FileNotFoundException or DirectoryNotFoundException) { }
            catch (Exception ex) when (!validated && ex is IOException or UnauthorizedAccessException
                or InvalidDataException or ArgumentException or FormatException or OverflowException)
            {
                rejected ??= ex;
            }
        }
        if (rejected != null) warn(rejected);
        return false;
    }

    internal void BackUp(string folder)
    {
        if (Held) throw new InvalidOperationException("Settings are being edited");
        // The normal retry owns pending writes. A manual backup must never repair its input.
        if (Unsaved) throw new IOException("Settings not saved");
        var path = _config.ConfigFilePath;
        using var source = File.OpenRead(path);
        var disk = ReadSettings(path);
        foreach (var entry in _config.Values)
            if (!Equals(ReadValue(disk, entry), entry.BoxedValue))
                throw new InvalidDataException("Incomplete or stale settings file");
        Directory.CreateDirectory(folder);
        SettingsBackup.Replace(Path.Combine(folder, SettingsBackup.SavedName), source);
    }

    // Keep the raw value for the shipped converter. Binding numbers as strings first
    // would turn a literal escape into whitespace that a numeric parser accepts.
    private static Dictionary<ConfigDefinition, string> ReadSettings(string path)
    {
        string section = "";
        var values = new Dictionary<ConfigDefinition, string>();
        // Consume an optional UTF-8 preamble with the same strict decoder used for BOM-less files.
        foreach (var raw in File.ReadLines(path, new System.Text.UTF8Encoding(true, true)))
        {
            var line = raw.Trim();
            if (line.Contains('\0')) throw new InvalidDataException("NUL in settings");
            if (line.Length == 0 || line.StartsWith('#')) continue;
            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                section = line[1..^1];
                if (string.IsNullOrWhiteSpace(section)) throw new InvalidDataException("Empty settings section");
                continue;
            }
            var split = line.IndexOf('=');
            if (section.Length == 0 || split <= 0) throw new InvalidDataException("Malformed setting");
            if (!values.TryAdd(new ConfigDefinition(section, line[..split].Trim()), line[(split + 1)..].Trim()))
                throw new InvalidDataException("Duplicate setting");
        }
        return values;
    }

    private static object? ReadValue(Dictionary<ConfigDefinition, string> source, ConfigEntryBase entry)
    {
        if (!source.TryGetValue(entry.Definition, out var text)) return null;
        var value = TomlTypeConverter.ConvertToValue(text, entry.SettingType);
        if (value is float number && !float.IsFinite(number)) throw new InvalidDataException("Invalid setting");
        return value;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(string path, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetFileInformationByHandle(SafeFileHandle file, int kind, byte[] data, uint size);

    private static FileStream? LockLive(string path)
    {
        // FileShare.Delete would allow a concurrent rename between the blank check and replacement.
        const uint readWriteDelete = 0xC0010000, openExisting = 3, openReparsePoint = 0x00200000;
        var handle = CreateFileW(path, readWriteDelete, 0, IntPtr.Zero, openExisting, openReparsePoint, IntPtr.Zero);
        if (handle.IsInvalid)
        {
            var error = Marshal.GetHRForLastWin32Error();
            handle.Dispose();
            if (error == unchecked((int)0x80070002)) return null;
            throw new IOException("Cannot lock settings", error);
        }
        try
        {
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) throw new IOException("Linked settings");
            return new FileStream(handle, FileAccess.ReadWrite);
        }
        catch { handle.Dispose(); throw; }
    }

    private static void MoveLocked(FileStream file, string path)
    {
        // FILE_RENAME_INFO with replace=false, a null aligned root handle and a UTF-16 byte count.
        const int fileRenameInfo = 3;
        var name = System.Text.Encoding.Unicode.GetBytes(Path.GetFullPath(path));
        int lengthAt = 2 * IntPtr.Size;
        var data = new byte[lengthAt + sizeof(int) + name.Length + sizeof(char)];
        BitConverter.TryWriteBytes(data.AsSpan(lengthAt), name.Length);
        name.CopyTo(data, lengthAt + sizeof(int));
        if (!SetFileInformationByHandle(file.SafeFileHandle, fileRenameInfo, data, (uint)data.Length))
            throw new IOException("Cannot promote settings", Marshal.GetHRForLastWin32Error());
    }

    private static void Discard(FileStream file)
    {
        const int fileDispositionInfo = 4;
        if (!SetFileInformationByHandle(file.SafeFileHandle, fileDispositionInfo, new byte[] { 1 }, 1))
            throw new IOException("Cannot retire settings", Marshal.GetHRForLastWin32Error());
    }

    private static bool Recover(string path, Stream source, Action<Exception> warn)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException();
        using var live = LockLive(path);
        if (live != null && !SettingsBackup.Blank(live)) return false;
        var security = live == null ? SettingsBackup.PrivateAccess() : new FileSecurity();
        if (live != null)
            security.SetSecurityDescriptorBinaryForm(live.GetAccessControl().GetSecurityDescriptorBinaryForm(), AccessControlSections.Access);
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        using var output = new FileInfo(temp).Create(FileMode.CreateNew, FileSystemRights.Write | FileSystemRights.Delete,
            FileShare.None, 4096, FileOptions.None, security);
        try
        {
            source.CopyTo(output);
            output.Flush(true);
            // Attribute-only readers can keep a deleted file pending at its original name.
            if (live != null) MoveLocked(live, temp + ".blank");
            try { MoveLocked(output, path); }
            catch (IOException error) when (live != null)
            {
                try { MoveLocked(live, path); }
                catch (IOException rollback) { error.Data["settingsRollback"] = rollback.HResult; }
                throw;
            }
        }
        catch (Exception error)
        {
            try { Discard(output); }
            catch (IOException cleanup) { error.Data["settingsCleanup"] = cleanup.HResult; }
            throw;
        }
        if (live != null)
        {
            try { Discard(live); }
            catch (IOException cleanup)
            {
                cleanup.Data["settingsRestored"] = true;
                warn(cleanup);
            }
        }
        return true;
    }

    // Reload mutates entries as it parses. Validate the manual copy and finish the merged file
    // before changing any live setting. A missing key keeps its current value, not its default.
    internal void LoadBackup(string folder)
    {
        if (Held) throw new InvalidOperationException("Settings are being edited");
        var path = _config.ConfigFilePath;
        var saved = Path.Combine(folder, SettingsBackup.SavedName);
        using var source = File.OpenRead(saved);
        var backup = ReadSettings(saved);
        var entries = _config.Values;
        ConfigFile merged = null!;
        // Retain the game's unbound entries, too. Never write to the manual or automatic copy.
        using var current = File.Exists(path) ? File.OpenRead(path) : null;
        SettingsBackup.Replace(path, current, temp =>
        {
            var disk = ReadSettings(temp);
            merged = new ConfigFile(temp, false) { SaveOnConfigSet = false };
            var found = false;
            foreach (var entry in entries)
            {
                var key = entry.Definition;
                _ = ReadValue(disk, entry); // Bind alone silently falls back for a corrupt live value.
                var value = ReadValue(backup, entry);
                found |= value != null;
                ConfigEntryBase target = entry.DefaultValue switch
                {
                    bool b => merged.Bind(key, b, entry.Description),
                    int i => merged.Bind(key, i, entry.Description),
                    float f => merged.Bind(key, f, entry.Description),
                    string s => merged.Bind(key, s, entry.Description),
                    _ => throw new InvalidDataException("Unsupported setting type")
                };
                target.BoxedValue = value ?? entry.BoxedValue;
            }
            if (!found) throw new InvalidDataException("No recognized settings");
            merged.Save();
        });
        Hold();
        try
        {
            foreach (var entry in entries) entry.BoxedValue = merged[entry.Definition].BoxedValue;
            Unsaved = false;
        }
        finally { Held = false; } // Release would write the promoted file a second time.
    }

    // Another program may hold the file for a moment: ModUi.TickSettingsBackup tries again until a write lands.
    internal void Save()
    {
        try { _config.Save(); Unsaved = false; }
        catch (Exception ex)
        {
            if (!Unsaved) _failed(ex);
            Unsaved = true;
            SettingsBackup.MarkChanged(Environment.TickCount64);
        }
    }
}
