using UnityEngine;

namespace BetterAstralParty;

// A-rim, centred on the visible face of Common/Button_ConfirmRounded, in FairyGUI units.
internal static class InviteGuardArt
{
    internal const float Release = .28f;
    private static readonly Color Ink = new(6/255f, 5/255f, 10/255f, 1), Sun = new(1, 214/255f, 64/255f, 1),
        Edge = new(1, 228/255f, 79/255f, 1), Track = new(96/255f, 94/255f, 100/255f, 1), Face = new(52/255f, 52/255f, 52/255f, 1);
    private static RuntimeObject? _face, _rim, _lit, _dot, _lock, _open, _wave, _title;
    private static readonly RuntimeObject[] Rays = new RuntimeObject[3];
    private static float _cx, _cy, _lockX, _sx, _sy;
    private static bool _settled;
    private static float _titleX, _titleWidth, _inset;

    internal static void Show(RuntimeObject button, RuntimeObject hit)
    {
        var title = button.Call("GetChild", "title") ?? throw new MissingFieldException("Start", "title");
        var w = button.Get<float>("width") - 26;
        var h = button.Get<float>("height") - 26;
        _settled = false;
        _sx = w / 384; _sy = h / 75;
        _cx = 9 + w / 2; _cy = 9 + h / 2;
        // The next matchmaking control ends only 9 units to the left. Let the native
        // single-line title shrink in the remaining space instead of moving the lock there.
        _lockX = 9 + 56 * _sx;
        _titleWidth = title.Get<float>("width");
        _titleX = title.Get<float>("xMin");
        _inset = _lockX + 34 - _titleX;
        if (_inset > Math.Max(0, _titleWidth - title.Get<float>("textWidth")) / 2)
        {
            _title = title;
            title.Set("width", _titleWidth - _inset);
            title.Set("xMin", _titleX + _inset);
        }
        _face = SmoothShape.Create(button, 9, 9, w, h, Face, 27, 27, 27, 27);
        button.Call("SetChildIndex", _face, button.IndexOfChild(title));

        _rim = NativeUi.Component(hit, 0, 0);
        _rim.Set("touchable", false);
        _rim.Call("SetXY", _cx, _cy);
        SmoothShape.Create(_rim, -202.5f, -48, 405, 96, default, 34.5f, 34.5f, 34.5f, 34.5f, 11, Ink);
        Mask(_rim, "rail", ShapeRaster.InviteRailSize, ShapeRaster.InviteRail, 404, Track);
        _lit = Mask(_rim, "rail", ShapeRaster.InviteRailSize, ShapeRaster.InviteRail, 404, Sun);
        _lit.Set("fillMethod", RuntimeObject.EnumValue("FairyGUI", "FillMethod", "Radial360"));
        _lit.Set("fillClockwise", false);
        _dot = NativeUi.Component(_rim, 0, 0);
        SmoothShape.Create(_dot, -4, -4, 8, 8, Edge, 4, 4, 4, 4);
        SmoothShape.Create(_dot, -2.15f, -2.15f, 4.3f, 4.3f, Color.white, 2.15f, 2.15f, 2.15f, 2.15f);

        _wave = SmoothShape.Create(hit, _cx - 199, _cy - 44.5f, 398, 89, default, 31, 31, 31, 31, 4, Edge);
        _wave.Call("SetPivot", .5f, .5f, false);
        _wave.Set("visible", false);
        _lock = Mask(hit, "closed", ShapeRaster.InviteLockSize, () => ShapeRaster.InviteLock(false), 76, Color.white);
        _open = Mask(hit, "open", ShapeRaster.InviteLockSize, () => ShapeRaster.InviteLock(true), 76, Color.white);
        _open.Set("visible", false);
        for (int i = 0; i < Rays.Length; i++)
        {
            var ray = Rays[i] = NativeUi.Component(hit, 0, 0);
            ray.Set("touchable", false);
            var length = i == 1 ? 8 : 6;
            SmoothShape.Create(ray, -2.45f, -length - 2.45f, 4.9f, length + 4.9f, Ink, 2.45f, 2.45f, 2.45f, 2.45f);
            SmoothShape.Create(ray, -1.25f, -length - 1.25f, 2.5f, length + 2.5f, Color.white, 1.25f, 1.25f, 1.25f, 1.25f);
            ray.Set("rotation", Angle(i));
            ray.Set("visible", false);
        }
    }

    private static RuntimeObject Mask(RuntimeObject parent, string key, int size, Func<byte[]> pixels, float width, Color color)
    {
        var image = SmoothShape.MaskImage("inviteGuard." + key, size, pixels) ?? throw new InvalidOperationException("Invite guard mask unavailable");
        parent.Call("AddChild", image);
        image.Call("SetSize", width, width);
        image.Call("SetPivot", .5f, .5f, true);
        image.Call("SetXY", 0f, 0f);
        image.Set("color", color);
        return image;
    }

    private static float Angle(int i) => i == 0 ? -52f : i == 1 ? -13f : 34f;
    private static float Ease(float t) { t = 1 - Math.Clamp(t, 0, 1); return 1 - t*t*t; }
    private static float Smooth(float t) { t = Math.Clamp(t, 0, 1); return t*t*(3 - 2*t); }

    internal static void Draw(float elapsed, float progress, float impact, float gone)
    {
        if (gone >= 0) { Unlock(gone); return; }
        var (x, y, fill) = ShapeRaster.InviteRimPoint(progress);
        _lit!.Set("fillAmount", fill);
        _dot!.Call("SetXY", x, y);
        if (_settled && impact >= .24f) return;
        _settled = elapsed >= .24f && impact >= .24f;
        var p = Math.Min(1, elapsed / .24f);
        var pulse = p == 1 ? 0 : MathF.Sin(MathF.PI * p) * (1 - .45f * p);
        _rim!.Call("SetScale", _sx * (1 - 1.3f * pulse / 394), _sy * (1 - 1.3f * pulse / 85));
        var t = Math.Min(1, impact / .24f);
        var hit = MathF.Sin(2 * MathF.PI * t) * (1 - t) * (1 - t);
        var scale = 1 + .16f * pulse + .045f * MathF.Sin(MathF.PI * Math.Min(1, impact / .14f));
        _lock!.Call("SetXY", _lockX + 3 * hit, _cy - 7 * (1 - Ease(elapsed / .1f)) + 2.2f * pulse);
        _lock.Call("SetScale", scale, scale);
        _lock.Set("rotation", 16 * hit);
    }

    private static void Unlock(float gone)
    {
        if (gone == 0)
        {
            _face!.Set("visible", false);
            _rim!.Set("visible", false);
            _lock!.Set("visible", false);
            _open!.Set("visible", true);
            _wave!.Set("visible", true);
        }
        var a = Math.Min(1, gone / .22f);
        var grow = 22 * Ease(a);
        _wave!.Call("SetScale", _sx * (1 + grow / 398), _sy * (1 + grow / 89));
        _wave.Set("alpha", 195/255f * MathF.Pow(1 - a, 1.6f) * (1 - .5f * a));
        var p = gone / Release;
        var scale = 1 + .13f * MathF.Sin(MathF.PI * Math.Min(1, p * 2.6f)) - .22f * Smooth(2.3f * p - 1.3f);
        var y = _cy - 6 * Ease(p * 3) - 12 * p*p*p;
        _open!.Call("SetXY", _lockX, y);
        _open.Call("SetScale", scale, scale);
        _open.Set("rotation", -10 * Ease(p));
        _open.Set("alpha", 1 - Smooth((p - .4f) / .6f));
        var phase = Math.Min(1, gone / .215f);
        var size = MathF.Sin(MathF.PI * phase);
        for (int i = 0; i < Rays.Length; i++)
        {
            var ray = Rays[i];
            var angle = Angle(i) * MathF.PI / 180;
            var r = 38 + 7 * Ease(phase);
            ray.Set("visible", size > .08f);
            ray.Call("SetXY", _lockX + 1 + MathF.Sin(angle) * r, y - MathF.Cos(angle) * r);
            ray.Call("SetScale", 1f, size);
        }
    }

    internal static void Clear()
    {
        var face = _face;
        var title = _title;
        _title = _face = _rim = _lit = _dot = _lock = _open = _wave = null;
        Array.Clear(Rays);
        try
        {
            if (title == null || title.Get<bool>("isDisposed")) return;
            var x = title.Get<float>("xMin"); // Restoring the width can move an anchored pivot.
            if (MathF.Abs(title.Get<float>("width") - (_titleWidth - _inset)) < .001f) title.Set("width", _titleWidth);
            if (MathF.Abs(x - (_titleX + _inset)) < .001f) x = _titleX;
            if (title.Get<float>("xMin") != x) title.Set("xMin", x);
        }
        finally { GameUi.Dispose(face); }
    }
}
