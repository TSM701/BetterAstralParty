#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using BetterAstralParty.Updating;

namespace BetterAstralParty.Installation
{
    internal static class NativeInstall
    {
        private const string Configuration = "BepInEx/config/BepInEx.cfg";
        private const string LoaderConfiguration = "doorstop_config.ini";
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        private sealed class FilePlan
        {
            internal string Source = "", Relative = "";
            internal bool Shared;
        }
        // 1.3.x and earlier installations are not taken over from the first public version after 2026-12-15 (user-decided
        // 2026-10-21): installation and CheckOnly stop on their receipt and send the player to that package's own Uninstall.cmd.
        internal const string LegacyRefusal = "1.3.x 이하 설치는 이어받지 않습니다. 설치할 때 쓴 패키지의 Uninstall.cmd로 먼저 제거한 다음 다시 설치하세요. 예전 패키지는 Releases 페이지에 있습니다. / "
            + "A 1.3.x or earlier installation cannot be upgraded. Remove it with the Uninstall.cmd of the package that installed it, then install again. Earlier packages are on the Releases page.";
        private static void RefuseLegacy(NativeMaintenanceBundle bundle)
        {
            var bytes = bundle.ReadTarget(InstallReceipt.Path, 16384);
            if (bytes != null && LegacyReceipt.Is(bytes)) throw new InvalidOperationException(LegacyRefusal);
        }
        private static string Full(string root, string relative) { return WindowsPath.Absolute(root + "\\" + relative.Replace('/', '\\')); }
        private static void Stage(string phase, string outcome = "Begin") { try { SetupHost.RecordInstallerStage(phase, outcome); } catch { } }
        private static void Failure(string phase, Exception error) { try { SetupHost.RecordInstallerFailure(phase, error); } catch { } }
        private static void Consent(Func<string, string?> input, string prompt)
        {
            string? answer; try { answer = input(prompt); } catch (Exception error) { throw new InvalidOperationException("대화형 동의를 확인할 수 없습니다. / Your confirmation could not be read.", error); }
            if (answer != "y") throw new InvalidOperationException("취소했습니다. 기존 설치와 복구 기록을 보존합니다. / Cancelled. The installation and its recovery records are unchanged.");
        }
        private static void CheckCompatibility(NativeMaintenanceBundle bundle, Action<string> output, bool record = true)
        {
            var report = GameCompatibility.Check(bundle.GameRoot, bundle.Source.Full("artifacts/BetterAstralParty.compatibility.json"), bundle.Source.Full(".deps/bepinex"));
            foreach (var issue in report.Issues) output("호환성 참고 / Compatibility observation: " + issue);
            if (record && report.Error != null) Failure("BootstrapGate", report.Error);
            foreach (var warning in report.Warnings) output(warning);
        }
        // Installations add no Steam entry since 1.8.1-dev.1 (BAP runs on every launch, user-decided 2026-11-07) and, with the
        // 1.3.x takeover gone, never touch Steam; steamRoot, account and restartSteam stay in the signature for the callers.
        // hideConsole: -LoaderConsole Off/Keep; without it a BepInEx installed now starts with its log console off and an
        // existing configuration keeps its own choice (user-decided 2026-11-08). allowDowngrade: -AllowDowngrade lets this
        // package replace a newer one of its channel (InstallPolicy rule 4).
        internal static void Run(NativeMaintenanceBundle bundle, bool updateOnly, string? steamRoot, uint account, Func<string, string?> consent, Action<string> output, bool restartSteam = false, bool checkOnly = false, Action<string>? observation = null, bool? hideConsole = null, bool allowDowngrade = false)
        {
            if (updateOnly && (restartSteam || account != 0 || steamRoot != null)) throw new InvalidOperationException("UpdateOnly는 Steam을 변경할 수 없습니다. / UpdateOnly cannot change or restart Steam.");
            if (checkOnly) { Preview(bundle, updateOnly, steamRoot, account, consent, output, allowDowngrade); return; }
            NativeMaintenance.Transaction? transaction = null;
            NativeMaintenance.InstallLock? installLock = null;
            var rollback = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase); string[] targets = Array.Empty<string>();
            var stage = "Signed package validation"; var phase = "BootstrapGate";
            try {
                Stage(phase); bundle.AssertRoot(); SetupHost.ValidateWholeInputs(bundle.GameRoot, bundle.PackageRoot, bundle.Version);
                // A takeover an earlier package left half done is restored first, so the refusal leaves a whole old installation.
                if (!File.Exists(WindowsPath.ForIo(NativeMaintenance.JournalPath(bundle.GameRoot)))) RefuseLegacy(bundle);
                Stage(phase, "Completed");
                installLock = NativeMaintenance.AcquireInstallLock(bundle);
                stage = "Interrupted installation/removal recovery"; phase = "Recovery"; Stage(phase);
                if (File.Exists(WindowsPath.ForIo(NativeMaintenance.JournalPath(bundle.GameRoot)))) NativeMaintenance.RecoverPending(bundle, consent, output);
                RefuseLegacy(bundle);
                NativeSteamMaintenance.WaitGameClosed(bundle.GameRoot, consent, output);
                if (SetupHost.HasPendingUpdate(bundle.GameRoot)) {
                    output("중단된 자동 업데이트를 복구합니다. / Recovering an interrupted automatic update.");
                    output("자동 업데이트 복구 결과 / Update recovery result: " + SetupHost.RecoverPendingUpdate(bundle.GameRoot));
                }
                Stage(phase, "Completed");
                stage = "Compatibility validation"; phase = "BootstrapGate"; Stage(phase);
                CheckCompatibility(bundle, _ => { }); Stage(phase, "Completed");
                stage = "Completed removal / new installation generation validation"; phase = "Recovery"; Stage(phase);
                var generation = NativeReinstallGeneration.Review(bundle.GameRoot, bundle.PackageRoot, bundle.Version, bundle.ManifestHash, installLock.Root);
                if (generation != null) {
                    if (updateOnly) throw new InvalidOperationException("Clean reinstall requires normal installation, not UpdateOnly.");
                    output("완전 제거 상태를 확인했습니다. 이전 업데이트 이력을 보존하고 새로 설치합니다. / The mod was completely removed before; keeping its update history and starting a new installation: " + generation.Version + " -> " + bundle.Version);
                    Consent(consent, "새 설치를 진행할까요? / Start a new installation? [y/N]");
                    NativeReinstallGeneration.Retire(generation, bundle.GameRoot, bundle.PackageRoot, bundle.Version, bundle.ManifestHash, installLock.Root, installLock.File);
                }
                Stage(phase, "Completed");
                stage = "Installed version / ownership validation"; phase = "DescriptorVerification"; Stage(phase);
                Transition(bundle, allowDowngrade);
                var downgrade = bundle.Mode == "Downgrade";
                if (downgrade) output("설치된 버전보다 낮은 버전으로 되돌립니다. / Going back to a version older than the installed one (-AllowDowngrade).");
                Stage(phase, "Completed");
                stage = "Compatibility validation"; phase = "BootstrapGate"; Stage(phase);
                CheckCompatibility(bundle, output); Stage(phase, "Completed");
                stage = "Package file / shared loader validation"; Stage(phase);
                var files = OwnedPlan(); var shared = new Dictionary<string, string?>(StringComparer.Ordinal);
                var loaderState = SharedLoaderState(bundle, output, out var foreignLoader);
                var freshLoader = loaderState == LoaderState.Fresh; var repairLoader = loaderState == LoaderState.Incomplete;
                var loader = freshLoader ? null : ReadExistingLoader(bundle, output);
                if (freshLoader || repairLoader) files.AddRange(SharedLoaderPlan(bundle, shared, repairLoader));
                var oldReceiptBytes = bundle.ReadTarget(InstallReceipt.Path, 16384);
                var oldReceipt = oldReceiptBytes == null ? null : InstallReceipt.Parse(oldReceiptBytes);
                if (updateOnly && (oldReceipt == null || bundle.TargetHash(UpdateTrust.PluginPath) == null)) throw new InvalidOperationException("먼저 일반 설치를 실행하세요. / UpdateOnly needs an existing installation. Run a normal installation first.");
                var loaderBefore = LoaderBaseline(oldReceipt, loader, freshLoader, bundle.TargetHash(UpdateTrust.PluginPath) == null);
                var prepared = SetupHost.PrepareWholeReceipt(bundle.GameRoot, bundle.PackageRoot, bundle.Version, loaderBefore.HasValue ? loaderBefore.Value ? "true" : "false" : "null", downgrade);
                var water = SetupHost.PrepareHighWater(bundle.GameRoot, bundle.PackageRoot, bundle.Version, downgrade);
                // A filled-in loader gets a new one's configuration (UnityLogListening off); its log window goes off as a new
                // one's does only when it had no configuration left, which then decides as before.
                var (configBefore, configAfter, consoleOff) = PlanConfiguration(bundle, freshLoader || repairLoader,
                    hideConsole ?? (freshLoader || repairLoader && bundle.ReadTarget(Configuration) == null), output);
                var extra = new List<string> { InstallReceipt.Path };
                if (configAfter != null) extra.Add(Configuration);
                if (water != null) extra.Add(UpdateTransaction.HighWaterPath);
                targets = files.Select(file => Full(bundle.GameRoot, file.Relative)).Concat(extra.Select(path => Full(bundle.GameRoot, path))).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToArray();
                long installBytes = 0; foreach (var file in files) installBytes = checked(installBytes + bundle.Bytes(file.Source, 64 * 1048576).Length);
                stage = "Maintenance path planning / write permission preflight";
                foreach (var target in targets) NativeMaintenance.AssertTarget(bundle.GameRoot, target);
                NativeMaintenance.TestWritable(targets);
                if (bundle.TargetHash(UpdateTrust.PluginPath) != null) output("기존 설치: 사용자 설정을 유지하고 변경 대상 파일을 백업합니다. / Existing installation: settings preserved; target files backed up.");
                Stage(phase, "Completed"); stage = "Game closed check"; phase = "WaitForExit"; Stage(phase);
                NativeSteamMaintenance.AssertGameStopped(bundle.GameRoot);
                Stage(phase, "Completed"); phase = "Apply"; Stage(phase);
                stage = "Previous installation backup"; bundle.AssertUnchanged(); AssertSharedUnchanged(bundle, shared);
                using (SetupHost.GuardMaintenance(bundle.GameRoot)) {
                    transaction = NativeMaintenance.StartTransaction(bundle, targets, installBytes);
                    stage = "Loader / mod copy";
                    foreach (var file in files) {
                        var bytes = bundle.Bytes(file.Source, 64 * 1048576); var target = Full(bundle.GameRoot, file.Relative);
                        var original = transaction.Entries.Single(entry => entry.Target.Equals(target, StringComparison.OrdinalIgnoreCase));
                        if (file.Shared && original.Existed) throw new InvalidOperationException("Shared loader destination appeared after preflight; preserved.");
                        WriteTarget(bundle, file.Relative, bytes, original.Hash, !original.Existed, rollback);
                    }
                    Stage(phase, "Completed"); phase = "Configuration"; Stage(phase); stage = "Loader configuration";
                    if (configAfter != null && (configBefore == null || !configAfter.SequenceEqual(configBefore))) {
                        var entry = Entry(transaction, bundle, Configuration);
                        if (bundle.TargetHash(Configuration) != (configBefore == null ? null : UpdateTrust.Hash(configBefore))) throw new InvalidDataException("Loader configuration changed after preflight; original bytes retained.");
                        WriteTarget(bundle, Configuration, configAfter, entry.Hash, !entry.Existed, rollback);
                    }
                    foreach (var file in bundle.Expected) if (bundle.TargetHash(file.Key) != file.Value) throw new InvalidDataException("Installed payload differs from the verified bundle: " + file.Key);
                    var receipt = Entry(transaction, bundle, InstallReceipt.Path);
                    WriteTarget(bundle, InstallReceipt.Path, Utf8.GetBytes(prepared), receipt.Hash, !receipt.Existed, rollback);
                    if (water != null) { var entry = Entry(transaction, bundle, UpdateTransaction.HighWaterPath); WriteTarget(bundle, UpdateTransaction.HighWaterPath, water, entry.Hash, !entry.Existed, rollback); }
                    Stage(phase, "Completed"); phase = "Apply"; Stage(phase); stage = "Installation commit";
                    NativeMaintenance.CompleteTransaction(bundle, transaction, targets); transaction = null; Stage(phase, "Completed");
                    UpdateFaults.RemoveArchived(bundle.GameRoot, output);
                    ReinstallHistory.Move(bundle.GameRoot, output);
                }
                if (consoleOff) output("게임을 켤 때 뜨는 BepInEx 로그 창을 껐습니다. / The BepInEx log window no longer appears when the game starts.");
                output(loaderState == LoaderState.Unusable
                    ? (updateOnly ? "기존 설치본 업데이트 완료. " : "적용 완료! ") + "다만 공용 로더(BepInEx)가 일부 지워졌고 남은 파일(" + foreignLoader + ")이 이 패키지와 달라 채우지 않았으므로, 이대로는 모드가 켜지지 않습니다. 게임 폴더의 winhttp.dll, .doorstop_version, dotnet 폴더와 BepInEx\\core 폴더를 지운 뒤 다시 설치하세요. / "
                        + (updateOnly ? "Updated existing installation. " : "Installed. ") + "However, the shared loader (BepInEx) is missing files, and its remaining file " + foreignLoader + " differs from this package, so the missing files were not added and mods will not start. Delete winhttp.dll, .doorstop_version, the dotnet folder and BepInEx\\core in the game folder, then install again."
                    : updateOnly ? "기존 설치본 업데이트 완료. / Updated existing installation."
                    // An existing loader switched off starts no mods from Steam; Mod.cmd passes the loader switch as launch arguments.
                    : !freshLoader && LoaderEnabled(loader) == false ? "적용 완료! 공용 로더가 꺼져 있어 Steam에서 그냥 실행하면 모드가 켜지지 않습니다. 게임 폴더의 BetterAstralParty-Mod.cmd로 실행하고 Steam의 실행 옵션 확인 창에서 허용하세요. / Installed. The shared loader is off, so a normal Steam launch starts no mods; run BetterAstralParty-Mod.cmd in the game folder and allow Steam's launch options prompt."
                    : "적용 완료! Steam에서 Astral Party를 실행하면 BetterAstralParty가 켜집니다. 모드 없이 실행하려면 게임 폴더의 AstralParty-Vanilla.cmd를 실행하세요. / Installed. Start Astral Party from Steam to play with BetterAstralParty, or run AstralParty-Vanilla.cmd in the game folder to play without it.");
            } catch (Exception error) {
                if (transaction != null) {
                    try { Stage("Rollback"); NativeMaintenance.RestoreTransaction(bundle, transaction, targets, rollback); transaction = null; Stage("Rollback", "Completed"); }
                    catch (Exception restore) { error.Data["BapRollbackFailure"] = restore; Failure("Rollback", restore); try { output("복구가 끝나지 않았습니다. 게임을 닫고 현재 묶음·journal·백업을 보관하세요. / Recovery did not finish. Close the game and keep this package, the journal and the backups. reason=" + restore.GetType().Name); } catch { } }
                }
                error.Data["BapInstallStage"] = stage; Failure(phase, error); throw;
            } finally { installLock?.Dispose(); }
        }
        private static NativeMaintenance.Entry Entry(NativeMaintenance.Transaction transaction, NativeMaintenanceBundle bundle, string relative)
        { return transaction.Entries.Single(row => row.Target.Equals(Full(bundle.GameRoot, relative), StringComparison.OrdinalIgnoreCase)); }
        private static void Preview(NativeMaintenanceBundle bundle, bool updateOnly, string? steamRoot, uint account, Func<string, string?> consent, Action<string> output, bool allowDowngrade)
        {
            bundle.AssertRoot(); SetupHost.ValidateWholeInputs(bundle.GameRoot, bundle.PackageRoot, bundle.Version);
            if (!NativeMaintenance.RecoverPending(bundle, consent, output, true)) return;
            RefuseLegacy(bundle);
            if (SetupHost.HasPendingUpdate(bundle.GameRoot)) output("CheckOnly: an interrupted automatic update will be recovered first. / 중단된 자동 업데이트를 먼저 복구합니다.");
            CheckCompatibility(bundle, output, false);
            var generation = NativeReinstallGeneration.Review(bundle.GameRoot, bundle.PackageRoot, bundle.Version, bundle.ManifestHash, NativeMaintenance.JournalRoot(bundle.GameRoot));
            if (generation != null) {
                if (updateOnly) throw new InvalidOperationException("Clean reinstall requires normal installation, not UpdateOnly.");
                output("CheckOnly: verified complete removal; new generation requires confirmation. / 완전 제거 확인: 새 설치 전에 동의가 필요합니다.");
            } else {
                Transition(bundle, allowDowngrade);
                // Read-only: the same receipt/channel validation the real installation runs, so CheckOnly reports its refusal.
                SetupHost.PrepareWholeReceipt(bundle.GameRoot, bundle.PackageRoot, bundle.Version, "null", bundle.Mode == "Downgrade");
            }
            var loaderState = SharedLoaderState(bundle, output, out _);
            if (updateOnly && (bundle.ReadTarget(InstallReceipt.Path, 16384) == null || bundle.TargetHash(UpdateTrust.PluginPath) == null)) throw new InvalidOperationException("UpdateOnly requires an existing installation.");
            if (loaderState == LoaderState.Fresh || loaderState == LoaderState.Incomplete) SharedLoaderPlan(bundle, new Dictionary<string, string?>(StringComparer.Ordinal), loaderState == LoaderState.Incomplete);
            var archived = UpdateFaults.RemovableArchived(bundle.GameRoot);
            if (archived != 0) output("CheckOnly: 끝난 업데이트 기록 " + archived + "개를 설치 후 정리합니다. / " + archived + " finished update records will be removed after installation.");
            var history = ReinstallHistory.Move(bundle.GameRoot, null, false);
            if (history != 0) output("CheckOnly: 이전 재설치 기록 " + history + "개를 설치 후 BetterAstralParty.Update\\history로 옮깁니다. / " + history + " earlier reinstall records will move to BetterAstralParty.Update\\history after installation.");
            // The install window reads loaderConsole= to offer turning BepInEx's log window off.
            string console;
            if (loaderState == LoaderState.Fresh) console = "fresh";
            else try {
                var configuration = bundle.ReadTarget(Configuration); var state = ConsoleEnabled(configuration);
                console = loaderState == LoaderState.Incomplete && configuration == null ? "fresh" : state == true ? "on" : state == false ? "off" : "unknown";
            }
                catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is System.Security.SecurityException || error is ApplySafetyException) { console = "unknown"; }
            output(console == "fresh" ? "CheckOnly: 새로 설치하는 BepInEx의 로그 창은 꺼 둡니다. / CheckOnly: loaderConsole=fresh; the new BepInEx log window starts off."
                : console == "on" ? "CheckOnly: 게임을 켤 때 BepInEx 로그 창이 뜹니다. -LoaderConsole Off로 끌 수 있습니다. / CheckOnly: loaderConsole=on; -LoaderConsole Off turns the BepInEx log window off."
                : "CheckOnly: BepInEx 로그 창 설정은 그대로 둡니다. / CheckOnly: loaderConsole=" + console + ".");
            output("CheckOnly: installation validation complete. / 설치 사전 검사가 완료되었습니다.");
        }
        private static List<FilePlan> OwnedPlan()
        {
            var order = new[] { UpdateTrust.PluginPath, "BetterAstralParty.compatibility.json", "BetterAstralParty-Mod.cmd", "AstralParty-Vanilla.cmd" };
            return order.Select(relative => new FilePlan { Relative = relative, Source = NativeMaintenanceBundle.OwnedSources[relative] }).ToList();
        }
        // Unusable: incomplete, with another loader's files left, which this package never mixes with its own.
        internal enum LoaderState { Fresh, Existing, Incomplete, Unusable }
        // Files every BepInEx 6 IL2CPP loader needs to start, checked where the package ships them. Leftovers of a removed
        // BepInEx (a 2026-11-12 report: doorstop_config.ini kept, BepInEx.Core.dll gone, no BepInEx log ever written)
        // counted as an existing loader, so installation succeeded and the game started without any mod.
        private static readonly string[] LoaderEntryFiles = { LoaderConfiguration, "winhttp.dll", "BepInEx/core/BepInEx.Unity.IL2CPP.dll", "BepInEx/core/BepInEx.Core.dll", "dotnet/coreclr.dll" };
        // An incomplete loader keeps the settings it still has; only missing package files are added.
        private static readonly string[] LoaderSettings = { LoaderConfiguration, ".doorstop_version", Configuration };
        private static LoaderState SharedLoaderState(NativeMaintenanceBundle bundle, Action<string> output, out string? foreign)
        {
            var found = false; foreign = null;
            foreach (var relative in new[] { LoaderConfiguration, "winhttp.dll", ".doorstop_version", "BepInEx/core", "dotnet", Configuration }) {
                try { File.GetAttributes(WindowsPath.ForIo(Full(bundle.GameRoot, relative))); found = true; break; }
                catch (FileNotFoundException) { } catch (DirectoryNotFoundException) { }
                catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is System.Security.SecurityException) {
                    output("공용 로더 확인 불가: 기존 파일을 변경하지 않습니다. / Shared loader observation unavailable; existing files are preserved."); Failure("BootstrapGate", error); return LoaderState.Existing;
                }
            }
            if (!found) return LoaderState.Fresh;
            bool Present(string relative) => File.Exists(WindowsPath.ForIo(Full(bundle.GameRoot, relative)));
            var missing = LoaderEntryFiles.Where(relative => bundle.Hashes.ContainsKey(".deps/bepinex/" + relative)
                && !(relative == "winhttp.dll" ? DoorstopProxies.Any(Present) : Present(relative))).ToArray();
            if (missing.Length == 0) { output("기존 공용 로더와 설정을 유지합니다. / Existing shared loader and settings are preserved."); return LoaderState.Existing; }
            try { foreign = ForeignLoaderFile(bundle); }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is System.Security.SecurityException || error is ApplySafetyException) {
                output("공용 로더 확인 불가: 기존 파일을 변경하지 않습니다. / Shared loader observation unavailable; existing files are preserved."); Failure("BootstrapGate", error); return LoaderState.Existing;
            }
            if (foreign != null) {
                output("공용 로더(BepInEx) 파일이 일부 없어 게임이 모드 없이 시작되는 상태입니다. 남은 파일(" + foreign + ")이 이 패키지와 달라 채우지 않고 그대로 둡니다. / The shared loader (BepInEx) is missing files, so the game starts without mods; its remaining file "
                    + foreign + " differs from this package, so nothing is added and the loader is left as it is. missing=" + string.Join(", ", missing));
                return LoaderState.Unusable;
            }
            output("공용 로더(BepInEx) 파일이 일부 없어 게임이 모드 없이 시작되는 상태입니다. 빠진 파일을 채우고 남은 설정은 유지합니다. / The shared loader (BepInEx) is missing files, so the game starts without mods; the missing files are added and its remaining settings kept: "
                + string.Join(", ", missing));
            return LoaderState.Incomplete;
        }
        // A loader file left in place that this package does not ship as it is: a binary with other bytes, a file in BepInEx\core
        // or dotnet the package does not have, or a doorstop proxy it does not ship.
        private static string? ForeignLoaderFile(NativeMaintenanceBundle bundle)
        {
            foreach (var source in bundle.Hashes.Keys.Where(path => path.StartsWith(".deps/bepinex/", StringComparison.Ordinal)).OrderBy(path => path, StringComparer.Ordinal)) {
                var relative = source.Substring(".deps/bepinex/".Length);
                if (NativeMaintenanceFiles.IsDocumentation(source) || LoaderSettings.Contains(relative, StringComparer.OrdinalIgnoreCase)) continue;
                var current = bundle.TargetHash(relative);
                if (current != null && current != bundle.Hashes[source]) return relative;
            }
            foreach (var folder in new[] { "BepInEx/core", "dotnet" }) {
                var full = WindowsPath.ForIo(Full(bundle.GameRoot, folder));
                if (!Directory.Exists(full)) continue;
                foreach (var path in Directory.GetFiles(full, "*", SearchOption.AllDirectories)) {
                    var relative = folder + "/" + path.Substring(full.Length).TrimStart('\\').Replace('\\', '/');
                    if (!bundle.Hashes.ContainsKey(".deps/bepinex/" + relative)) return relative;
                }
            }
            return DoorstopProxies.FirstOrDefault(name => !bundle.Hashes.ContainsKey(".deps/bepinex/" + name) && File.Exists(WindowsPath.ForIo(Full(bundle.GameRoot, name))));
        }
        // Doorstop also starts the loader under these proxy names (the game ships none of them), so a renamed one is no missing
        // winhttp.dll, and filling in winhttp.dll beside it would start a second proxy.
        private static readonly string[] DoorstopProxies = { "winhttp.dll", "version.dll", "winmm.dll" };
        private static byte[]? ReadExistingLoader(NativeMaintenanceBundle bundle, Action<string> output)
        {
            try { return bundle.ReadTarget(LoaderConfiguration); }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is System.Security.SecurityException || error is ApplySafetyException) {
                output("공용 로더 설정을 읽지 못해 원래 상태를 기록하지 않습니다. / Shared loader baseline unavailable; existing configuration is untouched."); Failure("BootstrapGate", error); return null;
            }
        }
        private static List<FilePlan> SharedLoaderPlan(NativeMaintenanceBundle bundle, Dictionary<string, string?> observed, bool repair = false)
        {
            var result = new List<FilePlan>();
            foreach (var source in bundle.Hashes.Keys.Where(path => path.StartsWith(".deps/bepinex/", StringComparison.Ordinal)).OrderBy(path => path, StringComparer.Ordinal)) {
                if (NativeMaintenanceFiles.IsDocumentation(source)) continue;
                if (!source.StartsWith(".deps/bepinex/", StringComparison.Ordinal) || !bundle.Hashes.TryGetValue(source, out var expected)) throw new InvalidDataException("Unlisted shared loader component rejected.");
                if (UpdateTrust.Hash(bundle.Bytes(source, 64 * 1048576)) != expected) throw new InvalidDataException("Shared loader source changed.");
                var relative = source.Substring(".deps/bepinex/".Length); NativeMaintenance.AssertTarget(bundle.GameRoot, Full(bundle.GameRoot, relative));
                var current = bundle.TargetHash(relative);
                if (current != null && current != expected) {
                    if (repair && LoaderSettings.Contains(relative, StringComparer.OrdinalIgnoreCase)) continue;
                    // Another BepInEx version's files are never mixed with this package's.
                    throw new InvalidDataException(repair
                        ? "공용 로더(BepInEx)가 일부 빠져 있고 남은 파일(" + relative + ")은 이 패키지와 다른 버전이라 채우지 않습니다. 게임 폴더의 winhttp.dll, .doorstop_version, dotnet 폴더와 BepInEx\\core 폴더를 지운 뒤 다시 설치하세요. / The shared loader (BepInEx) is incomplete and its remaining file " + relative + " is from another version, so the missing files are not added. Delete winhttp.dll, .doorstop_version, the dotnet folder and BepInEx\\core in the game folder, then install again."
                        : "Existing shared loader component differs; preserved for review: " + relative);
                }
                observed.Add(relative, current); if (current == null) result.Add(new FilePlan { Source = source, Relative = relative, Shared = true });
            }
            return result;
        }
        private static void AssertSharedUnchanged(NativeMaintenanceBundle bundle, Dictionary<string, string?> observed)
        { foreach (var file in observed) if (bundle.TargetHash(file.Key) != file.Value) throw new InvalidDataException("Shared loader destination changed after preflight; preserved."); }
        internal static bool? LoaderBaseline(InstallReceipt? oldReceipt, byte[]? loader, bool freshLoader, bool pluginAbsent)
        {
            if (oldReceipt != null) return oldReceipt.LoaderBefore;
            if (!pluginAbsent) return null; if (freshLoader) return false;
            return LoaderEnabled(loader);
        }
        // The shared loader's single enabled value, or null when absent or ambiguous.
        internal static bool? LoaderEnabled(byte[]? loader)
        {
            if (loader == null) return null;
            var enabled = Regex.Matches(Decode(loader), @"(?m)^enabled\s*=\s*(true|false)\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            return enabled.Count == 1 ? (bool?)string.Equals(enabled[0].Groups[1].Value, "true", StringComparison.OrdinalIgnoreCase) : null;
        }
        private static string Decode(byte[] bytes) { Encoding encoding; return Decode(bytes, out encoding); }
        private static string Decode(byte[] bytes, out Encoding encoding)
        {
            using (var stream = new MemoryStream(bytes, false)) using (var reader = new StreamReader(stream, Utf8, true)) {
                try { var text = reader.ReadToEnd(); encoding = reader.CurrentEncoding; return text; }
                catch (DecoderFallbackException) { encoding = Encoding.GetEncoding(28591); return encoding.GetString(bytes); }
            }
        }
        // BepInEx.cfg before and after: a BepInEx installed now gets UnityLogListening off, and the log console goes off when
        // asked and still on. An existing configuration that cannot be read or edited losslessly keeps its bytes.
        private static (byte[]? Before, byte[]? After, bool ConsoleOff) PlanConfiguration(NativeMaintenanceBundle bundle, bool freshLoader, bool hideConsole, Action<string> output)
        {
            byte[]? before = null;
            if (freshLoader || hideConsole)
                try { before = bundle.ReadTarget(Configuration); }
                catch (Exception error) when (!freshLoader && (error is IOException || error is UnauthorizedAccessException || error is System.Security.SecurityException || error is ApplySafetyException)) {
                    output("BepInEx 설정을 읽지 못해 로그 창 설정은 바꾸지 않습니다. / BepInEx configuration unreadable; the log window setting is left unchanged.");
                    return (null, null, false);
                }
            var after = freshLoader ? DisableUnityListening(before) : null;
            if (!hideConsole) return (before, after, false);
            var state = ConsoleEnabled(before);
            if (state == null) output("BepInEx 로그 창 설정이 여러 줄이라 바꾸지 않습니다. / The BepInEx log window setting is ambiguous; left unchanged.");
            if (state != true) return (before, after, false);
            try { return (before, DisableConsole(after ?? before), true); }
            catch (InvalidDataException) {
                output("BepInEx 설정의 인코딩을 그대로 지킬 수 없어 로그 창 설정은 바꾸지 않습니다. / BepInEx configuration encoding not lossless; the log window setting is left unchanged.");
                return (before, after, false);
            }
        }
        // BepInEx's [Logging.Console] Enabled: true when absent (BepInEx's own default shows the console), null when ambiguous.
        internal static bool? ConsoleEnabled(byte[]? bytes)
        {
            if (bytes == null) return true;
            var text = Decode(bytes); var section = ConsoleSection(text);
            if (section == null) return true;
            var lines = ConsoleLine.Matches(text.Substring(section.Value.Start, section.Value.Length));
            return lines.Count == 0 ? true : lines.Count == 1 ? string.Equals(lines[0].Groups[2].Value, "true", StringComparison.OrdinalIgnoreCase) : (bool?)null;
        }
        private static readonly Regex ConsoleLine = new Regex(@"(?m)^([ \t]*Enabled[ \t]*=[ \t]*)(true|false)([ \t]*)(?=\r?$)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        // The [Logging.Console] body: from the line after its header to the next section header.
        private static (int Start, int Length)? ConsoleSection(string text)
        {
            var header = Regex.Match(text, @"(?m)^[ \t]*\[Logging\.Console\][ \t]*\r?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            if (!header.Success) return null;
            var end = header.Index + header.Length; var start = end < text.Length && text[end] == '\n' ? end + 1 : end;
            var next = Regex.Match(text.Substring(start), @"(?m)^[ \t]*\[", RegexOptions.CultureInvariant);
            return (start, next.Success ? next.Index : text.Length - start);
        }
        // Turns the log console off through that one Enabled line, keeping every other byte as DisableUnityListening does.
        internal static byte[] DisableConsole(byte[]? bytes)
        {
            if (bytes == null) return Utf8.GetBytes("[Logging.Console]\r\nEnabled = false\r\n");
            Encoding encoding; var content = Decode(bytes, out encoding);
            var newline = content.Contains("\r\n") || !content.Contains("\n") ? "\r\n" : "\n";
            var section = ConsoleSection(content); string updated;
            if (section == null) updated = content + (content.Length == 0 || content.EndsWith("\n", StringComparison.Ordinal) ? "" : newline) + "[Logging.Console]" + newline + "Enabled = false" + newline;
            else {
                var lines = ConsoleLine.Matches(content.Substring(section.Value.Start, section.Value.Length));
                if (lines.Count > 1) throw new InvalidDataException("BepInEx log console setting is ambiguous; original bytes retained.");
                if (lines.Count == 1) {
                    var at = section.Value.Start + lines[0].Index;
                    updated = content.Substring(0, at) + lines[0].Groups[1].Value + "false" + lines[0].Groups[3].Value + content.Substring(at + lines[0].Length);
                } else {
                    var start = section.Value.Start;
                    updated = content.Substring(0, start) + (start == content.Length && !content.EndsWith("\n", StringComparison.Ordinal) ? newline : "") + "Enabled = false" + newline + content.Substring(start);
                }
            }
            if (updated == content) return bytes;
            var preamble = encoding.GetPreamble(); var prefix = preamble.Length != 0 && bytes.Take(preamble.Length).SequenceEqual(preamble) ? preamble : Array.Empty<byte>();
            if (!prefix.Concat(encoding.GetBytes(content)).SequenceEqual(bytes)) throw new InvalidDataException("Loader logging configuration encoding is not lossless; original bytes retained.");
            return prefix.Concat(encoding.GetBytes(updated)).ToArray();
        }
        internal static byte[] DisableUnityListening(byte[]? bytes)
        {
            if (bytes == null) return Utf8.GetBytes("[Logging]\r\nUnityLogListening = false\r\n");
            Encoding encoding; var content = Decode(bytes, out encoding);
            // BepInEx's existing workaround avoids Unity IL2CPP type-hook false positives.
            var updated = Regex.Replace(content, @"(?m)^([ \t]*UnityLogListening[ \t]*=[ \t]*)true([ \t]*)(?=\r?$)", "${1}false${2}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            if (updated == content) return bytes;
            var preamble = encoding.GetPreamble(); var prefix = preamble.Length != 0 && bytes.Take(preamble.Length).SequenceEqual(preamble) ? preamble : Array.Empty<byte>();
            if (!prefix.Concat(encoding.GetBytes(content)).SequenceEqual(bytes)) throw new InvalidDataException("Loader logging configuration encoding is not lossless; original bytes retained.");
            return prefix.Concat(encoding.GetBytes(updated)).ToArray();
        }
        private static void WriteTarget(NativeMaintenanceBundle bundle, string relative, byte[] bytes, string? previous, bool create, Dictionary<string, string?> rollback)
        {
            using (var game = new WindowsFileFence(bundle.GameRoot)) {
                if (game.RootIdentity.Text != bundle.RootIdentity) throw new InvalidDataException("Installation root changed.");
                var slash = relative.LastIndexOf('/'); if (slash >= 0) game.EnsureDirectory(relative.Substring(0, slash));
                using (var target = game.OpenFile(relative, true, create)) {
                    if (!create && target.Hash() != previous) throw new InvalidDataException("Installation target changed since backup: " + relative);
                    var full = game.Full(relative); rollback[full] = UpdateTrust.Hash(bytes);
                    try { target.Stream.Position = 0; target.Stream.Write(bytes, 0, bytes.Length); target.Stream.SetLength(bytes.Length); target.Flush(); if (target.Hash() != rollback[full]) throw new InvalidDataException("Copied file verification failed: " + relative); }
                    catch { try { rollback[full] = target.Hash(); } catch { } throw; }
                }
            }
        }
        private static void Transition(NativeMaintenanceBundle bundle, bool allowDowngrade)
        {
            bundle.AssertRoot();
            var state = SetupHost.ReadInstallerState(bundle.GameRoot);
            var match = Regex.Match(state, @"\ABetterAstralParty.InstallerState/v1\nroot=([A-F0-9]{8}:[A-F0-9]{16})\nversion=([^\r\n]*)\nwater-sha=([A-F0-9]{64})?\n\z");
            if (!match.Success || match.Groups[1].Value != bundle.RootIdentity || state.Length > 320) throw new InvalidDataException("Invalid installer state response.");
            var observed = bundle.Expected.Keys.Concat(new[] { InstallReceipt.Path, UpdateTransaction.HighWaterPath }).ToDictionary(path => path, bundle.TargetHash, StringComparer.Ordinal);
            if (observed[UpdateTransaction.HighWaterPath] != (match.Groups[3].Success ? match.Groups[3].Value : null)) throw new InvalidDataException("High-water changed during preflight.");
            var receiptBytes = bundle.ReadTarget(InstallReceipt.Path, 16384);
            if (receiptBytes == null) {
                if (bundle.Expected.Keys.Any(path => observed[path] != null) || observed[UpdateTransaction.HighWaterPath] != null)
                    throw new InvalidDataException("설치 기록 없이 모드 파일이 남아 있습니다. Force-Uninstall.cmd로 정리한 뒤 다시 설치하세요. / Mod files exist without an install receipt; run Force-Uninstall.cmd, then install again.");
                bundle.Mode = "FirstInstall"; bundle.Observed = observed; return;
            }
            var receipt = InstallReceipt.Parse(receiptBytes);
            var plugin = bundle.ReadTarget(UpdateTrust.PluginPath) ?? throw new InvalidDataException("설치된 플러그인이 없습니다. Force-Uninstall.cmd로 정리한 뒤 다시 설치하세요. / Installed plugin missing; run Force-Uninstall.cmd, then install again.");
            var current = InstalledPluginMetadata.ReadMaintenance(plugin).Version;
            var high = match.Groups[2].Value;
            bundle.Mode = TransitionMode(bundle.Version, current, high.Length == 0 ? null : high, receipt.Files, bundle.Expected, observed, allowDowngrade);
            bundle.Observed = observed;
        }
        internal static string TransitionMode(string incoming, string current, string? highest, IDictionary<string, string> previous, IDictionary<string, string> expected, IDictionary<string, string?> observed, bool allowDowngrade = false)
        {
            var next = UpdateVersion.Parse(incoming); var installed = UpdateVersion.Parse(current); var floor = installed;
            if (highest != null) { var high = UpdateVersion.Parse(highest); if (high.CompareTo(floor) > 0) floor = high; }
            if (previous.Any(file => observed[file.Key] != null && observed[file.Key] != file.Value)) throw new InvalidDataException("Existing installation differs from its receipt; preserved.");
            if (next.CompareTo(floor) < 0 && !allowDowngrade) throw new InvalidDataException($"이 PC에 적용된 가장 높은 버전은 {floor.Tag}입니다. {floor.Tag} 이상을 설치하거나 Uninstall.cmd로 제거한 뒤 새로 설치하세요. / The highest version installed on this PC so far is {floor.Tag}. Install {floor.Tag} or newer, or uninstall with Uninstall.cmd and install again.");
            if (next.CompareTo(installed) == 0 && previous.Any(file => expected[file.Key] != file.Value)) throw new InvalidDataException("Different build at the same version; run Force-Uninstall.cmd, then install again.");
            if (next.CompareTo(installed) < 0) return "Downgrade";
            return expected.All(file => observed[file.Key] == file.Value) ? "SameBuild" : "Upgrade";
        }
    }
}
