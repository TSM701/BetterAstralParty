using System;
using UnityEngine;

namespace BetterAstralParty;

// The standing airbag as drawn: a shadow, a white edge like the characters' own and the chip's icon, under everything else in the
// defender's panel. The panel keeps one place beside its fighter whoever that is (BattleActor.RefreshUI), and a unit of it is a
// pixel, so the airbag needs nothing of the character. Only positions, scales and opacity change from frame to frame.
internal sealed class AirbagProp
{
    // The foot in Fight_Com_Defenser (measured on captures of 2026-12-23): across, the middle between the two fighters while cards are
    // played, as at 55 it hid whoever holds something before them (user, 2026-12-23).
    private const float FootX = -16, FootY = 507;
    // The icon's middle over the foot, and the room round the icon for its edge.
    private const float Raised = 75, Edge = 5;
    // One texel a unit: at SmoothShape's usual two this mask takes 14 ms to work out in the middle of a fight, so 4.
    private const int EdgeSize = 188;
    // The chip's outline in its icon (UT_Relic_50086, 248 texels shown at AirbagArt.IconSize), from the icon's middle. Should
    // the game draw another one, only the white edge would not fit.
    private static readonly (float X, float Y)[] Outline =
    {
        (28.8f, -66.5f), (18.2f, -70.4f), (8.3f, -71.8f), (-1f, -71.1f), (-16.2f, -66.5f), (-37.4f, -51.9f), (-54.6f, -30.1f), (-61.2f, -16.2f), (-65.1f, -2.3f),
        (-66.5f, 21.5f), (-64.5f, 32.1f), (-59.2f, 44.6f), (-44f, 59.8f), (-28.1f, 65.1f), (-11.6f, 64.5f), (1f, 60.5f), (6.3f, 57.2f), (12.9f, 61.2f), (20.8f, 61.2f),
        (32.1f, 55.2f), (40.7f, 47.3f), (46.6f, 48.6f), (52.6f, 47.3f), (63.8f, 34.7f), (67.8f, 25.5f), (68.4f, 18.2f), (61.8f, 9.6f), (64.5f, -3.6f), (62.5f, -16.2f),
        (57.9f, -21.5f), (51.2f, -24.1f), (50.6f, -34.7f), (46f, -47.9f), (37.4f, -59.8f)
    };
    private readonly RuntimeObject _root, _body;
    private readonly RuntimeObject? _shadow, _icon;

    internal AirbagProp(RuntimeObject panel)
    {
        _root = RuntimeObject.New(RuntimeObject.FindClass("FairyGUI", "GComponent"));
        try
        {
            _root.Set("touchable", false); _root.Set("visible", false);
            panel.Call("AddChildAt", _root, 0);
            _root.Call("SetXY", FootX, FootY);
            const int shadow = 64;
            _shadow = SmoothShape.MaskImage("airbag.shadow", shadow, () => ShapeRaster.Contour(shadow, 1, shadow / 2 - 1, distance => 1 - (float)Math.Pow(Math.Clamp(1 + distance / (shadow / 2 - 1), 0, 1), 2)));
            if (_shadow != null)
            {
                _root.Call("AddChild", _shadow);
                _shadow.Call("SetSize", AirbagPlan.ShadowWidth, AirbagPlan.ShadowHeight); _shadow.Call("SetPivot", .5f, .5f, true); _shadow.Call("SetXY", 0f, 0f);
                _shadow.Set("color", Color.black);
            }
            _body = NativeUi.Component(_root, 0, 0);
            Turn(SmoothShape.MaskImage("airbag.edge", EdgeSize, () => ShapeRaster.Polygon(EdgeSize, Array.ConvertAll(Outline, point => (point.X + EdgeSize / 2, point.Y + EdgeSize / 2)), Edge)), EdgeSize);
            _icon = AirbagArt.Icon();
            Turn(_icon, AirbagArt.IconSize);
        }
        catch { GameUi.Dispose(_root); throw; }
    }

    private void Turn(RuntimeObject? part, float size)
    {
        if (part == null) return;
        _body.Call("AddChild", part);
        part.Call("SetSize", size, size); part.Call("SetPivot", .5f, .5f, true); part.Call("SetXY", 0f, -Raised);
        part.Set("rotation", -AirbagPlan.Tilt);
    }

    // The icon comes from the game's bundles a little later; without it there is nothing to show.
    internal bool Loaded => !_root.Get<bool>("isDisposed") && _icon?.Get("texture") != null;

    // False once the panel took it along.
    internal bool Show(AirbagPlan.Pose pose, float fade)
    {
        if (_root.Get<bool>("isDisposed")) return false;
        _body.Call("SetXY", 0f, -pose.Up);
        _body.Call("SetScale", pose.Wide, pose.High);
        _body.Set("alpha", pose.Alpha * fade);
        if (_shadow != null)
        {
            _shadow.Call("SetScale", pose.Shadow, pose.Shadow);
            _shadow.Set("alpha", pose.ShadowAlpha * fade);
        }
        _root.Set("visible", true);
        return true;
    }

    internal static (float X, float Y) Middle(AirbagPlan.Pose pose) => (FootX, FootY - pose.Up - Raised * pose.High);

    internal void Dispose() => GameUi.Dispose(_root);
}
