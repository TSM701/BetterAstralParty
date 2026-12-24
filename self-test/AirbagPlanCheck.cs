using System.Numerics;
using BetterAstralParty;

// Air Bag Effect (2026-12-19): only a hit the chip takes is shown as a save, and the glow starts and ends on nothing.
static class AirbagPlanCheck
{
    internal static void Run()
    {
        void Check(bool value, string name) { if (!value) throw new Exception("Air Bag regression: " + name); }
        // The logged hits of 2026-09-14 (replay 1789393907407713): two saves, then the same holder out of energy.
        Check(AirbagPlan.Saves(true, 10, 4, -5) && AirbagPlan.Saves(true, 6, 10, -22) && !AirbagPlan.Saves(true, 2, 12, -20), "the observed saves and the KO");
        Check(!AirbagPlan.Saves(false, 15, 10, -22), "no chip, no save");
        Check(!AirbagPlan.Saves(true, 15, 10, -10) && AirbagPlan.Saves(true, 15, 10, -11), "only damage larger than the HP left");
        Check(!AirbagPlan.Saves(true, 15, 10, -3) && !AirbagPlan.Saves(true, 15, 10, 0) && !AirbagPlan.Saves(true, 15, 0, -3), "a hit survived anyway, no hit and no HP are no saves");
        Check(AirbagPlan.After(6, 0, 10) == AirbagPlan.Outcome.Saved && AirbagPlan.After(10, 5, 4) == AirbagPlan.Outcome.Saved, "energy spent, one gained back or not");
        Check(AirbagPlan.After(6, 6, 10) == AirbagPlan.Outcome.Waiting && AirbagPlan.After(6, 7, 10) == AirbagPlan.Outcome.Waiting, "before the server's answer");
        Check(AirbagPlan.After(6, 6, 0) == AirbagPlan.Outcome.Ko, "a KO is a KO");
        Check(AirbagPlan.At(-.1f) == default && AirbagPlan.At(AirbagPlan.End) == default, "nothing before the hit or after the end");
        var start = AirbagPlan.At(0); var last = AirbagPlan.At(AirbagPlan.End - .001f);
        foreach (var frame in new[] { start, last })
            Check(frame.Flash < .01f && frame.Dark < .01f && frame.White < .01f && frame.Rim < .01f && (frame.Bag.Size < .01f || frame.Bag.Alpha < .01f), "it comes from nothing and leaves nothing");
        var flash = AirbagPlan.At(.06f); var hold = AirbagPlan.At(.8f);
        Check(flash.White > .99f && flash.Flash > .25f && flash.Rim < .01f, "the hit is all white");
        Check(hold is { White: 0, Flash: 0, Rim: 1 } && hold.Dark > .85f, "then the body keeps its colours with a white edge on a dark stage");
        var struck = AirbagPlan.At(.02f).Bag; var open = AirbagPlan.At(.5f).Bag; var place = AirbagPlan.At(1.4f).Bag;
        Check(struck is { Way: 0, Squash: > .2f } && open is { Way: 0, Alpha: 1 } && open.Size > 2 && Math.Abs(open.Squash) < .1f, "the airbag opens before the body, squashed by the hit, and stands there open");
        Check(Enumerable.Range(28, 20).Max(i => Math.Abs(AirbagPlan.At(i / 100f).Bag.Squash)) > .1f && Enumerable.Range(135, 15).Max(i => Math.Abs(AirbagPlan.At(i / 100f).Bag.Squash)) < .05f, "and still wobbles once the white is gone, but not for long");
        Check(place is { Way: 1, Alpha: 1 } && Math.Abs(place.Size - 1) < .01f && Math.Abs(place.Lift) < .01f && Math.Abs(place.Squash) < .01f, "then it rests at its place over the damage number");
        // The standing airbag: from nothing, down to the floor, never through it, and never a jump from frame to frame.
        Check(AirbagPlan.Stand(0) == default && AirbagPlan.Stand(.1f) is { Alpha: > 0 and < .6f, Up: > 150 } && AirbagPlan.Stand(.49f) is { Alpha: > .99f, Up: > 150 }, "it fills in above the floor");
        var landed = AirbagPlan.Stand(.82f);
        Check(landed.Up == 0 && landed.Wide > 1.1f && landed.High < .8f && AirbagPlan.Stand(.985f).High > 1.1f, "it lands pressed flat and springs back");
        Check(Math.Abs(AirbagPlan.Stand(3).High - 1) < .06f && AirbagPlan.Stand(4.6f).Up > 40, "it breathes, and hops now and then");
        const float step = 1 / 120f;
        for (var t = step; t < 13; t += step)
        {
            AirbagPlan.Pose a = AirbagPlan.Stand(t), b = AirbagPlan.Stand(t + step); var struckFloor = b.Up == 0 && AirbagPlan.Stand(t - .04f).Up > 0;
            Check(a.Up >= 0 && a.Alpha is >= 0 and <= 1 && a.ShadowAlpha is >= 0 and <= .5f && a.Shadow > 0 && a.Wide is > .6f and < 1.4f && a.High is > .55f and < 1.4f
                && Math.Abs(b.Up - a.Up) < 12 && (struckFloor || Math.Abs(b.High - a.High) < .06f && Math.Abs(b.Wide - a.Wide) < .04f), "the standing airbag at " + t);
        }
        // The hit opens the one that stood there from its own size and place, and both ways end alike.
        var (stood, fresh) = (AirbagPlan.At(0, true).Bag, AirbagPlan.At(0).Bag);
        Check(Math.Abs(stood.Size - 1) < .001f && Math.Abs(stood.Squash) < .001f && stood is { Rise: 1, Way: 0, Alpha: 1 } && fresh is { Size: < .01f, Rise: 0 }, "it opens from where it stood, or from nothing");
        Check(AirbagPlan.At(.5f, true).Bag.Rise < .001f && Math.Abs(AirbagPlan.At(1.4f, true).Bag.Size - AirbagPlan.At(1.4f).Bag.Size) < .001f, "and goes the same way from there");
        // Four tiles in a row; the last two are empty and share their place in the texture.
        Vector2[] Tiles(params float[] at) => at.SelectMany(x => new Vector2[] { new(x, 0), new(x, 1), new(x + 1, 1), new(x + 1, 0) }).ToArray();
        ushort[] Corners(int tiles) => Enumerable.Range(0, tiles).SelectMany(i => new[] { 0, 1, 2, 0, 2, 3 }.Select(c => (ushort)(4 * i + c))).ToArray();
        var middle = AirbagPlan.Middle(Tiles(0, 1, 2, 9), Tiles(.1f, .2f, .5f, .5f), Corners(4));
        Check(Math.Abs(middle.X - 1) < .001f && Math.Abs(middle.Y - .5f) < .001f, "the body's middle leaves out the empty tiles");
        Check(Math.Abs(AirbagPlan.Middle(Tiles(0, 2), Tiles(.5f, .5f), Corners(2)).X - 1.5f) < .001f && AirbagPlan.Middle(Tiles(0), Tiles(0), Array.Empty<ushort>()) == default, "all alike counts them all, and nothing drawn is no error");
        // A hit brings a new sprite up to 35 times a second (2026-12-23: 17 MB each before).
        var many = Enumerable.Range(0, 1600).Select(i => (float)i).ToArray(); Vector2[] points = Tiles(many), places = Tiles(many); var faces = Corners(1600);
        middle = AirbagPlan.Middle(points, places, faces); var before = GC.GetAllocatedBytesForCurrentThread();
        Check(AirbagPlan.Middle(points, places, faces) == middle && Math.Abs(middle.X - 800) < .01f && GC.GetAllocatedBytesForCurrentThread() == before, "a sprite of 1,600 tiles allocates nothing");
        for (var t = 0f; t < AirbagPlan.End; t += .01f)
            if (AirbagPlan.At(t) is var f) Check(Math.Min(f.Flash, Math.Min(f.Dark, Math.Min(f.White, Math.Min(f.Rim, f.Bag.Alpha)))) >= 0 && Math.Max(f.Dark, Math.Max(f.White, f.Rim)) <= 1 && f.Bag is { Size: >= 0 and < 2.6f, Squash: > -.5f and < .5f }, "alphas stay alphas at " + t);
    }
}
