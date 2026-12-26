namespace BetterAstralParty;

// Which name plates the game's UI walk may skip this frame (PlateRest); no game object here, so the self-test runs it. A plate rests once
// nothing in it is known to have changed for a moment, and is walked again now and then for whatever else changed. T is the plate's wrapper.
internal sealed class PlateRestPlan<T> where T : class
{
    internal const float RestSeconds = 0.2f, WalkSeconds = 0.15f;

    internal sealed class Plate
    {
        internal T Ui = null!;
        internal float RestAt, WalkedAt = float.MinValue;
        internal bool Held, Shown;
    }

    private readonly Dictionary<IntPtr, Plate> _plates = new();
    private readonly List<IntPtr> _gone = new();

    // Called for every plate on screen in every frame.
    internal void Shown(IntPtr key, T ui, bool changed, float now)
    {
        if (!_plates.TryGetValue(key, out var plate)) { _plates[key] = plate = new Plate { Ui = ui }; changed = true; }
        plate.Shown = true;
        if (changed) plate.RestAt = now + RestSeconds;
    }

    // Ends the frame. leave: resting plates that changed or went away, or all of them when off; the game walks them again from this frame.
    // walk: plates to walk once in this frame, new ones among them, the longest unwalked first and no more than keep each within
    // WalkSeconds, so a crowd that came to rest together does not fall due together; everyWalk takes all of them.
    internal void End(bool on, bool everyWalk, float now, float frameSeconds, List<Plate> leave, List<Plate> walk)
    {
        leave.Clear(); walk.Clear(); _gone.Clear();
        foreach (var (key, plate) in _plates)
        {
            if (plate.Held && !(on && plate.Shown && plate.RestAt <= now)) { plate.Held = false; plate.WalkedAt = float.MinValue; leave.Add(plate); }
            if (!plate.Shown) _gone.Add(key);
        }
        foreach (var key in _gone) _plates.Remove(key);
        for (var left = everyWalk ? _plates.Count : Math.Max(1, (int)Math.Ceiling(_plates.Count * frameSeconds / WalkSeconds)); on && left > 0; left--)
        {
            Plate? next = null;
            foreach (var plate in _plates.Values)
                if (plate.RestAt <= now && plate.WalkedAt < now && (next == null || plate.WalkedAt < next.WalkedAt)) next = plate;
            if (next == null || next.Held && !everyWalk && now - next.WalkedAt < WalkSeconds) break;
            next.Held = true; next.WalkedAt = now;
            walk.Add(next);
        }
        foreach (var plate in _plates.Values) plate.Shown = false;
    }

    internal void Clear() => _plates.Clear();
}
