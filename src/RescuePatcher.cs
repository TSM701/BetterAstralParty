using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using BepInEx;
using BepInEx.Preloader.Core.Patching;

// Compiled into its own small DLL (BetterAstralParty.csproj), which the plugin puts into BepInEx\patchers: BepInEx runs it
// even when a game update keeps every plugin from loading, so BetterAstralParty can still receive its own updates.
// Change it only when it must: every PC then gets a new file there. LoaderRescue.Start is called by name and stays.
[PatcherPluginInfo("kr.betterastralparty.rescue", "BetterAstralParty Rescue", "1.0.0")]
public sealed class RescuePatcher : BasePatcher
{
    public override void Initialize() => new Thread(Watch) { IsBackground = true, Name = "BAP rescue" }.Start();

    private void Watch()
    {
        try
        {
            var plugin = Path.Combine(Paths.BepInExRootPath, "plugins", "BetterAstralParty", "BetterAstralParty.dll");
            if (!File.Exists(plugin))
            {
                // BetterAstralParty was removed by an uninstaller that does not know this file. A loaded DLL can only be renamed.
                Directory.CreateDirectory(Paths.CachePath);
                File.Move(Path.Combine(Paths.PatcherPluginPath, "BetterAstralParty.Rescue.dll"), Path.Combine(Paths.CachePath, "BetterAstralParty.Rescue.old"), true);
                return;
            }
            // Without these assemblies BepInEx loads no plugin. With them a slow PC or another mod's question can hold plugins up.
            Thread.Sleep(File.Exists(Path.Combine(Paths.BepInExRootPath, "interop", "UnityEngine.CoreModule.dll")) ? 120000 : 10000);
            if (AppDomain.CurrentDomain.GetAssemblies().Any(assembly => assembly.GetName().Name == "BetterAstralParty")) return;
            Log.LogWarning("BepInEx did not load BetterAstralParty, so only its updates run.");
            Assembly.LoadFrom(plugin).GetType("BetterAstralParty.LoaderRescue", true).GetMethod("Start").Invoke(null, null);
        }
        catch (Exception ex) { Log.LogWarning("BetterAstralParty updates unavailable: " + ex); }
    }
}
