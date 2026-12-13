namespace BetterAstralParty;

// April Fools (AprilFools) without the game: the day, and the home button's hops (draft b-dodge.gif in
// artifacts/cc/april-fools-drafts, user-approved 2026-12-12) as offsets from its place in home units.
internal static class AprilFoolsPlan
{
    internal static bool IsDay(DateTime local) => local.Month == 4 && local.Day == 1;

    // The draft's hops from the button's first place at the top right, mirrored so they always head into the home.
    private static readonly (float X, float Y)[] Steps = { (-400f, 0f), (-250f, 300f), (0f, 300f) };

    // The offsets the button may take: the plate (width x height from x, y) and the hat above it inside the area, Edge in;
    // the button's own place always counts as inside, since its first place has the hat nearer the top than the edge allows.
    // Width and Height are the plate and hat together, for the room a turn needs.
    internal readonly record struct Room(float Left, float Right, float Top, float Bottom, float Width, float Height);

    internal static Room Bounds(float x, float y, float width, float height, float hat, float areaWidth, float areaHeight, float edge) =>
        new(Math.Min(x, edge) - x, Math.Max(x, areaWidth - edge - width) - x, Math.Min(y, edge + hat) - y, Math.Max(y, areaHeight - edge - height) - y,
            width, height + hat);

    // Each hop's offset, inside the room.
    internal static (float X, float Y)[] Hops(float x, float y, float width, float height, float hat, float areaWidth, float areaHeight, float edge)
    {
        float sx = x + width / 2 > areaWidth / 2 ? 1f : -1f, sy = y + height / 2 < areaHeight / 2 ? 1f : -1f;
        var room = Bounds(x, y, width, height, hat, areaWidth, areaHeight, edge);
        return Steps.Select(step => (Math.Clamp(sx * step.X, room.Left, room.Right), Math.Clamp(sy * step.Y, room.Top, room.Bottom))).ToArray();
    }

    // Where the run stands: offset, turn (degrees, FairyGUI's clockwise), the bubble's alpha and scale, and the end.
    internal readonly record struct Pose(float X, float Y, float Turn, float Bubble, float Pop, bool Done);

    // The run follows the pointer as the draft's pointer chases it (user-corrected 2026-12-12: the first build played it on a
    // timer). Stages 1 to 3 are the hops to hops[0..2]; each time the pointer reaches the landed button it takes the next,
    // and the fourth time, or Wait seconds after landing without it, stage 4 says the word; stage 5 glides home; 6 is the end.
    internal const int Word = 4, Glide = 5, End = 6;
    internal const float Hop = 0.24f, Settle = 0.15f, Wait = 4f, Say = 1f, Home = 0.5f;

    // The stage after `stage`, t seconds into it, with the pointer on the button or not.
    internal static int Next(int stage, float t, bool pointed) => stage switch
    {
        < Word when t >= Hop + Settle && pointed || t >= Hop + Wait => t >= Hop + Wait ? Word : stage + 1,
        Word when t >= Say => Glide,
        Glide when t >= Home => End,
        _ => stage
    };

    // Every pose stays in the room wherever the button was moved (user-requested 2026-12-13): a hop without room above for
    // its lift dips below instead, and the landing's overshoot and the turned box are held inside.
    internal static Pose At(int stage, float t, (float X, float Y)[] hops, Room room)
    {
        var pose = Free(stage, t, hops, room);
        if (pose.Done) return pose;
        var a = MathF.Abs(pose.Turn) * MathF.PI / 180f;
        float c = MathF.Cos(a), s = MathF.Sin(a);
        float mx = Math.Max(0f, (room.Width * (c - 1f) + room.Height * s) / 2f), my = Math.Max(0f, (room.Height * (c - 1f) + room.Width * s) / 2f);
        return pose with { X = Fit(pose.X, room.Left + mx, room.Right - mx), Y = Fit(pose.Y, room.Top + my, room.Bottom - my) };
    }

    private static Pose Free(int stage, float t, (float X, float Y)[] hops, Room room)
    {
        if (stage < Word)
        {
            var to = hops[stage - 1];
            if (t >= Hop) return new(to.X, to.Y, 0f, 0f, 1f, false);
            var from = stage == 1 ? (X: 0f, Y: 0f) : hops[stage - 2];
            var k = t / Hop;
            var lift = 46f * MathF.Sin(MathF.PI * k) * (Math.Min(from.Y, to.Y) - 46f >= room.Top ? -1f : 1f);
            return new(from.X + (to.X - from.X) * Back(k), from.Y + (to.Y - from.Y) * Back(k) + lift,
                -9f * MathF.Sin(MathF.PI * k) * (to.X < from.X ? 1f : -1f), 0f, 1f, false);
        }
        var last = hops[^1];
        if (stage == Word)
        {
            var pop = t < 0.12f ? 0.6f + 0.48f * Ease(t / 0.12f) : 1.08f - 0.08f * Ease(Math.Min(1f, (t - 0.12f) / 0.1f));
            return new(last.X, last.Y, -3f * MathF.Sin(t * MathF.PI * 6f) * Math.Max(0f, 1f - t), 1f, pop, false);
        }
        if (stage == Glide && t < Home)
        {
            var k = Ease(t / Home);
            return new(last.X * (1f - k), last.Y * (1f - k), 0f, t < Home / 2 ? 1f - t / (Home / 2) : 0f, 1f, false);
        }
        return new(0f, 0f, 0f, 0f, 1f, true);
    }

    // The word's capsule (width x height, its centre 70 right of the button's middle and 28 above its top, in the button's
    // units) as placed in the button, moved in so all of it at the pop's largest stays Edge inside the area.
    internal static (float X, float Y) BubbleAt(float menuX, float menuY, float scale, float menuWidth, float width, float height,
        float areaWidth, float areaHeight, float edge)
    {
        if (scale <= 0f) return (menuWidth / 2 + 70f, -28f);
        float hw = width * scale * 0.54f, hh = height * scale * 0.54f;
        float cx = Fit(menuX + (menuWidth / 2 + 70f) * scale, edge + hw, areaWidth - edge - hw), cy = Fit(menuY - 28f * scale, edge + hh, areaHeight - edge - hh);
        return ((cx - menuX) / scale, (cy - menuY) / scale);
    }

    private static float Fit(float value, float low, float high) => low > high ? (low + high) / 2f : Math.Clamp(value, low, high);

    private static float Ease(float t) => t * t * (3f - 2f * t);

    private static float Back(float t)
    {
        const float s = 1.4f;
        t -= 1f;
        return t * t * ((s + 1f) * t + s) + 1f;
    }
}
