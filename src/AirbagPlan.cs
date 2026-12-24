using System;
using System.Collections.Generic;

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
    // Squash how much the hit shortens it along the way it faces, Rise how much of its way from where it stood is left.
    internal readonly record struct Bag(float Way, float Lift, float Size, float Squash, float Alpha, float Rise);
    private const float Open = 2.1f;
    // The chip's icon faces up and left by this many degrees; before the body it is turned to face the attacker.
    internal const float Tilt = 20.8f;

    // The standing airbag (에어백 준비 표시, 2026-12-23): Up over the floor, Wide and High its stretch about its foot, Shadow the size
    // and ShadowAlpha the strength of the shadow under it.
    internal readonly record struct Pose(float Alpha, float Up, float Wide, float High, float Shadow, float ShadowAlpha);
    internal const float ShadowWidth = 146, ShadowHeight = 23, Leave = .2f;
    private const float FadeTime = .46f, Drop = .5f, Landing = .8f, Height = 170, HopEvery = 4, HopTime = .38f, HopHeight = 46;

    // Seconds since it appeared: it fills in above the floor, falls, lands pressed and wobbles, then breathes and hops now and then.
    internal static Pose Stand(float t)
    {
        if (t <= 0) return default;
        var shown = Ease(t / FadeTime);
        float up, air, press = 0;
        if (t < Landing)
        {
            air = Math.Max(0, (t - Drop) / (Landing - Drop));
            up = Height * (1 - air * air) + (t < Drop ? 5 * (float)Math.Sin(t / Drop * 2 * Math.PI) : 0);
        }
        else
        {
            var since = (t - Landing) % HopEvery; var hop = (since - HopEvery + HopTime) / HopTime; var first = t < Landing + HopEvery;
            up = hop > 0 ? HopHeight * 4 * hop * (1 - hop) : 0;
            air = up / 60 + (first ? (float)Math.Exp(-40 * since) : 0);
            press = (float)((first ? .40 : .26) * (1 - Math.Exp(-160 * since)) * Math.Exp(-4.4 * since) * Math.Cos(17 * since)
                + .03 * Math.Sin(3.2 * since) * Ease((since - .6f) / .5f) * (1 - Ease((since - HopEvery + HopTime + .3f) / .3f)));
        }
        float size = .72f + .28f * shown, far = 1 / (1 + up / 70);
        var wide = size * (1 + .62f * press) * (1 - .10f * air);
        return new(shown, up, wide, size * (1 - press) * (1 + .12f * air), wide * far, .5f * far * shown);
    }

    // Seconds after the hit. stood: the airbag stood there, so it opens from its place and size, not from nothing.
    internal static Frame At(float t, bool stood = false)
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
                (Open + (1 - Open) * way) * (1 - (stood ? 1 - 1 / Open : 1) * (float)(Math.Exp(-30 * t) * Math.Cos(22 * t))),
                (float)(.44 * (1 - way) * (stood ? 1 - Math.Exp(-60 * t) : 1) * Math.Exp(-3.3 * t) * Math.Cos(16 * t) + .12 * Math.Exp(-9 * landed) * Math.Sin(26 * landed)),
                1 - Ease((t - 1.5f) / .18f), stood ? (float)Math.Exp(-20 * t) : 0));
    }

    // The middle of the drawn body in a battle sprite. Its frame's middle can be several hundred pixels off, since the frame
    // also holds the reach of an attack. The sprites are cut into tiles and the empty ones share one place in the texture, so
    // the triangles whose place nothing else uses are the body (half of the 408 hit sprites within 23 pixels, the worst 84).
    internal static (float X, float Y) Middle(ReadOnlySpan<System.Numerics.Vector2> points, ReadOnlySpan<System.Numerics.Vector2> places, ReadOnlySpan<ushort> corners)
    {
        Used.Clear();
        for (var i = 0; i + 2 < corners.Length; i += 3) { var at = Tile(places, corners, i); Used[at] = Used.GetValueOrDefault(at) + 1; }
        double x = 0, y = 0, weight = 0;
        // The second round, when no tile is used once, counts them all.
        for (var round = 0; round < 2 && weight == 0; round++)
            for (var i = 0; i + 2 < corners.Length; i += 3)
            {
                if (round == 0 && Used[Tile(places, corners, i)] != 1) continue;
                var (a, b, c) = (points[corners[i]], points[corners[i + 1]], points[corners[i + 2]]);
                var area = Math.Abs((double)(b.X - a.X) * (c.Y - a.Y) - (double)(b.Y - a.Y) * (c.X - a.X));
                x += area * (a.X + b.X + c.X) / 3; y += area * (a.Y + b.Y + c.Y) / 3; weight += area;
            }
        return weight > 0 ? ((float)(x / weight), (float)(y / weight)) : default;
    }

    private static readonly Dictionary<long, int> Used = new();
    private static long Tile(ReadOnlySpan<System.Numerics.Vector2> places, ReadOnlySpan<ushort> corners, int face)
    {
        var sum = places[corners[face]] + places[corners[face + 1]] + places[corners[face + 2]];
        return (long)(int)Math.Round(sum.X * 8192) << 32 | (uint)(int)Math.Round(sum.Y * 8192);
    }

    private static float Ease(float x) { x = Math.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }
}
