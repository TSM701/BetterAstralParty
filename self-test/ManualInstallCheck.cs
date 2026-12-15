using System.Text;
using System.Text.Json;
using BetterAstralParty;

// The manual install notice (2026-12-14): which releases read as missing an update file, the target the notices
// follow through rechecks, which notice each run shows, the record file and safe mode's box.
static class ManualInstallCheck
{
    internal static void Run()
    {
        void Check(bool value, string name) { if (!value) throw new Exception("Manual install regression: " + name); }
        const string repository = "TSM701/BetterAstralParty", version = "2027.1.0", installed = "2026.12.5";
        object Asset(string name, long id, string state = "uploaded", long size = 1000) => new { name, id, state, size };
        object Zip(long id = 11, string state = "uploaded") => Asset("BetterAstralParty-" + version + "-update.zip", id, state);
        object Manifest(long id = 12) => Asset("BetterAstralParty.update-v5.manifest", id);
        object Signature(long id = 13) => Asset("BetterAstralParty.update-v5.signature", id);
        object Install(long id = 14, string state = "uploaded", long size = 1000) => Asset("BetterAstralParty-" + version + "-install.zip", id, state, size);
        object Source() => Asset("BetterAstralParty-" + version + "-source.zip", 15);
        ReleaseUpdate Parse(long id, params object[] assets) => ReleaseUpdates.Parse(JsonSerializer.SerializeToUtf8Bytes(new[] { new
        {
            tag_name = version, draft = false, prerelease = false, name = version, body = "notes", id, assets,
            html_url = "https://github.com/" + repository + "/releases/tag/" + version
        } }), repository).Single();

        // Which files a release has.
        var complete = Parse(1, Install(), Source(), Zip(), Manifest(), Signature());
        Check(complete.UpdateFiles == ReleaseUpdateFiles.Complete && complete.ReleaseId == 1 && complete.ZipAssetId == 11 && complete.DescriptorAssetId == 12
            && complete.SignatureAssetId == 13, "all three update files read as before");
        Check(Parse(1, Zip(), Manifest(), Signature()).UpdateFiles == ReleaseUpdateFiles.Complete, "the update files alone still update");
        var missing = Parse(1, Install(), Source(), Zip(), Manifest());
        Check(missing.UpdateFiles == ReleaseUpdateFiles.Missing && missing.ReleaseId == 0 && missing.ZipAssetId == 0, "an installation ZIP and a missing update file");
        Check(Parse(1, Install(), Source()).UpdateFiles == ReleaseUpdateFiles.Missing, "no update file at all");
        Check(Parse(1, new object[] { Install(), Zip() }.Concat(Enumerable.Range(30, 14).Select(i => Asset("extra-" + i, i))).ToArray()).UpdateFiles
            == ReleaseUpdateFiles.Missing, "sixteen assets still read");
        foreach (var (release, name) in new[]
        {
            (Parse(1, Source(), Zip(), Manifest()), "no installation ZIP"),
            (Parse(1, Install(state: "open"), Zip(), Manifest()), "an installation ZIP still uploading"),
            (Parse(1, Install(size: 0), Zip(), Manifest()), "an empty installation ZIP"),
            (Parse(1, Install(), Zip(state: "open"), Manifest()), "an update file still uploading"),
            (Parse(0, Install(), Zip()), "no release id"),
            (Parse(1, Install(), Zip(11), Manifest(11)), "two update files with one id"),
            (Parse(1, Install(11), Zip(11), Manifest()), "the installation ZIP with an update file's id"),
            (Parse(1, Install(), Install(16), Zip()), "two installation ZIPs"),
            (Parse(1, new object[] { Install(), Zip() }.Concat(Enumerable.Range(30, 15).Select(i => Asset("extra-" + i, i))).ToArray()), "seventeen assets"),
        }) Check(release.UpdateFiles == ReleaseUpdateFiles.Unreadable && release.ZipAssetId == 0, name);
        // The published 2026.12.4 as the API listed it on 2026-12-14 (every public and Beta release then read Complete or,
        // before 1.4.0, Unreadable): complete, and missing once its manifest is gone.
        object Real(string name, long id, long size) => new { name, id, state = "uploaded", size, content_type = "application/zip", download_count = 0 };
        var published = new[] { Real("BetterAstralParty-2026.12.4-install.zip", 876025029, 36230950), Real("BetterAstralParty-2026.12.4-source.zip", 876025014, 2914594),
            Real("BetterAstralParty-2026.12.4-update.zip", 876020509, 848199), Real("BetterAstralParty.update-v5.manifest", 876025012, 841),
            Real("BetterAstralParty.update-v5.signature", 876025030, 586), Real("SHA256SUMS", 876025013, 523) };
        ReleaseUpdate Published(object[] assets) => ReleaseUpdates.Parse(JsonSerializer.SerializeToUtf8Bytes(new[] { new
        {
            tag_name = "2026.12.4", draft = false, prerelease = false, name = "2026.12.4", body = "notes", id = 480728396L, assets,
            html_url = "https://github.com/" + repository + "/releases/tag/2026.12.4"
        } }), repository).Single();
        Check(Published(published) is { UpdateFiles: ReleaseUpdateFiles.Complete, ReleaseId: 480728396, ZipAssetId: 876020509 }, "the published 2026.12.4 reads complete");
        Check(Published(published.Where((_, i) => i != 3).ToArray()).UpdateFiles == ReleaseUpdateFiles.Missing, "2026.12.4 without its manifest reads missing");

        // The target: a newer, missing release of this generation, until a new answer says otherwise.
        ReleaseUpdateResult Available(ReleaseUpdate release) => new(ReleaseUpdateStatus.Available, release, DateTimeOffset.UnixEpoch);
        ManualInstallTarget? Find(ReleaseUpdate release, string current = installed, AutomaticUpdateStatus automatic = AutomaticUpdateStatus.Idle, int generation = 0)
            => ManualInstallPlan.Find(Available(release), generation, current, ReleaseChannel.Stable, automatic);
        var target = Find(missing);
        Check(target?.Key == version && ReferenceEquals(target.Release, missing), "a missing newer release is the target");
        Check(Find(complete) == null && Find(complete, automatic: AutomaticUpdateStatus.FaultDisabled) == null && Find(complete, automatic: AutomaticUpdateStatus.MissingAssets) == null,
            "a release with its files is no target, whatever stops the automatic update");
        Check(Find(Parse(1, Source(), Zip())) == null, "an unreadable release is no target");
        Check(Find(missing, version) == null && Find(missing, "2027.2.0") == null, "the same or a lower version is no target");
        Check(Find(missing with { TransitionCandidate = true }) == null, "a channel switch candidate is no target");
        Check(Find(missing, generation: 1) == null, "another generation's result is no target");
        Check(Find(missing, automatic: AutomaticUpdateStatus.Committed) == null, "a run that applied an update has no target");
        Check(ManualInstallPlan.Find(new(ReleaseUpdateStatus.UpToDate), 0, installed, ReleaseChannel.Stable, AutomaticUpdateStatus.Idle) == null, "up to date");
        ManualInstallTarget? Hold(ManualInstallTarget? held, ReleaseUpdateResult result, string current = installed)
            => ManualInstallPlan.Hold(held, result, 0, current, ReleaseChannel.Stable, AutomaticUpdateStatus.Idle);
        Check(Hold(null, Available(missing))?.Key == version, "a first answer finds the target");
        foreach (var status in new[] { ReleaseUpdateStatus.Checking, ReleaseUpdateStatus.RateLimited, ReleaseUpdateStatus.RetryWaiting, ReleaseUpdateStatus.Failed, ReleaseUpdateStatus.Stale })
            Check(ReferenceEquals(Hold(target, new(status)), target), "a recheck keeps the target: " + status);
        Check(Hold(target, Available(complete)) == null && Hold(target, new(ReleaseUpdateStatus.UpToDate)) == null
            && Hold(target, new(ReleaseUpdateStatus.AccessUnavailable)) == null && Hold(target, new(ReleaseUpdateStatus.NotChecked)) == null, "a new answer drops the target");
        Check(Hold(target, new(ReleaseUpdateStatus.Checking), version) == null, "installing the target ends it");
        Check(ManualInstallPlan.Hold(target, new(ReleaseUpdateStatus.Checking), 0, installed, ReleaseChannel.Stable, AutomaticUpdateStatus.Committed) == null, "a committed update ends it");

        // Which notice this run shows.
        ManualHome Home(bool seen = true, bool menu = true, bool failed = false, bool waited = false, bool idle = true, bool eligible = true) => new(seen, menu, failed, waited, idle, eligible);
        var away = Home(idle: false, eligible: false);
        ManualNotice Choose(bool recorded, ManualHome home, bool window = true, bool popup = true, bool announced = false)
            => ManualInstallPlan.Choose(announced, recorded, home, window, popup);
        Check(Choose(false, Home()) == ManualNotice.Box, "a first notice on an idle home is the box");
        Check(Choose(false, away) == ManualNotice.Wait, "a first notice waits through a match");
        Check(Choose(false, Home(seen: false, idle: false, eligible: false)) == ManualNotice.Wait, "the first 90 s wait for the home");
        Check(Choose(false, Home(seen: false, waited: true, idle: false, eligible: false)) == ManualNotice.Box, "no home after 90 s: the box at once");
        Check(Choose(false, Home(menu: false, idle: false, eligible: false)) == ManualNotice.Box, "a blocked home menu: the box without waiting");
        Check(Choose(false, Home(failed: true, idle: false, eligible: false)) == ManualNotice.Box, "a home that throws: the box");
        Check(Choose(false, Home(), popup: false) == ManualNotice.Box, "popups OFF still get the first box");
        Check(Choose(true, Home()) == ManualNotice.Window, "an announced version gets the window on an eligible home");
        Check(Choose(true, Home(eligible: false)) == ManualNotice.Wait, "the window waits for the home's controls");
        Check(Choose(true, away) == ManualNotice.Wait, "the window waits through a match");
        Check(Choose(true, Home(menu: false, idle: false, eligible: false)) == ManualNotice.Box, "an announced version on a run without the home gets the box");
        Check(Choose(true, Home(), window: false) == ManualNotice.Box, "a blocked notice window: the box on an idle home");
        Check(Choose(true, Home(), popup: false) == ManualNotice.None, "popups OFF: nothing after the first run");
        Check(Choose(false, Home(), announced: true) == ManualNotice.None && Choose(true, Home(), announced: true) == ManualNotice.None, "one notice a run");
        Check(Home().Token == "usable" && Home(seen: false, waited: true).Token == "missing" && Home(seen: false).Token == "waiting", "the home's diagnostic token");

        // The record file.
        byte[] Bytes(string text) => Encoding.ASCII.GetBytes(text);
        Check(ManualInstallPlan.Recorded(Bytes(ManualInstallPlan.Record(version))) == version && ManualInstallPlan.Recorded(Bytes("version=" + version + "\r\n")) == version,
            "the record reads back");
        Check(ManualInstallPlan.Recorded(new byte[ManualInstallPlan.MaxRecordBytes + 1]) == null && ManualInstallPlan.Recorded(Array.Empty<byte>()) == null
            && ManualInstallPlan.Recorded(Bytes(version)) == null && ManualInstallPlan.Recorded(Bytes("version=v" + version)) == null
            && ManualInstallPlan.Recorded(Bytes("version=next")) == null && ManualInstallPlan.Recorded(Bytes("version=" + version + "\nversion=2027.1.1")) == null,
            "anything else reads as no record");
        Check(ManualInstallPlan.Retired(version, version) && ManualInstallPlan.Retired(version, "2027.1.1") && !ManualInstallPlan.Retired(version, installed),
            "installing the announced version or a newer one retires the record");

        // Development builds' simulation (2026-12-15): the next public version, read through the real parser as missing.
        Check(ManualInstallPlan.SimulatedVersion("2026.12.5-dev.5") == "2026.12.5" && ManualInstallPlan.SimulatedVersion("2026.12.5") == null
            && ManualInstallPlan.SimulatedVersion("2026.12.5-beta.1") == "2026.12.5", "the simulation names the next public version");
        var simulated = ReleaseUpdates.Parse(ManualInstallPlan.SimulatedReply("2026.12.5", repository), repository).Single();
        Check(simulated is { UpdateFiles: ReleaseUpdateFiles.Missing, Version: "2026.12.5" } && simulated.Page.AbsoluteUri.EndsWith("/releases/tag/2026.12.5", StringComparison.Ordinal)
            && simulated.Notes.Contains("BetterAstralParty-2026.12.5-install.zip"), "the simulated reply reads as a missing release");
        Check(ManualInstallPlan.Find(Available(simulated), 0, "2026.12.5-dev.5", ReleaseChannel.Stable, AutomaticUpdateStatus.Idle)?.Key == "2026.12.5",
            "a development build takes the simulated release as its target");

        // Safe mode's box and the texts.
        Check(SafeModeNotice.Message(AutomaticUpdateStatus.MissingAssets, version, true, false, manual: version)?.Key == "manual:" + version,
            "safe mode gives a manual target its own box, not the blocked one");
        Check(SafeModeNotice.Message(AutomaticUpdateStatus.Idle, "", false, false, manual: version)?.Key == "manual:" + version, "a target held through a recheck still speaks");
        Check(SafeModeNotice.Message(AutomaticUpdateStatus.Committed, version, true, false, manual: version)?.Key == "committed:" + version, "an applied update speaks first");
        Check(SafeModeNotice.Message(AutomaticUpdateStatus.MissingAssets, version, true, false)?.Key == "blocked:" + version
            && SafeModeNotice.Message(AutomaticUpdateStatus.Idle, "", false, false) == null, "without a target nothing changes");
        var both = ModText.ManualInstallBox(version, null);
        Check(both.StartsWith(ModText.ManualInstallBox(version, true), StringComparison.Ordinal) && both.EndsWith(ModText.ManualInstallBox(version, false), StringComparison.Ordinal)
            && ModText.ManualInstallBox(version, true).Contains("BetterAstralParty " + version) && ModText.ManualInstallBox(version, false).Contains("Install.cmd")
            && !ModText.ManualInstallBox(version, true).Contains("Download") && !both.Contains('\n'.ToString() + '\n'), "the box: one language or both, CRLF lines");
        var notes = "## 한국어\n\n- feat: 무언가 추가\n\n설치할 때는 `BetterAstralParty-" + version + "-install.zip`만 받으세요.\n\n## English\n\n- feat: Added something";
        Check(ReleaseUpdates.DisplayNotes(notes, true, installLine: true).EndsWith("설치할 때는 BetterAstralParty-" + version + "-install.zip만 받으세요.", StringComparison.Ordinal)
            && !ReleaseUpdates.DisplayNotes(notes, true).Contains("설치할 때는"), "only the manual install window keeps the install line");
    }
}
