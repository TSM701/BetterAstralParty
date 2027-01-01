using BetterAstralParty;

// BOT Marker (2026-12-08): only a player seen as a person who lost the connection is marked; a change seen while the bar is
// watched pops (plug, then BOT 0.15 s later), a first sight or a reused bar shows settled, and a reconnect runs R2 (BOT and
// the red X close, a green check pops and stays with the plug 0.9 s, then both close). The icon's masks stay inside the box.
static class BotMarkerCheck
{
    internal static void Run()
    {
        void Check(bool value, string name) { if (!value) throw new Exception("BOT marker regression: " + name); }
        bool Near(float a, float b) => Math.Abs(a - b) < 1e-4f;
        bool Full((float Alpha, float Scale)? part) => part is { } p && Near(p.Alpha, 1) && Near(p.Scale, 1);

        Check(BotMarkerPlan.Marked(true, false, false) && !BotMarkerPlan.Marked(true, false, true)
            && !BotMarkerPlan.Marked(true, false, null) && !BotMarkerPlan.Marked(true, true, null)
            && !BotMarkerPlan.Marked(false, true, false), "live disconnect, reconnect, unknown status and fill bot");
        var directory = Directory.CreateTempSubdirectory("bap-bot-marker-");
        try
        {
            var logs = new List<string>();
            BotMarkerRoster Join(long room = 11, long start = 23, bool live = true) =>
                new(room, start, live, directory.FullName, logs.Add);
            var original = Join();
            Check(original.HumanSeen(7, false) && original.HumanSeen(8, false) && !original.HumanSeen(9, true),
                "two people and one fill bot");
            original.Save();
            var path = Path.Combine(directory.FullName, "bot-marker.state");
            var record = File.ReadAllBytes(path);
            foreach (var isolated in new[] { Join(live: false), Join(start: 0), Join(room: 0) })
            {
                Check(!isolated.HumanSeen(7, true) && isolated.HumanSeen(9, false), "no cache for replay, spectator or incomplete key");
                isolated.Save();
            }
            Check(record.SequenceEqual(File.ReadAllBytes(path)), "no writes from isolated sessions");
            Check(!Join(room: 12).HumanSeen(7, true) && !Join(start: 24).HumanSeen(7, true), "no carry to a different match");
            // A fresh process sees a partial list before the replacement arrives. Its snapshot reports Online=true.
            var partial = Join();
            partial.HumanSeen(10, false);
            partial.Save();
            var resumed = Join();
            Check(resumed.Marked(7, true, true) && !resumed.Marked(9, true, true)
                && resumed.HumanSeen(8, true) && resumed.HumanSeen(10, true), "merge partial lists and recognize only replacements");
            Check(!resumed.Marked(7, false, true), "returning person clears the mark");
            Check(resumed.Marked(8, true, true) && resumed.Marked(8, true, false)
                && !resumed.Marked(8, true, true) && !resumed.Marked(8, true, true), "live return outranks stale bot flag");
            var takeover = Join();
            Check(takeover.Marked(7, false, false) && takeover.Marked(7, true, true),
                "a disconnected human can be replaced by an online bot");
            Check(takeover.Marked(8, false, false) && takeover.Marked(8, true, false) && takeover.Marked(8, true, true),
                "the bot flag may arrive before the replacement comes online");
            Check(!resumed.HumanSeen(0, true) && !resumed.HumanSeen(99, true) && resumed.HumanSeen(99, false)
                && resumed.HumanSeen(99, true), "a late human observation overrides a bot miss");
            resumed.Save();
            Check(File.ReadAllBytes(path).Length == 160 && Join().HumanSeen(99, true), "all four fingerprints survive restart");
            Check(logs.All(line => line == "botMarker.cache matched replacement"), "no player data in cache diagnostics");
            BotMarkerRoster locked;
            using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                locked = Join();
                Check(!locked.Marked(7, true, false) && locked.HumanSeen(8, false), "no guessing during a read lock");
                locked.Save();
            }
            locked.Load();
            locked.Save();
            Check(locked.Marked(7, true, true) && Join().HumanSeen(99, true), "read retry retains the original people");
            var next = Join(start: 25);
            using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                next.HumanSeen(14, false);
                next.Save();
                Check(next.HumanSeen(14, true) && logs.Any(line => line.StartsWith("botMarker.cache write failed=")),
                    "failed replacement leaves live tracking on");
            }
            Check(Join().HumanSeen(7, true) && directory.GetFiles().Length == 1, "failed save preserves the last record and cleans up");
            next.Save();
            Check(Join(start: 25).Marked(14, true, true) && !Join().HumanSeen(7, true), "write retry without another observation");
            using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                var before = logs.Count;
                var busy = Join();
                for (var i = 0; i < 10; i++) busy.Load();
                Check(logs.Count - before == 3, "read retries are bounded");
            }
            foreach (var bad in new[] { record[..63], new byte[161] })
            {
                File.WriteAllBytes(path, bad);
                var broken = Join();
                Check(!broken.HumanSeen(7, true) && broken.HumanSeen(8, false), "bad cache leaves live detection on");
                broken.Save();
                Check(Join().HumanSeen(8, true), "valid record replaces a corrupt one");
            }
        }
        finally { directory.Delete(true); }
        Check(Near(BotMarkerPlan.EaseOutBack(0), 0) && Near(BotMarkerPlan.EaseOutBack(1), 1), "pop curve ends");
        var peak = Enumerable.Range(0, 101).Max(i => BotMarkerPlan.Opening(i / 100f * BotMarkerPlan.Open)!.Value.Scale);
        Check(peak > 1 && peak < 1.04f, "pop overshoots a little (" + peak + ")");

        // First sight: settled, nothing moves.
        var settled = new BotMarkerPlan.State();
        BotMarkerPlan.Step(settled, true, 7, BotMarkerPlan.Marked(true, true, true), 10);
        var parts = BotMarkerPlan.Parts(settled, 10);
        Check(Full(parts.Tag) && Full(parts.Plug) && Full(parts.Cross) && parts.Check == null && !BotMarkerPlan.Moving(settled, 10)
            && !BotMarkerPlan.Gone(settled, 10), "a bar first seen marked shows settled");
        var online = new BotMarkerPlan.State();
        BotMarkerPlan.Step(online, true, 7, false, 10);
        Check(BotMarkerPlan.Gone(online, 10) && BotMarkerPlan.Parts(online, 10) == (null, null, null, null), "a bar first seen online shows nothing");

        // A disconnect seen live: the plug and the X pop first, BOT 0.15 s later.
        var live = new BotMarkerPlan.State();
        BotMarkerPlan.Step(live, true, 7, false, 0);
        BotMarkerPlan.Step(live, false, 7, true, 1);
        parts = BotMarkerPlan.Parts(live, 1.1f);
        Check(parts.Plug != null && parts.Cross != null && parts.Tag == null && BotMarkerPlan.Moving(live, 1.1f), "plug pops before BOT");
        parts = BotMarkerPlan.Parts(live, 1 + BotMarkerPlan.Lead + 0.05f);
        Check(parts.Tag is { } opening && opening.Scale < 1 && opening.Alpha > 0, "BOT pops 0.15 s after the plug");
        parts = BotMarkerPlan.Parts(live, 2);
        Check(Full(parts.Tag) && Full(parts.Plug) && Full(parts.Cross) && parts.Check == null && !BotMarkerPlan.Moving(live, 2), "pop settles");

        // Reconnect R2.
        BotMarkerPlan.Step(live, false, 7, false, 3);
        parts = BotMarkerPlan.Parts(live, 3 + BotMarkerPlan.Close + 0.01f);
        Check(parts.Tag == null && parts.Cross == null && Full(parts.Plug) && parts.Check is { Alpha: > 0 }, "BOT and the X close while the check pops");
        var end = BotMarkerPlan.CheckEnd(live);
        Check(Near(end, 3 + BotMarkerPlan.CheckAt + BotMarkerPlan.Open + BotMarkerPlan.CheckHold), "check holds 0.9 s after its pop");
        parts = BotMarkerPlan.Parts(live, end - 0.01f);
        Check(Full(parts.Plug) && Full(parts.Check) && !BotMarkerPlan.Gone(live, end - 0.01f), "plug and check stay");
        parts = BotMarkerPlan.Parts(live, end + BotMarkerPlan.Close / 2);
        Check(parts.Plug is { Alpha: > 0 and < 1 } && parts.Check is { Alpha: > 0 and < 1 }, "plug and check close together");
        Check(BotMarkerPlan.Gone(live, end + BotMarkerPlan.Close) && BotMarkerPlan.Parts(live, end + BotMarkerPlan.Close + 0.01f) == (null, null, null, null)
            && !BotMarkerPlan.Moving(live, end + BotMarkerPlan.Close + 0.01f), "after R2 nothing shows");

        // Lost again during R2: the pop starts over.
        var again = new BotMarkerPlan.State();
        BotMarkerPlan.Step(again, true, 7, true, 0);
        BotMarkerPlan.Step(again, false, 7, false, 5);
        BotMarkerPlan.Step(again, false, 7, true, 5.5f);
        parts = BotMarkerPlan.Parts(again, 5.55f);
        Check(parts.Check == null && parts.Plug is { Scale: < 1 } && parts.Tag == null, "a new disconnect pops again");

        // A reused bar showing another marked player shows that marker settled, not a pop.
        var reused = new BotMarkerPlan.State();
        BotMarkerPlan.Step(reused, true, 7, false, 0);
        BotMarkerPlan.Step(reused, false, 8, true, 1);
        Check(Full(BotMarkerPlan.Parts(reused, 1).Tag) && !BotMarkerPlan.Moving(reused, 1), "another player on a reused bar shows settled");

        // Masks: nothing is cut at the box's edge, the face lies inside the outline, and the badge is centred on its pivot.
        const int size = 80;
        foreach (BotMarkerArt.Mask mask in Enum.GetValues(typeof(BotMarkerArt.Mask)))
        {
            var pixels = BotMarkerArt.Pixels(mask, size);
            Check(pixels.Length == size * size * 4, "mask size: " + mask);
            var edge = 0;
            for (var i = 0; i < size; i++)
                edge = Math.Max(edge, Math.Max(Math.Max(pixels[(i * size) * 4 + 3], pixels[(i * size + size - 1) * 4 + 3]), Math.Max(pixels[i * 4 + 3], pixels[((size - 1) * size + i) * 4 + 3])));
            Check(edge == 0, "mask stays inside the box: " + mask);
            Check(pixels.Where((_, i) => i % 4 == 3).Any(alpha => alpha > 150), "mask has ink: " + mask); // The gloss is 2/3 white.
        }
        int Ink(BotMarkerArt.Mask mask) => BotMarkerArt.Pixels(mask, size).Where((_, i) => i % 4 == 3).Sum(alpha => alpha);
        Check(Ink(BotMarkerArt.Mask.PlugOutline) > Ink(BotMarkerArt.Mask.PlugFace) && Ink(BotMarkerArt.Mask.PlugFace) > Ink(BotMarkerArt.Mask.PlugShade),
            "the outline is wider than the face, and the shade covers part of it");
        int centre = (int)(BotMarkerArt.BadgeX / BotMarkerArt.Box * size);
        Check(BotMarkerArt.Coverage(BotMarkerArt.Mask.BadgeFill, size, centre, centre) > .99f && BotMarkerArt.Coverage(BotMarkerArt.Mask.Cross, size, centre, centre) > .99f
            && BotMarkerArt.Coverage(BotMarkerArt.Mask.BadgeRing, size, 2, 2) == 0, "badge sits at its pivot, its X through the centre");
        var (_, _, width, height) = BotMarkerArt.Ink();
        Check(width > 40 && height > 40 && width < 80 && height < 80, "turned plug ink box (" + width + "x" + height + ")");
    }
}
