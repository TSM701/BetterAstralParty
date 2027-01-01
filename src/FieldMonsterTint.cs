using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace BetterAstralParty;

// Requests own no UI references. A late result belongs only to the sampled asset.
internal static class FieldMonsterTint
{
    private const int Side = 64;
    private static readonly byte[] Pixels = new byte[Side * Side * 4];
    private static readonly Dictionary<string, int> Hues = new(StringComparer.Ordinal);
    private static readonly HashSet<string> Failed = new(StringComparer.Ordinal);
    private sealed class Sample(string key, RenderTexture target)
    {
        internal readonly string Key = key;
        internal readonly RenderTexture Target = target;
        internal AsyncGPUReadbackRequest Request;
        internal int Errors;
        internal float RetryAt;
    }

    private static Sample? _pending, _retiring;
    private static (RenderTexture Target, RenderTexture? Previous)? _restore;
    private static float _restoreAt;
    private static RenderTexture? _uncertain;
    private static bool _disabled, _statusReported, _sampleReported;

    internal static bool Known(string key) => _disabled || _uncertain is not null || Hues.ContainsKey(key) || Failed.Contains(key);
    internal static void BeginHover() => Failed.Clear();

    internal static void Poll()
    {
        if (_restore is { } binding && Time.unscaledTime >= _restoreAt)
        {
            try
            {
                if (RenderTexture.active == binding.Target) RenderTexture.active = binding.Previous;
                _restore = null;
                Release(binding.Target);
            }
            catch (Exception ex)
            {
                _restoreAt = Time.unscaledTime + .5f;
                if (!_statusReported) Plugin.Diagnostics.Error("MonsterSkills.readback", ex);
                _statusReported = true;
            }
        }
        if (_retiring != null) PollOne(ref _retiring);
        if (_pending == null) return;
        PollOne(ref _pending);
        // One spare slot lets other assets proceed without reusing a surface still owned by the GPU.
        if (_pending is { Errors: >= 3 } && _retiring == null)
        {
            _retiring = _pending;
            _pending = null;
        }
    }

    private static void PollOne(ref Sample? slot)
    {
        var sample = slot!;
        if (sample.Errors >= 3 && Time.unscaledTime < sample.RetryAt) return;
        try
        {
            var done = sample.Request.done;
            var error = sample.Request.hasError;
            if (!done && !error)
            {
                sample.Errors = 0;
                return;
            }
            slot = null;
            try
            {
                // Unity keeps a completed readback for one frame. Never dereference an expired request.
                if (!error && sample.Request.layerDataSize == Pixels.Length)
                {
                    var data = sample.Request.GetDataRaw(0);
                    if (data != IntPtr.Zero)
                    {
                        Marshal.Copy(data, Pixels, 0, Pixels.Length);
                        Hues[sample.Key] = Hue(Pixels);
                        return;
                    }
                }
                Failed.Add(sample.Key);
            }
            finally { Release(sample.Target); }
        }
        catch (Exception ex)
        {
            if (slot == null) Failed.Add(sample.Key);
            else if (++sample.Errors >= 3) sample.RetryAt = Time.unscaledTime + .5f;
            if (_statusReported) return;
            _statusReported = true;
            Plugin.Diagnostics.Error("MonsterSkills.readback", ex);
        }
    }

    private static void Release(RenderTexture target)
    {
        try { RenderTexture.ReleaseTemporary(target); }
        catch
        {
            // A failed return may already have freed the surface. Neither retry nor allocate more.
            _disabled = true;
            throw;
        }
    }

    internal static bool Ready(string key, RuntimeObject source)
    {
        if (Known(key)) return true;
        if (_restore != null || _pending != null || _retiring?.Key == key) return false;
        try
        {
            if (!SystemInfo.supportsAsyncGPUReadback) return _disabled = true;
            if (source.Get("nativeTexture") is not { } texture) return false;
            var uv = source.Field<Rect>("uvRect");
            var active = RenderTexture.active;
            var target = RenderTexture.GetTemporary(Side, Side, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            try
            {
                Graphics.Blit(new Texture(texture.Pointer), target, new Vector2(uv.width, uv.height), new Vector2(uv.x, uv.y));
                RenderTexture.active = active;
            }
            catch
            {
                try { RenderTexture.active = active; }
                catch
                {
                    _restore = (target, active);
                    _restoreAt = 0;
                    throw;
                }
                Release(target);
                throw;
            }
            // A throw during submission gives us no handle to prove that the GPU is done.
            _uncertain = target;
            _pending = new Sample(key, target) { Request = AsyncGPUReadback.Request(target, 0, TextureFormat.RGBA32, null) };
            _uncertain = null;
            return false;
        }
        catch (Exception ex)
        {
            Failed.Add(key);
            if (!_sampleReported) Plugin.Diagnostics.Error("MonsterSkills.tint", ex);
            _sampleReported = true;
            return true;
        }
    }

    internal static Color Accent(string key, bool title, Color fallback)
    {
        if (!Hues.TryGetValue(key, out var hue) || hue < 0) return fallback;
        var saturation = title ? (hue == 60 ? .85f : .48f) : (hue is >= 45 and <= 180 ? .6f : .38f);
        return Color.HSVToRGB(hue / 360f, saturation, title && hue == 60 ? .93f : 1f);
    }

    internal static int Hue(ReadOnlySpan<byte> rgba)
    {
        Span<int> counts = stackalloc int[24];
        counts.Clear();
        for (var i = 0; i + 3 < rgba.Length; i += 4)
        {
            if (rgba[i + 3] < 200) continue;
            int r = rgba[i], g = rgba[i + 1], b = rgba[i + 2];
            var max = Math.Max(r, Math.Max(g, b));
            var range = max - Math.Min(r, Math.Min(g, b));
            if (max < 45 || range * 255 < max * 40) continue;
            var sector = max == r ? (g - b) / (float)range : max == g ? 2 + (b - r) / (float)range : 4 + (r - g) / (float)range;
            // Match the draft's 8-bit HSV conversion before grouping near-boundary reds and yellows.
            var hue = (int)((sector < 0 ? sector + 6 : sector) * 255 / 6);
            counts[(int)Math.Round(hue * 24d / 255) % 24]++;
        }
        var best = -1;
        for (var i = 0; i < counts.Length; i++)
            if (counts[i] > 0 && (best < 0 || counts[i] > counts[best])) best = i;
        return best * 15;
    }
}
