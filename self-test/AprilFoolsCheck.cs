using BetterAstralParty;

// April Fools (2026-12-12): only the local April 1 counts, the hops stay inside the home above the bottom bar wherever the
// button was moved, every frame of a run keeps the turned button and the word's capsule on screen (2026-12-13), and every
// run ends exactly on the button's place with no turn or bubble left.
static class AprilFoolsCheck
{
    internal static void Run()
    {
        void Check(bool value, string name) { if (!value) throw new Exception("April Fools regression: " + name); }

        Check(AprilFoolsPlan.IsDay(new DateTime(2027, 4, 1, 0, 0, 0)) && AprilFoolsPlan.IsDay(new DateTime(2028, 4, 1, 23, 59, 59)), "the whole of April 1");
        Check(!AprilFoolsPlan.IsDay(new DateTime(2027, 3, 31, 23, 59, 59)) && !AprilFoolsPlan.IsDay(new DateTime(2027, 4, 2)) && !AprilFoolsPlan.IsDay(new DateTime(2027, 1, 4)),
            "no other day, January 4 included");

        // The 1920 x 1080 home less the 122-unit bar; the scaled button 343 x 170 with a 43 hat; edge 8.
        const float width = 343f, height = 170f, hat = 43f, areaWidth = 1920f, areaHeight = 958f, edge = 8f;
        // The first place, the four corners, the middles of the four sides and the middle of the home.
        foreach (var (x, y) in new[] { (1150f, 38f), (8f, 51f), (8f, 780f), (1569f, 780f), (800f, 400f), (1569f, 51f), (800f, 51f), (8f, 400f), (1569f, 400f), (800f, 780f) })
        {
            var hops = AprilFoolsPlan.Hops(x, y, width, height, hat, areaWidth, areaHeight, edge);
            var room = AprilFoolsPlan.Bounds(x, y, width, height, hat, areaWidth, areaHeight, edge);
            Check(hops.Length == 3, "three hops");
            foreach (var (dx, dy) in hops)
                Check(x + dx >= Math.Min(x, edge) - 0.01f && x + dx + width <= Math.Max(x + width, areaWidth - edge) + 0.01f
                    && y + dy - hat >= Math.Min(y - hat, edge) - 0.01f && y + dy + height <= Math.Max(y + height, areaHeight - edge) + 0.01f,
                    $"a hop from {x},{y} stays inside the home");
            Check(hops.Any(hop => Math.Abs(hop.X) + Math.Abs(hop.Y) > 100f), $"the button from {x},{y} really moves");
            // A pointer that chases it and one that never comes both reach the end, on the place with nothing left over.
            foreach (var chase in new[] { true, false })
            {
                var (stage, t, frames) = (1, 0f, 0);
                while (frames++ < 10000)
                {
                    // As AprilFools.Dodge does: the stage moves on first, then the pose is drawn.
                    var next = AprilFoolsPlan.Next(stage, t, chase);
                    if (next != stage) { stage = next; t = 0f; }
                    if (stage == AprilFoolsPlan.End) break;
                    var pose = AprilFoolsPlan.At(stage, t, hops, room);
                    Check(!pose.Done && float.IsFinite(pose.X) && float.IsFinite(pose.Y) && Math.Abs(pose.Turn) <= 9.01f && pose.Bubble is >= 0f and <= 1f,
                        $"the run from {x},{y} at stage {stage}, {t:0.00} s");
                    // The plate and hat turned about their middle stay inside the home, or no further out than the place itself.
                    var a = Math.Abs(pose.Turn) * MathF.PI / 180f;
                    float tall = height + hat, hx = (width * MathF.Cos(a) + tall * MathF.Sin(a)) / 2, hy = (tall * MathF.Cos(a) + width * MathF.Sin(a)) / 2;
                    float cx = x + pose.X + width / 2, cy = y + pose.Y - hat + tall / 2;
                    Check(cx - hx >= Math.Min(x, edge) - 0.5f && cx + hx <= Math.Max(x + width, areaWidth - edge) + 0.5f
                        && cy - hy >= Math.Min(y - hat, edge) - 0.5f && cy + hy <= Math.Max(y + height, areaHeight - edge) + 0.5f,
                        $"the run from {x},{y} stays on screen at stage {stage}, {t:0.00} s");
                    // The word's capsule, Korean and English widths, at the pop's largest.
                    if (pose.Bubble > 0f)
                        foreach (var bubble in new[] { 150f, 240f })
                        {
                            var (bx, by) = AprilFoolsPlan.BubbleAt(x + pose.X, y + pose.Y, 1f, width, bubble, 54f, areaWidth, areaHeight, edge);
                            float left = x + pose.X + bx - bubble * 0.54f, top = y + pose.Y + by - 54f * 0.54f;
                            Check(left >= edge - 0.01f && left + bubble * 1.08f <= areaWidth - edge + 0.01f && top >= edge - 0.01f && top + 54f * 1.08f <= areaHeight - edge + 0.01f,
                                $"the word's capsule from {x},{y} stays on screen");
                        }
                    t += 0.01f;
                }
                Check(stage == AprilFoolsPlan.End && AprilFoolsPlan.At(stage, 0f, hops, room) == new AprilFoolsPlan.Pose(0f, 0f, 0f, 0f, 1f, true),
                    $"the run from {x},{y} ends on the place (chased={chase})");
            }
        }
        // The draft's first place at the top right hops left, then down, as drawn.
        var first = AprilFoolsPlan.Hops(1150f, 38f, width, height, hat, areaWidth, areaHeight, edge);
        var firstRoom = AprilFoolsPlan.Bounds(1150f, 38f, width, height, hat, areaWidth, areaHeight, edge);
        Check(first[0] == (-400f, 0f) && first[1] == (-250f, 300f) && first[2] == (0f, 300f), "the draft's hops from the first place");
        Check(Math.Abs(AprilFoolsPlan.At(1, 0f, first, firstRoom).X) < 0.01f && AprilFoolsPlan.At(1, AprilFoolsPlan.Hop, first, firstRoom).X == -400f
            && AprilFoolsPlan.At(2, 9f, first, firstRoom) == new AprilFoolsPlan.Pose(-250f, 300f, 0f, 0f, 1f, false), "a hop starts on its place, lands on its target and waits there");
        // At the top there is no room to lift, so the first hop dips below its line; lower down it lifts as drawn.
        Check(AprilFoolsPlan.At(1, AprilFoolsPlan.Hop / 2, first, firstRoom).Y > 0f, "a hop at the top dips instead of lifting off the screen");
        var middle = AprilFoolsPlan.Hops(800f, 400f, width, height, hat, areaWidth, areaHeight, edge);
        Check(AprilFoolsPlan.At(1, AprilFoolsPlan.Hop / 2, middle, AprilFoolsPlan.Bounds(800f, 400f, width, height, hat, areaWidth, areaHeight, edge)).Y
            < Math.Min(0f, middle[0].Y) / 2, "a hop with room above still lifts");
        // Only the pointer reaching the landed button moves it on; the fourth time it says the word, as does waiting too long.
        Check(AprilFoolsPlan.Next(1, AprilFoolsPlan.Hop, true) == 1 && AprilFoolsPlan.Next(1, AprilFoolsPlan.Hop + AprilFoolsPlan.Settle, false) == 1
            && AprilFoolsPlan.Next(1, AprilFoolsPlan.Hop + AprilFoolsPlan.Settle, true) == 2 && AprilFoolsPlan.Next(3, AprilFoolsPlan.Hop + AprilFoolsPlan.Settle, true) == AprilFoolsPlan.Word
            && AprilFoolsPlan.Next(2, AprilFoolsPlan.Hop + AprilFoolsPlan.Wait, false) == AprilFoolsPlan.Word
            && AprilFoolsPlan.Next(AprilFoolsPlan.Word, AprilFoolsPlan.Say, false) == AprilFoolsPlan.Glide
            && AprilFoolsPlan.Next(AprilFoolsPlan.Glide, AprilFoolsPlan.Home, true) == AprilFoolsPlan.End, "the stages follow the pointer");
        Check(AprilFoolsPlan.At(AprilFoolsPlan.Word, 0.5f, first, firstRoom).Bubble == 1f && AprilFoolsPlan.At(AprilFoolsPlan.Glide, AprilFoolsPlan.Home - 0.01f, first, firstRoom).Bubble == 0f,
            "the bubble shows after the hops and is gone by the end");
    }
}
