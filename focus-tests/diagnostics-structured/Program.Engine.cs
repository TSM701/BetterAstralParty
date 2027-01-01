using System.Text;
using System.Text.Json;
using BetterAstralParty.Diagnostics;

internal static partial class Program
{
    // Synthetic engine logs, crash folders, Windows events, other plugins and stage markers only.
    private static BundleResult CollectSources(Roots roots, DiagnosticSources sources) => DiagnosticBundle.Collect(roots.Game, roots.Local, roots.Fallback, roots.Unity, roots.Hub, roots.Hub2, "8.0", "1.4.0", null!, sources);
    private static string EventXml(string provider, int id, DateTime utc, params (string Name, string Value)[] data)
    {
        var body = new StringBuilder();
        foreach (var (name, value) in data) body.Append(name.Length == 0 ? "<Data>" : "<Data Name='" + name + "'>").Append(System.Net.WebUtility.HtmlEncode(value)).Append("</Data>");
        return "<Event xmlns='http://schemas.microsoft.com/win/2004/08/events/event'><System><Provider Name='" + provider + "'/><EventID Qualifiers='0'>" + id + "</EventID><TimeCreated SystemTime='" + utc.ToString("yyyy-MM-ddTHH:mm:ss.fffffff") + "Z'/></System><EventData>" + body + "</EventData></Event>";
    }
    private static void EngineSources()
    {
        var r = New("engine-sources");
        Put(Path.Combine(r.Game, "BepInEx/LogOutput.log"), string.Join("\n", new[] {
            "[Message:   BepInEx] BepInEx 6.0.0-be.788 - AstralParty_INT",
            "[Info   :   BepInEx] Loading [Better Astral Party 1.4.0]",
            "[Message:     Unity] chat FAKE_CHAT_LINE hello friend",
            "[Info   :     Unity] Welcome FakeWinUser, persona 트세FAKE, ally [U:1:123456789]",
            "[Error  :Il2CppInterop] System.NullReferenceException: Object reference not set at C:\\Users\\FAKE_PERSON\\Games\\Other.dll",
            "  at OtherMod.Patch.Postfix () [0x00000] in <00000000000000000000000000000000>:0",
            "[Info   :     Unity] FAKE_PLAIN_INFO",
            "  at Orphan.Frame () FAKE_ORPHAN_FRAME",
            "[Warning:  OtherMod] token=FAKE_TOKEN_VALUE",
            "[Error  :  OtherMod] Player 76561198000000001 FAKE_SUFFIX failed",
            "[Error  :  OtherMod] card=FAKE_CARD_PAYLOAD rejected",
            "[Warning:BetterAstralParty] [설정] 저장 실패, 저장될 때까지 다시 시도함 / Settings not saved, trying again: IOException",
            "[Warning:BetterAstralParty] [설정 보관] 복원 후 정리 실패: IOException 0x80070005",
            "[Warning:BetterAstralParty] [설정 보관] 복원 실패: IOException 0x80070020 rollback=0x80070050 cleanup=0x80070005",
        }) + "\n");
        Put(Path.Combine(r.Unity, "Player.log"), string.Join("\n", new[] {
            "Initialize engine version: 2022.3.0f1",
            "username=FAKE_USERNAME",
            "对局开始: RoomId-7654 RoomMapId-9 RoomPlayer：100000101,100000102, 100000103 ,100000104",
            "初始化玩家 FAKE_ALLY_NICK 玩家ID 100000105",
            "[Info] player id: 100000106 joined, {\"playerId\":100000107}, {\"playerId\":\"100000108\"}, player_id=100000109, round 1234",
            "Crash!!!",
            "SymInit: Symbol-SearchPath: 'C:\\Users\\FAKE_PERSON\\Game'",
            "0x00007FF6A1B2C3D4 (UnityPlayer) UnityMain",
            "========== END OF STACKTRACE ===========",
            "FAKE_AFTER_CRASH",
        }) + "\n");
        var crashes = Path.Combine(r.Root, "crashes");
        var folder = Path.Combine(crashes, "Crash_2026-10-18_101010123");
        Put(Path.Combine(folder, "error.log"), "AstralParty_INT.exe caused an Access Violation (0xc0000005)\nin module UnityPlayer.dll at 0033:7ffb1234.\nError occurred at 2026-10-18_101010.\nC:\\Users\\FAKE_PERSON\\Game\\AstralParty_INT.exe, run by FAKE_PERSON.\npassword=FAKE_CRASH_SECRET\n");
        Put(Path.Combine(folder, "crash.dmp"), "FORBIDDEN_DUMP_BYTES");
        Put(Path.Combine(folder, "Player.log"), "[Error  :  BepInEx] Plugin load failed\nFAKE_CRASH_PLAYER_INFO\n");
        Put(Path.Combine(crashes, "NotACrash", "error.log"), "FORBIDDEN_OTHER_FOLDER");
        var now = DateTime.UtcNow;
        var events = new List<string> {
            EventXml("Application Error", 1000, now.AddHours(-1), ("AppName", "AstralParty_INT.exe"), ("AppVersion", "2022.3.0.1"), ("AppTimeStamp", "6543210"), ("ModuleName", "GameAssembly.dll"), ("ModuleVersion", "0.0.0.0"), ("ModuleTimeStamp", "0"), ("ExceptionCode", "c0000005"), ("FaultingOffset", "0000000001234567"), ("ProcessId", "0x1a2b"), ("ProcessCreationTime", "0x01"), ("AppPath", "C:\\Users\\FAKE_PERSON\\steamapps\\common\\Astral Party\\AstralParty_INT.exe"), ("ModulePath", "E:\\SteamLibrary\\steamapps\\common\\Astral Party\\GameAssembly.dll"), ("IntegratorReportId", "FAKE_REPORT_ID")),
            EventXml("Application Error", 1000, now.AddHours(-2), ("AppName", "FAKE_OTHER_APP.exe"), ("AppVersion", "1.0.0.0")),
            EventXml("Application Error", 1000, now.AddDays(-9), ("AppName", "AstralParty_INT.exe"), ("AppVersion", "FAKE_OLD_EVENT")),
            EventXml("Application Hang", 1002, now.AddHours(-3), ("", "AstralParty_INT.exe"), ("", "2022.3.0.1")),
            EventXml(".NET Runtime", 1026, now.AddHours(-4), ("", "Application: AstralParty_INT.exe\nDescription: The process was terminated due to an unhandled exception.\nException Info: System.InvalidOperationException\n   at BetterAstralParty.Plugin.Load()\nC:\\Users\\FAKE_PERSON\\secret.txt")),
            "<Event><System><Provider Name='Application Error'/>FAKE_MALFORMED",
        };
        var runtime = Path.Combine(r.Root, "runtime");
        Put(Path.Combine(runtime, "stages-current.log"), "2026-10-18T10:00:00.0000000Z session=" + new string('a', 32) + " version=1.4.0 stage=PluginLoad outcome=Begin\n2026-10-18T10:00:01.0000000Z stage=HomeMenu outcome=Completed\n2026-10-18T10:00:02Z stage=Home FAKE_STAGE_TEXT\n");
        Put(Path.Combine(runtime, "safe-mode.state"), "failures=2\nmode=safe\nnote=FAKE STATE WITH SPACES\n");
        Put(Path.Combine(runtime, "launch-decision.state"), "time=2026-10-19T03:00:00Z\nactive=false\nroute=none\nrequest=request-stale\nnote=FAKE DECISION TEXT\n");
        Put(Path.Combine(runtime, "manual-install-notice.state"), "version=2027.1.0\nnote=FAKE NOTICE TEXT\n");
        Put(Path.Combine(runtime, "mod-launch.request"), "");
        Put(Path.Combine(runtime, "Logs", "current.log"), "2026-10-19T03:00:01Z | phase=3 from C:\\Users\\FAKE_PERSON\\x.log for FakeWinUser\n2026-10-19T03:00:02Z | card={FAKE_HAND_PREVIEW}\n");
        Put(Path.Combine(r.Game, "doorstop_config.ini"), "[General]\nenabled = true\ntarget_assembly = x\n[Il2Cpp]\nenabled = false\n");
        Put(Path.Combine(r.Game, "GameAssembly.dll"), "FORBIDDEN_GAME_ASSEMBLY");
        Put(Path.Combine(r.Game, "BepInEx/plugins/OtherMod/OtherMod.dll"), "FORBIDDEN_PLUGIN_CONTENT");
        Put(Path.Combine(r.Game, "BepInEx/patchers/Patcher.dll"), "FORBIDDEN_PATCHER_CONTENT");
        var sources = new DiagnosticSources { CrashRoot = crashes, WindowsEvents = () => events, RuntimeStateRoot = runtime, IdentityNames = new[] { "FakeWinUser", "트세FAKE", "ab" } };
        var i = Inspect(CollectSources(r, sources));
        var loader = i.Entries["logs/loader-log-output.log"];
        Check(loader.Contains("BepInEx 6.0.0-be.788") && loader.Contains("Loading [Better Astral Party 1.4.0]") && loader.Contains("System.NullReferenceException") && loader.Contains("at OtherMod.Patch.Postfix"), "loader start, error and stack lines kept");
        Check(loader.Contains("Settings not saved, trying again: IOException"), "a failed settings write reaches the ZIP with its cause");
        Check(loader.Contains("복원 후 정리 실패: IOException 0x80070005"), "post-restore cleanup warning reaches the ZIP with its code");
        Check(loader.Contains("복원 실패: IOException 0x80070020 rollback=0x80070050 cleanup=0x80070005"), "all recovery failure codes reach the ZIP");
        Check(loader.Contains("[path]/Other.dll") && !loader.Contains("FAKE_PERSON"), "engine paths reduced to code file names");
        Check(loader.Contains("FAKE_PLAIN_INFO") && loader.Contains("FAKE_ORPHAN_FRAME") && !loader.Contains("FAKE_CHAT_LINE"), "full engine text kept except chat/card payload lines");
        Check(!loader.Contains("FAKE_TOKEN_VALUE") && !loader.Contains("76561198000000001") && !loader.Contains("FAKE_CARD_PAYLOAD") && loader.Contains("[redacted]"), "secrets, Steam IDs and game payload redacted");
        Check(!i.All.Contains("FakeWinUser") && !i.All.Contains("트세FAKE") && !i.All.Contains("[U:1:123456789]") && loader.Contains("Welcome [name], persona [name]"), "Windows/Steam names and Steam ID3 redacted in free text");
        var loaderRow = FileRow(i, "loader/log-output");
        Check(Text(loaderRow, "contentKind") == "redacted-full-log" && loaderRow.GetProperty("redactedLines").GetInt32() >= 3, "engine log declares full redacted content");
        var player = i.Entries["logs/unity-player.log"];
        Check(player.Contains("Initialize engine version") && player.Contains("Crash!!!") && player.Contains("0x00007FF6A1B2C3D4 (UnityPlayer)") && player.Contains("FAKE_AFTER_CRASH") && !player.Contains("FAKE_USERNAME") && !player.Contains("FAKE_PERSON"), "Unity log kept in full and redacted");
        Check(player.Contains("RoomId-7654 RoomMapId-9 RoomPlayer:[redacted]") && player.Contains("round 1234") && !i.All.Contains("1000001") && !i.All.Contains("FAKE_ALLY_NICK"),
            "other players' account IDs and nicknames are masked and the match lines stay");
        var error = i.Entries["logs/crash-01-error.log"];
        Check(error.Contains("Access Violation (0xc0000005)") && error.Contains("UnityPlayer.dll") && !error.Contains("FAKE_PERSON") && !error.Contains("FAKE_CRASH_SECRET"), "crash error.log kept with paths and secrets redacted");
        Check(i.Entries["logs/crash-01-player.log"].Contains("Plugin load failed") && i.All.Contains("FAKE_CRASH_PLAYER_INFO"), "crash-time Player.log kept in full");
        var runtimeLog = i.Entries["logs/runtime-diagnostics-current.log"];
        Check(runtimeLog.Contains("phase=3") && !runtimeLog.Contains("FAKE_HAND_PREVIEW") && runtimeLog.Contains("[name]") && !runtimeLog.Contains("FAKE_PERSON"), "per-user BAP runtime log kept as redacted full text");
        var decision = i.Entries["logs/runtime-launch-decision-state.log"];
        Check(decision.Contains("active=false") && decision.Contains("request=request-stale") && !decision.Contains("FAKE"), "launch decision keeps fixed key-values only");
        var manual = i.Entries["logs/runtime-manual-install-notice-state.log"];
        Check(manual.Contains("version=2027.1.0") && !manual.Contains("FAKE"), "manual install notice record keeps its version line only");
        Check(Text(FileRow(i, "runtime/mod-launch-request"), "status") == "pending" && Text(FileRow(i, "loader/doorstop-enabled"), "status") == "enabled-true", "pending Mod request and loader switch observed");
        Check(Text(FileRow(i, "game/build/GameAssembly.dll"), "status") == "observed" && FileRow(i, "game/build/GameAssembly.dll").GetProperty("inputBytes").GetInt64() == 23 && !i.All.Contains("FORBIDDEN_GAME_ASSEMBLY") && FileRow(i, "game/build/steam-manifest").ValueKind == JsonValueKind.Object, "game build observed by size/time and Steam manifest");
        Check(Text(FileRow(i, "crash/01/dump"), "status") == "metadata-only" && FileRow(i, "crash/01/dump").GetProperty("inputBytes").GetInt64() == 20 && !i.All.Contains("FORBIDDEN_DUMP") && !i.All.Contains("FORBIDDEN_OTHER_FOLDER"), "dump size only and non-crash folders ignored");
        var eventLines = i.Entries["logs/windows-application-events.jsonl"].Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => JsonDocument.Parse(line).RootElement.Clone()).ToArray();
        Check(eventLines.Length == 3, "only recent game-process Windows events kept");
        var crash = eventLines.Single(e => Text(e, "provider") == "Application Error");
        Check(Text(crash, "module") == "GameAssembly.dll" && Text(crash, "exceptionCode") == "c0000005" && Text(crash, "faultOffset") == "0000000001234567" && Text(crash, "modulePathKind") == "game-folder" && Text(crash, "appVersion") == "2022.3.0.1", "Application Error typed fields");
        Check(Text(eventLines.Single(e => Text(e, "provider") == "Application Hang"), "module") == "n/a", "Application Hang uses ordered data");
        var runtimeText = Text(eventLines.Single(e => Text(e, "provider") == ".NET Runtime"), "text");
        Check(runtimeText.Contains("System.InvalidOperationException") && runtimeText.Contains("BetterAstralParty.Plugin.Load") && !runtimeText.Contains("FAKE_PERSON"), ".NET Runtime text sanitized");
        Check(!i.All.Contains("FAKE_OTHER_APP") && !i.All.Contains("FAKE_OLD_EVENT") && !i.All.Contains("FAKE_REPORT_ID") && !i.All.Contains("FAKE_MALFORMED"), "other apps, old, unrequested and malformed events excluded");
        var inventory = Document(i, "plugin-inventory.json");
        var paths = inventory.GetProperty("plugins").EnumerateArray().Select(p => Text(p, "path")).ToArray();
        Check(paths.Contains("plugins/OtherMod/OtherMod.dll") && paths.Contains("patchers/Patcher.dll") && inventory.GetProperty("plugins").EnumerateArray().All(p => Text(p, "sha256").Length == 64) && !i.All.Contains("FORBIDDEN_PLUGIN") && !i.All.Contains("FORBIDDEN_PATCHER"), "other plugins inventoried by name and hash only");
        var stages = i.Entries["logs/runtime-stages-current.log"];
        Check(stages.Contains("stage=PluginLoad outcome=Begin") && stages.Contains("stage=HomeMenu outcome=Completed") && !stages.Contains("FAKE_STAGE_TEXT"), "stage ladder keeps fixed tokens only");
        var state = i.Entries["logs/runtime-safe-mode-state.log"];
        Check(state.Contains("failures=2") && state.Contains("mode=safe") && !state.Contains("FAKE"), "safe-mode state keeps fixed key-values only");
        Check(i.Summary.GetProperty("privacy").GetProperty("memoryDumpsRead").ValueKind == JsonValueKind.False && Text(i.Summary.GetProperty("scope"), "engineLogs") == "redacted-full-head-and-tail", "summary declares the full redacted scope");

        var plain = New("engine-defaults"); Put(Path.Combine(plain.Unity, "Player.log"), "[Error  :  BepInEx] Plugin load failed\n");
        var defaults = Inspect(Collect(plain));
        Check(!defaults.Entries.ContainsKey("logs/windows-application-events.jsonl") && !defaults.Summary.GetProperty("files").EnumerateArray().Any(row => Text(row, "source").StartsWith("crash", StringComparison.Ordinal)), "machine-wide sources stay off unless a caller opts in");

        var big = New("engine-tail"); var log = Path.Combine(big.Game, "BepInEx/LogOutput.log");
        Put(log, "");
        using (var writer = new StreamWriter(log, false, new UTF8Encoding(false)))
        {
            writer.Write("[Error  :  OtherMod] FAKE_HEAD_ERROR_OUTSIDE_WINDOW\n");
            var filler = "[Info   :     Unity] filler line for the engine tail window\n";
            for (long written = 0; written < DiagnosticBundle.MaxEngineHeadBytes; written += filler.Length) writer.Write(filler);
            writer.Write("[Error  :  OtherMod] FAKE_MIDDLE_OMITTED\n");
            for (long written = 0; written < DiagnosticBundle.MaxEngineTailBytes + 1024; written += filler.Length) writer.Write(filler);
            writer.Write("[Error  :  OtherMod] Newest failure kept\n");
        }
        var tail = Inspect(Collect(big)); var tailText = tail.Entries["logs/loader-log-output.log"];
        Check(tailText.Contains("FAKE_HEAD_ERROR_OUTSIDE_WINDOW") && tailText.Contains("Newest failure kept") && tailText.Contains("bytes omitted") && !tail.All.Contains("FAKE_MIDDLE_OMITTED") && FileRow(tail, "loader/log-output").GetProperty("truncated").GetBoolean(), "oversized engine log keeps head and newest tail and marks the omitted middle");
    }
}
