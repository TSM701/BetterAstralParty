using UnityEngine;

namespace BetterAstralParty;

// The ground of a Battle Status row: the checker of the game's cost capsule (user-chosen 2026-12-24, draft 가 of check.py in
// artifacts/cc/buff-row-drafts). The game's own picture holds one line's capsule, rim included, and would stretch with the row, so one picture
// of ours is made once and a rounded shape shows the part of it that the row covers, the squares always the same size on the screen. The
// row's outline lies over the shape's edge, which is not antialiased. The attacker's is turned round, as its row is.
internal sealed class CheckerGround
{
    // One that is larger still stretches it.
    private const int Wide = BattleStatusLayout.GroundWidth, High = BattleStatusLayout.GroundHeight;
    private const float Inset = 1.5f; // The middle of the outline of 3.

    private static RuntimeObject? _picture;
    private static bool _failed;
    private static readonly Dictionary<(int, int), RuntimeObject> Parts = new();

    private readonly RuntimeObject _graph, _graphics;
    private float _opacity = 1;

    private CheckerGround(RuntimeObject graph, float radius, bool turned)
    {
        _graph = graph;
        _graph.Set("touchable", false);
        _graph.Call("SetXY", Inset, Inset);
        var shape = _graph.Get("shape")!;
        var corner = radius - Inset;
        shape.Call("DrawRoundRect", 0f, new Color(0f, 0f, 0f, 0f), new Color(1f, 1f, 1f, 1f), corner, corner, corner, corner);
        _graphics = shape.Get("graphics")!;
        if (turned) _graphics.Set("flip", RuntimeObject.EnumValue("FairyGUI", "FlipType", "Horizontal"));
    }

    // Null when any of it cannot be made, the first part of the picture included: the row keeps its plain ground.
    internal static CheckerGround? Create(RuntimeObject parent, float width, float height, bool turned)
    {
        if (_failed) return null;
        RuntimeObject? graph = null;
        try
        {
            _picture ??= Picture();
            graph = RuntimeObject.New(RuntimeObject.FindClass("FairyGUI", "GGraph"));
            var ground = new CheckerGround(graph, height / 2, turned);
            ground.Resize(width, height, 1);
            parent.Call("AddChild", graph);
            return ground;
        }
        catch (Exception ex) { _failed = true; GameUi.Dispose(graph); Plugin.Diagnostics.Error("CheckerGround", ex); return null; }
    }

    internal void Resize(float width, float height, float scale)
    {
        width -= 2 * Inset; height -= 2 * Inset;
        var size = (Math.Min(Wide, (int)MathF.Round(width * scale)), Math.Min(High, (int)MathF.Round(height * scale)));
        if (!Parts.TryGetValue(size, out var part))
            Parts[size] = part = RuntimeObject.New(RuntimeObject.FindClass("FairyGUI", "NTexture"), _picture!, new Rect(0, 0, size.Item1, size.Item2), false);
        _graphics.Set("texture", part);
        _graph.Call("SetSize", width, height);
    }

    internal void Refresh()
    {
        var opacity = Plugin.Opacity.Value;
        if (_opacity == opacity) return;
        _opacity = opacity;
        _graph.Set("alpha", opacity);
    }

    // Kept for the session like SmoothShape's pages, which also look after its materials.
    private static unsafe RuntimeObject Picture()
    {
        var texture = new Texture2D(Wide, High, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave
        };
        var pixels = ShapeRaster.Checker(Wide, High);
        fixed (byte* data = pixels) texture.LoadRawTextureData((IntPtr)data, pixels.Length);
        texture.Apply(false, true);
        var root = RuntimeObject.New(RuntimeObject.FindClass("FairyGUI", "NTexture"), new RuntimeObject(texture.Pointer), null!, 1f, 1f);
        SmoothShape.Watch(root);
        return root;
    }
}
