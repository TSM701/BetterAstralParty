using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace BetterAstralParty;

// The soft light round the saved character and the shade on it (AirbagArt), gathered for each new sprite in a small picture about the
// body's middle: red holds the light, green the shade. Until 2026.12.7-dev.14 both were 84 copies of the character laid over each other
// on the screen, whose outlines showed as steps, and which cost some 106 million pixels a frame (user, 2026-12-23).
//
// Four passes go to and fro between two pictures: the body's shape, two small blurs, the gathering. Whether a pass comes out upside
// down is the graphics interface's affair; the number of passes is even and every ring its own mirror image, so the last one is upright.
internal static class AirbagLight
{
    private const int Wide = 512, High = 384;
    private const float Texel = 4.5f; // Pixels of a 1080-high picture: together 2304 x 1728 of them, more than the screen, so no fighter reaches past it.
    internal const float Width = Wide * Texel, Height = High * Texel;

    // Copies of the picture before, set off all round: how far in pixels, how many, what they weigh together, turned by how much of a
    // step, how large.
    private readonly record struct Ring(float Radius, int Copies, float Weight, float Turn = 0, float Scale = 1, bool Shade = false);
    private static readonly Ring[] First = { new(0, 1, .2f), new(4.5f, 4, .8f) }, Second = { new(0, 1, .2f), new(4.5f, 4, .8f, .5f) },
        Gather = { new(0, 1, .5f), new(13, 6, .3f), new(24, 8, .16f, .5f), new(13, 6, 1, 0, .94f, true) };

    private static readonly RenderTexture?[] Pictures = new RenderTexture?[2];
    private static readonly Mesh?[] Quads = new Mesh?[3];
    private static Material? _shape;
    private static readonly Material?[] Paints = new Material?[3];
    // The shape is another for each sprite; what follows from it is written down once.
    private static CommandBuffer? _first, _rest;

    // The picture that Draw fills.
    internal static Texture Prepare(Shader image)
    {
        for (var i = 0; i < 2; i++)
        {
            Pictures[i] = new RenderTexture(Wide, High, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear)
                { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            if (!Pictures[i]!.Create()) throw new InvalidOperationException("Air Bag Effect: no picture for its light");
        }
        _shape = AirbagArt.Body(image);
        AirbagArt.Mix(_shape, AirbagArt.Paint.White, 1);
        var rings = new[] { First, Second, Gather };
        for (var i = 0; i < 3; i++)
        {
            Quads[i] = Lay(rings[i]);
            // The shader always adds up alpha. A blur leaves the picture's white colour alone, and the gathering adds the vertex colour times
            // alpha, which _ColorOption 1 makes of it.
            var paint = Paints[i] = new Material(image) { hideFlags = HideFlags.HideAndDontSave, mainTexture = Pictures[i % 2] };
            paint.SetFloat("_BlendSrcFactor", i == 2 ? 1 : 0); paint.SetFloat("_BlendDstFactor", 1);
            if (i == 2) { paint.EnableKeyword("COLOR_FILTER"); paint.SetFloat("_ColorOption", 1); }
        }
        _first = new CommandBuffer(); _rest = new CommandBuffer();
        var whole = Place(1, 1, 0, 0);
        Pass(_rest, 1, 1, Quads[0]!, whole, Paints[0]!);
        Pass(_rest, 0, 1, Quads[1]!, whole, Paints[1]!);
        Pass(_rest, 1, 0, Quads[2]!, whole, Paints[2]!);
        return Pictures[1]!;
    }

    // body: the sprite's mesh in its own units, of which `pixel` are one pixel.
    internal static void Draw(Mesh body, Texture sprite, (float X, float Y) middle, float pixel)
    {
        _shape!.mainTexture = sprite;
        float wide = 2 / (Width * pixel), high = 2 / (Height * pixel);
        _first!.Clear();
        Pass(_first, 0, 0, body, Place(wide, high, -middle.X * wide, -middle.Y * high), _shape);
        var active = RenderTexture.active;
        try { Graphics.ExecuteCommandBuffer(_first); Graphics.ExecuteCommandBuffer(_rest!); }
        finally { RenderTexture.active = active; }
    }

    // Into a picture, which is -1 to 1 both ways, at a depth that every convention keeps.
    private static Matrix4x4 Place(float wide, float high, float x, float y)
    {
        Matrix4x4 place = default;
        place.m00 = wide; place.m11 = high; place.m03 = x; place.m13 = y; place.m23 = .5f; place.m33 = 1;
        return place;
    }

    private static void Pass(CommandBuffer commands, int picture, float white, Mesh mesh, Matrix4x4 place, Material paint)
    {
        Matrix4x4 same = default; same.m00 = same.m11 = same.m22 = same.m33 = 1;
        commands.SetRenderTarget(Pictures[picture]!);
        commands.ClearRenderTarget(false, true, new Color(white, white, white, 0));
        commands.SetViewProjectionMatrices(same, same);
        commands.DrawMesh(mesh, place, paint, 0, 0);
    }

    private static Mesh Lay(Ring[] rings)
    {
        var count = rings.Sum(ring => ring.Copies) * 4;
        var points = new Vector3[count]; var map = new Vector2[count]; var tones = new Color32[count]; var corners = new int[count / 4 * 6];
        var at = 0;
        foreach (var ring in rings)
            for (var copy = 0; copy < ring.Copies; copy++, at += 4)
            {
                var turn = (copy + ring.Turn) * 2 * Math.PI / ring.Copies;
                float x = (float)Math.Cos(turn) * ring.Radius * 2 / Width, y = (float)Math.Sin(turn) * ring.Radius * 2 / Height;
                Color32 tone = default;
                if (ring.Shade) tone.g = 255; else tone.r = 255;
                tone.a = (byte)Math.Round(255 * ring.Weight / ring.Copies);
                for (var corner = 0; corner < 4; corner++)
                {
                    int right = corner >> 1, up = corner is 1 or 2 ? 1 : 0;
                    points[at + corner] = UnityMath.V3(x + (right * 2 - 1) * ring.Scale, y + (up * 2 - 1) * ring.Scale, 0);
                    map[at + corner].x = right; map[at + corner].y = up; tones[at + corner] = tone;
                }
                var face = at / 4 * 6;
                (corners[face], corners[face + 1], corners[face + 2], corners[face + 3], corners[face + 4], corners[face + 5]) = (at, at + 1, at + 2, at, at + 2, at + 3);
            }
        return new Mesh { hideFlags = HideFlags.HideAndDontSave, vertices = points, uv = map, colors32 = tones, triangles = corners };
    }

    internal static void Clear()
    {
        _first?.Release(); _rest?.Release(); _first = _rest = null;
        foreach (var thing in Pictures.Cast<UnityEngine.Object?>().Concat(Quads).Concat(Paints).Append(_shape))
            if (thing) UnityEngine.Object.Destroy(thing!);
        Array.Clear(Pictures); Array.Clear(Quads); Array.Clear(Paints); _shape = null;
    }
}
