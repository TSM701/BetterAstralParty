using UnityEngine;

namespace BetterAstralParty;

// Public, already-synchronised data only. Never opens the player-info window (which can send an RPC).
internal static class BattleStatusUi
{
    internal const string CounterFeature = "CounterIndicators";
    private static readonly List<Row> Rows = new();
    private static IntPtr _logicClass, _battleClass, _helperClass, _commonClass, _parent, _stageClass;
    private static RuntimeObject? _fight, _ui;
    private static RuntimeObject? _played; // The played cards' part while this mod batches it.
    private static Tooltip? _tooltip;
    private static float _scanAt, _hoverAt, _tipRefreshAt;
    private static float _rootWidth, _rootHeight, _uiWidth, _uiHeight;
    private static string _tipText = "";
    private static IntPtr _hovered;
    private static bool _handTip;
    private static bool _struck; // The shown fight's attack has begun.
    private static int _difficulty;
    private static Camera? _camera;
    // One owned counter icon per fight actor (user-requested 2026-11-15 for the attacker too).
    private static readonly CounterMark AttackerCounter = new(true), DefenderCounter = new(false);

    // One shown effect of the scan at hand; Change is what it alone changes in this hit's damage, Unknown that the combat model does not
    // count it although it is at work.
    private readonly record struct Effect(RuntimeObject Data, bool Property, int Id, int Progress, int Rounds, int Change, bool Unknown);
    private static readonly List<Effect> Found = new();

    // The development menu's fakeBuffs (user-requested 2026-12-23): each press fills both rows up to the next number of effects, the
    // last takes the fakes away. The numbers are where the layout changes: 2 lines, full lines, the last at full size, the most in
    // the smaller one. A fake is a Buff object of our own that only the icons read; no actor holds it and no calculation sees it.
    private static readonly int[] FakeSteps = { 0, 4, 8, 13, 26 };
    // The first four hold each look: plain, a count with turns, a "?" with turns, turns alone.
    private static readonly (int Id, int Stacks, int Rounds)[] FakeBuffs =
    {
        (10671302, 0, 0), (1291202, 3, 2), (20001, 0, 1), (8000001, 0, 1), (5010001, 2, 0), (10013, 4, 0), (1060101, 0, 2), (10014, 15, 0), (3080101, 0, 1),
        (5009901, 2, 0), (6020102, 0, 0), (10012, 3, 0), (5008802, 0, 0), (10008, 2, 0), (5010201, 1, 0), (20004, 0, 0), (2000801, 0, 2), (5007502, 0, 0),
        (3010102, 0, 0), (5005301, 0, 0), (5009801, 3, 0), (10430101, 0, 10), (10651101, 3, 0), (5008702, 2, 0), (10721101, 4, 0), (10007, 0, 0),
    };
    private static readonly RuntimeObject?[] Fakes = new RuntimeObject?[FakeBuffs.Length];
    private static int _fake;

    private static void StepFakes()
    {
        if (!Plugin.StatusEffects.Value || !DevMenu.Pressed("fakeBuffs")) return;
        _fake = (_fake + 1) % FakeSteps.Length;
        _scanAt = 0;
        Plugin.Diagnostics.Write("battle.fakeBuffs=" + FakeSteps[_fake]);
        DevMenu.Note(ModText.DevMenuFakeBuffs(FakeSteps[_fake]));
    }

    private static RuntimeObject? Fake(int index)
    {
        if (Fakes[index] is { } made) return made;
        var (id, stacks, rounds) = FakeBuffs[index];
        // The native icon logs an error for a buff without a picture, and the game's errors go to its publisher.
        if (RuntimeObject.StaticCall(_helperClass, "GetBuffConfigure", id)?.Get("Icon")?.String() is not { Length: > 0 }) return null;
        var buff = RuntimeObject.New(RuntimeObject.FindClass("party.model", "Buff"));
        buff.Set("BuffId", id);
        buff.Set("Progress", stacks);
        buff.Set("KeepRound", rounds);
        return Fakes[index] = buff;
    }

    // An effect's place: an instance of the native icon with its picture made sharp (BuffArt), its count and turns where the game has
    // them, and for an effect the combat model does not count a "?" in the one corner neither number uses, made when first needed.
    private sealed class Slot
    {
        internal readonly RuntimeObject Icon;
        private readonly BuffArt _art;
        private readonly RuntimeObject _parent, _count, _turns;
        private readonly float _scale, _countScale, _countBottom, _turnsScale, _turnsRight;
        private RuntimeObject? _question;
        private (bool, int, int, int)? _effect;
        private bool _asked;
        private float _rowScale = 1;
        internal Effect Shown;
        internal float X { get; private set; }
        internal float Y { get; private set; }
        internal bool Visible { get; private set; }

        internal Slot(RuntimeObject parent)
        {
            _parent = parent;
            Icon = NativeUi.Create("Common_Internal", "Button_Buff")
                ?? throw new InvalidOperationException("공식 버프 아이콘 준비 대기");
            Icon.Set("opaque", true);
            Icon.Set("visible", false);
            _scale = BattleStatusLayout.IconSize / Math.Max(Icon.Get<float>("width"), Icon.Get<float>("height"));
            Icon.Call("SetScale", _scale, _scale);
            _art = new BuffArt(Icon.Field("loader_Icon")!);
            _count = Icon.Field("txt_Num")!;
            _turns = Icon.Field("txt_Round")!;
            _countScale = _count.Get<float>("scaleX");
            _countBottom = _count.Get<float>("y") + _count.Get<float>("height") * _countScale;
            _turnsScale = _turns.Get<float>("scaleX");
            _turnsRight = _turns.Get<float>("x") + _turns.Get<float>("width") * _turnsScale;
            parent.Call("AddChild", Icon);
        }

        internal void Show(Effect effect, (float X, float Y) cell, float rowScale)
        {
            Shown = effect;
            float x = cell.X + BattleStatusLayout.IconInset, y = cell.Y + (BattleStatusLayout.Height - BattleStatusLayout.IconSize) / 2;
            var moved = X != x || Y != y;
            if (moved) { (X, Y) = (x, y); NativeUi.Position(Icon, x, y, _scale); }
            SetVisible(true);
            if (effect.Unknown && _question == null) { _question = NoteUi.Badge(_parent, 0f, 0f, 9f); moved = true; }
            if (_rowScale != rowScale)
            {
                // The numbers keep their size in the smaller row, and their corners: the count its lower left, the turns their upper right.
                _rowScale = rowScale;
                moved = true;
                float count = _countScale / rowScale, turns = _turnsScale / rowScale;
                _count.Call("SetScale", count, count);
                _count.Call("SetXY", _count.Get<float>("x"), _countBottom - _count.Get<float>("height") * count);
                _turns.Call("SetScale", turns, turns);
                _turns.Call("SetXY", _turnsRight - _turns.Get<float>("width") * turns, _turns.Get<float>("y"));
            }
            if (moved && _question != null)
            {
                var size = rowScale < 1 ? 1.2f : 1f; // 16 wide on the smaller icons, not 13.
                _question.Call("SetScale", size, size);
                _question.Call("SetXY", x + 1, y + 1);
            }
            if (_asked != effect.Unknown) { _asked = effect.Unknown; _question!.Set("visible", _asked); }
            var state = (effect.Property, effect.Id, effect.Progress, effect.Rounds);
            if (_effect == state) { _art.Tick(); return; }
            _effect = state;
            if (effect.Property) Icon.Call("RefreshProperty", effect.Data, false); // No reactive subscriptions.
            else Icon.Call("RefreshBuff", effect.Data);
            NativeUi.OutlineTree(Icon);
            Icon.SetField("data", BattleStatusLayout.Counters(effect.Progress, effect.Rounds, effect.Property));
            _art.Show(Icon.Field("BuffConfig")?.Get("Icon")?.String() ?? "");
        }

        internal void Hide()
        {
            if (!Visible) return;
            SetVisible(false);
            if (_asked) { _asked = false; _question!.Set("visible", false); }
            _effect = null;
        }

        private void SetVisible(bool visible)
        {
            if (Visible == visible) return;
            Visible = visible;
            Icon.Set("visible", visible);
        }

        // Another fighter's effects are read anew, whatever they have in common.
        internal void Forget() => _effect = null;
    }

    private sealed class Row
    {
        internal readonly RuntimeObject Panel, Hand, HandArea;
        private readonly RuntimeObject _icons, _frame;
        private readonly NativeUi.Surface _background;
        private readonly CheckerGround? _checker;
        private (float, float)? _framed;
        internal readonly List<Slot> Slots = new();
        internal RuntimeObject ActorUi;
        internal readonly bool Attacker;
        private IntPtr _player;
        private bool _hasData;
        internal bool NeedsData => !_hasData || _hpDisplay == null;
        internal bool Visible;
        private int _inputOrder;

        internal void UpdateInputOrder(int step)
        {
            // Cards always lie over the row. Until the dice it stays below the window's SHOWTIME (com_Show, shown in step 2) and its
            // hand (com_Card, step 3), which takes every hit there; from the dice on it lies over all but the played cards
            // (com_value, the window's last part; user-reported 2026-12-24: a second line covered them).
            var order = BattleStatusLayout.RowInputOrder(step);
            if (_inputOrder == order) return;
            _inputOrder = order;
            var parent = Panel.Get("parent")!;
            var part = parent.Call("GetChildIndex", parent.Field(order == 0 ? "com_Show" : "com_value")!)!.Value<int>();
            // The row is taken out before it goes in, so a part behind it has moved down by one.
            parent.Call("SetChildIndex", Panel, parent.Call("GetChildIndex", Panel)!.Value<int>() < part ? part - 1 : part);
        }
        private RuntimeObject? _hp, _hpDisplay, _hpHeart;
        private Vector3 _hpEdge;
        private (int Places, int Lines, float Width, float Height, float Scale) _grid;
        private bool _empty;
        private string _handText = "";
        private (float X, float Y, float Scale)? _position; // At rest.
        private (float X, float Y, float Scale, float Alpha)? _drawn;
        private readonly RowShow _show = new();
        internal bool Leaving => _show.Leaving;

        internal Row(RuntimeObject parent, RuntimeObject actor, bool attacker)
        {
            ActorUi = actor.Field("_UI")!; Attacker = attacker;
            Panel = NativeUi.Component(parent, BattleStatusLayout.CardWidth, BattleStatusLayout.Height);
            try
            {
                Panel.Set("opaque", true);
                Panel.Set("visible", false);
                // The fight window sorts all it holds by the bounds of the moment (Container.DoFairyBatching), so parts of a card
                // at rest could slip between the row's own and lie under them once it grows. A batch of its own keeps them out.
                Panel.Set("fairyBatching", true);
                // Prepare during the intro, but keep its full-screen movie above our private rows.
                parent.Call("SetChildIndex", Panel, parent.Call("GetChildIndex", parent.Field("com_Show")!)!.Value<int>());
                // Under the outline alone; the tooltip keeps the plain ground for its words.
                _checker = CheckerGround.Create(Panel, BattleStatusLayout.CardWidth, BattleStatusLayout.Height, attacker);
                _background = new NativeUi.Surface(Panel, BattleStatusLayout.CardWidth, BattleStatusLayout.Height, fill: _checker == null ? Ground : new Color(0f, 0f, 0f, 0f));
                HandArea = NativeUi.Component(Panel, BattleStatusLayout.CardWidth, BattleStatusLayout.Height);
                NativeUi.Icon(HandArea, "Com_Icon_Card", 8, 12, 28);
                Hand = NativeUi.Label(HandArea, "", 37, 10, 37, 32, 23, dark: true);
                _icons = NativeUi.Component(Panel, 0, 0);
                // Under the icons: it goes round the picture, and a number at the icon's edge lies over it.
                const float side = BattleStatusLayout.IconSize + 4;
                _frame = SmoothShape.Create(_icons, 0f, 0f, side, side, new Color(0f, 0f, 0f, 0f), 9f, 9f, 9f, 9f, 3f, new Color32(255, 214, 0, 255));
                _frame.Set("visible", false);
            }
            catch { GameUi.Dispose(Panel); throw; }
        }

        internal RuntimeObject? Player => ActorUi.Field(Attacker ? "attackerData" : "defenderData");

        internal void Refresh(RuntimeObject? opponent)
        {
            _background.Refresh();
            _checker?.Refresh();
            var player = Player;
            var container = player?.Get("buffContainer");
            _hasData = false;
            if (player == null || container == null) { SetVisible(false); return; }
            _hasData = true;
            if (_player != player.Pointer) { _player = player.Pointer; foreach (var slot in Slots) slot.Forget(); }
            var hp = ActorUi.Field(Attacker ? "com_Attack" : "com_Defend")?.Field("txt_Life");
            if (_hp?.Pointer != hp?.Pointer)
            {
                _hp = hp;
                _hpDisplay = hp?.Get("displayObject");
                // Fight_Com_Defenser/n0 is the native heart; n27 has extra background padding.
                _hpHeart = Attacker ? null : hp?.Get("parent")?.Call("GetChild", "n0");
            }
            if (hp != null)
            {
                var textX = hp.Get<float>("x");
                _hpEdge = new Vector3(BattleStatusLayout.HpEdgeX(Attacker, textX, hp.Get<float>("width"),
                    _hpHeart?.Get<float>("x") ?? textX), hp.Get<float>("height"), 0);
            }
            // Same public filter as the official detail window, including public property effects.
            var shown = container.Call("GetShowBuffs", player, false)!;
            var buffs = shown.Field("Item1")!;
            var properties = shown.Field("Item2")!;
            var propertyCount = properties.Get<int>("Count");
            var showHand = Plugin.StatusHand.Value;
            if (HandArea.Get<bool>("visible") != showHand) HandArea.Set("visible", showHand);
            // The effects that change this hit's damage come first (the tooltip says by how much), then those the combat model does not count, the others in the game's order.
            Found.Clear();
            int changing = 0, unknown = 0;
            if (Plugin.StatusEffects.Value)
            {
                for (var i = 0; i < propertyCount; i++) Add(properties.Call("get_Item", i)!, true);
                var buffCount = buffs.Get<int>("Count");
                for (var i = 0; i < buffCount; i++) Add(buffs.Call("get_Item", i)!, false);
                for (var i = 0; i < FakeBuffs.Length && Found.Count < FakeSteps[_fake]; i++) if (Fake(i) is { } fake) Add(fake, false);
            }
            var count = Found.Count;
            _empty = !showHand && count == 0;
            var grid = BattleStatusLayout.Grid(count, showHand);
            if (_grid != grid)
            {
                _grid = grid;
                Panel.Call("SetSize", grid.Width, grid.Height);
                _background.Resize(grid.Width, grid.Height);
                _checker?.Resize(grid.Width, grid.Height, grid.Scale);
                HandArea.Call("SetXY", Attacker ? grid.Width - BattleStatusLayout.EdgePadding - BattleStatusLayout.CardWidth : BattleStatusLayout.EdgePadding, 0f);
            }
            var cards = player.Get("cardContainer");
            var hand = cards == null ? "—" : cards.Get<int>("CardCount").ToString();
            if (_handText != hand) { _handText = hand; Hand.Set("text", hand); }
            while (Slots.Count < count) Slots.Add(new Slot(_icons));
            for (var i = 0; i < Slots.Count; i++)
                if (i < count) Slots[i].Show(Found[i], BattleStatusLayout.Cell(i, grid.Places, grid.Width, Attacker, showHand), grid.Scale);
                else Slots[i].Hide();
            Found.Clear();
            // Moving a place or a picture that loads late sorts nothing anew, and by the old bounds a mark could lie under its icon.
            Panel.Call("InvalidateBatchingState", true);

            void Add(RuntimeObject data, bool property)
            {
                var id = property ? data.Field<int>("buffId") : data.Get<int>("BuffId");
                var progress = property ? data.Field("property")!.Get<int>("Value") : data.Get<int>("Progress");
                var delay = property ? 0 : data.Get<int>("DelayRound");
                var change = PublicCombatEffects.Change(Attacker, property, id, progress, delay, player, opponent);
                // A second icon of an effect adds nothing, but for Berserk (PublicCombatEffects.Read).
                for (var k = 0; k < changing && change != 0 && id != 2000801; k++) if (Found[k].Id == id) change = 0;
                var uncounted = change == 0 && delay <= 0 && !CombatBuffAudit.Counted(id);
                Found.Insert(change != 0 ? changing++ : uncounted ? changing + unknown++ : Found.Count,
                    new(data, property, id, progress, property ? 0 : data.Get<int>("KeepRound"), change, uncounted));
            }
        }

        // The yellow frame round the effect pointed at.
        internal void Frame(Slot? slot)
        {
            (float, float)? at = slot == null ? null : (slot.X, slot.Y);
            if (_framed == at) return;
            _framed = at;
            if (slot != null) _frame.Call("SetXY", slot.X - 2, slot.Y - 2);
            _frame.Set("visible", slot != null);
            Panel.Call("InvalidateBatchingState", true);
        }

        internal (float X, float Y) TipCorner =>
            BattleStatusLayout.TipCorner(_position!.Value.X, _position.Value.Y, _grid.Width * _position.Value.Scale, Attacker);

        private Vector2? HpAnchor()
        {
            if (!_hasData || _camera == null || !_camera.enabled || _hpDisplay == null || !GameUi.Visible(_hp)) return null;
            // HP is world-space FairyGUI. Use its display transform, but explicitly project through
            // PKMainCamera (LocalToRoot on this world UI can select the wrong render camera).
            return NativeUi.ProjectBattlePoint(_ui!, _hpDisplay, _hpEdge, _camera);
        }

        // Where the row rests; null while the HP does not show or there is nothing to say.
        private (float X, float Y, float Scale)? Place()
        {
            var anchor = HpAnchor();
            if (anchor == null || _empty) return null;
            var scale = _grid.Scale * BattleStatusLayout.RowScale(Math.Min(Plugin.UiScale.Value, _uiWidth / 1100f),
                anchor.Value.x, _grid.Width * _grid.Scale, _uiWidth, Attacker);
            return BattleStatusLayout.BelowHp(anchor.Value.x, anchor.Value.y, _grid.Width, _grid.Height, scale,
                _uiWidth, _uiHeight, Attacker);
        }

        // The row comes with the HP and leaves as the attack begins, until the stage's next fight (user-settled 2026-12-24): most special
        // attacks play over an HP that still counts as shown, and the row lay on top of them. RowShow has when it comes and goes.
        internal void Position(bool struck)
        {
            (float X, float Y, float Scale)? place = struck && !Visible ? null : Place(); // Away for the rest of the fight: nothing to follow.
            var motion = _show.Step(place != null && (Visible || !IntroPlays()), struck, Time.time); // Game time: the attack it makes room for runs in it.
            if (_show.Began is { } began) Plugin.Diagnostics.Write($"battle.row attacker={Attacker}; {began}");
            if (motion == null) { SetVisible(false); return; }
            _position = place ?? _position; // The cutscenes that do hide the HP do so at once: the row leaves from where it stood.
            var (x, y, scale) = _position!.Value;
            var (grown, alpha) = motion.Value;
            if (Attacker) x += _grid.Width * scale * (1 - grown);
            (float X, float Y, float Scale, float Alpha) drawn = (x, y, scale * grown, alpha);
            if (_drawn != drawn)
            {
                if (_drawn?.Alpha != alpha) Panel.Set("alpha", alpha);
                _drawn = drawn;
                Panel.Call("SetScale", drawn.Scale, drawn.Scale);
                Panel.Call("SetXY", x, y);
            }
            SetVisible(true);
        }

        // The game sets the stage up behind the fight's intro movie, which plays above the row and ends as its ring has opened: a row that
        // popped with the HP would be done before anyone sees it.
        private static bool IntroPlays() => GameUi.Visible(_ui!.Field("com_Show")!.Field("loader_Movie"));

        private void SetVisible(bool visible)
        {
            if (Visible == visible) return;
            Visible = visible;
            Panel.Set("visible", visible);
        }
    }

    internal static void Tick()
    {
        if (!Compatibility.Allowed("BattleStatus")) return;
        try
        {
            if (!Plugin.BattleStatus.Value || ModUi.IsOpen)
            {
                AttackerCounter.Quiet(Plugin.BattleStatus.Value); DefenderCounter.Quiet(Plugin.BattleStatus.Value);
                Clear(); return;
            }
            if (GameUi.HomeAvailable) RuntimeObject.RequireClasses("BattleStatus", ("GameLogic", "GameLogicManager"), ("Core.Scene", "BattleSceneController"), ("UI", "UIHelper"), ("UI", "CommonUIManager"));
            if (GameUi.Root == null) { Clear(); return; }
            if (_logicClass == IntPtr.Zero || _battleClass == IntPtr.Zero)
            {
                _logicClass = RuntimeObject.FindClass("GameLogic", "GameLogicManager");
                _battleClass = RuntimeObject.FindClass("Core.Scene", "BattleSceneController");
                _helperClass = RuntimeObject.FindClass("UI", "UIHelper");
                _commonClass = RuntimeObject.FindClass("UI", "CommonUIManager");
                if (_logicClass == IntPtr.Zero || _battleClass == IntPtr.Zero) return;
            }
            var logic = RuntimeObject.StaticField(_logicClass, "_inst");
            if (logic?.Get("fight")?.Field<bool>("fightStatus") != true) { Clear(); return; }
            var room = logic.Get("room")?.Get("curRoomInfo");
            var map = room?.Field("info")?.Get<int>("MapType") ?? 0;
            if (!VisibleCombatAdvisor.IsPve(map)) { Clear(); return; }
            var director = RuntimeObject.StaticField(_battleClass, "inst")?.Field("directorManager");
            // Spectators can see DEFENSE before their local FightWindow reaches a choice step.
            // Follow the world-space header every frame, independently of the slower buff scan.
            if (Plugin.CounterIcons.Value) UpdateCounter(director);
            else ClearCounter();
            // Counter icons take no input, so they stay while another window has focus (2026-11-15: in about a quarter of that
            // day's fights with counter stacks the game was unfocused for most of the fight and they showed none). The rows
            // take hover input and still wait for focus.
            if (!Application.isFocused) { ClearRows(); return; }
            // Both row parts off: no row, counter icons stay independent.
            if (!Plugin.StatusHand.Value && !Plugin.StatusEffects.Value) { ClearRows(); return; }
            // Do not spend another polling interval waiting to construct/bind the first spectator rows.
            if (Rows.Count != 2 || Rows[0].NeedsData || Rows[1].NeedsData || Time.unscaledTime >= _scanAt)
            {
                _scanAt = Time.unscaledTime + 0.2f;
                Scan(room!, map, director);
            }
            if (!GameUi.Visible(_fight)) { ClearRows(); return; }
            _rootWidth = GameUi.Root.Get<float>("width"); _rootHeight = GameUi.Root.Get<float>("height");
            _uiWidth = _ui!.Get<float>("width"); _uiHeight = _ui.Get<float>("height");
            var step = _ui.Field("step")!.Get<int>("selectedIndex");
            // The window goes back to step 2 in a fight's last second, so the step alone does not tell, nor may rows made anew just then miss it.
            if (step >= 4 || _struck || !Rows[0].Visible) _struck = ServerFight.Attacked(director) ?? _struck;
            foreach (var row in Rows) { row.UpdateInputOrder(step); row.Position(_struck); }
            Hover();
            StepFakes();
        }
        catch (Exception ex)
        {
            Compatibility.Block("BattleStatus", ex, Clear, EncounterCounterUi.Clear);
        }
    }

    private static void Scan(RuntimeObject room, int map, RuntimeObject? director)
    {
        var fight = GameUi.Visible(_fight) ? _fight : GameUi.Find(GameUi.Root!, "FightWindow");
        var ui = fight?.Get("contentPane");
        var step = ui?.Field("step")?.Get<int>("selectedIndex") ?? 0;
        if (!BattleStatusLayout.Allowed(Plugin.BattleStatus.Value, map, step)) { ClearRows(); return; }
        var atk = director?.Get("attacker");
        var def = director?.Get("victim");
        var camera = director?.Field("PKCamera")?.Field("PKMainCamera");
        var atkUi = atk?.Field("_UI");
        var defUi = def?.Field("_UI");
        // Hidden actors already have public data during the intro. Each row reveals with its own HP.
        if (camera == null || atkUi == null || defUi == null
            || atkUi.Get<bool>("isDisposed") || defUi.Get<bool>("isDisposed")) { ClearRows(); return; }
        _difficulty = room.Get<int>("Difficulty");
        if (_parent != ui!.Pointer || Rows.Count != 2 || Rows.Any(r => r.Panel.Get<bool>("isDisposed")))
        {
            ClearRows();
            _parent = ui.Pointer;
            _ui = ui; _fight = fight;
            Plugin.Diagnostics.Write($"battle status create begin; step={step}");
            Rows.Add(new Row(ui, atk!, true));
            Rows.Add(new Row(ui, def!, false));
            // A batch of its own, so that no part of a played card is sorted under the rows while it flies in.
            var played = ui.Field("com_value")!;
            if (!played.Get<bool>("fairyBatching")) { played.Set("fairyBatching", true); _played = played; }
            Plugin.Diagnostics.Write("battle status create complete");
            Plugin.Logger.LogInfo("[전투 공개 상태] 양쪽 공개 손패 장수·효과 아이콘 연결됨 (추가 서버 요청 없음)");
        }
        if (_camera == null || _camera.Pointer != camera.Pointer) _camera = new Camera(camera.Pointer);
        Rows[0].ActorUi = atkUi;
        Rows[1].ActorUi = defUi;
        Rows[0].Refresh(Rows[1].Player);
        Rows[1].Refresh(Rows[0].Player);
        BuffArt.Settle();
    }

    private static void UpdateCounter(RuntimeObject? director)
    {
        if (!Compatibility.Allowed(CounterFeature)) return;
        try
        {
            AttackerCounter.Refresh(director?.Get("attacker")?.Field("_UI")); AttackerCounter.Position();
            // Nobody answers a counterattack with another one (user-reported 2026-12-23).
            DefenderCounter.Refresh(director?.Get("victim")?.Field("_UI"), ServerFight.Counterattack(director)); DefenderCounter.Position();
        }
        catch (Exception ex) { Compatibility.Block(CounterFeature, ex, ClearCounter, EncounterCounterUi.Clear); }
    }

    internal static void ClearCounter()
    {
        AttackerCounter.Clear();
        DefenderCounter.Clear();
    }

    // DEFENSE's icon sits on its header's top-right corner, ATTACK's mirrored on the top-left, away from each side's dice.
    private sealed class CounterMark
    {
        private readonly bool _attacker;
        private RuntimeObject? _icon, _parent, _header;
        private IntPtr _owner;
        private bool _available, _shown;
        // A counter hidden only while the settings window is open returns without its reveal motion and sound; it is the
        // same Counter, not a new one. Lost focus no longer hides it (2026-11-15).
        private IntPtr _quiet;
        private float _visibleSince = -1;
        private (float X, float Y, float Size, float Alpha)? _position;

        internal CounterMark(bool attacker) => _attacker = attacker;

        // Before Clear: remember a shown counter whose owner may return unchanged.
        internal void Quiet(bool keep) => _quiet = keep && _shown ? _owner : IntPtr.Zero;

        internal void Refresh(RuntimeObject? actorUi, bool spent = false)
        {
            if (actorUi == null || actorUi.Get<bool>("isDisposed")) { Clear(); return; }
            var parent = actorUi.Field(_attacker ? "com_Attack" : "com_Defend");
            var owner = actorUi.Field(_attacker ? "attackerData" : "defenderData");
            var header = parent?.Call("GetChild", "n24");
            if (_parent?.Pointer != parent?.Pointer || _header?.Pointer != header?.Pointer
                || _owner != (owner?.Pointer ?? IntPtr.Zero) || _icon?.Get<bool>("isDisposed") == true)
            {
                Clear();
                _parent = parent; _header = header;
                _owner = owner?.Pointer ?? IntPtr.Zero;
            }
            // Two public sources: CanCounter (BattleProperty.Counter, what the native encounter screen shows for monsters)
            // and a hero's counter stacks (CounterCount, shown property 10008 반격), which the server tracks apart from it.
            // On 2026-11-15 an attacker showing 10008 at 1 to 3 got no icon from CanCounter alone.
            var property = owner?.Get("Property");
            _available = !spent && (property?.Field("Counter")?.Get<bool>("Value") == true
                || property?.Field("CounterCount")?.Field("property")?.Get<int>("Value") > 0);
            // Prepare while the native header is still hidden; Position owns its reveal.
            if (!_available || parent == null || header == null) return;
            if (_icon == null)
                _icon = NativeUi.CounterIndicator(parent!);
        }

        internal void Position()
        {
            if (_icon == null || _icon.Get<bool>("isDisposed")) return;
            // n24 is a GImage, not a container. Follow its own visibility/alpha every frame
            // while sharing its parent transform; do not reparent or alter the native header.
            var visible = _available && GameUi.Visible(_header)
                && _header!.Get<float>("alpha") > 0;
            if (!BattleStatusLayout.CounterReady(visible, Time.time, ref _visibleSince))
            {
                if (_shown)
                {
                    _icon.Call("GetTransition", "MaxPoint")!.Call("Stop", false, false);
                    _icon.Set("visible", false);
                }
                _shown = false;
                return;
            }
            var header = _header!;
            var size = 72 * Plugin.UiScale.Value * Math.Min(Math.Abs(header.Get<float>("scaleX")), Math.Abs(header.Get<float>("scaleY")));
            var anchor = BattleStatusLayout.CounterAnchor(header.Get<float>("xMin"), header.Get<float>("yMin"),
                header.Get<float>("width") * header.Get<float>("scaleX"), size, _attacker);
            var position = (anchor.X, anchor.Y, size, header.Get<float>("alpha"));
            if (_position != position)
            {
                _position = position;
                _icon.Call("SetScale", size / 160, size / 160);
                _icon.Call("SetXY", anchor.X, anchor.Y);
                _icon.Set("alpha", position.Item4);
            }
            if (!_shown)
            {
                _icon.Set("visible", true);
                if (_owner != _quiet) NativeUi.PlayCounter(_icon);
                _quiet = IntPtr.Zero;
                _shown = true;
            }
        }

        internal void Clear()
        {
            GameUi.Dispose(_icon);
            _icon = _parent = _header = null;
            _owner = IntPtr.Zero;
            _available = _shown = false;
            _visibleSince = -1;
            _position = null;
        }
    }

    private static void Hover()
    {
        var root = GameUi.Root!;
        Slot? pointed = null;
        Row? hoveredRow = null;
        var hand = false;
        // Native masks/card containers can own touchTarget in any phase, including spectators.
        // Inspect our visible geometry without changing native hit testing or forwarding clicks.
        // Separate windows/popups still occlude the fight; never show a tooltip through them.
        var topWindow = root.Call("GetTopWindow");
        var blocked = (topWindow != null && topWindow.Pointer != _fight?.Pointer
                && (topWindow.Get<bool>("modal") || GameUi.PointerPath().Any(hit => hit.Pointer == topWindow.Pointer)))
            || root.Get<bool>("modalWaiting") || root.Get<bool>("hasAnyPopup");
        var step = _ui?.Field("step")?.Get<int>("selectedIndex") ?? 0;
        if (!blocked)
        {
            if (_stageClass == IntPtr.Zero) _stageClass = RuntimeObject.FindClass("FairyGUI", "Stage");
            var point = RuntimeObject.StaticCall(_stageClass, "get_inst")!.Get<Vector2>("touchPosition");
            foreach (var row in Rows)
            {
                if (row.Leaving || !row.Visible || !GameUi.Visible(row.Panel) || !ContainsPoint(row.Panel, point)) continue;
                // A card pointed at or dragged lies over the row.
                if (GameUi.LiveDrag() != null || GameUi.PointerPath().Any(hit => hit.TypeName == "UIHandCard_Button_Card")) break;
                hoveredRow = row;
                foreach (var slot in row.Slots) if (slot.Visible && ContainsPoint(slot.Icon, point)) { pointed = slot; break; }
                hand = pointed == null && row.HandArea.Get<bool>("visible") && ContainsPoint(row.HandArea, point);
                break;
            }
        }
        if (Plugin.Diagnostics.IsRecording)
            Plugin.Diagnostics.State("battle.buffHover", $"step={step}; blocked={blocked}; row={hoveredRow != null}; icon={pointed != null}");
        foreach (var row in Rows) row.Frame(row == hoveredRow ? pointed : null);
        // The game's own small tooltip, asked for here because its roll-over does not reach a row under the hand's window.
        if (_handTip != hand)
        {
            _handTip = hand;
            if (hand) root.Call("ShowTooltips", ModText.Text("공개 손패 장수"));
            else root.Call("HideTooltips");
        }
        var pointer = pointed?.Icon.Pointer ?? IntPtr.Zero;
        if (_hovered != pointer) { _hovered = pointer; _hoverAt = Time.unscaledTime; _tipText = ""; _tipRefreshAt = 0; }
        if (pointed == null || Time.unscaledTime - _hoverAt < 0.15f)
        {
            // Writing visible re-runs native display updates; skip it once the tooltip is already hidden.
            if (_tooltip?.Root.Get<bool>("visible") == true) _tooltip.Root.Set("visible", false);
            return;
        }
        if (_tooltip == null || _tooltip.Root.Get<bool>("isDisposed")) _tooltip = new Tooltip();
        if (Time.unscaledTime >= _tipRefreshAt)
        {
            _tipRefreshAt = Time.unscaledTime + 0.2f;
            var config = pointed.Icon.Field("BuffConfig");
            if (config == null) { _tooltip.Root.Set("visible", false); _tipRefreshAt = 0; return; }
            var title = Local(config, "NameId");
            var description = Local(config, "DescId");
            var counters = pointed.Icon.Field("data")?.String() ?? "";
            var (change, unknown) = (pointed.Shown.Change, pointed.Shown.Unknown);
            var content = $"{title}\n{description}\n{counters}\n{_difficulty}\n{change}\n{unknown}\n{hoveredRow!.Attacker}\n{ModText.Revision}";
            if (_tipText != content)
            {
                _tipText = content;
                _tooltip.Write(config.Get("Icon")!.String(), title, description, counters,
                    change != 0 ? ModText.Text(hoveredRow.Attacker ? "이번 공격으로 주는 피해" : "이번 공격으로 받는 피해") + " " + Signed(change)
                    : unknown ? ModText.Text("모드 계산에 넣지 않은 효과입니다.") : "",
                    change == 0 && unknown ? ModText.Text("KO 확률과 피해가 실제와 다를 수 있습니다.") : "", MarkColor(change));
            }
        }
        _tooltip.Refresh();
        var (cornerX, cornerY) = hoveredRow!.TipCorner;
        var corner = _ui!.Call("LocalToRoot", new Vector2(cornerX, cornerY), root)!.Value<Vector2>(); // Fight PiP shows the window smaller.
        var (x, y, scale) = BattleStatusLayout.Tip(corner.x, corner.y, _tooltip.Root.Get<float>("height"),
            root.Get<float>("width"), root.Get<float>("height"), hoveredRow.Attacker);
        _tooltip.Root.Call("SetScale", scale, scale);
        _tooltip.Root.Call("SetXY", x, y);
        _tooltip.Root.Set("alpha", AdviceText.Reveal(Time.unscaledTime - _hoverAt - 0.15f));
        _tooltip.Root.Set("visible", true);
    }

    // The game's own buff list (Common/Com_BuffInfo) lies on this grey with white words, and the icons are drawn for it: the chips' thin
    // white outline is lost on cream. The one exception to the mod's cream panels (user-settled 2026-12-24).
    private static readonly Color Ground = new Color32(51, 51, 51, 255);
    private static readonly Color More = new Color32(214, 30, 58, 255), Less = new Color32(24, 112, 190, 255), Unsure = new Color32(118, 118, 124, 255);
    private static Color MarkColor(int change) => change > 0 ? More : change < 0 ? Less : Unsure;
    private static string Signed(int change) => change.ToString("+0;-0", System.Globalization.CultureInfo.InvariantCulture);
    internal static int Difficulty => _difficulty;

    private static bool ContainsPoint(RuntimeObject item, Vector2 point)
    {
        // Display coordinates start at the rendered top-left. GObject conversions instead
        // subtract the anchor pivot, shifting centered buff buttons by half their size.
        // Use the native stage point/transform, including parent scale and animation.
        var local = item.Get("displayObject")!.Call("GlobalToLocal", point)!.Value<Vector2>();
        return local.x >= 0 && local.y >= 0 && local.x < item.Get<float>("width") && local.y < item.Get<float>("height");
    }

    private static string Local(RuntimeObject config, string property)
    {
        var id = config.Get<int>(property);
        return id <= 0 ? "" : RuntimeObject.StaticCall(_helperClass, "GetLocal", id, RuntimeObject.EnumValue("UI", "UIStringType", "Buff"))?.String() ?? "";
    }

    // The game's icon, name and description of an effect, its counts, and at the foot a plain band: red or blue for what it changes in this
    // hit's damage, grey with the icon's "?" for an effect not counted (user-settled 2026-12-24).
    private sealed class Tooltip
    {
        private const float Width = BattleStatusLayout.TipWidth, Pad = 16, Ring = 3, Radius = 18, AfterQuestion = 50;
        internal readonly RuntimeObject Root;
        private readonly NativeUi.Surface _background;
        private readonly RuntimeObject _item, _counters, _band, _line, _meaning, _more, _question, _ring;
        private readonly BuffArt _art;

        internal Tooltip()
        {
            Root = NativeUi.Component(GameUi.Root!, Width, 210);
            try
            {
                Root.Set("sortingOrder", 28000);
                Root.Set("touchable", false);
                Root.Set("visible", false);
                _background = new NativeUi.Surface(Root, Width, 210, fill: Ground);
                _item = NativeUi.Create("Common", "Com_BuffInfoItem")
                    ?? throw new InvalidOperationException("공식 버프 설명 UI 준비 대기");
                Root.Call("AddChild", _item);
                _item.Call("SetXY", 14f, 14f);
                _item.Set("touchable", false);
                _art = new BuffArt(_item.Field("loader_Buff")!);
                RuntimeObject title = _item.Field("txt_Title")!, description = _item.Field("txt_Desc")!;
                GameUi.StyleText(title, 24, align: 0);
                NativeUi.InheritText(title, dark: true);
                // The description keeps the game's own format for this ground, white with coloured keywords; the outline is for the stage
                // showing through a lowered background opacity (as PingDetailsUi).
                GameUi.StyleText(description, 21, align: 0);
                var format = description.Get("textFormat")!;
                format.SetField("outline", 1f);
                format.SetField("outlineColor", Color.black);
                description.Set("textFormat", format);
                title.Set("autoSize", 2); // Native wrapping, grow height instead of shrinking Korean text.
                description.Set("autoSize", 2);
                _counters = NativeUi.Label(Root, "", Pad, 0, Width - 2 * Pad, 28, 19, dark: true);
                _counters.Set("align", 0);
                // The band covers the foot of the panel's ring, and a ring of its own goes back over it.
                const float corner = Radius - Ring / 2;
                _band = SmoothShape.Create(Root, Ring / 2, 0f, Width - Ring, 40f, Unsure, 0f, 0f, corner, corner);
                _line = SmoothShape.Create(Root, Ring, 0f, Width - 2 * Ring, 2f, Color.black, 0f, 0f, 0f, 0f);
                _meaning = Line(18, Color.white);
                _more = Line(16, new Color32(228, 228, 232, 255));
                _more.Call("SetSize", Width - AfterQuestion - Pad, 26f);
                _question = NoteUi.Badge(Root, 28f, 0f, NoteUi.BadgeRadius);
                _ring = SmoothShape.Create(Root, 0f, 0f, Width, 210f, new Color(0f, 0f, 0f, 0f), Radius, Radius, Radius, Radius, Ring, Color.black);
            }
            catch { GameUi.Dispose(Root); throw; }

            RuntimeObject Line(int size, Color color)
            {
                var label = NoteUi.Text(Root, "", Pad, 0f, Width - 2 * Pad, 26f, size, color);
                label.Set("singleLine", true);
                label.Set("autoSize", 3);
                return label;
            }
        }

        internal void Refresh() { _background.Refresh(); _art.Tick(); BuffArt.Settle(); }

        internal void Write(string icon, string title, string description, string counters, string meaning, string more, Color color)
        {
            _art.Show(icon);
            _item.Field("txt_Title")!.Set("text", title);
            var text = _item.Field("txt_Desc")!;
            RuntimeObject.StaticCall(_commonClass, "RefreshHyperlinkDesc", description, text, _difficulty);
            ModFont.Track(text);
            var y = 14 + Math.Max(56, text.Get<float>("y") + text.Get<float>("textHeight"));
            _counters.Set("text", counters);
            if (counters.Length > 0) { _counters.Call("SetXY", Pad, y + 4); y += 32; }
            y += 12;
            foreach (var part in new[] { _band, _line, _meaning }) part.Set("visible", meaning.Length > 0);
            foreach (var part in new[] { _more, _question }) part.Set("visible", more.Length > 0);
            if (meaning.Length > 0)
            {
                var height = more.Length > 0 ? 62f : 42f;
                var left = more.Length > 0 ? AfterQuestion : Pad;
                SmoothShape.Fill(_band, color);
                _band.Call("SetSize", Width - Ring, height - Ring / 2);
                _band.Call("SetXY", Ring / 2, y);
                _line.Call("SetXY", Ring, y);
                _meaning.Set("text", meaning);
                _meaning.Call("SetSize", Width - left - Pad, 26f);
                _question.Call("SetXY", 28 - NoteUi.BadgeRadius, y + height / 2 - NoteUi.BadgeRadius);
                _meaning.Call("SetXY", left, y + (more.Length > 0 ? 19 : 21) - 13 - NoteUi.CentreLift * 18);
                _more.Set("text", more);
                _more.Call("SetXY", AfterQuestion, y + 41 - 13 - NoteUi.CentreLift * 16);
                y += height;
            }
            Root.Call("SetSize", Width, y);
            _background.Resize(Width, y);
            _ring.Call("SetSize", Width, y);
        }
    }

    internal static void Clear()
    {
        ClearCounter();
        ClearRows();
    }

    private static void ClearRows()
    {
        if (_handTip) { _handTip = false; GameUi.Root?.Call("HideTooltips"); }
        foreach (var row in Rows) GameUi.Dispose(row.Panel);
        Rows.Clear();
        if (_played?.Get<bool>("isDisposed") == false) _played.Set("fairyBatching", false);
        _played = null;
        GameUi.Dispose(_tooltip?.Root);
        _tooltip = null;
        _ui = _fight = null;
        _parent = _hovered = IntPtr.Zero; _tipText = "";
        _camera = null;
    }
}
