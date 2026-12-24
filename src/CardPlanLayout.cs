namespace BetterAstralParty;

// Where the parts of Card Advice stand and how they move (user-settled 2026-12-23: motion.py rounds 3 and 4 and swap.py of
// artifacts/cc/card-combo-drafts). Units of the 1920 x 1080 fight panel; no Unity types, so the self-test checks it.
internal static class CardPlanLayout
{
    // A card at rest, and what a hovered or held one is enlarged by.
    internal const float CardWidth = 184, CardHeight = 270;
    // Up from the panel's lower edge: the capsule's middle and where the cords leave it.
    internal const float CapsuleLift = 294, CordLift = 280, CapsuleHeight = 54;
    internal const float CapsuleDelay = .32f, CordDelay = .1f, CordGrow = .25f, FigureDelay = .36f, FigureTime = .45f;
    internal const float Home = .26f, GlideDelay = .14f, Glide = .42f, Collapse = .22f, Leave = 1f, LeaveTime = .25f, Peek = .25f;

    internal static float Ease(float t) { t = 1 - Math.Clamp(t, 0f, 1f); return 1 - t * t; }
    internal static float Smooth(float t) { t = Math.Clamp(t, 0f, 1f); return t * t * (3 - 2 * t); }
    // Past the end by a little, then back.
    internal static float Back(float t) { t = Math.Clamp(t, 0f, 1f) - 1; return 1 + 2.2f * t * t * t + 1.2f * t * t; }

    // The point `reach` units up from a turned card's middle.
    internal static (float X, float Y) Head(float x, float y, float angle, float reach)
    {
        var turn = angle * MathF.PI / 180;
        return (x + reach * MathF.Sin(turn), y - reach * MathF.Cos(turn));
    }

    // The capsule stands over the middle of its cards' resting tops, off the own HP plate and off the opponent's READY!, which
    // lie to the left of an attacker's hand and to the right of a defender's the other way round. Where they end, from the panel's middle:
    private static (float Low, float High) Edges(bool attacking) => attacking ? (-278, 88) : (-34, 313);
    // The scale at which a capsule `width` wide fits between them.
    internal static float Fit(float width, float scale, bool attacking) { var (low, high) = Edges(attacking); return Math.Min(scale, (high - low) / width); }
    internal static float CapsuleX(float headSum, int heads, float panelWidth, float width, bool attacking)
    {
        var (low, high) = Edges(attacking);
        low += (panelWidth + width) / 2; high += (panelWidth - width) / 2;
        return low >= high ? (low + high) / 2 : Math.Clamp(headSum / heads, low, high);
    }

    // What the settings window's pictures show (now, the saving set, all cards): real figures, ATK 5 against HP 10 and DEF 2, and
    // DEF 2 and HP 5 against ATK 13, with 3~10, 2~6 and 1~3 (CardPlanCheck).
    internal static readonly (int Now, int Middle, int Then) ExampleAttack = (0, 86, 95), ExampleDefend = (56, 14, 5);

    // The capsule's middle while a card stands enlarged at (cardX, cardY), halfWidth by halfHeight around it (user, 2026-12-23: the capsule
    // lay on the card's art). It stays where the card leaves it free (step 0). Else it goes down to where neither HP plate is (1), and
    // there beside the card (2 left, 3 right): on the side away from the opponent's READY!, or on the other where there is no room. Always the same side,
    // so that it goes along with the pointer over the hand and crosses the card at one place only. `step` is the one it is on: it comes
    // back only when the card is clearly away, so that a card held at the edge does not make it go to and fro.
    internal const float Drop = 42, Beside = 32, RightEdge = 350, Slack = 20, Follow = .07f; // RightEdge: the Ready button and the cost capsule.
    internal static (float X, float Y, int Step) Aside(float x, float width, float height, float panelWidth, float panelHeight, float cardX, float cardY, float halfWidth, float halfHeight, bool attacking, int step)
    {
        float y = panelHeight - CapsuleLift, reach = width / 2 + halfWidth + Beside, left = cardX - reach, right = cardX + reach;
        bool Free(float at, float slack) => Math.Abs(x - cardX) >= reach + slack || Math.Abs(at - cardY) >= height / 2 + halfHeight + 4 + slack;
        if (Free(y, step > 0 ? Slack : 0)) return (x, y, 0);
        if (Free(y + Drop, step > 1 ? Slack : 0)) return (x, y + Drop, 1);
        var toRight = attacking ? left - width / 2 < 10 + (step == 3 ? Slack : 0) : right + width / 2 <= panelWidth - RightEdge - (step == 2 ? Slack : 0);
        return (toRight ? right : left, y + Drop, toRight ? 3 : 2);
    }

    // How far a card is held out of the hand (0 to 1), from its face's zoom.
    internal static float Held(float scale, float rest, float zoomed) => zoomed <= rest ? 0 : Math.Clamp((scale - rest) / (zoomed - rest), 0f, 1f);

    // A cord from the capsule to a card, from `from` to `to` of its length: at rest it bends out of the capsule and drops onto the
    // card's top; held, it runs to the card's middle, sags and trails behind (lag: where the card was a moment ago, minus where it is).
    // height: the panel's, plus how far the capsule stands below its place.
    internal static void Cord(Span<(float X, float Y)> path, float capsuleX, float height, float cardX, float cardY, float angle, float held,
        float lagX, float lagY, float from, float to)
    {
        var head = Head(cardX, cardY, angle, CardHeight / 2 - 14);
        float endX = head.X + (cardX - head.X) * held, endY = head.Y + (cardY - head.Y) * held;
        float startX = capsuleX + Math.Clamp((endX - capsuleX) * .6f, -70f, 70f), startY = height - CordLift;
        var up = Head(0, 0, angle, 1);
        float dx = endX - startX, dy = endY - startY, side = head.X - startX, sag = Math.Max(12f, 95f - MathF.Sqrt(dx * dx + dy * dy) * .16f);
        float x1 = startX + MathF.CopySign(Math.Min(150f, Math.Abs(side) * .62f), side), y1 = startY + 17;
        float x2 = head.X + up.X * 62, y2 = Math.Min(head.Y + up.Y * 62, head.Y - 30);
        x1 += (startX + dx * .3f + lagX * .25f - x1) * held; y1 += (startY + dy * .3f + sag + lagY * .25f - y1) * held;
        x2 += (startX + dx * .7f + lagX * .8f - x2) * held; y2 += (startY + dy * .7f + sag + lagY * .8f - y2) * held;
        for (var i = 0; i < path.Length; i++)
        {
            float u = from + (to - from) * i / (path.Length - 1), v = 1 - u, a = v * v * v, b = 3 * v * v * u, c = 3 * v * u * u, d = u * u * u;
            path[i] = (a * startX + b * x1 + c * x2 + d * endX, a * startY + b * y1 + c * y2 + d * endY);
        }
    }

    // The dashes of a cord to a further card (둘 다 표시), from the capsule on: how many of them, each from its start to its end. They
    // grow where the cord is longer than they reach.
    internal const float Dash = 17, DashGap = 13;
    internal static int Dashes(ReadOnlySpan<(float X, float Y)> path, Span<(float X, float Y, float EndX, float EndY)> dashes)
    {
        static float Length((float X, float Y) a, (float X, float Y) b) => MathF.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y));
        var length = 0f;
        for (var i = 1; i < path.Length; i++) length += Length(path[i - 1], path[i]);
        var period = Math.Max(Dash + DashGap, length / dashes.Length);
        int count = 0, at = 1; var passed = 0f;
        for (; count < dashes.Length && count * period < length - 6; count++) // No stub at the card.
        {
            var from = Point(path, count * period, ref at, ref passed);
            var to = Point(path, Math.Min(length, count * period + period * Dash / (Dash + DashGap)), ref at, ref passed);
            dashes[count] = (from.X, from.Y, to.X, to.Y);
        }
        return count;

        // The point `along` units into the path; at and passed: the piece it was last found on and the length before it.
        static (float X, float Y) Point(ReadOnlySpan<(float X, float Y)> path, float along, ref int at, ref float passed)
        {
            float piece;
            while (passed + (piece = Length(path[at - 1], path[at])) < along && at < path.Length - 1) { passed += piece; at++; }
            var t = piece <= 0 ? 0 : Math.Min(1f, (along - passed) / piece);
            return (path[at - 1].X + (path[at].X - path[at - 1].X) * t, path[at - 1].Y + (path[at].Y - path[at - 1].Y) * t);
        }
    }

    // A cord whose card was played, `t` (0 to 1) after it let go: swings while it runs home. The path ends at Rest(t) of its length.
    internal static float Rest(float t) => 1 - Smooth(t);
    internal static void Swing(Span<(float X, float Y)> path, float t)
    {
        Span<(float X, float Y)> old = stackalloc (float, float)[path.Length];
        path.CopyTo(old);
        for (var i = 0; i < path.Length; i++)
        {
            var (px, py) = old[Math.Max(0, i - 1)]; var (nx, ny) = old[Math.Min(old.Length - 1, i + 1)];
            float along = Rest(t) * i / (path.Length - 1), wave = 26 * MathF.Sin(along * 7 - t * 9) * along * t * (1 - t) * 2.2f;
            float tx = nx - px, ty = ny - py, length = MathF.Max(.001f, MathF.Sqrt(tx * tx + ty * ty));
            path[i] = (old[i].X - ty / length * wave, old[i].Y + tx / length * wave + 18 * along * t);
        }
    }

    // The capsule's swell when a light arrives, `t` seconds after the card was let go of.
    internal static float Bump(float t) => t < .8f * Home || t > 1.9f * Home ? 0 : MathF.Sin(MathF.PI * Math.Clamp((t / Home - .8f) / 1.1f, 0f, 1f));
}
