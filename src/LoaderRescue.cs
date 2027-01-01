using System.Net.Http;
using System.Runtime.Loader;
using System.Security.Cryptography;
using BepInEx;
namespace BetterAstralParty;

// A game update can keep BepInEx from loading any plugin. BepInEx still runs the DLLs in BepInEx\patchers then, so a small one
// there (RescuePatcher.cs) starts this run of the mod: only its updates, as in safe mode (user-approved 2026-12-05).
public static class LoaderRescue
{
    private const string Name = "BetterAstralParty.Rescue.dll";
    // The BepInEx build that runs with a game the installed one cannot start. The release that needs it fills this in.
    private static readonly (string Version, string Url, string Sha256)? Fix = null;
    private static bool _offered;
    internal static bool Running { get; private set; }

    // The rescue DLL on every player's PC calls this by name: never rename or remove it.
    public static void Start()
    {
        if (!StartupGuard.TryClaimLaunch()) return;
        var vanilla = StartupGuard.ConsumeLaunchRequest(StartupGuard.VanillaRequestName);
        StartupGuard.ConsumeLaunchRequest(StartupGuard.LaunchRequestName);
        Running = vanilla != "request-fresh";
        StartupGuard.RecordLaunchDecision(Running, Running ? "rescue" : "vanilla", vanilla);
        if (!Running) return;
        StartupGuard.Begin(Plugin.Version, Paths.GameRootPath, null);
        new Plugin().Run();
    }

    // Puts the rescue DLL in place after a normal start. BepInEx stops the game at a patcher that .NET refuses to load, so the
    // file is loaded once under another name first. A loaded DLL can be renamed but not overwritten.
    internal static void Place()
    {
        try
        {
            using var stream = typeof(LoaderRescue).Assembly.GetManifestResourceStream(Name)!;
            var bytes = new BinaryReader(stream).ReadBytes((int)stream.Length);
            var target = Path.Combine(Paths.PatcherPluginPath, Name);
            if (File.Exists(target) && File.ReadAllBytes(target).AsSpan().SequenceEqual(bytes)) return;
            Directory.CreateDirectory(Paths.CachePath); Directory.CreateDirectory(Paths.PatcherPluginPath);
            var trial = Path.Combine(Paths.CachePath, "BetterAstralParty.Rescue.new");
            File.WriteAllBytes(trial, bytes);
            new AssemblyLoadContext("BAP rescue trial").LoadFromAssemblyPath(trial);
            if (File.Exists(target)) File.Move(target, Path.Combine(Paths.CachePath, "BetterAstralParty.Rescue.old"), true);
            File.Move(trial, target);
        }
        catch (Exception ex) { Plugin.Logger.LogWarning("Rescue part not placed: " + ex.GetType().Name); }
    }

    // Asks once in each start while BepInEx stays broken, and only when BetterAstralParty itself has no update waiting.
    internal static void Offer()
    {
        if (_offered || !Running || Fix is not { } fix || Plugin.Updates.Result.Status != ReleaseUpdateStatus.UpToDate || Plugin.Automatic.Status == AutomaticUpdateStatus.Committed
            || Paths.BepInExVersion >= SemanticVersioning.Version.Parse(fix.Version) || !File.Exists(Path.Combine(Paths.GameRootPath, "winhttp.dll"))) return;
        _offered = true;
        var accepted = SafeModeNotice.AskLoader(fix.Version);
        StartupGuard.Stage("LoaderQuestion", accepted ? "Accepted" : "Declined");
        if (!accepted) return;
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10), MaxResponseContentBufferSize = 256 << 20 };
            var zip = http.GetByteArrayAsync(fix.Url).GetAwaiter().GetResult();
            if (Convert.ToHexString(SHA256.HashData(zip)) != fix.Sha256) throw new InvalidDataException("BepInEx download hash");
            BepInEx.Bootstrap.TypeLoader.CecilResolver.Dispose(); // It keeps files open, which Windows then refuses to rename.
            LoaderSwap.Replace(Paths.GameRootPath, zip);
            StartupGuard.Stage("LoaderReplaced");
            SafeModeNotice.Tell(SafeModeNotice.LoaderReplaced);
        }
        catch (Exception ex)
        {
            Plugin.Logger.LogWarning("BepInEx not replaced: " + ex);
            StartupGuard.Stage("LoaderReplaced", "Failed");
            SafeModeNotice.Tell(SafeModeNotice.LoaderKept);
        }
    }
}
