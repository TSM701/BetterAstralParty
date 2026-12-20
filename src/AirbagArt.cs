using System;
using System.Linq;
using UnityEngine;

namespace BetterAstralParty;

// What Air Bag Effect draws over the saved character (AirbagShow runs it, AirbagPlan times it). Everything is the mod's own:
// copies of the character's sprite hung under its renderer, so they move with it, two sheets over the stage, and the chip's
// airbag in the defender's panel. The game's renderer, its material and its order are only read.
//
// White silhouettes set off all round make the edge light; black ones, a little smaller and set off too, darken the body fully
// inside and less toward its edge, which keeps the sticker's white outline white. The character shader's own _OUTLINE_GLOW was
// not used: its line is one texel wide and cannot be widened. Values: artifacts/cc/airbag-drafts/scripts/stack.py, which draws
// this stack in linear light beside the approved draft.
//
// Every copy is a mesh with FairyGUI/Image and its COLOR_FILTER, which here adds light by the texture's alpha squared. Nearly all
// battle sprites hold pixels of alpha 1 to 4 in their empty parts, 64 apart as they are cut into tiles: unseen in the game's
// own draw, but 72 copies of plain alpha showed them as marks all round the fighter (user-reported on dev.5, 2026-12-19). What
// lies behind is still covered by plain alpha, so on a bright stage they darken it by about 8 of 255 until the stage is dark.
internal static class AirbagArt
{
    // The stage, the fighters and the hit effects draw at 0 to 22, the HP and dice panels (BattleInfo) at 99 (2026-12-19).
    private const int Order = 40;
    // In the defender's panel (Fight_Com_Defenser, where a unit is about a pixel): the airbag's place over the damage number,
    // right of the dice, and how far from the body's middle it takes the hit. The one hit always stands at the right.
    private const float IconX = 360, IconY = -26, IconSize = 164, BeforeX = -152, BeforeY = 44;

    private enum Paint { White, Black, Own }
    // A set of silhouettes round a circle: its radius in pixels of a 1080-high picture, their size and alpha at full strength.
    private readonly record struct Ring(int Order, Paint Paint, float Radius, int Copies, float Scale, float Alpha);
    private static readonly Ring[] Rings =
    {
        new(1, Paint.White, 3, 12, 1, 1), new(1, Paint.White, 6, 12, 1, .12f), new(1, Paint.White, 10, 12, 1, .055f),
        new(1, Paint.White, 15, 12, 1, .028f), new(1, Paint.White, 21, 12, 1, .014f), new(1, Paint.White, 28, 12, 1, .007f),
        new(2, Paint.Own, 0, 1, 1, 1),
        new(3, Paint.Black, 14, 12, .92f, 1 - (float)Math.Pow(.26, 1.0 / 12)), // Together they leave .26 of the light.
        new(4, Paint.White, 0, 1, 1, 1) // The body's white flash.
    };

    private static SpriteRenderer? _native;
    private static GameObject? _root, _stage;
    private static Mesh? _sheets;
    private static readonly Mesh?[] Shapes = new Mesh?[Rings.Length];
    private static Material? _plain;
    private static readonly Material?[] Paints = new Material?[Rings.Length];
    private static Camera? _camera;
    private static RuntimeObject? _bag;
    private static Transform? _panel;
    private static float _fromX, _fromY;
    private static IntPtr _sprite;
    private static float _rim, _whiteness;

    // While the dice still roll, so making the copies costs nothing at the hit. Hidden until the first Draw.
    internal static void Prepare(RuntimeObject camera, RuntimeObject victim, RuntimeObject panel)
    {
        Clear();
        _camera = new Camera(camera.Pointer);
        _native = new GameObject(victim.Field("actorRenderer")!.Pointer).GetComponent<SpriteRenderer>();
        Shader text = Shader.Find("FairyGUI/Text"), image = Shader.Find("FairyGUI/Image");
        if (!_native || !text || !image) throw new TypeLoadException("Air Bag Effect: " + (!_native ? "SpriteRenderer" : "FairyGUI shaders"));
        _plain = new Material(text) { hideFlags = HideFlags.HideAndDontSave, mainTexture = Texture2D.whiteTexture };

        _stage = Child("BetterAstralParty.AirbagStage", _camera.transform);
        _sheets = Layer(_stage, _plain, Order);
        // Two sheets of one unit, the white one first.
        Vector3 a = UnityMath.V3(-.5f, -.5f, 0), b = UnityMath.V3(-.5f, .5f, 0), c = UnityMath.V3(.5f, .5f, 0), d = UnityMath.V3(.5f, -.5f, 0);
        _sheets.vertices = new[] { a, b, c, d, a, b, c, d };
        _sheets.uv = new Vector2[8];
        _sheets.triangles = new[] { 0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7 };

        _root = Child("BetterAstralParty.Airbag", _native!.transform);
        for (var i = 0; i < Rings.Length; i++)
        {
            var paint = Paints[i] = new Material(image) { hideFlags = HideFlags.HideAndDontSave };
            paint.EnableKeyword("COLOR_FILTER");
            paint.SetFloat("_ColorOption", Rings[i].Paint == Paint.Own ? 1 : 0);
            Shapes[i] = Layer(_root, paint, Order + Rings[i].Order);
        }

        var table = RuntimeObject.StaticCall(RuntimeObject.FindClass("", "StaticConfigure"), "get_Relic")?.Get("InfoDict");
        if (table?.Call("ContainsKey", AirbagPlan.Relic)?.Value<bool>() == true && table.Call("get_Item", AirbagPlan.Relic)!.Get("Icon")?.String() is { Length: > 0 } url)
        {
            _panel = new Transform(panel.Get("container")!.Get("cachedTransform")!.Pointer);
            // The icon lies turned in a holder, so that the holder's width is the way the airbag faces.
            var bag = _bag = RuntimeObject.New(RuntimeObject.FindClass("FairyGUI", "GComponent"));
            bag.Set("touchable", false); bag.Set("visible", false);
            panel.Call("AddChild", bag);
            var icon = RuntimeObject.New(RuntimeObject.FindClass("UI", "TextureLoader"));
            bag.Call("AddChild", icon);
            icon.Call("SetSize", IconSize, IconSize); icon.Call("SetPivot", .5f, .5f, true); icon.Call("SetXY", 0f, 0f);
            icon.Set("rotation", -AirbagPlan.Tilt);
            icon.Set("fill", 1); icon.Set("align", 1); icon.Set("verticalAlign", 1); // LoaderFillType.Scale, centred
            icon.Set("url", url);
        }
        _root.SetActive(false); _stage.SetActive(false);
    }

    // False once the character or the fight's camera is gone.
    internal static bool Draw(AirbagPlan.Frame frame)
    {
        if (!_native || !_root || !_stage || !_camera) return false;
        var height = 2 * _camera!.orthographicSize;
        Sheets(frame, height);

        // The timeline changes the sprite after this tick, so the copies show the frame before.
        var sprite = _native!.sprite;
        if (sprite && sprite.Pointer != _sprite)
        {
            var first = _sprite == IntPtr.Zero;
            if (first) { _root!.SetActive(true); _stage!.SetActive(true); }
            _sprite = sprite.Pointer;
            foreach (var paint in Paints) paint!.mainTexture = sprite.texture;
            var middle = Shape(sprite, height / 1080);
            _rim = -1;
            if (first && _panel)
            {
                var at = _panel!.InverseTransformPoint(_native.transform.TransformPoint(middle));
                _fromX = at.x + BeforeX; _fromY = -at.y + BeforeY;
            }
        }
        if (frame.Rim != _rim || frame.White != _whiteness)
        {
            _rim = frame.Rim; _whiteness = frame.White;
            for (var i = 0; i < Rings.Length; i++)
                if (Rings[i] is { Paint: not Paint.Own } ring)
                    Paints[i]!.SetMatrix("_ColorMatrix", Filter(ring.Paint, ring.Alpha * (ring.Paint == Paint.Black ? _rim : ring.Radius == 0 ? _whiteness : Math.Max(_rim, _whiteness))));
        }

        if (_bag is { } bag && _sprite != IntPtr.Zero && !bag.Get<bool>("isDisposed"))
        {
            var (way, lift, size, squash, alpha) = frame.Bag;
            bag.Set("visible", size > 0); bag.Set("alpha", alpha); bag.Set("rotation", AirbagPlan.Tilt * way);
            bag.Call("SetScale", size * (1 - squash), size * (1 + .45f * squash));
            bag.Call("SetXY", _fromX + (IconX - _fromX) * way, _fromY + (IconY - _fromY) * way + lift);
        }
        return true;
    }

    internal static void Clear()
    {
        foreach (var thing in new UnityEngine.Object?[] { _root, _stage, _sheets, _plain }.Concat(Shapes).Concat(Paints))
            if (thing) UnityEngine.Object.Destroy(thing!);
        _native = null; _root = _stage = null; _sheets = null; _plain = null; _camera = null; _panel = null;
        Array.Clear(Shapes); Array.Clear(Paints);
        _sprite = IntPtr.Zero;
        var bag = _bag; _bag = null;
        GameUi.Dispose(bag);
    }

    // Held before the fight's camera at the character's depth, covering its view and little more: the field camera, on beside
    // it in Fight PiP, sees this layer too.
    private static void Sheets(AirbagPlan.Frame frame, float height)
    {
        var place = _stage!.transform;
        place.localPosition = UnityMath.V3(0, 0, _camera!.transform.InverseTransformPoint(_native!.transform.position).z);
        place.localScale = UnityMath.V3(height * _camera.aspect * 1.3f, height * 1.3f, 1);
        Color32 white = Tone(255, frame.Flash), black = Tone(0, frame.Dark);
        _sheets!.colors32 = new[] { white, white, white, white, black, black, black, black };
    }

    // Draws every set of copies for this sprite and gives the body's middle in the renderer's own units.
    private static Vector3 Shape(Sprite sprite, float pixel)
    {
        Vector2[] outline = sprite.vertices, uv = sprite.uv; ushort[] corners = sprite.triangles;
        // Smaller copies shrink about the body's middle, not about the pivot at its feet.
        var middle = AirbagPlan.Middle(Array.ConvertAll(outline, point => (point.x, point.y)), Array.ConvertAll(uv, place => (place.x, place.y)), corners);
        float x = _native!.flipX ? -1 : 1, y = _native.flipY ? -1 : 1;
        for (var ring = 0; ring < Rings.Length; ring++)
        {
            var (_, _, radius, copies, scale, _) = Rings[ring];
            var points = new Vector3[copies * outline.Length]; var map = new Vector2[points.Length]; var faces = new int[copies * corners.Length];
            for (var copy = 0; copy < copies; copy++)
            {
                var first = copy * outline.Length; var turn = copy * 2 * Math.PI / copies;
                float offX = (float)Math.Cos(turn) * radius * pixel, offY = (float)Math.Sin(turn) * radius * pixel;
                for (var i = 0; i < outline.Length; i++)
                {
                    points[first + i] = UnityMath.V3(x * (middle.X + (outline[i].x - middle.X) * scale) + offX, y * (middle.Y + (outline[i].y - middle.Y) * scale) + offY, 0);
                    map[first + i] = uv[i];
                }
                for (var i = 0; i < corners.Length; i++) faces[copy * corners.Length + i] = first + corners[i];
            }
            var colors = new Color32[points.Length]; Array.Fill(colors, Tone(255, 1)); // The shader multiplies by them first.
            var mesh = Shapes[ring]!;
            mesh.Clear(); mesh.vertices = points; mesh.uv = map; mesh.colors32 = colors; mesh.triangles = faces;
        }
        return UnityMath.V3(x * middle.X, y * middle.Y, 0);
    }

    // The filter's rows make the colour and the alpha from the texel: colour = alpha (white) or 0 (black), alpha = alpha times
    // the strength. Blended by its alpha, white then weighs alpha squared, and the picture behind is still cut by plain alpha. With _ColorOption 1 the shader itself multiplies the
    // texel's colour by its alpha, which does the same for the body.
    private static Matrix4x4 Filter(Paint paint, float strength)
    {
        Matrix4x4 matrix = default;
        if (paint == Paint.White) matrix.m03 = matrix.m13 = matrix.m23 = 1;
        matrix.m33 = strength;
        return matrix;
    }

    // White or black only: those two are the same in gamma and linear light.
    private static Color32 Tone(byte value, float alpha)
    {
        Color32 color = default;
        color.r = color.g = color.b = value; color.a = (byte)Math.Round(Math.Clamp(alpha, 0, 1) * 255);
        return color;
    }

    private static GameObject Child(string name, Transform parent)
    {
        var child = new GameObject(name) { layer = _native!.gameObject.layer };
        child.transform.SetParent(parent, false);
        return child;
    }

    private static Mesh Layer(GameObject parent, Material material, int order)
    {
        var child = Child("layer", parent.transform); var mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        child.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = child.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material; renderer.sortingLayerID = _native!.sortingLayerID; renderer.sortingOrder = order;
        return mesh;
    }
}
