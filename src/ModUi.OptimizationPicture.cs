using UnityEngine;

namespace BetterAstralParty;

// The pictures under the help of 성능's rows (user-chosen 2026-12-25, two.gif of artifacts/cc/optimization-row-drafts and
// background-fps.gif of background-fps-drafts): a scene twice, 적용 전 over 적용 후, what is worked on lit up in it, and the count that
// piles up over 48 frames, shown ten a second, with the time they take in milliseconds. Each is made when its row is first
// hovered and moves only while it shows; the scenes (OptimizationImage) are decoded once a session.
internal static partial class ModUi
{
    private const int PictureFrames = 48, PictureHold = 12;
    private static readonly OptimizationPicture?[] OptimizationPictures = new OptimizationPicture?[3];
    private static OptimizationPicture? _optimizationPicture;
    private static float _optimizationPictureAt;
    private static Texture2D? _scenes;
    private static RuntimeObject? _sceneRoot;

    private sealed class OptimizationPicture
    {
        private const float Wide = 192, High = 82, Top = 174, Step = 88, Aside = PictureLeft + Wide + 8; // Units of the help box.
        // The draft's look in the game's linear light, where a light film veils dark details much more (measured on the user's recording,
        // 2026-12-25): 31 % yellow becomes 12, a 51 % outline 32, and a fade its 1.6th power (Glow). Text stands a gutter of 2 in from its label's
        // side and below its middle, the more the larger: hence the places of the labels.
        private const float Gutter = 2, Low = 1.4f;
        private static float Glow(float alpha) => MathF.Pow(alpha, 1.6f);
        private static readonly Color PictureInk = new(28 / 255f, 25 / 255f, 22 / 255f), Lit = new(1f, 214 / 255f, 0f), LitFill = new(1f, 214 / 255f, 0f, .12f),
            Rest = new(235 / 255f, 235 / 255f, 235 / 255f, .32f), Nothing = new(1f, 1f, 1f, 0f), Before = new(104 / 255f, 96 / 255f, 86 / 255f);
        internal readonly RuntimeObject Root;
        private readonly int _kind;
        private bool Order => _kind == 1;
        private bool Background => _kind == 2;
        private readonly (float Left, float Top, float Right, float Bottom)[] _parts;
        private readonly RuntimeObject[][] _lit = new RuntimeObject[2][], _glasses = new RuntimeObject[2][], _lines = new RuntimeObject[2][];
        private readonly RuntimeObject[] _heads = new RuntimeObject[2], _counts = new RuntimeObject[2], _units = new RuntimeObject[2], _rows = new RuntimeObject[2], _rests = new RuntimeObject[2], _faces = new RuntimeObject[4];
        private readonly RuntimeObject _frame, _frameBack;
        private int _shown = -1;

        // 0 the indicators, 1 the drawing order, 2 the game behind another window.
        internal OptimizationPicture(RuntimeObject helpArea, int kind)
        {
            _kind = kind; _parts = OptimizationImage.Parts[kind];
            Root = Picture(helpArea);
            _frameBack = Shape(Root, PictureLeft, 147, 96, 21, PictureInk, 10.5f, 10.5f, 10.5f, 10.5f);
            _frame = PictureLabel(Root, "", PictureLeft, 147 - Low, 96, 21, 14, 1, Color.white);
            var color = Order ? new Color(25 / 255f, 113 / 255f, 194 / 255f) : Background ? new Color(112 / 255f, 72 / 255f, 200 / 255f) : new Color(232 / 255f, 89 / 255f, 12 / 255f);
            var scene = Region(0, OptimizationImage.SceneTop[kind], Wide, High);
            var (front, up, end, down) = OptimizationImage.Browser;
            var browser = Background ? Region((int)front * OptimizationImage.Density, OptimizationImage.SceneTop[kind] + (int)up * OptimizationImage.Density, end - front, down - up) : null;
            if (Order) for (var i = 0; i < _faces.Length; i++) _faces[i] = Region(OptimizationImage.HeadLeft + i * OptimizationImage.HeadStep, OptimizationImage.HeadTop, OptimizationImage.HeadSize / 2, OptimizationImage.HeadSize / 2);
            for (var after = 0; after < 2; after++)
            {
                var top = Top + after * Step;
                var view = NativeUi.Component(Root, Wide, High);
                view.Call("SetXY", PictureLeft, top);
                view.Call("SetupOverflow", 1); // Native Hidden: parts reach past the scene's edge.
                SmoothShape.WatchTree(view);
                Image(view, scene, 0, 0, Wide, High);
                if (Order) { _heads[after] = Image(view, _faces[0], OptimizationImage.HeadX, OptimizationImage.HeadY, OptimizationImage.HeadSize / 2, OptimizationImage.HeadSize / 2); }
                _lines[after] = new RuntimeObject[Order ? 5 : 0];
                for (var i = 0; i < _lines[after].Length; i++) { _lines[after][i] = CardPlanUi.Piece(view, "optimization.line", 1.1f); _lines[after][i].Set("color", Lit); }
                _lit[after] = new RuntimeObject[_parts.Length];
                for (var i = 0; i < _parts.Length; i++)
                {
                    var (x, y, right, bottom) = _parts[i];
                    Shape(view, x, y, right - x, bottom - y, Nothing, 4, 4, 4, 4, 1f, Rest);
                    _lit[after][i] = Shape(view, x, y, right - x, bottom - y, Background ? Nothing : LitFill, 4, 4, 4, 4, 2.1f, Lit);
                }
                // The browser once more, over the lit outline of the game behind it.
                if (browser != null) Image(view, browser, front, up, end - front, down - up);
                _glasses[after] = _kind != 0 ? Array.Empty<RuntimeObject>() : _parts.Select(_ => Glass(view)).ToArray();
                Shape(Root, PictureLeft, top, Wide, High, Nothing, 6, 6, 6, 6, 2f, PictureInk);
                var tag = ModText.OptimizationTag(after == 1);
                var label = PictureLabel(Root, tag, Aside, top - Low, 120, 19, 13, 1, Color.white);
                var width = label.Get<float>("textWidth") - 2 * Gutter + 12;
                label.Call("SetSize", width, 19f);
                Root.Call("SetChildIndex", Shape(Root, Aside, top, width, 19, after == 1 ? ActiveGreen : Before, 9.5f, 9.5f, 9.5f, 9.5f), 0);
                PictureLabel(Root, ModText.OptimizationRate(kind, after == 1), Aside + width + 5 - Gutter, top - Low, PictureRight - Aside - width - 5 + 8 + Gutter, 19, 13, 0).Set("autoSize", 3);
                _counts[after] = PictureLabel(Root, "", Aside - Gutter - 1, top + 15, 80, 36, 30, 0, color);
                _units[after] = PictureLabel(Root, "", Aside, top + 25, 70, 30, 16, 0);
                _rows[after] = Cells(color); _rests[after] = Cells(color);
            }
        }

        private int Cell => _kind == 0 ? 5 : 7;
        private int Columns => _kind == 0 ? 24 : 17;
        // After: drawn in every fourth frame, worked on in every sixteenth. The 48 frames last 400 ms at 120 a second, the game's own
        // highest, and 150 ms at 320, which gives the two others the 7 and 20 times a second they name.
        private int Period => Background ? 4 : 16;
        private float FrameTime => 1000f / (Background ? 120 : 320);

        // One square and its gap, repeated over the size it is given: the count drawn out.
        private RuntimeObject Cells(Color color)
        {
            int size = Cell * ShapeRaster.Density, side = size - (_kind == 0 ? 2 : 4);
            var image = SmoothShape.MaskImage("optimization.cell." + size, size, () => ShapeRaster.Polygon(size, new (float X, float Y)[] { (0, 0), (side, 0), (side, side), (0, side) }, 0)) ?? throw new TypeLoadException("SmoothShape masks unavailable");
            Root.Call("AddChild", image);
            var display = image.Get("displayObject")!;
            display.Set("textureScale", new Vector2(ShapeRaster.Density, ShapeRaster.Density));
            display.Set("scaleByTile", true);
            image.Set("color", color);
            return image;
        }

        private static RuntimeObject Glass(RuntimeObject view)
        {
            var glass = NativeUi.Component(view, 0, 0);
            foreach (var (width, end, color) in new[] { (4.4f, 11.7f, PictureInk), (1.5f, 11.05f, Color.white) })
            {
                var handle = CardPlanUi.Piece(glass, "optimization.handle." + width, width);
                handle.Set("color", color);
                CardPlanUi.Place(handle, (4.55f, 4.55f, end, end), 0);
            }
            Shape(glass, -6.5f, -6.5f, 13, 13, Color.white, 6.5f, 6.5f, 6.5f, 6.5f, 2f, PictureInk);
            return glass;
        }

        private static RuntimeObject Region(int x, int y, float width, float height) => RuntimeObject.New(RuntimeObject.FindClass("FairyGUI", "NTexture"), Scenes(),
            new Rect(x, y, width * OptimizationImage.Density, height * OptimizationImage.Density), false);

        private static RuntimeObject Image(RuntimeObject parent, RuntimeObject texture, float x, float y, float width, float height)
        {
            var image = RuntimeObject.New(RuntimeObject.FindClass("FairyGUI", "GImage"));
            image.Set("touchable", false);
            parent.Call("AddChild", image);
            image.Set("texture", texture);
            image.Call("SetSize", width, height);
            image.Call("SetXY", x, y);
            return image;
        }

        // How brightly a part shows in a frame: worked on in every frame before; after, one plate every 16th frame in turn, or
        // the whole order every 16th, the game's window every 4th, each fading until the next.
        private float Light(bool after, int frame, int part) => !after ? 1 : _kind != 0 ? Math.Max(0, 1 - frame % Period / (Background ? 3f : 6f))
            : frame / 16 % 3 == part ? Math.Max(0, 1 - frame % 16 / 14f) : 0;

        internal void Show(float elapsed)
        {
            var frame = Math.Min(PictureFrames - 1, (int)(elapsed * 10) % (PictureFrames + PictureHold));
            if (_shown == frame) return;
            _shown = frame;
            _frame.Set("text", ModText.Milliseconds((int)MathF.Round((frame + 1) * FrameTime)));
            var width = _frame.Get<float>("textWidth") - 2 * Gutter + 16;
            _frame.Call("SetSize", width, 21f); _frameBack.Call("SetSize", width, 21f);
            // The acting player's head rocks once a second, as in the match: one of the UI animations the sentence names.
            var rock = MathF.Sin(frame * MathF.PI / 5);
            for (var after = 0; after < 2; after++)
            {
                for (var i = 0; i < _parts.Length; i++)
                {
                    var light = Light(after == 1, frame, i);
                    _lit[after][i].Set("alpha", Glow(light));
                    if (_kind != 0) continue;
                    var turn = after == 1 ? 0 : frame * .9f + i;
                    _glasses[after][i].Set("visible", light > .05f);
                    _glasses[after][i].Call("SetXY", _parts[i].Right - 2 + 2 * MathF.Cos(turn), _parts[i].Top + 4 + 2 * MathF.Sin(turn));
                }
                if (Order)
                {
                    _heads[after].Set("visible", MathF.Abs(rock) > .3f);
                    _heads[after].Set("texture", _faces[rock < -.8f ? 0 : rock < 0 ? 1 : rock < .8f ? 2 : 3]);
                    var light = Light(after == 1, frame, 0);
                    for (var i = 0; i < _lines[after].Length; i++)
                    {
                        // Five of the ten pairs of parts, others in each frame: which lies over which is worked out.
                        var pair = (frame * 3 + i * 2) % 10;
                        var first = 0; while (pair >= _parts.Length - 1 - first) pair -= _parts.Length - 1 - first++;
                        var (from, to) = (_parts[first], _parts[first + 1 + pair]);
                        CardPlanUi.Place(_lines[after][i], ((from.Left + from.Right) / 2, (from.Top + from.Bottom) / 2, (to.Left + to.Right) / 2, (to.Top + to.Bottom) / 2), 0);
                        _lines[after][i].Set("alpha", Glow(light * .78f));
                    }
                }
                var done = after == 1 ? frame / Period + 1 : (frame + 1) * (_kind == 0 ? _parts.Length : 1);
                _counts[after].Set("text", done.ToString(System.Globalization.CultureInfo.InvariantCulture));
                _units[after].Set("text", ModText.Times(done));
                _units[after].Set("x", Aside + _counts[after].Get<float>("textWidth") - Gutter);
                float top = Top + after * Step + 55;
                int rows = done / Columns, rest = done % Columns;
                _rows[after].Set("visible", rows > 0); _rests[after].Set("visible", rest > 0);
                _rows[after].Call("SetSize", (float)(Columns * Cell), (float)(rows * Cell)); _rows[after].Call("SetXY", Aside, top);
                _rests[after].Call("SetSize", (float)(rest * Cell), (float)Cell); _rests[after].Call("SetXY", Aside, top + rows * Cell);
            }
        }
    }

    private static RuntimeObject Scenes()
    {
        if (_scenes != null && _scenes.m_CachedPtr != IntPtr.Zero && _sceneRoot != null) return _sceneRoot;
        var texture = _scenes = new Texture2D(2, 2, TextureFormat.RGB24, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
        if (!ImageConversion.LoadImage(texture, Convert.FromBase64String(string.Concat(OptimizationImage.Jpeg)), true)) throw new InvalidOperationException("Optimization scenes unreadable");
        // NTexture(Texture, Texture alphaTexture, float xScale, float yScale), as SmoothShape's pages.
        _sceneRoot = RuntimeObject.New(RuntimeObject.FindClass("FairyGUI", "NTexture"), new RuntimeObject(texture.Pointer), null!, 1f, 1f);
        SmoothShape.Watch(_sceneRoot);
        return _sceneRoot;
    }

    private static bool PlaceOptimizationPicture(string action)
    {
        var at = _pictureArea == null ? -1 : action == PlateRest.Feature ? 0 : action == PanelSort.Feature ? 1 : action == BackgroundFrameLimit.Feature ? 2 : -1;
        var picture = at < 0 ? null : OptimizationPictures[at] ??= new(_pictureArea!, at);
        if (picture != _optimizationPicture)
        {
            _optimizationPicture?.Root.Set("visible", false);
            _optimizationPicture = picture;
            _optimizationPictureAt = Time.unscaledTime;
        }
        if (picture == null) return false;
        picture.Show(Time.unscaledTime - _optimizationPictureAt);
        picture.Root.Set("visible", true);
        return true;
    }

    // Each frame of the open window: the shown picture moves on.
    private static void MoveOptimizationPicture()
    {
        if (_optimizationPicture == null) return;
        try { _optimizationPicture.Show(Time.unscaledTime - _optimizationPictureAt); }
        catch (Exception ex) { DropPictureHelp(ex); }
    }
}
