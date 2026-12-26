using System.Text.RegularExpressions;

namespace BetterAstralParty;

// Development builds only (user-approved 2026-12-25, to see where the rest of the game's UI walk goes before anything more is put to rest):
// what FairyGUI's walk visits in a frame, counted as Container.Update goes, by part of the UI. The frame test logs it once, after its first
// step. It takes several ms, so it runs between two steps, never in a measured frame.
internal static class UiCensus
{
    private const int Depth = 6, Least = 8;
    // The game's own part names; anything else goes by its type, since a name set at run time could be a player's.
    private static readonly Regex DesignName = new("^(com|btn|list|loader|graph|txt|img|group)_[A-Za-z0-9_]+$");
    private static IntPtr _container;
    private static int _plates, _drawn, _away;

    private sealed class Part
    {
        internal int Objects, Times;
        internal readonly Dictionary<string, Part> Parts = new();
    }

    internal static string Read()
    {
        try
        {
            _container = RuntimeObject.FindClass("FairyGUI", "Container");
            _plates = _drawn = _away = 0;
            var all = new Part();
            var objects = Visit(RuntimeObject.StaticCall(RuntimeObject.FindClass("FairyGUI", "Stage"), "get_inst")!, all, IntPtr.Zero).Objects;
            return $"objects={objects}; state_plates={_plates}; with_content={_drawn}; off_screen={_away}; {Text(all, 0)}";
        }
        catch (Exception ex) { return "failed " + ex.GetType().Name + ": " + ex.Message; }
    }

    // The objects under and with this one that the walk visits, and how many of them have a picture to draw.
    private static (int Objects, int Pictures) Visit(RuntimeObject display, Part above, IntPtr aboveOwner)
    {
        var owner = display.Field("gOwner");
        var part = above;
        if (owner != null && owner.Pointer != aboveOwner)
        {
            var label = Label(owner);
            if (!above.Parts.TryGetValue(label, out part!)) above.Parts[label] = part = new Part();
            part.Times++;
        }
        int objects = 1, pictures = display.Get("graphics")?.Get("texture") != null ? 1 : 0;
        // A plate at rest is visited itself, its parts are not (PlateRest; the test of Container.Update).
        if (RuntimeObject.Is(display.Pointer, _container)
            && !(display.Get<bool>("paintingMode") && display.Get<bool>("cacheAsBitmap") && display.Field("_paintingInfo")?.Field<int>("flag") == 2))
            for (int i = 0, count = display.Get<int>("numChildren"); i < count; i++)
            {
                var child = display.Call("GetChildAt", i)!;
                if (!child.Get<bool>("visible")) continue;
                var under = Visit(child, part, owner?.Pointer ?? aboveOwner);
                objects += under.Objects; pictures += under.Pictures;
            }
        if (part == above) return (objects, pictures);
        part.Objects += objects;
        if (owner!.TypeName == "UICom_PlayerAttrInfo") StatePlate(owner, pictures);
        return (objects, pictures);
    }

    internal static string Label(RuntimeObject owner)
    {
        var name = owner.Field("name")?.String() ?? "";
        return owner.TypeName.StartsWith("UI", StringComparison.Ordinal) || !DesignName.IsMatch(name) ? owner.TypeName : name;
    }

    private static void StatePlate(RuntimeObject plate, int pictures)
    {
        _plates++;
        if (pictures > 0) _drawn++;
        // Its content stands up to a few hundred units over its point, so only a point well outside counts.
        var at = plate.Result<UnityEngine.Vector2, UnityEngine.Vector2>("LocalToRoot", UnityEngine.Vector2.zero, GameUi.Root);
        float width = GameUi.Root!.Get<float>("width"), height = GameUi.Root.Get<float>("height");
        if (at.x < -200 || at.x > width + 200 || at.y < -100 || at.y > height + 400) _away++;
    }

    private static string Text(Part part, int depth) => string.Join(", ", part.Parts.Where(entry => entry.Value.Objects >= Least)
        .OrderByDescending(entry => entry.Value.Objects).Select(entry =>
        {
            var under = depth + 1 < Depth ? Text(entry.Value, depth + 1) : "";
            return entry.Key + (entry.Value.Times > 1 ? " x" + entry.Value.Times : "") + "=" + entry.Value.Objects + (under.Length == 0 ? "" : "(" + under + ")");
        }));
}
