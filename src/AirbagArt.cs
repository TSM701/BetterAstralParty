using System;
using System.Linq;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace BetterAstralParty;

// What Air Bag Effect draws over the saved character (AirbagShow runs it, AirbagPlan times it). Everything is the mod's own:
// copies of the character's sprite hung under its renderer, so they move with it, two sheets over the stage, and the chip's
// airbag in the defender's panel. The game's renderer, its material and its order are only read.
//
// The edge light is a solid line of white silhouettes set off all round and the soft light of AirbagLight's small picture, which also
// holds the shade: it darkens the body fully inside and less toward its edge, which keeps the sticker's white outline white. The
// character shader's own _OUTLINE_GLOW was not used: its line is one texel wide and cannot be widened. Values: artifacts/cc/
// airbag-drafts/glow/glow5.py (set P), which draws this stack in linear light beside the one before.
//
// Every copy is a mesh with FairyGUI/Image, its COLOR_FILTER and its ALPHA_MASK. Nearly all battle sprites hold pixels of alpha 1 to 5
// in their empty parts, as they are cut into tiles: unseen in the game's own draw, but laid over each other they were marks all round
// the fighter (user-reported, 2026-12-19 and 2026-12-23). So Faint is taken off the alpha and the mask throws the rest away.
internal static class AirbagArt
{
    // The stage, the fighters and the hit effects draw at 0 to 22, the HP and dice panels (BattleInfo) at 99 (2026-12-19).
    private const int Order = 40;
    // In the defender's panel (Fight_Com_Defenser, where a unit is about a pixel): the airbag's place over the damage number,
    // right of the dice, and how far from the body's middle it takes the hit. The one hit always stands at the right.
    private const float IconX = 360, IconY = -26, BeforeX = -152, BeforeY = 44;
    internal const float IconSize = 164;

    internal enum Paint { White, Own, Light, Shade }
    // What is drawn over the stage, from below; White and Own are silhouettes round a circle, its radius in pixels of a 1080-high picture.
    private readonly record struct Ring(int Order, Paint Paint, float Radius, int Copies);
    private static readonly Ring[] Rings = { new(1, Paint.Light, 0, 1), new(1, Paint.White, 3, 6), new(2, Paint.Own, 0, 1), new(3, Paint.Shade, 0, 1), new(4, Paint.White, 0, 1) };
    private const int Flash = 4; // The body's white flash.
    private const float Faint = 8 / 255f, Deep = .74f; // Deep: how much of the light the shade takes where it is full.

    private static SpriteRenderer? _native;
    private static GameObject? _root, _stage;
    // _body is the character's sprite, once: every silhouette draws it from a place of its own. _window shows the small picture.
    private static Mesh? _sheets, _body, _window;
    private static readonly Transform[]?[] Copies = new Transform[]?[Rings.Length];
    private static (float X, float Y, float Pixel) _laid;
    // Kept and only grown, as a hit's animation brings a new sprite of some 6,600 corners up to 35 times a second.
    private static Il2CppStructArray<Vector3>? _points;
    private static Il2CppStructArray<Color32>? _white;
    private static Material? _plain;
    private static readonly Material?[] Paints = new Material?[Rings.Length];
    private static Camera? _camera;
    private static RuntimeObject? _bag;
    private static Transform? _panel;
    private static float _fromX, _fromY;
    // Where the airbag stood that opens now (AirbagStand), in the panel.
    private static (float X, float Y)? _stood;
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
        _stage.SetActive(false);
        _sheets = new Mesh { hideFlags = HideFlags.HideAndDontSave };
        Layer(_stage, _sheets, _plain, Order);
        // Two sheets of one unit, the white one first.
        Vector3 a = UnityMath.V3(-.5f, -.5f, 0), b = UnityMath.V3(-.5f, .5f, 0), c = UnityMath.V3(.5f, .5f, 0), d = UnityMath.V3(.5f, -.5f, 0);
        _sheets.vertices = new[] { a, b, c, d, a, b, c, d };
        _sheets.uv = new Vector2[8];
        _sheets.triangles = new[] { 0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7 };

        _root = Child("BetterAstralParty.Airbag", _native!.transform);
        _root.SetActive(false);
        _body = new Mesh { hideFlags = HideFlags.HideAndDontSave };
        _body.MarkDynamic();
        _window = new Mesh { hideFlags = HideFlags.HideAndDontSave, vertices = new[] { a, b, c, d }, triangles = new[] { 0, 1, 2, 0, 2, 3 } };
        var corners = new Vector2[4]; corners[1].y = corners[2].x = corners[2].y = corners[3].x = 1;
        _window.uv = corners; _window.colors32 = new[] { Tone(255, 1), Tone(255, 1), Tone(255, 1), Tone(255, 1) };
        var light = AirbagLight.Prepare(image);
        for (var i = 0; i < Rings.Length; i++)
        {
            var soft = Rings[i].Paint is Paint.Light or Paint.Shade;
            var paint = Paints[i] = Body(image);
            if (soft) { paint.DisableKeyword("ALPHA_MASK"); paint.mainTexture = light; }
            if (Rings[i].Paint == Paint.Own) Mix(paint, Paint.Own, 1);
            var copies = Copies[i] = new Transform[Rings[i].Copies];
            for (var copy = 0; copy < copies.Length; copy++) copies[copy] = Layer(_root, soft ? _window : _body, paint, Order + Rings[i].Order);
        }
        // Once now, so that the hit does not wait for its first call; the hit's own sprite comes later.
        if (_native.sprite is { } sprite && sprite) Shape(sprite, 2 * _camera.orthographicSize / 1080);

        if (Icon() is { } icon)
        {
            _panel = new Transform(panel.Get("container")!.Get("cachedTransform")!.Pointer);
            // The icon lies turned in a holder, so that the holder's width is the way the airbag faces.
            var bag = _bag = RuntimeObject.New(RuntimeObject.FindClass("FairyGUI", "GComponent"));
            bag.Set("touchable", false); bag.Set("visible", false);
            panel.Call("AddChild", bag);
            bag.Call("AddChild", icon);
            icon.Call("SetSize", IconSize, IconSize); icon.Call("SetPivot", .5f, .5f, true); icon.Call("SetXY", 0f, 0f);
            icon.Set("rotation", -AirbagPlan.Tilt);
        }
    }

    // The chip's own icon, or null when the game's table has none.
    internal static RuntimeObject? Icon()
    {
        var table = RuntimeObject.StaticCall(RuntimeObject.FindClass("", "StaticConfigure"), "get_Relic")?.Get("InfoDict");
        if (table?.Call("ContainsKey", AirbagPlan.Relic)?.Value<bool>() != true || table.Call("get_Item", AirbagPlan.Relic)!.Get("Icon")?.String() is not { Length: > 0 } url) return null;
        var icon = RuntimeObject.New(RuntimeObject.FindClass("UI", "TextureLoader"));
        icon.Set("fill", 1); icon.Set("align", 1); icon.Set("verticalAlign", 1); // LoaderFillType.Scale, centred
        icon.Set("url", url);
        return icon;
    }

    // At the hit: the airbag that stood there opens, if one did.
    internal static void Open((float X, float Y)? stood) => _stood = stood;

    // Seconds after the hit; false once the character or the fight's camera is gone.
    internal static bool Draw(float t)
    {
        var frame = AirbagPlan.At(t, _stood != null);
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
            var texture = sprite.texture;
            for (var i = 0; i < Rings.Length; i++) if (Rings[i].Paint is Paint.White or Paint.Own) Paints[i]!.mainTexture = texture;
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
                if (Rings[i].Paint is not Paint.Own and var paint)
                    Mix(Paints[i]!, paint, paint == Paint.Shade ? _rim * Deep : i == Flash ? _whiteness : Math.Max(_rim, _whiteness));
            Copies[Flash]![0].gameObject.SetActive(_whiteness > 0);
        }

        if (_bag is { } bag && _sprite != IntPtr.Zero && !bag.Get<bool>("isDisposed"))
        {
            var (way, lift, size, squash, alpha, rise) = frame.Bag; var (standX, standY) = _stood ?? (_fromX, _fromY);
            bag.Set("visible", size > 0); bag.Set("alpha", alpha); bag.Set("rotation", AirbagPlan.Tilt * way);
            bag.Call("SetScale", size * (1 - squash), size * (1 + .45f * squash));
            bag.Call("SetXY", _fromX + (IconX - _fromX) * way + (standX - _fromX) * rise, _fromY + (IconY - _fromY) * way + lift + (standY - _fromY) * rise);
        }
        return true;
    }

    internal static void Clear()
    {
        foreach (var thing in new UnityEngine.Object?[] { _root, _stage, _sheets, _body, _window, _plain }.Concat(Paints))
            if (thing) UnityEngine.Object.Destroy(thing!);
        AirbagLight.Clear();
        _native = null; _root = _stage = null; _sheets = _body = _window = null; _plain = null; _camera = null; _panel = null;
        Array.Clear(Copies); Array.Clear(Paints);
        _sprite = IntPtr.Zero; _laid = default;
        var bag = _bag; _bag = null; _stood = null;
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

    // Gives the copies this sprite and their places, and returns the body's middle in the renderer's own units. Until 2026.12.7-dev.8
    // every ring was one mesh of all its copies, 17 MB and 12 to 25 ms for each new sprite (user-reported).
    private static Vector3 Shape(Sprite sprite, float pixel)
    {
        Il2CppStructArray<Vector2> outline = sprite.vertices, map = sprite.uv; var corners = sprite.triangles;
        var count = outline.Length;
        if (_points == null || _points.Length < count)
        {
            _points = new(count * 3L / 2); _white = new(count * 3L / 2);
            _white.AsSpan().Fill(Tone(255, 1)); // The shader multiplies by them first.
        }
        var from = outline.AsSpan(); var to = _points.AsSpan();
        for (var i = 0; i < from.Length; i++) to[i] = UnityMath.V3(from[i].x, from[i].y, 0);
        // The small picture is taken about the body's middle, about which its shade is a little smaller too.
        var middle = AirbagPlan.Middle(MemoryMarshal.Cast<Vector2, System.Numerics.Vector2>(from), MemoryMarshal.Cast<Vector2, System.Numerics.Vector2>(map.AsSpan()), corners.AsSpan());
        GC.KeepAlive(outline); // The spans do not.
        var mesh = _body!;
        mesh.Clear(); mesh.SetVertices(_points, 0, count); mesh.uv = map; mesh.SetColors(_white!, 0, count); mesh.SetTriangles(corners, 0, true, 0);

        float x = _native!.flipX ? -1 : 1, y = _native.flipY ? -1 : 1;
        var moved = _laid != (x, y, pixel); _laid = (x, y, pixel);
        for (var ring = 0; ring < Rings.Length; ring++)
        {
            var (_, paint, radius, copies) = Rings[ring];
            if (paint is Paint.Light or Paint.Shade)
            {
                Copies[ring]![0].localPosition = UnityMath.V3(x * middle.X, y * middle.Y, 0);
                Copies[ring]![0].localScale = UnityMath.V3(x * AirbagLight.Width * pixel, y * AirbagLight.Height * pixel, 1);
            }
            else for (var copy = 0; copy < copies && moved; copy++)
            {
                var turn = copy * 2 * Math.PI / copies;
                Copies[ring]![copy].localPosition = UnityMath.V3((float)Math.Cos(turn) * radius * pixel, (float)Math.Sin(turn) * radius * pixel, 0);
                Copies[ring]![copy].localScale = UnityMath.V3(x, y, 1);
            }
        }
        AirbagLight.Draw(mesh, sprite.texture, middle, pixel);
        return UnityMath.V3(x * middle.X, y * middle.Y, 0);
    }

    internal static Material Body(Shader image)
    {
        var paint = new Material(image) { hideFlags = HideFlags.HideAndDontSave };
        paint.EnableKeyword("COLOR_FILTER"); paint.EnableKeyword("ALPHA_MASK");
        return paint;
    }

    // The shader makes each part of the colour from the whole texel: a row of the matrix times it, and the offset. A silhouette is white or
    // keeps its own colours, with Faint off its alpha; the small picture gives white by its red and black by its green.
    internal static void Mix(Material material, Paint paint, float strength)
    {
        Matrix4x4 matrix = default; Vector4 offset = default;
        if (paint == Paint.Own) matrix.m00 = matrix.m11 = matrix.m22 = 1;
        else if (paint != Paint.Shade) offset.x = offset.y = offset.z = 1;
        if (paint == Paint.Light) matrix.m30 = strength;
        else if (paint == Paint.Shade) matrix.m31 = strength;
        else { matrix.m33 = strength / (1 - Faint); offset.w = -Faint * matrix.m33; }
        material.SetMatrix("_ColorMatrix", matrix); material.SetVector("_ColorOffset", offset);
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

    private static Transform Layer(GameObject parent, Mesh mesh, Material material, int order)
    {
        var child = Child("layer", parent.transform);
        child.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = child.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material; renderer.sortingLayerID = _native!.sortingLayerID; renderer.sortingOrder = order;
        return child.transform;
    }
}
