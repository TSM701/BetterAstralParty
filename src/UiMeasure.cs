using System.Text.Json;
using System.Text.Json.Serialization;
using UnityEngine;

namespace BetterAstralParty;

// Development builds only (user-requested 2026-12-13, so UI drafts start from the game's own numbers instead of a capture
// measured by eye): every left click on the game's UI appends one JSON line to a session file in
// %LOCALAPPDATA%\BetterAstralParty\UiMeasure (clicks-<start>.jsonl, the newest 10 sessions kept, 8 MB each at most): the
// object under the pointer, its ancestors and, since hit tests return touchable objects only, the descendants whose screen
// rect holds the pointer, each with its type, name, resource URL, screen rect, size, scale, pivot, rotation and alpha, and
// for text fields the text format and the text's length (never the text: player names). Ctrl+Shift+F12 turns a measure mode
// on and off; while it is on, each recorded click also saves a screenshot of that frame (click-<time>.png, the newest 30
// kept). A failure turns the tool off for the session with one log line and never reaches the mod's other features. The
// diagnostics collector does not take this folder.
internal static class UiMeasure
{
    private static readonly bool DevelopmentBuild = Plugin.Version.Contains("-dev.", StringComparison.Ordinal);
    private const int ShotsKept = 30, SessionsKept = 10, MaxItems = 120, MaxDepth = 6, MaxUnder = 40;
    private const long MaxFileBytes = 8L << 20;
    private const float NoteWidth = 700f, NoteHeight = 44f, NoteTop = 92f, NoteSeconds = 2f;
    private static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BetterAstralParty", "UiMeasure");
    private static readonly JsonSerializerOptions Json = new() { NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals };
    private static string? _file, _pendingShot;
    private static bool _off, _shots, _full;
    private static int _clicks, _pendingFrame;
    private static RuntimeObject? _note;
    private static float _noteUntil = -1f;

    internal static void Tick()
    {
        if (!DevelopmentBuild || _off) return;
        try
        {
            if (_noteUntil >= 0f && Time.unscaledTime >= _noteUntil) HideNote();
            if (_pendingShot != null && Time.frameCount > _pendingFrame + 2) CheckShot();
            if (Input.GetKeyDown(KeyCode.F12) && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
                && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)))
            {
                _shots = !_shots;
                Plugin.Diagnostics.Write("uiMeasure mode " + (_shots ? "on" : "off") + " folder=%LOCALAPPDATA%\\BetterAstralParty\\UiMeasure");
                ShowNote(ModText.UiMeasureMode(_shots));
            }
            if (Input.GetMouseButtonDown(0) && !_full) Record();
        }
        catch (Exception ex)
        {
            _off = true;
            Plugin.Diagnostics.Write("uiMeasure off: " + ex.GetType().Name + ": " + ex.Message);
            try { HideNote(); } catch { }
        }
    }

    // PvP and cleanup: the capsule goes and measure mode ends; the numbers file stays for the session.
    internal static void Clear()
    {
        HideNote();
        _shots = false;
    }

    private static void Record()
    {
        // The shared hit path of this frame; refresh or hitTest would rebuild it under the other readers.
        var path = GameUi.PointerPath().ToArray();
        if (path.Length == 0) { Plugin.Diagnostics.Write("uiMeasure miss: no UI under the pointer"); return; }
        var mouse = Input.mousePosition;
        float px = mouse.x, py = Screen.height - mouse.y;
        var items = new List<Dictionary<string, object?>>();
        for (var i = 0; i < path.Length && items.Count < MaxItems; i++) items.Add(Describe(path[i], i == 0 ? "hit" : "parent", i));
        var under = 0;
        Under(path[0], px, py, 1, items, ref under);
        var root = GameUi.Root;
        string? shot = null;
        if (_shots) shot = Shoot();
        var line = JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["time"] = DateTimeOffset.Now.ToString("O"),
            ["click"] = ++_clicks,
            ["screen"] = new[] { Screen.width, Screen.height },
            ["root"] = root == null ? null : new[] { R(root.Get<float>("width")), R(root.Get<float>("height")) },
            ["pointer"] = new[] { R(px), R(py) },
            ["shot"] = shot,
            ["items"] = items,
        }, Json);
        Directory.CreateDirectory(Folder);
        if (_file == null)
        {
            Prune("clicks-*.jsonl", SessionsKept - 1);
            _file = Path.Combine(Folder, "clicks-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".jsonl");
        }
        File.AppendAllText(_file, line + "\n");
        Plugin.Diagnostics.Write($"uiMeasure click={_clicks} items={items.Count} under={under} top={path[0].TypeName} file={Path.GetFileName(_file)}" + (shot == null ? "" : " shot=" + shot));
        if (new FileInfo(_file).Length >= MaxFileBytes) { _full = true; Plugin.Diagnostics.Write("uiMeasure full: " + Path.GetFileName(_file) + " reached 8 MB; clicks are no longer recorded this session"); }
    }

    // Labels and images under the pointer that the touchable hit test passed over, by screen rect, depth first.
    private static void Under(RuntimeObject parent, float px, float py, int depth, List<Dictionary<string, object?>> items, ref int under)
    {
        if (parent.Get("asCom") == null) return;
        for (int i = 0, count = parent.Get<int>("numChildren"); i < count && under < MaxUnder && items.Count < MaxItems; i++)
        {
            var child = parent.Call("GetChildAt", i);
            if (child == null || child.Get<bool>("isDisposed") || !child.Get<bool>("onStage") || !child.Get<bool>("internalVisible")) continue;
            (float Left, float Top, float Right, float Bottom) box;
            try { box = Bounds(child); }
            catch (Exception) { continue; } // An object without a usable rect is not under the pointer.
            if (px < box.Left || px > box.Right || py < box.Top || py > box.Bottom) continue;
            items.Add(Describe(child, "under", depth));
            under++;
            if (depth < MaxDepth) Under(child, px, py, depth + 1, items, ref under);
        }
    }

    // A member this game's FairyGUI lacks or a getter that throws marks that item only ("error"), so one odd object never turns
    // the tool off.
    private static Dictionary<string, object?> Describe(RuntimeObject item, string role, int depth)
    {
        var row = new Dictionary<string, object?> { ["role"] = role, ["depth"] = depth, ["type"] = item.TypeName };
        try { Fill(item, row); }
        catch (Exception ex) { row["error"] = ex.GetType().Name + ": " + ex.Message; }
        return row;
    }

    private static void Fill(RuntimeObject item, Dictionary<string, object?> row)
    {
        var (left, top, right, bottom) = Bounds(item);
        foreach (var (key, value) in new Dictionary<string, object?>
        {
            ["name"] = item.Field("name")?.String(),
            ["url"] = item.Get("resourceURL")?.String(),
            ["screen"] = new[] { R(left), R(top), R(right - left), R(bottom - top) },
            ["local"] = new[] { R(item.Get<float>("x")), R(item.Get<float>("y")), R(item.Get<float>("width")), R(item.Get<float>("height")) },
            ["scale"] = new[] { R(item.Get<float>("scaleX")), R(item.Get<float>("scaleY")) },
            ["pivot"] = new[] { R(item.Get<float>("pivotX")), R(item.Get<float>("pivotY")) },
            ["rotation"] = R(item.Get<float>("rotation")),
            ["alpha"] = R(item.Get<float>("alpha")),
        }) row[key] = value;
        // A loader's url may be a remote address (a player's avatar) that identifies a player as the text would.
        if (item.HasGetter("url")) row["loader"] = item.Get("url")?.String() is { } url ? url.StartsWith("ui://", StringComparison.Ordinal) ? url : "external" : null;
        if (item.HasGetter("textFormat") && item.Get("textFormat") is { } format)
        {
            row["font"] = format.Field("font")?.String();
            row["size"] = format.Field<int>("size");
            row["color"] = Hex(format.Field<Color>("color"));
            row["bold"] = format.Field<bool>("bold");
            row["letterSpacing"] = format.Field<int>("letterSpacing");
            row["lineSpacing"] = format.Field<int>("lineSpacing");
            row["outline"] = R(format.Field<float>("outline"));
            row["outlineColor"] = Hex(format.Field<Color>("outlineColor"));
            var shadow = format.Field<Vector2>("shadowOffset");
            row["shadowOffset"] = new[] { R(shadow.x), R(shadow.y) };
            row["shadowColor"] = Hex(format.Field<Color>("shadowColor"));
            row["align"] = item.Get<int>("align");
            row["verticalAlign"] = item.Get<int>("verticalAlign");
            row["autoSize"] = item.Get<int>("autoSize");
            row["singleLine"] = item.Get<bool>("singleLine");
            row["textLength"] = item.Get("text")?.String()?.Length;
        }
    }

    // The screen rect (top-left origin, as the hit test's pointer) of the object's four corners, rotation included.
    private static (float Left, float Top, float Right, float Bottom) Bounds(RuntimeObject item)
    {
        float width = item.Get<float>("width"), height = item.Get<float>("height");
        float left = float.MaxValue, top = float.MaxValue, right = float.MinValue, bottom = float.MinValue;
        foreach (var (x, y) in new[] { (0f, 0f), (width, 0f), (0f, height), (width, height) })
        {
            var point = item.Result<Vector2, Vector2>("LocalToGlobal", UnityMath.V2(x, y));
            left = Math.Min(left, point.x); right = Math.Max(right, point.x);
            top = Math.Min(top, point.y); bottom = Math.Max(bottom, point.y);
        }
        return (left, top, right, bottom);
    }

    // ScreenCapture writes the file at the end of this frame; a later tick reports whether it arrived.
    private static string? Shoot()
    {
        HideNote();
        Directory.CreateDirectory(Folder);
        Prune("click-*.png", ShotsKept - 1);
        var name = "click-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".png";
        try { RuntimeObject.StaticCall(RuntimeObject.FindClass("UnityEngine", "ScreenCapture"), "CaptureScreenshot", Path.Combine(Folder, name)); }
        catch (Exception ex)
        {
            _shots = false;
            Plugin.Diagnostics.Write("uiMeasure shot unavailable: " + ex.GetType().Name + ": " + ex.Message + "; numbers only from now");
            return null;
        }
        _pendingShot = name;
        _pendingFrame = Time.frameCount;
        return name;
    }

    private static void CheckShot()
    {
        var path = Path.Combine(Folder, _pendingShot!);
        Plugin.Diagnostics.Write(File.Exists(path) ? $"uiMeasure shot saved {_pendingShot} bytes={new FileInfo(path).Length}" : "uiMeasure shot missing " + _pendingShot);
        _pendingShot = null;
    }

    // Only the files this tool names in its own folder; the names sort by time.
    private static void Prune(string pattern, int keep)
    {
        foreach (var old in Directory.GetFiles(Folder, pattern).OrderByDescending(path => Path.GetFileName(path), StringComparer.Ordinal).Skip(keep))
            try { File.Delete(old); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
    }

    private static void ShowNote(string text)
    {
        HideNote();
        var root = GameUi.Root;
        if (root == null) return;
        var box = _note = NativeUi.Component(root, NoteWidth, NoteHeight);
        box.Set("touchable", false);
        _ = new NativeUi.Surface(box, NoteWidth, NoteHeight, fixedOpacity: true);
        var label = NativeUi.Label(box, text, 0, 0, NoteWidth, NoteHeight, 22, dark: true);
        label.Set("verticalAlign", 1);
        box.Call("SetXY", (root.Get<float>("width") - NoteWidth) / 2f, NoteTop);
        _noteUntil = Time.unscaledTime + NoteSeconds;
    }

    private static void HideNote()
    {
        GameUi.Dispose(_note);
        _note = null;
        _noteUntil = -1f;
    }

    private static float R(float value) => MathF.Round(value, 1);
    private static string Hex(Color c) => "#" + string.Concat(new[] { c.r, c.g, c.b, c.a }.Select(v => ((int)MathF.Round(Math.Clamp(v, 0f, 1f) * 255f)).ToString("X2")));
}
