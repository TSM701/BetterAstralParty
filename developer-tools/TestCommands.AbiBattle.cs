using System.Text.RegularExpressions;
using Mono.Cecil;

namespace BetterAstralParty.Development;

internal static partial class TestCommands
{
    private static void BattleStatus(DevContext context, string stage, Action<string> pin)
    {
        using var native = Native(context); var types = native.MainModule.GetTypes().ToDictionary(type => type.FullName, StringComparer.Ordinal);
        foreach (var (type, name, count) in new[] {
            ("Core.Unit.BuffContainer", "GetShowBuffs", 2), ("Core.CardContainer", "get_CardCount", 0), ("UI.UIButton_Buff", "RefreshBuff", 1), ("UI.UIButton_Buff", "RefreshProperty", 2),
            ("party.model.Buff", "get_BuffId", 0), ("party.model.Buff", "get_Progress", 0), ("party.model.Buff", "get_KeepRound", 0), ("UI.UIHelper", "GetLocal", 2),
            ("UI.CommonUIManager", "RefreshHyperlinkDesc", 3), ("FairyGUI.GObject", "LocalToRoot", 2), ("FairyGUI.GObject", "RootToLocal", 2), ("FairyGUI.Stage", "get_inst", 0),
            ("FairyGUI.Stage", "get_touchPosition", 0), ("FairyGUI.DisplayObject", "GlobalToLocal", 1), ("FairyGUI.GRoot", "GetTopWindow", 0), ("FairyGUI.GRoot", "get_modalWaiting", 0),
            ("FairyGUI.GRoot", "get_hasAnyPopup", 0), ("FairyGUI.Window", "get_modal", 0), ("FairyGUI.DisplayObject", "LocalToWorld", 1),
            ("FairyGUI.GRoot", "ShowTooltips", 1), ("FairyGUI.GRoot", "HideTooltips", 0), ("FairyGUI.GComponent", "InvalidateBatchingState", 1), ("FairyGUI.GComponent", "SetChildIndex", 2),
            ("UI.UIHelper", "GetBuffConfigure", 1), ("party.model.Buff", "set_BuffId", 1), ("party.model.Buff", "set_Progress", 1), ("party.model.Buff", "set_KeepRound", 1),
            ("GameLogic.BattlePlayerData", "get_Property", 0), ("GameLogic.BattlePlayerData", "get_characterType", 0) })
            Check(types[type].Methods.Count(method => method.Name == name && method.Parameters.Count == count) == 1, "Native battle status method " + type + "." + name);
        foreach (var (type, name) in new[] {
            ("UI.UIFight_PlayerInfo", "attackerData"), ("UI.UIFight_PlayerInfo", "defenderData"), ("UI.FightWindow", "_AttackerData"), ("UI.FightWindow", "_DefenderData"), ("GameLogic.FightLogic", "fightStatus"), ("UI.UIButton_Buff", "BuffConfig"), ("FairyGUI.GObject", "data"),
            ("Core.PropertyData`1", "buffId"), ("Core.PropertyData`1", "property"), ("UI.UICom_BuffInfoItem", "loader_Buff"), ("UI.UICom_BuffInfoItem", "txt_Title"), ("UI.UICom_BuffInfoItem", "txt_Desc"),
            ("BattleShowDirector", "PKCamera"), ("Core.Unit.PKCameraManager", "PKMainCamera"), ("UI.UIFight_PlayerInfo", "com_Attack"), ("UI.UIFight_PlayerInfo", "com_Defend"),
            ("UI.UIFight_Com_Attacker", "txt_Life"), ("UI.UIFight_Com_Defenser", "txt_Life"), ("Core.Unit.BattleProperty", "Counter"), ("Core.Unit.BattleProperty", "CounterCount"), ("Core.Unit.BattleProperty", "HP"), ("Core.Unit.BattleProperty", "ATK"), ("Core.Unit.BattleProperty", "DEF"),
            ("UI.UIFightWindow", "com_Show"), ("UI.UIFightWindow", "com_value"), ("UI.UIFightWindow", "com_LaunchPK"), ("UI.UIFight_LaunchPK", "btn_PK"), ("UI.UIFight_LaunchPK", "btn_Leave"), ("UI.UIFight_LaunchPK", "txt_HP"),
            ("UI.UIFight_LaunchPK", "txt_ATK"), ("UI.UIFight_LaunchPK", "txt_DEF"), ("UI.UIFight_LaunchPK", "com_Counter"), ("FairyGUI.Transition", "_items"), ("FairyGUI.TransitionItem", "targetId"),
            ("UI.UIFight_Com_Point", "aMovie_Dice"), ("UI.UIFight_Com_Point", "txt_Point"), ("UI.UIFight_Com_Point", "txt_max") })
            Check(types[type].Fields.Any(field => field.Name == name), "Native battle status field " + type + "." + name);
        // FightWindow's attackerData and defenderData getters LogError when read before the window's first fight, and the game sends
        // its error logs to the publisher SDK's event queue (2026-12-21: 760 rows from the defender getter and 18 from the attacker's came from the mod), so the mod reads the
        // fields, which every fight start sets before anything else.
        var fightWindow = types["UI.FightWindow"];
        foreach (var start in new[] { fightWindow.Methods.Single(method => method.Name == "OpenChallengeWin"),
            fightWindow.NestedTypes.Single(type => type.Name.StartsWith("<ReadyFight>d__", StringComparison.Ordinal)).Methods.Single(method => method.Name == "MoveNext") })
        {
            var il = Il(start); var stored = Regex.Match(il, @"stfld [^\n]*FightWindow::_AttackerData[\s\S]*?stfld [^\n]*FightWindow::_DefenderData");
            var wait = il.IndexOf("GetAwaiter", StringComparison.Ordinal);
            Check(stored.Success && (wait < 0 || stored.Index + stored.Length < wait), "Fight start sets the fight window's players before its first await: " + start.DeclaringType.Name);
        }
        foreach (var file in Directory.GetFiles(Path.Combine(context.Root, "src"), "*.cs"))
            Check(!Regex.IsMatch(File.ReadAllText(file), "Get\\(\"(attacker|defender)Data\"\\)"), "Fight window players are read from their fields, not the logging getters: " + Path.GetFileName(file));
        var filter = Il(types["Core.Unit.BuffContainer"].Methods.Single(method => method.Name == "GetShowBuffs")); Contains(filter, new[] { "get_IsShow(", "get_IsShowIconProgressZero(" }, "Native public buff filter");
        var reads = types["UI.UIButton_Buff"].Methods.Single(method => method.Name == "RefreshBuff").Body.Instructions.Select(instruction => instruction.Operand).OfType<MethodReference>().Where(method => method.DeclaringType.FullName == "party.model.Buff");
        foreach (var read in reads) Check(new[] { "get_BuffId", "get_Progress", "get_KeepRound" }.Contains(read.Name, StringComparer.Ordinal), "Buff cache covers every live native renderer dependency " + read.Name);
        // The row puts its own small copy of the picture over the native loader and moves and scales the two numbers itself, so the native
        // renderers may only give the loader its address and the numbers their text and visibility.
        foreach (var renderer in new[] { "RefreshBuff", "RefreshProperty", "UpdateValue" })
        {
            var il = Il(types["UI.UIButton_Buff"].Methods.Single(method => method.Name == renderer));
            if (renderer != "UpdateValue") Contains(il, new[] { "stfld BuffInfoConfigure UI.UIButton_Buff::BuffConfig", "UIButton_Buff::loader_Icon", "GLoader::set_url(" }, "Native buff icon address, from the BuffConfig the row reads it from: " + renderer);
            NoPattern(il, "SetScale|SetXY|SetPosition|SetSize|set_x\\(|set_y\\(|set_scale|GLoader::set_texture|loader_Icon(?:(?!ldfld|set_url)[\\s\\S])*?set_visible",
                "Native buff icon leaves places and sizes alone and never shows its hidden loader: " + renderer);
        }
        // The row's ground: a rounded shape stretches its texture's part over itself, and a flip turns that part round.
        Contains(Il(types["FairyGUI.VertexBuffer"].Methods.Single(method => method.Name == "AddVert" && method.Parameters.Count == 2 && method.Parameters[1].ParameterType.Name == "Color32")),
            new[] { "VertexBuffer::uvRect", "VertexBuffer::contentRect", "Mathf::Lerp" }, "Native shape corners take the texture's place under them");
        Contains(Il(types["FairyGUI.NGraphics"].Methods.Single(method => method.Name == "UpdateMeshNow")), new[] { "NTexture::uvRect", "NGraphics::_flip", "Rect::set_xMin" }, "Native mesh takes the texture's part, turned by the flip");
        NoPattern(Il(types["FairyGUI.Shape"].Methods.Single(method => method.Name == "DrawRoundRect")), "set_texture", "Drawing a round shape leaves its texture alone");
        Check(types["FairyGUI.NGraphics"].Methods.Any(method => method.Name == "set_flip" && method.Parameters[0].ParameterType.Name == "FlipType"), "Native flip setter");
        foreach (var field in new[] { "loader_Icon", "txt_Num", "txt_Round" }) Check(types["UI.UIButton_Buff"].Fields.Any(item => item.Name == field), "Native buff icon part " + field);
        foreach (var (type, name, count) in new[] { ("FairyGUI.GComponent", "AddChildAt", 2), ("FairyGUI.GComponent", "GetChildIndex", 1), ("FairyGUI.GLoader", "get_texture", 0), ("FairyGUI.GImage", "set_texture", 1),
            ("FairyGUI.NTexture", "get_nativeTexture", 0), ("FairyGUI.NTexture", "get_width", 0), ("FairyGUI.NTexture", "get_height", 0) })
            Check(types[type].Methods.Count(method => method.Name == name && method.Parameters.Count == count) == 1, "Native buff picture method " + type + "." + name);
        Contains(ReadSource(context, "src/BuffArt.cs"), new[] { "if (_loader.Get(\"texture\") is not { } source || _page != null && !_page.IsCreated()) return;", "RenderTexture.active = active;", "small.graphicsFormat != _page!.graphicsFormat",
            "Graphics.CopyTexture(small, 0, 0, 0, 0, Side, Side, _page, 0, 0, x, y);", "new Rect(x, High - y - Side, Side, Side), false)", "if (!_page.IsCreated()) { Copies.Clear(); _life++; Clean(); }", "SmoothShape.Watch(_root);" },
            "Buff pictures: shrunk on the graphics card, one page, lost pages made anew");
        NoPattern(ReadSource(context, "src/BuffArt.cs"), "ReadPixels|GetRawTextureData|GetPixels", "Buff pictures are never read back in a fight");
        var source = ReadSource(context, "src/BattleStatusUi.cs");
        Check(types["UI.UIStringType"].Fields.Single(field => field.Name == "Buff").IsLiteral, "Native buff string category is a named enum literal");
        Check(source.Contains("RuntimeObject.EnumValue(\"UI\", \"UIStringType\", \"Buff\")", StringComparison.Ordinal)
            && !Regex.IsMatch(source, "\"GetLocal\"[^\\r\\n]*,\\s*[0-9]+\\s*\\)"), "Public buff descriptions use the native enum name without ordinal fallback");
        Contains(source, new[] { "root.Call(\"GetTopWindow\")", "topWindow.Pointer != _fight?.Pointer", "root.Get<bool>(\"modalWaiting\")", "root.Get<bool>(\"hasAnyPopup\")", "if (!blocked)",
            "topWindow.Get<bool>(\"modal\") || GameUi.PointerPath().Any(hit => hit.Pointer == topWindow.Pointer)", "!row.Visible || !GameUi.Visible(row.Panel) || !ContainsPoint(row.Panel, point)",
            "if (slot.Visible && ContainsPoint(slot.Icon, point))", "GameUi.LiveDrag() != null || GameUi.PointerPath().Any(hit => hit.TypeName == \"UIHandCard_Button_Card\")", "Panel.Set(\"fairyBatching\", true)", "if (_handTip != hand)", "if (_handTip) { _handTip = false; GameUi.Root?.Call(\"HideTooltips\"); }", "item.Get(\"displayObject\")!.Call(\"GlobalToLocal\", point)", ".Get<Vector2>(\"touchPosition\")", "battle.buffHover",
            "\"GetShowBuffs\", player, false", "\"RefreshProperty\", effect.Data, false", "\"CardCount\"", "\"PKMainCamera\"", "NativeUi.ProjectBattlePoint(_ui!, _hpDisplay, _hpEdge, _camera)",
            "Field(\"txt_Life\")", "BattleStatusLayout.BelowHp", "_background.Resize(", "if (step >= 4 || _struck || !Rows[0].Visible) _struck = ServerFight.Attacked(director) ?? _struck;", "foreach (var row in Rows) { row.UpdateInputOrder(step); row.Position(_struck); }", "parent.Field(order == 0 ? \"com_Show\" : \"com_value\")", "< part ? part - 1 : part)", "played.Set(\"fairyBatching\", true); _played = played;", "_played.Set(\"fairyBatching\", false);",
            "BattleStatusLayout.RowInputOrder(step)", "internal bool NeedsData => !_hasData || _hpDisplay == null;", "!_hasData || _camera == null || !_camera.enabled || _hpDisplay == null || !GameUi.Visible(_hp)",
            "if (anchor == null || _empty) return null;", "_show.Step(place != null && (Visible || !IntroPlays()), struck, Time.time)", "if (motion == null) { SetVisible(false); return; }", "GameUi.Visible(_ui!.Field(\"com_Show\")!.Field(\"loader_Movie\"))", "if (row.Leaving || !row.Visible", "parent.Call(\"SetChildIndex\", Panel, parent.Call(\"GetChildIndex\", parent.Field(\"com_Show\")!)!.Value<int>())",
            "battle status create begin; step={step}", "Field<bool>(\"fightStatus\") != true", "!VisibleCombatAdvisor.IsPve(map)", "if (!GameUi.Visible(_fight)) { ClearRows(); return; }", "actorUi.Get<bool>(\"isDisposed\")",
            "NativeUi.CounterIndicator(parent!)", "actorUi.Field(_attacker ? \"com_Attack\" : \"com_Defend\")", "actorUi.Field(_attacker ? \"attackerData\" : \"defenderData\")", "Call(\"GetChild\", \"n24\")", "GameUi.Dispose(_icon)", "BattleStatusLayout.CounterReady(visible, Time.time, ref _visibleSince)",
            "_visibleSince = -1;", "AttackerCounter.Position();", "DefenderCounter.Position();", "GameUi.Visible(_header)", "Get<float>(\"alpha\") > 0", "Call(\"Stop\", false, false)", "if (!_shown)", "NativeUi.PlayCounter(_icon)", "if (_owner != _quiet) NativeUi.Play", "_quiet = keep && _shown ? _owner : IntPtr.Zero;", "AttackerCounter.Quiet(Plugin.BattleStatus.Value); DefenderCounter.Quiet(Plugin.BattleStatus.Value);", "BattleStatusLayout.CounterAnchor", "size, _attacker);" }, "Public status, native-coordinate hover and owned counter lifecycle");
        // The row leaves as the attack begins (user-reported 2026-12-24: it lay over the special attacks' cutscenes) and comes back with the next
        // stage. The game's step: 1 before anything of the dice show, 2 before the attack plays, never put back; the window's own step
        // returns to 2 when a fight ends. The decision and the dice step come in one call, so no decided fight shows the last one's step.
        Contains(Derive(ReadSource(context, "src/ServerFight.cs"), @"(?s)internal static bool\? Attacked\(.*?\r?\n    \}", "Attack begun boundary"),
            new[] { "director.Field<int>(\"_pkShowProcess\") < AttackerHit) return false;", "Shown(director) is { } fight ? fight.Data.Field<bool>(\"isEnd\") : null;", "_attackFailed = true;" }, "Attack begun only for the shown and decided fight");
        string Moves(string type, string method) => Il(NativeAsyncMoveNext(native, type, method));
        Pattern(Moves("BattleShowDirector", "PK_SHow"), @"ldc\.i4\.2\n[^\n]*_pkShowProcess[\s\S]*?BattleActor::PlayAttack\(\)", "The attack step comes before the attack plays");
        Pattern(Moves("GameLogic.FightLogic", "OnBattleS2CServerCallBack"), @"FightLogic::UpdateFightData\([\s\S]*?Battle::get_IsEnd\(\)[\s\S]*?BattleShowDirector::PlayBattleResult\(\)", "A decided fight opens its show");
        foreach (var (method, first) in new[] { ("PlayBattleResult", "BattleShowDirector::Dice_Show()"), ("Dice_Show", "BattleShowDirector::_pkShowProcess") })
        {
            var show = Moves("BattleShowDirector", method); int at = show.IndexOf(first, StringComparison.Ordinal), wait = show.IndexOf("AwaitUnsafeOnCompleted", StringComparison.Ordinal);
            Check(at >= 0 && wait > at, "The dice step stands before the show first waits: " + method);
        }
        Pattern(Moves("UI.FightWindow", "FinishFight"), @"UIFightWindow::step\n[^\n]*ldc\.i4\.2\n[^\n]*set_selectedIndex", "The window's step goes back to 2 when a fight ends");
        // The rows go right under the played cards from the dice on (user-reported 2026-12-24), so over everything else of the window.
        var parts = Il(NativeMethod(native, "UI.UIFightWindow", "ConstructFromXML", 1));
        var last = Regex.Matches(parts, @"ldc\.i4(?:\.s)?[. ](\d+)\n[^\n]*GetChildAt").Max(match => int.Parse(match.Groups[1].Value));
        Pattern(parts, @"ldc\.i4(?:\.s)?[. ]" + last + @"\n[^\n]*GetChildAt[^\n]*\n[^\n]*\n[^\n]*UIFightWindow::com_value", "The played cards are the fight window's last part");
        // The stage is set up behind the intro movie, whose picture is on only while it plays.
        Pattern(Moves("UI.CriMovieManager", "Play"), @"::graph\n[^\n]*ldc\.i4\.1\n[^\n]*GObject::set_visible", "A movie's picture goes on as it starts");
        Pattern(Moves("UI.FightWindow", "ReadyFight"), @"CriMovieManager::Play\([\s\S]*?UIFight_Show::loader_Movie\n[^\n]*ldc\.i4\.0\n[^\n]*GObject::set_visible[\s\S]*?CriMovieManager::StopAndDestroy", "The intro's picture goes off as it ends");
        var hover = Derive(source, @"(?s)private static void Hover\(\).*?(?=    private static bool ContainsPoint)", "Public buff hover boundary");
        var hit = Derive(source, @"(?s)private static bool ContainsPoint\(.*?(?=    private static string Local)", "Native display-space bounds boundary");
        Check(!Regex.IsMatch(hover, "Input.mousePosition|Screen.width|Screen.height|ReadyMaskHover|maskHit|step\\s*(==|is|[<>])|GetLocalPlayer|cardItemList") && !Regex.IsMatch(hit, "RootToLocal|item.Call\\(\"GlobalToLocal\""), "Public hover independent of fight role, phase, native hit targets or screen ratios");
        Check(!source.Contains("mask.Set(\"touchable\"", StringComparison.Ordinal) && !source.Contains("mask.Set(\"visible\"", StringComparison.Ordinal)
            && !Regex.IsMatch(source, "HandCards|RequestGetHeroInfo|TryShowHeroInfo|GetBuffDict|_buffDict|ActorUi.Call\\(\"LocalToRoot\"|actorRenderer|SpriteRenderer|AboveHead|Actor.Get\\(\"transform\""), "Status never changes native masks, requests private state or anchors to actor art");
        var projection = Derive(ReadSource(context, "src/NativeUi.cs"), @"(?s)    internal static Vector2\? ProjectBattlePoint\(.*?\r?\n    \}", "Shared HP projection boundary");
        Contains(projection, new[] { "WorldToViewportPoint", "\"RootToLocal\"", "Call(\"LocalToWorld\", local)" }, "Actual HP world-to-viewport projection");
        var refreshInfo = types["UI.FightWindow"].Methods.Single(method => method.Name == "RefreshPlayerInfo" && method.Parameters.Count == 0); Contains(Il(refreshInfo), new[] { "BattleProperty::Counter", "UIFight_LaunchPK::com_Counter" }, "Native public counter display");
        var tick = Derive(source, @"(?s)internal static void Tick\(\).*?(?=    private static void Scan)", "Public status tick boundary");
        var scan = Derive(source, @"(?s)private static void Scan\(.*?(?=    private static void UpdateCounter)", "Public status scan boundary");
        var refresh = Derive(source, @"(?s)internal void Refresh\(RuntimeObject\? actorUi, bool spent = false\).*?(?=        internal void Position\(\))", "Public counter preparation boundary");
        var clear = Derive(source, @"(?s)private static void ClearRows\(\).*", "Public row cleanup boundary");
        var counterAt = tick.IndexOf("UpdateCounter(director);", StringComparison.Ordinal);
        Check(counterAt >= 0 && tick.IndexOf("if (Rows.Count != 2 || Rows[0].NeedsData || Rows[1].NeedsData || Time.unscaledTime >= _scanAt)", StringComparison.Ordinal) > counterAt, "Isolated counter preparation precedes slower scans and choice-window gating");
        Check(!Regex.IsMatch(scan, "GameUi.Visible\\((atk|def)|Counter|\\bClear\\(\\)") && !clear.Contains("ClearCounter", StringComparison.Ordinal) && !Regex.IsMatch(refresh, "GameUi.Visible|GameUi.Find|selectedIndex|_scanAt"), "Public row refresh independent of counter timing and cleanup");
        var init = Il(types["UI.UIFight_PlayerInfo"].Methods.Single(method => method.Name == "InitState")); Check(init.IndexOf("::defenderData", StringComparison.Ordinal) >= 0 && init.IndexOf("::defenderData", StringComparison.Ordinal) < init.IndexOf("::ShowUp", StringComparison.Ordinal), "Defender public data ready before native DEFENSE entrance");
        foreach (var (name, value) in new[] { ("ActiveBattlePlatform", "ldc.i4.1"), ("CloseBattlePlatform", "ldc.i4.0") }) Check(Regex.IsMatch(Il(types["BattleShowDirector"].Methods.Single(method => method.Name == name)), value + @"\s*\r?\n[^\r\n]*stfld System.Boolean GameLogic.FightLogic::fightStatus"), "Native public fight state " + name);
        Contains(ReadSource(context, "src/NativeUi.cs"), new[] { "Create(\"Fight\", \"Fight_Com_Point\")", "Icon(image, \"Com_Icon_Counter\"", "Set(\"playing\", false)", "item.SetField(\"targetId\"", "transition.Field(\"_items\")", "image.Call(\"SetPivot\", 0.5f, 0.5f, true)" }, "Owned MaxPoint animation reuse");
        var effect = ReadSource(context, "src/EncounterCounterUi.cs");
        Contains(effect, new[] { "!Plugin.BattleStatus.Value", "VisibleCombatAdvisor.IsPve", "selectedIndex\") != 1", "!GameUi.Visible(anchor)", "characterType\") != 2", "Field(\"Counter\")?.Get<bool>(\"Value\") != true",
            "_defender == defender.Pointer", "NativeUi.CounterIndicator(anchor!)", "NativeUi.PlayCounter(_effect)", "if (_defender != _quietDefender) NativeUi.Play", "_quietDefender = Plugin.BattleStatus.Value && Plugin.CounterIcons.Value && _effect != null ? _defender : IntPtr.Zero;", "GameUi.Dispose(_effect)" }, "Encounter counter availability, once-only animation and cleanup");
        Check(!Regex.IsMatch(effect, "Plugin.ActionAdvice|anchor[!]?\\.(Call|Set)\\("), "Encounter counter independent of advice and preserves native objects");
        Check(ReadSource(context, "src/ModUi.cs").Contains("EncounterCounterUi.Tick();", StringComparison.Ordinal), "Encounter counter runs every frame");
        var game = ReadSource(context, "src/GameUi.cs");
        Contains(game, new[] { "if (step == 1)", "selectedIndex\") != 0", "!leave!.Get<bool>(\"touchable\")", "leave.Get<bool>(\"grayed\")", "Visible(launch.Field(\"txt_HP\"))", "if (_encounterInput != input)", "EnsureBadges(attack, leave", "EncounterAdvisor.Calculate(input)" }, "Encounter selection gating and recommendation cache");
        Check(!Regex.IsMatch(game, "Visible\\(launch.Field\\(\"group_Attr\"\\)\\)"), "Non-rendering native GGroup never used as an on-stage gate");
        // The encounter's own hand (ReadEncounterHand): the window's cost function, its usable cards and the level.
        var cost = types["UI.FightWindow"].Methods.Single(method => method.Name == "GetCost");
        Check(!cost.IsStatic && cost.ReturnType.FullName == "System.Int32" && cost.Parameters.Select(parameter => parameter.ParameterType.FullName).SequenceEqual(new[] { "System.Int64", "System.Int32", "GameLogic.HandCardData" })
            && types["Core.CardContainer"].Fields.Single(field => field.Name == "HandCards").FieldType.FullName == "System.Collections.Generic.List`1<GameLogic.HandCardData>"
            && types["GameLogic.HandCardData"].Fields.Single(field => field.Name == "CardId").FieldType.FullName == "System.Int32" && types["GameLogic.HandCardData"].Properties.Any(property => property.Name == "Config")
            && types["Core.Unit.BattleProperty"].Fields.Single(field => field.Name == "level").FieldType.FullName == "Tools.ReadOnlyReactiveProperty`1<System.Int32>", "Native own-hand members for the encounter chance");
        Check(Regex.IsMatch(Il(types["UI.FightWindow"].Methods.Single(method => method.Name == "GetVailCard")), @"(?s)get_EffectType.*ldc\.i4\.2.*beq.*ldc\.i4\.s 9.*ldc\.i4\.1\s.*ceq"), "Native usable cards: EffectType 1 to attack, 2 or 9 to defend");
        Contains(game, new[] { "Compatibility.Allowed(\"EncounterCards\")", "effect is not (1 or 2 or 9)", "fight.Call(\"GetCost\", id," }, "Encounter hand reading behind its own breaker");
        Check(ReadSource(context, "src/RuntimeObject.cs").Contains("case UnityEngine.Vector3 point:", StringComparison.Ordinal)
            && types["FairyGUI.DisplayObject"].Methods.Single(method => method.Name == "LocalToWorld").Parameters[0].ParameterType.FullName == "UnityEngine.Vector3", "Actual HP world-coordinate Vector3 ABI");
        CounterPreferences(context, stage, pin, types);
        CounterIsolation(context, stage, pin);
    }
}
