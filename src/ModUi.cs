using BetterAstralParty.Observability;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BetterAstralParty;

// Native FairyGUI controls: their original hover/down gears work without Unity UI patches.
internal static partial class ModUi
{
    private static readonly Dictionary<IntPtr, (RuntimeObject Button, string Action)> Controls = new();
    private static readonly Dictionary<string, RuntimeObject> Labels = new();
    private static readonly Dictionary<string, RuntimeObject> ToggleBackgrounds = new();
    private static readonly List<(RuntimeObject View, RuntimeObject Title, RuntimeObject Band, bool General)> SectionHeaders = new();
    private static RuntimeObject? _modal, _sheet, _backdrop;
    private static RuntimeObject? _settingsView, _settingsContent, _settingsScroll;
    private static RuntimeObject? _scrollTrack, _scrollThumb;
    // Native slider from the game's Setting package, loaded on demand like the Hero package.
    // Native GSliders by setting and their gray "unavailable" switches.
    private static readonly Dictionary<string, RuntimeObject> Sliders = new(), SliderBlocked = new();
    // Transparent hover areas over whole slider rows, by setting.
    private static readonly Dictionary<string, RuntimeObject> SliderAreas = new();
    // Keep the native hit boxes and titles fixed while the mod-owned surfaces animate.
    private sealed class SettingRow
    {
        internal RuntimeObject Button = null!, Background = null!, Value = null!;
        internal RuntimeObject? Fill, Divider, Track, Knob, Mark, Dots, Rim, Ring, LineHover;
        internal UpdateParts? Update;
        internal Color Base, LineColor;
        internal Color? NameInk, WordInk; // The labels' own colours, read before the first look that changes them.
        internal float Line;
        internal bool Top, GitHub, MarkWhole, Visible, On, Locked, Closed;
        internal RowLook Look;
        internal (bool Switch, bool Capsule, bool Line, RowLook Look, string? Words)? Layout; // null until the first refresh lays out the row.
        internal float KnobX, KnobTravel, ClickAt = -1;
        internal MenuLayout.Motion Hover, Dim, Slide, Press;
        internal (float Hot, float Dim, float Knob, float Press, float Ring)? Painted;
        internal bool Switch => Layout?.Switch == true;
    }
    private static readonly Dictionary<IntPtr, SettingRow> SettingRows = new();
    // Round buttons inside rows (MenuLayout.InlineButtons): the button, its fill and its action.
    private static readonly Dictionary<IntPtr, (RuntimeObject Button, RuntimeObject Fill, string Action)> Inline = new();
    private const float InlineSize = 30, InlineGap = 12;
    // Draft B: a top row's fill shows its state (pale yellow ON, warm gray OFF); option rows stay cream.
    private static readonly Color RowOn = new(1f, 200/255f, 10/255f), ChildOn = new(1f, 217/255f, 92/255f), ChildOff = new(211/255f, 208/255f, 198/255f),
        RowCream = new(1f, 253/255f, 246/255f), ChipLine = new(216/255f, 192/255f, 149/255f), Divider = new(234/255f, 217/255f, 180/255f),
        TopOn = new(1f, 232/255f, 150/255f), TopOff = new(236/255f, 232/255f, 222/255f), ChoiceHover = new(1f, 0.973f, 0.871f), LineText = new(0.431f, 0.408f, 0.361f),
        TopEdge = new(73/255f, 56/255f, 36/255f), ChildEdge = new(216/255f, 196/255f, 155/255f), TabInk = new(61/255f, 48/255f, 35/255f),
        RowHover = new(1f, 237/255f, 176/255f);
    private static IntPtr _dragSlider;
    private static float _dragX;
    private static double _dragStart;
    private static readonly List<(RuntimeObject[] Parts, string Parent)> Trays = new();
    private static (float Height, float Y, bool Visible)? _scrollMarker;
    // Category dots on the scroll track; hovering the track shows every category's bubble beside it, and the bubbles stay
    // while the pointer is anywhere across their span. A still press on a dot or bubble jumps there; a press that moves
    // on the track drags the thumb as usual.
    private static readonly List<(int Section, RuntimeObject Dot)> Ticks = new();
    private static readonly List<(int Section, float Y)> TickPositions = new();
    private static readonly List<CategoryBubble> Bubbles = new();
    private static (float View, float Content, bool General, bool Visible, int Search)? _tickLayout;
    private static int _tickCurrent = -1, _tickHot = -1, _pressTick = -1;
    private static float _pressY, _flashAt = -1, _bubblesHideAt = -1, _bubblesShownAt;
    private static bool _scrollPending, _pressMoved, _pressOnTrack, _bubblesShown;
    private static RuntimeObject? _flashBand, _trackHit;
    private static readonly Color TickDark = new(0.17f, 0.17f, 0.16f, 1f), TickCurrent = new(0.88f, 0.29f, 0.29f, 1f),
        TickRing = new(1f, 0.985f, 0.95f, 1f), BandFill = new(0.45f, 0.33f, 0.18f, 0.16f), BandFlash = new(1f, 0.76f, 0.05f, 0.75f),
        BubblePlain = new(1f, 0.985f, 0.95f, 1f), BubbleCurrent = new(1f, 0.906f, 0.627f, 1f), BubbleHot = new(1f, 0.76f, 0.05f, 1f);

    // A cream bubble whose tail reads as part of it: the body is a rounded rect with a flat side, the tail square sits
    // behind it centred on that side, and a borderless patch in the body colour opens the body's outline where they meet.
    // Right bubbles point left at the track; left bubbles (crowded runs alternate) point right. Fill applies to all parts.
    private sealed class CategoryBubble
    {
        private const float TailX = 8, Tail = 10, Radius = 7, Line = 3, Opening = 6, Slide = 10;
        internal readonly int Section;
        internal readonly RuntimeObject Root;
        private readonly RuntimeObject _tail, _body, _patch, _text;
        private Color _fill = new(-1, 0, 0, 0);
        private float _alpha, _slide, _y;
        private bool _left;
        private (float Alpha, float Slide, bool Shown)? _drawn;
        internal float Width { get; private set; }
        internal float X { get; private set; }

        internal CategoryBubble(RuntimeObject parent, int section)
        {
            Section = section;
            Root = NativeUi.Component(parent, 120, MenuLayout.BubbleHeight);
            // Opaque while shown: a bubble over the list takes the press, so neither a switch nor the list's own drag gets it.
            Root.Set("opaque", true); Root.Set("touchable", false); Root.Set("visible", false);
            _tail = Graph(Root, Tail, Tail, Line, -1);
            _tail.Call("SetPivot", 0.5f, 0.5f, true);
            _tail.Set("rotation", 45f);
            _body = Graph(Root, 100, MenuLayout.BubbleHeight, Line, Radius);
            _patch = Graph(Root, Line + 1, Opening, 0f, -1);
            // A wide single line measures the whole title; a narrow label would wrap and report only its first glyph.
            _text = NativeUi.Label(Root, "", 0, 0, 320, MenuLayout.BubbleHeight, 16, dark: true);
            _text.Set("singleLine", true); _text.Set("verticalAlign", 1);
        }

        // A negative radius is a plain rectangle.
        private static RuntimeObject Graph(RuntimeObject parent, float width, float height, float line, float radius)
        {
            var r = Math.Max(radius, 0f);
            return SmoothShape.Create(parent, 0f, 0f, width, height, BubblePlain, r, r, r, r, line);
        }

        // Sets the title and side, then places the bubble's flat side 4 from the track (x is the track edge it faces).
        internal void Place(string text, float edge, float centreY, bool left)
        {
            _text.Set("text", text);
            Width = TailX + 24 + _text.Get<float>("textWidth");
            var body = Width - TailX;
            var joint = left ? body : TailX;
            _body.Call("SetSize", body, MenuLayout.BubbleHeight);
            _body.Call("SetXY", left ? 0f : TailX, 0f);
            _tail.Call("SetXY", joint, MenuLayout.BubbleHeight / 2);
            _patch.Call("SetXY", left ? joint - Line : joint - 1, (MenuLayout.BubbleHeight - Opening) / 2);
            _text.Call("SetXY", left ? 12f : TailX + 12, 0f);
            _text.Call("SetSize", body - 24, MenuLayout.BubbleHeight);
            Root.Call("SetSize", Width, MenuLayout.BubbleHeight);
            X = left ? edge - 4 - Width : edge + 4;
            _y = MathF.Round(centreY - MenuLayout.BubbleHeight / 2);
            _left = left;
            _drawn = null;
        }

        internal void Hide() { _alpha = _slide = 0; _drawn = null; Root.Set("visible", false); Root.Set("touchable", false); }

        // Fades in while sliding out from the track after its row's stagger delay; fades out in place.
        internal void Animate(bool shown, float delay, float dt)
        {
            if (!shown) { _alpha = Math.Max(0, _alpha - dt / 0.14f); if (_alpha <= 0) _slide = 0; }
            else if (delay <= 0) { _alpha = Math.Min(1, _alpha + dt / 0.14f); _slide = Math.Min(1, _slide + dt / 0.18f); }
            if (_drawn == (_alpha, _slide, shown)) return;
            _drawn = (_alpha, _slide, shown);
            Root.Set("visible", _alpha > 0);
            Root.Set("touchable", shown && _alpha > 0);
            if (_alpha <= 0) return;
            Root.Set("alpha", _alpha);
            var rest = (1 - _slide) * (1 - _slide) * (1 - _slide);
            Root.Call("SetXY", X + (_left ? Slide : -Slide) * rest, _y);
        }

        internal void SetFill(Color fill)
        {
            if (_fill == fill) return;
            _fill = fill;
            foreach (var graph in new[] { _tail, _body, _patch }) SmoothShape.Fill(graph, fill);
        }
    }

    private static float _scrollPosition;
    private static string? _helpAction;
    private static string? _helpOption;
    private static RuntimeObject? _dropdown;
    private static string? _dropdownAction;
    private static readonly Dictionary<IntPtr, (RuntimeObject Button, string Value, RuntimeObject Fill, bool Chosen)> Choices = new();
    private static bool _general;
    private static int _languageRevision = -1;
    private static bool _aprilFools;
    private static RuntimeObject? _aprilDoodle;
    private static int _updateRevision = -1, _automaticRevision = -1, _sessionRevision = -1;
    private static (bool Busy, string Status)? _diagnosticState;
    private static ReplayBadge? _replayBadge;
    private static ReplayRow _replayRow;
    private static ReplayResult ReplayDisplay => _replayRow.Display(ReplayKeeper.RestoreStatus);
    private static bool _overReplayWarning;
    private static float _helpAt = -1, _helpAlpha = 1, _helpClearAt = -1;
    private static int _helpFontRevision = -1;
    private static RuntimeObject? _helpViewport, _helpTag, _helpTagFill;
    private static float _helpOverflow, _helpLineHeight, _helpOffset;
    private static IntPtr _pressed, _hovered;
    private static float _openedAt, _changedAt = -10, _closingAt = -1;
    private static int _lastFrame = -1;
    private static bool _pvpCleaned;
    private static readonly Action[] PvpCleanup = {
        UpdateNotificationUi.Clear, PlateRest.Clear, PanelSort.Clear,
        GameUi.Stop, PingDetailsUi.Reset, BattleStatusUi.Clear, EncounterCounterUi.Clear, ShushuShieldUi.Clear,
        PrepSkillInfoUi.Clear, HandLayoutUi.Clear, CardTargetButtonsUi.Clear, CardResultClicks.Clear, CostCapsuleUi.Clear, SkillCheckUi.Clear, FieldZoomUi.Clear, () => PlayerIndicatorUi.Clear("pvp-safety"), IndicatorDetails.Clear, WalkDirectionUi.Clear, PlayerTabUi.Clear, BotMarkerUi.Clear,
        CharacterNameUi.RestoreAll, InputAttention.Stop, PingFocusGuard.Reset, AutoThanksUi.Clear, SendAllLikesUi.Clear, ReceivedLikesUi.Clear, PickBuyAllUi.Clear, RoomCopyUi.Clear, RoomMemory.Clear, InviteGuardUi.Clear, BattleMenuUi.Clear, FieldDiceUi.Clear, OldReplaysUi.Clear, FightPip.Clear, ReplayKeeper.Clear, MiniSlimeOpacity.Clear,
        UiMeasure.Clear, DevMenu.Clear, AirbagStand.Clear, AirbagShow.Clear,
        () => Plugin.Diagnostics.EndCombat(),
        () => { ClosePanel(true); GameUi.Dispose(_modal); _modal = null; }
    };
    private static string _lastError = "";
    private static string _savedText = "";
    private static int _compatibilityRevision = -1;
    private static (float Width, float Height, float Reveal)? _layout;
    // The panel opens from the home menu or from the in-battle menu's mod settings button.
    private static bool CanOpen => GameUi.HomeAvailable || BattleMenuUi.Showing;
    internal static void OpenFromBattleMenu()
    {
        if (IsOpen) return;
        _general = false; // Gameplay features first; update and sign-in rows act on the home screen.
        TogglePanel();
    }
    internal static bool IsOpen => Compatibility.Allowed("SettingsUi") && _modal != null && !_modal.Get<bool>("isDisposed") && _modal.Get<bool>("visible");
    // The general tab holds the update rows, which act on the home screen; opening on a new release also shows its details in the help box.
    internal static bool ShowsUpdates => IsOpen && _general && !Searching && GameUi.HomeAvailable;

    // Every exit, PvP and early gates included, hands the stall watch back to the game.
    internal static void Tick()
    {
        StallWatch.Focus(Application.isFocused);
        StallWatch.Enter(StallWatch.ModStart);
        FieldMonsterTint.Poll(); // Return the temporary target even after leaving the field.
        // Development builds: the development menu first, so its pick reaches every action in the next frame whatever their
        // order; then the frame bottleneck test (its menu item 1) times this tick, and its BAP-paused step skips most of it.
        DevMenu.Tick();
        FrameProbe.Tick();
        var started = FrameProbe.Running ? System.Diagnostics.Stopwatch.GetTimestamp() : 0L;
        try
        {
            // The small Fight PiP and the field camera it holds go on in that step, so that a fight does not stop it (user, 2026-12-25).
            if (FrameProbe.PausesMod) { FightPip.Tick(); FieldZoomUi.TickCamera(); }
            else TickCore();
        }
        finally
        {
            StallWatch.Enter(-1);
            if (started != 0) FrameProbe.ModTime(started);
        }
    }

    // A game update that renames the home panel finds no home and throws nothing, so no breaker lets the update check run.
    // One frame at a time, so the first home entry of a late login still starts its own check. The first comes at the
    // healthy-start time (2026-12-14, was five minutes), so a player who quits sooner still hears of a manual install;
    // a login that took longer meets the ten-minute freshness at its home entry.
    private static float _homelessCheck = StartupGuard.HealthySeconds;
    private static bool HomelessCheck()
    {
        if (GameUi.HomeSeen || Time.realtimeSinceStartup < _homelessCheck) return false;
        _homelessCheck = Time.realtimeSinceStartup + 600f;
        return true;
    }

    private static void TickCore()
    {
        if (_lastFrame == Time.frameCount) return;
        _lastFrame = Time.frameCount;
        // Runs before every gate below, so a tripped settings breaker cannot leave saving switched off.
        if (Plugin.SettingsFile.Held && !Input.GetMouseButton(0)) FlushSliderSave();
        if (_scrollTouch != null && !Input.GetMouseButton(0)) ReleaseScroll();
        if (Time.realtimeSinceStartup >= StartupGuard.HealthySeconds) StartupGuard.Healthy();
        RuntimeObject.FlushLedger(due: true);
        try
        {
            Plugin.Updates.InstalledChannel(Plugin.Automatic.Snapshot.InstalledChannel);
            Plugin.Updates.Tick(DateTimeOffset.UtcNow, (Plugin.AutomaticChecks.Value || Plugin.Updates.TransitionCheckPending) && (!Compatibility.Allowed("CoreUi") || !Compatibility.Allowed("HomeMenu") || GameUi.HomeAvailable || HomelessCheck()) && Plugin.Automatic.Status != AutomaticUpdateStatus.CheckingInstallation);
            Plugin.UpdateSession?.Poll();
            UpdateDiscoveryBridge.Apply(Plugin.Updates, Plugin.Automatic, Plugin.Version);
            Plugin.PollUpdatePreferences(); Plugin.Automatic.Tick(DateTimeOffset.UtcNow);
            Plugin.UpdateSession?.Poll();
            Plugin.ObserveUpdateDiagnostics();
        }
        catch (Exception ex) { DiagnosticHub.Failure(DiagnosticFeature.Coordinator, DiagnosticPhase.None, DiagnosticCode.Unknown, ex); try { Plugin.Updates.FrameFailed(); } catch { } } // Updater failure cannot stop the UI frame.
        // Outside the update block, whose catch would clear the release result every frame, and before the shared UI gate:
        // a run whose shared UI broke needs the manual install notice most.
        if (Compatibility.Allowed(ManualInstallNotice.Feature))
        {
            try { ManualInstallNotice.Tick(); }
            catch (Exception ex) { Compatibility.Block(ManualInstallNotice.Feature, ex, ManualInstallNotice.Clear); }
        }
        // These observers do not depend on the shared FairyGUI controls.
        MatchFocus.Tick();
        // Display settings, so they hold in PvP too (user-decided 2026-11-19 and 2026-12-25). The background limit first: it gives the
        // frame rate back before Custom Frame Rate looks at it.
        BackgroundFrameLimit.Apply();
        CustomFrameRate.Apply();
        // Window ratio and size are display settings too, so they hold in PvP (user-decided 2026-12-05).
        GameWindow.Tick();
        var pauseGameplay = PvpSafety.Poll();
        if (Compatibility.Allowed("MuteUnfocused"))
        {
            try { if (PvpSafety.Suspended) FocusAudio.Restore(); else FocusAudio.Tick(); }
            catch (Exception ex) { Compatibility.Block("MuteUnfocused", ex, FocusAudio.Restore); }
        }
        if (!Compatibility.Allowed("CoreUi"))
        {
            try { FieldZoomUi.Clear(); }
            catch (Exception ex) { DiagnosticHub.Failure(DiagnosticFeature.CoreUi, DiagnosticPhase.None, DiagnosticCode.Unknown, ex); }
            DiagnosticHub.Gate(DiagnosticFeature.CoreUi, DiagnosticCode.CompatibilityBlocked);
            return;
        }
        CustomFrameRate.TickUi();
        // Blacklisted players stay blacklisted in PvP too (user-decided 2026-12-15).
        BlacklistKeeper.Tick();
        // The home button and the settings window also draw and save while gameplay is paused.
        SmoothShape.Tick();
        TickSettingsBackup();
        if (Compatibility.Allowed(UpdateNotificationUi.Feature))
        {
            try { GameUi.RefreshReleaseNotification(); GameUi.RefreshUpdateProgress(); }
            catch (Exception ex) { Compatibility.Block(UpdateNotificationUi.Feature, ex, UpdateNotificationUi.Clear); }
        }
        try { UpdateNotificationUi.Observe(); }
        catch (Exception ex) { Compatibility.Block(UpdateNotificationUi.Feature, ex, UpdateNotificationUi.Clear); }
        try { ShushuShieldUi.PollLoads(); }
        catch (Exception ex) { Compatibility.Block(ShushuShieldUi.Feature, ex, ShushuShieldUi.ClearDisplay); }
        DiagnosticHub.Gate(DiagnosticFeature.CoreUi, pauseGameplay ? PvpSafety.Broken ? DiagnosticCode.NativeCallFailed : PvpSafety.Suspended ? DiagnosticCode.PvpExcluded : DiagnosticCode.StartupWaiting : !Compatibility.Allowed("CoreUi") ? DiagnosticCode.CompatibilityBlocked : DiagnosticCode.None);
        // The state keeps the collector's fixed values; why it suspended is its own line (team mode, room state and map, broken).
        Plugin.Diagnostics.State("pvpSafety", pauseGameplay ? (PvpSafety.Suspended ? "suspended" : "initializing") : "active");
        if (pauseGameplay && PvpSafety.Suspended) Plugin.Diagnostics.State("pvpSafety.reason", PvpSafety.Reason);
        if (pauseGameplay)
        {
            if (!_pvpCleaned)
            {
                _pvpCleaned = true;
                foreach (var cleanup in PvpCleanup)
                    try { cleanup(); }
                    catch (Exception ex) { _pvpCleaned = false; Plugin.Diagnostics.Error("PvpSafety.cleanup", ex); }
            }
            if (PvpSafety.Broken) TickHomeOnly();
            return;
        }
        _pvpCleaned = false;
        try { PingFocusGuard.Tick(); }
        catch (Exception ex) { Compatibility.Block("PingFocus", ex); }
        try { InputAttention.Tick(); }
        catch (Exception ex) { Compatibility.Block("InputAttention", ex, InputAttention.Stop); }
        try { HomeEscQuit.Tick(); }
        catch (Exception ex) { Compatibility.Block(HomeEscQuit.Feature, ex); }
        var measure = Plugin.DiagnosticLogging.Value && Plugin.Diagnostics.IsRecording;
        var started = measure ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
        var allocated = measure ? GC.GetAllocatedBytesForCurrentThread() : 0;
        // Spike attribution: managed collections and IL2CPP heap drops (a native GC) during and between ticks.
        var clrGcs = measure ? GC.CollectionCount(0) : 0;
        var nativeUsed = measure ? (long)Il2CppInterop.Runtime.IL2CPP.il2cpp_gc_get_used_size() : 0;
        var jitStarted = measure ? System.Runtime.JitInfo.GetCompilationTime(true).Ticks : 0;
        _measureTicks = measure;
        Array.Clear(TickMarks); Array.Clear(TickBytes);
        TickMarks[0] = started; TickBytes[0] = allocated;
        StallWatch.Enter(0);
        long gameEnd = started, popupEnd = started, statusEnd = started, coreEnd = started;
        long fieldStart = 0, fieldEnd = 0;
        double handMs = 0;
        long handBytes = 0;
        try
        {
            var coreLap = RuntimeObject.LapStart();
            Plugin.PollCatalogs(DateTime.UtcNow);
            ModText.Select(Plugin.Language.Value);
            AprilFools.Tick();
            if (_aprilFools != AprilFools.Active) RefreshAprilFools();
            RuntimeObject.Lap("core.first", ref coreLap);
            AirbagStand.Tick(); AirbagShow.Tick(); GameUi.Tick(); Mark(1); // Before the advice and the damage view read the fight.
            if (measure) coreEnd = System.Diagnostics.Stopwatch.GetTimestamp();
            BattleMenuUi.Tick(); Mark(2);
            AutoThanksUi.Tick(); SendAllLikesUi.Tick(); ReceivedLikesUi.Tick(); PickBuyAllUi.Tick();
            // Room copy hover caches the Stage mouse target for this frame's LateUpdate.
            InviteGuardUi.Tick(); RoomCopyUi.Tick(); RoomMemory.Tick(); Mark(3);
            PrepSkillInfoUi.Tick(); OldReplaysUi.Tick(); ReplayKeeper.Tick(); MiniSlimeOpacity.Tick(); Mark(4);
            ModFont.Tick(); Mark(5);
            if (_languageRevision != ModText.Revision)
            {
                _languageRevision = ModText.Revision;
                Plugin.Logger.LogInfo($"[Mod language] mode={ModText.Mode}; UI={(ModText.Korean ? "ko" : "en")}");
                GameUi.RefreshLanguage();
                try { RefreshSettingsLanguage(); }
                catch (Exception ex) { FailSettings(ex); }
            }
            Mark(6);
            UpdateNotificationUi.Tick(); Mark(7);
            // The fieldZoom segment holds the PiP tick too; its own lap tells the two apart (development builds).
            var zoomLap = RuntimeObject.LapStart(); FightPip.Tick(); RuntimeObject.Lap("zoom.pip", ref zoomLap); FieldZoomUi.Tick(); Mark(8);
            FieldDiceUi.Tick(); Mark(9);
            if (measure) gameEnd = System.Diagnostics.Stopwatch.GetTimestamp();
            CardTargetButtonsUi.Tick(); CardResultClicks.Tick(); CostCapsuleUi.Tick(); SkillCheckUi.Tick(); Mark(10);
            PingDetailsUi.Tick(); Mark(11);
            var handStarted = measure ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
            var handAllocated = measure ? GC.GetAllocatedBytesForCurrentThread() : 0;
            HandLayoutUi.Tick(); Mark(12);
            if (measure)
            {
                handMs = (System.Diagnostics.Stopwatch.GetTimestamp() - handStarted) * 1000d / System.Diagnostics.Stopwatch.Frequency;
                handBytes = GC.GetAllocatedBytesForCurrentThread() - handAllocated;
            }
            if (measure) popupEnd = System.Diagnostics.Stopwatch.GetTimestamp();
            ShushuShieldUi.Tick(); Mark(13);
            BattleStatusUi.Tick(); Mark(14);
            EncounterCounterUi.Tick(); Mark(15);
            if (measure) fieldStart = System.Diagnostics.Stopwatch.GetTimestamp();
            IndicatorDetails.Tick(); PlayerIndicatorUi.Tick(); PlateRest.Tick(); PanelSort.Tick(); Mark(16);
            WalkDirectionUi.Tick(); Mark(17);
            PlayerTabUi.Tick(); BotMarkerUi.Tick(); Mark(18);
            FightDataProbe.Tick(); NancyProbe.Tick(); NativePassProbe.Tick(); MatchWaitProbe.Tick(); Mark(19);
            if (measure) fieldEnd = System.Diagnostics.Stopwatch.GetTimestamp();
            if (measure) statusEnd = System.Diagnostics.Stopwatch.GetTimestamp();
            try { TickSettings(); }
            catch (Exception ex) { FailSettings(ex); }
            Mark(20);
            JitWarmup.Tick(); Mark(21);
            UiMeasure.Tick(); // Development builds only; it contains its own failures.
        }
        catch (Exception ex)
        {
            DiagnosticHub.Failure(DiagnosticFeature.CoreUi, DiagnosticPhase.None, DiagnosticCode.Unknown, ex);
            FailUi(ex);
            Plugin.Diagnostics.Error("ModUi", ex);
            try { ClosePanel(true); } catch { GameUi.SetSettingsModal(false); }
            if (_lastError != ex.Message) Plugin.Logger.LogWarning($"[원본 모드 메뉴] {ex}");
            _lastError = ex.Message;
        }
        finally
        {
            if (measure)
            {
                var ended = System.Diagnostics.Stopwatch.GetTimestamp();
                var tickBytes = GC.GetAllocatedBytesForCurrentThread() - allocated; // Before the lines below allocate.
                var milliseconds = 1000d / System.Diagnostics.Stopwatch.Frequency;
                var nativeAfter = (long)Il2CppInterop.Runtime.IL2CPP.il2cpp_gc_get_used_size();
                var collected = GC.CollectionCount(0) - clrGcs;
                if (Collections?.Tick(tickBytes, collected > 0, (ended - started) * milliseconds) is { } collection)
                    Plugin.Diagnostics.Write(collection);
                Plugin.Diagnostics.TickSpikes(TickMarks, TickBytes, milliseconds, collected,
                    nativeAfter < nativeUsed, _nativeUsedAfterTick > 0 && nativeUsed < _nativeUsedAfterTick,
                    (System.Runtime.JitInfo.GetCompilationTime(true).Ticks - jitStarted) / (double)TimeSpan.TicksPerMillisecond, nativeAfter - nativeUsed);
                _nativeUsedAfterTick = nativeAfter;
                Plugin.Diagnostics.Performance(ended / (double)System.Diagnostics.Stopwatch.Frequency,
                    (ended - started) * milliseconds, (gameEnd - started) * milliseconds,
                    Math.Max(0, popupEnd - gameEnd) * milliseconds, Math.Max(0, statusEnd - popupEnd) * milliseconds,
                    tickBytes, Time.unscaledDeltaTime * 1000d,
                    fieldEnd > 0 ? (fieldEnd - fieldStart) * milliseconds : 0,
                    PlayerIndicatorUi.ActivePlateCount, PlayerIndicatorUi.EffectCount, handMs, handBytes, (coreEnd - started) * milliseconds,
                    PlayerIndicatorUi.MonsterPlateCount);
            }
        }
    }

    private static readonly long[] TickMarks = new long[DiagnosticLog.TickFeatures.Length + 1];
    // Managed bytes allocated by the main thread at each mark: which feature's garbage sets off the CLR collections.
    private static readonly long[] TickBytes = new long[DiagnosticLog.TickFeatures.Length + 1];
    private static readonly GcProbe? Collections = Plugin.Version.Contains("-dev.", StringComparison.Ordinal) ? new() : null;
    private static bool _measureTicks;
    private static long _nativeUsedAfterTick;

    private static void Mark(int index)
    {
        StallWatch.Enter(index < DiagnosticLog.TickFeatures.Length ? index : -1);
        if (!_measureTicks) return;
        TickMarks[index] = System.Diagnostics.Stopwatch.GetTimestamp();
        TickBytes[index] = GC.GetAllocatedBytesForCurrentThread();
    }

    // PvpSafety.Broken: gameplay stays off, but on the home screen, where no match runs, the Mod Settings button, the settings
    // window and the update notices keep working, so a fixed version can still be found and installed.
    private static void TickHomeOnly()
    {
        try { GameUi.TickHome(); }
        catch (Exception ex) { FailUi(ex); return; }
        try { UpdateNotificationUi.Tick(); }
        catch (Exception ex) { Compatibility.Block(UpdateNotificationUi.Feature, ex, UpdateNotificationUi.Clear); }
        try { TickSettings(); }
        catch (Exception ex) { FailSettings(ex); }
    }

    internal static void FailUi(Exception ex) => Compatibility.Block("CoreUi", ex,
        UpdateNotificationUi.Clear, PlateRest.Clear, PanelSort.Clear,
        GameUi.Stop, PingDetailsUi.Reset, BattleStatusUi.Clear, EncounterCounterUi.Clear, ShushuShieldUi.Clear,
        PrepSkillInfoUi.Clear, HandLayoutUi.Clear, CardTargetButtonsUi.Clear, CardResultClicks.Clear, CostCapsuleUi.Clear, SkillCheckUi.Clear, FieldZoomUi.Clear,
        () => PlayerIndicatorUi.Clear("compatibility"), IndicatorDetails.Clear, WalkDirectionUi.Clear, PlayerTabUi.Clear, BotMarkerUi.Clear, CharacterNameUi.RestoreAll, BattleMenuUi.Clear, SendAllLikesUi.Clear, ReceivedLikesUi.Clear, PickBuyAllUi.Clear, RoomCopyUi.Clear, RoomMemory.Clear, InviteGuardUi.Clear, FieldDiceUi.Clear, OldReplaysUi.Clear, FightPip.Clear, ReplayKeeper.Clear, MiniSlimeOpacity.Clear,
        // As in PvpCleanup: the input-attention tray icon and the latches of features the blocked frame no longer ticks.
        InputAttention.Stop, AutoThanksUi.Clear, PingFocusGuard.Reset, BlacklistKeeper.Release, AirbagStand.Clear, AirbagShow.Clear, () => Plugin.Diagnostics.EndCombat(),
        () => { ClosePanel(true); GameUi.Dispose(_modal); _modal = null; });

    private static void FailSettings(Exception error) => Compatibility.Block("SettingsUi", error,
        () => ClosePanel(true), () => GameUi.SetSettingsModal(false),
        () => { if (_modal != null) _modal.Set("touchable", false); },
        () => { if (_modal != null) _modal.Set("visible", false); },
        () => { GameUi.Dispose(_modal); _modal = null; });

    private static void RefreshSettingsLanguage()
    {
        if (!Compatibility.Allowed("SettingsUi")) return;
        var reopen = IsOpen && _closingAt < 0;
        var scrollPosition = reopen ? _settingsScroll!.Get<float>("scrollingPosY") : 0;
        ClosePanel(true, rebuilding: reopen);
        GameUi.Dispose(_modal); _modal = null;
        if (reopen)
        {
            TogglePanel();
            if (Compatibility.Allowed("SettingsUi")) _settingsScroll!.Call("SetPosY", scrollPosition, false);
        }
    }

    // April Fools turned on or off: the home button and the settings window are built again, as for a language change.
    private static void RefreshAprilFools()
    {
        _aprilFools = AprilFools.Active;
        GameUi.RebuildHomeMenu();
        try { RefreshSettingsLanguage(); }
        catch (Exception ex) { FailSettings(ex); }
    }

    private static readonly bool DevelopmentBuild = Plugin.Version.Contains("-dev.", StringComparison.Ordinal);

    private static void TickSettings()
    {
        if (!Compatibility.Allowed("SettingsUi")) return;
        if (!CanOpen && IsOpen) ClosePanel(true);
        if (GameUi.HomeAvailable && !UpdateNotificationUi.ConsumedInput && Input.GetKeyDown(KeyCode.F8)) TogglePanel();
        if (!Compatibility.Allowed("SettingsUi") || !IsOpen) return;
        if (_loadArmedUntil > 0 && Time.unscaledTime >= _loadArmedUntil)
        {
            _loadArmedUntil = 0;
            Refresh();
        }
        if (_resetArmedUntil > 0 && Time.unscaledTime >= _resetArmedUntil)
        {
            _resetArmedUntil = 0;
            Refresh();
        }
        // Development builds only: the development menu's settingUnavailable shows the hovered setting as unavailable, and again brings it back.
        if (DevelopmentBuild && Controls.TryGetValue(_hovered, out var previewed) && !MenuLayout.FixedControl(previewed.Action)
            && DevMenu.Pressed("settingUnavailable"))
            Compatibility.TogglePreview(previewed.Action);
        if (_replayRow.PreviewStep != 0 && !DevMenu.IsOpen)
        {
            _replayRow.EndPreview();
            _pressed = IntPtr.Zero;
        }
        if (_updateRevision != Plugin.Updates.Revision || _automaticRevision != Plugin.Automatic.Revision || _sessionRevision != (Plugin.UpdateSession?.Revision ?? -1))
        {
            _updateRevision = Plugin.Updates.Revision; _automaticRevision = Plugin.Automatic.Revision;
            _sessionRevision = Plugin.UpdateSession?.Revision ?? -1;
            Refresh();
            if (_helpAction is "UpdateCheck" or "UpdateDownload" or "UpdateSwitch" or "UpdateGet" or "UpdateApply" or "UpdateCancel" or "UpdateAuth" or "UpdateSignOut")
            { var action = _helpAction; _helpAction = null; SetHelp(action); }
        }
        if (_compatibilityRevision != Compatibility.Revision)
        {
            _compatibilityRevision = Compatibility.Revision;
            var help = _helpAction ?? ""; _helpAction = null;
            Refresh(); SetHelp(help);
            if (Searching) ShowMatches(); // A row that closes or opens lays its name out anew under the marks.
        }
        var diagnosticState = (DiagnosticActions.Busy, DiagnosticActions.Status);
        // A click draws Restoring after this poll. By the next poll the worker can already have
        // returned the same result as last time, so compare with what is actually on the row.
        if (_diagnosticState != diagnosticState || _replayBadge?.Shown != ReplayDisplay)
        {
            _diagnosticState = diagnosticState;
            Refresh();
            if (_helpAction is "DiagnosticsOpen" or "DiagnosticsCollect")
            { var action = _helpAction; _helpAction = null; SetHelp(action); }
        }
        TickSearch();
        if (!UpdateNotificationUi.ConsumedInput && Input.GetKeyDown(KeyCode.Escape))
        {
            // Esc first closes a list, then clears a search, then closes the window.
            if (_dropdown != null) CloseDropdown(); else if (_query.Length > 0) SetQuery(""); else ClosePanel();
        }
        Layout();
        foreach (var action in MenuLayout.Sliders)
        {
            if (!Compatibility.Allowed(action)) continue;
            try { TickSlider(action); }
            catch (Exception ex) { Compatibility.Block(action, ex, () => DisposeSlider(action)); }
        }
        if (_slidersAdded) { _slidersAdded = false; Refresh(); }
        _overReplayWarning = false;
        if (_closingAt < 0 && IsOpen && !UpdateNotificationUi.ConsumedInput) HandleInput();
        _replayBadge?.ShowTip(_overReplayWarning);
        if ((_scrollDragging || _scrollPending) && !Input.GetMouseButton(0)) EndScrollPress(false);
        PaintRows();
        UpdateScrollMarker();
        AnimateHelp();
        AnimateRangeHelp();
        var saved = Time.unscaledTime - _changedAt < 1.6f && !Plugin.SettingsFile.Unsaved ? ModText.Text("✓ 저장됨") : $"{AprilFools.Name} v{Plugin.Version}";
        if (_savedText != saved) { _savedText = saved; Labels["Saved"].Set("text", saved); }
    }

    private static BepInEx.Configuration.ConfigEntry<float> SliderEntry(string action) => action switch
    {
        "IndicatorHeight" => Plugin.IndicatorHeight, "IndicatorFadeStrength" => Plugin.IndicatorFadeStrength, "IndicatorFadeDistance" => Plugin.IndicatorFadeDistance,
        "FoldedHandOpacity" => Plugin.FoldedHandOpacity, "FightPipOpacity" => Plugin.FightPipOpacity, "MiniSlimeOpacity" => Plugin.MiniSlimeOpacity, "Scale" => Plugin.UiScale, "FreeCameraSpeed" => Plugin.FreeCameraSpeed,
        "ZoomSensitivity" => Plugin.ZoomSensitivity, "ZoomOutLimit" => Plugin.ZoomOutLimit, "IndicatorHideDistance" => Plugin.IndicatorHideDistance, _ => Plugin.Opacity
    };

    // Stored settings in whole percent; the slider shows them from the range minimum.
    private static int SliderValue(string action) => MenuLayout.SliderPercent(action, SliderEntry(action).Value);

    // Default marker (user-chosen 2026-10-27, replacing a dark line that clashed with the pink bar): a translucent copy of
    // the native star grip (Setting_Com_Slider_grip, the star only; the pink tail belongs to the bar) at the default value,
    // under the real grip so they coincide there. The grip follows the bar end, so the copy keeps the grip's y and sits
    // where the grip would be at the default share. Call after the slider shows its value, so bar and grip agree.
    private const float DefaultMarkAlpha = 0.4f;
    private static void AddDefaultMark(RuntimeObject slider, string action, int min, int max)
    {
        var bar = slider.Field("_barObjectH"); var grip = slider.Field("_gripObject");
        if (bar == null || grip == null || max <= min) return;
        var ratio = Math.Clamp(((float)MenuLayout.SliderPercent(action, (float)SliderEntry(action).DefaultValue) - min) / (max - min), 0f, 1f);
        var mark = NativeUi.Create("Setting", "Setting_Com_Slider_grip");
        if (mark == null) return;
        mark.Set("touchable", false);
        mark.Set("alpha", DefaultMarkAlpha);
        mark.Call("SetXY", grip.Get<float>("x") - bar.Get<float>("width") + ratio * slider.Field<float>("_barMaxWidth"), grip.Get<float>("y"));
        slider.Call("AddChildAt", mark, slider.Call("GetChildIndex", grip)!.Value<int>());
    }

    // A slider drag would rewrite the whole settings file at every 1 % step; the file is saved once when the drag ends.
    private static void DeferSliderSave() => Plugin.SettingsFile.Hold();

    private static void FlushSliderSave()
    {
        Plugin.SettingsFile.Release();
        // The drag's own changes may have settled before this save reached the file; back up the saved value too.
        SettingsBackup.MarkChanged(Environment.TickCount64);
    }

    // A slider press holds the list still (user-reported 2026-12-13: the list panned up and down during a drag). The native
    // grip stops its press from reaching the list (GSlider.__gripTouchBegin), but a press on the bar goes on to the list's
    // ScrollPane (__barTouchBegin does not stop it), and the Delay Range hides its native grip, so every press there did.
    // ScrollPane.__touchBegin and __touchMove return while _touchEffect is off; it comes back when the button is up.
    private static bool? _scrollTouch;
    private static void HoldScroll()
    {
        if (_scrollTouch != null || _settingsScroll == null) return;
        _scrollTouch = _settingsScroll.Field<bool>("_touchEffect");
        _settingsScroll.SetField("_touchEffect", false);
    }

    private static void ReleaseScroll()
    {
        var touch = _scrollTouch ?? true;
        _scrollTouch = null;
        try { _settingsScroll?.SetField("_touchEffect", touch); }
        catch (Exception ex) { Plugin.Diagnostics.Error("SettingsScrollHold", ex); }
    }

    private static void SetSliderValue(string action, int percent)
    {
        SliderEntry(action).Value = MenuLayout.SliderStored(action, percent);
    }

    private static IntPtr _sliderPackage;
    private static bool _slidersAdded;
    private static IntPtr SettingPackage() =>
        RuntimeObject.StaticCall(RuntimeObject.FindClass("FairyGUI", "UIPackage"), "GetByName", "Setting")?.Pointer ?? IntPtr.Zero;

    private static void DisposeSlider(string action)
    {
        if (!Sliders.Remove(action, out var slider)) return;
        Controls.Remove(slider.Pointer);
        GameUi.Dispose(slider);
    }

    // The native GSlider owns its drag input; the setting is read back by polling, never through a delegate.
    private static void TickSlider(string action)
    {
        var (min, max) = MenuLayout.SliderRange(action);
        if (!Sliders.TryGetValue(action, out var slider) || slider.Get<bool>("isDisposed"))
        {
            var started = System.Diagnostics.Stopwatch.GetTimestamp();
            if (!NativeUi.PackageReady("Setting")) return;
            slider = NativeUi.Create("Setting", "Setting_Com_Slider")!;
            // Tint only the native empty rail. The bar, default mark and grips keep their order and input.
            if (slider.Call("GetChild", "n0") is { TypeName: "GImage" } rail) rail.Set("color", TopEdge);
            slider.Call("SetScale", MenuLayout.SliderScale, MenuLayout.SliderScale);
            slider.Call("SetSize", MenuLayout.SliderBarWidth(action) / MenuLayout.SliderScale, slider.Get<float>("height"));
            slider.Set("max", (double)(max - min));
            slider.SetField("changeOnClick", true); // Public field on GSlider, not a property.
            _settingsContent!.Call("AddChild", slider);
            slider.Call("SetXY", MenuLayout.SliderBarX(action), MenuLayout.SettingY(action) + MenuLayout.SliderOffsetY(action));
            // GSlider redraws only when value changes; a stored value equal to the prefab's would keep the prefab bar.
            // Then load the saved setting at once: the poll below reads the slider back into the setting, so a slider
            // still at -1 would save the minimum (1.5.3-dev.15 to dev.17 reset every slider that way).
            slider.Set("value", -1d);
            // The Delay Range keeps its bar whole and places the span and its two grips itself (ModUi.ThanksRange).
            if (action == RangeAction) { slider.Set("value", (double)(max - min)); SetupRange(slider); }
            else
            {
                slider.Set("value", (double)(SliderValue(action) - min));
                AddDefaultMark(slider, action, min, max);
            }
            Sliders[action] = slider;
            Controls[slider.Pointer] = (slider, action);
            Place(slider, action);
            _sliderPackage = SettingPackage();
            _slidersAdded = true;
            _sliderMs += (System.Diagnostics.Stopwatch.GetTimestamp() - started) * 1000d / System.Diagnostics.Stopwatch.Frequency;
            if (++_sliderCount == MenuLayout.Sliders.Length)
                Plugin.Diagnostics.State("settingsSliders.ms", FormattableString.Invariant($"total={_sliderMs:F1}; count={_sliderCount}"));
            return; // Read user input back only from the next frame, after Refresh has applied visibility and state.
        }
        if (!slider.Get<bool>("visible") || Locked(action))
        {
            if (_dragSlider == slider.Pointer) _dragSlider = IntPtr.Zero;
            if (action == RangeAction) _rangeCapsule?.Set("visible", false);
            return;
        }
        if (action == RangeAction) { TickRange(slider); return; }
        DragSlider(slider, action, min, max - min);
        NudgeSlider(slider, max - min);
        var value = min + (int)Math.Round(Math.Clamp(slider.Get<double>("value"), 0, max - min)); // 1% steps
        if (value == SliderValue(action)) return;
        DeferSliderSave();
        SetSliderValue(action, value);
        Labels[action + "Value"].Set("text", MenuLayout.Percent(value));
        _changedAt = Time.unscaledTime;
    }

    // Native GSlider drags only its grip; every press on the slider is followed here instead, keeping the grip under
    // the pointer and snapping to the default within a few pixels of the star marker. The native press still runs
    // (a bar press jumps there first); the native grip drag is switched off while the press lasts. A wide range packs
    // about 2 % into a pixel, so single steps come from the arrow keys (NudgeSlider); one step per pixel was tried and
    // left the grip behind the pointer (2026-10-27).
    private const float DefaultSnapPixels = 3f;
    private static void DragSlider(RuntimeObject slider, string action, int min, int range)
    {
        if (Input.GetMouseButtonDown(0))
        {
            if (slider.Get<bool>("touchable") && GameUi.PointerPath(hitTest: true).Any(item => item.Pointer == slider.Pointer))
            {
                // FairyGUI handles the press in its LateUpdate, after this; read the start value next frame.
                _dragSlider = slider.Pointer; _dragX = TouchX(); _dragStart = double.NaN;
                HoldScroll();
            }
            return;
        }
        if (!Input.GetMouseButton(0)) _dragSlider = IntPtr.Zero;
        if (_dragSlider != slider.Pointer) return;
        slider.SetField("canDrag", false); // Every native grip press sets it again.
        if (double.IsNaN(_dragStart)) _dragStart = slider.Get<double>("value");
        var bar = slider.Field<float>("_barMaxWidth");
        var pixels = slider.Call("LocalToGlobal", new Vector2(bar, 0))!.Value<Vector2>().x - slider.Call("LocalToGlobal", Vector2.zero)!.Value<Vector2>().x;
        if (pixels <= 0) return;
        var step = range / pixels;
        var next = _dragStart + (TouchX() - _dragX) * step;
        var fallback = MenuLayout.SliderPercent(action, (float)SliderEntry(action).DefaultValue) - min;
        next = Math.Clamp(Math.Abs(next - fallback) <= DefaultSnapPixels * step ? fallback : Math.Round(next), 0, range);
        if (next != slider.Get<double>("value")) slider.Set("value", next);
    }

    // Left/right arrows move the hovered slider one step, repeating while held.
    private static float _nudgeAt;
    private static void NudgeSlider(RuntimeObject slider, int range)
    {
        var left = Input.GetKey(KeyCode.LeftArrow);
        if (left == Input.GetKey(KeyCode.RightArrow) || _dragSlider != IntPtr.Zero || !slider.Get<bool>("touchable") || Typing()) return;
        var pressed = Input.GetKeyDown(left ? KeyCode.LeftArrow : KeyCode.RightArrow);
        if (!pressed && Time.unscaledTime < _nudgeAt) return;
        var area = SliderAreas.GetValueOrDefault(Controls[slider.Pointer].Action)?.Pointer ?? IntPtr.Zero;
        if (GameUi.PointerPath(hitTest: true).All(item => item.Pointer != slider.Pointer && item.Pointer != area)) return;
        _nudgeAt = Time.unscaledTime + (pressed ? 0.4f : 0.05f);
        var next = Math.Clamp(Math.Round(slider.Get<double>("value")) + (left ? -1 : 1), 0, range);
        if (next != slider.Get<double>("value")) slider.Set("value", next);
    }

    private static float TouchX() => RuntimeObject.StaticCall(RuntimeObject.FindClass("FairyGUI", "Stage"), "get_inst")!.Get<Vector2>("touchPosition").x;

    private static RuntimeObject Button(string action, string item, string title, float x, float y, float width)
    {
        var button = NativeUi.Create("Common", item) ?? throw new InvalidOperationException($"원본 버튼 없음: {item}");
        var scale = width / button.Get<float>("width");
        button.Call("SetScale", scale, scale);
        NativeUi.Position(button, x, y, scale);
        Title(button, title);
        // Scale the glyph size with the control, not down to an unreadable tiny +/-.
        if (width <= 80) Title(button, title, (int)MathF.Round(52 * 80 / width));
        button.SetField("changeStateOnClick", false);
        _sheet!.Call("AddChild", button);
        Controls[button.Pointer] = (button, action);
        return button;
    }

    private static void Create()
    {
        if (_modal != null && !_modal.Get<bool>("isDisposed")) return;
        Controls.Clear(); Labels.Clear(); ToggleBackgrounds.Clear(); SectionHeaders.Clear(); Trays.Clear(); SettingRows.Clear(); Titles.Clear(); Inline.Clear();
        _issueFace = null;
        _replayBadge = null;
        ResetSearchState();
        _savedText = ""; _layout = null;
        TraceSettingsOpen(DiagnosticPhase.SettingsModal);
        _modal = NativeUi.Component(GameUi.Root!, 1920, 1080);
        _modal.Set("sortingOrder", 30000);
        _modal.Set("opaque", true);
        _modal.Set("visible", false);
        GameUi.AddRoundedRect(_modal, 1920, 1080, 0, new Color(0.015f, 0.01f, 0.03f, 0.7f));
        _backdrop = _modal.Call("GetChildAt", 0)!;
        _sheet = NativeUi.Component(_modal, MenuLayout.Width, MenuLayout.Height);
        TraceSettingsOpen(DiagnosticPhase.SettingsFrame);
        var frame = NativeUi.Create("Common", "Com_PopUpWindow_Bottom")
            ?? throw new InvalidOperationException("원본 설정 프레임 준비 대기");
        _sheet.Call("AddChild", frame);
        frame.Set("touchable", false);
        GrowFrame(frame, MenuLayout.Height);
        var heading = frame.Call("GetChild", "title")!;
        heading.Set("text", ModText.Text(AprilFools.Active ? "WorseAstralParty 설정" : "모드 설정"));
        GameUi.StyleText(heading, 42);
        foreach (var name in new[] { "closeButton", "btn_Sure", "btn_Sure_Only", "btn_Cancel" })
            frame.Call("GetChild", name)?.Set("visible", false);

        TraceSettingsOpen(DiagnosticPhase.SettingsHelp);
        var helpArea = NativeUi.Component(_sheet, 360, MenuLayout.HelpHeight);
        helpArea.Call("SetXY", MenuLayout.HelpX, MenuLayout.HelpY);
        helpArea.Set("touchable", false);
        // April Fools: the box and the title as drawn in Paint (AprilFools).
        if (!AprilFools.DrawBox(helpArea, "HelpBox", AprilFoolsImage.HelpBox, 360, MenuLayout.HelpHeight)) _ = new NativeUi.Surface(helpArea, 360, MenuLayout.HelpHeight, fixedOpacity: true);
        AprilFools.DrawTitle(frame, heading);
        Labels["HelpTitle"] = NativeUi.Label(helpArea, "", 18, 14, 324, 40, 27);
        Labels["HelpTitle"].Set("singleLine", true);
        Labels["HelpTitle"].Set("autoSize", 3);
        // Location tag: a dark capsule with a map pin, left-aligned between the title and the body.
        _helpTag = NativeUi.Component(helpArea, MenuLayout.HelpTagMaxWidth, MenuLayout.HelpTagHeight);
        _helpTag.Call("SetXY", 18f, 54f);
        _helpTag.Set("touchable", false);
        _helpTagFill = Shape(_helpTag, 0, 0, MenuLayout.HelpTagMaxWidth, MenuLayout.HelpTagHeight, new Color(0.353f, 0.275f, 0.196f), 13f, 13f, 13f, 13f);
        Shape(_helpTag, 8, 20, 13, 4, new Color(0.114f, 0.71f, 0.573f), 2f, 2f, 2f, 2f); // Pin shadow.
        var drop = Shape(_helpTag, 8.5f, 3.5f, 12, 12, new Color(0.91f, 0.278f, 0.29f), 6f, 6f, 6f, 0f);
        drop.Call("SetPivot", 0.5f, 0.5f, false);
        drop.Set("rotation", 45f); // The square corner points down: a teardrop pin.
        Shape(_helpTag, 12.5f, 7.5f, 4, 4, Color.white, 2f, 2f, 2f, 2f);
        Labels["HelpTag"] = NativeUi.Label(_helpTag, "", 26, 0, MenuLayout.HelpTagMaxWidth - 36, MenuLayout.HelpTagHeight, 17);
        Labels["HelpTag"].Set("singleLine", true);
        Labels["HelpTag"].Set("autoSize", 3);
        GameUi.StyleText(Labels["HelpTag"], 17, align: 0);
        // The template's black text drew a thick white outline on the dark capsule; plain white text, like the BETA chip.
        Plain(Labels["HelpTag"], Color.white);
        Labels["HelpTag"].Set("verticalAlign", 1);
        _helpViewport = NativeUi.Component(helpArea, 324, MenuLayout.HelpHeight - 96);
        _helpViewport.Call("SetXY", 18f, 80f);
        _helpViewport.Set("touchable", false);
        _helpViewport.Call("SetupOverflow", 1); // Native Hidden: clip only the scrolling body.
        SmoothShape.WatchTree(_helpViewport);
        Labels["HelpBody"] = NativeUi.Label(_helpViewport, "", 0, 0, 324, MenuLayout.HelpHeight - 96, 22);
        Labels["HelpBody"].Set("singleLine", false);
        Labels["HelpBody"].Set("UBBEnabled", false); // Verified native property; mod-owned GTextField, never rich text.
        Labels["HelpBody"].Set("autoSize", 2); // Fixed width, wrapped auto-height.
        GameUi.StyleText(Labels["HelpBody"], 22, align: 0);
        try { CreateRangeHelp(helpArea); }
        catch (Exception ex) { DropRangeHelp(ex); }
        try { CreatePictureHelp(helpArea); }
        catch (Exception ex) { DropPictureHelp(ex); }
        _aprilDoodle = AprilFools.HelpDoodle(helpArea, 360, MenuLayout.HelpHeight);
        _helpAction = null;
        SetHelp("");
        TraceSettingsOpen(DiagnosticPhase.SettingsTabs);
        var features = Button("Features", "Button_ReturnRounded", ModText.Text("모드 기능"), MenuLayout.TabX, MenuLayout.TabY, 340);
        var generalY = MenuLayout.NextTabY(MenuLayout.TabY, features.Get<float>("height") * features.Get<float>("scaleY"));
        var general = Button("General", "Button_ReturnRounded", ModText.Text("일반 설정"), MenuLayout.TabX, generalY, 340);
        StyleTab(features, "Features");
        StyleTab(general, "General");
        _paintedGeneral = null;
        // The game's TMP atlases have no "&", so this title says "/" in English (the list row keeps its "&").
        var issue = ModText.Korean ? "버그 제보 및 기능 요청" : "Bug Report / Feature Request";
        StyleIssueButton(Button("IssueButton", "Button_ReturnRounded", issue, MenuLayout.TabX,
            MenuLayout.NextTabY(generalY, general.Get<float>("height") * general.Get<float>("scaleY")), 340), issue);
        CreateSearch();
        // Reuse a private native scroll-list clone: wheel, clipping and hit testing
        // stay with FairyGUI. One content component preserves our existing two-tab layout.
        // Common is already required by this window; no dependency on opening native Settings first.
        TraceSettingsOpen(DiagnosticPhase.SettingsScrollTemplate);
        var scrollTemplate = NativeUi.Create("Common", "Com_BuffInfo")
            ?? throw new InvalidOperationException("Native settings scroll list unavailable");
        try
        {
            TraceSettingsOpen(DiagnosticPhase.SettingsScrollDetach);
            _settingsView = scrollTemplate.Call("GetChild", "list_Buff")!;
            _settingsView.Get("relations")!.Call("ClearAll");
            _sheet.Call("AddChild", _settingsView);
        }
        finally { TraceSettingsOpen(DiagnosticPhase.SettingsScrollDispose); GameUi.Dispose(scrollTemplate); }
        TraceSettingsOpen(DiagnosticPhase.SettingsScrollConfigure);
        _settingsView.Call("RemoveChildren", 0, -1, true);
        _settingsView.Call("SetXY", MenuLayout.SettingsX, MenuLayout.SettingsY);
        _settingsView.Call("SetSize", MenuLayout.SettingsWidth, MenuLayout.SettingsHeight);
        _settingsView.Set("autoResizeItem", false);
        _settingsView.Set("layout", 0); // Single column containing our free-layout component.
        _settingsView.SetField("selectionMode", 3); // None: nested setting buttons own selection.
        // The single list item is the ENTIRE settings body, not the clicked button.
        _settingsView.SetField("scrollItemToViewOnClick", false);
        _settingsView.Set("touchable", true);
        _settingsView.Set("opaque", true);
        _settingsScroll = _settingsView.Get("scrollPane")!;
        _scrollTouch = null;
        _settingsScroll.Set("mouseWheelEnabled", true);
        _settingsScroll.Set("bouncebackEffect", false);
        _settingsScroll.Set("scrollStep", 48f);
        _settingsContent = NativeUi.Component(_settingsView, 500, MenuLayout.SettingsHeight);
        // Position-only indicator; native wheel/pan input remains on the settings list.
        _scrollTrack = new NativeUi.Surface(_sheet, MenuLayout.TrackWidth, MenuLayout.SettingsHeight,
            fixedOpacity: true, fill: new Color(0.75f, 0.75f, 0.75f)).Graph;
        _scrollThumb = new NativeUi.Surface(_sheet, MenuLayout.TrackWidth, 24,
            fixedOpacity: true, fill: new Color(1f, 0.8f, 0f)).Graph;
        _scrollTrack.Call("SetXY", MenuLayout.SettingsX + MenuLayout.TrackX, MenuLayout.SettingsY);
        // The marker overlaps the list's right edge: it takes the press, so the list never starts its own drag.
        _scrollTrack.Set("touchable", true);
        _scrollThumb.Set("touchable", true);
        _scrollMarker = null;
        Ticks.Clear(); TickPositions.Clear(); Bubbles.Clear(); _tickLayout = null; _tickCurrent = _tickHot = -1; _flashBand = null; _bubblesShown = false;
        for (var i = 0; i < MenuLayout.Sections.Length; i++)
        {
            // Dark dot with a cream ring: readable on the gray track and on the yellow thumb alike.
            var dot = SmoothShape.Create(_sheet!, 0f, 0f, 12f, 12f, TickDark, 6f, 6f, 6f, 6f, 2f, TickRing);
            dot.Set("visible", false);
            dot.Call("SetPivot", 0.5f, 0.5f, true);
            Ticks.Add((i, dot));
        }
        for (var i = 0; i < MenuLayout.Sections.Length; i++) Bubbles.Add(new CategoryBubble(_sheet!, i));
        // Transparent press band over the track and its margins, so the native list never starts its own drag there.
        _trackHit = NativeUi.Component(_sheet!, MenuLayout.TrackWidth + 2 * MenuLayout.TrackPad, MenuLayout.SettingsHeight);
        _trackHit.Set("opaque", true); _trackHit.Set("touchable", true);
        _trackHit.Call("SetXY", MenuLayout.SettingsX + MenuLayout.TrackX - MenuLayout.TrackPad, MenuLayout.SettingsY);
        TraceSettingsOpen(DiagnosticPhase.SettingsSteppers);
        Sliders.Clear(); SliderBlocked.Clear(); SliderAreas.Clear(); _dragSlider = IntPtr.Zero;
        MenuLayout.MeasuredSliderLabels.Clear();
        foreach (var action in MenuLayout.Sliders)
        {
            var size = MenuLayout.TextSize(action);
            var height = MenuLayout.ToggleHeightFor(action);
            Labels[action] = NativeUi.Label(_sheet!, ModText.Text(MenuLayout.SliderLabel(action)), MenuLayout.SettingsX + MenuLayout.SliderLabelX(action), 0, MenuLayout.SliderLabelWidth(action), height, size);
            Labels[action].Set("singleLine", true);
            GameUi.StyleText(Labels[action], size, align: 0);
            Plain(Labels[action]);
            Labels[action].Set("verticalAlign", 1);
            // The unshrunk name sets its box; the bar, created after it, starts past it (MenuLayout.SliderLabelWidth).
            Labels[action].Set("autoSize", 0);
            MenuLayout.MeasuredSliderLabels[action] = Labels[action].Get<float>("textWidth") + 4;
            Labels[action].Set("autoSize", 3);
            Labels[action].Call("SetSize", MenuLayout.SliderLabelWidth(action), height);
            // One line, shrinking instead of wrapping the % sign; "150%" is the widest value.
            Labels[action + "Value"] = NativeUi.Label(_sheet!, "", MenuLayout.SettingsX + MenuLayout.SliderValueX(action), 0, MenuLayout.SliderValueWidth(action), height, size);
            Labels[action + "Value"].Set("singleLine", true);
            Labels[action + "Value"].Set("autoSize", 3);
            GameUi.StyleText(Labels[action + "Value"], size, align: 2);
            Plain(Labels[action + "Value"]);
            Labels[action + "Value"].Set("verticalAlign", 1);
            AddToggle(action, MenuLayout.ToggleY(6)); // Shown only while the slider is unavailable.
            SliderBlocked[action] = Controls.Values.Last(control => control.Action == action).Button;
        }
        AddToggle("Language", 125);
        AddToggle("Diagnostics", 190);
        AddToggle("MuteUnfocused", 255);
        AddToggle("InputAttention", 320);
        AddToggle("MatchFocus", MenuLayout.ToggleY(4));
        AddToggle("UpdateChannel", MenuLayout.ToggleY(7));
        AddToggle("Update", MenuLayout.ToggleY(8));
        AddToggle("UpdateDownload", MenuLayout.ToggleY(9));
        AddToggle("AutoUpdate", MenuLayout.ToggleY(10));
        AddToggle("UpdateAuth", MenuLayout.ToggleY(11));
        AddToggle("UpdateSignOut", MenuLayout.ToggleY(12));
        AddToggle("DiagnosticsCollect", MenuLayout.ToggleY(13));
        AddToggle("SuppressNotices", MenuLayout.ToggleY(14));
        AddToggle("UpdateNotifications", MenuLayout.ToggleY(15));
        AddToggle("SettingsAutoKeep", MenuLayout.ToggleY(16));
        AddToggle("SettingsSave", MenuLayout.ToggleY(17));
        AddToggle("SettingsLoad", MenuLayout.ToggleY(18));
        AddToggle("SettingsReset", MenuLayout.ToggleY(19));
        AddToggle("InputAttentionSound", MenuLayout.ToggleY(20));
        AddToggle("WindowRatio", MenuLayout.ToggleY(21));
        AddToggle("WindowSize", MenuLayout.ToggleY(22));
        AddToggle("PlateRest", MenuLayout.ToggleY(23));
        AddToggle("PanelSort", MenuLayout.ToggleY(24));
        AddToggle("BackgroundFrameLimit", MenuLayout.ToggleY(25));
        AddToggle("ActionAdvice", MenuLayout.ToggleY(0));
        AddToggle("AirbagStand", MenuLayout.ToggleY(1));
        AddToggle("KoDiceTarget", MenuLayout.ToggleY(2));
        AddToggle("PingDetails", MenuLayout.ToggleY(3));
        AddToggle("BattleStatus", MenuLayout.ToggleY(4));
        AddToggle("ShushuShield", MenuLayout.ToggleY(5));
        AddToggle("PlayerIndicators", MenuLayout.ToggleY(6));
        AddToggle("NameStyle", MenuLayout.ToggleY(7));
        AddToggle("GroupHand", MenuLayout.ToggleY(8));
        AddToggle("FieldZoom", MenuLayout.ToggleY(9));
        AddToggle("ShushuDefendLock", MenuLayout.ToggleY(10));
        AddToggle("AutoThanks", MenuLayout.ToggleY(11));
        AddToggle("CharacterRoles", MenuLayout.ToggleY(12));
        AddToggle("PrepSkillInfo", MenuLayout.ToggleY(13));
        AddToggle("IndicatorFade", MenuLayout.ToggleY(14));
        AddToggle("IndicatorDisplay", MenuLayout.ToggleY(15));
        AddToggle("CounterSound", MenuLayout.ToggleY(16));
        AddToggle("CounterAnimation", MenuLayout.ToggleY(17));
        AddToggle("PingFocus", MenuLayout.ToggleY(18));
        AddToggle("FinalDamage", MenuLayout.ToggleY(19));
        AddToggle("DicePin", MenuLayout.ToggleY(20));
        AddToggle("EncounterAdvice", MenuLayout.ToggleY(21));
        AddToggle("DefenseAdvice", MenuLayout.ToggleY(22));
        AddToggle("CardAdvice", MenuLayout.ToggleY(23));
        AddToggle("ShootingStarShow", MenuLayout.ToggleY(24));
        AddToggle("KoCardHover", MenuLayout.ToggleY(25));
        AddToggle("KoSpectator", MenuLayout.ToggleY(26));
        AddToggle("StatusHand", MenuLayout.ToggleY(27));
        AddToggle("StatusEffects", MenuLayout.ToggleY(28));
        AddToggle("CounterIcons", MenuLayout.ToggleY(29));
        AddToggle("ShushuMaster", MenuLayout.ToggleY(30));
        AddToggle("PlayerTab", MenuLayout.ToggleY(31));
        AddToggle("PlayerTabHand", MenuLayout.ToggleY(32));
        AddToggle("PlayerTabRole", MenuLayout.ToggleY(33));
        AddToggle("PlayerTabSkill", MenuLayout.ToggleY(34));
        AddToggle("OldReplays", MenuLayout.ToggleY(35));
        AddToggle("WalkDirection", MenuLayout.ToggleY(36));
        AddToggle("SendAllLikes", MenuLayout.ToggleY(37));
        AddToggle("PickBuyAll", MenuLayout.ToggleY(38));
        AddToggle("ReceivedLikes", MenuLayout.ToggleY(39));
        AddToggle("FightPip", MenuLayout.ToggleY(40));
        AddToggle("FightPipStart", MenuLayout.ToggleY(41));
        AddToggle("ReplaySaveLimit", MenuLayout.ToggleY(42));
        AddToggle("AutoThanksDelay", MenuLayout.ToggleY(43));
        AddToggle("IndicatorDetails", MenuLayout.ToggleY(44));
        AddToggle("KoShownTarget", MenuLayout.ToggleY(45));
        AddToggle("BotMarker", MenuLayout.ToggleY(46));
        AddToggle("RoomCopy", MenuLayout.ToggleY(47));
        AddToggle("RememberRoom", MenuLayout.ToggleY(48));
        AddToggle("FightPipOwnStart", MenuLayout.ToggleY(49));
        AddToggle("FreeCameraRotation", MenuLayout.ToggleY(50));
        AddToggle("BlacklistLimit", MenuLayout.ToggleY(51));
        AddToggle("SkillCheck", MenuLayout.ToggleY(52));
        AddToggle("AirbagShow", MenuLayout.ToggleY(53));
        AddToggle("IssueReport", MenuLayout.ToggleY(54));
        AddToggle("CardAdviceAttack", MenuLayout.ToggleY(55));
        AddToggle("CardAdviceDefend", MenuLayout.ToggleY(56));
        AddToggle("ReplayRestore", MenuLayout.ToggleY(57));
        AddToggle("MonsterSkills", MenuLayout.ToggleY(58));
        AddToggle("InviteGuard", MenuLayout.ToggleY(59));
        TraceSettingsOpen(DiagnosticPhase.SettingsReparent);
        foreach (var (button, action) in Controls.Values)
            if (!MenuLayout.FixedControl(action)) MoveIntoSettings(button, MenuLayout.SettingY(action) + MenuLayout.ChildOffsetY(action));
        // Row shapes behind each switch: background, and a track and knob for ON/OFF settings. A head's row reaches down
        // around its option lines, with a divider under its own line; heads go last, so their fill lands behind their chips.
        // Made before slider rows and trays, which go further back.
        foreach (var row in SettingRows.Values.OrderBy(row => MenuLayout.Head(Controls[row.Button.Pointer].Action)))
        {
            var action = Controls[row.Button.Pointer].Action;
            if (MenuLayout.IsSlider(action)) continue; // A slider's unavailable switch sits on its slider row.
            var (x, w) = MenuLayout.RowBox(action);
            float y = MenuLayout.SettingY(action) + MenuLayout.ChildOffsetY(action), h = MenuLayout.ToggleHeightFor(action), r = MenuLayout.RowRadius(action);
            var top = MenuLayout.Parent(action) == null;
            var chip = MenuLayout.SubParent(action) != null;
            var line = GitHubRow(action) ? 3f : top ? 2.25f : chip ? 1.5f : 1.25f;
            row.Top = top; row.GitHub = GitHubRow(action); row.Base = row.GitHub ? IssueFace : top ? TopOn : chip ? Color.white : RowCream;
            row.Line = line; row.LineColor = row.GitHub ? IssueYellow : top ? TopEdge : chip ? ChipLine : ChildEdge;
            var (tw, th) = MenuLayout.TrackSize(action);
            float tx = x + w - MenuLayout.TrackInset(action) - tw, ty = y + (h - th) / 2, inset = th <= 24 ? 3.5f : 4f, knob = th - 2 * inset, edge = 2f;
            var head = MenuLayout.Head(action);
            row.Fill = Shape(_settingsContent!, x, y, w, head ? MenuLayout.HeadHeight(action) : h, row.Base, r, r, r, r, line, row.LineColor);
            if (head) row.Divider = Shape(_settingsContent!, x + 14, y + h - 0.5f, w - 28, 1f, Divider, 0f, 0f, 0f, 0f);
            row.Track = Shape(_settingsContent!, tx, ty, tw, th, ChildOn, th / 2, th / 2, th / 2, th / 2, edge, Color.black);
            row.Knob = Shape(_settingsContent!, tx + inset, ty + inset, knob, knob, Color.white, knob / 2, knob / 2, knob / 2, knob / 2, edge, Color.black);
            row.KnobX = tx + inset; row.KnobTravel = tw - th;
            row.Knob.Call("SetPivot", 0.5f, 0.5f, false);
            if (top && !row.GitHub)
            {
                var art = NativeUi.Component(row.Button, w, h);
                art.Set("touchable", false);
                row.Button.Call("SetChildIndex", art, 0);
                row.Dots = Dots(art, false);
                row.Rim = Shape(art, 2, 2, w - 4, h - 4, Color.clear, 11, 11, 11, 11, 2.5f, new Color(234/255f, 177/255f, 19/255f));
            }
            foreach (var part in new[] { row.Knob, row.Track, row.Divider, row.Fill }) if (part != null) _settingsContent!.Call("SetChildIndex", part, 0);
        }
        foreach (var action in MenuLayout.Sliders)
        {
            MoveIntoSettings(Labels[action], MenuLayout.SettingY(action));
            MoveIntoSettings(Labels[action + "Value"], MenuLayout.SettingY(action));
            var (x, y, w, h) = MenuLayout.SliderArea(action);
            var row = SettingRows[SliderBlocked[action].Pointer];
            row.Top = MenuLayout.Parent(action) == null;
            // The whole line takes hover and arrow keys. Only the native bar takes a drag.
            var area = NativeUi.Component(_settingsContent!, w, h);
            area.Call("SetXY", x, y);
            area.Set("opaque", true);
            _settingsContent!.Call("SetChildIndex", area, _settingsContent.Call("GetChildIndex", row.Button)!.Value<int>());
            if (MenuLayout.SubParent(action) != null)
                row.LineHover = Shape(area, 4, 2, w - 8, h - 4, RowHover, 8, 8, 8, 8);
            else
            {
                var r = MenuLayout.RowRadius(action);
                row.Fill = Shape(_settingsContent, x, y, w, h, row.Top ? TopOn : RowCream, r, r, r, r, row.Top ? 2.25f : 1.25f, row.Top ? TopEdge : ChildEdge);
                _settingsContent.Call("SetChildIndex", row.Fill, 0);
                if (row.Top) row.Dots = Dots(area, false);
            }
            Controls[area.Pointer] = (area, action);
            SliderAreas[action] = area;
        }
        // One pale tray per parent, tucked behind the parent switch, all behind the switches.
        foreach (var section in MenuLayout.Sections)
            for (var i = 0; i < section.Actions.Length; i++)
            {
                var parent = MenuLayout.Parent(section.Actions[i]);
                if (parent == null || i > 0 && MenuLayout.Parent(section.Actions[i - 1]) == parent) continue;
                var rows = 1;
                while (i + rows < section.Actions.Length && MenuLayout.Parent(section.Actions[i + rows]) == parent) rows++;
                var last = section.Actions[i + rows - 1];
                var top = MenuLayout.SettingY(section.Actions[i]);
                var parts = new[]
                {
                    Shape(_settingsContent!, MenuLayout.TrayX, top + MenuLayout.TrayTop, MenuLayout.TrayWidth, MenuLayout.TrayHeight(section.Actions[i], last),
                        new Color(239/255f, 228/255f, 205/255f), 0f, 0f, 16f, 16f, 1.5f, new Color(203/255f, 186/255f, 153/255f))
                };
                foreach (var part in parts) _settingsContent!.Call("SetChildIndex", part, 0);
                Trays.Add((parts, parent));
            }
        CreateSections();
        PlaceRows();
        TraceSettingsOpen(DiagnosticPhase.SettingsFooter);
        Button("Close", "Button_ReturnRounded", ModText.Text("돌아가기"), MenuLayout.CloseX, MenuLayout.FooterY, 235);
        Labels["Saved"] = NativeUi.Label(_sheet, "", MenuLayout.FooterTextX, MenuLayout.FooterY + 7, 315, 30, 18);
        Labels["Saved"].Set("autoSize", 3);
        Labels["Saved"].Set("singleLine", true);
        TraceSettingsOpen(DiagnosticPhase.SettingsRefresh);
        Refresh();
        Plugin.Logger.LogInfo("[원본 모드 메뉴] 고정 크기 토글·호버 기능 안내 생성됨");
    }

    // Mod-owned rounded shape, antialiased (SmoothShape; corner order: top-left, top-right, bottom-left, bottom-right).
    private static RuntimeObject Shape(RuntimeObject parent, float x, float y, float width, float height, Color fill,
        float topLeft, float topRight, float bottomLeft, float bottomRight, float line = 0f, Color? lineColor = null)
        => SmoothShape.Create(parent, x, y, width, height, fill, topLeft, topRight, bottomLeft, bottomRight, line, lineColor);

    // Rows follow their switch's visibility, alpha (dimmed while locked), OFF gray and hover; the knob slides in 0.12 s.
    private static bool? _paintedGeneral;
    private static void PaintRows(bool refresh = false)
    {
        var now = Time.unscaledTime;
        if (_paintedGeneral != _general)
        {
            ShowTab("Features", !_general);
            ShowTab("General", _general);
            _paintedGeneral = _general;
        }
        var hovered = Controls.TryGetValue(_hovered, out var hit) ? hit.Action : MatchHelp.GetValueOrDefault(_hovered);
        foreach (var row in SettingRows.Values)
        {
            var action = Controls[row.Button.Pointer].Action;
            var slider = row.Track == null;
            if (refresh)
            {
                row.Visible = slider ? Shown(action) : row.Button.Get<bool>("visible");
                row.Closed = slider ? row.Button.Get<bool>("visible") : row.Look == RowLook.Closed;
                row.On = !row.Background.Get<bool>("grayed");
                row.Locked = Locked(action);
                row.Fill?.Set("visible", row.Visible);
                row.Divider?.Set("visible", row.Visible);
                row.Track?.Set("visible", row.Visible && row.Switch);
                row.Knob?.Set("visible", row.Visible && row.Switch);
                if (slider) row.Dots?.Set("visible", !row.Closed);
                if (!row.Visible) { row.Painted = null; row.ClickAt = -1; }
            }
            if (!row.Visible) continue;
            var snap = row.Painted == null;
            var pointed = action == hovered && !row.Locked && !row.Closed;
            var hot = row.Hover.At(now, pointed, 0.12f, 0.18f, snap || row.Locked);
            var dim = row.Dim.At(now, row.Locked, 0.14f, 0.14f, snap);
            var knob = row.Slide.At(now, row.On, 0.12f, 0.12f, snap, linear: true);
            var press = row.Press.At(now, pointed && row.Button.Pointer == _pressed, 0.08f, 0.1f, snap || row.Locked);
            var ring = MenuLayout.ClickRing(now - row.ClickAt);
            var state = (hot, dim, knob, press, ring);
            if (!refresh && row.Painted == state) continue;
            row.Painted = state;
            var label = 1 - 0.37f * dim;
            var control = 1 - 0.5f * dim;
            row.Button.Set("alpha", label);
            if (slider)
            {
                Labels[action].Set("alpha", label);
                Labels[action + "Value"].Set("alpha", control);
                if (Sliders.TryGetValue(action, out var bar) && !bar.Get<bool>("isDisposed")) bar.Set("alpha", control);
                row.LineHover?.Set("alpha", hot);
                if (row.Fill is { } back)
                {
                    back.Set("alpha", control);
                    SmoothShape.Restyle(back, row.Closed ? TopOff : Color.Lerp(row.Top ? TopOn : RowCream, RowHover, hot),
                        row.Top ? 2.25f : 1.25f, row.Closed ? ClosedLine : Color.Lerp(row.Top ? TopEdge : ChildEdge, TabInk, hot));
                }
                continue;
            }
            row.Fill!.Set("alpha", control);
            row.Divider?.Set("alpha", control);
            row.Value.Set("alpha", control / label);
            var (fill, edge) = RowColors(row, knob, hot);
            SmoothShape.Restyle(row.Fill, fill, row.Line, edge);
            row.Rim?.Set("alpha", row.Look == RowLook.Plain ? hot : 0f);
            row.Dots?.Set("alpha", row.Look == RowLook.Plain ? 0.34f * knob : 0f);
            row.Ring?.Set("alpha", row.Switch ? ring : 0f);
            if (!row.Switch) continue;
            row.Track!.Set("alpha", control);
            row.Knob!.Set("alpha", control);
            SmoothShape.Fill(row.Track, Color.Lerp(ChildOff, row.Top ? RowOn : ChildOn, knob));
            row.Knob.Set("x", row.KnobX + knob * row.KnobTravel);
            var scale = 1 - 0.12f * press;
            row.Knob.Call("SetScale", scale, scale);
        }
    }

    // Grows the native popup frame: SetSize lets its relations stretch the background; a full-height child the
    // relations left at the old bottom is stretched by hand.
    internal static void GrowFrame(RuntimeObject frame, float height)
    {
        var native = frame.Get<float>("height");
        if (native >= height) return;
        var tall = new List<RuntimeObject>();
        for (var i = 0; i < frame.Get<int>("numChildren"); i++)
        {
            var item = frame.Call("GetChildAt", i)!;
            if (item.Get<float>("height") > native / 2 && item.Get<float>("y") + item.Get<float>("height") >= native - 2) tall.Add(item);
        }
        frame.Call("SetSize", frame.Get<float>("width"), height);
        foreach (var item in tall)
            if (item.Get<float>("y") + item.Get<float>("height") < height - 2)
                item.Call("SetSize", item.Get<float>("width"), item.Get<float>("height") + height - native);
    }

    private static void MoveIntoSettings(RuntimeObject item, float y)
    {
        var x = item.Get<float>("x") - MenuLayout.SettingsX;
        _settingsContent!.Call("AddChild", item);
        item.Call("SetXY", x, y);
    }

    private static void CreateSections()
    {
        for (var i = 0; i < MenuLayout.Sections.Length; i++)
        {
            var index = i.ToString(System.Globalization.CultureInfo.InvariantCulture);
            TraceSettingsOpen(DiagnosticPhase.SettingsSections, index);
            var section = MenuLayout.Sections[i];
            var header = NativeUi.Component(_settingsContent!, 500, MenuLayout.SectionHeight);
            header.Call("SetXY", 0f, MenuLayout.SectionY(i));
            header.Set("touchable", false);
            TraceSettingsOpen(DiagnosticPhase.SettingsSections, index + ".label");
            TraceSettingsOpen(DiagnosticPhase.SettingsSections, index + ".separator");
            // A pale band across the row width marks the category; drawn once, it needs no text measurement.
            // Panel cream darkened by a translucent warm brown.
            var band = SmoothShape.Create(header, MenuLayout.SectionBandX, MenuLayout.SectionBandY, MenuLayout.SectionBandWidth, MenuLayout.SectionBandHeight, BandFill, 8f, 8f, 8f, 8f);
            if (MenuLayout.Experimental(i))
            {
                // BETA chip at the band's right end: dark brown capsule, cream text. Plain text: the template's outline
                // swallowed the small cream letters (1.7.0-dev.1).
                var chip = Shape(header, MenuLayout.SectionBandX + MenuLayout.SectionBandWidth - 58, MenuLayout.SectionBandY + 3, 50, 20, new Color(0.388f, 0.22f, 0.024f), 10f, 10f, 10f, 10f);
                var beta = NativeUi.Label(header, "BETA", chip.Get<float>("x"), chip.Get<float>("y"), 50, 20, 14);
                Plain(beta, new Color(0.98f, 0.933f, 0.855f));
                beta.Set("verticalAlign", 1);
            }
            var title = NativeUi.Label(header, ModText.Text(section.Title), MenuLayout.SectionBandX + 12f, MenuLayout.SectionBandY, MenuLayout.SectionBandWidth - 24f, MenuLayout.SectionBandHeight, MenuLayout.SectionTitleSize);
            TraceSettingsOpen(DiagnosticPhase.SettingsSections, index + ".fit");
            title.Set("singleLine", true);
            title.Set("autoSize", 3);
            title.Set("touchable", false);
            TraceSettingsOpen(DiagnosticPhase.SettingsSections, index + ".style");
            GameUi.StyleText(title, MenuLayout.SectionTitleSize, align: 0);
            Plain(title);
            title.Set("verticalAlign", 1);
            SectionHeaders.Add((header, title, band, section.General));
        }
    }

    private static void UpdateScrollMarker()
    {
        var view = _settingsScroll!.Get<float>("viewHeight");
        var content = _settingsScroll.Get<float>("contentHeight");
        var (height, y) = MenuLayout.ScrollMarker(view, content, _settingsScroll.Get<float>("scrollingPosY"));
        var visible = content > view;
        UpdateTicks(view, content, visible, _settingsScroll.Get<float>("scrollingPosY"));
        if (_scrollMarker == (height, y, visible)) return;
        _scrollMarker = (height, y, visible);
        UpdateDropdownArrows();
        _scrollTrack!.Set("visible", visible);
        _scrollThumb!.Set("visible", visible);
        _scrollThumb.Call("SetSize", MenuLayout.TrackWidth, height);
        _scrollThumb.Call("SetXY", MenuLayout.SettingsX + MenuLayout.TrackX, MenuLayout.SettingsY + y);
        _trackHit?.Set("visible", visible);
    }

    private static void UpdateTicks(float view, float content, bool visible, float position)
    {
        if (_tickLayout != (view, content, _general, visible, _searchRevision))
        {
            _tickLayout = (view, content, _general, visible, _searchRevision);
            TickPositions.Clear();
            foreach (var (_, dot) in Ticks) dot.Set("visible", false);
            var shown = Ticks.Where(tick => SectionShown(tick.Section)).ToList();
            var ys = MenuLayout.TickYs(shown.Select(tick => MenuLayout.JumpTarget(_arrangement, tick.Section, content, view)).ToArray(), content - view, view);
            var centre = MenuLayout.SettingsX + MenuLayout.TrackX + MenuLayout.TrackWidth / 2;
            for (var i = 0; i < shown.Count; i++)
            {
                var y = MenuLayout.SettingsY + ys[i];
                shown[i].Dot.Call("SetXY", centre, y);
                shown[i].Dot.Set("visible", visible);
                TickPositions.Add((shown[i].Section, y));
            }
            LayoutBubbles();
            _tickCurrent = _tickHot = -2;
        }
        var current = CurrentSection(position, content, view);
        if (current != _tickCurrent) { _tickCurrent = current; PaintTicks(); }
        if (_bubblesHideAt >= 0 && Time.unscaledTime >= _bubblesHideAt) ShowBubbles(false);
        for (var i = 0; i < TickPositions.Count; i++)
            Bubbles[TickPositions[i].Section].Animate(_bubblesShown, _bubblesShownAt + i * 0.018f - Time.unscaledTime, Time.unscaledDeltaTime);
        if (_flashBand != null)
        {
            // A jumped-to band glows briefly, then returns to its pale fill.
            var t = Math.Clamp((Time.unscaledTime - _flashAt) / 0.9f, 0f, 1f);
            SmoothShape.Fill(_flashBand, Color.Lerp(BandFlash, BandFill, t));
            if (t >= 1) _flashBand = null;
        }
    }

    // Each bubble sits at its own dot, right of the track; crowded runs alternate to the left (MenuLayout.BubbleSides).
    private static void LayoutBubbles()
    {
        var left = MenuLayout.BubbleSides(TickPositions.Select(tick => tick.Y).ToArray());
        var track = MenuLayout.SettingsX + MenuLayout.TrackX;
        foreach (var bubble in Bubbles) bubble.Hide();
        for (var i = 0; i < TickPositions.Count; i++)
        {
            var bubble = Bubbles[TickPositions[i].Section];
            bubble.Place(ModText.Text(MenuLayout.Sections[bubble.Section].Title), left[i] ? track : track + MenuLayout.TrackWidth, TickPositions[i].Y, left[i]);
        }
    }

    // Entering needs the track; once shown, the bubbles stay while the pointer is anywhere from the widest left bubble
    // to the widest right bubble, a bubble height above and below the track.
    private static bool InBubbleSpan(Vector2 local, float view)
    {
        float min = MenuLayout.SettingsX + MenuLayout.TrackX - MenuLayout.TrackPad, max = min + MenuLayout.TrackWidth + 2 * MenuLayout.TrackPad;
        foreach (var (section, _) in TickPositions) { min = Math.Min(min, Bubbles[section].X); max = Math.Max(max, Bubbles[section].X + Bubbles[section].Width); }
        return local.x >= min && local.x <= max
            && local.y >= MenuLayout.SettingsY - MenuLayout.BubbleHeight && local.y <= MenuLayout.SettingsY + view + MenuLayout.BubbleHeight;
    }

    private static void ShowBubbles(bool show)
    {
        _bubblesHideAt = -1;
        if (show == _bubblesShown) return;
        _bubblesShown = show;
        if (show) _bubblesShownAt = Time.unscaledTime;
        if (!show && _helpAction == "CategoryJump") SetHelp("");
        if (!show) { _tickHot = -1; PaintTicks(); }
    }

    private static void PaintTicks()
    {
        foreach (var (section, dot) in Ticks)
        {
            SmoothShape.Fill(dot, section == _tickCurrent ? TickCurrent : TickDark);
            var scale = section == _tickHot ? 1.4f : 1f;
            dot.Call("SetScale", scale, scale);
            Bubbles[section].SetFill(section == _tickHot ? BubbleHot : section == _tickCurrent ? BubbleCurrent : BubblePlain);
        }
    }

    private static int CurrentSection(float position, float content, float view)
    {
        var current = -1;
        foreach (var (section, _) in TickPositions)
            if (MenuLayout.JumpTarget(_arrangement, section, content, view) <= position + 1) current = section;
        return current < 0 && TickPositions.Count > 0 ? TickPositions[0].Section : current;
    }

    private static int TickAt(float y)
    {
        int best = -1; var distance = MenuLayout.TickHit;
        foreach (var (section, tickY) in TickPositions)
            if (Math.Abs(tickY - y) < distance) { distance = Math.Abs(tickY - y); best = section; }
        return best;
    }

    private static int BubbleAt(Vector2 point)
    {
        if (!_bubblesShown) return -1;
        foreach (var (section, _) in TickPositions)
            if (NativeUi.Contains(Bubbles[section].Root, point)) return section;
        return -1;
    }

    // The update rows' category (General tab), for a new release and the update notice's Update Settings (2026-11-03).
    private static void JumpToUpdates() => JumpTo(Array.FindIndex(MenuLayout.Sections, section => section.Actions.Contains("AutoUpdate")));

    private static void JumpTo(int section)
    {
        var view = _settingsScroll!.Get<float>("viewHeight");
        _settingsScroll.Call("SetPosY", MenuLayout.JumpTarget(_arrangement, section, _settingsScroll.Get<float>("contentHeight"), view), true);
        _flashBand = SectionHeaders[section].Band; _flashAt = Time.unscaledTime;
    }

    // Ends a track press or drag at once; a still release on a dot or bubble jumps there.
    private static void EndScrollPress(bool jump)
    {
        if (jump && !_pressMoved && _pressTick >= 0) JumpTo(_pressTick);
        _scrollDragging = _scrollPending = false; _pressTick = -1;
    }

    private static void AddToggle(string action, float y)
    {
        TraceSettingsOpen(DiagnosticPhase.SettingsControls, action);
        var width = MenuLayout.ToggleWidth(action);
        var height = MenuLayout.ToggleHeightFor(action);
        // Made on the sheet and moved into the list by MoveIntoSettings, which subtracts SettingsX, so the switch lands at
        // RowX like its row shapes. A fixed 440 here left every label behind when the list moved (2026.12.4-dev.21).
        var x = MenuLayout.SettingsX + MenuLayout.RowX + MenuLayout.Indent(action);
        var toggle = Button(action, "Button_Switch_1", "", x, y, width);
        // Common-mode buttons never remain in the selected/down scaling state.
        // Modify only these new mod-owned instances, not the game's controls.
        toggle.Set("mode", 0);
        toggle.SetField("_downEffect", 1); // Native press tint, no size change.
        toggle.SetField("_downEffectValue", 0.88f);
        toggle.Call("SetPivot", 0f, 0f, true); // Tint-only controls retain top-left fixed-size layout.
        toggle.Call("SetScale", 1f, 1f);
        toggle.Call("SetSize", width, height);
        toggle.Call("SetXY", x, y);
        var background = toggle.Call("GetChild", "n3")
            ?? throw new InvalidOperationException("설정 버튼 배경 준비 대기");
        background.Call("SetSize", width, height);
        background.Set("touchable", false);
        background.Set("visible", false); // The row shapes behind the switch carry its look; its gray still marks OFF.
        ToggleBackgrounds[action] = background;
        toggle.Call("GetChild", "title")!.Set("autoSize", 3); // Native Shrink: fit translations without expanding the button.
        var value = NativeUi.Label(toggle, "", 0, 0, 0, height, MenuLayout.TextSize(action));
        value.Set("singleLine", true);
        value.Set("autoSize", 3);
        GameUi.StyleText(value, MenuLayout.TextSize(action), align: 2);
        Plain(value);
        value.Set("verticalAlign", 1);
        var row = SettingRows[toggle.Pointer] = new SettingRow { Button = toggle, Background = background, Value = value };
        Titles.Remove(toggle.Pointer); // Button() styled a centred title; the row restyles it on its first refresh.
        if (MenuLayout.IsDropdown(action)) Labels["Arrow." + action] = Chevron(toggle, width - 38, height / 2);
        if (action == "Update") AddUpdateParts(row, width, height);
        foreach (var (owner, inline) in MenuLayout.InlineButtons) if (owner == action) AddInline(toggle, action, inline, width, height);
        if (GitHubRow(action)) AddGitHubParts(toggle, action, width, height);
    }

    // A round white button with a black ring and a folder, InlineGap left of the row's switch, inside the row so it moves,
    // hides and scrolls with it (2안 of artifacts/cc/replay-folder-drafts).
    private static void AddInline(RuntimeObject row, string owner, string action, float width, float height)
    {
        var x = width - MenuLayout.TrackSize(owner).Width - MenuLayout.TrackInset(owner) - InlineGap - InlineSize;
        var button = NativeUi.Component(row, InlineSize, InlineSize);
        button.Call("SetXY", x, (height - InlineSize) / 2);
        button.Set("opaque", true);
        const float r = InlineSize / 2;
        var fill = SmoothShape.Create(button, 0f, 0f, InlineSize, InlineSize, Color.white, r, r, r, r, 2.5f, Color.black);
        // The folder: a tab over a body, 16 x 12.5 around the centre, in 2-unit lines.
        float w = 16f, h = 12.5f, left = (InlineSize - w) / 2, top = (InlineSize - h) / 2, body = top + h * .18f;
        SmoothShape.Create(button, left, top, w * .42f, body - top + 1f, Color.white, 1.5f, 1.5f, 0f, 0f, 2f, Color.black);
        SmoothShape.Create(button, left, body, w, top + h - body, Color.white, 2f, 2f, 2f, 2f, 2f, Color.black);
        Inline[button.Pointer] = (button, fill, action);
    }

    // The issue tracker the Issue Report row opens (user-requested 2026-12-13); issues live in the public repository only.
    private static readonly string IssuePage = "https://github.com/" + BetterAstralParty.Updating.ReleaseFeedPolicy.StableRepository + "/issues";
    // The GitHub mark: Octicons mark-github in its 16-unit box, flattened and simplified to 136 points with
    // artifacts/cc/issue-link-drafts.
    private const string GitHubMarkPoints = "8,0 5.87,0.29 3.96,1.09 2.34,2.34 1.09,3.96 0.29,5.87 0,8 0.18,9.72 0.71,11.31 1.54,12.73 2.64,13.94 3.96,14.91 5.47,15.59 5.65,15.60 5.79,15.57 5.89,15.51 5.97,15.42 6.01,15.32 6.02,15.21 6.01,13.72 5.12,13.81 4.45,13.74 3.97,13.56 3.64,13.31 3.44,13.03 3.14,12.43 2.84,11.98 2.67,11.78 2.22,11.45 2.14,11.33 2.13,11.23 2.24,11.15 2.49,11.12 2.79,11.16 3.06,11.27 3.29,11.44 3.47,11.62 4.11,12.42 4.54,12.70 4.98,12.80 5.40,12.79 5.77,12.71 6.05,12.60 6.10,12.35 6.16,12.14 6.25,11.95 6.34,11.78 6.56,11.53 5.67,11.38 4.83,11.10 4.07,10.63 3.47,9.92 3.07,8.92 2.92,7.58 2.95,7.16 3.02,6.76 3.14,6.39 3.30,6.04 3.50,5.72 3.74,5.43 3.63,5.04 3.58,4.71 3.59,4.30 3.66,3.84 3.82,3.31 4.05,3.29 4.35,3.33 4.77,3.46 5.33,3.71 6.02,4.13 6.34,4.05 7.01,3.93 7.34,3.89 8.02,3.86 8.70,3.89 9.03,3.93 9.70,4.05 10.02,4.13 10.71,3.71 11.27,3.46 11.69,3.33 11.99,3.29 12.22,3.31 12.38,3.84 12.45,4.30 12.46,4.71 12.41,5.04 12.30,5.43 12.54,5.72 12.74,6.04 12.90,6.38 13.02,6.76 13.09,7.15 13.12,7.58 12.97,8.92 12.57,9.92 11.96,10.63 11.21,11.10 10.36,11.38 9.47,11.53 9.61,11.67 9.74,11.86 9.85,12.08 9.93,12.35 9.99,12.66 10.01,13.01 10,15.21 10.01,15.32 10.05,15.42 10.12,15.51 10.23,15.57 10.37,15.60 10.55,15.59 11.07,15.39 11.57,15.16 12.06,14.90 12.53,14.60 12.97,14.27 13.39,13.91 13.79,13.52 14.16,13.11 14.50,12.67 14.80,12.21 15.08,11.73 15.32,11.23 15.52,10.72 15.69,10.19 15.83,9.65 15.92,9.10 15.98,8.55 16,8 15.71,5.87 14.91,3.96 13.66,2.34 12.04,1.09 10.13,0.29";

    // The rows that open a GitHub page (user-chosen 2026-12-15, draft 마 of artifacts/cc/github-link-drafts), drawn like the
    // 버그 제보 button under the tabs: a dark face in a yellow outline, a yellow title, the yellow mark before the title and an
    // external-link mark where a switch would sit. Neither mark takes the pointer: the whole row opens the page. A Smooth
    // Shapes failure leaves the row without its marks. The marks sit in a plain component: the row's GButton (downEffect 1)
    // sets every IColorGear child's colour to white on each state change, hover included, which turned them white in dev.6.
    private static bool GitHubRow(string action) => action is "IssueReport" or "UpdateDownload";
    private const float LinkMark = 24, LinkArrow = 22, LinkGap = 8;
    private static void AddGitHubParts(RuntimeObject row, string action, float width, float height)
    {
        var marks = NativeUi.Component(row, width, height);
        marks.Set("touchable", false);
        GitHubMark(marks, LinkMark, IssueYellow)?.Call("SetXY", MenuLayout.TextX(action), (height - LinkMark) / 2);
        const int mask = 48;
        var arrow = SmoothShape.MaskImage("external.link", mask, () => ShapeRaster.ExternalLink(mask));
        if (arrow == null) return;
        marks.Call("AddChild", arrow);
        arrow.Call("SetSize", LinkArrow, LinkArrow);
        arrow.Set("color", IssueYellow);
        arrow.Call("SetXY", width - MenuLayout.TrackInset(action) - (InlineSize + LinkArrow) / 2, (height - LinkArrow) / 2);
    }

    // The mark's circle in the colour given; the cat is a hole that shows what lies under it. Null when Smooth Shapes failed.
    private static RuntimeObject? GitHubMark(RuntimeObject parent, float size, Color color)
    {
        // 2 mask pixels of margin round the 60-pixel mark, so its antialiased edge stays inside the 64-pixel mask.
        const int mask = 64;
        var points = GitHubMarkPoints.Split(' ').Select(point => point.Split(','))
            .Select(xy => (2f + float.Parse(xy[0], System.Globalization.CultureInfo.InvariantCulture) * 3.75f,
                2f + float.Parse(xy[1], System.Globalization.CultureInfo.InvariantCulture) * 3.75f)).ToArray();
        var image = SmoothShape.MaskImage("github.mark", mask, () => ShapeRaster.Polygon(mask, points, 0f));
        if (image == null) return null;
        parent.Call("AddChild", image);
        image.Call("SetSize", size, size);
        image.Set("color", color);
        return image;
    }

    // 버그 제보 및 기능 요청 under the tabs (user-chosen 2026-12-14, draft r3-2 in artifacts/cc/issue-link-drafts): the tab
    // button in black and yellow. The native art stays for its soft shadow, multiplied to black, since under the pointer
    // the game swaps in its green art, whose edge showed olive round the face at 0.2 grey (dev.18); a mod face over the
    // body, a yellow ring inside, the title in yellow and the yellow mark left of it.
    private static readonly Color IssueFace = new(30f / 255, 30f / 255, 32f / 255), IssueFaceHover = new(62f / 255, 62f / 255, 66f / 255);
    private static readonly Color IssueYellow = new(1f, 204f / 255, 0f);
    private static RuntimeObject? _issueFace;

    private static RuntimeObject ButtonFace(RuntimeObject button)
    {
        for (var i = 0; i < button.Get<int>("numChildren"); i++)
        {
            var child = button.Call("GetChildAt", i)!;
            if (child.TypeName == "GImage") child.Set("color", Color.black);
        }
        var title = button.Call("GetChild", "title")!;
        var face = NativeUi.Component(button, button.Get<float>("width"), button.Get<float>("height"));
        face.Set("touchable", false);
        button.Call("SetChildIndex", face, button.Call("GetChildIndex", title)!.Value<int>());
        return face;
    }

    private static void StyleIssueButton(RuntimeObject button, string text)
    {
        var face = ButtonFace(button);
        var title = button.Call("GetChild", "title")!;
        // The face lies on the art's body, 7-283 x 8.5-84.5 of the 298 x 102 button with corner 23 (measured in game
        // 2026-12-14 from the tabs' 137-pixel step; dev.18 and dev.19 put it 4 lower, so the black art showed above it and
        // the face hung below). The art's shadow is neutral black at about 0.23, so multiplying the art to black keeps it.
        const float faceY = 8.5f, faceHeight = 76f, glyphDrop = 1.3f;
        _issueFace = SmoothShape.Create(face, 7f, faceY, 276f, faceHeight, IssueFace, 23f, 23f, 23f, 23f);
        SmoothShape.Create(face, 11.5f, faceY + 4.5f, 267f, faceHeight - 9f, Color.clear, 18.5f, 18.5f, 18.5f, 18.5f, 2.7f, IssueYellow);
        Title(button, text, 22);
        title.Set("color", IssueYellow);
        // The mark and the name are centred together on the body: the name's box gives up the mark's room on its left.
        // In the button's own units, from its top-left: a title placed by its pivot (pivotAsAnchor) starts that much left and
        // up. LocalToGlobal and GlobalToLocal measure from the pivot of such an object, which put both off in dev.18.
        const float mark = 25f, gap = 6f;
        var anchored = title.Get<bool>("pivotAsAnchor");
        float Left() => title.Get<float>("x") - (anchored ? title.Get<float>("pivotX") * title.Get<float>("width") : 0f);
        float Top() => title.Get<float>("y") - (anchored ? title.Get<float>("pivotY") * title.Get<float>("height") : 0f);
        title.Call("SetSize", title.Get<float>("width") - mark - gap, title.Get<float>("height"));
        var width = title.Get<float>("width");
        // Both on the face's centre; the font's glyphs sit glyphDrop below the title box's centre (measured in game).
        const float centreY = faceY + faceHeight / 2;
        title.Set("x", title.Get<float>("x") + 145f + (mark + gap) / 2 - (Left() + width / 2));
        title.Set("y", title.Get<float>("y") + centreY - glyphDrop - (Top() + title.Get<float>("height") / 2));
        var drawn = Math.Min(width, title.Get<float>("textWidth"));
        GitHubMark(face, mark, IssueYellow)?.Call("SetXY", Left() + (width - drawn) / 2 - gap - mark, centreY - mark / 2);
    }

    private static string ActionOf(IntPtr pointer) => Inline.TryGetValue(pointer, out var inline) ? inline.Action
        : Controls.TryGetValue(pointer, out var control) ? control.Action : MatchHelp[pointer];

    internal static void TogglePanel()
    {
        if (!Compatibility.Allowed("SettingsUi")) return;
        try { TogglePanelCore(); }
        catch (Exception ex) { FailSettings(ex); }
    }

    // Open cost per phase (ms), written as one settingsOpen.ms line while diagnostics are ON, to find what makes the
    // first open slow. Each phase's time runs until the next phase mark.
    private static readonly System.Diagnostics.Stopwatch OpenWatch = new();
    private static readonly Dictionary<DiagnosticPhase, double> OpenCosts = new();
    private static DiagnosticPhase _openPhase;
    private static double _sliderMs;
    private static int _sliderCount;

    private static void MarkOpenPhase(DiagnosticPhase stage)
    {
        if (!OpenWatch.IsRunning) return;
        OpenCosts[_openPhase] = OpenCosts.GetValueOrDefault(_openPhase) + OpenWatch.Elapsed.TotalMilliseconds;
        OpenWatch.Restart();
        _openPhase = stage;
        if (stage != DiagnosticPhase.SettingsReturn) return;
        OpenWatch.Stop();
        Plugin.Diagnostics.State("settingsOpen.ms", FormattableString.Invariant($"total={OpenCosts.Values.Sum():F1}; ")
            + string.Join("; ", OpenCosts.OrderByDescending(cost => cost.Value).Select(cost => FormattableString.Invariant($"{cost.Key}={cost.Value:F1}"))));
    }

    // Fixed mod-owned phases only; record BEFORE native work even when detailed diagnostics are OFF.
    private static void TraceSettingsOpen(DiagnosticPhase stage, string detail = "")
    {
        MarkOpenPhase(stage);
        DiagnosticHub.Stage(DiagnosticFeature.Settings, stage, DiagnosticOutcome.Observed);
        DiagnosticHub.FlushSoon();
        try { Plugin.Logger.LogInfo("[Mod settings] open stage=" + stage + (detail.Length == 0 ? "" : "; item=" + detail)); }
        catch { } // Diagnostic storage must not prevent opening settings.
    }

    private static void TogglePanelCore()
    {
        if (!CanOpen || GameUi.Root == null) return;
        // Read before CloseForSettings clears a development preview's red point.
        var updateNotice = Plugin.Updates.NotificationVersion != null || UpdateNotificationUi.PreviewMark != null;
        TraceSettingsOpen(DiagnosticPhase.SettingsNoticeClose);
        UpdateNotificationUi.CloseForSettings();
        TraceSettingsOpen(DiagnosticPhase.SettingsOpenState);
        if (IsOpen) { ClosePanel(); return; }
        OpenCosts.Clear(); _openPhase = DiagnosticPhase.UiAction; OpenWatch.Restart(); _sliderMs = 0; _sliderCount = 0;
        DiagnosticHub.UiAction(DiagnosticUiAction.Open, DiagnosticOutcome.Begin, default);
        DiagnosticHub.FlushSoon();
        TraceSettingsOpen(DiagnosticPhase.UiAction);
        if (updateNotice && GameUi.HomeAvailable) _general = true;
        _replayRow.Open(ReplayKeeper.RestoreBusy);
        Create();
        // The game may unload the Setting package between scenes; rebuild the sliders only when that package is gone or
        // was reloaded since they were made, not on every open.
        if (SettingPackage() != _sliderPackage) foreach (var action in MenuLayout.Sliders) DisposeSlider(action);
        _closingAt = -1;
        _openedAt = Time.unscaledTime;
        TraceSettingsOpen(DiagnosticPhase.SettingsShow);
        _modal!.Set("visible", true);
        Plugin.Diagnostics.State("settingsPanel", "open");
        GameUi.SetSettingsModal(true);
        _pressed = _hovered = IntPtr.Zero;
        foreach (var row in SettingRows.Values) { row.Painted = null; row.ClickAt = -1; }
        _helpAt = -1;
        TraceSettingsOpen(DiagnosticPhase.SettingsScrollTop);
        _settingsScroll!.Call("ScrollTop", false);
        _scrollPosition = 0;
        _helpAction = null;
        TraceSettingsOpen(DiagnosticPhase.SettingsHelpContent);
        SetHelp(updateNotice ? "UpdateCheck" : "");
        TraceSettingsOpen(DiagnosticPhase.SettingsRefresh);
        EndSearch();
        Refresh();
        TraceSettingsOpen(DiagnosticPhase.SettingsLayout);
        Layout();
        // The first open after the red point lit scrolls to the update rows, as a category dot would.
        if (updateNotice && _general) JumpToUpdates();
        if (updateNotice) Plugin.Updates.AcknowledgeNotification();
        TraceInput("open", IntPtr.Zero);
        TraceSettingsOpen(DiagnosticPhase.SettingsReturn);
        DiagnosticHub.UiAction(DiagnosticUiAction.Open, DiagnosticOutcome.Completed, default);
        DiagnosticHub.FlushSoon();
    }

    // Try Again from the update notice: open Update Settings and re-enable updates, exactly as its Update button does.
    internal static void RetryUpdateFromNotice()
    {
        OpenUpdateSettings();
        if (!Compatibility.Allowed("SettingsUi") || !IsOpen) return;
        // A download stopped for this session (network) has no latch to lift; it simply downloads again.
        if (Plugin.Automatic.CanReactivate) Plugin.Automatic.Reactivate(); else if (Plugin.Automatic.CanRecheck) Plugin.Automatic.Recheck(); else Plugin.Automatic.Download(DateTimeOffset.UtcNow);
        Refresh();
    }

    internal static void OpenUpdateSettings()
    {
        if (!Compatibility.Allowed("SettingsUi")) return;
        try
        {
            if (!GameUi.HomeAvailable || GameUi.Root == null) return;
            _general = true;
            if (!IsOpen) TogglePanel();
            if (!Compatibility.Allowed("SettingsUi")) return;
            _closingAt = -1;
            EndSearch();
            JumpToUpdates();
            Refresh();
            _helpAction = null;
            SetHelp("UpdateCheck");
            Plugin.Updates.AcknowledgeNotification();
        }
        catch (Exception ex) { FailSettings(ex); }
    }

    // A feature cleanup run from a settings action fails into that feature's breaker, not the settings panel's.
    private static void Isolated(string feature, Action cleanup)
    {
        try { cleanup(); }
        catch (Exception ex) { Compatibility.Block(feature, ex); }
    }

    private static void ClosePanel(bool immediately = false, bool rebuilding = false)
    {
        _replayBadge?.ShowTip(false);
        CloseDropdown();
        if (!immediately && IsOpen && _closingAt < 0) { _closingAt = Time.unscaledTime; return; }
        if (!immediately) return;
        if (!rebuilding)
        {
            _replayRow = default;
            _failedBackup = null;
            _loadArmedUntil = 0;
            _resetArmedUntil = 0;
        }
        if (_modal != null && !_modal.Get<bool>("isDisposed")) _modal.Set("visible", false);
        _closingAt = -1;
        _pressed = _hovered = IntPtr.Zero;
        GameUi.SetSettingsModal(false);
        Plugin.Diagnostics.State("settingsPanel", "closed");
    }

    private static void Layout()
    {
        var width = GameUi.Root!.Get<float>("width");
        var height = GameUi.Root.Get<float>("height");
        var scale = MenuLayout.FitScale(width, height);
        var eased = _closingAt < 0 ? AdviceText.Reveal(Time.unscaledTime - _openedAt, 0.22f)
            : 1 - AdviceText.Reveal(Time.unscaledTime - _closingAt);
        if (_closingAt >= 0 && eased <= 0) { ClosePanel(true); return; }
        if (_layout == (width, height, eased)) return;
        _layout = (width, height, eased);
        _modal!.Call("SetSize", width, height);
        _backdrop!.Call("SetSize", width, height);
        _sheet!.Call("SetScale", scale, scale);
        _sheet.Call("SetXY", (width - MenuLayout.Width * scale) / 2,
            (height - MenuLayout.Height * scale) / 2 + (1 - eased) * 24f);
        _modal.Set("alpha", eased);
        if (_closingAt >= 0 && eased <= 0) ClosePanel(true);
    }

    private static void HandleInput()
    {
        if (_dropdown != null) { HandleDropdown(); return; }
        var point = RuntimeObject.StaticCall(RuntimeObject.FindClass("FairyGUI", "Stage"), "get_inst")!
            .Get<Vector2>("touchPosition");
        if (DragScrollMarker(point)) { _pressed = IntPtr.Zero; return; }
        // A button inside a row comes before its row on the way up from the hit object.
        var hit = GameUi.PointerPath().FirstOrDefault(item => Inline.ContainsKey(item.Pointer) || Controls.ContainsKey(item.Pointer)
            || Searching && MatchHelp.ContainsKey(item.Pointer));
        var local = _settingsView!.Call("GlobalToLocal", point)!.Value<Vector2>();
        var position = _settingsScroll!.Get<float>("scrollingPosY");
        var scrolling = position != _scrollPosition || _settingsScroll.Get<bool>("isDragged");
        _scrollPosition = position;
        if (scrolling) { _pressed = IntPtr.Zero; hit = null; }
        if (hit != null && !MenuLayout.FixedControl(ActionOf(hit.Pointer))
            && !MenuLayout.InSettings(local.x, local.y)) hit = null;
        var current = hit?.Pointer ?? IntPtr.Zero;
        if (hit != null && _replayBadge != null && current == _replayBadge.Button.Pointer)
        {
            if (DevelopmentBuild && DevMenu.IsOpen && GameUi.HomeAvailable && DevMenu.Pressed("replayErrors"))
            {
                _pressed = IntPtr.Zero;
                PreviewReplayError();
                return;
            }
            _overReplayWarning = _replayBadge.Hover(point);
        }
        if (current != _hovered)
        {
            if (Controls.TryGetValue(_hovered, out var old)) NativeUi.Play(old.Button, "Switchout");
            if (hit != null && Controls.ContainsKey(current)) NativeUi.Play(hit, "Switchin");
            if (_issueFace != null) SmoothShape.Fill(_issueFace, hit != null && ActionOf(current) == "IssueButton" ? IssueFaceHover : IssueFace);
            foreach (var (pointer, inline) in Inline) SmoothShape.Fill(inline.Fill, pointer == current ? ChildOn : Color.white);
            _hovered = current;
            if (hit != null) SetHelp(ActionOf(current));
            else _helpClearAt = Time.unscaledTime + 0.06f;
        }
        if (MatchHelp.ContainsKey(current)) { _pressed = IntPtr.Zero; return; }
        if (Input.GetMouseButtonDown(0)) { _pressed = current; TraceInput("down", current); }
        if (!Input.GetMouseButtonUp(0)) return;
        TraceInput("up", current);
        if (current != IntPtr.Zero && current == _pressed && !Inert(current) && !hit!.Get<bool>("grayed") && !Locked(ActionOf(current))) Apply(ActionOf(current));
        _pressed = IntPtr.Zero;
    }

    private static bool _scrollDragging;
    private static float _scrollGrab;

    // The scroll marker is mod-drawn art; while it is held, move the native scroll pane to match.
    private static bool DragScrollMarker(Vector2 point)
    {
        if (!_scrollTrack!.Get<bool>("visible")) { EndScrollPress(false); ShowBubbles(false); return false; }
        var local = _sheet!.Call("GlobalToLocal", point)!.Value<Vector2>();
        var view = _settingsScroll!.Get<float>("viewHeight");
        var thumbY = _scrollThumb!.Get<float>("y");
        var thumbHeight = _scrollThumb.Get<float>("height");
        var onTrack = MenuLayout.OnScrollTrack(local.x, local.y, view);
        var bubble = onTrack ? -1 : BubbleAt(point);
        if (Input.GetMouseButtonDown(0) && (onTrack || bubble >= 0))
        {
            // A new press always stops a running jump so the list never keeps moving under the pointer.
            _settingsScroll.Call("SetPosY", _settingsScroll.Get<float>("scrollingPosY"), false);
            _pressY = local.y; _pressMoved = false; _pressOnTrack = onTrack;
            _pressTick = onTrack ? TickAt(local.y) : bubble;
            var onThumb = local.y >= thumbY && local.y <= thumbY + thumbHeight;
            // The thumb drags at once and keeps its offset; a dot or bubble waits to see whether the press moves;
            // the rest of the track centres the thumb there as before.
            if (onTrack && onThumb) { _scrollDragging = true; _scrollGrab = local.y - thumbY; }
            else if (_pressTick >= 0) _scrollPending = true;
            else { _scrollDragging = true; _scrollGrab = thumbHeight / 2; }
        }
        var pressing = _scrollDragging || _scrollPending;
        if (pressing && Math.Abs(local.y - _pressY) >= MenuLayout.TickSlop) _pressMoved = true;
        // A moving press on the track becomes a drag; one that started on a bubble just stops counting as a click.
        if (_scrollPending && _pressMoved && _pressOnTrack) { _scrollPending = false; _scrollDragging = true; _scrollGrab = thumbHeight / 2; }
        var hot = bubble >= 0 ? bubble : onTrack ? TickAt(local.y) : -1;
        if (onTrack || pressing) ShowBubbles(true);
        if (_bubblesShown && (onTrack || pressing || InBubbleSpan(local, view)))
        {
            _bubblesHideAt = -1;
            if (_tickHot != hot) { _tickHot = hot; PaintTicks(); }
            SetHelp("CategoryJump");
        }
        else if (_bubblesShown && _bubblesHideAt < 0) _bubblesHideAt = Time.unscaledTime + 0.15f;
        if (!pressing) return false;
        if (!Input.GetMouseButton(0)) { EndScrollPress(true); return true; }
        if (!_scrollDragging) return true;
        _settingsScroll.Call("SetPosY", MenuLayout.ScrollFromMarker(local.y - _scrollGrab, view,
            _settingsScroll.Get<float>("contentHeight"), thumbHeight), false);
        return true;
    }

    // Opt-in, settings-panel-only diagnostics. Never record game labels or account data.
    private static void TraceInput(string phase, IntPtr hit)
    {
        if (!Plugin.Diagnostics.IsRecording) return;
        try
        {
            string Action(IntPtr pointer) => Controls.TryGetValue(pointer, out var control) ? control.Action : "none";
            var mouse = Input.mousePosition;
            Plugin.Diagnostics.Write(FormattableString.Invariant($"settingsInput phase={phase}; frame={Time.frameCount}; mouseBottomLeft={mouse.x:F1},{mouse.y:F1}; screen={Screen.width},{Screen.height}; hit={Action(hit)}; pressed={Action(_pressed)}"));
            // Detailed input trace reads no extra native controls, captions or bounds.

        }
        catch (Exception ex) { Plugin.Diagnostics.Error("SettingsInputTrace", ex); }
    }

    private static float _loadArmedUntil, _resetArmedUntil;
    private static string? _failedBackup;

    // The automatic copy follows the saved game-side file shortly after a burst of changes.
    private static void TickSettingsBackup()
    {
        if (!SettingsBackup.AutoDue(Environment.TickCount64)) return;
        // A write that failed comes round again every second until one lands; the copy waits for it.
        if (Plugin.SettingsFile.Unsaved) { Plugin.SettingsFile.Save(); if (Plugin.SettingsFile.Unsaved) return; }
        if (!Plugin.SettingsAutoKeep.Value) return;
        try { SettingsBackup.Copy(Plugin.Settings.ConfigFilePath, Path.Combine(SettingsBackup.Folder, SettingsBackup.AutoName)); }
        catch (Exception ex) { Plugin.Logger.LogWarning("[설정 보관] 자동 보관 실패: " + ex.GetType().Name); }
    }

    // The single update button acts as whichever existing update action applies now.
    private static string UpdateRole() =>
        UpdateNotificationUi.CanConfirmTransition ? "UpdateSwitch"
        : Plugin.Automatic.CanApply ? "UpdateApply"
        : Plugin.Automatic.CanCancel ? "UpdateCancel"
        : Plugin.Automatic.CanDownload || Plugin.Automatic.CanReactivate || Plugin.Automatic.CanRecheck ? "UpdateGet"
        // A channel switch waiting for a release, or still being checked, keeps the switch row (draft 2, 2026-11-01).
        : Plugin.Automatic.Status == AutomaticUpdateStatus.TransitionRequired ? "UpdateSwitch"
        : Plugin.Automatic.Status is AutomaticUpdateStatus.Idle or AutomaticUpdateStatus.NotConfigured or AutomaticUpdateStatus.Cancelled ? "UpdateCheck" : "UpdateGet";

    private static string AutoUpdateMode() => MenuLayout.AutoUpdateMode(Plugin.AutomaticChecks.Value, Plugin.Automatic.AutoDownload, Plugin.Automatic.ApplyAfterExit);

    // Locked: a parent or the switch an option tunes is OFF. The option dims, ignores clicks and drags, and keeps its value.
    // Indicator Display and its tray (2026-11-20): none acts without the wheel zoom, whatever the display mode (the fade also
    // fades the native plates under Native); the hide distance only under Hide When Far as well.
    private static bool Locked(string action) => action switch
    {
        "IndicatorHideDistance" => !ToggleEnabled("FieldZoom") || !MenuLayout.UsesDistance(Plugin.IndicatorDisplay.Value),
        "IndicatorDisplay" or "IndicatorFade" => !ToggleEnabled("FieldZoom"),
        "IndicatorFadeStrength" or "IndicatorFadeDistance" => !ToggleEnabled("FieldZoom") || !ToggleEnabled("IndicatorFade"),
        _ => MenuLayout.Parent(action) is { } parent && !ToggleEnabled(parent) || MenuLayout.SubParent(action) is { } sub && !ToggleEnabled(sub)
    };

    private static bool ToggleEnabled(string action) => action switch
    {
        "ActionAdvice" => Plugin.ActionAdvice.Value,
        "KoDiceTarget" => Plugin.KoDiceTarget.Value,
        "PingDetails" => Plugin.PingDetails.Value,
        "GroupHand" => Plugin.GroupHand.Value,
        "BattleStatus" => Plugin.BattleStatus.Value,
        "ShushuShield" => Plugin.ShushuShield.Value,
        "ShushuDefendLock" => Plugin.ShushuDefendLock.Value,
        "AutoThanks" => Plugin.AutoThanks.Value,
        "AutoThanksDelay" => Plugin.AutoThanksDelay.Value,
        "SendAllLikes" => Plugin.SendAllLikes.Value,
        "PickBuyAll" => Plugin.PickBuyAll.Value,
        "RoomCopy" => Plugin.RoomCopy.Value,
        "RememberRoom" => Plugin.RememberRoom.Value,
        "InviteGuard" => Plugin.InviteGuard.Value,
        "ReceivedLikes" => Plugin.ReceivedLikes.Value,
        "ReplaySaveLimit" => Plugin.ReplaySaveLimit.Value,
        "BlacklistLimit" => Plugin.BlacklistLimit.Value,
        "SkillCheck" => Plugin.SkillCheck.Value,
        "CharacterRoles" => Plugin.CharacterRoles.Value,
        "PrepSkillInfo" => Plugin.PrepSkillInfo.Value,
        "PlayerTab" => Plugin.PlayerTab.Value,
        "PlayerTabHand" => Plugin.PlayerTabHand.Value,
        "PlayerTabRole" => Plugin.PlayerTabRole.Value,
        "PlayerTabSkill" => Plugin.PlayerTabSkill.Value,
        "BotMarker" => Plugin.BotMarker.Value,
        "IndicatorFade" => Plugin.IndicatorFade.Value,
        "IndicatorDetails" => Plugin.IndicatorDetails.Value,
        "IndicatorDisplay" => MenuLayout.IndicatorDisplayMode(Plugin.IndicatorDisplay.Value) != "Native",
        "DicePin" => Plugin.DicePin.Value,
        "EncounterAdvice" => Plugin.EncounterAdvice.Value,
        "DefenseAdvice" => Plugin.DefenseAdvice.Value,
        "CardAdvice" => Plugin.CardAdvice.Value,
        "ShootingStarShow" => Plugin.ShootingStarShow.Value,
        "KoCardHover" => Plugin.KoCardHover.Value,
        "KoSpectator" => Plugin.KoSpectator.Value,
        "StatusHand" => Plugin.StatusHand.Value,
        "StatusEffects" => Plugin.StatusEffects.Value,
        "CounterIcons" => Plugin.CounterIcons.Value,
        "ShushuMaster" => Plugin.ShushuMaster.Value,
        "CounterSound" => Plugin.CounterSound.Value,
        "CounterAnimation" => Plugin.CounterAnimation.Value,
        "PingFocus" => Plugin.PingFocus.Value,
        "OldReplays" => Plugin.OldReplays.Value,
        "FreeCameraRotation" => Plugin.FreeCameraRotation.Value,
        "FightPip" => Plugin.FightPip.Value,
        "SuppressNotices" => Plugin.SuppressNotices.Value,
        "AutoUpdate" => AutoUpdateMode() != "Off",
        "Update" or "UpdateChannel" => true,
        "UpdateNotifications" => Plugin.UpdateNotifications.Value,
        "FinalDamage" => Plugin.FinalDamage.Value,
        "AirbagShow" => Plugin.AirbagShow.Value,
        "AirbagStand" => Plugin.AirbagStand.Value,
        "PlayerIndicators" => Plugin.PlayerIndicators.Value,
        "MonsterSkills" => Plugin.MonsterSkills.Value,
        "WalkDirection" => MenuLayout.WalkDirectionMode(Plugin.WalkDirection.Value) != "Off",
        "FieldZoom" => Plugin.FieldZoom.Value,
        "NameStyle" => true, // Name or Title, an equal choice: never drawn as OFF.
        "FightPipStart" or "FightPipOwnStart" or "KoShownTarget" or "CardAdviceAttack" or "CardAdviceDefend" => true, // Equal choices, never drawn as OFF.
        "Diagnostics" => Plugin.DiagnosticLogging.Value,
        "MuteUnfocused" => Plugin.MuteUnfocused.Value,
        "InputAttentionSound" => Plugin.InputAttentionSound.Value,
        "WindowRatio" => Plugin.WindowRatio.Value,
        "WindowSize" => Plugin.WindowSize.Value,
        "BackgroundFrameLimit" => Plugin.BackgroundFrameLimit.Value,
        "SettingsAutoKeep" => Plugin.SettingsAutoKeep.Value,
        "MatchFocus" => Plugin.MatchFocus.Value,
        "InputAttention" => InputAttentionState.Normalize(Plugin.InputAttention.Value) != "Off",
        _ => true // An action, never drawn as OFF.
    };

    private static void SetHelp(string action, string? option = null)
    {
        _helpClearAt = -1;
        if (action == "Update") action = UpdateRole();
        if (_helpAction == action && _helpOption == option) return;
        _helpAction = action;
        _helpOption = option;
        _aprilDoodle?.Set("visible", action.Length == 0 && option == null); // Under the default text only, never over a description.
        var (title, body) = MenuLayout.Help(action);
        var mode = action switch
        {
            "Language" => ModText.Mode,
            "NameStyle" => NamesMode,
            "FightPipStart" => StartMode,
            "FightPipOwnStart" => OwnStartMode,
            "WalkDirection" => MenuLayout.WalkDirectionMode(Plugin.WalkDirection.Value),
            "IndicatorDisplay" => MenuLayout.IndicatorDisplayMode(Plugin.IndicatorDisplay.Value),
            "InputAttention" => InputAttentionState.Normalize(Plugin.InputAttention.Value),
            "UpdateChannel" => Plugin.UpdateChannel.Value,
            "AutoUpdate" => AutoUpdateMode(),
            "CardAdviceAttack" or "CardAdviceDefend" => AimMode(action),
            _ => ""
        };
        body = option == null ? MenuLayout.StateHelp(action, ToggleEnabled(action), mode)
            : MenuLayout.OptionHelp(action, option);
        if (option != null) title = MenuLayout.OptionLabel(action, option);
        body = Compatibility.Reason(action) ?? body;
        Labels["HelpTitle"].Set("text", action is "UpdateAuth" or "UpdateSignOut" ? ModText.SessionTitle(action) : ModText.Text(title));
        var tag = MenuLayout.Subtitle(action);
        Labels["HelpTag"].Set("text", tag == null ? "" : ModText.Text(tag));
        _helpTag!.Set("visible", tag != null);
        if (tag != null)
        {
            // The capsule follows the rendered text width.
            var width = Math.Min(MenuLayout.HelpTagMaxWidth, 26 + Labels["HelpTag"].Get<float>("textWidth") + 12);
            _helpTagFill!.Call("SetSize", width, MenuLayout.HelpTagHeight);
        }
        Labels["HelpBody"].Set("text", action is "UpdateAuth" or "UpdateSignOut" ? ModText.SessionDetails(Plugin.UpdateSession?.Status ?? ReleaseSessionStatus.NotConfigured) : action == "UpdateCheck"
            ? ManualInstallNotice.Target is { } manual ? ModText.ManualInstallHelp(Plugin.Version, manual.Release.Version) : ModText.UpdateDetails(Plugin.Updates.Result, Plugin.Version)
            : action == "UpdateGet" && ManualInstallNotice.Target is { } missing ? ModText.ManualInstallHelp(Plugin.Version, missing.Release.Version)
            : action is "UpdateGet" or "UpdateApply" or "UpdateCancel" or "UpdateSwitch"
                ? ModText.AutomaticDetails(Plugin.Automatic.Status, Plugin.Automatic.RecoveryStage, Plugin.Automatic.Fault, Plugin.Updates.Channel, Plugin.Automatic.TransitionWaiting) : ModText.Text(body));
        ShowRangeHelp(action == RangeAction && option == null && Compatibility.Reason(action) == null);
        ShowPictureHelp(action, option);
        var label = Labels["HelpBody"];
        ModFont.Track(label); // Resolve fallback before measuring scrolling bounds.
        // textHeight forces native line layout once, rather than measuring every frame.
        _helpOverflow = Math.Max(0, label.Get<float>("textHeight") - _helpViewport!.Get<float>("height"));
        var format = label.Get("textFormat")!;
        _helpLineHeight = Math.Max(1, format.Field<int>("size") + format.Field<int>("lineSpacing"));
        _helpOffset = 0;
        label.Set("y", 0f);
        var now = Time.unscaledTime;
        _helpAlpha = MenuLayout.HelpAlpha(0, now - _helpAt < 0.2f);
        _helpAt = now;
        label.Set("alpha", _helpAlpha);
    }

    private static void AnimateHelp()
    {
        if (_helpClearAt >= 0 && Time.unscaledTime >= _helpClearAt) SetHelp("");
        if (_helpFontRevision != ModFont.Revision)
        {
            _helpFontRevision = ModFont.Revision;
            var label = Labels["HelpBody"];
            _helpOverflow = Math.Max(0, label.Get<float>("textHeight") - _helpViewport!.Get<float>("height"));
            var format = label.Get("textFormat")!;
            _helpLineHeight = Math.Max(1, format.Field<int>("size") + format.Field<int>("lineSpacing"));
        }
        var elapsed = Time.unscaledTime - _helpAt;
        if (_helpAlpha < 1)
        {
            _helpAlpha = MenuLayout.HelpAlpha(elapsed, false);
            Labels["HelpBody"].Set("alpha", _helpAlpha);
        }
        MoveOptimizationPicture();
        var offset = MenuLayout.HelpScrollOffset(elapsed, _helpOverflow, _helpLineHeight);
        if (_helpOffset == offset) return;
        _helpOffset = offset;
        Labels["HelpBody"].Set("y", -offset);
    }

    private static void Apply(string action)
    {
        // A click on a simulated warning must not start or log a restore.
        if (action == "ReplayRestore" && (!Compatibility.Allowed(action) || !_replayRow.BeginRestore())) return;
        var operation = DiagnosticOperation.New();
        var safeAction = SafeEnum.Parse<DiagnosticUiAction>(action);
        DiagnosticHub.UiAction(safeAction, DiagnosticOutcome.Begin, operation);
        DiagnosticHub.FlushSoon();
        if (Plugin.MinimalDiagnostics?.Detailed == true) _ = Plugin.MinimalDiagnostics.FlushBoundary(15);
        Plugin.Diagnostics.Write("settingsAction begin=" + action);
        try
        {
            if (SettingRows.TryGetValue(_pressed, out var row) && row.Switch)
                row.ClickAt = Time.unscaledTime;
            ApplyCore(action);
            DiagnosticHub.UiAction(safeAction, DiagnosticOutcome.Completed, operation);
            Plugin.Diagnostics.Write("settingsAction complete=" + action);
        }
        catch (Exception ex)
        {
            DiagnosticHub.UiAction(safeAction, DiagnosticOutcome.Failed, operation);
            DiagnosticHub.Failure(DiagnosticFeature.Settings, DiagnosticPhase.UiAction, DiagnosticCode.Unknown, ex, operation: operation);
            Plugin.Diagnostics.Error("settingsAction." + action, ex);
            if (action == _failedBackup)
            {
                Plugin.Diagnostics.Write("settingsAction failed=" + action + "; type=" + ex.GetType().Name
                    + (ex.Data["settingsCleanup"] is string cleanup ? "; cleanup=" + cleanup : ""));
                Refresh();
                return;
            }
            throw;
        }
    }

    private static void CloseDropdown()
    {
        if (_dropdown == null) return;
        var action = _dropdownAction;
        if (Plugin.Diagnostics.IsRecording) Plugin.Diagnostics.Write("settingsDropdown close begin; action=" + action);
        GameUi.Dispose(_dropdown);
        _dropdown = null; _dropdownAction = null;
        Choices.Clear();
        _pressed = _hovered = IntPtr.Zero;
        if (action != null) SetHelp(action);
        if (Plugin.Diagnostics.IsRecording) Plugin.Diagnostics.Write("settingsDropdown close complete; action=" + action);
    }

    private static Vector2 DropdownPosition(RuntimeObject button, float height)
    {
        var origin = button.Call("LocalToGlobal", Vector2.zero)!.Value<Vector2>();
        var point = _sheet!.Call("GlobalToLocal", origin)!.Value<Vector2>();
        var edge = button.Call("LocalToGlobal", new Vector2(0, button.Get<float>("height")))!.Value<Vector2>();
        var bottom = _sheet.Call("GlobalToLocal", edge)!.Value<Vector2>().y;
        var footer = Controls.Values.First(c => c.Action == "Close").Button.Get<float>("y");
        return new Vector2(point.x, MenuLayout.DropdownY(point.y, bottom - point.y, height, footer));
    }

    private static void UpdateDropdownArrows()
    {
        foreach (var (button, action) in Controls.Values)
        {
            if (!Labels.TryGetValue("Arrow." + action, out var arrow) || !button.Get<bool>("visible")) continue;
            var height = MenuLayout.DropdownHeight(action);
            var position = DropdownPosition(button, height);
            var origin = _sheet!.Call("GlobalToLocal", button.Call("LocalToGlobal", Vector2.zero)!.Value<Vector2>())!.Value<Vector2>();
            arrow.Set("rotation", position.y < origin.y ? 180f : 0f);
        }
    }

    private static void OpenDropdown(string action)
    {
        if (Plugin.Diagnostics.IsRecording) Plugin.Diagnostics.Write("settingsDropdown open begin; action=" + action);
        CloseDropdown();
        var button = Controls.Values.First(c => c.Action == action).Button;
        var options = MenuLayout.Options(action);
        var height = MenuLayout.DropdownHeight(action);
        var point = DropdownPosition(button, height);
        // A choice inside a row opens as wide as its own line, any other as wide as the list.
        var width = MenuLayout.SubParent(action) == null ? MenuLayout.RowWidth : MenuLayout.ToggleWidth(action);
        _dropdown = NativeUi.Component(_sheet!, width, height);
        _dropdown.Set("sortingOrder", 100);
        _dropdown.Set("opaque", true);
        _dropdown.Call("SetXY", point.x, point.y);
        Shape(_dropdown, 0, 0, width, height, Color.white, 13f, 13f, 13f, 13f, 3f, Color.black);
        _dropdownAction = action;
        var selected = action switch
        {
            "Language" => ModText.Mode,
            "NameStyle" => NamesMode,
            "FightPipStart" => StartMode,
            "FightPipOwnStart" => OwnStartMode,
            "KoShownTarget" => TargetMode,
            "CardAdviceAttack" or "CardAdviceDefend" => AimMode(action),
            "GroupHand" => Plugin.GroupHand.Value ? "Click" : "Native",
            "WalkDirection" => MenuLayout.WalkDirectionMode(Plugin.WalkDirection.Value),
            "IndicatorDisplay" => MenuLayout.IndicatorDisplayMode(Plugin.IndicatorDisplay.Value),
            "UpdateChannel" => Plugin.UpdateChannel.Value,
            "AutoUpdate" => AutoUpdateMode(),
            _ => InputAttentionState.Normalize(Plugin.InputAttention.Value)
        };
        const float itemHeight = MenuLayout.ChoiceHeight;
        var itemWidth = width - 12;
        for (var i = 0; i < options.Length; i++)
        {
            var chosen = options[i] == selected;
            var y = 6f + i * MenuLayout.ChoicePitch;
            var fill = Shape(_dropdown, 6, y, itemWidth, itemHeight, chosen ? TopOn : Color.white, 10f, 10f, 10f, 10f);
            var item = NativeUi.Create("Common", "Button_Switch_1")!;
            _dropdown.Call("AddChild", item);
            item.Set("mode", 0);
            item.SetField("changeStateOnClick", false);
            item.SetField("_downEffect", 1);
            item.SetField("_downEffectValue", 0.88f);
            item.Call("SetPivot", 0f, 0f, true);
            item.Call("SetScale", 1f, 1f);
            item.Call("SetSize", itemWidth, itemHeight);
            item.Call("SetXY", 6f, y);
            var background = item.Call("GetChild", "n3")!;
            background.Set("touchable", false);
            background.Set("visible", false); // The card and its fills carry the look.
            NativeUi.StyleTitle(item, ModText.Text(MenuLayout.OptionLabel(action, options[i])), 19);
            var title = item.Call("GetChild", "title")!;
            GameUi.StyleText(title, 19, align: 0);
            NativeUi.InheritText(title, dark: false);
            Plain(title);
            title.Set("verticalAlign", 1);
            title.Call("SetXY", 16f, 0f);
            title.Call("SetSize", itemWidth - 64, itemHeight);
            // On the card, not in the button: the button's press tint recolours its children and left the art's own pink.
            if (chosen) NativeUi.Icon(_dropdown, "打勾（大）", 6 + itemWidth - 42, y + (itemHeight - 18) / 2, 26)?.Set("color", Color.black);
            Choices[item.Pointer] = (item, options[i], fill, chosen);
        }
        _pressed = _hovered = IntPtr.Zero;
        if (Plugin.Diagnostics.IsRecording) Plugin.Diagnostics.Write("settingsDropdown open complete; action=" + action);
    }

    private static void HandleDropdown()
    {
        if (!Compatibility.Allowed(_dropdownAction!) || Locked(_dropdownAction!)) { CloseDropdown(); return; }
        if (_settingsScroll!.Get<bool>("isDragged")
            || _settingsScroll.Get<float>("scrollingPosY") != _scrollPosition)
        { CloseDropdown(); return; }
        var path = GameUi.PointerPath().ToArray();
        var hit = path.FirstOrDefault(item => Choices.ContainsKey(item.Pointer));
        var current = hit?.Pointer ?? IntPtr.Zero;
        if (current != _hovered)
        {
            if (Choices.TryGetValue(_hovered, out var old)) SmoothShape.Fill(old.Fill, old.Chosen ? TopOn : Color.white);
            if (hit != null && Choices[current] is var now) SmoothShape.Fill(now.Fill, now.Chosen ? Color.Lerp(TopOn, RowOn, 0.15f) : ChoiceHover);
            _hovered = current;
            SetHelp(_dropdownAction!, hit == null ? null : Choices[current].Value);
        }
        if (Input.GetMouseButtonDown(0))
        {
            _pressed = current;
            if (!path.Any(item => item.Pointer == _dropdown!.Pointer)) CloseDropdown();
            return; // Never pass the dismissing click to an underlying setting.
        }
        if (!Input.GetMouseButtonUp(0)) return;
        if (current == IntPtr.Zero || current != _pressed) { _pressed = IntPtr.Zero; return; }
        var action = _dropdownAction!;
        var value = Choices[current].Value;
        if (Plugin.Diagnostics.IsRecording) Plugin.Diagnostics.Write($"settingsDropdown select; action={action}; value={value}");
        CloseDropdown();
        switch (action)
        {
            case "Language": Plugin.Language.Value = value; ModText.Select(value); break;
            case "NameStyle": Plugin.UseRealNames.Value = value == "Real"; break;
            case "FightPipStart": Plugin.FightPipStartFull.Value = value == "Full"; break; // FightPip takes it on its next frame.
            case "FightPipOwnStart": Plugin.FightPipOwnStartFull.Value = value == "Full"; break;
            case "KoShownTarget": Plugin.KoBestCase.Value = value == "Best"; CardDiceUi.Clear(); break;
            case "CardAdviceAttack": Plugin.CardAdviceAttack.Value = value; CardUi.Clear(keepDice: true); break;
            case "CardAdviceDefend": Plugin.CardAdviceDefend.Value = value; CardUi.Clear(keepDice: true); break;
            case "GroupHand":
                // HandLayoutUi restores native layout itself when it sees the switch, inside its own breaker.
                Plugin.GroupHand.Value = value != "Native";
                break;
            case "WalkDirection": Plugin.WalkDirection.Value = value; break; // WalkDirectionUi follows the mode on its next frame.
            case "IndicatorDisplay": Plugin.IndicatorDisplay.Value = value; Isolated("FieldZoom", FieldIndicatorOpacity.Clear); break;
            case "InputAttention": Isolated("InputAttention", InputAttention.Stop); Plugin.InputAttention.Value = value; break;
            case "UpdateChannel": Plugin.UpdateChannel.Value = value; Plugin.Updates.CheckTransition(DateTimeOffset.UtcNow); break;
            case "AutoUpdate":
                var (check, download, apply) = MenuLayout.AutoUpdateValues(value);
                Plugin.AutomaticChecks.Value = check; Plugin.AutoDownload.Value = download; Plugin.ApplyAfterExit.Value = apply;
                break;
        }
        _changedAt = Time.unscaledTime;
        Refresh();
        _helpAction = null;
        SetHelp(action);
        if (Plugin.Diagnostics.IsRecording) Plugin.Diagnostics.Write($"settingsDropdown applied; action={action}; value={value}");
    }

    // The saved switch (캐릭터 본명 표시) read as the Name Style dropdown's choice.
    private static string NamesMode => Plugin.UseRealNames.Value ? "Real" : "Title";
    private static string StartMode => Plugin.FightPipStartFull.Value ? "Full" : "Small";
    private static string OwnStartMode => Plugin.FightPipOwnStartFull.Value ? "Full" : "Small";
    private static string AimMode(string action) => CardPlanner.Aim((action == "CardAdviceAttack" ? Plugin.CardAdviceAttack : Plugin.CardAdviceDefend).Value).ToString();
    private static string TargetMode => Plugin.KoBestCase.Value ? "Best" : "Sure";

    private static void OpenFolder(string folder, string action)
    {
        try
        {
            Directory.CreateDirectory(folder);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(folder) { UseShellExecute = true });
        }
        catch (Exception ex) { Plugin.Logger.LogWarning($"[{action}] 폴더 열기 실패: " + ex.GetType().Name); }
        Refresh(); _helpAction = null; SetHelp(action);
    }

    private static void ApplyCore(string action)
    {
        if (!Compatibility.Allowed(action) || MenuLayout.IsSlider(action)) return; // Sliders apply their own value.
        if (MenuLayout.IsDropdown(action)) { OpenDropdown(action); return; }
        switch (action)
        {
            case "DiagnosticsOpen": DiagnosticActions.OpenFolder(); Refresh(); _helpAction = null; SetHelp(action); return;
            case "DiagnosticsCollect": DiagnosticActions.CreateBundle(); Refresh(); _helpAction = null; SetHelp(action); return;
            case "IssueReport" or "IssueButton":
                try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(IssuePage) { UseShellExecute = true }); }
                catch (Exception ex) { Plugin.Diagnostics.Write("issueReport open failed: " + ex.GetType().Name); }
                return;
            case "Close": ClosePanel(); return;
            case "Features": _general = false; EndSearch(); _settingsScroll!.Call("ScrollTop", false); Refresh(); return;
            case "General": _general = true; EndSearch(); _settingsScroll!.Call("ScrollTop", false); Refresh(); return;
            case "Search": return; // The field takes the click itself.
            case "SearchClear": SetQuery(""); return;
            case "UpdateAuth": Plugin.UpdateSession?.Connect(new WindowsReleaseCredentialInput(), ModText.Korean); Refresh(); _helpAction = null; SetHelp(action); return;
            case "UpdateSignOut": Plugin.UpdateSession?.SignOut(); Refresh(); _helpAction = null; SetHelp(action); return;
            case "UpdateCheck":
                Plugin.Updates.Check(DateTimeOffset.UtcNow);
                Refresh(); _helpAction = null; SetHelp(action); return;
            case "UpdateDownload":
                try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Plugin.Updates.RepositoryPage.AbsoluteUri) { UseShellExecute = true }); }
                catch { Plugin.Updates.DownloadFailed(); }
                Refresh(); _helpAction = null; SetHelp(action); return;
            case "Update": ApplyCore(UpdateRole()); return;
            case "UpdateSwitch":
                if (UpdateNotificationUi.CanConfirmTransition) { UpdateNotificationUi.BeginTransition(); ClosePanel(true); return; }
                Refresh(); _helpAction = null; SetHelp(action); return;
            case "UpdateGet":
                if (Plugin.Automatic.CanReactivate) Plugin.Automatic.Reactivate(); else if (Plugin.Automatic.CanRecheck) Plugin.Automatic.Recheck(); else Plugin.Automatic.Download(DateTimeOffset.UtcNow);
                Refresh(); _helpAction = null; SetHelp(action); return;
            case "UpdateCancel": Plugin.Automatic.Cancel(); Refresh(); _helpAction = null; SetHelp(action); return;
            case "UpdateApply": Plugin.Automatic.ApplyOnce(); Refresh(); _helpAction = null; SetHelp(action); return;
            case "SettingsAutoKeep": Plugin.SettingsAutoKeep.Value = !Plugin.SettingsAutoKeep.Value; break;
            case "SettingsSave":
            case "SettingsLoad":
                _changedAt = -10; // Dismiss the previous action's Saved footer, including on the first press.
                _failedBackup = null;
                var load = action == "SettingsLoad";
                var confirmed = load && Time.unscaledTime < _loadArmedUntil;
                _loadArmedUntil = 0;
                if (load && !confirmed) { _loadArmedUntil = Time.unscaledTime + 4f; Refresh(); return; }
                try
                {
                    if (load) Plugin.SettingsFile.LoadBackup(SettingsBackup.Folder);
                    else Plugin.SettingsFile.BackUp(SettingsBackup.Folder);
                }
                catch (Exception ex)
                {
                    _failedBackup = action;
                    Plugin.Logger.LogWarning((load ? "[설정 보관] 불러오기 실패: " : "[설정 보관] 저장 실패: ") + ex.GetType().Name);
                    throw;
                }
                if (!load) { Refresh(); _helpAction = null; SetHelp(action); return; }
                break;
            case "SettingsReset":
                // The first press only arms; a second press within a few seconds resets everything.
                if (Time.unscaledTime >= _resetArmedUntil) { _resetArmedUntil = Time.unscaledTime + 4f; Refresh(); return; }
                _resetArmedUntil = 0;
                Plugin.ResetAllSettings();
                Isolated("InputAttention", InputAttention.Stop); Isolated("FieldZoom", FieldIndicatorOpacity.Clear);
                break;
            case "ReplayCopiesFolder": OpenFolder(ReplayKeeper.Folder, action); return;
            case "ReplayRestore": ReplayKeeper.Restore(); Refresh(); return;
            case "BlacklistFolder": OpenFolder(BlacklistKeeper.Folder, action); return;
            case "SettingsFolder": OpenFolder(SettingsBackup.Folder, action); return;
            case "ActionAdvice": Plugin.ActionAdvice.Value = !Plugin.ActionAdvice.Value; break;
            case "KoDiceTarget": Plugin.KoDiceTarget.Value = !Plugin.KoDiceTarget.Value; if (!Plugin.KoDiceTarget.Value) CardDiceUi.Clear(); break;
            case "PingDetails": Plugin.PingDetails.Value = !Plugin.PingDetails.Value; break;
            case "BattleStatus": Plugin.BattleStatus.Value = !Plugin.BattleStatus.Value; break;
            case "ShushuShield": Plugin.ShushuShield.Value = !Plugin.ShushuShield.Value; if (!Plugin.ShushuShield.Value) ShushuShieldUi.ClearDisplay(); break;
            case "ShushuDefendLock": Plugin.ShushuDefendLock.Value = !Plugin.ShushuDefendLock.Value; if (!Plugin.ShushuDefendLock.Value) ShushuShieldUi.ClearRestrictions(); break;
            case "AutoThanks": Plugin.AutoThanks.Value = !Plugin.AutoThanks.Value; break;
            case "AutoThanksDelay": Plugin.AutoThanksDelay.Value = !Plugin.AutoThanksDelay.Value; break;
            case "SendAllLikes": Plugin.SendAllLikes.Value = !Plugin.SendAllLikes.Value; break;
            case "PickBuyAll": Plugin.PickBuyAll.Value = !Plugin.PickBuyAll.Value; break;
            case "RoomCopy": Plugin.RoomCopy.Value = !Plugin.RoomCopy.Value; break;
            case "RememberRoom": Plugin.RememberRoom.Value = !Plugin.RememberRoom.Value; break;
            case "InviteGuard": Plugin.InviteGuard.Value = !Plugin.InviteGuard.Value; break;
            case "ReceivedLikes": Plugin.ReceivedLikes.Value = !Plugin.ReceivedLikes.Value; break;
            case "BlacklistLimit": Plugin.BlacklistLimit.Value = !Plugin.BlacklistLimit.Value; break; // BlacklistKeeper takes its players out or in on its next tick.
            case "SkillCheck": Plugin.SkillCheck.Value = !Plugin.SkillCheck.Value; break; // SkillCheckUi frees the button on its next tick.
            case "ReplaySaveLimit": Plugin.ReplaySaveLimit.Value = !Plugin.ReplaySaveLimit.Value; break; // ReplayKeeper puts the limit back on its next pass.
            case "CharacterRoles": Plugin.CharacterRoles.Value = !Plugin.CharacterRoles.Value; break;
            case "PrepSkillInfo": Plugin.PrepSkillInfo.Value = !Plugin.PrepSkillInfo.Value; break;
            case "PlayerTab": Plugin.PlayerTab.Value = !Plugin.PlayerTab.Value; break;
            case "PlayerTabHand": Plugin.PlayerTabHand.Value = !Plugin.PlayerTabHand.Value; break;
            case "PlayerTabRole": Plugin.PlayerTabRole.Value = !Plugin.PlayerTabRole.Value; break;
            case "PlayerTabSkill": Plugin.PlayerTabSkill.Value = !Plugin.PlayerTabSkill.Value; break;
            case "BotMarker": Plugin.BotMarker.Value = !Plugin.BotMarker.Value; break;
            case "OldReplays": Plugin.OldReplays.Value = !Plugin.OldReplays.Value; break;
            case "FreeCameraRotation": Plugin.FreeCameraRotation.Value = !Plugin.FreeCameraRotation.Value; break;
            case "AirbagStand": Plugin.AirbagStand.Value = !Plugin.AirbagStand.Value; break; // As below.
            case "AirbagShow": Plugin.AirbagShow.Value = !Plugin.AirbagShow.Value; break; // Its next tick takes the drawing away.
            case "FightPip": Plugin.FightPip.Value = !Plugin.FightPip.Value; break;
            case "IndicatorFade": Plugin.IndicatorFade.Value = !Plugin.IndicatorFade.Value; Isolated("FieldZoom", FieldIndicatorOpacity.Clear); break;
            case "DicePin": Plugin.DicePin.Value = !Plugin.DicePin.Value; FieldDiceUi.Clear(); break;
            case "IndicatorDetails": Plugin.IndicatorDetails.Value = !Plugin.IndicatorDetails.Value; break;
            case "EncounterAdvice": Plugin.EncounterAdvice.Value = !Plugin.EncounterAdvice.Value; break;
            case "DefenseAdvice": Plugin.DefenseAdvice.Value = !Plugin.DefenseAdvice.Value; break;
            case "CardAdvice": Plugin.CardAdvice.Value = !Plugin.CardAdvice.Value; CardUi.Clear(keepDice: true); break;
            case "ShootingStarShow": Plugin.ShootingStarShow.Value = !Plugin.ShootingStarShow.Value; ShootingStarUi.Clear(); break;
            case "KoCardHover": Plugin.KoCardHover.Value = !Plugin.KoCardHover.Value; CardDiceUi.Clear(); break;
            case "KoSpectator": Plugin.KoSpectator.Value = !Plugin.KoSpectator.Value; CardDiceUi.Clear(); break;
            case "StatusHand": Plugin.StatusHand.Value = !Plugin.StatusHand.Value; BattleStatusUi.Clear(); break;
            case "StatusEffects": Plugin.StatusEffects.Value = !Plugin.StatusEffects.Value; BattleStatusUi.Clear(); break;
            case "CounterIcons": Plugin.CounterIcons.Value = !Plugin.CounterIcons.Value; BattleStatusUi.Clear(); EncounterCounterUi.Clear(); break;
            case "ShushuMaster": Plugin.ShushuMaster.Value = !Plugin.ShushuMaster.Value; ShushuShieldUi.ClearDisplay(); ShushuShieldUi.ClearRestrictions(); break;
            case "CounterSound": Plugin.CounterSound.Value = !Plugin.CounterSound.Value; BattleStatusUi.Clear(); EncounterCounterUi.Clear(); break;
            case "CounterAnimation": Plugin.CounterAnimation.Value = !Plugin.CounterAnimation.Value; BattleStatusUi.Clear(); EncounterCounterUi.Clear(); break;
            case "PingFocus": Plugin.PingFocus.Value = !Plugin.PingFocus.Value; if (!Plugin.PingFocus.Value) PingFocusGuard.Reset(); break;
            case "SuppressNotices": Plugin.SuppressNotices.Value = !Plugin.SuppressNotices.Value; break;
            case "UpdateNotifications": Plugin.UpdateNotifications.Value = !Plugin.UpdateNotifications.Value; break;
            case "FinalDamage": Plugin.FinalDamage.Value = !Plugin.FinalDamage.Value; FinalDamageUi.ClearDisplay(); break;
            case "PlayerIndicators": Plugin.PlayerIndicators.Value = !Plugin.PlayerIndicators.Value; break;
            case "MonsterSkills": Plugin.MonsterSkills.Value = !Plugin.MonsterSkills.Value; break;
            case "FieldZoom": Plugin.FieldZoom.Value = !Plugin.FieldZoom.Value; break; // FieldZoomUi restores the camera itself once OFF.
            case "Diagnostics": Plugin.DiagnosticLogging.Value = !Plugin.DiagnosticLogging.Value; break;
            case "MuteUnfocused": Plugin.MuteUnfocused.Value = !Plugin.MuteUnfocused.Value; break;
            case "InputAttentionSound": Plugin.InputAttentionSound.Value = !Plugin.InputAttentionSound.Value; break;
            case "WindowRatio": Plugin.WindowRatio.Value = !Plugin.WindowRatio.Value; break;
            case "WindowSize": Plugin.WindowSize.Value = !Plugin.WindowSize.Value; break;
            case "BackgroundFrameLimit": Plugin.BackgroundFrameLimit.Value = !Plugin.BackgroundFrameLimit.Value; break;
            case "MatchFocus": Plugin.MatchFocus.Value = !Plugin.MatchFocus.Value; break;
        }
        _changedAt = Time.unscaledTime;
        Refresh();
        TraceInput("applied", _pressed);
        _helpAction = null;
        SetHelp(action);
    }

    // Working slider rows, or the same gray "unavailable" switch every blocked setting uses.
    // A slider failure blocks only its row, never the whole settings window.
    private static void RefreshSliders()
    {
        foreach (var action in MenuLayout.Sliders)
        {
            var tab = Shown(action);
            var working = tab && Compatibility.Allowed(action);
            var (min, _) = MenuLayout.SliderRange(action);
            // Dimmed and locked while a parent (or the switch it tunes) is OFF.
            var active = !Locked(action);
            if (Sliders.TryGetValue(action, out var slider) && !slider.Get<bool>("isDisposed"))
            {
                try
                {
                    slider.Set("visible", working);
                    if (working && action != RangeAction && Math.Abs(slider.Get<double>("value") - (SliderValue(action) - min)) >= 0.5) slider.Set("value", (double)(SliderValue(action) - min));
                    slider.Set("grayed", !active);
                    slider.Set("touchable", active);
                }
                catch (Exception ex) { Compatibility.Block(action, ex, () => DisposeSlider(action)); working = false; }
            }
            var blocked = SliderBlocked[action];
            blocked.Set("visible", tab && !working);
            ToggleBackgrounds[action].Set("grayed", true);
            if (tab && !working) RowText(blocked, action, ModText.Text(MenuLayout.SliderLabel(action)), ModText.Closed(false), look: RowLook.Closed);
            Labels[action].Set("visible", working);
            Labels[action + "Value"].Set("visible", working);
            Labels[action + "Value"].Set("text", action == RangeAction ? ModText.ThanksRangeValue(RangeTenths().Lo, RangeTenths().Hi) : MenuLayout.Percent(SliderValue(action)));
        }
    }

    // NativeUi.StyleTitle copies the native title format from a freshly created template button, which costs about
    // half a millisecond; Refresh runs on every open and every change for ~70 controls. Copy the format once per
    // control and size, then only swap the text (ModFont.Tick follows text changes for the font fallback).
    // A settings row: its name at the left; an ON/OFF setting (state null) shows the switch track, any other its state
    // as text at the right, before a dropdown's arrow. The update row can instead show pills on a second line and a
    // capsule button at the right.
    private static void RowText(RuntimeObject button, string action, string title, string? state, Pills? pills = null, CapsuleMode? capsule = null, RowLook look = RowLook.Plain)
    {
        var row = SettingRows[button.Pointer];
        Title(button, title, MenuLayout.TextSize(action));
        var dropdown = MenuLayout.IsDropdown(action);
        var layout = (state == null && capsule == null, capsule != null, pills != null, look, look == RowLook.Plain && !dropdown ? null : state);
        if (row.Value.Get("text")?.String() != (state ?? "")) row.Value.Set("text", state ?? "");
        if (row.Layout != layout)
        {
            row.Layout = layout;
            if (row.Look != look)
            {
                button.SetField("_downEffect", look == RowLook.Plain ? 1 : 0); // Nothing to press.
                if (Labels.TryGetValue("Arrow." + action, out var arrow)) arrow.Set("visible", look == RowLook.Plain);
                if (look == RowLook.Plain) ClearLook(row);
                row.Look = look;
            }
            if (look != RowLook.Plain) { LayLook(row, action, look, state!); return; }
            float width = button.Get<float>("width"), height = button.Get<float>("height"), text = MenuLayout.TextX(action) + (GitHubRow(action) ? LinkMark + LinkGap : 0);
            if (row.Switch && row.Ring == null)
            {
                var (tw, th) = MenuLayout.TrackSize(action);
                var r = th / 2 + 3;
                row.Ring = Shape(button, width - MenuLayout.TrackInset(action) - tw - 3, height / 2 - r,
                    tw + 6, th + 6, Color.clear, r, r, r, r, 2, TabInk);
            }
            var label = button.Call("GetChild", "title")!;
            var right = dropdown ? 46f : 14f;
            var value = layout.Item1 || layout.Item2 || GitHubRow(action) ? 0 : (width - text - right) * 0.5f;
            if (dropdown && value > 0)
                value = MathF.Round(MenuLayout.ValueWidth(width - text - right - 8, FullWidth(label), FullWidth(row.Value)));
            var reserve = layout.Item1 ? MenuLayout.TrackSize(action).Width + MenuLayout.TrackInset(action) + 8 : layout.Item2 ? CapsuleWidth + 20 : right + value + 8;
            if (MenuLayout.InlineButtons.Any(inline => inline.Row == action) || GitHubRow(action)) reserve += InlineSize + InlineGap;
            if (row.Dots != null && (dropdown || layout.Item1 || layout.Item2))
                row.Dots.Set("x", Math.Min(311f, width - reserve - 88f));
            label.Call("SetXY", text, pills != null ? 5f : 0f);
            label.Call("SetSize", width - text - reserve, pills != null ? 32f : height);
            row.Value.Call("SetXY", width - right - value, 0f);
            row.Value.Call("SetSize", value, height);
            row.Update?.Strip.Set("visible", pills != null);
            row.Update?.Capsule.Set("visible", layout.Item2);
        }
        if (row.Update != null) ShowUpdateParts(row.Update, pills, capsule);
    }

    // Settings list text as drawn in the drafts: the dark template's face without its outline, shadow or dilation.
    internal static void Plain(RuntimeObject label, Color? color = null)
    {
        var format = label.Get("textFormat")!;
        format.SetField("outline", 0f);
        format.SetField("faceDilate", 0f);
        format.SetField("shadowOffset", Vector2.zero);
        if (color is { } fill) format.SetField("color", fill);
        label.Set("textFormat", format);
    }

    // The update row (channel switch draft 2, user-chosen 2026-11-01): pills on its second line (a check's result and time,
    // or the installed release, an arrow and the switch target, outlined only while it is still awaited) and a capsule
    // button at the right: Check Again with the native re-roll arrows, Switch with two mod arrows (yellow), or an inert
    // gray Waiting (the native stopwatch) or Checking (the re-roll arrows).
    private enum CapsuleMode { Check, Switch, Wait, Busy }
    private readonly record struct Pills(string First, string? Second, bool Arrow = false, bool Pending = false);
    private sealed class UpdateParts
    {
        internal readonly (RuntimeObject Fill, RuntimeObject Text)[] Pills = new (RuntimeObject, RuntimeObject)[2];
        internal RuntimeObject Strip = null!, Arrow = null!, Capsule = null!, CapsuleFill = null!, CapsuleText = null!, Swap = null!;
        internal RuntimeObject? Refresh, Clock;
        internal Color Dark;
        internal (Pills?, CapsuleMode?, bool)? Shown;
    }
    private const float CapsuleWidth = 112, PillHeight = 20;
    private static readonly Color PillLine = new(0.47f, 0.455f, 0.416f), PillWaitLine = new(0.6f, 0.58f, 0.53f);

    private static void AddUpdateParts(SettingRow row, float width, float height)
    {
        var button = row.Button;
        var parts = row.Update = new UpdateParts();
        var left = MenuLayout.TextX("Update");
        parts.Strip = NativeUi.Component(button, width - left - CapsuleWidth - 20, PillHeight);
        parts.Strip.Set("touchable", false);
        parts.Strip.Call("SetXY", left, 34f);
        parts.Strip.Call("SetPivot", 0f, 0.5f, false); // Shrinks toward its left edge and middle (RowText).
        for (var i = 0; i < 2; i++)
        {
            var fill = Shape(parts.Strip, 0, 0, 40, PillHeight, Color.white, 10f, 10f, 10f, 10f, 1.5f, PillLine);
            var text = NativeUi.Label(parts.Strip, "", 0, 0, 24, PillHeight, 14);
            text.Set("singleLine", true);
            GameUi.StyleText(text, 14, align: 0);
            Plain(text);
            text.Set("verticalAlign", 1);
            parts.Pills[i] = (fill, text);
        }
        parts.Dark = parts.Pills[0].Text.Get("textFormat")!.Field<Color>("color");
        parts.Arrow = Arrow(parts.Strip, 12, false, LineText);
        parts.Capsule = NativeUi.Component(button, CapsuleWidth, 32);
        parts.Capsule.Set("touchable", false);
        parts.Capsule.Call("SetXY", width - 12 - CapsuleWidth, (height - 32) / 2);
        parts.CapsuleFill = Shape(parts.Capsule, 0, 0, CapsuleWidth, 32, RowOn, 16f, 16f, 16f, 16f, 2.5f, Color.black);
        parts.Refresh = NativeUi.Icon(parts.Capsule, "重新随机", 11, 7, 19);
        parts.Clock = NativeUi.Icon(parts.Capsule, "时间", 10, 6, 20);
        parts.Swap = NativeUi.Component(parts.Capsule, 18, 17);
        parts.Swap.Set("touchable", false);
        parts.Swap.Call("SetXY", 11f, 8f);
        Arrow(parts.Swap, 18, false, Color.black);
        Arrow(parts.Swap, 18, true, Color.black).Call("SetXY", 0f, 7f);
        parts.CapsuleText = NativeUi.Label(parts.Capsule, "", 34, 0, CapsuleWidth - 42, 32, 16);
        parts.CapsuleText.Set("singleLine", true);
        parts.CapsuleText.Set("autoSize", 3);
        GameUi.StyleText(parts.CapsuleText, 16, align: 0);
        Plain(parts.CapsuleText);
        parts.CapsuleText.Set("verticalAlign", 1);
    }

    private static void ShowUpdateParts(UpdateParts parts, Pills? pills, CapsuleMode? mode)
    {
        var shown = (pills, mode, ModText.Korean);
        if (parts.Shown == shown) return;
        parts.Shown = shown;
        if (pills is { } p)
        {
            var x = 0f;
            for (var i = 0; i < 2; i++)
            {
                var (fill, text) = parts.Pills[i];
                var label = i == 0 ? p.First : p.Second;
                fill.Set("visible", label != null);
                text.Set("visible", label != null);
                if (label == null) continue;
                if (i == 1 && p.Arrow) { parts.Arrow.Call("SetXY", x + 1, PillHeight / 2 - 5); x += 18; }
                var pending = i == 1 && p.Pending;
                SmoothShape.Restyle(fill, pending ? new Color(1f, 1f, 1f, 0f) : Color.white, 1.5f, pending ? PillWaitLine : PillLine);
                Plain(text, pending ? LineText : parts.Dark);
                text.Set("text", label);
                var width = text.Get<float>("textWidth") + 16;
                text.Call("SetSize", width - 16, PillHeight);
                text.Call("SetXY", x + 8, 0f);
                fill.Call("SetSize", width, PillHeight);
                fill.Call("SetXY", x, 0f);
                x += width + 6;
            }
            parts.Arrow.Set("visible", p.Arrow && p.Second != null);
            // Date versions in the channel switch role ("비공개 베타 2026.11.1-beta.2 → 릴리즈 2026.11.1", about 355 wide at 14)
            // can outgrow the strip before the capsule: the pills shrink to fit, as long labels shrink elsewhere.
            var room = parts.Strip.Get<float>("width");
            var scale = x - 6 > room ? room / (x - 6) : 1f;
            if (Math.Abs(parts.Strip.Get<float>("scaleX") - scale) > 0.001f) parts.Strip.Call("SetScale", scale, scale);
        }
        if (mode is { } m)
        {
            var active = m is CapsuleMode.Check or CapsuleMode.Switch;
            var ink = active ? Color.black : LineText;
            SmoothShape.Restyle(parts.CapsuleFill, active ? RowOn : ChildOff, 2.5f, active ? Color.black : PillWaitLine);
            parts.Refresh?.Set("visible", m is CapsuleMode.Check or CapsuleMode.Busy || m == CapsuleMode.Wait && parts.Clock == null);
            parts.Refresh?.Set("color", ink);
            parts.Clock?.Set("visible", m == CapsuleMode.Wait);
            parts.Clock?.Set("color", ink);
            parts.Swap.Set("visible", m == CapsuleMode.Switch);
            Plain(parts.CapsuleText, active ? parts.Dark : LineText);
            parts.CapsuleText.Set("text", ModText.CapsuleLabel(m == CapsuleMode.Check, m == CapsuleMode.Switch, m == CapsuleMode.Wait));
        }
    }

    // A small arrow of mod bars, 10 high: a shaft and a two-bar head, pointing right or left.
    private static RuntimeObject Arrow(RuntimeObject parent, float length, bool left, Color color)
    {
        var arrow = NativeUi.Component(parent, length, 10);
        arrow.Set("touchable", false);
        Shape(arrow, 0, 3.8f, length, 2.4f, color, 1.2f, 1.2f, 1.2f, 1.2f);
        var tip = left ? 0f : length;
        foreach (var up in new[] { true, false })
        {
            // Each head bar is 7 long at 40 degrees, its outer end on the tip.
            var bar = Shape(arrow, tip + (left ? 2.68f : -2.68f) - 3.5f, 5f + (up ? -2.25f : 2.25f) - 1.2f, 7, 2.4f, color, 1.2f, 1.2f, 1.2f, 1.2f);
            bar.Call("SetPivot", 0.5f, 0.5f, false);
            bar.Set("rotation", up ^ left ? 40f : -40f);
        }
        return arrow;
    }

    // Dropdown arrow: two short black bars in a V, turned over while the list opens upward.
    private static RuntimeObject Chevron(RuntimeObject parent, float x, float centerY)
    {
        var chevron = NativeUi.Component(parent, 16, 9);
        chevron.Set("touchable", false);
        chevron.Call("SetPivot", 0.5f, 0.5f, false);
        chevron.Call("SetXY", x, centerY - 4.5f);
        foreach (var (mid, angle) in new[] { (4f, 40f), (12f, -40f) })
        {
            var bar = Shape(chevron, mid - 5.5f, 4.5f - 1.6f, 11, 3.2f, Color.black, 1.6f, 1.6f, 1.6f, 1.6f);
            bar.Call("SetPivot", 0.5f, 0.5f, false);
            bar.Set("rotation", angle);
        }
        return chevron;
    }

    private static readonly Dictionary<IntPtr, (string Text, int Size)> Titles = new();
    private static void Title(RuntimeObject button, string text, int size = 26)
    {
        if (Titles.TryGetValue(button.Pointer, out var last))
        {
            // Already carries the native format: a size change only resizes (StyleTitle's own size step).
            if (last.Text != text) button.Set("title", text);
            if (last.Size != size) GameUi.StyleText(button.Call("GetChild", "title")!, size, SettingRows.ContainsKey(button.Pointer) ? 0 : 1);
            Titles[button.Pointer] = (text, size);
            return;
        }
        NativeUi.StyleTitle(button, text, size);
        if (SettingRows.ContainsKey(button.Pointer))
        {
            // Settings rows: the dark text of the slider labels, at the left (draft A).
            var label = button.Call("GetChild", "title")!;
            GameUi.StyleText(label, size, align: 0);
            NativeUi.InheritText(label, dark: false);
            Plain(label, GitHubRow(Controls[button.Pointer].Action) ? IssueYellow : null);
            label.Set("verticalAlign", 1);
        }
        Titles[button.Pointer] = (text, size);
    }

    private static void Refresh()
    {
        foreach (var (button, action) in Controls.Values)
        {
            button.Set("visible", action == "SearchClear" ? _query.Length > 0 : MenuLayout.FixedControl(action) || Shown(action));
            if (MenuLayout.IsSlider(action)) continue; // Sliders and their unavailable switches are refreshed below.
            var role = action == "Update" ? UpdateRole() : action;
            if (action == "Update") button.Set("grayed", false);
            if (action is "SettingsSave" or "SettingsLoad" or "SettingsReset")
            {
                var savedAt = SettingsBackup.SavedAt(SettingsBackup.Folder);
                var armed = action == "SettingsLoad" && Time.unscaledTime < _loadArmedUntil || action == "SettingsReset" && Time.unscaledTime < _resetArmedUntil;
                var missing = action == "SettingsLoad" && savedAt == null;
                button.Set("grayed", missing); ToggleBackgrounds[action].Set("grayed", missing);
                var state = action == _failedBackup ? ModText.Text(action == "SettingsSave" ? "보관 실패" : "불러오기 실패")
                    : action == "SettingsSave" && savedAt != null ? savedAt.Value.ToString("MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture)
                    : missing ? ModText.Text("먼저 지금 보관을 누르세요") : armed ? ModText.Text("한 번 더 누르세요") : "";
                RowText(button, action, ModText.Text(MenuLayout.Help(action).Title), state);
                continue;
            }
            if (action is "IssueReport")
            {
                RowText(button, action, ModText.Text(MenuLayout.Help(action).Title), "");
                continue;
            }
            if (action is "DiagnosticsCollect" or "ReplayRestore")
            {
                var busy = action == "DiagnosticsCollect" ? DiagnosticActions.Busy : ReplayKeeper.RestoreBusy || !Compatibility.Allowed(ReplayKeeper.Feature);
                button.Set("grayed", busy); ToggleBackgrounds[action].Set("grayed", busy);
                RowText(button, action, ModText.Text(MenuLayout.Help(action).Title), action == "DiagnosticsCollect" ? DiagnosticActions.Status : "");
                if (action == "ReplayRestore") (_replayBadge ??= new ReplayBadge(button)).Show(ReplayDisplay);
                continue;
            }
            if (action is "UpdateAuth" or "UpdateSignOut")
            {
                var enabled = action == "UpdateAuth" ? Plugin.UpdateSession?.CanConnect == true : Plugin.UpdateSession?.CanSignOut == true;
                ToggleBackgrounds[action].Set("grayed", !enabled);
                RowText(button, action, ModText.SessionTitle(action), "");
                continue;
            }
            if (role is "UpdateChannel" or "UpdateCheck" or "UpdateDownload")
            {
                var installed = Plugin.Automatic.Snapshot is { RequiresTransition: true, InstalledChannel.Length: > 0 } snapshot ? snapshot.InstalledChannel : null;
                var state = role == "UpdateChannel" ? ModText.ChannelName(Plugin.Updates.Channel.ToString()) + (installed == null ? "" : ModText.InstalledChannelSuffix(installed)) : "";
                ToggleBackgrounds[action].Set("grayed", false);
                if (role == "UpdateCheck")
                {
                    var (first, second) = ModText.CheckPills(Plugin.Updates.Result, DateTimeOffset.Now);
                    if (ManualInstallNotice.Target != null) first = ModText.ManualInstallStatus;
                    RowText(button, action, ModText.Text(MenuLayout.Help(role).Title), "", new Pills(first, second), CapsuleMode.Check);
                }
                else RowText(button, action, ModText.Text(MenuLayout.Help(role).Title), state);
                continue;
            }
            if (role == "UpdateSwitch")
            {
                // Installed release -> target; while no target is offered yet the row waits (no release) or checks.
                var confirmable = UpdateNotificationUi.CanConfirmTransition;
                var waiting = Plugin.Automatic.TransitionWaiting;
                var snapshot = Plugin.Automatic.Snapshot;
                var target = confirmable && Plugin.Updates.Result.Release is { } candidate ? ModText.ChannelName(Plugin.Updates.Channel.ToString()) + " " + candidate.Version : null;
                button.Set("grayed", false); ToggleBackgrounds[action].Set("grayed", false);
                RowText(button, action, ModText.Text(MenuLayout.Help(role).Title), "",
                    new Pills(ModText.InstalledPill(snapshot.InstalledChannel, snapshot.InstalledVersion.Length > 0 ? snapshot.InstalledVersion : Plugin.Version),
                        ModText.SwitchState(snapshot.RequiresTransition, waiting, target), Arrow: true, Pending: target == null),
                    confirmable ? CapsuleMode.Switch : waiting ? CapsuleMode.Wait : CapsuleMode.Busy);
                continue;
            }
            if (role == "UpdateApply")
            {
                ToggleBackgrounds[action].Set("grayed", false);
                RowText(button, action, ModText.Text(MenuLayout.Help(role).Title), ModText.AutomaticStatus(Plugin.Automatic.Status, Plugin.Automatic.TransitionWaiting));
                continue;
            }
            if (role is "UpdateGet" or "UpdateCancel")
            {
                var available = role == "UpdateGet" ? Plugin.Automatic.CanDownload || Plugin.Automatic.CanReactivate || Plugin.Automatic.CanRecheck : Plugin.Automatic.CanCancel;
                button.Set("grayed", !available); ToggleBackgrounds[action].Set("grayed", !available);
                RowText(button, action, role == "UpdateGet" && Plugin.Automatic.CanReactivate ? ModText.Korean ? "다시 사용" : "Re-enable Updates" : role == "UpdateGet" && Plugin.Automatic.CanRecheck ? ModText.Korean ? "상태 다시 확인" : "Recheck Installation" : ModText.Text(MenuLayout.Help(role).Title),
                    role == "UpdateGet" && ManualInstallNotice.Target != null ? ModText.ManualInstallStatus : ModText.AutomaticStatus(Plugin.Automatic.Status, Plugin.Automatic.TransitionWaiting));
                continue;
            }
            if (action == "Language")
            {
                ToggleBackgrounds[action].Set("grayed", false);
                RowText(button, action, ModText.Text("언어"), ModText.LanguageState);
                continue;
            }
            if (ToggleBackgrounds.TryGetValue(action, out var background))
            {
                var enabled = ToggleEnabled(action);
                var blocked = !Compatibility.Allowed(action);
                var title = MenuLayout.Help(action).Title;
                var state = action == "NameStyle" ? MenuLayout.OptionLabel(action, NamesMode) : null;
                if (action == "InputAttention") state = InputAttentionState.Label(Plugin.InputAttention.Value);
                if (action == "GroupHand") state = MenuLayout.OptionLabel(action, Plugin.GroupHand.Value ? "Click" : "Native");
                if (action == "WalkDirection") state = MenuLayout.OptionLabel(action, MenuLayout.WalkDirectionMode(Plugin.WalkDirection.Value));
                if (action == "IndicatorDisplay") state = MenuLayout.OptionLabel(action, Plugin.IndicatorDisplay.Value);
                if (action == "AutoUpdate") state = MenuLayout.OptionLabel(action, AutoUpdateMode());
                if (action == "FightPipStart") state = MenuLayout.OptionLabel(action, StartMode);
                if (action == "FightPipOwnStart") state = MenuLayout.OptionLabel(action, OwnStartMode);
                if (action is "CardAdviceAttack" or "CardAdviceDefend") state = MenuLayout.OptionLabel(action, AimMode(action));
                if (action == "KoShownTarget") state = MenuLayout.OptionLabel(action, TargetMode);
                // Gray only the switch and bar: OFF remains fully clickable and hoverable.
                background.Set("grayed", blocked || !enabled);
                if (blocked) RowText(button, action, ModText.Text(title), ModText.Closed(MenuLayout.IsChip(action)), look: RowLook.Closed);
                else if (MenuLayout.IsStatus(action)) RowText(button, action, ModText.Text(title), ModText.Text("적용됨"), look: RowLook.Active);
                else RowText(button, action, ModText.Text(title), state == null ? null : ModText.Text(state));
                continue;
            }
        }
        RefreshSliders();
        // Beta sign-in rows exist only for the Beta channel.
        var beta = Plugin.UpdateChannel.Value == "Beta";
        foreach (var (button, action) in Controls.Values)
            if (action is "UpdateAuth" or "UpdateSignOut") button.Set("visible", Shown(action) && beta);
        foreach (var (parts, parent) in Trays)
            foreach (var part in parts)
            {
                part.Set("visible", TrayShown(parent) && (parent != "UpdateChannel" || beta));
                part.Set("alpha", ToggleEnabled(parent) ? 1f : 0.5f);
            }
        for (var i = 0; i < SectionHeaders.Count; i++) SectionHeaders[i].View.Set("visible", SectionShown(i));
        // Child pills follow their switches only in the next tick; sync them first, or the other tab's pills
        // (Player List Tab's are low in the feature list) stretch this tab's scroll height.
        PaintRows(refresh: true);
        var bottom = 0f;
        for (var i = 0; i < _settingsContent!.Get<int>("numChildren"); i++)
        {
            var child = _settingsContent.Call("GetChildAt", i)!;
            if (!child.Get<bool>("visible")) continue;
            var size = new Vector2(child.Get<float>("width"), child.Get<float>("height"));
            var corner = child.Field<bool>("_pivotAsAnchor")
                ? new Vector2(size.x * (1 - child.Get<float>("pivotX")), size.y * (1 - child.Get<float>("pivotY"))) : size;
            var global = child.Call("LocalToGlobal", corner)!.Value<Vector2>();
            bottom = Math.Max(bottom, _settingsContent.Call("GlobalToLocal", global)!.Value<Vector2>().y);
        }
        _settingsContent.Set("height", MenuLayout.ContentHeight(bottom));
        _settingsView!.Call("EnsureBoundsCorrect");
        UpdateDropdownArrows();
    }
}

[HarmonyPatch(typeof(EventSystem), "Update")]
internal static class EventSystemUpdatePatch
{
    [HarmonyPrepare]
    private static bool Prepare() => Plugin.RequireHook(typeof(EventSystem), "Update", typeof(void));
    [HarmonyPostfix]
    private static void Postfix() { DiagnosticHub.ObserveHook(DiagnosticHook.CoreUi); ModUi.Tick(); }
}
