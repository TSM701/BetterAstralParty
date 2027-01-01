using UnityEngine;

namespace BetterAstralParty;

// Name plates at rest (2026-12-25, for crowded fields; the user had the trials measured: figures in .agents/skills/bap-guide/references/rules/performance.md). FairyGUI
// walks every text and icon of every plate in every frame, about 2 ms of a 5 ms frame with 13 plates, although little in them
// changes. Its cacheAsBitmap skips that walk while a picture stands in for the parts (_paintingInfo.flag 2). Here no picture is made: the
// parts stay on the UI's layer, so Unity goes on drawing their last meshes and a plate looks as it did, and the batching that the game
// turns on for the whole battle UI (BasePanel.Show) goes on numbering them in the drawing order. A plate that is known to have changed is the
// game's again in the same frame, and each resting one is walked again every 0.15 s for whatever else changed (HP, effects). Plates rest
// while they move and while the view zooms too, the monsters' also at the native zoom, where the game lays them out itself (ShowGamePlates;
// both user-approved 2026-12-25, the first after measuring it).
internal static class PlateRest
{
    internal const string Feature = "PlateRest";
    private const int Walk = 0, Skip = 2; // _paintingInfo.flag; 1, which entering sets, asks for a picture.
    private static readonly PlateRestPlan<RuntimeObject> Plan = new();
    private static readonly Dictionary<IntPtr, (RuntimeObject Container, RuntimeObject Info, int Layer, RuntimeObject Guide)> Held = new();
    private static readonly List<PlateRestPlan<RuntimeObject>.Plate> Leaving = new(), Walking = new();
    private static readonly List<RuntimeObject> Walked = new();
    private static readonly Dictionary<IntPtr, (RuntimeObject Font, int Version)> Fonts = new();
    // Everything above the plates, whose alpha they are drawn with, and that alpha in the last frame.
    private static readonly List<RuntimeObject> Above = new();
    private static float _alpha;
    // The monsters' plates that the game lays out itself, and what of their look is known.
    private sealed class GamePlate { internal RuntimeObject Ui = null!; internal (float Alpha, int Info)? Look; }
    private static List<GamePlate> _gamePlates = new();
    private static IntPtr _gameParent;
    private static float _gameScanAt;
    // The frame test's platesNative step.
    internal static bool Off;
    // Plates shown in the last frame and those of them the game's walk skipped (FrameProbe).
    internal static (int Shown, int Skipped) Frame;
    private static int _shown;

    // From both layouts, for every plate they show. changed: a value, an effect or the ATK/DEF row in it did, so the game walks it. A plate
    // that only moves, or is drawn at another zoom, needs no walk: its texts and icons go along with it.
    internal static void Shown(RuntimeObject ui, bool changed)
    {
        if (Compatibility.Allowed(Feature)) Plan.Shown(ui.Pointer, ui, changed, Time.unscaledTime);
        _shown++;
    }

    // After UpdateGuideLine on a plate that moved. The line's place and turn reach the screen at once, but its length is a mesh that
    // FairyGUI builds anew in the walk.
    internal static void GuideMoved(RuntimeObject ui)
    {
        if (!Held.TryGetValue(ui.Pointer, out var held)) return;
        try { if (held.Guide.Field<bool>("_meshDirty")) held.Guide.Result<bool>("UpdateMesh"); }
        catch (Exception ex) { Compatibility.Block(Feature, ex, Clear); }
    }

    // After both layouts and before FairyGUI's own update of the frame.
    internal static void Tick()
    {
        if (!Compatibility.Allowed(Feature)) return;
        try
        {
            foreach (var info in Walked) info.SetField("flag", Skip);
            Walked.Clear();
            ShowGamePlates();
            Plan.End(!Off, FontRebuilt() | Faded(), Time.unscaledTime, Time.unscaledDeltaTime, Leaving, Walking);
            foreach (var plate in Leaving) Release(plate.Ui);
            foreach (var plate in Walking) WalkOnce(plate.Ui);
            Frame = (_shown, Held.Count - Walked.Count);
            _shown = 0;
            if (Held.Count == 0) { Fonts.Clear(); Above.Clear(); }
        }
        catch (Exception ex) { Compatibility.Block(Feature, ex, Clear); }
    }

    // Every plate directly in com_AttrInfos; the mod's own layouts have theirs in a layer. The game moves them, sizes their lines and halves
    // their alpha over a move arrow in the panel's OnUpdate, which FairyGUI calls after it walked the panel. So all of it reaches the screen
    // in the next frame's walk, and here, before that walk, in the same frame.
    private static void ShowGamePlates()
    {
        var logic = PvpSafety.Suspended ? null : RuntimeObject.StaticField(RuntimeObject.FindClass("GameLogic", "GameLogicManager"), "_inst");
        // Not under a full-screen fight, as in the mod's layouts: the game shrinks the panel to nothing and leaves it visible.
        var parent = GameUi.FightOn(logic) && !FightPip.ShowsField ? null : logic?.Get("battle")?.Field("battleInfo")?.Get("ui")?.Field("com_AttrInfos");
        var moved = parent != null && parent.Pointer != _gameParent;
        if (moved) _gameParent = parent!.Pointer;
        if (!GameUi.Visible(parent)) { _gamePlates.Clear(); _gameScanAt = 0; return; }
        if (moved || Time.unscaledTime >= _gameScanAt)
        {
            _gameScanAt = Time.unscaledTime + 0.2f;
            var plates = new List<GamePlate>();
            for (int i = 0, count = parent!.Get<int>("numChildren"); i < count; i++)
                if (parent.Call("GetChildAt", i) is { TypeName: "UICom_AttrInfo" } ui)
                    plates.Add(_gamePlates.Find(plate => plate.Ui.Pointer == ui.Pointer) ?? new GamePlate { Ui = ui });
            _gamePlates = plates;
        }
        foreach (var plate in _gamePlates)
        {
            if (plate.Ui.Get<bool>("isDisposed") || !plate.Ui.Get<bool>("visible") || plate.Ui.Get("parent")?.Pointer != _gameParent) continue;
            var look = (plate.Ui.Get<float>("alpha"), IndicatorDetails.ShowInfo(plate.Ui));
            Shown(plate.Ui, changed: plate.Look != look);
            plate.Look = look;
            GuideMoved(plate.Ui);
        }
    }

    // Its ATK/DEF row was switched by the mod. When a long press ends the game takes the row off and the mod puts it back before Tick, so the
    // look is the last frame's again, but a part that joins a resting plate is on the layer nothing draws until the plate's next walk.
    internal static void Switched(RuntimeObject ui)
    {
        if (_gamePlates.Find(plate => plate.Ui.Pointer == ui.Pointer) is { } plate) plate.Look = null;
    }

    private static void WalkOnce(RuntimeObject ui)
    {
        if (Held.TryGetValue(ui.Pointer, out var held))
        {
            // FairyGUI puts a part that joined the plate meanwhile (a counter badge) on the layer nothing draws.
            held.Container.Call("SetChildrenLayer", held.Layer);
        }
        else Held[ui.Pointer] = held = Hold(ui);
        held.Info.SetField("flag", Walk);
        Walked.Add(held.Info);
    }

    private static (RuntimeObject Container, RuntimeObject Info, int Layer, RuntimeObject Guide) Hold(RuntimeObject ui)
    {
        // Only a batching parent numbers the parts of a plate that is not walked; without one they would keep an old place in the order.
        if (Above.Count == 0)
        {
            // From com_AttrInfos up, not from the mod's layers in it, as either can go while plates of the other rest.
            var parent = ui.Get("parent");
            while (parent != null && parent.Pointer != _gameParent) parent = parent.Get("parent");
            for (; parent != null; parent = parent.Get("parent")) Above.Add(parent);
            if (!Above.Exists(above => above.Get<bool>("fairyBatching"))) throw new InvalidOperationException("A name plate outside the game's UI batching");
            _alpha = Alpha();
        }
        foreach (var name in new[] { "txt_Name", "txt_HP" })
            if (ui.Field(name)?.Get("displayObject")?.Field("_font") is { } font) Fonts.TryAdd(font.Pointer, (font, font.Field<int>("version")));
        var guide = ui.Field("graph_Guide")!.Get("displayObject")!.Get("graphics")!;
        var container = ui.Get("displayObject")!;
        var layer = container.Get<int>("layer");
        // Entering moves the parts to the layer for hidden ones; for this one call that is the layer they are on. FairyGUI's own
        // number goes back, or the 31 it would take, which spares the game its warning about a missing layer name.
        var capture = RuntimeObject.FindClass("FairyGUI", "CaptureCamera");
        var hidden = RuntimeObject.StaticField<int>(capture, "_hiddenLayer");
        RuntimeObject.SetStaticField(capture, "_hiddenLayer", layer);
        try
        {
            container.Set("cacheAsBitmap", true);
            container.Get("paintingGraphics")!.Set("enabled", false);
            var info = container.Field("_paintingInfo")!;
            info.SetField("scale", 0f); // A plate that changes its size asks for a picture again (OnSizeChanged); one of no size is not made.
            return (container, info, layer, guide);
        }
        catch { container.Set("cacheAsBitmap", false); throw; } // Not in Held yet, so Clear would miss it.
        finally { RuntimeObject.SetStaticField(capture, "_hiddenLayer", hidden == -1 ? 31 : hidden); }
    }

    private static void Release(RuntimeObject ui)
    {
        if (Held.Remove(ui.Pointer, out var held) && !ui.Get<bool>("isDisposed")) held.Container.Set("cacheAsBitmap", false);
    }

    // A dynamic font that ran out of room moves its glyphs, and a text that is not walked would show wrong ones.
    private static bool FontRebuilt()
    {
        var rebuilt = false;
        foreach (var (key, (font, version)) in Fonts)
        {
            var now = font.Field<int>("version");
            if (now == version) continue;
            Fonts[key] = (font, now);
            rebuilt = true;
        }
        return rebuilt;
    }

    // A resting plate keeps the alpha of its last walk, so while the battle UI fades each is walked in every frame.
    private static bool Faded()
    {
        if (Above.Count == 0) return false;
        var before = _alpha;
        return (_alpha = Alpha()) != before;
    }

    private static float Alpha()
    {
        var alpha = 1f;
        foreach (var above in Above) alpha *= above.Get<float>("alpha");
        return alpha;
    }

    internal static void Clear()
    {
        Exception? failure = null;
        foreach (var (container, _, _, _) in Held.Values)
            try { if (!container.Get<bool>("isDisposed")) container.Set("cacheAsBitmap", false); } catch (Exception ex) { failure ??= ex; }
        Frame = default; _shown = 0;
        _gamePlates.Clear(); _gameScanAt = 0;
        Held.Clear(); Plan.Clear(); Walked.Clear(); Fonts.Clear(); Above.Clear();
        if (failure != null) throw failure;
    }
}
