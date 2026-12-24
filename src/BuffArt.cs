using UnityEngine;

namespace BetterAstralParty;

// One shown buff icon, sharp. The game's buff pictures are 160 to 870 wide and have no mipmaps, so at the 44, 33 or 22 the mod draws them
// at the graphics card skips most of their texels, and lines broke up into dots (user-reported 2026-12-24). Each is shrunk once, by
// halves, into a page with mipmaps that all of them share, and on the graphics card alone: reading one back would halt a fight. One page
// is also one material, so the icons of a row are drawn together. Until the small copy is there, or when none can be made, the game's
// own picture shows.
internal sealed class BuffArt
{
    // 160 places, on whole texels down to the third mipmap; the game's buff table names 153 pictures (3.3.0).
    private const int Side = 88, Gap = 8, Across = 16, Down = 10, Wide = Across * (Side + Gap), High = 1024;
    private static readonly Dictionary<string, RuntimeObject?> Copies = new(StringComparer.Ordinal);
    private static RenderTexture? _page;
    private static RuntimeObject? _root;
    private static bool _mipmapsOld, _failed;
    private static int _life; // Goes up when the graphics card has lost the page.

    private readonly RuntimeObject _loader, _image;
    private string _url = "";
    private int _shown = -1; // The life of the page this icon was looked up in.

    // loader: the native icon's, inside a component of ours; the image takes its place under the same marks and numbers.
    internal BuffArt(RuntimeObject loader)
    {
        _loader = loader;
        var parent = loader.Get("parent")!;
        _image = RuntimeObject.New(RuntimeObject.FindClass("FairyGUI", "GImage"));
        _image.Set("touchable", false);
        _image.Set("visible", false);
        parent.Call("AddChildAt", _image, parent.Call("GetChildIndex", loader)!.Value<int>());
        _image.Call("SetXY", loader.Get<float>("x"), loader.Get<float>("y"));
    }

    internal void Show(string url)
    {
        if (_url != url)
        {
            _url = url; _shown = -1;
            _image.Set("visible", false);
            _loader.Set("visible", true);
            _loader.Set("url", url);
        }
        Tick();
    }

    // Called again until the picture has loaded, and when the page was lost.
    internal void Tick()
    {
        if (_shown == _life || _url.Length == 0) return;
        if (!Copies.TryGetValue(_url, out var copy))
        {
            // Still loading, or the page is lost and Settle has yet to make it anew.
            if (_loader.Get("texture") is not { } source || _page != null && !_page.IsCreated()) return;
            Copies[_url] = copy = Copy(source);
        }
        _shown = _life;
        if (copy != null)
        {
            _image.Set("texture", copy);
            _image.Call("SetSize", _loader.Get<float>("width"), _loader.Get<float>("height"));
        }
        _image.Set("visible", copy != null);
        _loader.Set("visible", copy == null);
    }

    // Once after the icons of a scan.
    internal static void Settle()
    {
        if (_page == null || _failed) return;
        try
        {
            if (!_page.IsCreated()) { Copies.Clear(); _life++; Clean(); }
            else if (_mipmapsOld)
            {
                _mipmapsOld = false;
                _page.GenerateMips();
                Plugin.Diagnostics.State("buffArt", $"copies={Copies.Count}; native={Copies.Values.Count(copy => copy == null)}; life={_life}");
            }
        }
        catch (Exception ex) { _failed = true; Plugin.Diagnostics.Error("BuffArt.page", ex); }
    }

    private static RuntimeObject? Copy(RuntimeObject source)
    {
        int from = source.Get<int>("width"), at = Copies.Count;
        // None of these is known to happen: a picture that is small already, not square, part of a turned atlas or gone, and a full page.
        if (_failed || at >= Across * Down || from < Side || source.Get<int>("height") != from || source.Field<bool>("rotated")
            || source.Get("nativeTexture") is not { } native) return null;
        var active = RenderTexture.active;
        RenderTexture? small = null;
        try
        {
            if (_page == null) NewPage();
            var size = Side;
            while (size * 2 <= from) size *= 2;
            var uv = source.Field<Rect>("uvRect");
            small = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(new Texture(native.Pointer), small, new Vector2(uv.width, uv.height), new Vector2(uv.x, uv.y));
            while (size > Side)
            {
                size /= 2;
                var half = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(small, half);
                RenderTexture.ReleaseTemporary(small);
                small = half;
            }
            // Unity logs a copy between two formats as an error instead of throwing, and the game's errors go to its publisher.
            if (small.graphicsFormat != _page!.graphicsFormat) throw new InvalidOperationException("Buff icons: " + small.graphicsFormat + " into " + _page.graphicsFormat);
            // A copy counts from the page's bottom, a region of an NTexture from its top.
            int x = Gap + at % Across * (Side + Gap), y = Gap + at / Across * (Side + Gap);
            Graphics.CopyTexture(small, 0, 0, 0, 0, Side, Side, _page, 0, 0, x, y);
            _mipmapsOld = true;
            // NTexture(NTexture root, Rect region, bool rotated), as SmoothShape builds its sprites.
            return RuntimeObject.New(RuntimeObject.FindClass("FairyGUI", "NTexture"), _root!, new Rect(x, High - y - Side, Side, Side), false);
        }
        catch (Exception ex) { _failed = true; Plugin.Diagnostics.Error("BuffArt", ex); return null; }
        finally
        {
            RenderTexture.active = active;
            if (small != null) RenderTexture.ReleaseTemporary(small);
        }
    }

    private static void NewPage()
    {
        // The bias takes the sharper mipmap between two; the mean distance from an exact average is 1 to 5 of 255 levels, from 12 to 23.
        _page = new RenderTexture(Wide, High, 0, RenderTextureFormat.ARGB32)
        {
            useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Trilinear, mipMapBias = -.5f,
            wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave
        };
        Clean();
        // NTexture(Texture, Texture alphaTexture, float xScale, float yScale), as FightPip builds its picture's.
        _root = RuntimeObject.New(RuntimeObject.FindClass("FairyGUI", "NTexture"), new RuntimeObject(_page.Pointer), null!, 1f, 1f);
        SmoothShape.Watch(_root);
    }

    private static void Clean()
    {
        var active = RenderTexture.active;
        try
        {
            if (!_page!.Create()) throw new InvalidOperationException("Buff icons: no page");
            RenderTexture.active = _page;
            GL.Clear(false, true, new Color(0f, 0f, 0f, 0f));
        }
        finally { RenderTexture.active = active; }
    }
}
