using System;
using System.Collections.Generic;
using System.Linq;

namespace BetterAstralParty;

// Air Bag Effect (user-requested 2026-12-19): when the Airbag chip saves its holder in a fight, when that is and how the glow
// runs (drafts 라2 and 막기-가 of artifacts/cc/airbag-drafts, after Dead by Daylight's Dead Hard: the whole body flashes white,
// then keeps its own colours, darker, with a white edge on a dark stage, while the chip's airbag bursts open before it, takes
// the hit and flies up over the damage number). No unity types, so the self-test checks it.
internal static class AirbagPlan
{
    internal const int Relic = 50086, Buff = 5008601;
    // What a save costs. The Relic table gives this chip no Params; only its text names the 6, and the logged saves match it.
    internal const int Energy = 6;
    internal const float End = 1.7f;

    // change: the server's raw HP change for the hit. "Damage larger than current HP" is the chip's text, so a hit for exactly
    // the HP left keeps the KO show (not observed yet).
    internal static bool Saves(bool holder, int energy, int hp, int change) => holder && energy >= Energy && hp > 0 && (long)hp + change < 0;

    internal enum Outcome { Waiting, Saved, Ko }

    // What the server did after the show: a save takes the energy and leaves the HP, a KO takes the HP. Any other change is not
    // this hit's answer yet.
    internal static Outcome After(int energyBefore, int energy, int hp) =>
        hp <= 0 ? Outcome.Ko : energy <= energyBefore - Energy + 1 ? Outcome.Saved : Outcome.Waiting;

    // Flash and Dark are the stage's white and black, White the body's, Rim the edge light with the body's shade (all 0 to 1,
    // Flash and Dark as alphas in the game's linear light).
    internal readonly record struct Frame(float Flash, float Dark, float White, float Rim, Bag Bag);

    // The airbag: Way from the body (0) to its place over the damage number (1), Lift its arc on the way, Size 1 at that place,
    // Squash how much the hit shortens it along the way it faces.
    internal readonly record struct Bag(float Way, float Lift, float Size, float Squash, float Alpha);
    private const float Open = 2.1f;
    // The chip's icon faces up and left by this many degrees; before the body it is turned to face the attacker.
    internal const float Tilt = 20.8f;

    // Seconds after the hit.
    internal static Frame At(float t)
    {
        if (t < 0 || t >= End) return default;
        var dark = Ease((t - .1f) / .14f) * (1 - Ease((t - 1.36f) / .3f));
        var way = Ease((t - .78f) / .24f); var landed = Math.Max(t - 1.02f, 0);
        return new(
            .28f * Ease(t / .03f) * (1 - Ease((t - .07f) / .18f)),
            1 - (float)Math.Pow(1 - .62 * dark, 2.2),
            Ease(t / .035f) * (1 - Ease((t - .13f) / .13f)),
            Ease((t - .08f) / .1f) * (1 - Ease((t - 1.46f) / .18f)),
            new(way, -60 * (float)Math.Sin(Math.PI * way),
                (Open + (1 - Open) * way) * (1 - (float)(Math.Exp(-30 * t) * Math.Cos(22 * t))),
                (float)(.36 * (1 - way) * Math.Exp(-6.5 * t) * Math.Cos(21 * t) + .12 * Math.Exp(-9 * landed) * Math.Sin(26 * landed)),
                1 - Ease((t - 1.5f) / .18f)));
    }

    // The middle of the drawn body in a battle sprite. Its frame's middle can be several hundred pixels off, since the frame
    // also holds the reach of an attack. The sprites are cut into tiles and the empty ones share one place in the texture, so
    // the triangles whose place nothing else uses are the body (half of the 408 hit sprites within 23 pixels, the worst 84).
    internal static (float X, float Y) Middle((float X, float Y)[] points, (float X, float Y)[] places, ushort[] corners)
    {
        var faces = Enumerable.Range(0, corners.Length / 3).Select(i => (A: corners[3 * i], B: corners[3 * i + 1], C: corners[3 * i + 2])).ToArray();
        (int, int) Place((ushort A, ushort B, ushort C) face) =>
            ((int)Math.Round((places[face.A].X + places[face.B].X + places[face.C].X) * 8192), (int)Math.Round((places[face.A].Y + places[face.B].Y + places[face.C].Y) * 8192));
        var used = new Dictionary<(int, int), int>();
        foreach (var face in faces) used[Place(face)] = used.GetValueOrDefault(Place(face)) + 1;
        double x = 0, y = 0, weight = 0;
        foreach (var face in faces.Any(face => used[Place(face)] == 1) ? faces.Where(face => used[Place(face)] == 1) : faces)
        {
            var (a, b, c) = (points[face.A], points[face.B], points[face.C]);
            var area = Math.Abs((double)(b.X - a.X) * (c.Y - a.Y) - (double)(b.Y - a.Y) * (c.X - a.X));
            x += area * (a.X + b.X + c.X) / 3; y += area * (a.Y + b.Y + c.Y) / 3; weight += area;
        }
        return weight > 0 ? ((float)(x / weight), (float)(y / weight)) : default;
    }

    private static float Ease(float x) { x = Math.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }
}
