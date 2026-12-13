using UnityEngine;

namespace BetterAstralParty;

// April Fools (user-decided 2026-12-12; never mentioned in release notes, changelogs or README). On the Windows local date of
// April 1 the settings window's title and footer name the mod WorseAstralParty, the home Mod Settings button is a drawing as if
// made in MS Paint, the button hops away from the pointer three times the first time it reaches it in a run and then comes back
// to take the click, and the settings window's title, help box and search row are drawn in Paint, the help box with a doodle
// under its default text. Only mod-owned looks change. The home
// menu and the settings window are built again whenever it turns on or off (ModUi), so turning off is the ordinary build.
// Drafts in artifacts/cc/april-fools-drafts. Development builds: Ctrl+Shift+F7 while the home shows turns it on or off on any
// date, and each turn on lets the button hop again.
internal static class AprilFools
{
    internal const string Feature = "AprilFools";
    private static readonly bool DevelopmentBuild = Plugin.Version.Contains("-dev.", StringComparison.Ordinal);
    private static bool _preview, _today, _dodged;
    private static float _checkAt = float.NegativeInfinity;
    // One texture per picture for the session, never destroyed: the views built on them come and go.
    private static readonly Dictionary<string, RuntimeObject> Pictures = new();

    internal static bool Active { get; private set; }
    internal static string Name => Active ? "WorseAstralParty" : "BetterAstralParty";

    internal static void Tick()
    {
        try
        {
            if (DevelopmentBuild && GameUi.HomeAvailable && Input.GetKeyDown(KeyCode.F7)
                && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
                && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)))
            {
                _preview = !_preview;
                if (_preview) _dodged = false;
            }
            if (Time.unscaledTime >= _checkAt)
            {
                _checkAt = Time.unscaledTime + 1f;
                _today = AprilFoolsPlan.IsDay(DateTime.Now);
            }
            var active = (_preview || _today) && Compatibility.Allowed(Feature);
            if (active == Active) return;
            Active = active;
            if (!active) EndDodge("off");
            Plugin.Diagnostics.State("aprilFools", active ? _preview ? "on; by=preview" : "on" : "off");
        }
        catch (Exception ex) { Fail(ex); }
    }

    // A failure turns it off for the session; ModUi builds the home menu and the settings window again without it.
    private static void Fail(Exception error) => Compatibility.Block(Feature, error, () => EndDodge("failed"));

    private static RuntimeObject Picture(string name, string[] png)
    {
        if (Pictures.TryGetValue(name, out var picture)) return picture;
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        if (!ImageConversion.LoadImage(texture, Convert.FromBase64String(string.Concat(png)), true)) throw new InvalidOperationException("April Fools picture unreadable");
        texture.filterMode = FilterMode.Point; // Paint's hard pixels.
        texture.wrapMode = TextureWrapMode.Clamp;
        // NTexture(Texture, Texture alphaTexture, float xScale, float yScale), as HomePortrait builds its own.
        picture = RuntimeObject.New(RuntimeObject.FindClass("FairyGUI", "NTexture"), new RuntimeObject(texture.Pointer), null!, 1f, 1f);
        SmoothShape.Watch(picture);
        Pictures[name] = picture;
        return picture;
    }

    // The home button's drawing in place of the portrait, its title drawn in; false when the portrait should show.
    internal static bool DrawHome(RuntimeObject art)
    {
        if (!Active) return false;
        try
        {
            HomePortrait.BuildDrawn(art, ModText.Korean ? Picture("HomeKo", AprilFoolsImage.HomeKo) : Picture("HomeEn", AprilFoolsImage.HomeEn), AprilFoolsImage.HomeHat);
            return true;
        }
        catch (Exception ex) { Fail(ex); return false; }
    }

    // The help box's doodle, low in the box under the default text's two lines; ModUi shows it with that text only.
    internal static RuntimeObject? HelpDoodle(RuntimeObject helpArea, float areaWidth, float areaHeight)
    {
        if (!Active) return null;
        try
        {
            var korean = ModText.Korean;
            float width = korean ? AprilFoolsImage.HelpKoWidth : AprilFoolsImage.HelpEnWidth, height = korean ? AprilFoolsImage.HelpKoHeight : AprilFoolsImage.HelpEnHeight;
            return Image(helpArea, korean ? Picture("HelpKo", AprilFoolsImage.HelpKo) : Picture("HelpEn", AprilFoolsImage.HelpEn),
                (areaWidth - width) / 2, areaHeight - height - 20f, width, height);
        }
        catch (Exception ex) { Fail(ex); return null; }
    }

    // A settings box drawn in Paint (help box, search row) in place of its smooth shape; false when the shape should show.
    internal static bool DrawBox(RuntimeObject parent, string name, string[] png, float width, float height)
    {
        if (!Active) return false;
        try
        {
            Image(parent, Picture(name, png), 0f, 0f, width, height);
            return true;
        }
        catch (Exception ex) { Fail(ex); return false; }
    }

    // The settings window's title typed in Paint, centred where the native title is, which hides.
    internal static void DrawTitle(RuntimeObject frame, RuntimeObject heading)
    {
        if (!Active) return;
        try
        {
            var korean = ModText.Korean;
            float width = korean ? AprilFoolsImage.TitleKoWidth : AprilFoolsImage.TitleEnWidth, height = korean ? AprilFoolsImage.TitleKoHeight : AprilFoolsImage.TitleEnHeight;
            float x = heading.Get<float>("x") + heading.Get<float>("width") / 2, y = heading.Get<float>("y") + heading.Get<float>("height") / 2;
            Image(frame, korean ? Picture("TitleKo", AprilFoolsImage.TitleKo) : Picture("TitleEn", AprilFoolsImage.TitleEn), x - width / 2, y - height / 2, width, height);
            heading.Set("visible", false);
        }
        catch (Exception ex) { Fail(ex); }
    }

    private static RuntimeObject Image(RuntimeObject parent, RuntimeObject picture, float x, float y, float width, float height)
    {
        var image = RuntimeObject.New(RuntimeObject.FindClass("FairyGUI", "GImage"));
        image.Set("touchable", false);
        parent.Call("AddChild", image);
        image.Set("texture", picture);
        image.Call("SetSize", width, height);
        image.Call("SetXY", x, y);
        return image;
    }

    private static float _dodgeAt = -1f, _turn;
    private static int _stage;
    private static (float X, float Y)[] _hops = Array.Empty<(float, float)>();
    private static AprilFoolsPlan.Room _room;
    private static (float Width, float Height, float Edge) _area;
    private static RuntimeObject? _menu, _button, _bubble;

    // The home button's hops, once a run: the offset to add to its place, and whether they run (the button takes no clicks
    // meanwhile). They start when the pointer reaches the drawn plate or hat of the button on the home with nothing over it,
    // its entrance motion included, since the button takes clicks from its first frame (a click 0.38 s after a return home
    // opened the settings, 2026-12-12), and go on each time the pointer reaches the landed button (AprilFoolsPlan.Next);
    // `free` is false while the game's background-adjust mode, the update capsule or the toast shows.
    internal static (float X, float Y, bool Running) Dodge(RuntimeObject home, RuntimeObject menu, RuntimeObject button, RuntimeObject plate,
        float x, float y, float hat, float bottomBar, float edge, bool free)
    {
        try
        {
            if (_dodgeAt < 0f)
            {
                if (!Active || _dodged || !free || !menu.Get<bool>("touchable")
                    || !(HomeMenuPlacement.OnPlate(plate) || HomePortrait.OnHat()) || !GameUi.PointerPath().Any(item => item.Pointer == menu.Pointer)
                    || !GameUi.NotificationHome().QuitIdle) return default;
                float scale = menu.Get<float>("scaleX");
                _area = (home.Get<float>("width"), home.Get<float>("height") - bottomBar, edge);
                float width = menu.Get<float>("width") * scale, height = menu.Get<float>("height") * scale;
                _hops = AprilFoolsPlan.Hops(x, y, width, height, hat * scale, _area.Width, _area.Height, edge);
                _room = AprilFoolsPlan.Bounds(x, y, width, height, hat * scale, _area.Width, _area.Height, edge);
                _menu = menu; _button = button; _turn = button.Get<float>("rotation");
                _dodgeAt = Time.unscaledTime;
                _stage = 1;
                Plugin.Diagnostics.State("aprilFools.dodge", "hop 1");
            }
            if (!free || menu.Pointer != _menu?.Pointer) { EndDodge(free ? "rebuilt" : "busy"); return default; }
            var t = Time.unscaledTime - _dodgeAt;
            // Geometry only: the button takes no clicks while it runs, so the pointer path no longer holds it.
            var pointed = _stage < AprilFoolsPlan.Word && t >= AprilFoolsPlan.Hop + AprilFoolsPlan.Settle && (HomeMenuPlacement.OnPlate(plate) || HomePortrait.OnHat());
            var next = AprilFoolsPlan.Next(_stage, t, pointed);
            if (next != _stage)
            {
                _stage = next; _dodgeAt = Time.unscaledTime; t = 0f;
                if (next < AprilFoolsPlan.Glide) Plugin.Diagnostics.State("aprilFools.dodge", next == AprilFoolsPlan.Word ? pointed ? "word by=pointer" : "word by=wait" : "hop " + next);
            }
            var pose = AprilFoolsPlan.At(_stage, t, _hops, _room);
            if (pose.Done) { EndDodge("done"); return default; }
            button.Set("rotation", _turn + pose.Turn);
            Bubble(menu, pose, x + pose.X, y + pose.Y);
            return (pose.X, pose.Y, true);
        }
        catch (Exception ex) { Fail(ex); return default; }
    }

    // A cream capsule with a black ring over the button's hat, like the draft's, kept on screen (AprilFoolsPlan.BubbleAt).
    private static void Bubble(RuntimeObject menu, AprilFoolsPlan.Pose pose, float menuX, float menuY)
    {
        if (pose.Bubble <= 0f) { _bubble?.Set("visible", false); return; }
        if (_bubble == null || _bubble.Get<bool>("isDisposed"))
        {
            const float height = 54f;
            var bubble = _bubble = NativeUi.Component(menu, 300f, height);
            bubble.Set("touchable", false);
            var label = NoteUi.Text(bubble, ModText.Text("만우절!"), 0f, 0.5f - NoteUi.CentreLift * 30, 300f, height, 30, Color.black, 1);
            var width = Math.Min(300f, label.Get<float>("textWidth") + 48f);
            bubble.Call("SetSize", width, height);
            label.Call("SetSize", width, height);
            SmoothShape.Create(bubble, 0f, 0f, width, height, NoteUi.Cream, height / 2, height / 2, height / 2, height / 2, 3f, Color.black);
            bubble.Call("SetChildIndex", label, bubble.Get<int>("numChildren") - 1);
            bubble.Call("SetPivot", 0.5f, 0.5f, true);
        }
        var (bx, by) = AprilFoolsPlan.BubbleAt(menuX, menuY, menu.Get<float>("scaleX"), menu.Get<float>("width"), _bubble.Get<float>("width"),
            _bubble.Get<float>("height"), _area.Width, _area.Height, _area.Edge);
        _bubble.Call("SetXY", bx, by);
        _bubble.Set("visible", true);
        _bubble.Set("alpha", pose.Bubble);
        _bubble.Call("SetScale", pose.Pop, pose.Pop);
    }

    // Ends a run: the button's own turn back and the bubble gone. Only a run that reached the word uses up the session's once;
    // one cut off before it (the home left mid-run) starts again from the first hop (user-reported 2026-12-12).
    internal static void EndDodge(string why)
    {
        if (_dodgeAt < 0f) return;
        _dodgeAt = -1f;
        if (_stage >= AprilFoolsPlan.Word) _dodged = true;
        var button = _button; var bubble = _bubble;
        _menu = _button = _bubble = null;
        Plugin.Diagnostics.State("aprilFools.dodge", why);
        try
        {
            try { if (button != null && !button.Get<bool>("isDisposed")) button.Set("rotation", _turn); }
            finally { if (bubble != null && !bubble.Get<bool>("isDisposed")) bubble.Call("Dispose"); }
        }
        catch (Exception ex) { Plugin.Diagnostics.Error("AprilFools.dodge", ex); } // A rebuilt home menu has new ones anyway.
    }
}
