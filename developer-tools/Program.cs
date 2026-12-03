namespace BetterAstralParty.Development;

internal static class Program
{
    private static int Main(string[] args)
    {
        try {
            Console.OutputEncoding = new System.Text.UTF8Encoding(false);
            if (args.Length < 3 || args[0] != "--project-root") throw new ArgumentException("Run Developer.cmd from the canonical project.");
            var context = new DevContext(args[1]); var command = args[2]; var values = args.Skip(3).ToArray();
            if (command == "help" || command == "--help") {
                Console.WriteLine("Developer.cmd build|build-setup|compatibility-snapshot|test|migration-status|" + string.Join("|", PackagingCommands.Names) + " [options]");
                Console.WriteLine("C# developer workflows only. Build does not install or publish. Signing requires a fresh reviewed policy; no certificate is generated automatically.");
                Console.WriteLine("Build/test --native-assembly <path> selects an exact read-only native metadata snapshot; omitted uses the historical regression snapshot, invalid explicit inputs never fall back.");
                Console.WriteLine("Build --checks <comma-separated names> runs targeted validation and records only those passes; sdk-path-safety is always included. Omit for the full suite.");
                Console.WriteLine("native-coverage [--log <file>]... [--version <v>|any] [--since <build dir>] [--output <file>] compares the in-game native access ledger (diagnostic logging ON) with the source; read-only.");
                Console.WriteLine("clean-artifacts [--list] deletes (or only lists) build leftovers older than two days; every build does this too.");
                Console.WriteLine("combat-audit [--log <file>]... [--output <file>] replays logged in-game hits (diagnostic logging ON) through the current damage model, grouped by shown buff; read-only.");
                return 0;
            }
            if (command == "build") { ArtifactCleanup.Run(context); return BuildCommands.Run(context, values); }
            if (command == "clean-artifacts") return ArtifactCleanup.Run(context, values.Contains("--list"));
            if (command == "native-coverage") return NativeCoverage.Run(context, values);
            if (command == "combat-audit") return CombatAudit.Run(values);
            if (command == "build-setup") return BuildCommands.RunNative(context, "Setup", values);
            if (command == "test") return TestCommands.Run(context, values);
            if (command == "compatibility-snapshot") {
                Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(CompatibilitySnapshot.Run(context, values), new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
                return 0;
            }
            if (command == "migration-status" && values.Length == 0) {
                Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new {
                    requiredBuildChecks = BuildCommands.Checks,
                    runnableCSharpChecks = TestCommands.Supported,
                    pendingChecks = BuildCommands.Checks.Where(name => !TestCommands.Supported.Contains(name, StringComparer.Ordinal)).ToArray(),
                    requiredChecksImplemented = BuildCommands.Checks.All(name => TestCommands.Supported.Contains(name, StringComparer.Ordinal)),
                    validationExecutedByThisCommand = false, packageApprovalRequiresSeparateSignedValidation = true,
                    authenticodeSigningCompleted = false,
                    installationPerformed = false, publicationPerformed = false
                }, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
                return 0;
            }
            return PackagingCommands.Run(context, command, values);
        } catch (Exception error) {
            Console.Error.WriteLine("BAP-DEVELOPMENT-FAILED: " + error.Message);
            return 1;
        }
    }
}
