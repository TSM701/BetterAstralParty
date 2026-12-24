// BetterAstralParty.SettingsFile and SettingsBackup against the shipped BepInEx ConfigFile (audit 2026-12-22, core-1 and core-2).
using System;
using System.IO;
using BepInEx.Configuration;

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

        // Why the class exists: BepInEx's own saving throws the failed write out of the assignment.
        config.SaveOnConfigSet = true; var thrown = false;
        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            try { number.Value = 8; } catch (IOException) { thrown = true; }
        Assert(thrown, "BepInEx itself throws; if it no longer does, this class can go");
    }
}
