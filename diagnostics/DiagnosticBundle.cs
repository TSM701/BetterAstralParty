// Local-only fixed allowlist. C# 5 / Framework 4.8 and net6.0 compatible.
#if NET6_0_OR_GREATER
#pragma warning disable CS8600, CS8601, CS8602, CS8603, CS8604, CS8618, CS8625
#endif
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32.SafeHandles;

namespace BetterAstralParty.Diagnostics
{
    public sealed class BundleResult
    {
        public string ArchivePath { get; internal set; }
        public int Included { get; internal set; }
        public int Omitted { get; internal set; }
        internal string FolderIdentity;
        public BundleResult() { ArchivePath = ""; }
        // Identity belongs to the directory used for the commit, never to a later path replacement.
        public void OpenFolder(Action<string> dispatch)
        {
            using (var lease = DiagnosticBundle.AcquireCommittedFolder(Path.GetDirectoryName(ArchivePath), FolderIdentity)) lease.Open(dispatch);
        }
    }

    public sealed class LiveDiagnosticHealth
    {
        private readonly bool module, detail, recording, failed;
        private readonly long dropped;
        private readonly string version, build, session;
        private readonly DateTime captured;
        internal LiveDiagnosticHealth(bool modulePresent, bool requestedDetailed, bool isRecording, bool storageFailed,
            long droppedEvents, string modVersion, string buildId, string processSession, DateTime captureUtc)
        {
            module = modulePresent; detail = requestedDetailed; failed = storageFailed; recording = isRecording && !storageFailed;
            dropped = Math.Max(0, Math.Min(1000000000L, droppedEvents));
            version = Regex.IsMatch(modVersion ?? "", MinimalDiagnosticProjection.VersionPattern, RegexOptions.CultureInvariant) ? modVersion : "unknown";
            build = Regex.IsMatch(buildId ?? "", @"\A(?:[0-9A-F]{32}|[0-9A-F]{64})\z", RegexOptions.CultureInvariant) ? buildId : "unknown";
            Guid value; session = Guid.TryParseExact(processSession, "N", out value) ? value.ToString("N") : "";
            captured = captureUtc.Kind == DateTimeKind.Utc ? captureUtc : DateTime.MinValue;
        }
        private static string Bool(bool value) { return value ? "true" : "false"; }
        internal string Json(MinimalDiagnosticProjection.ProjectionContext identities)
        {
            if (captured == DateTime.MinValue) return Unavailable;
            string alias = "";
            if (module && session != "") {
                var fields = new Dictionary<string,string>(StringComparer.Ordinal) { {"process_session", session}, {"operation", "-"}, {"related_operation", "-"} };
                if (identities.Rewrite(fields)) alias = fields["process_session"];
            }
            return "{\"availability\":\"captured\",\"source\":\"running-plugin-owner\",\"capturedUtc\":\"" + captured.ToString("O", CultureInfo.InvariantCulture)
                + "\",\"modulePresent\":" + Bool(module) + ",\"requestedDetailed\":" + (module ? Bool(detail) : "null")
                + ",\"recording\":" + (module ? Bool(recording) : "null") + ",\"storageFailed\":" + (module ? Bool(failed) : "null")
                + ",\"dropped\":" + (module ? dropped.ToString(CultureInfo.InvariantCulture) : "null")
                + ",\"modVersion\":\"" + version + "\",\"buildId\":\"" + build + "\",\"processSession\":"
                + (alias == "" ? "null" : "\"" + alias + "\"") + "}";
        }
        internal const string Unavailable = "{\"availability\":\"unavailable\",\"source\":\"unavailable\",\"capturedUtc\":null,\"modulePresent\":null,\"requestedDetailed\":null,\"recording\":null,\"storageFailed\":null,\"dropped\":null,\"modVersion\":\"unknown\",\"buildId\":\"unknown\",\"processSession\":null}";
    }

    // Machine-wide crash evidence outside the mod. Production callers opt in; fixtures inject synthetic sources.
    public sealed class DiagnosticSources
    {
        public string CrashRoot = "";
        public Func<IList<string>> WindowsEvents;
        public string RuntimeStateRoot = "";
        // Literal names redacted wherever they appear (Windows account, Steam account/persona). Never written out.
        public IList<string> IdentityNames = new List<string>();
        public static DiagnosticSources Production()
        {
            var temporary = Path.GetTempPath();
            return new DiagnosticSources {
                CrashRoot = Path.Combine(temporary, "feimo", "AstralParty_INT", "Crashes"),
                WindowsEvents = DiagnosticBundle.QueryWindowsEvents,
                RuntimeStateRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BetterAstralParty", "Runtime"),
                IdentityNames = DiagnosticBundle.LocalIdentityNames()
            };
        }
    }

    public static class DiagnosticBundle
    {
        public const int MaxInputFileBytes = 2 * 1024 * 1024, MaxInputBytes = 8 * 1024 * 1024;
        public const int MaxOutputFileBytes = 512 * 1024, MaxOutputBytes = 24 * 1024 * 1024;
        public const int MaxFiles = 48, MaxDirectoryEntries = 512, MaxRecentPerDirectory = 8, RecentDays = 7;
        public const int MaxEngineInputBytes = 32 * 1024 * 1024, MaxEngineOutputBytes = 4 * 1024 * 1024, MaxEngineLines = 100000;
        // Engine logs: the head carries startup, versions and hardware; the newest tail carries the failure.
        public const int MaxEngineHeadBytes = 256 * 1024, MaxEngineTailBytes = 3 * 1024 * 1024, MaxRuntimeLogBytes = 2 * 1024 * 1024;
        public const int MaxCrashFolders = 4, MaxCrashTextBytes = 1024 * 1024, MaxWindowsEvents = 16, MaxPluginInventory = 128;
        public const int MaxCatalogs = 64, MaxCatalogFileBytes = 32 * 1024 * 1024, MaxCatalogBytes = 64 * 1024 * 1024;
        private const int MaxRecoveryDirectories = 64, MaxRecoveryFileBytes = 64 * 1024 * 1024, MaxRecoveryBytes = 64 * 1024 * 1024;
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        private static readonly Regex Names = Pattern(@"\A(?:(?:Launch|Bootstrap)-[0-9a-f]{32}|Bootstrap-[0-9]{1,5}-[0-9]{1,5}|BetterAstralParty-InstallError-[0-9]{8}-[0-9]{6}-[0-9a-f]{8})\.log\z");
        private static readonly Regex CatalogNames = Pattern(@"(?i)^catalog.*\.(json|hash)$");
        private static readonly Regex Secret = Pattern(@"(?i)(?:\b(?:authorization|proxy-authorization|bearer|basic|cookie|set-cookie|password|passwd|pwd|credential|(?:client[ _-]?)?secret|signature|private[ _-]?key|access[ _-]?key|api[ _-]?key|(?:access|refresh|id|auth)[ _-]?token|token|session[ _-]?id|steam[ _-]?id|user[ _-]?id|account(?:[ _-]?(?:id|name))?|username|nickname|display[ _-]?name|player[ _-]?name|email|chat|ip[ _-]?address)\b|토큰|비밀번호|암호|닉네임|계정|사용자명|인증[ _-]?헤더|비밀[ _-]?키|서명[ _-]?키|gh[pousr]_[A-Za-z0-9_]+|github_pat_[A-Za-z0-9_]+|AKIA[A-Z0-9]{16}|eyJ[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+|-----BEGIN.*(?:PRIVATE|OPENSSH|PGP).*(?:KEY|BLOCK))");
        private static readonly Regex Private = Pattern(@"(?i)(?:[a-z]:[\\/]|\\\\|(?:https?|wss?|ftp)://|\b[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}\b|\b(?:\d{1,3}\.){3}\d{1,3}\b|\b(?:[0-9a-f]{1,4}:){4,}[0-9a-f:]+\b|\b[0-9a-f:]*::[0-9a-f:]+\b|(?<![0-9])[0-9]{17}(?![0-9])|\[U:[0-9]:[0-9]{1,10}\]|(?<![A-Za-z0-9])U:[0-9]:[0-9]{1,10}(?![0-9])|(?<![A-Za-z0-9])STEAM_[0-5]:[01]:[0-9]{1,10}(?![0-9])|\b[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}\b|(?:^|[\s\""'=])/(?:home|Users|tmp|var|mnt|media|opt|data)/|\b[A-Za-z0-9_+/=-]{32,}\b)");
        private static readonly Regex Boundary = Pattern(@"\A(?:\d{4}-\d{2}-\d{2}[T ]\d{2}:\d{2}:\d{2}|\[(?:Info|Warning|Error|Debug|Fatal|Message)[ :\]])");
        private static readonly Regex Ansi = Pattern(@"\x1b\[[0-?]*[ -/]*[@-~]");
        private static Regex Pattern(string value) { return new Regex(value, RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(200)); }
        [ThreadStatic] private static Regex identityNames;
        private static readonly Regex SteamUserName = Pattern(@"""(?:AccountName|PersonaName)""\s+""([^""\r\n]{1,64})""");
        // Windows account and Steam account/persona names, used only to redact free text such as exception messages.
        public static IList<string> LocalIdentityNames()
        {
            var names = new List<string>();
            try { names.Add(Environment.UserName); } catch { }
            var folders = new List<string>();
            try { var registered = SteamFolder(); if (!String.IsNullOrEmpty(registered)) folders.Add(registered); } catch { }
            try { folders.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam")); } catch { }
            foreach (string folder in folders)
                try
                {
                    var info = new FileInfo(Path.Combine(folder, "config", "loginusers.vdf"));
                    if (!info.Exists || info.Length > 256 * 1024) continue;
                    foreach (Match match in SteamUserName.Matches(File.ReadAllText(info.FullName))) names.Add(match.Groups[1].Value.Replace("\\\"", "\"").Replace("\\\\", "\\"));
                    break;
                }
                catch { }
            return names;
        }
        // Read-only: Steam records its install folder here; a library elsewhere does not move loginusers.vdf.
        // Kept in its own method so a runtime without the registry API fails inside the caller's try.
        private static string SteamFolder()
        {
#if NET6_0_OR_GREATER
            if (!OperatingSystem.IsWindows()) return null;
#endif
            using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
                return key?.GetValue("SteamPath") as string;
        }
        private static Regex IdentityPattern(IList<string> names)
        {
            var parts = new List<string>();
            if (names != null)
                foreach (string name in names)
                {
                    string trimmed = (name ?? "").Normalize(NormalizationForm.FormKC).Trim();
                    bool ascii = true; foreach (char c in trimmed) if (c > 127) { ascii = false; break; }
                    if (trimmed.Length >= (ascii ? 3 : 2) && trimmed.Length <= 64 && !parts.Contains(Regex.Escape(trimmed))) parts.Add(Regex.Escape(trimmed));
                }
            if (parts.Count == 0) return null;
            parts.Sort((a, b) => b.Length.CompareTo(a.Length));
            return new Regex(String.Join("|", parts.ToArray()), RegexOptions.CultureInvariant | RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(200));
        }
        private static string RedactNames(string text, Row row)
        {
            if (identityNames == null || text.Length == 0) return text;
            string clean = identityNames.Replace(text, "[name]");
            if (clean != text && row != null) row.Redacted++;
            return clean;
        }

        public const string Guide =
            "BetterAstralParty local diagnostics / 로컬 진단\r\n\r\n" +
            "Create-Diagnostics.cmd: create a ZIP; Open-Logs.cmd: open this folder.\r\n" +
            "Create-Diagnostics.cmd로 ZIP 생성, Open-Logs.cmd로 이 폴더 열기.\r\n" +
            "Open the ZIP, review logs/*.log and summary.json, then attach it yourself.\r\n" +
            "ZIP의 logs/*.log와 summary.json을 확인한 뒤 직접 첨부하세요. 자동 전송은 없습니다.\r\n\r\n" +
            "Sources: last 7 days; mod current/previous and combat mismatch logs, game compatibility/launch errors,\r\n" +
            "fixed minimal-v1 runtime/helper current/previous JSONL: stages, failures/sites, hooks, health and rotation.\r\n" +
            "고정 minimal-v1 runtime/helper 현재·이전 JSONL의 단계·오류 위치·hook·writer 관측·회전도 포함합니다.\r\n" +
            "Redacted full text of up to 8 recent install/bootstrap/launcher errors per log folder,\r\n" +
            "and game compatibility/launch errors: messages, DLL names, HRESULT and stacks.\r\n" +
            "BepInEx LogOutput and Unity Player/Player-prev/crash Player logs: full text, line-redacted; the first\r\n" +
            "256 KiB and newest 3 MiB of each file, with the omitted middle marked. Card/hand/deck/chat lines are hidden.\r\n" +
            "BAP runtime logs (current/previous, combat mismatch) are kept as redacted full text, also from\r\n" +
            "%LOCALAPPDATA%\\BetterAstralParty\\Runtime\\Logs so they survive removal or reinstallation.\r\n" +
            "Your Windows user name and Steam account/persona names are replaced with [name] wherever they appear.\r\n" +
            "Unity crash folders: error.log text (redacted) and crash.dmp size only; dumps are never read.\r\n" +
            "Windows Application Error/Hang and .NET Runtime events for AstralParty_INT.exe: module, version,\r\n" +
            "exception code and offset only. plugin-inventory.json: other mods' file names, sizes, SHA-256, versions.\r\n" +
            "BAP start stage markers (stages-*.log, safe-mode.state) record where an unfinished start stopped;\r\n" +
            "launch-decision.state records why BAP was ON or OFF for the last launch; manual-install-notice.state, the last version\r\n" +
            "announced as needing a manual install. The loader's enabled value,\r\n" +
            "a pending Mod launch request and the game build (GameAssembly.dll size/time, Steam build ID) are listed in summary.json.\r\n" +
            "수집: 최근 7일 모드/계산 불일치/호환성/실행 오류/BepInEx/Unity 로그,\r\n" +
            "설치·초기 실행·런처·호환성 오류는 민감정보를 가린 본문을 포함합니다.\r\n" +
            "DLL 이름·오류 코드·단계·stack을 남기며, 로컬·임시 폴더별 최근 오류 최대 8개입니다.\r\n" +
            "BepInEx·Unity 로그와 튕김 폴더의 Player 로그는 줄 단위로 민감정보를 가린 전체 본문을 포함합니다.\r\n" +
            "파일마다 앞 256 KiB와 최근 3 MiB를 남기고 생략한 중간 부분을 표시합니다. 카드·손패·덱·채팅 줄은 가립니다.\r\n" +
            "BAP 실행 로그는 사용자 폴더(%LOCALAPPDATA%\\BetterAstralParty\\Runtime\\Logs)에서도 가림 처리한 전체 본문을 수집합니다.\r\n" +
            "Windows 사용자 이름과 Steam 계정·프로필 이름은 어디에 나오든 [name]으로 바꿉니다.\r\n" +
            "Unity 튕김 폴더는 error.log 본문(가림 처리)과 crash.dmp 크기만 기록하며\r\n" +
            "덤프는 읽지 않습니다. Windows 이벤트 로그는 게임의 튕김·응답 없음 기록에서 모듈·버전·오류 코드·위치만 남깁니다.\r\n" +
            "plugin-inventory.json에는 다른 모드의 파일 이름·크기·SHA-256·버전만 담습니다.\r\n" +
            "BAP 시작 단계 표식(stages-*.log, safe-mode.state)은 끝나지 않은 실행이 멈춘 단계를 보여 줍니다.\r\n" +
            "launch-decision.state는 마지막 실행에서 BAP가 켜지거나 꺼진 이유를, manual-install-notice.state는 수동 설치가 필요하다고\r\n" +
            "마지막으로 알린 버전을 기록합니다. 로더 켜짐 값,\r\n" +
            "대기 중인 Mod 실행 신호, 게임 빌드(GameAssembly.dll 크기·시각, Steam 빌드 ID)는 summary.json에 있습니다.\r\n" +
            "catalog-inventory.json: top-level com.unity.addressables catalog*.json/hash filenames, sizes and SHA-256 only.\r\n" +
            "catalog-inventory.json에는 com.unity.addressables 최상위 catalog*.json/hash의 파일명·크기·SHA-256만 포함합니다. 원본 내용은 제외합니다.\r\n" +
            "Catalog hashing: 32 MiB/file, 64 MiB total; up to 64 names after scanning at most 512 entries.\r\n" +
            "카탈로그 해시: 파일당 32 MiB/총 64 MiB, 최대 512개 항목을 확인해 파일명 최대 64개를 기록합니다. 제한·변경·읽기 실패 사유도 기록합니다.\r\n" +
            "recovery-inventory.json: fixed mod files, recovery markers and this installation's backup markers: presence, size and SHA-256 only.\r\n" +
            "recovery-inventory.json은 고정 모드 파일·복구 표식·해당 설치의 백업 표식에 대해 존재·크기·SHA-256만 기록합니다.\r\n" +
            "Missing game/loader files do not prevent this inventory; it is not installation or recovery verification.\r\n" +
            "Fixed launch-file observations are collection-time snapshots, not a reconstructed launch failure or its cause.\r\n" +
            "고정 실행 파일 관측은 ZIP 수집 시점의 상태이며 이전 실행 실패나 원인을 재구성하지 않습니다.\r\n" +
            "게임·로더 파일이 일부 없어도 목록을 수집합니다. 이 목록은 설치 정상 판정이나 복구 검증이 아닙니다.\r\n" +
            "Fixed paths and typed fields only; card/hand/chat payload, unknown text, full configs, credential stores,\r\n" +
            "raw updater/backup state, dumps and arbitrary files are excluded.\r\n" +
            "고정 경로와 허용 필드만 요약합니다. 카드·손패·채팅·알 수 없는 텍스트·전체 설정·인증 저장소·\r\n" +
            "업데이트·백업 상태 원문·덤프·임의 파일은 제외합니다. 일반 게임 진단은 허용 필드만 요약합니다.\r\n" +
            "Legacy errors retain fixed feature/subfeature/error-class/site codes. Unsupported values become Unknown.\r\n" +
            "Only up to 16 exact owned stack anchors are mapped; missing/async/native sites may remain Unknown.\r\n" +
            "기존 오류의 고정 기능·분류·위치 코드를 남깁니다. 미등록 값과 확인하지 못한 위치는 Unknown입니다.\r\n" +
            "Limits: 48 logs; 2 MiB input/file, 8 MiB input total; 512 KiB sanitized/file, 24 MiB sanitized total;\r\n" +
            "engine logs: head 256 KiB plus newest 3 MiB per file, up to 4 MiB/100000 kept lines per file.\r\n" +
            "용량 제한: 48개, 원본 파일당 2 MiB/총 8 MiB, 처리 후 파일당 512 KiB/총 24 MiB.\r\n" +
            "게임 로그는 파일당 앞 256 KiB와 최근 3 MiB를 읽고 4 MiB·100000줄까지 남깁니다.\r\n" +
            "Oversized mod/installer inputs are skipped, never tailed; engine logs resume only on line boundaries.\r\n" +
            "너무 큰 모드·설치 원본은 끝부분만 읽지 않고 제외합니다. 게임 로그는 줄 경계에서만 이어 읽습니다.\r\n" +
            "Missing, old, locked, linked, invalid text and limited files are recorded in summary.json.\r\n" +
            "누락·오래됨·잠김·링크·잘못된 텍스트·제한 사유는 summary.json에 기록합니다.\r\n" +
            "Recognized records are reserialized from numeric/bool/enum/version/error-type allowlists.\r\n" +
            "Error text replaces private paths/identifiers and sensitive lines/continuations; limits are counted.\r\n" +
            "Other sources omit unknown fields and long/unfinished lines.\r\n" +
            "허용된 수치·bool·enum·버전·오류 타입만 새로 기록합니다. 민감한 줄·이어지는 내용·알 수 없는\r\n" +
            "필드는 제외합니다. 오류 본문은 개인 경로·식별자·민감한 내용을 가리고 제한을 기록합니다.\r\n" +
            "This is not complete anonymisation. Inspect before sharing. No automatic upload.\r\n" +
            "완전한 익명화를 보장하지 않습니다. 공유 전 내용을 확인하세요.\r\n" +
            "Folder identity is checked and pinned through shell dispatch; Explorer may resolve the path after return.\r\n" +
            "폴더 열기 호출까지 경로와 디렉터리를 검증·고정합니다. Explorer의 이후 경로 재해석까지 보장하지는 못합니다.\r\n" +
            "Structured session/operation IDs become fresh bundle-local aliases; original IDs are omitted.\r\n" +
            "Installer Run IDs share those aliases; sourceKind identifies the error source after redaction.\r\n" +
            "설치 Run ID도 같은 작업 별칭으로 연결하며 sourceKind로 오류 원본 종류를 구분합니다.\r\n" +
            "Steam failure contexts contain fixed reasons and process identity availability, not paths or accounts.\r\n" +
            "Steam 실패에는 고정 사유·프로세스 식별 정보의 확인 여부를 남기며 원본 경로·계정은 제외합니다.\r\n" +
            "Unknown structured records are omitted and counted by fixed rejection reason in summary.json.\r\n" +
            "구조화 세션·작업 ID는 ZIP 안에서만 연결되는 새 별칭으로 바꿉니다. 원래 ID는 제외합니다.\r\n" +
            "알 수 없는 구조화 기록은 원문을 제외하고 summary.json의 고정 거부 사유별 개수로 표시합니다.\r\n" +
            "Timestamps/public combat/errors may reveal play activity. Running logs may be incomplete.\r\n" +
            "시각·공개 전투 상태·오류는 플레이 활동을 드러낼 수 있고 실행 중 로그는 일부만 기록될 수 있습니다.\r\n" +
            "Missing means not observed, not success. Writer health/session correlation and cross-source ordering\r\n" +
            "are unknown for legacy sources. Structured relations are bundle-local; sequence is not causal proof.\r\n" +
            "Historical WriterHealth is not live health; snapshots are not new actions/errors.\r\n" +
            "HP agreement does not prove the full model. Recovery-marker observations are unauthenticated; raw state is excluded.\r\n" +
            "누락은 관측되지 않았다는 뜻입니다. 정상 판정이 아닙니다. writer 상태·세션 연결·파일 간 순서는\r\n" +
            "legacy에서 확인하지 못합니다. 구조화 기록의 연결은 ZIP 안에 한정하며 순번은 인과 증명이 아닙니다.\r\n" +
            "과거 writer 관측은 현재 상태가 아니며 snapshot은 새 동작·오류가 아닙니다. HP 일치가 전체 모델\r\n" +
            "정확성을 입증하지 않습니다. 업데이트 복구 상태 원본은 제외합니다.\r\n" +
            "Nothing is deleted and no process is stopped. Enable optional detailed logging before reproducing an issue.\r\n" +
            "로그 삭제나 게임 종료는 없습니다. 상세 진단은 문제 재현 전에 켜야 하며 없는 기록은 복구하지 못합니다.\r\n";

        private sealed class Row
        {
            internal string Source = "", Status = "", Entry = "", Modified = "", Content = "typed-projection", SourceKind = "fixed-owned-log";
            internal long Input;
            internal int Output, Redacted, Dropped, Projected, RejectedCandidates;
            internal long ReadBytes;
            internal bool Truncated, Changing;
            internal Dictionary<string, int> Rejections;
            internal readonly List<string> Operations = new List<string>();
        }
        private sealed class Payload
        {
            internal Row Row; internal byte[] Bytes;
            internal Payload(Row row, byte[] bytes) { Row = row; Bytes = bytes; }
        }

        // Hosts pass known roots, never arbitrary file paths or include patterns.
        public static BundleResult Collect(string gameRoot, string localLogs, string fallbackLogs,
            string unityLogs, string primaryHub, string fallbackHub, string hostVersion)
        {
            return Collect(gameRoot, localLogs, fallbackLogs, unityLogs, primaryHub, fallbackHub, hostVersion, "");
        }
        public static BundleResult Collect(string gameRoot, string localLogs, string fallbackLogs,
            string unityLogs, string primaryHub, string fallbackHub, string hostVersion, string runningPluginVersion)
        {
            return Collect(gameRoot, localLogs, fallbackLogs, unityLogs, primaryHub, fallbackHub, hostVersion, runningPluginVersion, null);
        }
        public static BundleResult Collect(string gameRoot, string localLogs, string fallbackLogs,
            string unityLogs, string primaryHub, string fallbackHub, string hostVersion, string runningPluginVersion, LiveDiagnosticHealth liveHealth)
        {
            return Collect(gameRoot, localLogs, fallbackLogs, unityLogs, primaryHub, fallbackHub, hostVersion, runningPluginVersion, liveHealth, null);
        }
        public static BundleResult Collect(string gameRoot, string localLogs, string fallbackLogs,
            string unityLogs, string primaryHub, string fallbackHub, string hostVersion, string runningPluginVersion, LiveDiagnosticHealth liveHealth, DiagnosticSources sources)
        {
            identityNames = IdentityPattern(sources == null ? null : sources.IdentityNames);
            try { return CollectCore(gameRoot, localLogs, fallbackLogs, unityLogs, primaryHub, fallbackHub, hostVersion, runningPluginVersion, liveHealth, sources); }
            finally { identityNames = null; }
        }
        private static BundleResult CollectCore(string gameRoot, string localLogs, string fallbackLogs,
            string unityLogs, string primaryHub, string fallbackHub, string hostVersion, string runningPluginVersion, LiveDiagnosticHealth liveHealth, DiagnosticSources sources)
        {
            var rows = new List<Row>(); var payloads = new List<Payload>();
            long raw = 0, engineRaw = 0; int output = 0; DateTime now = DateTime.UtcNow;
            // Small per-user evidence first, so large engine logs cannot push it out of the bundle budget.
            if (sources != null)
            {
                ReadStageLadder(sources.RuntimeStateRoot, now, rows, payloads, ref raw, ref output);
                ReadRuntimeLogs(sources.RuntimeStateRoot, now, rows, payloads, ref raw, ref output);
            }
            string plugins = PluginInventoryUnavailable;
            var identities = new MinimalDiagnosticProjection.ProjectionContext();
            string version = "unknown"; bool gameValid = false; string recovery;
            var inventory = new RecoveryInventory();
            using (var game = TryRoot(gameRoot, rows, "game-root"))
            {
                if (game != null)
                {
                    try
                    {
                        using (var exe = game.Open("AstralParty_INT.exe", false))
                        using (var data = game.Open("AstralParty_INT_Data", true)) { gameValid = true; }
                    }
                    catch { rows.Add(new Row { Source = "game-root", Status = "invalid-game-markers" }); }
                    inventory.Game(game);
                    inventory.Backups(game, localLogs);
                    // Fixed owned logs stay useful after game-marker loss; their projection and quotas are unchanged.
                    string[] minimal = { "BepInEx/BetterAstralParty-Diagnostics/minimal-v1/events-current.jsonl",
                        "BepInEx/BetterAstralParty-Diagnostics/minimal-v1/events-previous.jsonl",
                        "BepInEx/BetterAstralParty-Diagnostics/minimal-v1/helper/events-current.jsonl",
                        "BepInEx/BetterAstralParty-Diagnostics/minimal-v1/helper/events-previous.jsonl",
                        "BepInEx/BetterAstralParty-Diagnostics/minimal-v1/installer/events-current.jsonl",
                        "BepInEx/BetterAstralParty-Diagnostics/minimal-v1/installer/events-previous.jsonl" };
                    string[] minimalIds = { "game/minimal-current", "game/minimal-previous", "game/minimal-helper-current", "game/minimal-helper-previous", "game/minimal-installer-current", "game/minimal-installer-previous" };
                    for (int i = 0; i < minimal.Length; ++i) Read(game, minimal[i], minimalIds[i], now, rows, payloads, ref raw, ref output, identities);
                    string[] paths = { "BepInEx/BetterAstralParty-Diagnostics/current.log", "BepInEx/BetterAstralParty-Diagnostics/previous.log",
                        "BepInEx/BetterAstralParty-Diagnostics/combat-mismatch.log", "BepInEx/BetterAstralParty-Diagnostics/combat-mismatch-previous.log",
                        "BetterAstralParty-Compatibility.log", "BetterAstralParty-LaunchError.log" };
                    string[] ids = { "game/diagnostics-current", "game/diagnostics-previous", "game/combat-mismatch", "game/combat-mismatch-previous",
                        "game/compatibility", "game/launch-error" };
                    for (int i = 0; i < paths.Length; ++i) Read(game, paths[i], ids[i], now, rows, payloads, ref raw, ref output, identities);
                    ObserveLoaderSwitch(game, rows);
                    ObserveGameBuild(game, gameRoot, rows);
                    if (gameValid)
                    {
                        ReadEngine(game, "BepInEx/LogOutput.log", "loader/log-output", now, rows, payloads, ref engineRaw, ref output);
                        plugins = PluginInventory(game);
                        try
                        {
                            using (var dll = game.Open("BepInEx/plugins/BetterAstralParty/BetterAstralParty.dll", false, true))
                            {
                                if (dll.Length <= 16 * 1024 * 1024)
                                {
                                    // Metadata only, no assembly load. The lease prevents rename/delete.
                                    string candidate = FileVersionInfo.GetVersionInfo(dll.FullPath).ProductVersion ?? "";
                                    if (Version.IsMatch(candidate)) version = candidate;
                                }
                            }
                        }
                        catch { rows.Add(new Row { Source = "plugin-version", Status = "unavailable" }); }
                    }
                }
                else inventory.RootStatus("game", String.IsNullOrWhiteSpace(gameRoot) ? "not-selected" : "unavailable");
            }
            recovery = inventory.Json(gameValid);
            ReadRecent(localLogs, "local/install-launch", now, rows, payloads, ref raw, ref output, identities);
            ReadRecent(fallbackLogs, "fallback/install-launch", now, rows, payloads, ref raw, ref output, identities);
            using (var unity = TryRoot(unityLogs, rows, "unity-root"))
            {
                if (unity != null)
                {
                    ReadEngine(unity, "Player.log", "unity/player", now, rows, payloads, ref engineRaw, ref output);
                    ReadEngine(unity, "Player-prev.log", "unity/player-previous", now, rows, payloads, ref engineRaw, ref output);
                }
            }
            if (sources != null)
            {
                ReadCrashes(sources.CrashRoot, now, rows, payloads, ref engineRaw, ref output, identities);
                ReadWindowsEvents(sources.WindowsEvents, now, rows, payloads, ref output, identities);
            }
            string catalogs = CatalogInventory(unityLogs);
            byte[] zip;
            using (var memory = new MemoryStream())
            {
                using (var archive = new ZipArchive(memory, ZipArchiveMode.Create, true))
                {
                    Add(archive, "README.txt", Utf8.GetBytes(Guide));
                    Add(archive, "summary.json", Utf8.GetBytes(Summary(rows, gameValid, version, hostVersion, runningPluginVersion, now, liveHealth, identities)));
                    Add(archive, "catalog-inventory.json", Utf8.GetBytes(catalogs));
                    Add(archive, "recovery-inventory.json", Utf8.GetBytes(recovery));
                    Add(archive, "plugin-inventory.json", Utf8.GetBytes(plugins));
                    foreach (var payload in payloads) Add(archive, payload.Row.Entry, payload.Bytes);
                }
                zip = memory.ToArray();
            }
            if (zip.Length > MaxOutputBytes + 256 * 1024) throw new IOException("BAP-DIAGNOSTICS-ZIP-LIMIT");
            string name = "BetterAstralParty-Diagnostics-" + now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + "-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".zip";
            using (var lease = AcquireHub(primaryHub, fallbackHub))
            {
                lease.WriteArchive(name, zip);
                return new BundleResult { ArchivePath = Path.Combine(lease.Path, name), FolderIdentity = lease.Identity,
                    Included = payloads.Count, Omitted = rows.FindAll(r => r.Status != "included").Count };
            }
        }

        public static FolderLease AcquireHub(string primary, string fallback)
        {
            foreach (var path in new[] { primary, fallback })
            {
                FolderLease lease = null;
                try
                {
                    Fence.CreateDirectories(path);
                    lease = new FolderLease(path);
                    lease.Prepare();
                    return lease;
                }
                catch { if (lease != null) lease.Dispose(); }
            }
            throw new IOException("BAP-DIAGNOSTICS-HUB-UNAVAILABLE");
        }
        internal static FolderLease AcquireCommittedFolder(string path, string identity)
        {
            if (String.IsNullOrEmpty(identity)) throw new IOException("BAP-DIAGNOSTICS-FOLDER-IDENTITY-UNKNOWN");
            var lease = new FolderLease(path);
            if (lease.Identity != identity) { lease.Dispose(); throw new IOException("BAP-DIAGNOSTICS-FOLDER-CHANGED"); }
            return lease;
        }
        public sealed class FolderLease : IDisposable
        {
            private Fence root;
            public string Path { get; private set; }
            internal string Identity { get; private set; }
            internal FolderLease(string path) { root = new Fence(path); Path = root.Root; Identity = root.Identity; }
            internal void Prepare()
            {
                root.ProbeWrite();
                try { root.WriteNew("READ-BEFORE-SHARING.txt", Utf8.GetBytes(Guide)); }
                catch (IOException) { using (var existing = root.Open("READ-BEFORE-SHARING.txt", false)) { } }
            }
            internal void WriteArchive(string name, byte[] bytes) { root.Revalidate(); root.WriteNew(name, bytes); }
            public void Open(Action<string> dispatch)
            {
                if (root == null) throw new ObjectDisposedException("FolderLease");
                if (dispatch == null) throw new ArgumentNullException("dispatch");
                root.Revalidate();
                // Keep every ancestor pinned through synchronous dispatch. Explorer may resolve later.
                dispatch(Path);
                root.Revalidate();
            }
            public void Dispose() { if (root != null) { root.Dispose(); root = null; } }
        }
        private static Fence TryRoot(string path, List<Row> rows, string id)
        {
            if (String.IsNullOrWhiteSpace(path)) { rows.Add(new Row { Source = id, Status = "not-selected" }); return null; }
            try { return new Fence(path); }
            catch (FileNotFoundException) { rows.Add(new Row { Source = id, Status = "missing" }); }
            catch (DirectoryNotFoundException) { rows.Add(new Row { Source = id, Status = "missing" }); }
            catch { rows.Add(new Row { Source = id, Status = "unsafe-or-unreadable" }); }
            return null;
        }
        private static string CatalogInventory(string unityLogs)
        {
            var files = new List<string>();
            string status = "not-selected"; int scanned = 0, matches = 0; long reserved = 0;
            if (!String.IsNullOrWhiteSpace(unityLogs))
            {
                try
                {
                    using (var root = new Fence(Path.Combine(unityLogs, "com.unity.addressables")))
                    {
                        status = "complete"; var names = new List<string>();
                        try
                        {
                            foreach (string candidate in Directory.EnumerateFileSystemEntries(Fence.IoPath(root.Root)))
                            {
                                if (scanned == MaxDirectoryEntries) { status = "directory-scan-limit"; break; }
                                scanned++; string name = Path.GetFileName(candidate);
                                if (CatalogNames.IsMatch(name)) { Utf8.GetByteCount(name); names.Add(name); }
                            }
                        }
                        catch { status = "enumeration-unavailable"; }
                        names.Sort(StringComparer.Ordinal); matches = names.Count;
                        for (int i = 0; i < Math.Min(names.Count, MaxCatalogs); ++i)
                        {
                            string reason = "hashed", hash = null; long? size = null;
                            try
                            {
                                using (var file = root.Open(names[i], false, true))
                                {
                                    size = file.Length;
                                    if (file.Length > MaxCatalogFileBytes) reason = "file-size-limit";
                                    else if (file.Length > MaxCatalogBytes - reserved) reason = "hash-budget-limit";
                                    else
                                    {
                                        // Reserve failed attempts too; a growing file never expands the read budget.
                                        reserved += file.Length; hash = CatalogHash(file);
                                        if (hash == null) reason = "changed-during-hash";
                                    }
                                }
                            }
                            catch (FileNotFoundException) { reason = "missing"; }
                            catch (DirectoryNotFoundException) { reason = "missing"; }
                            catch (UnauthorizedAccessException) { reason = "unsafe-or-denied"; }
                            catch (ArgumentException) { reason = "unsafe-path"; }
                            catch (IOException) { reason = "locked-or-unreadable"; }
                            catch { reason = "hash-unavailable"; }
                            if (reason != "hashed") hash = null;
                            files.Add("{\"filename\":" + Quote(names[i]) + ",\"sizeBytes\":"
                                + (size.HasValue ? size.Value.ToString(CultureInfo.InvariantCulture) : "null")
                                + ",\"sha256\":" + (hash == null ? "null" : Quote(hash)) + ",\"status\":" + Quote(reason) + "}");
                        }
                    }
                }
                catch (FileNotFoundException) { status = "missing"; }
                catch (DirectoryNotFoundException) { status = "missing"; }
                catch { status = "unsafe-or-unreadable"; }
            }
            return "{\"schema\":1,\"source\":\"unity/com.unity.addressables\",\"contentsIncluded\":false,\"status\":" + Quote(status)
                + ",\"scannedEntries\":" + scanned.ToString(CultureInfo.InvariantCulture)
                + ",\"matchedEntries\":" + matches.ToString(CultureInfo.InvariantCulture)
                + ",\"fileLimitOmitted\":" + Math.Max(0, matches - MaxCatalogs).ToString(CultureInfo.InvariantCulture)
                + ",\"hashReservedBytes\":" + reserved.ToString(CultureInfo.InvariantCulture)
                + ",\"limits\":{\"directoryEntries\":512,\"files\":64,\"fileBytes\":33554432,\"hashTotalBytes\":67108864},\"files\":["
                + String.Join(",", files.ToArray()) + "]}\n";
        }
        // Metadata only: observations never authenticate journals or authorize recovery.
        private sealed class RecoveryInventory
        {
            private readonly List<string> files = new List<string>(), roots = new List<string>(), observations = new List<string>();
            private long reserved; private int atomicCount;
            private static readonly Regex WorkNames = Pattern(@"\Abap-(?:v[34]-)?(helper|helperbridge|helperauto|wholeintent|wholehist|txn|stage)-[a-f0-9]{32}\z");
            private static readonly Regex ContainedWorkNames = Pattern(@"\Abap-v[45]-(helper|helperbridge|helperauto|wholeintent|wholehist|txn|stage)-[a-f0-9]{32}\z");
            private static readonly Regex ContainedTransitions = Pattern(@"\Abap-v4-transition-[a-f0-9]{32}\z");
            private static readonly Regex GenerationNames = Pattern(@"\A[a-f0-9]{32}\z");
            private static readonly Regex EmergencyNames = Pattern(@"\ABetterAstralParty-emergency-[a-f0-9]{32}\z");
            private static readonly Regex EmergencyBackupNames = Pattern(@"\Aemergency-[a-f0-9]{32}\z");
            private static readonly Regex EmergencyMarkers = Pattern(@"\A(?:emergency(?:-completed)?\.json|[0-9]{2}\.(?:detaching|detached)\.json)\z");
            private static readonly Regex RootMarkers = Pattern(@"\A(?:bap-(?:v[34]-)?transition-|BetterAstralParty\.reinstall(?:-v[345])?\.completed-|BetterAstralParty\.update(?:-v[345])?\.version\.uninstalled-)[a-f0-9]{32}\z");
            private static readonly Regex AtomicMarkers = Pattern(@"\A(plan|descriptor|signature|image|receipt|committed)-pending-[a-f0-9]{32}\z");
            private static readonly Regex HelperAtomicMarkers = Pattern(@"\A(plan|descriptor|signature|image|receipt|committed|ordinary-repair)-pending-[a-f0-9]{32}\z");
            private static readonly Regex HelperAutoAtomicMarkers = Pattern(@"\A(plan|descriptor|signature|image|receipt|committed|incoming-(?:descriptor|signature|image)|old-image|old-receipt)-pending-[a-f0-9]{32}\z");
            internal void RootStatus(string id, string status) { roots.Add("{\"source\":" + Quote(id) + ",\"status\":" + Quote(status) + "}"); }
            private void Observe(string id, string code, bool? potential)
            {
                observations.Add("{\"source\":" + Quote(id) + ",\"code\":" + Quote(code) + ",\"potentialBlocker\":"
                    + (potential.HasValue ? (potential.Value ? "true" : "false") : "null") + "}");
            }
            private bool? File(Fence root, string relative, string id)
            {
                string status = "hashed", hash = null; long? size = null; bool? present = null; int hresult = 0;
                try
                {
                    using (var file = root.Open(relative, false, true))
                    {
                        present = true; size = file.Length;
                        if (file.Length > MaxRecoveryFileBytes) status = "file-size-limit";
                        else if (file.Length > MaxRecoveryBytes - reserved) status = "hash-budget-limit";
                        else
                        {
                            reserved += file.Length; hash = CatalogHash(file);
                            if (hash == null) status = "changed-during-hash";
                        }
                    }
                }
                catch (FileNotFoundException error) { status = "missing"; present = false; hresult = error.HResult; }
                catch (DirectoryNotFoundException error) { status = "missing"; present = false; hresult = error.HResult; }
                catch (UnauthorizedAccessException error) { status = "unsafe-or-denied"; hresult = error.HResult; }
                catch (ArgumentException error) { status = "unsafe-path"; hresult = error.HResult; }
                catch (IOException error) { status = "locked-or-unreadable"; hresult = error.HResult; }
                catch (Exception error) { status = "hash-unavailable"; hresult = error.HResult; }
                files.Add("{\"source\":" + Quote(id) + ",\"present\":" + (present.HasValue ? (present.Value ? "true" : "false") : "null")
                    + ",\"sizeBytes\":" + (size.HasValue ? size.Value.ToString(CultureInfo.InvariantCulture) : "null")
                    + ",\"sha256\":" + (hash == null ? "null" : Quote(hash)) + ",\"status\":" + Quote(status) + ",\"hresult\":" + Quote("0x" + hresult.ToString("X8", CultureInfo.InvariantCulture)) + "}");
                return present;
            }
            private List<string> Scan(Fence root, Regex pattern, string id, int limit = MaxRecoveryDirectories)
            {
                var names = new List<string>(); int scanned = 0, matched = 0; string status = "complete";
                try
                {
                    foreach (string candidate in Directory.EnumerateFileSystemEntries(Fence.IoPath(root.Root)))
                    {
                        if (scanned == MaxDirectoryEntries) { status = "directory-scan-limit"; break; }
                        scanned++; string name = Path.GetFileName(candidate);
                        if (pattern.IsMatch(name)) names.Add(name);
                    }
                }
                catch { status = "enumeration-unavailable"; }
                names.Sort(StringComparer.Ordinal); matched = names.Count;
                if (matched > limit) names.RemoveRange(limit, matched - limit);
                roots.Add("{\"source\":" + Quote(id) + ",\"status\":" + Quote(status) + ",\"scannedEntries\":" + scanned
                    + ",\"matchedEntries\":" + matched + ",\"limitOmitted\":" + Math.Max(0, matched - limit) + "}");
                return names;
            }
            private void Work(Fence parent, string name, string kind, string id)
            {
                    try
                    {
                        using (var held = parent.Open(name, true))
                        using (var work = new Fence(Path.Combine(parent.Root, name)))
                        {
                            string[] markers = kind == "stage" ? new[] { "descriptor.bin", "signature.bin", "key-id.bin", "handoff.ticket", "helper.owner", "helper.ready", "helper.cancel", "helper.attempt", "helper.recovery" }
                                : kind == "wholeintent" || kind == "wholehist" ? new[] { "plan", "target-receipt", "signed-update.descriptor", "signed-update.signature", "committed", "cancelled" }
                                : kind == "txn" ? new[] { "plan", "commit-intent", "committed", "rolled-back" }
                                : kind == "helper" ? new[] { "plan", "descriptor", "signature", "receipt", "ordinary-repair", "committed" }
                                : kind == "helperauto" ? new[] { "plan", "incoming-descriptor", "incoming-signature", "incoming-image", "old-image", "old-receipt", "committed" }
                                : new[] { "plan", "committed" };
                            bool? plan = null, terminal = false;
                            foreach (string marker in markers)
                            {
                                bool? present = File(work, marker, id + "/" + marker);
                                if (marker == "plan" || marker == "handoff.ticket") plan = present;
                                if (marker == "committed" || marker == "cancelled" || marker == "rolled-back")
                                    terminal = terminal == true || present == true ? true : (terminal.HasValue && present.HasValue ? (bool?)false : null);
                            }
                            Observe(id, "work-marker-observed", plan == false || terminal == true ? (bool?)false : (plan == true && terminal == false ? (bool?)true : null));
                            if (kind == "helper" || kind == "helperauto" || kind == "helperbridge")
                            {
                                int tempAlias = 0;
                                var atomicMarkers = kind == "helperauto" ? HelperAutoAtomicMarkers : kind == "helper" ? HelperAtomicMarkers : AtomicMarkers;
                                foreach (string temp in Scan(work, atomicMarkers, id + "/atomic-markers"))
                                {
                                    if (atomicCount == MaxRecoveryDirectories) { RootStatus(id + "/atomic-markers", "file-limit"); break; }
                                    atomicCount++;
                                    Observe(id + "/atomic-marker/" + (++tempAlias).ToString("D2", CultureInfo.InvariantCulture), "unpublished-marker-observed",
                                        File(work, temp, id + "/" + atomicMarkers.Match(temp).Groups[1].Value + "-pending/" + tempAlias.ToString("D2", CultureInfo.InvariantCulture)));
                                }
                            }
                        }
                    }
                    catch { RootStatus(id, "unsafe-or-unreadable"); Observe(id, "work-unavailable", null); }
            }
            internal void Game(Fence game)
            {
                RootStatus("game", "pinned-selected-root");
                string[] owned = { "AstralParty_INT.exe", "AstralParty-Vanilla.cmd", "BepInEx/plugins/BetterAstralParty/BetterAstralParty.dll", "BetterAstralParty-Launcher.exe",
                    "BetterAstralParty-Mod.cmd", "BetterAstralParty-Steam.ps1", "BetterAstralParty.compatibility.json", "check-compatibility.ps1", "steam-shortcut.ps1",
                    "BetterAstralParty-UpdateHelper.exe", "BetterAstralParty.helper.receipt", "BetterAstralParty.install.json", "BetterAstralParty.update-v5.version", "BetterAstralParty.update-v4.version", "BetterAstralParty.update-v3.version", "BetterAstralParty.update.version", "BetterAstralParty.update.lock" };
                foreach (string path in owned) File(game, path, "game/" + path);
                string[] pending = { "BetterAstralParty.reinstall-v5.pending", "BetterAstralParty.update-v5.failure", "BetterAstralParty.update-v5.operation", "BetterAstralParty.update-v5.preferences-failed", "BetterAstralParty.reinstall-v4.pending", "BetterAstralParty.update-v4.failure", "BetterAstralParty.update-v4.operation", "BetterAstralParty.update-v4.preferences-failed", "BetterAstralParty.update-v4.failed", "BetterAstralParty.reinstall-v3.pending", "BetterAstralParty.update-v3.failure", "BetterAstralParty.update-v3.operation", "BetterAstralParty.update-v3.preferences-failed", "BetterAstralParty.update-v3.failed", "BetterAstralParty.reinstall.pending", "BetterAstralParty.update.failure", "BetterAstralParty.update.operation",
                    "BetterAstralParty.update.preferences-failed", "BetterAstralParty.update.failed" };
                foreach (string path in pending) Observe("game/" + path, "root-marker-observed", File(game, path, "game/" + path));
                int alias = 0, workRemaining = MaxRecoveryDirectories;
                var flatWork = Scan(game, WorkNames, "game/work-directories", workRemaining);
                workRemaining -= flatWork.Count;
                foreach (string name in flatWork)
                    Work(game, name, WorkNames.Match(name).Groups[1].Value, "game/" + WorkNames.Match(name).Groups[1].Value + "/" + (++alias).ToString("D2", CultureInfo.InvariantCulture));
                try
                {
                    using (var held = game.Open("BetterAstralParty.Update", true))
                    using (var contained = new Fence(Path.Combine(game.Root, "BetterAstralParty.Update")))
                    {
                        RootStatus("game/work-v4", "pinned-contained-selected-root");
                        alias = 0;
                        foreach (string name in Scan(contained, ContainedWorkNames, "game/work-v4/directories", workRemaining))
                            Work(contained, name, ContainedWorkNames.Match(name).Groups[1].Value, "game/work-v4/" + ContainedWorkNames.Match(name).Groups[1].Value + "/" + (++alias).ToString("D2", CultureInfo.InvariantCulture));
                        alias = 0;
                        foreach (string name in Scan(contained, ContainedTransitions, "game/work-v4/transitions"))
                        {
                            string id = "game/work-v4/transition/" + (++alias).ToString("D2", CultureInfo.InvariantCulture);
                            Observe(id, "transition-marker-observed", File(contained, name, id));
                        }
                        // Clean-reinstall records (archived high-water and generation record) since 1.8.1-dev.2.
                        try
                        {
                            using (var heldHistory = contained.Open("history", true))
                            using (var history = new Fence(Path.Combine(contained.Root, "history")))
                            {
                                alias = 0;
                                foreach (string name in Scan(history, RootMarkers, "game/work-v4/history"))
                                    File(history, name, "game/work-v4/history/" + (name.StartsWith("BetterAstralParty.reinstall-v5.", StringComparison.Ordinal) ? "reinstall-completed" : "archived-version")
                                        + "/" + (++alias).ToString("D2", CultureInfo.InvariantCulture));
                            }
                        }
                        catch (FileNotFoundException) { RootStatus("game/work-v4/history", "missing"); }
                        catch (DirectoryNotFoundException) { RootStatus("game/work-v4/history", "missing"); }
                        catch { RootStatus("game/work-v4/history", "unsafe-or-unreadable"); }
                    }
                }
                catch (FileNotFoundException) { RootStatus("game/work-v4", "missing"); }
                catch (DirectoryNotFoundException) { RootStatus("game/work-v4", "missing"); }
                catch { RootStatus("game/work-v4", "unsafe-or-unreadable"); }
                alias = 0;
                foreach (string name in Scan(game, EmergencyNames, "game/emergency-quarantine"))
                {
                    string id = "game/emergency/" + (++alias).ToString("D2", CultureInfo.InvariantCulture);
                    try { using (var held = game.Open(name, true)) RootStatus(id, "retained-quarantine-contents-excluded"); }
                    catch { RootStatus(id, "unsafe-or-unreadable"); }
                }
                alias = 0;
                foreach (string name in Scan(game, RootMarkers, "game/generation-markers"))
                {
                    string kind = name.StartsWith("bap-transition-", StringComparison.Ordinal) || name.StartsWith("bap-v3-transition-", StringComparison.Ordinal) || name.StartsWith("bap-v4-transition-", StringComparison.Ordinal) ? "transition" : name.StartsWith("BetterAstralParty.reinstall.", StringComparison.Ordinal) || name.StartsWith("BetterAstralParty.reinstall-v3.", StringComparison.Ordinal) || name.StartsWith("BetterAstralParty.reinstall-v4.", StringComparison.Ordinal) || name.StartsWith("BetterAstralParty.reinstall-v5.", StringComparison.Ordinal) ? "reinstall-completed" : "archived-version";
                    string id = "game/" + kind + "/" + (++alias).ToString("D2", CultureInfo.InvariantCulture);
                    bool? present = File(game, name, id);
                    if (kind == "transition") Observe(id, "transition-marker-observed", present);
                }
            }
            internal void Backups(Fence game, string localLogs)
            {
                Backups(game, localLogs, "v5");
                Backups(game, localLogs, "v4");
                Backups(game, localLogs, "v3");
            }
            private void Backups(Fence game, string localLogs, string generation)
            {
                var label = generation == "v3" ? "installer-backups" : "installer-backups-" + generation;
                if (String.IsNullOrWhiteSpace(localLogs)) { RootStatus(label, "not-selected"); return; }
                try
                {
                    string logs = Fence.Canonical(localLogs), parent = Fence.Parent(logs);
                    if (!String.Equals(Path.GetFileName(logs), "Logs", StringComparison.OrdinalIgnoreCase)
                        || !String.Equals(Path.GetFileName(parent), "BetterAstralParty", StringComparison.OrdinalIgnoreCase))
                    { RootStatus(label, "not-known-log-root"); return; }
                    string key;
                    using (var sha = SHA256.Create()) key = BitConverter.ToString(sha.ComputeHash(Utf8.GetBytes(game.Root.TrimEnd('\\').ToLowerInvariant()))).Replace("-", "");
                    using (var backups = new Fence(Path.Combine(parent, "Backups", generation, key)))
                    {
                        RootStatus(label, "pinned-target-root");
                        Observe(label + "/pending.json", "installer-pending-marker-observed", File(backups, "pending.json", label + "/pending.json"));
                        File(backups, "pending.json.lock", label + "/pending.json.lock");
                        int alias = 0;
                        foreach (string name in Scan(backups, GenerationNames, label + "/generations"))
                        {
                            string id = label + "/generation/" + (++alias).ToString("D2", CultureInfo.InvariantCulture);
                            try { using (var held = backups.Open(name, true)) File(backups, name + "/completed.json", id + "/completed.json"); }
                            catch { RootStatus(id, "unsafe-or-unreadable"); }
                        }
                        alias = 0;
                        foreach (string name in Scan(backups, EmergencyBackupNames, label + "/emergency"))
                        {
                            string id = label + "/emergency/" + (++alias).ToString("D2", CultureInfo.InvariantCulture);
                            try {
                                using (var held = backups.Open(name, true))
                                using (var emergency = new Fence(Path.Combine(backups.Root, name))) {
                                    foreach (string marker in Scan(emergency, EmergencyMarkers, id + "/markers"))
                                        File(emergency, marker, id + "/" + marker);
                                }
                            } catch { RootStatus(id, "unsafe-or-unreadable"); }
                        }
                    }
                }
                catch (FileNotFoundException) { RootStatus(label, "missing"); }
                catch (DirectoryNotFoundException) { RootStatus(label, "missing"); }
                catch { RootStatus(label, "unsafe-or-unreadable"); }
            }
            internal string Json(bool gameValid)
            {
                return "{\"schema\":1,\"contentsIncluded\":false,\"installationVerified\":false,\"gameMarkersValidated\":" + (gameValid ? "true" : "false")
                    + ",\"recoveryAuthenticated\":false,\"identities\":\"bundle-local-aliases\",\"observationsAreDiagnosis\":false,\"observedAt\":\"collection-time\",\"historyReconstructed\":false"
                    + ",\"expectedLaunchFiles\":[\"game/AstralParty_INT.exe\",\"game/BepInEx/plugins/BetterAstralParty/BetterAstralParty.dll\",\"game/BetterAstralParty.compatibility.json\",\"game/BetterAstralParty-Launcher.exe\"],\"hashReservedBytes\":" + reserved
                    + ",\"limits\":{\"directoryEntries\":512,\"matchingEntriesPerDirectory\":64,\"atomicFilesTotal\":64,\"fileBytes\":67108864,\"hashTotalBytes\":67108864},\"roots\":["
                    + String.Join(",", roots.ToArray()) + "],\"files\":[" + String.Join(",", files.ToArray()) + "],\"observations\":[" + String.Join(",", observations.ToArray()) + "]}\n";
            }
        }
        private static string CatalogHash(Opened file)
        {
            var buffer = new byte[16384]; long read = 0;
            using (var hash = SHA256.Create())
            {
                while (read < file.Length)
                {
                    int count = file.Stream.Read(buffer, 0, (int)Math.Min(buffer.Length, file.Length - read));
                    if (count == 0) return null;
                    hash.TransformBlock(buffer, 0, count, buffer, 0); read += count;
                }
                hash.TransformFinalBlock(buffer, 0, 0);
                FileInformation after; string path = FinalPath(file.Stream.SafeFileHandle);
                if (!GetFileInformationByHandle(file.Stream.SafeFileHandle, out after)
                    || ((long)after.SizeHigh << 32 | after.SizeLow) != file.Length
                    || DateTime.FromFileTimeUtc(((long)after.WriteHigh << 32) | after.WriteLow) != file.Modified
                    || (after.Attributes & 0x410) != 0 || after.Links != 1
                    || !String.Equals(path, Fence.IoPath(file.FullPath), StringComparison.OrdinalIgnoreCase)) return null;
                return BitConverter.ToString(hash.Hash).Replace("-", "");
            }
        }
        private static void ReadRecent(string path, string id, DateTime now, List<Row> rows, List<Payload> payloads, ref long raw, ref int output, MinimalDiagnosticProjection.ProjectionContext identities)
        {
            using (var root = TryRoot(path, rows, id))
            {
                if (root == null) return;
                var matches = new List<KeyValuePair<string, DateTime>>(); int scanned = 0, rejected = 0;
                try
                {
                    foreach (var candidate in Directory.EnumerateFileSystemEntries(Fence.IoPath(root.Root)))
                    {
                        if (++scanned > MaxDirectoryEntries) { rows.Add(new Row { Source = id, Status = "directory-scan-limit" }); break; }
                        string name = Path.GetFileName(candidate);
                        if (!Names.IsMatch(name)) continue;
                        try { using (var file = root.Open(name, false)) matches.Add(new KeyValuePair<string, DateTime>(name, file.Modified)); }
                        catch { rejected++; }
                    }
                }
                catch { rows.Add(new Row { Source = id, Status = "enumeration-unavailable" }); }
                if (rejected > 0) rows.Add(new Row { Source = id, Status = "unsafe-or-locked-candidates", RejectedCandidates = rejected });
                matches.Sort((a, b) => { int date = b.Value.CompareTo(a.Value); return date == 0 ? StringComparer.Ordinal.Compare(a.Key, b.Key) : date; });
                if (matches.Count == 0) rows.Add(new Row { Source = id, Status = "no-matching-files" });
                // Every Install.cmd run leaves a small bootstrap log: only the newest two are taken, so they never crowd out the error logs.
                int found = matches.Count, bootstraps = 0;
                matches.RemoveAll(match => match.Key.StartsWith("Bootstrap-", StringComparison.Ordinal) && ++bootstraps > 2);
                int taken = Math.Min(matches.Count, MaxRecentPerDirectory);
                for (int i = 0; i < taken; ++i)
                    Read(root, matches[i].Key, id + "/" + (i + 1).ToString("D2", CultureInfo.InvariantCulture), now, rows, payloads, ref raw, ref output, identities);
                if (found > taken) rows.Add(new Row { Source = id, Status = "recent-file-limit", Input = found - taken });
            }
        }
        private static readonly Regex EmptyValue = Pattern(@"[:=]\s*[""']?\s*\z");
        // Engine/loader logs: full text after line-level redaction; head and newest tail within fixed caps.
        private static bool RedactLines(TextReader reader, Row row, StringBuilder result, int max, ref int count, ref int lines, bool gamePayload, bool dropLast)
        {
            string line, next = reader.ReadLine();
            bool keyBlock = false, continuation = false, oversized = false, valueNext = false;
            while ((line = next) != null)
            {
                next = reader.ReadLine();
                if (next == null && dropLast) { row.Dropped++; break; } // Cut at the head boundary; the line may be partial.
                // An oversized line may hide a wrapped secret: skip it and what follows until a timestamp/level boundary.
                if (line.Length > 16384) { row.Dropped++; row.Truncated = true; oversized = true; continue; }
                line = Ansi.Replace(line.Normalize(NormalizationForm.FormKC), "");
                if (oversized && !Boundary.IsMatch(line)) { row.Dropped++; continue; }
                oversized = false;
                // Indented lines right after a secret continue it, a key with an empty value continues on the next line,
                // and key blocks run until their END marker.
                bool valueLine = valueNext; valueNext = false;
                if (continuation && !valueLine && (line.Length == 0 || !Char.IsWhiteSpace(line[0]))) continuation = false;
                bool secret = ErrorSecret.IsMatch(line);
                if (secret && line.IndexOf("-----BEGIN", StringComparison.OrdinalIgnoreCase) >= 0) keyBlock = true;
                string clean;
                if (keyBlock || continuation || valueLine || secret || gamePayload && GamePayload.IsMatch(line))
                {
                    row.Redacted++; clean = "[redacted]";
                    if (keyBlock && line.IndexOf("-----END", StringComparison.OrdinalIgnoreCase) >= 0) keyBlock = false;
                    if (secret) { continuation = true; valueNext = EmptyValue.IsMatch(line); }
                }
                else
                {
                    string paths = ErrorPath.Replace(line, ErrorPathAlias);
                    clean = RedactNames(ErrorPrivate.Replace(paths, "[redacted]"), null);
                    if (clean != line) row.Redacted++;
                }
                if (clean.Length > 2048) { clean = clean.Substring(0, 2048); row.Truncated = true; }
                foreach (char c in clean) if (Char.IsControl(c) && c != '\t') { clean = "[redacted]"; break; }
                if (++lines > MaxEngineLines || !AppendRecord(result, clean, row, max, ref count)) { row.Truncated = true; return false; }
            }
            return true;
        }
        private static StreamReader EngineReader(Stream stream, long length)
        {
            return new StreamReader(new LimitedStream(stream, length), new UTF8Encoding(false, false), true, 16384);
        }
        private static void ReadEngine(Fence root, string relative, string id, DateTime now, List<Row> rows, List<Payload> payloads, ref long engineRaw, ref int totalOutput)
        {
            var row = new Row { Source = id, Content = "redacted-full-log", SourceKind = "engine-log" }; rows.Add(row);
            try
            {
                using (var file = root.Open(relative, false))
                {
                    row.Input = file.Length; row.Modified = file.Modified.ToString("O", CultureInfo.InvariantCulture);
                    if (file.Modified < now.AddDays(-RecentDays)) { row.Status = "older-than-7-days"; return; }
                    if (file.Modified > now.AddDays(1)) { row.Status = "invalid-future-time"; return; }
                    if (payloads.Count >= MaxFiles || totalOutput >= MaxOutputBytes) { row.Status = "bundle-limit"; return; }
                    long head = Math.Min(file.Length, MaxEngineHeadBytes), tailStart = Math.Max(head, file.Length - MaxEngineTailBytes);
                    long read = head + (file.Length - tailStart);
                    if (engineRaw + read > 2L * MaxEngineInputBytes) { row.Status = "bundle-limit"; return; }
                    engineRaw += read;
                    var result = new StringBuilder(); int count = 0, lines = 0, max = Math.Min(MaxEngineOutputBytes, MaxOutputBytes - totalOutput);
                    bool more;
                    file.Stream.Position = 0;
                    using (var reader = EngineReader(file.Stream, head)) more = RedactLines(reader, row, result, max, ref count, ref lines, true, tailStart > head);
                    if (more && tailStart > head)
                    {
                        // The middle is omitted, never the newest lines; reading resumes on a line boundary.
                        row.Truncated = true;
                        more = AppendRecord(result, "[... " + (tailStart - head).ToString(CultureInfo.InvariantCulture) + " bytes omitted ...]", row, max, ref count);
                        file.Stream.Position = tailStart;
                        if (more) using (var reader = EngineReader(file.Stream, file.Length - tailStart)) { reader.ReadLine(); RedactLines(reader, row, result, max, ref count, ref lines, true, false); }
                    }
                    row.ReadBytes = read;
                    var clean = Utf8.GetBytes(result.ToString());
                    if (clean.Length == 0) { row.Status = "empty-log"; return; }
                    row.Output = clean.Length; row.Entry = "logs/" + id.Replace('/', '-') + ".log"; row.Status = "included";
                    payloads.Add(new Payload(row, clean)); totalOutput += clean.Length;
                }
            }
            catch (FileNotFoundException) { row.Status = "missing"; }
            catch (DirectoryNotFoundException) { row.Status = "missing"; }
            catch (RegexMatchTimeoutException) { row.Status = "filter-timeout"; }
            catch (ArgumentException) { row.Status = "unsafe-or-invalid-text"; }
            catch (UnauthorizedAccessException) { row.Status = "unsafe-or-denied"; }
            catch (IOException) { row.Status = "locked-or-unreadable"; }
            catch { row.Status = "read-failed"; }
        }
        // Plugin runtime text logs moved to the per-user runtime folder so removal or reinstallation keeps them.
        private static void ReadRuntimeLogs(string runtimeRoot, DateTime now, List<Row> rows, List<Payload> payloads, ref long raw, ref int totalOutput)
        {
            if (String.IsNullOrEmpty(runtimeRoot)) return;
            using (var root = TryRoot(Path.Combine(runtimeRoot, "Logs"), rows, "runtime-logs"))
            {
                if (root == null) return;
                string[] names = { "current.log", "current-overflow.log", "previous.log", "previous-overflow.log", "previous-2.log", "previous-3.log", "previous-4.log", "combat-mismatch.log", "combat-mismatch-previous.log" };
                string[] ids = { "runtime/diagnostics-current", "runtime/diagnostics-current-overflow", "runtime/diagnostics-previous", "runtime/diagnostics-previous-overflow", "runtime/diagnostics-previous-2", "runtime/diagnostics-previous-3", "runtime/diagnostics-previous-4", "runtime/combat-mismatch", "runtime/combat-mismatch-previous" };
                for (int i = 0; i < names.Length; ++i) Read(root, names[i], ids[i], now, rows, payloads, ref raw, ref totalOutput);
            }
        }
        // The shared loader's own [General] enabled value decides the Mod.cmd route; only that value is recorded.
        private static readonly Regex LoaderEnabled = Pattern(@"(?im)^\s*enabled\s*=\s*(true|false)\s*$");
        private static void ObserveLoaderSwitch(Fence game, List<Row> rows)
        {
            var row = new Row { Source = "loader/doorstop-enabled", Content = "single-setting", SourceKind = "loader-config" }; rows.Add(row);
            try
            {
                using (var file = game.Open("doorstop_config.ini", false))
                {
                    row.Input = file.Length; row.Modified = file.Modified.ToString("O", CultureInfo.InvariantCulture);
                    if (file.Length > 64 * 1024) { row.Status = "input-file-limit"; return; }
                    var bytes = new byte[(int)file.Length]; int used = 0;
                    while (used < bytes.Length) { int n = file.Stream.Read(bytes, used, bytes.Length - used); if (n == 0) break; used += n; }
                    var match = LoaderEnabled.Match(new UTF8Encoding(false, false).GetString(bytes, 0, used));
                    row.Status = match.Success ? "enabled-" + match.Groups[1].Value.ToLowerInvariant() : "enabled-not-found";
                }
            }
            catch (FileNotFoundException) { row.Status = "missing"; }
            catch { row.Status = "unavailable"; }
        }
        // Game hotfixes change GameAssembly.dll and data, not always the player executable; Steam's manifest names the build.
        private static readonly Regex SteamBuild = Pattern(@"""buildid""\s+""([0-9]{1,12})""");
        private static void ObserveGameBuild(Fence game, string gameRoot, List<Row> rows)
        {
            foreach (string name in new[] { "AstralParty_INT.exe", "GameAssembly.dll" })
            {
                var row = new Row { Source = "game/build/" + name, Content = "size-and-time", SourceKind = "game-build" }; rows.Add(row);
                try { using (var file = game.Open(name, false)) { row.Input = file.Length; row.Modified = file.Modified.ToString("O", CultureInfo.InvariantCulture); row.Status = "observed"; } }
                catch (FileNotFoundException) { row.Status = "missing"; }
                catch { row.Status = "unavailable"; }
            }
            var steam = new Row { Source = "game/build/steam-manifest", Content = "build-id-only", SourceKind = "game-build" }; rows.Add(steam);
            try
            {
                // <library>/steamapps/common/<game>/<INT folder>: the manifest sits three levels up.
                string library = Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(Fence.Canonical(gameRoot).TrimEnd('\\'))));
                using (var root = new Fence(library))
                using (var file = root.Open("appmanifest_2622000.acf", false))
                {
                    steam.Input = file.Length; steam.Modified = file.Modified.ToString("O", CultureInfo.InvariantCulture);
                    if (file.Length > 64 * 1024) { steam.Status = "input-file-limit"; return; }
                    var bytes = new byte[(int)file.Length]; int used = 0;
                    while (used < bytes.Length) { int n = file.Stream.Read(bytes, used, bytes.Length - used); if (n == 0) break; used += n; }
                    var match = SteamBuild.Match(new UTF8Encoding(false, false).GetString(bytes, 0, used));
                    steam.Status = match.Success ? "buildid-" + match.Groups[1].Value : "buildid-not-found";
                }
            }
            catch (FileNotFoundException) { steam.Status = "missing"; }
            catch (DirectoryNotFoundException) { steam.Status = "missing"; }
            catch { steam.Status = "unavailable"; }
        }
        // Bounded view so a growing log cannot extend the read past the snapshot length.
        private sealed class LimitedStream : Stream
        {
            private readonly Stream inner; private long left;
            internal LimitedStream(Stream source, long length) { inner = source; left = length; }
            public override int Read(byte[] buffer, int offset, int count)
            {
                if (left <= 0) return 0;
                int read = inner.Read(buffer, offset, (int)Math.Min(count, left)); left -= read; return read;
            }
            public override bool CanRead { get { return true; } }
            public override bool CanSeek { get { return false; } }
            public override bool CanWrite { get { return false; } }
            public override long Length { get { throw new NotSupportedException(); } }
            public override long Position { get { throw new NotSupportedException(); } set { throw new NotSupportedException(); } }
            public override void Flush() { }
            public override long Seek(long offset, SeekOrigin origin) { throw new NotSupportedException(); }
            public override void SetLength(long value) { throw new NotSupportedException(); }
            public override void Write(byte[] buffer, int offset, int count) { throw new NotSupportedException(); }
        }
        // Unity crash reports name the Windows account that ran the game.
        private static readonly Regex CrashRunBy = Pattern(@"(?im)\brun by [^\r\n]*");
        private static readonly Regex CrashFolder =Pattern(@"\ACrash_[0-9_-]{8,40}\z");
        // Unity crash handler folders: error.log text and the session Player.log; dumps contribute metadata only.
        private static void ReadCrashes(string crashRoot, DateTime now, List<Row> rows, List<Payload> payloads, ref long engineRaw, ref int totalOutput, MinimalDiagnosticProjection.ProjectionContext identities)
        {
            if (String.IsNullOrEmpty(crashRoot)) return;
            using (var root = TryRoot(crashRoot, rows, "crash-root"))
            {
                if (root == null) return;
                var folders = new List<KeyValuePair<string, DateTime>>(); int scanned = 0;
                try
                {
                    foreach (var candidate in Directory.EnumerateDirectories(Fence.IoPath(root.Root)))
                    {
                        if (++scanned > MaxDirectoryEntries) { rows.Add(new Row { Source = "crash", Status = "directory-scan-limit" }); break; }
                        string name = Path.GetFileName(candidate);
                        if (!CrashFolder.IsMatch(name)) continue;
                        try { using (var folder = root.Open(name, true)) if (folder.Modified >= now.AddDays(-RecentDays) && folder.Modified <= now.AddDays(1)) folders.Add(new KeyValuePair<string, DateTime>(name, folder.Modified)); }
                        catch { rows.Add(new Row { Source = "crash", Status = "unsafe-or-locked-candidates", RejectedCandidates = 1 }); }
                    }
                }
                catch { rows.Add(new Row { Source = "crash", Status = "enumeration-unavailable" }); return; }
                folders.Sort((a, b) => { int date = b.Value.CompareTo(a.Value); return date == 0 ? StringComparer.Ordinal.Compare(a.Key, b.Key) : date; });
                if (folders.Count == 0) rows.Add(new Row { Source = "crash", Status = "no-recent-crash-folders" });
                for (int i = 0; i < Math.Min(folders.Count, MaxCrashFolders); ++i)
                {
                    string id = "crash/" + (i + 1).ToString("D2", CultureInfo.InvariantCulture), folder = folders[i].Key;
                    var errorRow = new Row { Source = id + "/error-log", Content = "redacted-error-text", SourceKind = "unity-crash" }; rows.Add(errorRow);
                    try
                    {
                        using (var file = root.Open(folder + "/error.log", false))
                        {
                            errorRow.Input = file.Length; errorRow.Modified = file.Modified.ToString("O", CultureInfo.InvariantCulture);
                            if (file.Length > MaxCrashTextBytes) errorRow.Status = "input-file-limit";
                            else if (payloads.Count >= MaxFiles || totalOutput >= MaxOutputBytes) errorRow.Status = "bundle-limit";
                            else
                            {
                                var bytes = new byte[(int)file.Length]; int used = 0;
                                while (used < bytes.Length) { int n = file.Stream.Read(bytes, used, bytes.Length - used); if (n == 0) break; used += n; }
                                errorRow.ReadBytes = used;
                                string text = bytes.Length >= 2 && bytes[0] == 0xff && bytes[1] == 0xfe ? new UnicodeEncoding(false, false, false).GetString(bytes, 2, used - 2) : new UTF8Encoding(false, false).GetString(bytes, 0, used);
                                var clean = SanitizeError(CrashRunBy.Replace(text.Replace("\0", ""), "run by [redacted]"), errorRow, Math.Min(64 * 1024, MaxOutputBytes - totalOutput), identities);
                                if (clean.Length == 0) errorRow.Status = "no-allowed-records";
                                else { errorRow.Output = clean.Length; errorRow.Entry = "logs/" + id.Replace('/', '-') + "-error.log"; errorRow.Status = "included"; payloads.Add(new Payload(errorRow, clean)); totalOutput += clean.Length; }
                            }
                        }
                    }
                    catch (FileNotFoundException) { errorRow.Status = "missing"; }
                    catch (RegexMatchTimeoutException) { errorRow.Status = "filter-timeout"; }
                    catch (UnauthorizedAccessException) { errorRow.Status = "unsafe-or-denied"; }
                    catch (IOException) { errorRow.Status = "locked-or-unreadable"; }
                    catch { errorRow.Status = "read-failed"; }
                    ReadEngine(root, folder + "/Player.log", id + "/player", now, rows, payloads, ref engineRaw, ref totalOutput);
                    var dump = new Row { Source = id + "/dump", Content = "metadata-only", SourceKind = "unity-crash" }; rows.Add(dump);
                    try { using (var file = root.Open(folder + "/crash.dmp", false)) { dump.Input = file.Length; dump.Modified = file.Modified.ToString("O", CultureInfo.InvariantCulture); dump.Status = "metadata-only"; } }
                    catch (FileNotFoundException) { dump.Status = "missing"; }
                    catch { dump.Status = "unavailable"; }
                }
                if (folders.Count > MaxCrashFolders) rows.Add(new Row { Source = "crash", Status = "recent-file-limit", Input = folders.Count - MaxCrashFolders });
            }
        }
        private static readonly Regex EventProvider = Pattern(@"<Provider\s+Name=['""]([^'""<>]{1,128})['""]");
        private static readonly Regex EventNumber = Pattern(@"<EventID(?:\s[^>]{0,64})?>([0-9]{1,5})</EventID>");
        private static readonly Regex EventTime = Pattern(@"<TimeCreated\s+SystemTime=['""]([0-9T:.\-+Z]{10,40})['""]");
        private static readonly Regex EventData = Pattern(@"<Data(?:\s+Name=['""]([A-Za-z0-9_]{1,64})['""])?\s*(?:/>|>([^<]{0,32768})</Data>)");
        private static readonly Regex HexCode = Pattern(@"\A(?:0x)?[0-9A-Fa-f]{1,16}\z");
        private static readonly Regex ModuleName = Pattern(@"\A[A-Za-z0-9_.+-]{1,96}\.(?:dll|exe|DLL|EXE)\z");
        private static readonly Regex FileVersionText = Pattern(@"\A[0-9]{1,5}(?:\.[0-9]{1,5}){1,3}\z");
        private static string Field(Dictionary<string, string> data, string[] order, string name, int index)
        {
            string value;
            if (data.TryGetValue(name, out value)) return value;
            return index < order.Length ? order[index] : "";
        }
        private static string Allowed(string value, Regex pattern) { return value != null && pattern.IsMatch(value) ? value : "unknown"; }
        // Windows Application Error/Hang and .NET Runtime records for the game process only; typed fields, never dumps.
        private static string ProjectWindowsEvent(string xml, DateTime now, Row row, MinimalDiagnosticProjection.ProjectionContext identities)
        {
            // EvtRender output is flat, well-formed XML; fixed patterns avoid an XML/DTD parser dependency.
            if (xml == null || xml.Length > 262144) return null;
            var data = new Dictionary<string, string>(StringComparer.Ordinal); var order = new List<string>();
            var provider = EventProvider.Match(xml); var id = EventNumber.Match(xml); var created_ = EventTime.Match(xml);
            if (!provider.Success || !id.Success || !created_.Success) return null;
            string eventId = id.Groups[1].Value, time = created_.Groups[1].Value;
            foreach (Match item in EventData.Matches(xml))
            {
                string name = item.Groups[1].Value, value = System.Net.WebUtility.HtmlDecode(item.Groups[2].Value);
                order.Add(value); if (name.Length != 0 && !data.ContainsKey(name)) data.Add(name, value);
            }
            string providerName = System.Net.WebUtility.HtmlDecode(provider.Groups[1].Value);
            DateTime created;
            if (!DateTime.TryParse(time, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out created) || created < now.AddDays(-RecentDays)) return null;
            var values = order.ToArray(); string utc = created.ToString("O", CultureInfo.InvariantCulture);
            if ((providerName == "Application Error" && eventId == "1000") || (providerName == "Application Hang" && eventId == "1002"))
            {
                if (!String.Equals(Field(data, values, "AppName", 0), "AstralParty_INT.exe", StringComparison.OrdinalIgnoreCase)) return null;
                bool hang = providerName == "Application Hang";
                string module = hang ? "" : Field(data, values, "ModuleName", 3), modulePath = hang ? "" : Field(data, values, "ModulePath", 11);
                string kind = modulePath.Length == 0 ? "unknown" : Regex.IsMatch(modulePath, @"(?i)\\Windows\\(?:System32|SysWOW64|WinSxS)\\") ? "windows" : Regex.IsMatch(modulePath, @"(?i)\\steamapps\\common\\") ? "game-folder" : "other";
                return "{\"provider\":" + Quote(providerName) + ",\"eventId\":" + eventId + ",\"utc\":" + Quote(utc)
                    + ",\"appVersion\":" + Quote(Allowed(Field(data, values, "AppVersion", 1), FileVersionText))
                    + ",\"module\":" + Quote(hang ? "n/a" : Allowed(module, ModuleName)) + ",\"moduleVersion\":" + Quote(hang ? "n/a" : Allowed(Field(data, values, "ModuleVersion", 4), FileVersionText))
                    + ",\"exceptionCode\":" + Quote(hang ? "n/a" : Allowed(Field(data, values, "ExceptionCode", 6), HexCode)) + ",\"faultOffset\":" + Quote(hang ? "n/a" : Allowed(Field(data, values, "FaultingOffset", 7), HexCode))
                    + ",\"modulePathKind\":" + Quote(kind) + "}";
            }
            if (providerName == ".NET Runtime" && (eventId == "1025" || eventId == "1026"))
            {
                string text = String.Join("\n", values);
                if (text.IndexOf("AstralParty_INT.exe", StringComparison.OrdinalIgnoreCase) < 0) return null;
                var lines = text.Replace("\r", "").Split('\n'); if (lines.Length > 80) { Array.Resize(ref lines, 80); row.Truncated = true; }
                var clean = Utf8.GetString(SanitizeError(String.Join("\n", lines) + "\n", row, 16384, identities));
                return "{\"provider\":" + Quote(providerName) + ",\"eventId\":" + eventId + ",\"utc\":" + Quote(utc) + ",\"text\":" + Quote(clean) + "}";
            }
            return null;
        }
        private static void ReadWindowsEvents(Func<IList<string>> source, DateTime now, List<Row> rows, List<Payload> payloads, ref int totalOutput, MinimalDiagnosticProjection.ProjectionContext identities)
        {
            if (source == null) return;
            var row = new Row { Source = "windows/application-events", Content = "typed-event-fields", SourceKind = "windows-event-log" }; rows.Add(row);
            try
            {
                var records = source(); var kept = new List<string>();
                foreach (var xml in records)
                {
                    row.Input++;
                    string projected = null;
                    try { projected = ProjectWindowsEvent(xml, now, row, identities); } catch { row.Dropped++; continue; }
                    if (projected == null) { row.Dropped++; continue; }
                    if (kept.Count >= MaxWindowsEvents) { row.Truncated = true; break; }
                    kept.Add(projected); row.Projected++;
                }
                if (kept.Count == 0) { row.Status = "no-matching-events"; return; }
                var bytes = Utf8.GetBytes(String.Join("\n", kept.ToArray()) + "\n");
                if (payloads.Count >= MaxFiles || totalOutput + bytes.Length > MaxOutputBytes) { row.Status = "bundle-limit"; return; }
                row.Output = bytes.Length; row.Entry = "logs/windows-application-events.jsonl"; row.Status = "included";
                payloads.Add(new Payload(row, bytes)); totalOutput += bytes.Length;
            }
            catch { row.Status = "unavailable"; }
        }
        // Stage ladder written by the plugin: fixed tokens only, so it is reserialized line by line.
        private static readonly Regex StageLine = Pattern(@"\A\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:\.\d{1,7})?Z (?:session=[0-9a-f]{32} )?(?:version=[0-9A-Za-z.+-]{1,64} )?stage=[A-Za-z]{1,40}(?: outcome=[A-Za-z]{1,24})?(?: count=[0-9]{1,6})?\z");
        private static void ReadStageLadder(string runtimeRoot, DateTime now, List<Row> rows, List<Payload> payloads, ref long raw, ref int totalOutput)
        {
            if (String.IsNullOrEmpty(runtimeRoot)) return;
            using (var root = TryRoot(runtimeRoot, rows, "runtime-root"))
            {
                if (root == null) return;
                var request = new Row { Source = "runtime/mod-launch-request", Content = "metadata-only", SourceKind = "launch-request" }; rows.Add(request);
                try { using (var file = root.Open("mod-launch.request", false)) { request.Input = file.Length; request.Modified = file.Modified.ToString("O", CultureInfo.InvariantCulture); request.Status = "pending"; } }
                catch (FileNotFoundException) { request.Status = "absent"; }
                catch { request.Status = "unavailable"; }
                foreach (var name in new[] { "stages-current.log", "stages-previous.log", "safe-mode.state", "launch-decision.state", "manual-install-notice.state" })
                {
                    var row = new Row { Source = "runtime/" + name.Replace(".log", "").Replace(".state", "-state"), Content = "fixed-stage-tokens" }; rows.Add(row);
                    try
                    {
                        using (var file = root.Open(name, false))
                        {
                            row.Input = file.Length; row.Modified = file.Modified.ToString("O", CultureInfo.InvariantCulture);
                            if (file.Length > 256 * 1024) { row.Status = "input-file-limit"; continue; }
                            if (payloads.Count >= MaxFiles || totalOutput >= MaxOutputBytes) { row.Status = "bundle-limit"; continue; }
                            var bytes = new byte[(int)file.Length]; int used = 0;
                            while (used < bytes.Length) { int n = file.Stream.Read(bytes, used, bytes.Length - used); if (n == 0) break; used += n; }
                            raw += used; row.ReadBytes = used;
                            var result = new StringBuilder();
                            foreach (var line in Encoding.ASCII.GetString(bytes, 0, used).Replace("\r", "").Split('\n'))
                            {
                                if (line.Length == 0) continue;
                                if (StageLine.IsMatch(line) || name.EndsWith(".state", StringComparison.Ordinal) && Regex.IsMatch(line, @"\A[a-z-]{1,32}=[0-9A-Za-z.+:-]{0,64}\z", RegexOptions.CultureInvariant)) { result.Append(line).Append('\n'); row.Projected++; }
                                else row.Dropped++;
                            }
                            var clean = Utf8.GetBytes(result.ToString());
                            if (clean.Length == 0) { row.Status = "no-allowed-records"; continue; }
                            row.Output = clean.Length; row.Entry = "logs/" + row.Source.Replace('/', '-') + ".log"; row.Status = "included";
                            payloads.Add(new Payload(row, clean)); totalOutput += clean.Length;
                        }
                    }
                    catch (FileNotFoundException) { row.Status = "missing"; }
                    catch (UnauthorizedAccessException) { row.Status = "unsafe-or-denied"; }
                    catch (IOException) { row.Status = "locked-or-unreadable"; }
                    catch { row.Status = "read-failed"; }
                }
            }
        }
        private const string PluginInventoryUnavailable = "{\"schema\":1,\"status\":\"unavailable\",\"contentsIncluded\":false,\"plugins\":[]}\n";
        private static readonly Regex InventoryName = Pattern(@"\A[A-Za-z0-9 _.+()\[\]-]{1,96}\z");
        // Other mods by file name, size, SHA-256 and declared version; contents are never read beyond hashing.
        private static string PluginInventory(Fence game)
        {
            var entries = new List<string>(); int scanned = 0; bool limited = false;
            foreach (var top in new[] { "BepInEx/plugins", "BepInEx/patchers" })
            {
                var pending = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>(top, 0) };
                while (pending.Count > 0 && !limited)
                {
                    var current = pending[0]; pending.RemoveAt(0);
                    string[] children;
                    try { using (game.Open(current.Key, true)) { } children = Directory.GetFileSystemEntries(Fence.IoPath(Path.Combine(game.Root, current.Key.Replace('/', '\\')))); }
                    catch { continue; }
                    Array.Sort(children, StringComparer.Ordinal);
                    foreach (var child in children)
                    {
                        if (++scanned > MaxDirectoryEntries) { limited = true; break; }
                        string name = Path.GetFileName(child), relative = current.Key + "/" + name;
                        if (!InventoryName.IsMatch(name)) continue;
                        if (Directory.Exists(child)) { if (current.Value < 3) pending.Add(new KeyValuePair<string, int>(relative, current.Value + 1)); continue; }
                        if (!name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)) continue;
                        if (entries.Count >= MaxPluginInventory) { limited = true; break; }
                        try
                        {
                            using (var file = game.Open(relative, false, true))
                            {
                                string hash = file.Length <= 32 * 1024 * 1024 ? CatalogHash(file) : null;
                                string version = "unknown";
                                try { var info = FileVersionInfo.GetVersionInfo(file.FullPath); if (FileVersionText.IsMatch(info.FileVersion ?? "")) version = info.FileVersion; } catch { }
                                entries.Add("{\"path\":" + Quote(relative.Substring("BepInEx/".Length)) + ",\"bytes\":" + file.Length.ToString(CultureInfo.InvariantCulture)
                                    + ",\"sha256\":" + (hash == null ? "null" : Quote(hash)) + ",\"fileVersion\":" + Quote(version) + "}");
                            }
                        }
                        catch { entries.Add("{\"path\":" + Quote(relative.Substring("BepInEx/".Length)) + ",\"status\":\"unreadable\"}"); }
                    }
                }
            }
            string loader = "unknown";
            try { using (var core = game.Open("BepInEx/core/BepInEx.Core.dll", false, true)) { var info = FileVersionInfo.GetVersionInfo(core.FullPath); var text = info.ProductVersion ?? ""; if (Regex.IsMatch(text, @"\A[0-9A-Za-z.+-]{1,64}\z", RegexOptions.CultureInvariant)) loader = text; } }
            catch { }
            return "{\"schema\":1,\"status\":\"collected\",\"contentsIncluded\":false,\"limited\":" + (limited ? "true" : "false") + ",\"loaderVersion\":" + Quote(loader)
                + ",\"windowsBuild\":" + Quote(WindowsBuild()) + ",\"plugins\":[" + String.Join(",", entries.ToArray()) + "]}\n";
        }
        [StructLayout(LayoutKind.Sequential)]
        private struct OsVersionInfo { internal int Size, Major, Minor, Build, Platform; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] internal string ServicePack; }
        [DllImport("ntdll.dll", CharSet = CharSet.Unicode)]
        private static extern int RtlGetVersion(ref OsVersionInfo info);
        private static string WindowsBuild()
        {
            try { var info = new OsVersionInfo { Size = Marshal.SizeOf(typeof(OsVersionInfo)) }; if (RtlGetVersion(ref info) == 0) return info.Major + "." + info.Minor + "." + info.Build; }
            catch { }
            return "unknown";
        }
        [DllImport("wevtapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr EvtQuery(IntPtr session, string path, string query, int flags);
        [DllImport("wevtapi.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool EvtNext(IntPtr results, int size, [Out] IntPtr[] events, int timeout, int flags, out int returned);
        [DllImport("wevtapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool EvtRender(IntPtr context, IntPtr fragment, int flags, int size, IntPtr buffer, out int used, out int properties);
        [DllImport("wevtapi.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool EvtClose(IntPtr handle);
        // Newest-first Application log query, bounded to the providers the projection accepts.
        public static IList<string> QueryWindowsEvents()
        {
            var result = new List<string>();
            const string query = "*[System[(Provider[@Name='Application Error'] or Provider[@Name='Application Hang'] or Provider[@Name='.NET Runtime']) and TimeCreated[timediff(@SystemTime) <= 604800000]]]";
            IntPtr handle = EvtQuery(IntPtr.Zero, "Application", query, 0x1 | 0x200);
            if (handle == IntPtr.Zero) return result;
            try
            {
                var batch = new IntPtr[16];
                while (result.Count < 64)
                {
                    int returned;
                    if (!EvtNext(handle, batch.Length, batch, 1000, 0, out returned) || returned == 0) break;
                    for (int i = 0; i < returned; ++i)
                    {
                        try
                        {
                            int used, properties;
                            EvtRender(IntPtr.Zero, batch[i], 1, 0, IntPtr.Zero, out used, out properties);
                            if (used <= 0 || used > 262144) continue;
                            IntPtr buffer = Marshal.AllocHGlobal(used);
                            try { if (EvtRender(IntPtr.Zero, batch[i], 1, used, buffer, out used, out properties)) result.Add(Marshal.PtrToStringUni(buffer)); }
                            finally { Marshal.FreeHGlobal(buffer); }
                        }
                        finally { EvtClose(batch[i]); }
                    }
                }
            }
            finally { EvtClose(handle); }
            return result;
        }
        private static void Read(Fence root, string relative, string id, DateTime now, List<Row> rows, List<Payload> payloads, ref long raw, ref int totalOutput, MinimalDiagnosticProjection.ProjectionContext identities = null)
        {
            var row = new Row { Source = id }; rows.Add(row);
            if (Names.IsMatch(relative)) row.SourceKind = relative.StartsWith("Launch-", StringComparison.Ordinal) ? "launcher-error"
                : relative.StartsWith("Bootstrap-", StringComparison.Ordinal) ? "bootstrap-error" : "installer-uninstaller-error";
            try
            {
                using (var file = root.Open(relative, false))
                {
                    row.Input = file.Length; row.Modified = file.Modified.ToString("O", CultureInfo.InvariantCulture);
                    // General engine/loader logs can contain game/chat/auth payloads. Do not read their contents.
                    if (id.StartsWith("unity/", StringComparison.Ordinal) || id == "loader/log-output") { row.Status = "metadata-only"; return; }
                    if (file.Modified < now.AddDays(-RecentDays)) { row.Status = "older-than-7-days"; return; }
                    if (file.Modified > now.AddDays(1)) { row.Status = "invalid-future-time"; return; }
                    if (row.Input > (id.StartsWith("runtime/", StringComparison.Ordinal) ? MaxRuntimeLogBytes : MaxInputFileBytes)) { row.Status = "input-file-limit"; return; }
                    if (raw + row.Input > MaxInputBytes || payloads.Count >= MaxFiles || totalOutput >= MaxOutputBytes) { row.Status = "bundle-limit"; return; }
                    raw += row.Input; var bytes = new byte[(int)row.Input]; int used = 0;
                    while (used < bytes.Length) { int n = file.Stream.Read(bytes, used, bytes.Length - used); if (n == 0) break; used += n; }
                    row.ReadBytes = used;
                    row.Changing = used != bytes.Length || file.Stream.Length != row.Input;
                    FileInformation after;
                    if (!GetFileInformationByHandle(file.Stream.SafeFileHandle, out after)
                        || DateTime.FromFileTimeUtc(((long)after.WriteHigh << 32) | after.WriteLow) != file.Modified) row.Changing = true;
                    if (!String.Equals(FinalPath(file.Stream.SafeFileHandle), Fence.IoPath(file.FullPath), StringComparison.OrdinalIgnoreCase)) row.Changing = true;
                    if (used != bytes.Length) { row.Status = "changed-during-read"; return; }
                    string text;
                    if (bytes.Length >= 2 && bytes[0] == 0xff && bytes[1] == 0xfe) text = new UnicodeEncoding(false, false, true).GetString(bytes, 2, bytes.Length - 2);
                    else
                    {
                        int bom = bytes.Length >= 3 && bytes[0] == 0xef && bytes[1] == 0xbb && bytes[2] == 0xbf ? 3 : 0;
                        text = Utf8.GetString(bytes, bom, bytes.Length - bom);
                    }
                    Array.Clear(bytes, 0, bytes.Length);
                    text = text.Replace("\0", ""); // A power cut can leave NULs in an otherwise readable log.
                    byte[] clean;
                    if (id.StartsWith("game/minimal-", StringComparison.Ordinal))
                    {
                        int accepted, dropped; bool truncated; Dictionary<string, int> reasons;
                        clean = MinimalDiagnosticProjection.ProjectText(text, Math.Min(MaxOutputFileBytes, MaxOutputBytes - totalOutput), identities, out accepted, out dropped, out truncated, out reasons);
                        row.Projected = accepted; row.Dropped = dropped; row.Truncated = truncated; row.Rejections = reasons;
                    }
                    else if (id == "game/compatibility" || id == "game/launch-error" || Names.IsMatch(relative))
                    {
                        row.Content = "redacted-error-text";
                        clean = SanitizeError(text, row, Math.Min(MaxOutputFileBytes, MaxOutputBytes - totalOutput), identities);
                    }
                    else if (id.StartsWith("game/diagnostics-", StringComparison.Ordinal) || id.StartsWith("game/combat-", StringComparison.Ordinal) || id.StartsWith("runtime/", StringComparison.Ordinal))
                    {
                        // Full text; card/hand/chat preview lines are still hidden as a whole, as in game logs.
                        row.Content = "redacted-full-log";
                        var full = new StringBuilder(); int fullCount = 0, fullLines = 0;
                        // A running writer may be mid-record: an unfinished final line is omitted and counted.
                        using (var reader = new StringReader(text)) RedactLines(reader, row, full, MaxRuntimeLogBytes, ref fullCount, ref fullLines, true, text.Length != 0 && text[text.Length - 1] != '\n');
                        clean = Utf8.GetBytes(full.ToString());
                    }
                    else clean = Sanitize(text, row, Math.Min(MaxOutputFileBytes, MaxOutputBytes - totalOutput));
                    if (clean.Length == 0) { row.Status = row.Truncated ? "output-limit" : "metadata-only-no-allowed-records"; return; }
                    row.Output = clean.Length; row.Entry = "logs/" + id.Replace('/', '-') + ".log"; row.Status = "included";
                    payloads.Add(new Payload(row, clean)); totalOutput += clean.Length;
                }
            }
            catch (FileNotFoundException) { row.Status = "missing"; }
            catch (DirectoryNotFoundException) { row.Status = "missing"; }
            catch (DecoderFallbackException) { row.Status = "invalid-text"; }
            catch (RegexMatchTimeoutException) { row.Status = "filter-timeout"; }
            catch (ArgumentException) { row.Status = "unsafe-or-invalid-text"; }
            catch (UnauthorizedAccessException) { row.Status = "unsafe-or-denied"; }
            catch (IOException) { row.Status = "locked-or-unreadable"; }
            catch { row.Status = "read-failed"; }
        }
        private static readonly Regex GamePayload = Pattern(@"(?i)(?:cardEffect|cardCounter|koMinimum\.content|\b(?:card|cards|hand|deck|chat|messageText|heroId|passives|buffId|playerName)\b)");
        private static readonly Regex RecordTime = Pattern(@"\A(?<time>\d{4}-\d{2}-\d{2}T[^|]{8,45}) \| (?<body>.*)\z");
        private static readonly Regex CombatPrefix = Pattern(@"\Acombat=[0-9a-f]{12}-[0-9]{1,6}; ");
        private static readonly Regex Number = Pattern(@"\A-?[0-9]{1,7}(?:\.[0-9]{1,6})?\z");
        private static readonly Regex Version = Pattern(MinimalDiagnosticProjection.VersionPattern + @"|\A[0-9]{1,5}(?:\.[0-9]{1,5}){3}\z");
        private static readonly string[] ErrorTypes = { "System.NullReferenceException", "System.InvalidOperationException", "System.InvalidCastException", "System.ArgumentException", "System.ArgumentNullException", "System.IO.IOException", "System.IO.FileNotFoundException", "System.IO.DirectoryNotFoundException", "System.UnauthorizedAccessException", "System.TypeLoadException", "System.MissingFieldException", "System.MissingMethodException", "System.TimeoutException", "System.Security.SecurityException", "System.NotSupportedException", "System.ObjectDisposedException" };
        private static readonly string[] Actions = { "Close", "Features", "General", "Language", "Diagnostics", "DiagnosticsOpen", "DiagnosticsCollect", "MuteUnfocused", "InputAttention", "UpdateAuth", "UpdateSignOut", "UpdateChannel", "UpdateCheck", "UpdateDownload", "AutoDownload", "AfterExit", "UpdateGet", "UpdateCancel", "Enabled", "Details", "KoMinimum", "Names", "CardPopups", "BattleStatus", "ShushuShield", "FieldBuffs", "HandLayout", "ScaleMinus", "ScalePlus", "OpacityMinus", "OpacityPlus", "FieldZoom", "MatchFocus", "AutoThanks", "CardTargetButtons", "CharacterGuide", "CharacterRoles", "IndicatorFade", "IndicatorHide", "CounterSound", "CounterAnimation", "SuppressNotices", "PingFocus", "UpdateNotifications", "AutomaticChecks", "ShushuShieldRestrictions", "FinalDamage", "ActionAdvice", "AdviceDetails", "KoDiceTarget", "NameStyle", "PingDetails", "PlayerIndicators", "GroupHand", "PrepSkillInfo", "ShushuDefendLock" };
        private static bool In(string value, string[] values) { return Array.IndexOf(values, value) >= 0; }
        private static string Fields(string eventName, string body, string numericKeys, string booleanKeys)
        {
            var result = new StringBuilder(eventName);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var part in body.Split(';'))
            {
                int equal = part.IndexOf('='); if (equal < 1) continue;
                string key = part.Substring(0, equal).Trim(), value = part.Substring(equal + 1).Trim();
                if (!seen.Add(key)) continue;
                bool b;
                if (In(key, numericKeys.Split(',')) && Number.IsMatch(value)) result.Append("; ").Append(key).Append('=').Append(value);
                else if (In(key, booleanKeys.Split(',')) && Boolean.TryParse(value, out b)) result.Append("; ").Append(key).Append('=').Append(b ? "true" : "false");
            }
            return seen.Count > 0 && result.Length > eventName.Length ? result.ToString() : null;
        }
        private static string Project(string line, string source, out bool fixedAction)
        {
            fixedAction = false;
            // No unknown free text is exported. Values are parsed and reserialized from fixed fields.
            string time = ""; var timed = RecordTime.Match(line);
            if (timed.Success)
            {
                DateTimeOffset stamp;
                if (!DateTimeOffset.TryParse(timed.Groups["time"].Value, CultureInfo.InvariantCulture, DateTimeStyles.None, out stamp)) return null;
                time = stamp.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture) + " | ";
                line = timed.Groups["body"].Value;
            }
            if (line.StartsWith("latest ", StringComparison.Ordinal)) { time = ""; line = line.Substring(7); }
            line = CombatPrefix.Replace(line, "");
            string projected = null;
            bool mod = source.StartsWith("game/diagnostics-", StringComparison.Ordinal) || source.StartsWith("game/combat-mismatch", StringComparison.Ordinal);
            if (mod)
            {
                foreach (var literal in new[] { "patches begin", "patches complete", "home menu create begin", "home menu create complete", "battle status create complete", "nativeCrash scan complete" })
                    if (line == literal) projected = literal;
                foreach (var state in new[] { "ON", "OFF", "CONTINUE" })
                    if (line == "diagnostics " + state || line.StartsWith("diagnostics " + state + " | ", StringComparison.Ordinal))
                    {
                        projected = "diagnostics=" + state;
                        var logged = Regex.Match(line, @"\bmod=([^;]{1,40})(?:;|$)", RegexOptions.CultureInvariant);
                        if (logged.Success && Version.IsMatch(logged.Groups[1].Value)) projected += "; loggedModVersion=" + logged.Groups[1].Value;
                    }
                foreach (var gate in new[] { "home=visible", "home=hidden", "settingsPanel=open", "settingsPanel=closed", "pvpSafety=active", "pvpSafety=initializing", "pvpSafety=suspended", "fightReady=ready", "fightReady=waiting-content", "fightReady=waiting-step", "fightStep=hidden", "field.gate=scan", "field.focus=True", "field.focus=False", "audio.focusMute=True", "audio.focusMute=False", "inputAttention=waiting", "inputAttention=stopped" })
                    if (line == gate) projected = gate;
                if (Regex.IsMatch(line, @"\AfightStep=(?:[0-9]|1[0-9])\z")) projected = line;
                foreach (var phase in new[] { "begin", "complete" })
                    foreach (var action in Actions)
                        if (line == "settingsAction " + phase + "=" + action) { projected = "settingsAction; phase=" + phase + "; action=" + action; fixedAction = true; }
                if (line.StartsWith("performance ", StringComparison.Ordinal)) projected = Fields("performance", line.Substring(12), "frames,ui_avg_ms,ui_max_ms,gameui_max_ms,popup_max_ms,status_max_ms,managed_bytes_per_frame,game_frame_max_ms,game_frames_ge50ms,game_frame_avg_ms", "");
                if (line.StartsWith("performance_field ", StringComparison.Ordinal)) projected = Fields("performance_field", line.Substring(18), "tick_avg_ms,tick_max_ms,plates_max,effects_max,monster_plates_max", "native_layout_excluded");
                if (line.StartsWith("performance_hand ", StringComparison.Ordinal)) projected = Fields("performance_hand", line.Substring(17), "tick_avg_ms,tick_max_ms,managed_bytes_per_frame", "native_layout_excluded");
                if (line.StartsWith("combat.inputs=", StringComparison.Ordinal)) projected = Fields("public-inputs", line.Substring(14), "hp,attackMin,attackMax,defenseMin,defenseMax", "");
                if (line.StartsWith("combatVisible=", StringComparison.Ordinal)) projected = Fields("public-visible", line.Substring(14), "step,defender_hp,attacker_hp,attack_point,defense_point", "");
                if (line.StartsWith("phase=", StringComparison.Ordinal)) projected = Fields("public-phase", line, "phase", "");
                if (line.StartsWith("begin ", StringComparison.Ordinal)) projected = Fields("public-combat-begin", line.Substring(6), "role", "partial");
                if (line.StartsWith("prediction ", StringComparison.Ordinal)) projected = Fields("public-prediction", line.Substring(11), "before,atk,def,attackDie,damage", "dodge");
                if (line.StartsWith("damage.result ", StringComparison.Ordinal)) projected = Fields("public-hp-result", line.Substring(14), "before,predictedDamage,expectedHP,observedHP,expectedDisplayHP", "monsterDefeatPresentation,hpMismatch,overkillUnverifiable");
                if (line.StartsWith("settings=", StringComparison.Ordinal)) projected = Fields("settings-subset", line.Substring(9), "scale,opacity", "advice,details,koMinimum,names,cardPopups,battleStatus,shushuShield,fieldBuffs,fieldZoom,matchFocus,muteUnfocused");
                if (line.StartsWith("settings.features=", StringComparison.Ordinal)) projected = Fields("settings-features", line.Substring(18), "", "autoThanks,cardTargetButtons,characterGuide,characterRoles,indicatorFade,indicatorHide,diceLock,counterSound,counterAnimation,suppressNotices,pingFocus,updateNotifications,automaticChecks,shushuShieldRestrictions,finalDamage");
            }
            else if (source == "game/compatibility")
            {
                if (line == "Allowed: True") projected = "compatibility; allowed=true";
                if (line == "Allowed: False") projected = "compatibility; allowed=false";
                foreach (var role in new[] { "game", "loader", "catalog", "interop" }) if (line.StartsWith("Changed [" + role + "]:", StringComparison.Ordinal)) projected = "compatibility; changedRole=" + role;
            }
            else // Installer/launcher sources: fixed markers and strict metadata fields only.
            {
                foreach (var code in new[] { "BAP-LAUNCH-FAILED", "BAP-INSTALL-FAILED" }) if (line == code || line == "Code: " + code) projected = "failure; code=" + code;
                if (line == "BAP-LAUNCH-OBSERVATION") projected = "observation; code=BAP-LAUNCH-OBSERVATION";
                if (line.StartsWith("Version: ", StringComparison.Ordinal) && Version.IsMatch(line.Substring(9))) projected = "failure; version=" + line.Substring(9);
                if (line.StartsWith("ErrorType: ", StringComparison.Ordinal) && In(line.Substring(11), ErrorTypes)) projected = "failure; errorType=" + line.Substring(11);
                foreach (var stage in new[] { "Compatibility validation", "File transaction", "Helper bootstrap", "Helper preparation", "Steam shortcut", "Uninstallation", "Preflight", "Bootstrap", "Backup", "Rollback", "Installation" })
                    if (line == "Stage: " + stage) projected = "failure; stage=" + stage.Replace(' ', '-');
            }
            return projected == null ? null : time + projected;
        }
        private sealed class LegacyError
        {
            internal string Time, Type, Class, Feature, LegacyFeature, Site = "Unknown";
            internal int Frames;
            internal string Render() { return Time + "managed-error; type=" + Type + "; error_type=" + Class
                + "; feature=" + Feature + "; legacy_feature=" + LegacyFeature + "; error_site=" + Site; }
        }
        private static LegacyError ParseError(string line, string source)
        {
            if (!(source.StartsWith("game/diagnostics-", StringComparison.Ordinal) || source.StartsWith("game/combat-mismatch", StringComparison.Ordinal))) return null;
            string time = ""; var timed = RecordTime.Match(line);
            if (timed.Success)
            {
                DateTimeOffset stamp;
                if (!DateTimeOffset.TryParse(timed.Groups["time"].Value, CultureInfo.InvariantCulture, DateTimeStyles.None, out stamp)) return null;
                time = stamp.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture) + " | ";
                line = timed.Groups["body"].Value;
            }
            if (line.StartsWith("latest ", StringComparison.Ordinal)) { time = ""; line = line.Substring(7); }
            line = CombatPrefix.Replace(line, "");
            if (!line.StartsWith("error.", StringComparison.Ordinal)) return null;
            int eq = line.IndexOf('='); if (eq < 7) return null;
            // Raw labels/type names are lookup keys only, never export values.
            string label = line.Substring(6, eq - 6), rawType = line.Substring(eq + 1);
            string type = "Unknown", errorClass = "Unknown", feature = "Unknown", legacy = "Unknown";
            if (In(rawType, ErrorTypes)) { type = rawType; errorClass = rawType.Substring(rawType.LastIndexOf('.') + 1); }
            if (errorClass == "ArgumentNullException") errorClass = "ArgumentException";
            foreach (var pair in new[] {
                "System.Threading.Tasks.TaskCanceledException|OperationCanceledException", "System.OperationCanceledException|OperationCanceledException",
                "System.FormatException|FormatException", "System.AggregateException|AggregateException", "System.Net.Http.HttpRequestException|HttpRequestException",
                "BetterAstralParty.Updating.UpdateValidationException|UpdateValidationException", "BetterAstralParty.Updating.ApplySafetyException|ApplySafetyException",
                "BetterAstralParty.AutomaticUpdateException|AutomaticUpdateException", "BetterAstralParty.ReleaseInputRejectedException|ReleaseInputRejectedException",
                "BetterAstralParty.ReleaseUpdates+CheckFailure|ReleaseMetadataFailure", "BetterAstralParty.Updating.UpdateDownloads+DownloadFailure|DownloadFailure" })
            {
                var parts = pair.Split('|'); if (rawType == parts[0]) { errorClass = parts[1]; type = errorClass; }
            }
            foreach (var pair in new[] {
                "shushuShield|PublicCombat|ShushuShield", "status|PublicCombat|BattleStatus", "bridge|PublicCombat|Bridge",
                "ModUi|CoreUi|ModUi", "SettingsInputTrace|Settings|SettingsInputTrace", "GameUi|CoreUi|GameUi",
                "FieldBuff.inspect|PublicCombat|FieldBuffInspect", "FieldNickname.font|CoreUi|FieldNameFont", "FocusAudio|CoreUi|FocusAudio",
                "combatSnapshot|PublicCombat|CombatSnapshot", "UpdateNotification.cleanup|Notices|UpdateNotificationCleanup",
                "PvpSafety|PublicCombat|PvpSafety", "PvpSafety.cleanup|PublicCombat|PvpSafetyCleanup",
                "nativeCrashScan|Loader|NativeCrashScan", "patches|Loader|Patches", "CardDiceUi.Final|PublicCombat|CardDiceFinal",
                "RemainingHpUi|PublicCombat|RemainingHp", "FinalDamageUi|PublicCombat|RemainingHp", "DamageUi.Animate|PublicCombat|DamageAnimate", "DamageUi.PollFinalPoints|PublicCombat|DamagePoll" })
            {
                var parts = pair.Split('|'); if (label == parts[0]) { feature = parts[1]; legacy = parts[2]; }
            }
            if (label.StartsWith("settingsAction.", StringComparison.Ordinal) && In(label.Substring(15), Actions)) { feature = "Settings"; legacy = "SettingsAction"; }
            // Exact keys audited from Compatibility.Block callsites/constants, not implementation type names.
            foreach (var code in new[] {
                "ShushuShield|PublicCombat|CompatibilityShushuShield",
                "BattleStatus|PublicCombat|CompatibilityBattleStatus",
                "FieldBuffs|PublicCombat|CompatibilityFieldBuffs",
                "Enabled|PublicCombat|CompatibilityEnabled",
                "HandLayout|HandLayout|CompatibilityHandLayout",
                "CardPopups|CoreUi|CompatibilityCardPopups",
                "CardTargetButtons|CoreUi|CompatibilityCardTargetButtons",
                "CharacterGuide|CoreUi|CompatibilityCharacterGuide",
                "Names|CoreUi|CompatibilityNames",
                "MuteUnfocused|CoreUi|CompatibilityMuteUnfocused",
                "InputAttention|CoreUi|CompatibilityInputAttention",
                "PingFocus|CoreUi|CompatibilityPingFocus",
                "CoreUi|CoreUi|CompatibilityCoreUi",
                "UpdateNotification|Notices|CompatibilityUpdateNotification",
                "Notices|Notices|CompatibilityNotices",
                // The same breakers under their 2026.11.2-dev.45 names; the old names stay for earlier logs.
                "ActionAdvice|PublicCombat|CompatibilityEnabled",
                "PlayerIndicators|PublicCombat|CompatibilityFieldBuffs",
                "GroupHand|HandLayout|CompatibilityHandLayout",
                "PingDetails|CoreUi|CompatibilityCardPopups",
                "PrepSkillInfo|CoreUi|CompatibilityCharacterGuide",
                "NameStyle|CoreUi|CompatibilityNames"
            })
            {
                var parts = code.Split('|');
                if (label == "Compatibility." + parts[0]) { feature = parts[1]; legacy = parts[2]; }
            }
            return new LegacyError { Time = time, Type = type, Class = errorClass, Feature = feature, LegacyFeature = legacy };
        }
        private static string ErrorSite(string frame)
        {
            // Match only exact owned anchors. No stack, method parameters, files or line numbers leave this method.
            var match = Regex.Match(frame, @"\A\s*at BetterAstralParty\.(?<owner>[A-Za-z.]+)\.(?<method>[A-Za-z]+)\(", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(200));
            if (!match.Success) return "Unknown";
            string owner = match.Groups["owner"].Value, method = match.Groups["method"].Value;
            foreach (var anchor in new[] { "Plugin|Load|PluginLoad", "Plugin|LoadCore|PluginLoad", "Plugin|RecordSettings|PluginSettings",
                "ModUi|Tick|ModUiTick", "ModUi|Apply|ModUiApply", "ModUi|ApplyCore|ModUiApply", "CardUi|Update|CardUiUpdate", "CardDiceUi|Show|CardDiceShow",
                "ReleaseUpdates|ReadAsync|ReleaseMetadata", "ReleaseUpdates|ReadPageAsync|ReleaseMetadata", "Updating.UpdateDownloads|Read|UpdateDownload", "Updating.UpdateDownloads|Asset|UpdateDownload",
                "AutomaticUpdates|Tick|CoordinatorTick", "PrivateReleaseSession|Poll|CredentialPoll", "PrivateReleaseSession|PollCore|CredentialPoll",
                "Updating.UpdateHelperService|Run|HelperRun", "Updating.UpdateHelperService|Recover|HelperRecover", "Updating.UpdateHelperService|Failed|HelperRecover",
                "Updating.UpdateTransaction|Apply|TransactionApply", "Updating.UpdateTransaction|Recover|TransactionRecover",
                "RuntimeObject|Get|RuntimeRead", "RuntimeObject|Field|RuntimeRead", "RuntimeObject|Value|RuntimeRead", "RuntimeObject|Call|RuntimeCall" })
            { var parts = anchor.Split('|'); if (owner == parts[0] && method == parts[1]) return parts[2]; }
            return owner == "NativeUi" ? "NativeUi" : "Unknown";
        }
        private static bool AppendRecord(StringBuilder result, string clean, Row row, int max, ref int count)
        {
            foreach (char c in clean) if (Char.IsControl(c) && c != '\t') throw new ArgumentException("BAP-DIAGNOSTICS-CONTROL-TEXT");
            int next = Utf8.GetByteCount(clean) + 1;
            if (count + next > max) { row.Truncated = true; return false; }
            result.Append(clean).Append('\n'); count += next; row.Projected++; return true;
        }
        private static byte[] Sanitize(string text, Row row, int max)
        {
            var result = new StringBuilder(); int count = 0; bool continuation = false, keyBlock = false;
            LegacyError pending = null;
            using (var reader = new StringReader(text))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    string clean = null;
                    if (reader.Peek() == -1 && !text.EndsWith("\n", StringComparison.Ordinal) && !text.EndsWith("\r", StringComparison.Ordinal)) { row.Dropped++; break; }
                    if (line.Length > 16384) { row.Redacted++; row.Dropped++; continuation = true; continue; }
                    line = Ansi.Replace(line.Normalize(NormalizationForm.FormKC), "");
                    bool boundary = Boundary.IsMatch(line);
                    if (line.IndexOf("-----BEGIN", StringComparison.OrdinalIgnoreCase) >= 0 && Secret.IsMatch(line)) keyBlock = true;
                    var error = keyBlock ? null : ParseError(line, row.Source);
                    if (pending != null)
                    {
                        if (boundary || error != null || line.Length == 0 || keyBlock)
                        {
                            if (!AppendRecord(result, pending.Render(), row, max, ref count)) break;
                            pending = null;
                        }
                        else
                        {
                            if (++pending.Frames <= 16 && pending.Site == "Unknown") pending.Site = ErrorSite(line);
                            row.Dropped++; continue;
                        }
                    }
                    if (line.IndexOf("-----BEGIN", StringComparison.OrdinalIgnoreCase) >= 0 && Secret.IsMatch(line)) keyBlock = true;
                    if (keyBlock)
                    {
                        row.Redacted++;
                        if (line.IndexOf("-----END", StringComparison.OrdinalIgnoreCase) >= 0) { keyBlock = false; continuation = true; }
                    }
                    else if (error != null)
                    {
                        // Preserve occurrence even for an unknown/sensitive raw typename. Only fixed codes are rendered.
                        pending = error; continuation = false; continue;
                    }
                    else
                    {
                        if (boundary) continuation = false;
                        // Exact owned action names can exceed the heuristic token length; no free text is passed through.
                        bool fixedAction; var projected = Project(line, row.Source, out fixedAction);
                        if (Secret.IsMatch(line) || !fixedAction && Private.IsMatch(line) || GamePayload.IsMatch(line)) { row.Redacted++; continuation = true; }
                        else if (continuation && line.Length != 0) row.Redacted++;
                        else clean = projected;
                    }
                    if (clean == null) { row.Dropped++; continue; }
                    if (!AppendRecord(result, clean, row, max, ref count)) break;
                }
            }
            if (pending != null && !row.Truncated) AppendRecord(result, pending.Render(), row, max, ref count);
            return Utf8.GetBytes(result.ToString());
        }
        private static readonly Regex ErrorBoundary = Pattern(@"\A(?:BetterAstralParty |BAP-[A-Z-]+|(?:Code|Time|Run|Version|Stage|PowerShell|Package|Game|ErrorType|ErrorId|HResult|Message|Location|Stack|Exception|Allowed|Issues|Warnings|SteamDiagnostic|SteamProcess|SteamObservationProcess|SteamObservationCoverage|DiagnosticCoverage|LaunchRoot|LaunchFile|LaunchFailure):|\s*(?:at (?:System|Microsoft|BetterAstralParty)\.|System\.[A-Za-z.]+Exception\b|--- End of))");
        private static readonly Regex ErrorPath = Pattern(@"(?i)(?:[a-z]:[\\/]|\\\\|%USERPROFILE%[\\/]|/(?:home|Users|tmp|var|mnt|media|opt|data)/)(?:[^\r\n""'<>|]*?\.(?:dll|exe|ps1|cs|cmd|json|hash|log|vdf)(?=[:\s""'<>|,;)]|$)|[^\r\n""'<>|]*)");
        private static readonly Regex ErrorSecret = Pattern(@"(?i)(?:\b(?:authorization|proxy-authorization|cookie|set-cookie|password|passwd|pwd|credential|(?:client[ _-]?)?secret|signature|private[ _-]?key|access[ _-]?key|api[ _-]?key|(?:access|refresh|id|auth)[ _-]?token|token|session[ _-]?id|steam[ _-]?id|user[ _-]?id|account(?:[ _-]?(?:id|name))?|username|nickname|display[ _-]?name|player[ _-]?name|email|chat|ip[ _-]?address|토큰|비밀번호|암호|닉네임|계정|사용자명)\b\s*[""']?\s*[:=]|\b(?:bearer|basic)\s+\S+|gh[pousr]_[A-Za-z0-9_]+|github_pat_[A-Za-z0-9_]+|AKIA[A-Z0-9]{16}|eyJ[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+|-----BEGIN.*(?:PRIVATE|OPENSSH|PGP).*(?:KEY|BLOCK))");
        // The last three: the game's own lines naming every player of a match by account ID or nickname (audit 2026-12-22).
        private static readonly Regex ErrorPrivate = Pattern(@"(?i)(?:(?:https?|wss?|ftp)://[^\s""'<>]*|\b[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}\b|\b(?:\d{1,3}\.){3}\d{1,3}\b|\b(?:[0-9a-f]{1,4}:){4,}[0-9a-f:]+\b|\b[0-9a-f:]*::[0-9a-f:]+\b|(?<![0-9])[0-9]{17}(?![0-9])|\[U:[0-9]:[0-9]{1,10}\]|(?<![A-Za-z0-9])U:[0-9]:[0-9]{1,10}(?![0-9])|(?<![A-Za-z0-9])STEAM_[0-5]:[01]:[0-9]{1,10}(?![0-9])|\b[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}\b|\b[A-Za-z0-9_+/=-]{64,}\b|(?<=Run: )[0-9a-f]{32}\b|初始化玩家[^\r\n]*|(?<=RoomPlayer:\s*)[0-9]+(?:\s*,\s*[0-9]+)*|(?<=player[ _-]?id[""']?\s*[:=]?\s*[""']?)[0-9]{4,})");
        private static string ErrorPathAlias(Match match)
        {
            // Preserve code filenames, not directories or arbitrary personal filenames.
            var leaf = Regex.Match(match.Value, @"(?:^|[\\/])(?<file>[A-Za-z0-9_.-]+\.(?:dll|exe|ps1|cs|cmd)|catalog_[A-Za-z0-9_.-]+\.(?:json|hash)|shortcuts\.vdf|BetterAstralParty-(?:Compatibility|LaunchError)\.log)\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(200));
            return "[path]" + (leaf.Success ? "/" + leaf.Groups["file"].Value : "");
        }
        private static readonly Regex SteamHeader = Pattern(@"\ASteamDiagnostic: schema=1; reason=(?:ProcessObservationUnavailable|SteamOwnershipUnknown|SteamOtherSession|SteamRunning|ProcessListChanged|ProcessIdentityChanged|ProcessTerminationFailed|ProcessCaptureFailed|ProcessTerminateOpenFailed|ProcessTerminateFailed|ProcessExitWaitFailed|ProcessExitTimeout|ConsentCancelled|ConsentUnavailable|HelperRunning|GameProcessesRemain|SteamGameProcessesRemain|InvalidSteamAppDirectory|SteamExecutableMissing|Unknown|OtherSession); phase=(?:ShutdownObservation|ShutdownConsent|ShutdownRecheck|ProcessIdentity|ProcessTermination|ShutdownCompletion|InstallPreflight|UninstallPreflight|ShortcutPreflight|ShortcutCommit|ShortcutRollback|ShortcutRollbackCommit|Resume|HelperWait|GameCompletion|GamePreflight); utc=\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}\.\d{7}Z; observedCount=[0-9]{1,10}; omittedCount=[0-9]{1,10}\z");
        private static readonly Regex SteamProcess = Pattern(@"\ASteamProcess: index=(?:[1-9]|[1-3][0-9]|4[0-8]); pid=[1-9][0-9]{0,9}; sessionMatch=(?:true|false|unknown); pathAvailable=(?:true|false); pathMatch=(?:true|false|unknown); startAvailable=(?:true|false); startedUtc=(?:unknown|\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}\.\d{7}Z)\z");
        private static readonly Regex DiagnosticCoverage = Pattern(@"\ADiagnosticCoverage: (?:exceptionDepth=[0-8]; exceptionChainOmitted=(?:true|false); textTruncated=(?:true|false); steamContext=(?:not-observed|included|context-limit|invalid-context)|log-text-limit)\z");
        private static readonly Regex SteamObservationProcess = Pattern(@"\ASteamObservationProcess: index=(?:[1-9]|[1-3][0-9]|4[0-8]); pid=[1-9][0-9]{0,9}; kind=(?:SteamClient|SteamWebHelper|SteamOverlay|SteamErrorReporter|Game|Launcher|UpdateHelper|Other); querySource=(?:Managed|Native|Unavailable); nativeError=[0-9]{1,10}; exitAvailable=(?:true|false); confirmedExit=(?:true|false)\z");
        private static readonly Regex SteamObservationCoverage = Pattern(@"\ASteamObservationCoverage: status=(?:included|invalid-context)\z");
        private static readonly Regex LaunchRoot = Pattern(@"\ALaunchRoot: source=LauncherDirectory; state=(?:File|Directory|Missing|Denied|Invalid|Unavailable|Linked); hresult=0x[A-F0-9]{8}\z");
        private static readonly Regex LaunchFile = Pattern(@"\ALaunchFile: kind=(?:GameExecutable|Plugin|CompatibilityManifest|EntryScript|CompatibilityScript|Launcher); state=(?:File|Directory|Missing|Denied|Invalid|Unavailable|Linked); hresult=0x[A-F0-9]{8}\z");
        private static readonly Regex LaunchFailure = Pattern(@"\ALaunchFailure: schema=1; phase=(?:SteamContext|LauncherSnapshot|UpdateGate|Compatibility|SharedLoader|GameStart|GameExit); errorType=(?:System\.IO\.(?:FileNotFoundException|DirectoryNotFoundException|IOException)|System\.(?:UnauthorizedAccessException|ArgumentException|InvalidOperationException|NotSupportedException)|System\.ComponentModel\.Win32Exception|System\.Security\.SecurityException|Unknown); hresult=0x[A-F0-9]{8}\z");
        private static void ErrorRejected(Row row, string reason)
        {
            row.Dropped++; if (row.Rejections == null) row.Rejections = new Dictionary<string,int>(StringComparer.Ordinal);
            int count; row.Rejections.TryGetValue(reason, out count); row.Rejections[reason] = count + 1;
        }
        private static byte[] SanitizeError(string text, Row row, int max, MinimalDiagnosticProjection.ProjectionContext identities)
        {
            var result = new StringBuilder(); int count = 0; bool continuation = false, keyBlock = false;
            using (var reader = new StringReader(text))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (line.Length > 16384) { row.Redacted++; row.Dropped++; row.Truncated = true; continuation = true; continue; }
                    line = Ansi.Replace(line.Normalize(NormalizationForm.FormKC), "");
                    if (ErrorBoundary.IsMatch(line)) continuation = false;
                    if (!keyBlock && Regex.IsMatch(line, @"\A(?:SteamDiagnostic|SteamProcess|SteamObservationProcess|SteamObservationCoverage|DiagnosticCoverage|LaunchRoot|LaunchFile|LaunchFailure):", RegexOptions.CultureInvariant))
                    {
                        if (!SteamHeader.IsMatch(line) && !SteamProcess.IsMatch(line) && !SteamObservationProcess.IsMatch(line) && !SteamObservationCoverage.IsMatch(line) && !DiagnosticCoverage.IsMatch(line) && !LaunchRoot.IsMatch(line) && !LaunchFile.IsMatch(line) && !LaunchFailure.IsMatch(line)) { ErrorRejected(row, "invalid-failure-context"); continuation = true; continue; }
                        if (!AppendRecord(result, line, row, max, ref count)) break;
                        continue;
                    }
                    if (!keyBlock && line.StartsWith("Run:", StringComparison.Ordinal))
                    {
                        string alias, original = line.Substring(4).Trim();
                        if (identities == null || !identities.OperationAlias(original, out alias) || !row.Operations.Contains(alias) && row.Operations.Count >= 8)
                        { ErrorRejected(row, "invalid-or-limited-operation"); continue; }
                        if (!row.Operations.Contains(alias)) row.Operations.Add(alias);
                        row.Redacted++; if (!AppendRecord(result, "Run: " + alias, row, max, ref count)) break;
                        continue;
                    }
                    if (line.IndexOf("-----BEGIN", StringComparison.OrdinalIgnoreCase) >= 0 && ErrorSecret.IsMatch(line)) keyBlock = true;
                    if (keyBlock || ErrorSecret.IsMatch(line) || continuation)
                    {
                        row.Redacted++;
                        if (!AppendRecord(result, "[redacted]", row, max, ref count)) break;
                        if (line.IndexOf("-----END", StringComparison.OrdinalIgnoreCase) >= 0) keyBlock = false;
                        continuation = true; continue;
                    }
                    string paths = Regex.IsMatch(line, @"\A(?:Package|Game):", RegexOptions.CultureInvariant)
                        ? line.Substring(0, line.IndexOf(':') + 1) + " [path]" : ErrorPath.Replace(line, ErrorPathAlias);
                    string clean = ErrorPrivate.Replace(paths, delegate(Match value) {
                        string prefix = paths.Substring(0, value.Index);
                        if (Regex.IsMatch(value.Value, @"\A[0-9]+(?:\.[0-9]+){3}\z") && Regex.IsMatch(prefix, @"(?i)(?:\bVersion\s*[:=]\s*|\bPowerShell:\s*)\z")) return value.Value;
                        if (Regex.IsMatch(value.Value, @"\A[0-9A-Fa-f]{64}\z") && Regex.IsMatch(prefix, @"(?i)\b(?:SHA256|Expected(?:Sha256)?|Actual(?:Sha256)?)\s*[:=]\s*\z")) return value.Value;
                        return "[redacted]";
                    });
                    clean = RedactNames(clean, null);
                    if (clean != line) row.Redacted++;
                    if (!AppendRecord(result, clean, row, max, ref count)) break;
                }
            }
            return Utf8.GetBytes(result.ToString());
        }
        private static void Add(ZipArchive zip, string name, byte[] bytes)
        {
            using (var stream = zip.CreateEntry(name, CompressionLevel.Optimal).Open()) stream.Write(bytes, 0, bytes.Length);
        }
        private static string Quote(string value)
        {
            var json = new StringBuilder("\"");
            foreach (char c in value)
            {
                if (c == '\\' || c == '"') json.Append('\\').Append(c);
                else if (c == '\r') json.Append("\\r");
                else if (c == '\n') json.Append("\\n");
                else if (c < 32) json.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                else json.Append(c);
            }
            return json.Append('"').ToString();
        }
        private static string Summary(List<Row> rows, bool gameValid, string fileProductVersion, string hostVersion, string runningPluginVersion, DateTime now, LiveDiagnosticHealth liveHealth, MinimalDiagnosticProjection.ProjectionContext identities)
        {
            string host = Regex.IsMatch(hostVersion ?? "", @"\A[0-9]{1,5}(?:\.[0-9]{1,5}){1,3}\z") ? hostVersion : "unknown";
            string plugin = Version.IsMatch(runningPluginVersion ?? "") ? runningPluginVersion : "unknown";
            var json = new StringBuilder("{\n\"schema\":1,\"collectorVersion\":\"8\",\"createdUtc\":").Append(Quote(now.ToString("O", CultureInfo.InvariantCulture)));
            json.Append(",\"environment\":{\"osVersion\":").Append(Quote(Environment.OSVersion.Version.ToString()))
                .Append(",\"runtimeVersion\":").Append(Quote(Environment.Version.ToString())).Append(",\"hostVersion\":").Append(Quote(host))
                .Append(",\"os64Bit\":").Append(Environment.Is64BitOperatingSystem ? "true" : "false")
                .Append(",\"process64Bit\":").Append(Environment.Is64BitProcess ? "true" : "false")
                .Append(",\"gameRootValidated\":").Append(gameValid ? "true" : "false").Append(",\"pluginVersion\":").Append(Quote(plugin))
                .Append(",\"pluginVersionSource\":").Append(Quote(plugin == "unknown" ? "unknown" : "running-plugin"))
                .Append(",\"pluginFileProductVersion\":").Append(Quote(fileProductVersion)).Append("},\n")
                .Append("\"limits\":{\"recentDays\":7,\"maxLogs\":48,\"engineHeadBytes\":262144,\"engineTailBytes\":3145728,\"engineOutputFileBytes\":4194304,\"engineLines\":100000,\"runtimeLogBytes\":2097152,\"crashFolders\":4,\"windowsEvents\":16,\"pluginInventory\":128,\"inputFileBytes\":2097152,\"inputTotalBytes\":8388608,\"outputFileBytes\":524288,\"outputTotalBytes\":25165824},\n")
                .Append("\"privacy\":{\"configurationIncluded\":false,\"rawDumpsIncluded\":false,\"credentialStoresAccessed\":false,\"gamePayloadIncluded\":false,\"memoryDumpsRead\":false,\"engineLogContent\":\"redacted-full-head-and-tail\",\"identityNamesRedacted\":true,\"windowsEvents\":\"typed-game-crash-fields\",\"uploaded\":false,\"completeAnonymisation\":false},\n")
                .Append("\"catalogInventory\":{\"zipEntry\":\"catalog-inventory.json\",\"contentKind\":\"filename-size-sha256-only\",\"contentsIncluded\":false,\"logQuotaShared\":false},\n")
                .Append("\"recoveryInventory\":{\"zipEntry\":\"recovery-inventory.json\",\"contentKind\":\"presence-size-sha256-only\",\"contentsIncluded\":false,\"authenticated\":false,\"logQuotaShared\":false},\n")
                .Append("\"structuredProjection\":{\"schema\":\"bap.minimal-diagnostic/v1\",\"identities\":\"bundle-local-aliases\",\"maxSessionAliases\":64,\"maxOperationAliases\":512,\"unknownEvents\":\"omitted-and-counted-by-fixed-reason\",\"snapshotsAreNewEvents\":false},\n")
                .Append("\"scope\":{\"writerHealth\":\"unknown\",\"requestedRecording\":\"unknown\",\"sessionCorrelation\":\"not-reconstructed\",\"crossSourceOrder\":\"unknown\",\"combatVerification\":\"public-hp-comparison-only\",\"missingMeans\":\"not-observed\",\"engineLogs\":\"redacted-full-head-and-tail\"},\n\"files\":[");
            // Only a live owner snapshot can provide current writer health; historical logs cannot.
            json.Length -= "\"files\":[".Length;
            json.Append("\"liveHostHealth\":{\"runtime\":")
                .Append(gameValid && liveHealth != null ? liveHealth.Json(identities) : LiveDiagnosticHealth.Unavailable)
                .Append(",\"helper\":{\"availability\":\"unavailable\",\"reason\":\"separate-process\"},\"installer\":{\"availability\":\"unavailable\",\"reason\":\"separate-process\"}},\n\"files\":[");
            for (int i = 0; i < rows.Count; ++i)
            {
                var row = rows[i]; if (i > 0) json.Append(',');
                json.Append("\n{\"source\":").Append(Quote(row.Source)).Append(",\"status\":").Append(Quote(row.Status))
                    .Append(",\"sourceKind\":").Append(Quote(row.SourceKind)).Append(",\"operationAliases\":[")
                    .Append(String.Join(",", row.Operations.ConvertAll(Quote).ToArray())).Append(']')
                    .Append(",\"zipEntry\":").Append(Quote(row.Entry)).Append(",\"contentKind\":").Append(Quote(row.Content)).Append(",\"modifiedUtc\":").Append(Quote(row.Modified))
                    .Append(",\"inputBytes\":").Append(row.Input.ToString(CultureInfo.InvariantCulture)).Append(",\"outputBytes\":").Append(row.Output.ToString(CultureInfo.InvariantCulture))
                    .Append(",\"readBytes\":").Append(row.ReadBytes.ToString(CultureInfo.InvariantCulture)).Append(",\"rejectedCandidates\":").Append(row.RejectedCandidates.ToString(CultureInfo.InvariantCulture))
                    .Append(",\"redactedLines\":").Append(row.Redacted.ToString(CultureInfo.InvariantCulture)).Append(",\"truncated\":").Append(row.Truncated ? "true" : "false")
                    .Append(",\"droppedLines\":").Append(row.Dropped.ToString(CultureInfo.InvariantCulture)).Append(",\"projectedRecords\":").Append(row.Projected.ToString(CultureInfo.InvariantCulture))
                    .Append(",\"changingSnapshot\":").Append(row.Changing ? "true" : "false");
                json.Append(",\"projectionRejections\":{"); bool firstReason = true;
                if (row.Rejections != null) foreach (var reason in row.Rejections)
                { if (!firstReason) json.Append(','); firstReason = false; json.Append(Quote(reason.Key)).Append(':').Append(reason.Value.ToString(CultureInfo.InvariantCulture)); }
                json.Append("}}");
            }
            json.Append("],\n\"missingOrOmitted\":["); bool first = true;
            foreach (var row in rows)
            {
                if (row.Status == "included") continue;
                if (!first) json.Append(','); first = false;
                json.Append("{\"source\":").Append(Quote(row.Source)).Append(",\"reason\":").Append(Quote(row.Status)).Append('}');
            }
            return json.Append("]\n}\n").ToString();
        }

        // Pin all ancestors against deletion; final components are opened without following links.
        private sealed class Fence : IDisposable
        {
            internal string Root; private readonly List<SafeFileHandle> parents = new List<SafeFileHandle>();
            internal string Identity;
            internal Fence(string path)
            {
                Root = Canonical(path);
                try { Pin(Root, parents); Identity = HandleIdentity(parents[parents.Count - 1]); }
                catch { Dispose(); throw; }
            }
            private static string HandleIdentity(SafeFileHandle handle)
            {
                FileInformation info;
                if (!GetFileInformationByHandle(handle, out info)) throw new IOException("BAP-DIAGNOSTICS-HANDLE-INFO");
                return info.Volume.ToString("X8") + info.IndexHigh.ToString("X8") + info.IndexLow.ToString("X8");
            }
            internal void Revalidate()
            {
                if (parents.Count == 0) throw new ObjectDisposedException("Fence");
                using (var current = OpenHandle(Root, true, 1, 3, 0))
                    if (HandleIdentity(current) != Identity) throw new IOException("BAP-DIAGNOSTICS-FOLDER-CHANGED");
            }
            internal static string Canonical(string path)
            {
                if (String.IsNullOrWhiteSpace(path) || !Regex.IsMatch(path, @"\A[A-Za-z]:[\\/]") || path.StartsWith(@"\\", StringComparison.Ordinal)) throw new ArgumentException("BAP-DIAGNOSTICS-UNSAFE-PATH");
                string full = path.Replace('/', '\\').TrimEnd('\\');
                if (full.Length < 4 || full.Length > 32760) throw new ArgumentException("BAP-DIAGNOSTICS-UNSAFE-PATH");
                foreach (var part in full.Substring(3).Split('\\')) {
                    if (part.Length == 0 || part.Length > 255 || part == "." || part == ".." || part.EndsWith(".", StringComparison.Ordinal) || part.EndsWith(" ", StringComparison.Ordinal) || part.IndexOfAny(new[] { ':', '<', '>', '"', '|', '?', '*' }) >= 0
                        || Regex.IsMatch(part, @"\A(CONIN\$|CONOUT\$|CON|PRN|AUX|NUL|COM[0-9¹²³]|LPT[0-9¹²³])(?:\.|\z)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)) throw new ArgumentException("BAP-DIAGNOSTICS-UNSAFE-PATH");
                    foreach (char c in part) if (c < 32) throw new ArgumentException("BAP-DIAGNOSTICS-UNSAFE-PATH");
                }
                return full;
            }
            internal static string IoPath(string path) { return @"\\?\" + (Regex.IsMatch(path, @"\A[A-Za-z]:\\\z") ? path : Canonical(path)); }
            internal static string Parent(string path) { int end = path.LastIndexOf('\\'); return path.Length == 3 ? null : end < 3 ? path.Substring(0, 3) : path.Substring(0, end); }
            private static void Pin(string path, List<SafeFileHandle> handles)
            {
                var dirs = new List<string>(); string p = path;
                while (!String.IsNullOrEmpty(p)) { dirs.Add(p); p = Parent(p); }
                // FILE_LIST_DIRECTORY is necessary: an access-zero handle does not enforce delete sharing.
                dirs.Reverse(); foreach (var dir in dirs) handles.Add(OpenHandle(dir, true, 1, 3, 0));
            }
            internal Opened Open(string relative, bool directory, bool pinFile = false)
            {
                if (Path.IsPathRooted(relative) || relative.IndexOf(':') >= 0 || relative.IndexOf('\\') >= 0) throw new ArgumentException("BAP-DIAGNOSTICS-UNSAFE-RELATIVE");
                foreach (string part in relative.Split('/')) if (String.IsNullOrEmpty(part) || part == "." || part == "..") throw new ArgumentException("BAP-DIAGNOSTICS-UNSAFE-RELATIVE");
                string full = Canonical(Path.Combine(Root, relative.Replace('/', '\\')));
                if (!full.StartsWith(Root + "\\", StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("BAP-DIAGNOSTICS-ESCAPE");
                var pinned = new List<SafeFileHandle>();
                try
                {
                    string parent = Parent(full);
                    if (!String.Equals(parent, Root, StringComparison.OrdinalIgnoreCase)) Pin(parent, pinned);
                    var handle = OpenHandle(full, directory, directory ? 1u : 0x80000000u, 3, 0, !directory && !pinFile);
                    return new Opened(handle, full, directory, pinned);
                }
                catch { foreach (var h in pinned) h.Dispose(); throw; }
            }
            internal static void CreateDirectories(string path)
            {
                path = Canonical(path); var dirs = new List<string>(); string p = path;
                while (!Directory.Exists(IoPath(p))) { dirs.Add(p); p = Parent(p); if (String.IsNullOrEmpty(p)) throw new IOException("BAP-DIAGNOSTICS-ROOT-MISSING"); }
                var handles = new List<SafeFileHandle>();
                try { Pin(p, handles); dirs.Reverse(); foreach (var dir in dirs) { Directory.CreateDirectory(IoPath(dir)); handles.Add(OpenHandle(dir, true, 1, 3, 0)); } }
                finally { foreach (var h in handles) h.Dispose(); }
            }
            internal void ProbeWrite()
            {
                using (var handle = OpenHandle(Path.Combine(Root, "probe-" + Guid.NewGuid().ToString("N") + ".partial"), false, 0x40010000u, 1, 0x04000000u)) { }
            }
            internal void WriteNew(string name, byte[] bytes)
            {
                if (!Regex.IsMatch(name, @"\A[A-Za-z0-9.-]+\z")) throw new ArgumentException("BAP-DIAGNOSTICS-OUTPUT-NAME");
                string target = Path.Combine(Root, name), pending = Path.Combine(Root, Guid.NewGuid().ToString("N") + ".partial");
                using (var handle = OpenHandle(pending, false, 0x40010000u, 1, 0))
                using (var stream = new FileStream(handle, FileAccess.Write, 16384, false))
                {
                    try { stream.Write(bytes, 0, bytes.Length); stream.Flush(true); Rename(handle, target); }
                    catch { DeleteOpened(handle); throw; }
                }
            }
            public void Dispose() { for (int i = parents.Count - 1; i >= 0; --i) parents[i].Dispose(); parents.Clear(); }
        }
        private sealed class Opened : IDisposable
        {
            internal FileStream Stream; internal string FullPath; internal long Length; internal DateTime Modified;
            private readonly SafeFileHandle handle; private readonly List<SafeFileHandle> parents;
            internal Opened(SafeFileHandle opened, string path, bool directory, List<SafeFileHandle> pinned)
            {
                handle = opened; FullPath = path; parents = pinned;
                try
                {
                    FileInformation info; if (!GetFileInformationByHandle(handle, out info)) throw new IOException("BAP-DIAGNOSTICS-HANDLE-INFO");
                    Length = ((long)info.SizeHigh << 32) | info.SizeLow; Modified = DateTime.FromFileTimeUtc(((long)info.WriteHigh << 32) | info.WriteLow);
                    Stream = directory ? null : new FileStream(handle, FileAccess.Read, 16384, false);
                }
                catch { handle.Dispose(); throw; }
            }
            public void Dispose() { if (Stream != null) Stream.Dispose(); handle.Dispose(); foreach (var p in parents) p.Dispose(); }
        }
        [StructLayout(LayoutKind.Sequential)]
        private struct FileInformation
        {
            internal uint Attributes, CreationLow, CreationHigh, AccessLow, AccessHigh, WriteLow, WriteHigh, Volume, SizeHigh, SizeLow, Links, IndexHigh, IndexLow;
        }
        private static SafeFileHandle OpenHandle(string path, bool directory, uint access, uint disposition, uint extra, bool allowRotation = false)
        {
            // Source file identity belongs to this handle; deletion sharing permits logger rotation.
            // Ancestor/output/version-resource handles stay pinned without delete sharing.
            SafeFileHandle handle = CreateFileW(Fence.IoPath(path), access, allowRotation ? 7u : 3u, IntPtr.Zero, disposition, 0x00200000u | (directory ? 0x02000000u : 0u) | extra, IntPtr.Zero);
            if (handle.IsInvalid)
            {
                int error = Marshal.GetLastWin32Error(); handle.Dispose();
                if (error == 2) throw new FileNotFoundException("BAP-DIAGNOSTICS-MISSING");
                if (error == 3) throw new DirectoryNotFoundException("BAP-DIAGNOSTICS-MISSING");
                if (error == 5) throw new UnauthorizedAccessException("BAP-DIAGNOSTICS-DENIED");
                throw new IOException("BAP-DIAGNOSTICS-OPEN-FAILED");
            }
            try
            {
                FileInformation info; string actual = FinalPath(handle);
                if (!GetFileInformationByHandle(handle, out info) || (info.Attributes & 0x400) != 0 || ((info.Attributes & 0x10) != 0) != directory
                    || (!directory && info.Links != 1) || !String.Equals(actual, Fence.IoPath(path), StringComparison.OrdinalIgnoreCase))
                    throw new UnauthorizedAccessException("BAP-DIAGNOSTICS-LINK-OR-IDENTITY");
                return handle;
            }
            catch { handle.Dispose(); throw; }
        }
        private static string FinalPath(SafeFileHandle handle)
        {
            var path = new StringBuilder(512);
            for (;;) {
                uint length = GetFinalPathNameByHandleW(handle, path, (uint)path.Capacity, 0);
                if (length == 0 || length > (length >= path.Capacity ? 32765 : 32764)) throw new IOException("BAP-DIAGNOSTICS-FINAL-PATH");
                if (length < path.Capacity) return path.ToString();
                path = new StringBuilder(checked((int)length + 1));
            }
        }
        private static void Rename(SafeFileHandle handle, string target)
        {
            int lengthOffset = IntPtr.Size == 8 ? 16 : 8, nameOffset = lengthOffset + 4; byte[] name = Encoding.Unicode.GetBytes(Fence.IoPath(target));
            // Win32's rename buffer needs a terminating WCHAR as well as the byte length.
            int size = nameOffset + name.Length + 2;
            IntPtr buffer = Marshal.AllocHGlobal(size);
            try
            {
                for (int i = 0; i < size; ++i) Marshal.WriteByte(buffer, i, 0);
                Marshal.WriteInt32(buffer, lengthOffset, name.Length); Marshal.Copy(name, 0, IntPtr.Add(buffer, nameOffset), name.Length);
                if (!SetFileInformationByHandle(handle, 3, buffer, (uint)size)) throw new IOException("BAP-DIAGNOSTICS-COMMIT-FAILED");
            }
            finally { Marshal.FreeHGlobal(buffer); }
        }
        private static void DeleteOpened(SafeFileHandle handle)
        {
            IntPtr buffer = Marshal.AllocHGlobal(4);
            try { Marshal.WriteInt32(buffer, 1); SetFileInformationByHandle(handle, 4, buffer, 4); }
            finally { Marshal.FreeHGlobal(buffer); }
        }
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern SafeFileHandle CreateFileW(string name, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetFileInformationByHandle(SafeFileHandle handle, out FileInformation information);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern uint GetFinalPathNameByHandleW(SafeFileHandle handle, StringBuilder name, uint length, uint flags);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetFileInformationByHandle(SafeFileHandle handle, int kind, IntPtr information, uint size);
    }
}
