using BepInEx.Configuration;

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
