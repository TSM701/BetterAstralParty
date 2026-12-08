namespace BetterAstralParty;

// BOT Marker's decisions and motion (user-designed 2026-12-08, drafts in artifacts/cc/bot-badge): which bar is marked and
// how each part moves. Pure arithmetic, so the self-test runs it.
internal static class BotMarkerPlan
{
    // Pop 나 (the shop bulk card's pop): 0.22 s, alpha min(1, 1.6 t), scale 0.5 + 0.5 EaseOutBack(t, 1.4); close 0.16 s.
    internal const float Open = 0.22f, Close = 0.16f, Lead = 0.15f, CheckAt = 0.08f, CheckHold = 0.9f;

    // Marked: a player seen as a person at least once in this room whose connection is lost. Fill bots are never marked,
    // and a missing value is unknown, never offline.
    internal static bool Marked(bool humanSeen, bool? online) => humanSeen && online == false;

    internal static float EaseOutBack(float t, float s = 1.4f)
    {
        var u = t - 1;
        return 1 + (s + 1) * u * u * u + s * u * u;
    }

    // (alpha, scale) of a part opening `t` seconds ago; null before it starts.
    internal static (float Alpha, float Scale)? Opening(float t)
    {
        if (t < 0) return null;
        var u = Math.Min(1f, t / Open);
        return (Math.Min(1f, 1.6f * u), 0.5f + 0.5f * EaseOutBack(u));
    }

    // (alpha, scale) of a part closing `t` seconds ago; full before it starts, null once closed.
    internal static (float Alpha, float Scale)? Closing(float t)
    {
        if (t < 0) return (1f, 1f);
        if (t >= Close) return null;
        var u = t / Close;
        return (1 - u, 1 - 0.04f * u);
    }

    private static (float Alpha, float Scale)? Both((float Alpha, float Scale)? a, (float Alpha, float Scale)? b) =>
        a is { } x && b is { } y ? (x.Alpha * y.Alpha, x.Scale * y.Scale) : null;

    // One bar's marker. OffAt is when the plug popped (negative infinity: shown settled, as at first sight); OnAt when the
    // connection came back (positive infinity: not yet).
    internal sealed class State
    {
        internal long Player;
        internal bool Marked;
        internal float OffAt = float.NegativeInfinity, OnAt = float.PositiveInfinity;
    }

    // A change is animated only when it happens while the bar is watched; a bar first seen marked, or now showing another
    // player (a reused list item), shows the marker settled.
    internal static void Step(State state, bool fresh, long player, bool marked, float now)
    {
        if (fresh || state.Player != player)
        {
            state.Player = player;
            state.Marked = marked;
            state.OffAt = float.NegativeInfinity;
            state.OnAt = marked ? float.PositiveInfinity : float.NegativeInfinity;
            return;
        }
        if (marked == state.Marked) return;
        state.Marked = marked;
        if (marked) (state.OffAt, state.OnAt) = (now, float.PositiveInfinity);
        else state.OnAt = now;
    }

    internal static float CheckEnd(State state) => state.OnAt + CheckAt + Open + CheckHold;

    // Reconnect R2: BOT closes at once, the red X badge closes while a green check pops, and the plug with the check stays
    // 0.9 s, then closes.
    internal static ((float Alpha, float Scale)? Tag, (float Alpha, float Scale)? Plug, (float Alpha, float Scale)? Cross, (float Alpha, float Scale)? Check)
        Parts(State state, float now)
    {
        var end = CheckEnd(state);
        var plug = Both(Opening(now - state.OffAt), Closing(now - end));
        var tag = Both(Opening(now - state.OffAt - Lead), Closing(now - state.OnAt));
        var cross = Both(Opening(now - state.OffAt), Closing(now - state.OnAt));
        var check = Both(Opening(now - state.OnAt - CheckAt), Closing(now - end));
        return (tag, plug, cross, check);
    }

    // Nothing of ours shows any more.
    internal static bool Gone(State state, float now) => !state.Marked && now >= CheckEnd(state) + Close;

    // Parts still move: their values change from frame to frame.
    internal static bool Moving(State state, float now) =>
        now >= state.OffAt && now < state.OffAt + Lead + Open || now >= state.OnAt && now < CheckEnd(state) + Close;
}

// The connection-lost icon 다 (drafts6/icons.py, user-chosen 2026-12-08): a white plug in a thick black outline turned 40
// degrees, its face shading to gray toward the bottom, and a round badge at its lower right, red with a white X when lost
// and green with a white check when back. White masks in a 64-unit box, rows bottom-up as ShapeRaster's, tinted by images.
internal static class BotMarkerArt
{
    internal const float Box = 64, Outline = 4.2f, Fill = 0.94f, Turn = 40f, ShadeFrom = 0.42f;
    internal const float BadgeX = 47, BadgeY = 47, BadgeRing = 15, BadgeFill = 11.4f, Stroke = 1.9f;
    private static (float MinX, float MinY, float Width, float Height)? _ink;

    internal enum Mask { PlugOutline, PlugFace, PlugShade, BadgeRing, BadgeFill, Cross, Check, Gloss }

    private static float RoundBox(float x, float y, float x0, float y0, float x1, float y1, float r)
    {
        float hx = (x1 - x0) / 2 - r, hy = (y1 - y0) / 2 - r;
        float dx = Math.Abs(x - (x0 + x1) / 2) - hx, dy = Math.Abs(y - (y0 + y1) / 2) - hy;
        float ox = Math.Max(dx, 0), oy = Math.Max(dy, 0);
        return MathF.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(dx, dy), 0) - r;
    }

    private static float Segment(float x, float y, float ax, float ay, float bx, float by, float radius)
    {
        float px = x - ax, py = y - ay, vx = bx - ax, vy = by - ay;
        var h = Math.Clamp((px * vx + py * vy) / (vx * vx + vy * vy), 0f, 1f);
        float dx = px - vx * h, dy = py - vy * h;
        return MathF.Sqrt(dx * dx + dy * dy) - radius;
    }

    // icons.py plug(top=2): two prongs, a rounded body, a narrower neck and the cable, pointing up (signed distance, units).
    internal static float Plug(float x, float y)
    {
        const float top = 2, cx = 32;
        var d = RoundBox(x, y, cx - 10.5f, top, cx - 4.5f, top + 15, 2.2f);
        d = Math.Min(d, RoundBox(x, y, cx + 4.5f, top, cx + 10.5f, top + 15, 2.2f));
        d = Math.Min(d, RoundBox(x, y, cx - 16, top + 12, cx + 16, top + 31, 7));
        d = Math.Min(d, RoundBox(x, y, cx - 8, top + 26, cx + 8, top + 42, 5));
        return Math.Min(d, Segment(x, y, cx, top + 40, cx, top + 58, 3.5f));
    }

    // The outlined plug turned clockwise about the box centre, as PIL's rotate(-40) does on a y-down image.
    private static (float X, float Y) Turned(float x, float y)
    {
        float c = MathF.Cos(Turn * MathF.PI / 180), s = MathF.Sin(Turn * MathF.PI / 180), dx = x - 32, dy = y - 32;
        return (32 + dx * c - dy * s, 32 + dx * s + dy * c);
    }

    private static (float X, float Y) Unturned(float x, float y)
    {
        float c = MathF.Cos(Turn * MathF.PI / 180), s = MathF.Sin(Turn * MathF.PI / 180), dx = x - 32, dy = y - 32;
        return (32 + dx * c + dy * s, 32 - dx * s + dy * c);
    }

    // The turned outline's ink box: the plug is cropped to it and fitted to the box at 94 %, as fit() does.
    internal static (float MinX, float MinY, float Width, float Height) Ink()
    {
        if (_ink is { } ink) return ink;
        float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
        for (var y = -8f; y <= 72; y += .25f)
            for (var x = 8f; x <= 56; x += .25f)
                if (Plug(x, y) <= Outline)
                {
                    var (tx, ty) = Turned(x, y);
                    minX = Math.Min(minX, tx); minY = Math.Min(minY, ty); maxX = Math.Max(maxX, tx); maxY = Math.Max(maxY, ty);
                }
        return (_ink = (minX, minY, maxX - minX, maxY - minY)).Value;
    }

    // Coverage of mask pixel (column, row) of a size x size mask, row 0 at the top.
    internal static float Coverage(Mask mask, int size, int column, int row)
    {
        float bx = (column + .5f) * Box / size, by = (row + .5f) * Box / size;
        switch (mask)
        {
            case Mask.PlugOutline or Mask.PlugFace or Mask.PlugShade:
            {
                var (minX, minY, width, height) = Ink();
                var k = Fill * Box / Math.Max(width, height);
                float ix = minX + (bx - (Box - k * width) / 2) / k, iy = minY + (by - (Box - k * height) / 2) / k;
                var (x, y) = Unturned(ix, iy);
                var pixel = Box / (size * k);
                var d = Plug(x, y) - (mask == Mask.PlugOutline ? Outline : 0);
                var cover = Ramp(d / pixel);
                if (mask != Mask.PlugShade) return cover;
                // White faces fade to gray toward the bottom of the ink (icons.py shade).
                return cover * Math.Max(0f, ((iy - minY) / height - ShadeFrom) / (1 - ShadeFrom));
            }
            case Mask.BadgeRing or Mask.BadgeFill:
            {
                var r = MathF.Sqrt((bx - BadgeX) * (bx - BadgeX) + (by - BadgeY) * (by - BadgeY));
                return Ramp((r - (mask == Mask.BadgeRing ? BadgeRing : BadgeFill)) * size / Box);
            }
            case Mask.Cross:
                return Ramp(Math.Min(Segment(bx, by, BadgeX - 5, BadgeY - 5, BadgeX + 5, BadgeY + 5, Stroke),
                    Segment(bx, by, BadgeX - 5, BadgeY + 5, BadgeX + 5, BadgeY - 5, Stroke)) * size / Box);
            case Mask.Check:
                return Ramp(Math.Min(Segment(bx, by, BadgeX - 5.6f, BadgeY + .4f, BadgeX - 1.6f, BadgeY + 4.4f, Stroke),
                    Segment(bx, by, BadgeX - 1.6f, BadgeY + 4.4f, BadgeX + 5.8f, BadgeY - 4.4f, Stroke)) * size / Box);
            default:
            {
                // The badge's gloss: an ellipse at 2/3 white.
                const float a = 3.5f, b = 1.5f, cx = BadgeX - 2.5f, cy = BadgeY - 7;
                var e = MathF.Sqrt((bx - cx) * (bx - cx) / (a * a) + (by - cy) * (by - cy) / (b * b));
                return Ramp((e - 1) * b * size / Box) * (170f / 255f);
            }
        }
    }

    private static float Ramp(float distance) => Math.Clamp(0.5f - distance, 0f, 1f);

    // RGBA32 white with the coverage as alpha, rows bottom-up as Unity stores them.
    internal static byte[] Pixels(Mask mask, int size)
    {
        var pixels = new byte[size * size * 4];
        for (var row = 0; row < size; row++)
            for (var column = 0; column < size; column++)
            {
                var i = ((size - 1 - row) * size + column) * 4;
                pixels[i] = pixels[i + 1] = pixels[i + 2] = 255;
                pixels[i + 3] = (byte)MathF.Round(Coverage(mask, size, column, row) * 255f);
            }
        return pixels;
    }
}
