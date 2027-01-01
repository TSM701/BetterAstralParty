using System.Security.Cryptography;
using System.Text;

namespace BetterAstralParty;

// BOT Marker's decisions and motion (user-designed 2026-12-08, drafts in artifacts/cc/bot-badge): which bar is marked and
// how each part moves. Pure arithmetic, so the self-test runs it.
internal static class BotMarkerPlan
{
    // Pop 나 (the shop bulk card's pop): 0.22 s, alpha min(1, 1.6 t), scale 0.5 + 0.5 EaseOutBack(t, 1.4); close 0.16 s.
    internal const float Open = 0.22f, Close = 0.16f, Lead = 0.15f, CheckAt = 0.08f, CheckHold = 0.9f;

    // A replacement bot can have Online=true in a fresh room snapshot. An original bot has no human observation.
    internal static bool Marked(bool humanSeen, bool isBot, bool? online) =>
        humanSeen && online.HasValue && (isBot || !online.Value);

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

// The room object and the in-memory human list both disappear on restart. Keep only match-specific fingerprints
// for the last live match. A partial scan must not erase players whose bars have not returned yet.
internal sealed class BotMarkerRoster
{
    private const int Digest = 32, Capacity = 5 * Digest; // One match header and the four player bars.
    private const int Attempts = 3;
    private readonly HashSet<long> _humans = new(), _checkedBots = new();
    private readonly Dictionary<long, bool> _offlineAfterTakeover = new();
    private readonly byte[] _record = new byte[Capacity];
    private readonly long _room, _start;
    private readonly string? _path;
    private readonly Action<string> _log;
    private int _length = Digest, _reads = Attempts, _writes;
    private bool _loaded;

    internal BotMarkerRoster(long room, long start, bool live, string directory, Action<string> log)
    {
        _log = log;
        if (!live || room == 0 || start <= 0) return;
        _room = room;
        _start = start;
        _path = Path.Combine(directory, "bot-marker.state");
        Fingerprint(0).CopyTo(_record, 0);
        Load();
    }

    // Try once per scan. Never overwrite a record that might still be locked.
    internal void Load()
    {
        if (_path == null || _loaded || _reads == 0) return;
        _reads--;
        try
        {
            using var reader = new BinaryReader(File.OpenRead(_path));
            var saved = reader.ReadBytes(Capacity + 1);
            if (saved.Length < 2 * Digest || saved.Length % Digest != 0) throw new InvalidDataException();
            if (saved.AsSpan(0, Digest).SequenceEqual(_record.AsSpan(0, Digest)))
            {
                saved.CopyTo(_record, 0);
                _length = saved.Length;
            }
        }
        catch (FileNotFoundException) { }
        catch (DirectoryNotFoundException) { }
        catch (Exception ex)
        {
            _log("botMarker.cache read failed=" + ex.GetType().Name);
            if (ex is not InvalidDataException) return;
        }
        _loaded = true;
        foreach (var id in _humans) Remember(id, false);
    }

    private byte[] Fingerprint(long player) =>
        SHA256.HashData(Encoding.ASCII.GetBytes(FormattableString.Invariant($"{_room}/{_start}/{player}")));

    private bool Remember(long id, bool isBot)
    {
        var key = Fingerprint(id);
        for (var i = Digest; i < _length; i += Digest)
            if (_record.AsSpan(i, Digest).SequenceEqual(key)) return true;
        if (isBot) return false;
        if (_length < Capacity)
        {
            key.CopyTo(_record, _length);
            _length += Digest;
            _writes = Attempts;
        }
        return true;
    }

    internal bool HumanSeen(long id, bool isBot)
    {
        if (id == 0) return false;
        if (_humans.Contains(id)) return true;
        if (isBot && (!_loaded || !_checkedBots.Add(id))) return false;
        if (_loaded && !Remember(id, isBot)) return false;
        if (isBot) _log("botMarker.cache matched replacement");
        _humans.Add(id);
        return true;
    }

    internal bool Marked(long id, bool isBot, bool? online)
    {
        var human = HumanSeen(id, isBot);
        // IsBot can arrive first. Only a later offline/online cycle can supersede an observed online replacement.
        if (!isBot) _offlineAfterTakeover.Remove(id);
        else if (human && online == true) _offlineAfterTakeover.TryAdd(id, false);
        else if (online == false && _offlineAfterTakeover.ContainsKey(id)) _offlineAfterTakeover[id] = true;
        return BotMarkerPlan.Marked(human, isBot && !_offlineAfterTakeover.GetValueOrDefault(id), online);
    }

    internal void Save()
    {
        if (_writes == 0 || _path == null) return;
        _writes--;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            var temp = _path + "." + Guid.NewGuid().ToString("N");
            var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            try
            {
                using (file) file.Write(_record, 0, _length);
                File.Move(temp, _path, true);
                _writes = 0;
            }
            catch
            {
                try { File.Delete(temp); }
                catch (Exception ex) { _log("botMarker.cache cleanup failed=" + ex.GetType().Name); }
                throw;
            }
        }
        catch (Exception ex) { _log("botMarker.cache write failed=" + ex.GetType().Name); }
    }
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
