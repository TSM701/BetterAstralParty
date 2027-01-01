using System.Text.RegularExpressions;
using Mono.Cecil;

namespace BetterAstralParty.Development;

internal static partial class TestCommands
{
    private static void FieldInput(DevContext context, string stage, Action<string> pin)
    {
        using var native = Native(context); ExactField(native, "FairyGUI.UIConfig", "clickDragSensitivity", "System.Int32", true, true);
        // PlateRest: a cached container whose flag is 2 is not walked, one without a picture draws none, and a batching ancestor, which every
        // panel is, goes on numbering its parts; a dynamic font counts its rebuilds.
        Pattern(Body(NativeMethod(native, "FairyGUI.Container", "Update")), @"DisplayObject::Update\(FairyGUI\.UpdateContext\)\n[^\n]*ldarg\.0\n[^\n]*::_paintingMode\n[^\n]*brfalse[^\n]*\n[\s\S]{0,120}::_flags\n[^\n]*ldc\.i4 131072\n[\s\S]{0,260}PaintingInfo::flag\n[^\n]*ldc\.i4\.2\n[^\n]*bne\.un[\s\S]{0,320}: ret", "A cached container's parts are not walked");
        Pattern(Body(NativeMethod(native, "FairyGUI.DisplayObject", "UpdatePainting")), @"PaintingInfo::flag\n[^\n]*ldc\.i4\.1\n[^\n]*bne\.un", "Only flag 1 makes a picture");
        Pattern(Body(NativeMethod(native, "FairyGUI.DisplayObject", "UpdatePainting")), @"PaintingInfo::scale\n[^\n]*mul\n[^\n]*RoundToInt[\s\S]*ldloc\.2\n[^\n]*ldc\.i4\.0\n[^\n]*ble\.s[^\n]*\n[^\n]*ldloc\.3\n[^\n]*ldc\.i4\.0\n[^\n]*ble\.s", "And none of no size");
        Pattern(Body(NativeMethod(native, "FairyGUI.DisplayObject", "Capture")), @"^[^\n]*ldarg\.0\n[^\n]*get_paintingGraphics\(\)\n[^\n]*get_texture\(\)\n[^\n]*brtrue[^\n]*\n[^\n]*: ret", "No picture, no drawing");
        Pattern(Body(NativeMethod(native, "FairyGUI.Container", "SetRenderingOrder")), @"set_renderingOrder[\s\S]*ldc\.i4 32768\n[\s\S]*Container::SetRenderingOrder\(", "Batching numbers a nested root's parts");
        Pattern(Body(NativeMethod(native, "UI.BasePanel`1", "Show")), @"ldc\.i4\.1\n[^\n]*GComponent::set_fairyBatching\(System\.Boolean\)", "Panels batch");
        ExactField(native, "FairyGUI.DisplayObject", "_paintingInfo", "FairyGUI.DisplayObject/PaintingInfo", false); ExactField(native, "FairyGUI.DisplayObject/PaintingInfo", "flag", "System.Int32");
        ExactMethod(native, "FairyGUI.DisplayObject", "set_cacheAsBitmap", "System.Void", "System.Boolean"); NativeMethod(native, "FairyGUI.Container", "SetChildrenLayer", 1);
        // A held plate that moves: only the line's length waits for the walk, as a dirty mesh, which UpdateMesh builds at once.
        ExactMethod(native, "FairyGUI.NGraphics", "UpdateMesh", "System.Boolean"); ExactField(native, "FairyGUI.NGraphics", "_meshDirty", "System.Boolean", false);
        Pattern(Body(NativeMethod(native, "FairyGUI.NGraphics", "UpdateMesh")), @"::_meshDirty\n[^\n]*brfalse[^\n]*\n[^\n]*ldarg\.0\n[^\n]*NGraphics::UpdateMeshNow\(\)", "A dirty mesh is built at once");
        Pattern(Body(NativeMethod(native, "FairyGUI.NGraphics", "UpdateMeshNow")), @"Color32::a\n[^\n]*conv\.r4\n[^\n]*ldarg\.0\n[^\n]*NGraphics::_alpha\n[^\n]*mul\n", "With the alpha of the last walk");
        // The game lays out its own plates after the walk, so what it changes there is the next frame's either way.
        Pattern(Body(NativeMethod(native, "FairyGUI.Container", "Update")), @"Container::onUpdate\n[^\n]*Action::Invoke\(\)\n[^\n]*: ret\s*$", "A panel's OnUpdate comes after its walk");
        Pattern(Body(NativeMethod(native, "UI.UIBattleInfoPanel", "OnUpdate")), @"UIBattleInfoPanel::UpdateAttrInfoPosition\(\)", "Where the game lays out its plates");
        Pattern(Body(NativeMethod(native, "FairyGUI.DynamicFont", "textureRebuildCallback")), @"BaseFont::version\n[^\n]*ldc\.i4\.1\n[^\n]*add\n[^\n]*stfld System\.Int32 FairyGUI\.BaseFont::version", "A rebuilt font has a new version");
        // PanelSort: a playing transition asks its nearest batching root for a sort in every frame while a field says so, which only Play sets.
        ExactField(native, "FairyGUI.Transition", "invalidateBatchingEveryFrame", "System.Boolean"); ExactField(native, "FairyGUI.Transition", "_owner", "FairyGUI.GComponent", false);
        ExactField(native, "FairyGUI.GTweener", "_listener", "FairyGUI.ITweenListener", false); ExactField(native, "FairyGUI.GTweener", "_started", "System.Boolean", false); ExactField(native, "FairyGUI.TransitionItem", "type", "FairyGUI.TransitionActionType");
        ExactField(native, "FairyGUI.GTweener", "_target", "System.Object", false); ExactField(native, "FairyGUI.Transition", "<name>k__BackingField", "System.String", false);
        ExactField(native, "FairyGUI.GTweener", "_killed", "System.Boolean", false); ExactField(native, "FairyGUI.GComponent", "<container>k__BackingField", "FairyGUI.Container", false); ExactField(native, "FairyGUI.DisplayObject", "<parent>k__BackingField", "FairyGUI.Container", false);
        ExactField(native, "FairyGUI.TweenManager", "_activeTweens", "FairyGUI.GTweener[]", false, true); ExactField(native, "FairyGUI.TweenManager", "_totalActiveTweens", "System.Int32", false, true);
        Check(native.MainModule.GetType("FairyGUI.DisplayObject").Fields.Any(field => field.Name == "_flags" && field.FieldType.Resolve().Fields.Single(row => row.Name == "value__").FieldType.FullName == "System.Int32"), "A display object's flags are an int");
        Pattern(Body(NativeMethod(native, "FairyGUI.Transition", "_Play")), @"ldc\.i4\.1\n[^\n]*stfld System\.Boolean FairyGUI\.Transition::invalidateBatchingEveryFrame", "Playing a transition has it ask");
        Pattern(Body(NativeMethod(native, "FairyGUI.Transition", "ApplyValue")), @"::invalidateBatchingEveryFrame\n[^\n]*brfalse[^\n]*\n[^\n]*ldarg\.0\n[^\n]*Transition::_owner\n[^\n]*ldc\.i4\.1\n[^\n]*GComponent::InvalidateBatchingState\(System\.Boolean\)", "And each step of it asks then");
        Check(native.MainModule.GetTypes().SelectMany(type => type.Methods).Where(method => method.HasBody && method.Body.Instructions.Any(row => row.Operand is FieldReference { Name: "invalidateBatchingEveryFrame" })).Select(method => method.Name).OrderBy(name => name, StringComparer.Ordinal).SequenceEqual(new[] { "ApplyValue", "_Play" }), "Nothing else uses that field, so what is off is the mod's");
        Pattern(Body(NativeMethod(native, "FairyGUI.Transition", "PlayItem")), @"GTweener::SetRepeat[\s\S]*GTweener::SetListener\(FairyGUI\.ITweenListener\)", "Its tweens report to it");
        Pattern(Body(NativeMethod(native, "FairyGUI.Container", "InvalidateBatchingState", 1)), @"ldc\.i4 32768\n[^\n]*and\n[\s\S]*ldc\.i4 16384\n[^\n]*or\n", "The nearest batching root is asked, the one called included");
        Pattern(Body(NativeMethod(native, "FairyGUI.Container", "SetRenderingOrder")), @"ldc\.i4 16384\n[^\n]*and\n[^\n]*brfalse[^\n]*\n[^\n]*ldarg\.0\n[^\n]*Container::DoFairyBatching\(\)", "And sorts at the end of its walk");
        var production = WithoutNamespace(ReadSource(context, "src/PlayerIndicatorUi.cs")).Replace("using UnityEngine;", "", StringComparison.Ordinal);
        RunEmbedded(context, stage, "field-indicator-input", Template(context, "focus-tests/field-indicator/RuntimeFixture.cs", pin).Replace("__PRODUCTION__", production, StringComparison.Ordinal), "FieldIndicatorInputTest.Check.Run()", pin, true);
    }
    private static void FieldOpacity(DevContext context, string stage, Action<string> pin)
    {
        using var native = Native(context);
        foreach (var (type, name, result) in new[] { ("FairyGUI.GObject", "get_alpha", "System.Single"), ("FairyGUI.GObject", "get_isDisposed", "System.Boolean"), ("FairyGUI.GObject", "get_parent", "FairyGUI.GComponent"), ("FairyGUI.GObject", "get_displayObject", "FairyGUI.DisplayObject"),
            ("FairyGUI.DisplayObject", "get_visible", "System.Boolean"), ("FairyGUI.DisplayObject", "get_isDisposed", "System.Boolean"), ("GameLogic.GameLogicManager", "get_battle", "GameLogic.BattleLogic") }) ExactMethod(native, type, name, result);
        ExactMethod(native, "FairyGUI.GObject", "set_alpha", "System.Void", "System.Single"); ExactMethod(native, "FairyGUI.DisplayObject", "set_visible", "System.Void", "System.Boolean");
        var visible = native.MainModule.GetType("FairyGUI.GObject").Methods.Where(method => method.Name == "get_internalVisible2" && method.IsAssembly && !method.IsStatic && method.Parameters.Count == 0 && method.ReturnType.FullName == "System.Boolean").ToArray();
        Check(visible.Length == 1, "Internal group-aware visibility ABI"); Pattern(Body(visible[0]), @"::get_group[\s\S]*::get_internalVisible2", "Group-aware internal visibility propagation");
        foreach (var (type, name, pattern) in new[] { ("FairyGUI.GObject", "HandleAlphaChanged", @"::get_displayObject[\s\S]*::set_alpha"), ("FairyGUI.GObject", "HandleVisibleChanged", @"::get_internalVisible2[\s\S]*::set_visible"),
            ("FairyGUI.Container", "Update", @"::get_alpha[\s\S]*mul[\s\S]*UpdateContext::alpha"), ("FairyGUI.DisplayObject", "Update", @"UpdateContext::alpha[\s\S]*DisplayObject::_alpha[\s\S]*mul[\s\S]*NGraphics::Update"),
            ("FairyGUI.DisplayObject", "InternalHitTest", @"DisplayObject::_visible[\s\S]*brfalse[\s\S]*::HitTest"), ("FairyGUI.Container", "Update", @"::get_visible[\s\S]*brfalse[\s\S]*::Update") }) {
            var methods = native.MainModule.GetType(type).Methods.Where(method => method.Name == name && method.Parameters.Count <= 1).ToArray(); Check(methods.Length == 1, "Presentation IL method: " + type + "." + name); Pattern(Body(methods[0]), pattern, "Native alpha/visibility/hit propagation: " + name);
        }
        Check(native.MainModule.GetType("GameLogic.GameLogicManager").BaseType.FullName == "Tools.SimpleSingletonProvider`1<GameLogic.GameLogicManager>" && native.MainModule.GetType("Tools.SimpleSingletonProvider`1").Fields.Count(field => field.Name == "_inst" && field.IsStatic) == 1, "Native game singleton storage");
        ExactField(native, "GameLogic.BattleLogic", "battleInfo", "UI.BattleInfoPanel");
        var ui = native.MainModule.GetType("UI.BasePanel`1").Methods.Where(method => method.Name == "get_ui" && !method.IsStatic && method.IsFamily && method.Parameters.Count == 0 && method.ReturnType.FullName == "T").ToArray();
        Check(native.MainModule.GetType("UI.BattleInfoPanel").BaseType.FullName == "UI.BasePanel`1<UI.UIBattleInfoPanel>" && ui.Length == 1, "Inherited battle UI getter");
        foreach (var name in new[] { "com_AttrInfos", "com_PlayerAttrInfos" }) ExactField(native, "UI.UIBattleInfoPanel", name, "FairyGUI.GComponent");
        var source = WithoutNamespace(ReadSource(context, "src/FieldIndicatorOpacity.cs")); var template = Template(context, "focus-tests/csharp-migration/field-indicator-opacity.template.cs", pin);
        RunEmbedded(context, stage, "field-indicator-opacity", template.Replace("__SOURCE__", source, StringComparison.Ordinal), "BetterAstralParty.OpacityCheck.Run()", pin, true);
        foreach (var (name, before, after) in new[] { ("AlphaGuardMutation", "(alpha == _applied || alpha == _attemptedAlpha)", "true"), ("VisibilityRestoreMutation", "_node.Get<bool>(\"internalVisible2\")", "true"),
            ("HideMutation", "display.Set(\"visible\", false)", "display.Set(\"visible\", true)"), ("PrematureAppliedMutation", "var applied = _original * factor;", "var applied = _original * factor; _applied = applied;") }) {
            var mutated = source.Replace(before, after, StringComparison.Ordinal); Check(mutated != source, "Opacity mutation bound: " + name);
            RunEmbedded(context, stage, name, template.Replace("__SOURCE__", mutated, StringComparison.Ordinal).Replace("namespace BetterAstralParty {", "namespace " + name + " {", StringComparison.Ordinal), name + ".OpacityCheck.Run()", pin, true, expectedFailure: "Opacity assertion");
        }
    }
    private static void FieldCounter(DevContext context, string stage, Action<string> pin)
    {
        var runtime = context.NativeAssemblyPath; pin(runtime);
        if (!context.NativeAssemblyExplicit) Check(context.Hash(runtime) == "24823E7B48A848AAF37098FFD39B3159AF0FA6BC5C7D54A07B89CE7721779B82", "Exact audited historical native runtime SHA-256");
        using var native = Native(context);
        ExactField(native, "Core.Unit.BattleProperty", "Counter", "Tools.ReadOnlyReactiveProperty`1<System.Boolean>");
        ExactField(native, "UI.UICom_AttrInfo", "type", "FairyGUI.Controller");
        ExactField(native, "GameLogic.RoomInfo", "Monsters", "System.Collections.Generic.List`1<GameLogic.RoomPlayer>");
        var jump = native.MainModule.GetType("GameLogic.ReplayLogic").NestedTypes.Single(t => t.Name.StartsWith("<JumpToTurnAsync>", StringComparison.Ordinal));
        Pattern(Body(jump.Methods.Single(m => m.Name == "MoveNext")), @"RebuildRoomFromSnapshot[\s\S]*ReconcilePlayerDatasForReplaySnapshot[\s\S]*PlayCurrentPackage", "Replay seeks restore the room and players before playback");
        var play = native.MainModule.GetType("GameLogic.Replay.ReplayPlayer").NestedTypes.Single(t => t.Name.StartsWith("<PlayAsync>", StringComparison.Ordinal));
        Pattern(Body(play.Methods.Single(m => m.Name == "MoveNext")), @"get_Count\(\)\n[^\n]*ldarg\.0\n[^\n]*::startFrameIndex\n[^\n]*sub\n[^\n]*::set_TotalFrameCount", "Replay can catch up from the exact turn start after a delayed first observation");
        ExactMethod(native, "MonsterAttributeConfigureItem", "get_PveActiveSkillExtra", "Google.Protobuf.Collections.RepeatedField`1<System.Int32>");
        foreach (var type in new[] { "party.model.Hero", "party.protocol.UseEffectCardS2C" })
            ExactMethod(native, type, "get_SkillCds", "Google.Protobuf.Collections.MapField`2<System.Int32,System.Int32>");
        var queue = native.MainModule.GetType("Core.Net.RPCMsgManager").NestedTypes.Single(t => t.Name.StartsWith("<ProcessNextPushRPCMsg>", StringComparison.Ordinal));
        Pattern(Body(queue.Methods.Single(m => m.Name == "MoveNext")), @"get_Item[\s\S]*DealServerCallback[\s\S]*GetResult[\s\S]*RemoveAt", "Presented action stays at the head until the callback completes");
        Pattern(Body(NativeMethod(native, "Core.Net.ByteBuf", "ReadObject", 0)), @"::byteLen[\s\S]*set_readerIndex[\s\S]*ParseFrom", "Client advances its own reader before presentation");
        var skills = ReadSource(context, "src/FieldMonsterSkills.cs");
        ExactMethod(native, "MonsterInfoConfigure", "get_CharacterMap", "System.String");
        ExactMethod(native, "BuffInfoConfigure", "get_Icon", "System.String");
        ExactMethod(native, "CardInfoConfigure", "get_Image", "System.String");
        foreach (var match in new[] { "MatchBuff", "MatchCard" })
            Check(Body(native.MainModule.GetType("UI.CommonUIManager").Methods.Single(m => m.Name == match))
                .Contains("[url=" + match[5..] + ":{0}][color=#FFB425]{1}[/color][/url]", StringComparison.Ordinal), "Skill reference markup: " + match);
        NoPattern(skills, @"ReadObject""|GetContent""|SetField|\.Set\(|RemoveAt|\.Call\(""Request|Subscribe|AddListener", "Passive skill observation never advances the queue or calls a handler");
        ExactMethod(native, "Tools.ReadOnlyReactiveProperty`1", "get_Value", "T"); ExactMethod(native, "GameLogic.BattlePlayerData", "get_Property", "Core.Unit.BattleProperty");
        foreach (var type in new[] { "UI.UICom_AttrInfo", "UI.UICom_PlayerAttrInfo" }) {
            var calls = Calls(ExactMethod(native, type, "get_PlayerData", "GameLogic.BattlePlayerData")); Check(calls.Contains("GameLogic.BattlePlayerData GameLogic.BattleLogic::GetPlayerDataById(System.Int64)", StringComparer.Ordinal) && !calls.Any(call => Regex.IsMatch(call, "Request|Send|RPC|TryShow")), "Counter owner reads only local cache: " + type);
        }
        foreach (var (type, name, result) in new[] { ("UI.UICom_AttrInfo", "txt_Name", "FairyGUI.GTextField"), ("UI.UICom_AttrInfo", "graph_Guide", "FairyGUI.GGraph"), ("UI.UICom_PlayerAttrInfo", "loader_State", "FairyGUI.GLoader") }) ExactField(native, type, name, result);
        foreach (var name in new[] { "get_xMin", "get_yMin", "get_width", "get_height" }) ExactMethod(native, "FairyGUI.GObject", name, "System.Single");
        foreach (var name in new[] { "get_isDisposed", "get_onStage" }) ExactMethod(native, "FairyGUI.GObject", name, "System.Boolean");
        ExactMethod(native, "FairyGUI.GComponent", "get_numChildren", "System.Int32");
        ExactMethod(native, "FairyGUI.GComponent", "GetChildAt", "FairyGUI.GObject", "System.Int32");
        foreach (var name in new[] { "com_AttrInfos", "com_PlayerAttrInfos" }) {
            var parents = native.MainModule.GetTypes().SelectMany(type => type.Fields).Where(field => field.Name == name).ToArray(); Check(parents.Length == 1 && parents[0].IsPublic && parents[0].FieldType.FullName == "FairyGUI.GComponent", "Exact live container: " + name);
        }
        Check(Calls(NativeMethod(native, "Core.Unit.BattleProperty", ".ctor")).Contains("System.Boolean party.model.Hero::get_CanCounter()", StringComparer.Ordinal)
            && Calls(NativeMethod(native, "Core.Unit.BattleProperty", "OnCanCounterChanged")).Contains("System.Boolean party.protocol.HeroCounterChangeS2C::get_CanCounter()", StringComparer.Ordinal), "Counter is native synced constructor/change data");
        var source = ReadSource(context, "src/PlayerIndicatorUi.cs"); var start = source.IndexOf("private static void RefreshCounters", StringComparison.Ordinal); var end = source.IndexOf("internal static void Clear", StringComparison.Ordinal); Check(start >= 0 && end > start, "Exact counter renderer fragment");
        var fragment = source[start..end]; Contains(fragment, new[] { "Field(\"Counter\")?.Get<bool>(\"Value\")", "NativeUi.Icon(ui, \"Com_Icon_Counter\"" }, "Static private counter art and synced getter");
        NoPattern(fragment, "CounterIndicator|Play\\(|RefreshBuff|SetField|OnCanCounterChanged|Request|Subscribe|AddListener|ShowAttrInfo|GetPlayerDataById\"", "Counter has no animation/callback/RPC/buff-ID guess");
        Contains(source, new[] { "RefreshCounters(battleUi!, showPlayers, showSkills);", "foreach (var badge in Counters.Values) GameUi.Dispose(badge.Icon);" }, "Counter scan/cleanup lifecycle");
        var production = WithoutNamespace(source).Replace("using UnityEngine;", "", StringComparison.Ordinal)
            + WithoutNamespace(ReadSource(context, "src/LevelMovePlan.cs")).Replace("using System.Text.RegularExpressions;", "", StringComparison.Ordinal) + WithoutNamespace(ReadSource(context, "src/LevelMove.cs"))
            + WithoutNamespace(ReadSource(context, "src/MoveRestore.cs")).Replace("using UnityEngine;", "", StringComparison.Ordinal)
            + WithoutNamespace(ReadSource(context, "src/FieldMonsterSkills.cs")).Replace("using UnityEngine;", "", StringComparison.Ordinal)
            + WithoutNamespace(ReadSource(context, "src/FieldMonsterSkillsUi.cs")).Replace("using UnityEngine;", "", StringComparison.Ordinal).Replace("using System.Text.RegularExpressions;", "", StringComparison.Ordinal)
            + WithoutNamespace(ReadSource(context, "src/FieldMonsterStickers.cs")).Replace("using UnityEngine;", "", StringComparison.Ordinal).Replace("using System.Text.RegularExpressions;", "", StringComparison.Ordinal)
            + Regex.Replace(WithoutNamespace(ReadSource(context, "src/FieldMonsterTint.cs")), @"(?m)^using [\w.]+;", "");
        RunEmbedded(context, stage, "field-counter", Template(context, "focus-tests/field-indicator/CounterFixture.cs", pin).Replace("__PRODUCTION__", production, StringComparison.Ordinal), "FieldCounterTest.Check.Run()", pin, true);
    }
}
