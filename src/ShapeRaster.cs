namespace BetterAstralParty;

// Antialiased rounded rectangles for SmoothShape (2026-11-01). One small nine-slice mask per shape: its margins hold the
// corners and the outline, its centre is two pixels that the image stretches; SmoothShape packs the masks into an atlas. The outline runs inside the bounds,
// as in FairyGUI's DrawRoundRect. Each pixel's coverage comes from the signed distance to the edge with a one-pixel ramp.
// Pure arithmetic, so the self-test runs it.
internal static class ShapeRaster
{
    internal const int Density = 2; // Texture pixels per UI unit; the image's textureScale maps them back.

    // Margin in texture pixels: the largest corner or the outline, plus one pixel for the ramp.
    internal static int Margin(float topLeft, float topRight, float bottomLeft, float bottomRight, float line) =>
        (int)MathF.Ceiling(Math.Max(Math.Max(Math.Max(topLeft, topRight), Math.Max(bottomLeft, bottomRight)), line) * Density) + 1;

    internal static int Size(int margin) => 2 * margin + 2;

    // RGBA32 pixels, rows bottom-up as Unity stores them; straight (not premultiplied) colours in 0..1. A transparent pixel
    // keeps the edge colour, so bilinear filtering never darkens the edge.
    internal static byte[] Pixels(int margin, float topLeft, float topRight, float bottomLeft, float bottomRight, float line,
        (float R, float G, float B, float A) fill, (float R, float G, float B, float A) stroke)
    {
        var size = Size(margin);
        var pixels = new byte[size * size * 4];
        var half = size / 2f;
        var width = line * Density;
        var radii = new[] { topLeft * Density, topRight * Density, bottomLeft * Density, bottomRight * Density };
        var edge = line > 0 ? stroke : fill;
        for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                // Distance from the pixel centre to the edge (negative inside), y measured down from the top.
                float qx = x + 0.5f - half, qy = y + 0.5f - half;
                var radius = Math.Min(radii[(qy < 0 ? 0 : 2) + (qx < 0 ? 0 : 1)], half);
                float dx = Math.Abs(qx) - (half - radius), dy = Math.Abs(qy) - (half - radius);
                var distance = MathF.Sqrt(Math.Max(dx, 0) * Math.Max(dx, 0) + Math.Max(dy, 0) * Math.Max(dy, 0)) + Math.Min(Math.Max(dx, dy), 0) - radius;
                float outer = Coverage(distance), inner = line > 0 ? Coverage(distance + width) : outer;
                float strokeAlpha = (outer - inner) * stroke.A, fillAlpha = inner * fill.A, alpha = strokeAlpha + fillAlpha;
                var i = ((size - 1 - y) * size + x) * 4;
                pixels[i] = Byte(alpha > 0 ? (strokeAlpha * stroke.R + fillAlpha * fill.R) / alpha : edge.R);
                pixels[i + 1] = Byte(alpha > 0 ? (strokeAlpha * stroke.G + fillAlpha * fill.G) / alpha : edge.G);
                pixels[i + 2] = Byte(alpha > 0 ? (strokeAlpha * stroke.B + fillAlpha * fill.B) / alpha : edge.B);
                pixels[i + 3] = Byte(alpha);
            }
        return pixels;
    }

    // The game's cost capsule (measured on a capture, 2026-12-24): blue-grey on the left, then squares of two dark greys, leaning a little, that
    // fade in. Opaque, rows bottom-up, one pixel a UI unit.
    internal static byte[] Checker(int width, int height)
    {
        const float cell = 11.5f, from = 30, to = 100;
        var pixels = new byte[width * height * 4];
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                float u = (x + .12f * y) / cell, v = (y - .06f * x) / cell + 100;
                float left = MathF.Floor(u), top = MathF.Floor(v);
                u -= left; v -= top;
                var edge = Math.Min(Math.Min(u, 1 - u), Math.Min(v, 1 - v)) * cell / 1.5f;
                var light = Math.Clamp(((int)left + (int)top) % 2 == 0 ? .5f + edge : .5f - edge, 0, 1);
                var fade = Math.Clamp((x - from) / (to - from), 0, 1);
                fade *= fade * (3 - 2 * fade);
                var i = ((height - 1 - y) * width + x) * 4;
                pixels[i] = Mix(41, 35, 23); pixels[i + 1] = Mix(45, 35, 23); pixels[i + 2] = Mix(51, 40, 25); pixels[i + 3] = 255;
                byte Mix(float plain, float bright, float dark) => (byte)MathF.Round(plain + (dark + (bright - dark) * light - plain) * fade);
            }
        return pixels;
    }

    // Copies a mask (rows bottom-up) into an atlas page (rows bottom-up) with its top-left at (x, y) counted from the page's
    // top, extruding the mask's edge texels into the padding around it as Clamp would, so filtering at a sprite's edge reads
    // the sprite itself.
    internal static void Blit(byte[] mask, int size, byte[] page, int pageSize, int x, int y, int padding)
    {
        for (var row = -padding; row < size + padding; row++)
            for (var column = -padding; column < size + padding; column++)
            {
                var from = ((size - 1 - Math.Clamp(row, 0, size - 1)) * size + Math.Clamp(column, 0, size - 1)) * 4;
                var to = ((pageSize - 1 - (y + row)) * pageSize + x + column) * 4;
                for (var i = 0; i < 4; i++) page[to + i] = mask[from + i];
            }
    }

    // Coverage of a point (UI units, y down) by a rounded rectangle, with the same one-pixel ramp at Density.
    internal static float RoundRect(float x, float y, float left, float top, float width, float height, float radius)
    {
        float halfX = width / 2, halfY = height / 2;
        float dx = Math.Abs(x - left - halfX) - (halfX - radius), dy = Math.Abs(y - top - halfY) - (halfY - radius);
        var distance = MathF.Sqrt(Math.Max(dx, 0) * Math.Max(dx, 0) + Math.Max(dy, 0) * Math.Max(dy, 0)) + Math.Min(Math.Max(dx, dy), 0) - radius;
        return Coverage(distance * Density);
    }

    // Coverage by the half-plane on the right of the line from a to b (y down: an upward line keeps what lies right of it).
    internal static float HalfPlane(float x, float y, float ax, float ay, float bx, float by)
    {
        float dx = bx - ax, dy = by - ay;
        var distance = -(dx * (y - ay) - dy * (x - ax)) / MathF.Sqrt(dx * dx + dy * dy);
        return Coverage(distance * Density);
    }

    // Move direction masks (2026-11-06), white with the same one-pixel ramp, rows bottom-up, centred in a size x size mask.
    // A notched arrowhead pointing right (the drafts' sticker shape), `length` pixels from notch corners to tip; `grow` widens
    // it all round by that many pixels, rounding its corners, for the outline bands drawn under it.
    internal static byte[] Arrowhead(int size, float length, float grow)
    {
        var points = new[] { (.55f, 0f), (-.45f, .55f), (-.15f, 0f), (-.45f, -.55f) };
        var pixels = new byte[size * size * 4];
        var half = size / 2f;
        for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
                White(pixels, size, x, y, Coverage(PolygonDistance(points, (x + .5f - half) / length, (y + .5f - half) / length) * length - grow));
        return pixels;
    }

    // The external-link mark (2026-12-15, draft 마 of artifacts/cc/github-link-drafts): a rounded box open at its top right
    // and an arrow leaving it there, in a size x size mask with 2 pixels of margin.
    internal static byte[] ExternalLink(int size)
    {
        var pixels = new byte[size * size * 4];
        float s = size - 4f, line = .12f * s;
        float P(float v) => 2f + v * s;
        var head = new[] { (P(.5f), P(.06f)), (P(.94f), P(.06f)), (P(.94f), P(.5f)) };
        for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                float px = x + .5f, py = y + .5f;
                var box = Math.Abs(BoxDistance(px, py, P(.06f), P(.2f), P(.8f), P(.94f), .14f * s)) - line / 2;
                var gap = BoxDistance(px, py, P(.42f), P(.12f), P(.9f), P(.58f), 0f);
                var shaft = SegmentDistance(px, py, P(.38f), P(.62f), P(.86f), P(.14f)) - line / 2;
                White(pixels, size, x, y, Coverage(Math.Min(Math.Min(Math.Max(box, -gap), shaft), PolygonDistance(head, px, py))));
            }
        return pixels;
    }

    // What lies at each distance (pixels, negative inside) from the edge of a rounded box that stands `inset` pixels inside a
    // size x size mask: a film, a ring or a glow with a see-through edge of its own, so it stays smooth when it is turned.
    internal static byte[] Contour(int size, float inset, float radius, Func<float, float> alpha)
    {
        var pixels = new byte[size * size * 4];
        for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
                White(pixels, size, x, y, alpha(BoxDistance(x + .5f, y + .5f, inset, inset, size - inset, size - inset, radius)));
        return pixels;
    }

    // The part of a contour from `inner` to `outer` pixels outside the edge.
    internal static Func<float, float> Between(float inner, float outer) => distance => Coverage(Math.Max(inner - distance, distance - outer));

    // The game blends in linear light, where a dark film or shadow looks much weaker and a light glow much stronger than the same opacity in
    // a drawing program: the opacity a dark part needs there to look like `alpha` in a draft.
    internal static float Film(float alpha) => 1 - MathF.Pow(1 - alpha, 2.2f);

    // The share of an edge softened over `soft` pixels (a Gaussian's sigma), `distance` pixels outside it.
    internal static float Soft(float distance, float soft) => 1 / (1 + MathF.Exp(1.7f * distance / soft));

    // A die's face as the game draws it in a fight (Fight/骰子底P1, 160 pixels): the colour out to 52 of its pixels with the die's double
    // square in it, `mark` darker, a black rim to 58, a grey line to 61 and a soft shadow; `unit` pixels of the mask to one of those.
    internal static byte[] Die(int size, float unit, (float R, float G, float B) fill, float mark)
    {
        var pixels = new byte[size * size * 4];
        for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                float px = Math.Abs(x + .5f - size / 2f), py = Math.Abs(y + .5f - size / 2f), far = MathF.Sqrt(px * px + py * py);
                float inside = Coverage(far - 52 * unit), rim = Coverage(far - 58 * unit), line = Coverage(far - 61 * unit), corner = (px + py) / MathF.Sqrt(2), side = unit / MathF.Sqrt(2);
                var dark = mark * Coverage(Math.Max(corner - 44 * side, far - 41 * unit)) * (1 - Coverage(Math.Max(29 * side - corner, corner - 33.7f * side)));
                var shadow = Film(.45f * MathF.Pow(Math.Clamp(1 - (far / unit - 61) / 14, 0f, 1f), 2));
                float Mix(float colour) => line * (rim * inside * colour * (1 - dark) + (1 - rim) * .52f);
                var alpha = Math.Max(line, shadow);
                var i = ((size - 1 - y) * size + x) * 4;
                pixels[i] = Byte(Mix(fill.R)); pixels[i + 1] = Byte(Mix(fill.G)); pixels[i + 2] = Byte(Mix(fill.B)); pixels[i + 3] = Byte(alpha);
            }
        return pixels;
    }

    // A yellow ring `wide` pixels across around a disc of `radius`, an ink line round it and a glow beyond, with its colours (the advised
    // button of Defend/Evade Advice).
    internal static byte[] Halo(int size, float radius, float wide, float line, float glow)
    {
        var pixels = new byte[size * size * 4];
        for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                float px = x + .5f - size / 2f, py = y + .5f - size / 2f, far = MathF.Sqrt(px * px + py * py) - radius;
                float ring = Coverage(far - wide), rim = Coverage(far - wide - line), out_ = (far - wide - line) / glow;
                // The settled draft's glow, as it looks in linear light: a dim gold that darkens on its way out.
                float soft = .48f * Math.Clamp((MathF.Exp(-2.35f * out_ * out_) - .09f) / .91f, 0f, 1f), gold = .43f * Math.Clamp(1 - out_, 0f, 1f);
                float yellow = Math.Max(ring, gold * (1 - rim)), alpha = Coverage(-far) * Math.Max(rim, soft);
                var i = ((size - 1 - y) * size + x) * 4;
                pixels[i] = Byte(.08f * rim + (1 - .08f * rim) * yellow); pixels[i + 1] = Byte(.07f * rim + (.886f - .07f * rim) * yellow); pixels[i + 2] = Byte(.06f * rim * (1 - yellow)); pixels[i + 3] = Byte(alpha);
            }
        return pixels;
    }

    // Dashes along the edge of a rounded box around the mask's middle, alike in all four quarters, a dash in the middle of its top
    // side: Card Advice's outline of a further card (2026-12-23). An outer line in its colour and over it an inner one, each `Wide`
    // across and `Longer` at both ends of a dash; the period is fitted to the box. The colours are in the mask, as two masks of a
    // whole card would take an atlas page each.
    internal static byte[] Dashed(int size, float halfX, float halfY, float radius, float on, float off,
        (float Wide, float Longer, float R, float G, float B) outer, (float Wide, float Longer, float R, float G, float B) inner)
    {
        var pixels = new byte[size * size * 4];
        float a = halfX - radius, b = halfY - radius, arc = radius * MathF.PI / 2, quarter = a + arc + b;
        var period = 2 * quarter / MathF.Max(1, MathF.Round(2 * quarter / (on + off)));
        var dash = period * on / (on + off);
        for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                float px = Math.Abs(x + .5f - size / 2f), py = Math.Abs(y + .5f - size / 2f), dx = px - a, dy = py - b;
                // How far the pixel lies from the edge, and how far along it from the top's middle.
                var (aside, along) = dx > 0 && dy > 0 ? (Math.Abs(MathF.Sqrt(dx * dx + dy * dy) - radius), a + radius * MathF.Atan2(dx, dy))
                    : dx <= 0 && (dy > 0 || halfY - py < halfX - px) ? (Math.Abs(py - halfY), px) : (Math.Abs(px - halfX), a + arc + b - py);
                var from = Math.Abs(along - period * MathF.Round(along / period)) - dash / 2;
                float over = Coverage(aside - inner.Wide / 2) * Coverage(from - inner.Longer), under = Math.Max(over, Coverage(aside - outer.Wide / 2) * Coverage(from - outer.Longer));
                var part = under > 0 ? over / under : 0;
                var i = ((size - 1 - y) * size + x) * 4;
                pixels[i] = Byte(outer.R + (inner.R - outer.R) * part); pixels[i + 1] = Byte(outer.G + (inner.G - outer.G) * part); pixels[i + 2] = Byte(outer.B + (inner.B - outer.B) * part);
                pixels[i + 3] = Byte(under);
            }
        return pixels;
    }

    // A band `width` pixels wide through the middle of the mask from side to side, for a line of stretched and turned pieces.
    internal static byte[] Band(int size, float width)
    {
        var pixels = new byte[size * size * 4];
        for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++) White(pixels, size, x, y, Coverage(Math.Abs(y + .5f - size / 2f) - width / 2));
        return pixels;
    }

    // A square standing on its corner, `radius` pixels from its middle to a corner: a line `line` wide around it, half see-through
    // inside and fading out `glow` pixels beyond.
    internal static byte[] Diamond(int size, float radius, float line, float glow)
    {
        var pixels = new byte[size * size * 4];
        for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var distance = (Math.Abs(x + .5f - size / 2f) + Math.Abs(y + .5f - size / 2f) - radius) / MathF.Sqrt(2f);
                var soft = .5f * (distance <= 0 ? 1 : MathF.Pow(Math.Max(0, 1 - distance / glow), 2));
                White(pixels, size, x, y, Math.Max(soft, Coverage(Math.Abs(distance) - line / 2)));
            }
        return pixels;
    }

    // Signed distance (negative inside) to a rounded box from (left, top) to (right, bottom).
    private static float BoxDistance(float x, float y, float left, float top, float right, float bottom, float radius)
    {
        float halfX = (right - left) / 2, halfY = (bottom - top) / 2;
        float dx = Math.Abs(x - left - halfX) - (halfX - radius), dy = Math.Abs(y - top - halfY) - (halfY - radius);
        return MathF.Sqrt(Math.Max(dx, 0) * Math.Max(dx, 0) + Math.Max(dy, 0) * Math.Max(dy, 0)) + Math.Min(Math.Max(dx, dy), 0) - radius;
    }

    private static float SegmentDistance(float x, float y, float ax, float ay, float bx, float by)
    {
        float dx = bx - ax, dy = by - ay;
        var t = Math.Clamp(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy), 0f, 1f);
        float ex = x - ax - t * dx, ey = y - ay - t * dy;
        return MathF.Sqrt(ex * ex + ey * ey);
    }

    // A single square texture keeps FairyGUI's radial fill centred on the 394 x 85 rail.
    internal const int InviteRailSize = 404, InviteLockSize = 76 * Density;
    internal static byte[] InviteRail()
    {
        const int size = InviteRailSize;
        var pixels = new byte[size * size * 4];
        for (var row = 0; row < size; row++)
            for (var col = 0; col < size; col++)
            {
                float x = col + .5f - size / 2, y = row + .5f - size / 2;
                White(pixels, size, col, row, Coverage(Math.Abs(BoxDistance(x, y, -197, -42.5f, 197, 42.5f, 29)) - 3));
            }
        return pixels;
    }

    // Travel at constant speed along the perimeter. A linear angle races across the long sides.
    internal static (float X, float Y, float Fill) InviteRimPoint(float progress)
    {
        const float arc = 29 * MathF.PI / 2, quarter = 168 + arc + 13.5f;
        var side = Math.Min(progress, 1 - progress);
        var d = Math.Min(side, .5f - side) * 4 * quarter;
        var a = Math.Clamp(d - 168, 0, arc) / 29;
        var x = Math.Min(d, 168) + 29 * MathF.Sin(a);
        var y = 13.5f + 29 * MathF.Cos(a) - Math.Max(d - 168 - arc, 0);
        if (side <= .25f) y = -y;
        var turn = MathF.Atan2(x, -y) / (2 * MathF.PI);
        return progress <= .5f ? (x, y, 1 - turn) : (-x, y, turn);
    }

    internal static byte[] InviteLock(bool open)
    {
        const int size = InviteLockSize;
        var pixels = new byte[size * size * 4];
        for (var row = 0; row < size; row++)
            for (var col = 0; col < size; col++)
            {
                float x = (col + .5f) / Density - 38, y = (row + .5f) / Density - 38;
                float sx = open ? x - 4.5f : x, sy = open ? y + 18 : y + 9;
                var wire = sy < 0 ? Math.Abs(MathF.Sqrt(sx * sx + sy * sy) - 10.5f)
                    : Math.Min(SegmentDistance(sx, sy, -10.5f, 0, -10.5f, open ? 1 : 10),
                        SegmentDistance(sx, sy, 10.5f, 0, 10.5f, open ? 19 : 10));
                var body = BoxDistance(x, y, -18.75f, -5.25f, 18.75f, 23.25f, 6.8f);
                var color = wire <= 2.15f && body > 0 ? 0xffffff : 0x06050a;
                if (body < -3.3f)
                {
                    color = BoxDistance(x, y, -15.5f, 15, 15.5f, 20.1f, 2) <= 0 ? 0xffa11f : 0xffd640;
                    if (SegmentDistance(x, y, -13, -.5f, -6, -.5f) < .8f) color = 0xffffff;
                    var dy = y - 6.7f;
                    if (x * x + dy * dy <= 4.15f * 4.15f || y is >= 7 and <= 15.5f && Math.Abs(x) <= 1.8f + (y - 7) * .9f / 8.5f) color = 0x110f16;
                }
                var i = ((size - 1 - row) * size + col) * 4;
                pixels[i] = (byte)(color >> 16); pixels[i + 1] = (byte)((color >> 8) & 255); pixels[i + 2] = (byte)(color & 255);
                pixels[i + 3] = Byte(Coverage(Math.Min(body, wire - 5.1f) * Density));
            }
        return pixels;
    }

    // The replay capsule uses 16-unit marks beside a count and 18-unit marks on their own.
    // Keep the holes transparent so the capsule colour comes through the clock and warning sign.
    internal const int ReplaySize = 24;
    internal static byte[] ReplayMark(ReplayPhase phase)
    {
        const int size = ReplaySize * Density;
        var pixels = new byte[size * size * 4];
        var scale = phase is ReplayPhase.Empty or ReplayPhase.Done or ReplayPhase.Partial ? 1f : 18f / 16;
        for (int row = 0; row < size; row++)
            for (int col = 0; col < size; col++)
            {
                float x = (col + .5f - size / 2) / (Density * scale), y = (row + .5f - size / 2) / (Density * scale);
                float Line(float a, float b, float c, float d) => SegmentDistance(x, y, a, b, c, d);
                float Point(float a, float b) => MathF.Sqrt((x - a) * (x - a) + (y - b) * (y - b));
                float radius = Point(0, 0);
                float distance;
                switch (phase)
                {
                    case ReplayPhase.Ready:
                        var angle = MathF.Atan2(y, x) * (180 / MathF.PI);
                        var arc = angle is >= -149 and <= 139 ? MathF.Abs(radius - 6.35f) : float.MaxValue;
                        distance = Math.Min(Math.Min(arc, Point(-4.79f, 4.17f)) - 1.35f,
                            Math.Max(Math.Max(-8.5f - x, y + .5f), (x - y + .5f) * .7071f));
                        break;
                    case ReplayPhase.Queued:
                        distance = Math.Min(MathF.Abs(radius - 6.71125f) - .96875f,
                            Math.Min(Line(0, -3.8f, 0, .25f), Line(0, .25f, 3, 2.1f)) - 1.0075f);
                        break;
                    case ReplayPhase.Restoring:
                        if (y > 0) { x = -x; y = -y; }
                        var band = MathF.Atan2(y, x) * (180 / MathF.PI) is >= -162 and <= -37
                            ? MathF.Abs(radius - 6.1f) : float.MaxValue;
                        distance = Math.Min(Math.Min(band, Point(-5.8f, -1.89f)) - 1.271f,
                            Math.Max(Math.Max(x - 7, y + 1.8f), (-x - y - 1) * .7071f));
                        break;
                    case ReplayPhase.Empty:
                        x = Math.Abs(x);
                        distance = Math.Min(Math.Min(Line(0, -5.5f, 4, -5.5f), Line(4, -5.5f, 7, -1)),
                            Math.Min(Line(7, -1, 7, 5), Line(7, 5, 0, 5)));
                        distance = Math.Min(distance, Math.Min(Line(7, -1, 3, -1),
                            Math.Min(Line(3, -1, 2, 1), Line(2, 1, 0, 1)))) - 1.1f;
                        break;
                    case ReplayPhase.Done:
                        distance = Math.Min(Line(-6.1f, -.1f, -1.6f, 4.6f), Line(-1.6f, 4.6f, 6.6f, -4.7f)) - 1.55f;
                        break;
                    case ReplayPhase.Partial:
                        var triangle = Math.Max(y - 7.5f, (1.65f * Math.Abs(x) - y - 9) / 1.93f);
                        var cutout = Math.Min(Line(0, -2.05f, 0, 2.2625f) - 1.13f, Point(0, 5.2f) - 1.19f);
                        distance = Math.Max(triangle, -cutout);
                        break;
                    default:
                        distance = Math.Min(Line(-4.7f, -4.7f, 4.7f, 4.7f), Line(-4.7f, 4.7f, 4.7f, -4.7f)) - 1.55f;
                        break;
                }
                White(pixels, size, col, row, Coverage(distance * Density * scale));
            }
        return pixels;
    }

    // Staggered print dots, with the first centre two units inside the mask.
    internal static byte[] Dots(int size, int columns, int rows, float dx, float dy, float radius, float growth = 0)
    {
        var pixels = new byte[size * size * 4];
        for (var j = 0; j < rows; j++)
            for (var i = 0; i < columns; i++)
            {
                var cx = (2 + dx * i + (j % 2) * MathF.Floor(dx / 2)) * Density;
                var cy = (2 + dy * j) * Density;
                var r = (radius + growth * i) * Density;
                for (var y = Math.Max(0, (int)(cy - r - 1)); y < Math.Min(size, cy + r + 1); y++)
                    for (var x = Math.Max(0, (int)(cx - r - 1)); x < Math.Min(size, cx + r + 1); x++)
                    {
                        var a = x + 0.5f - cx;
                        var b = y + 0.5f - cy;
                        White(pixels, size, x, y, Coverage(MathF.Sqrt(a*a + b*b) - r));
                    }
            }
        return pixels;
    }

    // Any polygon (points in mask pixels, y down), grown all round by `grow` pixels: the Delay Range's paper plane (2026-12-13).
    internal static byte[] Polygon(int size, (float X, float Y)[] points, float grow)
    {
        var pixels = new byte[size * size * 4];
        for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
                White(pixels, size, x, y, Coverage(PolygonDistance(points, x + .5f, y + .5f) - grow));
        return pixels;
    }

    // A ring of `radius` pixels: its lower (front) half a solid band `front` wide, its upper (back) half `dashes` dashes
    // `back` wide that start and end where the front band does (no back half when back is 0).
    internal static byte[] Ring(int size, float radius, float front, float back, int dashes)
    {
        var pixels = new byte[size * size * 4];
        var half = size / 2f;
        var period = 2 * MathF.PI * radius / (2 * dashes - 1); // Dashes and gaps of one length, a dash at each end.
        for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                float qx = x + .5f - half, qy = y + .5f - half; // y down: the back half has qy < 0.
                var band = Math.Abs(MathF.Sqrt(qx * qx + qy * qy) - radius);
                var coverage = Coverage(band - front / 2) * Math.Clamp(.5f + qy, 0f, 1f);
                if (back > 0)
                {
                    // Arc length over the back half from its right end; each period opens with a dash half a period long.
                    var along = Math.Clamp(MathF.Atan2(-qy, qx), 0f, MathF.PI) * radius % period;
                    var dash = Coverage(Math.Abs(along - period / 4) - period / 4);
                    coverage = Math.Max(coverage, Coverage(band - back / 2) * dash * Math.Clamp(.5f - qy, 0f, 1f));
                }
                White(pixels, size, x, y, coverage);
            }
        return pixels;
    }

    // The right half of a ring of `radius` pixels, its band `width` wide, cut straight `gap` pixels right of the ring's middle,
    // so two of them leave a space at the top and the bottom: Skill Check Before Moving's rim (2026-12-16).
    internal static byte[] HalfRing(int size, float radius, float width, float gap)
    {
        var pixels = new byte[size * size * 4];
        var half = size / 2f;
        for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                float qx = x + .5f - half, qy = y + .5f - half;
                White(pixels, size, x, y, Coverage(Math.Abs(MathF.Sqrt(qx * qx + qy * qy) - radius) - width / 2) * Coverage(gap - qx));
            }
        return pixels;
    }

    // How a mask lies on the ground (2026-11-06): given the screen images (ax, ay) and (bx, by) of the mask's x and y axes
    // (y down), the rotation, scale and rotation (degrees, clockwise) that make them, outer first, the order of a FairyGUI
    // holder and its child image. Blinn's 2x2 split; ScaleY is not positive for a mirrored or flat view.
    internal static (float Turn, float ScaleX, float ScaleY, float Spin) Ground(float ax, float ay, float bx, float by)
    {
        float e = (ax + by) / 2, f = (ax - by) / 2, g = (ay + bx) / 2, h = (ay - bx) / 2;
        float q = MathF.Sqrt(e * e + h * h), r = MathF.Sqrt(f * f + g * g), a = MathF.Atan2(g, f), b = MathF.Atan2(h, e);
        return ((b + a) * 90 / MathF.PI, q + r, q - r, (b - a) * 90 / MathF.PI);
    }

    // The controls of a settings row whose feature is closed (user-chosen 2026-12-25, snapped.py of
    // artifacts/cc/optimization-row-drafts): the control drawn in red and broken in two along a crack, the halves leaning
    // apart from its bottom middle. `whole` draws the check unbroken in green, for a row that says something is active.
    internal enum Control { Check, Switch, Disc, Bar }
    // Room round the control for its leaning halves, in units.
    private const float SnapRoom = 6;
    private static readonly (float R, float G, float B) SnapRed = (214 / 255f, 45 / 255f, 50 / 255f), SnapEdge = (170 / 255f, 34 / 255f, 40 / 255f), SnapGreen = (24 / 255f, 148 / 255f, 72 / 255f), SnapWhite = (1f, 1f, 1f), SnapGrey = (168 / 255f, 160 / 255f, 146 / 255f);

    // The square the picture fills, in units; the control stands in its middle.
    internal static float SnapSize(Control control) => (control switch { Control.Switch => 64, Control.Bar => 120, _ => 22 }) + 2 * SnapRoom;

    internal static byte[] Snap(Control control, bool whole)
    {
        var (width, height, apart, turn, slip) = control switch
        {
            Control.Check => (22f, 22f, .45f, 3f, .9f), Control.Switch => (64f, 32f, 1.3f, 5f, 1f), Control.Disc => (22f, 22f, .8f, 5f, .7f), _ => (120f, 14f, 1.6f, 2.6f, .8f)
        };
        (float X, float Y)[] crack = control switch
        {
            Control.Check => new[] { (15f, -6f), (12.4f, 7f), (14.6f, 10.4f), (12.2f, 14f), (13f, 28f) },
            Control.Switch => new[] { (42.5f, -6f), (35f, 11f), (43f, 17f), (34.5f, 24f), (38.5f, 38f) },
            Control.Disc => new[] { (14.4f, -6f), (9f, 6.6f), (14f, 10.2f), (8.4f, 15.4f), (10.6f, 28f) },
            _ => new[] { (66f, -6f), (59f, 4f), (66f, 8.5f), (58f, 20f) }
        };
        var square = SnapSize(control);
        var size = (int)(square * Density);
        var pixels = new byte[size * size * 4];
        float left = (square - width) / 2, top = (square - height) / 2;
        var halves = new (float X, float Y)[2][];
        for (var side = 0; side < 2; side++)
        {
            var end = side == 0 ? -SnapRoom : width + SnapRoom;
            halves[side] = crack.Prepend((end, -SnapRoom)).Append((end, height + SnapRoom)).ToArray();
        }
        for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                float px = (x + .5f) / Density - left, py = (y + .5f) / Density - top, r = 0, g = 0, b = 0, a = 0;
                for (var side = 0; side < (whole ? 1 : 2); side++)
                {
                    float qx = px, qy = py, part = 1;
                    if (!whole)
                    {
                        // Back from where the half leans to where it stood.
                        var sign = side == 0 ? -1 : 1;
                        var (sin, cos) = MathF.SinCos(-sign * turn * MathF.PI / 180);
                        float ox = px - sign * apart - width / 2, oy = py - sign * slip - height;
                        qx = ox * cos - oy * sin + width / 2; qy = ox * sin + oy * cos + height;
                        part = Coverage(PolygonDistance(halves[side], qx, qy) * Density);
                    }
                    var (pr, pg, pb, pa) = Paint(control, whole, qx, qy);
                    pa *= part;
                    // Premultiplied, the second half over the first.
                    r = pr * pa + r * (1 - pa); g = pg * pa + g * (1 - pa); b = pb * pa + b * (1 - pa); a = pa + a * (1 - pa);
                }
                var i = ((size - 1 - y) * size + x) * 4;
                // A clear pixel keeps the control's red (the whole check its green), so filtering never darkens the edge.
                var clear = whole ? SnapGreen : SnapRed;
                pixels[i] = Byte(a > 0 ? r / a : clear.R); pixels[i + 1] = Byte(a > 0 ? g / a : clear.G); pixels[i + 2] = Byte(a > 0 ? b / a : clear.B); pixels[i + 3] = Byte(a);
            }
        return pixels;
    }

    // The control's colour at a point, in units from its top-left corner.
    private static (float R, float G, float B, float A) Paint(Control control, bool whole, float x, float y)
    {
        (float R, float G, float B, float A) at = default;
        void Lay((float R, float G, float B) colour, float distance)
        {
            var a = Coverage(distance * Density);
            if (a <= 0) return;
            var under = at.A * (1 - a);
            at = ((colour.R * a + at.R * under) / (a + under), (colour.G * a + at.G * under) / (a + under), (colour.B * a + at.B * under) / (a + under), a + under);
        }
        float Disc(float cx, float cy, float radius) => MathF.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - radius;
        switch (control)
        {
            case Control.Check:
                Lay(whole ? SnapGreen : SnapRed, Disc(11, 11, 10.8f));
                Lay(SnapWhite, Math.Min(SegmentDistance(x, y, 5.6f, 11.4f, 9.4f, 15.2f), SegmentDistance(x, y, 9.4f, 15.2f, 16.6f, 7.2f)) - 1.5f);
                break;
            case Control.Switch:
                Lay(SnapEdge, BoxDistance(x, y, 0, 0, 64, 32, 16));
                Lay(SnapRed, BoxDistance(x, y, 2.5f, 2.5f, 61.5f, 29.5f, 13.5f));
                Lay(SnapEdge, Disc(16, 16, 11.5f));
                Lay(SnapWhite, Disc(16, 16, 9.3f));
                break;
            case Control.Disc: Lay(SnapRed, Disc(11, 11, 10.3f)); break;
            default:
                Lay(SnapGrey, BoxDistance(x, y, 0, 0, 120, 14, 7));
                Lay(SnapWhite, BoxDistance(x, y, 1.6f, 1.6f, 118.4f, 12.4f, 5.4f));
                Lay(SnapRed, BoxDistance(x, y, 2.5f, 2.5f, 74, 11.5f, 4.5f));
                break;
        }
        return at;
    }

    // Distance from a point to a polygon's edge, negative inside (even-odd rule).
    private static float PolygonDistance((float X, float Y)[] points, float x, float y)
    {
        var nearest = float.MaxValue;
        var inside = false;
        for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
        {
            var (ax, ay) = points[j];
            var (bx, by) = points[i];
            float dx = bx - ax, dy = by - ay;
            var t = Math.Clamp(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy), 0f, 1f);
            float ex = x - ax - t * dx, ey = y - ay - t * dy;
            nearest = Math.Min(nearest, ex * ex + ey * ey);
            if (ay > y != by > y && x < ax + (y - ay) * dx / dy) inside = !inside;
        }
        return (inside ? -1 : 1) * MathF.Sqrt(nearest);
    }

    private static void White(byte[] pixels, int size, int x, int y, float alpha)
    {
        var i = ((size - 1 - y) * size + x) * 4;
        pixels[i] = pixels[i + 1] = pixels[i + 2] = 255;
        pixels[i + 3] = Byte(alpha);
    }

    private static float Coverage(float distance) => Math.Clamp(0.5f - distance, 0f, 1f);
    private static byte Byte(float value) => (byte)MathF.Round(Math.Clamp(value, 0f, 1f) * 255f);
}
