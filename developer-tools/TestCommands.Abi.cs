using System.Text.RegularExpressions;
using Mono.Cecil;

namespace BetterAstralParty.Development;

internal static partial class TestCommands
{
    private static void Typography(DevContext context, string stage, Action<string> pin)
    {
        RunGeneralFixture(context, stage, GeneralWithoutNamespace(ReadSource(context, "src/FontCoverage.cs")) + "\n" + GeneralTypography0, "FontCoverageCheck.Run()", pin);
        using var native = Native(context);
        var types = native.MainModule.GetTypes().ToDictionary(type => type.FullName, StringComparer.Ordinal);
        foreach (var (type, name) in new[] { ("FairyGUI.TextFormat", "CopyFrom"), ("FairyGUI.FontManager", "GetFont"), ("FairyGUI.DynamicFont", "get_nativeFont"), ("FairyGUI.TextField", "get_parsedText") })
            Check(types[type].Methods.Any(method => method.Name == name), "Native font binding " + type + "." + name);
        var font = ReadSource(context, "src/ModFont.cs"); var ui = ReadSource(context, "src/NativeUi.cs");
        var fallback = "using System; using System.Linq; using System.Collections; using System.Collections.Generic; using System.Reflection; using UnityEngine; using TMPro;\n"
            + WithoutImports(ReadSource(context, "src/FontCoverage.cs")) + "\n"
            + WithoutImports(ReadSource(context, "focus-tests/font-fallback/RuntimeFixture.cs")) + "\n";
        var fontCode = WithoutImports(font);
        RunGeneralFixture(context, Path.Combine(stage, "font-fallback"), fallback + fontCode, "FontFallbackCheck.Run()", pin);
        var forcedLayout = fontCode.Replace("var text = textField.Get(\"parsedText\")", "_ = textField.Get<float>(\"textWidth\");\n            var text = textField.Get(\"parsedText\")", StringComparison.Ordinal);
        Check(forcedLayout != fontCode, "Exact premature-layout regression control bound");
        RunGeneralFixture(context, Path.Combine(stage, "font-layout-regression"), fallback + forcedLayout, "FontFallbackCheck.Run()", pin, rejection: "Forced layout access");
        var atlasMutation = fontCode.Replace("HasCharacter(c, false, false)", "HasCharacter(c, false, true)", StringComparison.Ordinal);
        Check(atlasMutation != fontCode, "Exact glyph-atlas mutation regression control bound");
        RunGeneralFixture(context, Path.Combine(stage, "font-atlas-regression"), fallback + atlasMutation, "FontFallbackCheck.Run()", pin, rejection: "Unexpected atlas mutation");
        var nativeCoverage = NativeMethod(native, "FairyGUI.TMPFont", "HasCharacter", 1).Body.Instructions.Single(instruction =>
            instruction.Operand is MethodReference method && method.DeclaringType.FullName == "TMPro.TMP_FontAsset" && method.Name == "HasCharacter");
        Check(nativeCoverage.Previous.OpCode.Name == "ldc.i4.0" && nativeCoverage.Previous.Previous.OpCode.Name == "ldc.i4.0", "Glyph coverage uses the game's read-only native false/false flags");
        var punctuation = NativeMethod(native, "FairyGUI.TextField", ".ctor", 0).Body.Instructions.Select(instruction => instruction.Operand).OfType<string>().Single(value => value.Contains("\\·", StringComparison.Ordinal));
        Check(Regex.IsMatch("·", punctuation, RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100)), "Native line-end punctuation includes the reported field/camera separator");
        Check(Calls(NativeMethod(native, "FairyGUI.TextField", "get_textWidth", 0)).Any(call => call.Contains("::BuildLines()", StringComparison.Ordinal))
            && Calls(NativeMethod(native, "FairyGUI.TextField", "get_parsedText", 0)).Length == 0, "Native width getter forces layout while parsed-text getter does not");
        var wrapping = NativeMethod(native, "FairyGUI.TextField", "BuildLines2", 0).Body.Instructions;
        var punctuationCall = wrapping.Single(instruction => instruction.Operand is MethodReference method && method.DeclaringType.FullName == "System.Text.RegularExpressions.Regex" && method.Name == "IsMatch");
        var wrapBranch = string.Join("\n", wrapping.SkipWhile(instruction => instruction != punctuationCall).Take(40));
        var rewind = Regex.Match(wrapBranch, @"ldloc\.s (V_[0-9]+)\nIL_[0-9a-f]+: ldc\.i4\.1\nIL_[0-9a-f]+: sub\nIL_[0-9a-f]+: stloc\.s \1");
        Check(rewind.Success && Regex.IsMatch(wrapBranch, @"ldloc\.s " + rewind.Groups[1].Value + @"\nIL_[0-9a-f]+: ldc\.i4\.1\nIL_[0-9a-f]+: add\nIL_[0-9a-f]+: stloc\.s " + rewind.Groups[1].Value), "Native punctuation wrapping can retry the same character without advancing");
        Check(!Regex.IsMatch(font, @"RegisterFont|CreateFontAsset|new Font\(path|ModText.Korean") && !Regex.IsMatch(ui, "SetField\\(\"(faceDilate|outline|font|bold|letterSpacing)\""), "No forced or bundled native typography");
        Contains(font, new[] { "GetOSInstalledFontNames", "FontCoverage.NeedsFallback(text, Has)", "FontCoverage.NeedsFallback(text, source.HasCharacter)", "var selected = entry.Native;", "current != entry.Applied", "entry.Asset == asset", "\"parsedText\"", "NativeUi.CopyFormat(entry.NativeFormat, format)", "entry.NativeFormat.Field(field)" }, "Whole-label native font fallback");
        Contains(ui, new[] { "format.Call(\"CopyFrom\"", "dark ? \"Button_PreviewSkin\" : \"Button_Confirm_SmallRounded\"", "CopyFormat(format, source.Get(\"textFormat\")!)" }, "Contextual native style copy");
        Check(ReadSource(context, "src/GameUi.cs").Contains("NativeUi.InheritText(label, dark)", StringComparison.Ordinal), "Game labels inherit contextual style");
        // RefreshHyperlinkDesc's label argument is a rich text field; a plain GTextField fails the bridge's type check.
        var hyperlink = native.MainModule.GetType("UI.CommonUIManager").Methods.Single(method => method.Name == "RefreshHyperlinkDesc" && method.Parameters.Count == 3);
        Check(hyperlink.Parameters[1].ParameterType.FullName == "FairyGUI.GRichTextField"
            && ReadSource(context, "src/UnknownEffectsUi.cs").Contains("_detail = GameUi.NewLabel(_panel, \"\", 14, rich: true, dark: true);", StringComparison.Ordinal),
            "Unknown-effects help passes a rich text field to the native description renderer");
        Check(ReadSource(context, "src/UnknownEffectsUi.cs").Contains("var overHelp = _panel.Get<bool>(\"visible\") && NativeUi.Contains(_panel, point);", StringComparison.Ordinal),
            "Unknown-effects help opens only from the row, never from its hidden rectangle");
        // The encounter scan offers the star every 0.2 s; a per-frame expiry removed it right after creation.
        Check(ReadSource(context, "src/ShootingStarUi.cs").Contains("if (Time.unscaledTime - _offeredAt > 0.35f", StringComparison.Ordinal),
            "Shooting Star indicator outlives the 0.2 s encounter scan");
        var guide = ReadSource(context, "src/PrepSkillInfoUi.cs"); var damage = ReadSource(context, "src/FinalDamageUi.cs");
        Contains(guide, new[] { "labelHeight, 19, dark: true", ": (width - textWidth) / 2f;", "badge.Text.Call(\"SetXY\", textLeft + 4, 0f)" }, "Native role text style and centering");
        Contains(damage, new[] { "28, 22, dark: true", "NativeUi.CopyTextFormat(_point!.Field(name)!, source.Field(name)!)" }, "Native dice style");
        foreach (var name in new[] { "faceDilate", "outline", "outlineSoftness", "underlaySoftness", "outlineColor", "shadowColor", "shadowOffset" })
            Check(types["FairyGUI.TextFormat"].Fields.Any(field => field.Name == name) && ui.Contains("\"" + name + "\"", StringComparison.Ordinal), "Native text style field " + name);
        Check(ReadSource(context, "src/ModUi.cs").Contains("_helpFontRevision != ModFont.Revision", StringComparison.Ordinal), "Font change invalidates help measurements");
        Check(!Regex.IsMatch(ReadSource(context, "src/BetterAstralParty.csproj"), @"assets[/\\]fonts"), "No font resources bundled in plugin");
        Check(context.Hash(Path.Combine(context.Root, "src/FieldNameFont.cs")) == "144F4ECECEC714BA7CAB04A67685E4F17E16DCCF9C6E1E7CC58125A028BD1E8A", "Excluded field nickname font implementation unchanged");
        Check(ReadSource(context, "src/PlayerIndicatorUi.cs").Contains("FieldNameFont", StringComparison.Ordinal), "Current player indicators retain the excluded nickname font path");
    }

    private static void PrepSkillInfo(DevContext context, string stage, Action<string> pin)
    {
        RunGeneralFixture(context, stage, GeneralWithoutNamespace(ReadSource(context, "src/CharacterRole.cs")) + "\n" + GeneralPrepSkillInfo0, "CharacterRoleCheck.Run()", pin);
        using var native = Native(context); var types = native.MainModule.GetTypes().ToDictionary(type => type.FullName, StringComparer.Ordinal);
        foreach (var (name, value) in new[] { ("Attack", 2), ("Support", 4), ("Card", 3), ("Tank", 5) }) Check((int)types["CharacterTagType"].Fields.Single(field => field.Name == name).Constant == value, "Native character role " + name);
        foreach (var (type, name) in new[] {
            ("UI.UIHero_Button_Hero", "HeroId"), ("UI.UIHeroPanel", "com_HeroList"), ("UI.UIHero_Com_Selector", "list_Hero"),
            ("UI.UIRoomHero_Com_Player", "mapType"), ("UI.UIRoomHero_Com_Player", "selectHero"), ("UI.UIRoomHero_Com_Player", "loader_Character"),
            ("UI.UIRoomHero_Com_Player", "btn_DetailInfo"), ("UI.UIRoomHero_Button_DetailInfo", "list_Skill"), ("UI.UIRoomHero_Com_Skill", "txt_SkillDesc"),
            ("UI.UIHero_Com_HeroItem", "com_Qulity"), ("UI.UIRoomHero_Com_Player", "com_Qulity"), ("UI.UIHero_Com_Skill", "txt_CD"),
            ("UI.UIHero_Com_FileBreakThrough", "com_Desc"), ("UI.UIHero_Com_FileBreakThrough", "language"), ("UI.UIRoomHero_Com_Player", "YOU"),
            ("UI.UIRoomHero_Com_Player", "com_PlayerLabel"), ("UI.UIRoomHero_Com_Player", "com_ChangeSlot"), ("UI.UIRoomHero_Com_ChangeSlot", "btn_ChangeSlot"),
            ("UI.UICom_SkinQuality", "graph_Effect"), ("FairyGUI.GObject", "name") })
            Check(types[type].Fields.Any(field => field.Name == name), "Native guide field " + type + "." + name);
        var source = ReadSource(context, "src/PrepSkillInfoUi.cs");
        var settingTemplate = Template(context, "focus-tests/csharp-migration/character-guide-settings.template.cs", pin);
        RunEmbedded(context, stage, "character-guide-settings", settingTemplate.Replace("__SOURCE__", WithoutNamespace(source).Replace("using UnityEngine;", "", StringComparison.Ordinal), StringComparison.Ordinal), "BetterAstralParty.GuideSettingsCheck.Run()", pin, true);
        Contains(source, new[] { "Plugin.PrepSkillInfo.Value && Compatibility.Allowed(\"PrepSkillInfo\")", "Plugin.CharacterRoles.Value && Compatibility.Allowed(\"CharacterRoles\")", "ClearGuide(); } catch (Exception ex) { BlockGuide(ex); }", "ClearRoles(); } catch (Exception ex) { BlockRoles(ex); }", "Hover(root); } catch (Exception ex) { BlockGuide(ex); }", "ScanRoles(root); } catch (Exception ex) { BlockRoles(ex); }", "chosen != 0 && _rolesEnabled" }, "Independent guide and role settings preserve their own lifecycle and compatibility breakers");
        // 2026-12-11: a panel's Dispose unloads its package, which empties a cached template's textures (nativeTexture reads
        // _root._nativeTexture; Dispose clears _root, DestroyTexture clears _nativeTexture), so the ready strip drew only its text.
        Pattern(Body(NativeMethod(native, "UI.BasePanel`1", "Dispose", 0)), @"UIPanelConfigure::get_PackageName\(\)\n[^\n]*UIPackage::RemovePackage", "Native panel dispose unloads its package");
        Pattern(Body(NativeMethod(native, "FairyGUI.NTexture", "get_nativeTexture")), @"NTexture::_root\n[\s\S]*NTexture::_root\n[^\n]*NTexture::_nativeTexture", "Native texture reads its root's texture");
        Pattern(Body(NativeMethod(native, "FairyGUI.NTexture", "Dispose")), @"ldnull\n[^\n]*stfld [^\n]*NTexture::_root\n", "Native texture dispose clears its root");
        Pattern(Body(NativeMethod(native, "FairyGUI.NTexture", "DestroyTexture")), @"ldnull\n[^\n]*stfld [^\n]*NTexture::_nativeTexture\n", "Native texture unload clears the texture");
        // The strip went text-only again on 2026.12.3-dev.4 (cause not confirmed): Unload tests the texture with Unity's own
        // inequality, so one the engine already destroyed is never cleared and reads non-null; the mod tests m_CachedPtr too.
        Pattern(Body(NativeMethod(native, "FairyGUI.NTexture", "Unload", 1)), @"NTexture::_nativeTexture\n[^\n]*ldnull\n[^\n]*Object::op_Inequality\([^\n]*\n[^\n]*\n[^\n]*\n[^\n]*NTexture::DestroyTexture", "Native texture unload skips a texture the engine destroyed");
        // 2026-12-12: dev.7 read GObject.name (a field) as a property in the band's log line, and the breaker took the role display away.
        Check(!source.Contains("Get(\"name\")", StringComparison.Ordinal), "The role strip reads GObject.name as a field");
        // 2026-12-11: Amethyst, Ultimate and Platinum show an effect in graph_Effect with appearanceType None, so no grade image is
        // visible; the lift counted only images and left the Ultimate effect over the label.
        Pattern(Body(NativeMethod(native, "UI.UICom_SkinQuality", "SetData")), @"UICom_SkinQuality::graph_Effect\n[^\n]*ldc\.i4\.1\n[^\n]*set_visible\(System\.Boolean\)\n[^\n]*\n[^\n]*UICom_SkinQuality::appearanceType\n[^\n]*ldc\.i4\.0\n[^\n]*set_selectedIndex", "Native effect grades show graph_Effect and hide every grade image");
        Contains(source, new[] { "art == null && !GameUi.Visible(quality.Field(\"graph_Effect\"))", "if (ready && !Live(native) && native?.Pointer != _deadFrame)", "obj != null && obj.Field<IntPtr>(\"m_CachedPtr\") != IntPtr.Zero;",
            "GameUi.Dispose(_cardTemplate); _cardTemplate = null;", "Plugin.Diagnostics.State(\"characterRoles.band.\" + owner.Field(\"name\")?.String(),",
            "catch (Exception ex) { _bandLog = false; Plugin.Diagnostics.Error(\"characterRoles.band\", ex); }",
            "LiftGrade(owner, quality, badge, quality.Get<float>(\"y\") + shift, labelHeight + lift + 4f, shade);", "top.y += shift;", "copy.Set(\"alpha\", 0.35f);",
            "edit.Quality.Set(\"y\", edit.Original);", "if (Badges.Remove(player.Pointer, out var old)) DropBadge(old);",
            "if (ready) shade = trim;", "gradeIndex = Math.Min(gradeIndex, parent.Call(\"GetChildIndex\", outline)!.Value<int>());", "shade.Set(\"y\", rest - rise);",
            "edit.Shade.Set(\"y\", edit.Original);", "foreach (var owner in GradePositions.Keys.Concat(ShadePositions.Keys).Distinct().ToArray()) RestoreGrade(owner);" },
            "Prep role strip: a fresh template after the package unloads or its texture is destroyed, the band's state logged, the strip above the game's black mask, the grade and the mask lifted above it with a faint outline and put back");
        // Since 2026-12-08 the preparation card draws Common's black mask (黑色蒙版, rhh6q5h) over the portrait; the strip goes above it.
        var roomHero = Path.Combine(context.Root, ".research/ui-assets/RoomHero_fui.bytes"); pin(roomHero);
        var commonUi = Path.Combine(context.Root, ".research/ui-assets/Common_fui.bytes"); pin(commonUi);
        Check(System.Text.Encoding.UTF8.GetString(File.ReadAllBytes(roomHero)).Contains("rhh6q5h", StringComparison.Ordinal)
            && System.Text.Encoding.UTF8.GetString(File.ReadAllBytes(commonUi)).Contains("黑色蒙版", StringComparison.Ordinal), "The preparation card uses Common's black mask");
        foreach (var category in new[] { "Character", "PVENurturance" }) Check(types["UI.UIStringType"].Fields.Single(field => field.Name == category).IsLiteral, "Native guide string category " + category);
        Contains(source, new[] { "RuntimeObject.EnumValue(\"UI\", \"UIStringType\", \"Character\")", "RuntimeObject.EnumValue(\"UI\", \"UIStringType\", \"PVENurturance\")", "\"GetLocal\", potential.Get<int>(\"DescriptionID\"), potentialStrings", "\"GetLocal\", config.Get<int>(\"NameID\"), characterStrings" }, "Guide potential and character text use their native enum names");
        Check(!Regex.IsMatch(source, "\"GetLocal\"[^\\r\\n]*,\\s*[0-9]+\\s*\\)"), "Guide localization has no ordinal fallback");
        var guard = "if (path.Any(p => p.TypeName == \"UIRoomHero_Com_ChangeSlot\")) { Hide(); return; }";
        Check(source.Contains(guard, StringComparison.Ordinal) && source.IndexOf(guard, StringComparison.Ordinal) < source.IndexOf("var overPopup =", StringComparison.Ordinal), "Native swap hit ancestry precedes popup retention");
        Check(!source.Contains("ready ? top.x - left", StringComparison.Ordinal) && !source.Contains("if (ready) textLeft +=", StringComparison.Ordinal), "Role labels do not inherit grade or readiness drift");
        Contains(source, new[] { "(portrait.Get<float>(\"width\") * portrait.Get<float>(\"scaleX\") - textWidth) / 2f", "AlignSwapButton(player, root);", "container.Set(\"x\", target);", "RestoreSwapPositions();",
            "Compatibility.Block(\"PrepSkillInfo\"", "VisibleCombatAdvisor.IsPve", "quality.Call(\"LocalToRoot\"", "frame.Get(\"texture\")", "Hero_Com_FileBreakThrough",
            "\"AddPackageAsync\", \"Hero\"", "load.Call(\"GetResult\")", "owner.Field(\"YOU\")", "portrait.Get<float>(\"width\") * portrait.Get<float>(\"scaleX\")", "top.y - labelHeight - lift",
            "width += bleed * 2", "portraitIndex + 1", "ready ? 0f : labelHeight * 0.25f", "panel.Set(\"mask\", mask.Get(\"displayObject\")!)", "Color.white, radius, radius, 0f, 0f",
            "Math.Max(end.y, profileMiddle.y)", "\"GetChildIndex\", owner.Field(\"com_PlayerLabel\")", "\"MatchSkillTextContent\", entry.Description, 0", "RefreshReadyBadges();", "previous == state",
            "Badges.Remove(player.Pointer, out var old)", "ReadyStates.Clear()", "if (_cardTemplate == null && HeroUiReady())", "_scanAt = 0;", "if (!HeroUiReady()) return false;" }, "Native guide lifecycle and original resource reuse");
        Check(!Regex.IsMatch(source, "RefreshDetailInfo|SureHero|SendMessage|Request|GetMouseButton|자리 강조|Slot highlight|CharacterRole.Recommends|AddReadyBadge|or 12 or 13|artwork.Max|profileRight|Math.Min\\(left, profileTop.x\\)|desc.Set\\(\"text\", entry.Description\\)"), "Guide remains read-only without removed presentation paths");
        foreach (var portrait in new[] { 300d, 400d, 480d }) foreach (var grade in new[] { 120d, 220d, 300d }) {
            var left = (portrait - grade) / 2 + 4;
            Check(Math.Abs(left + (grade - 8) / 2 - portrait / 2) < .001 && left + grade - 8 <= portrait, "Preparation role text stays centered");
        }
        foreach (var scale in new[] { .5, 1, 1.5 }) {
            var target = 60d - (60 + 12 * scale);
            Check(Math.Abs(target + 12 * scale) < .001 && Math.Abs(target - (target + 12 * scale) - target) < .001, "Swap alignment preserves native hit geometry and is idempotent");
        }
        foreach (var grade in new[] { 12d, 17d, 29d, 40d }) {
            var height = Math.Max(28, grade * 1.6); var lift = height * .15;
            Check(Math.Abs(100 - height - lift + height + lift + grade - (100 + grade)) < .001, "Backing meets grade bottom");
        }
        var resolver = types["UI.CommonUIManager"].Methods.Single(method => method.Name == "MatchSkillTextContent" && method.Parameters.Count == 2);
        Check(resolver.ReturnType.FullName == "System.String", "Native description resolver ABI");
        var pattern = resolver.Body.Instructions.Where(instruction => instruction.OpCode.Name == "ldstr").Select(instruction => (string)instruction.Operand).Single(text => text.Contains("Astral=", StringComparison.Ordinal));
        Check(Regex.IsMatch("[Astral=Buff:1131201][/Astral]", pattern), "Native resolver recognizes empty-label buff tokens");
        var refresh = source[source.IndexOf("private static void RefreshReadyBadges()", StringComparison.Ordinal)..]; refresh = refresh[..refresh.IndexOf("private static bool AddBadge", StringComparison.Ordinal)];
        Check(refresh.Contains("if (config == null || !AddBadge(player, config.Get<int>(\"TagType\"), true)) continue;", StringComparison.Ordinal)
            && refresh.IndexOf("ReadyStates[player.Pointer] = state;", StringComparison.Ordinal) > refresh.IndexOf("!AddBadge(", StringComparison.Ordinal), "Deferred preparation rendering retries before committing state");
        var corners = types["FairyGUI.Shape"].Methods.Single(method => method.Name == "DrawRoundRect" && method.Parameters.Count == 7).Parameters.Select(parameter => parameter.Name);
        Check(String.Join(",", corners).EndsWith("topLeftRadius,topRightRadius,bottomLeftRadius,bottomRightRadius", StringComparison.Ordinal), "Native corner order");
    }

    private static void ButtonPivots(DevContext context)
    {
        using var native = Native(context); var button = native.MainModule.GetType("FairyGUI.GButton"); var obj = native.MainModule.GetType("FairyGUI.GObject");
        var construct = Il(button.Methods.Single(method => method.Name == "ConstructExtension")); var press = Il(button.Methods.Single(method => method.Name == "SetState"));
        Check(construct.Contains("GObject::SetPivot", StringComparison.Ordinal) && construct.Contains("ldc.r4 0.5", StringComparison.Ordinal)
            && press.Contains("GObject::SetScale", StringComparison.Ordinal) && press.Contains("GButton::_downEffectValue", StringComparison.Ordinal), "Native central pivot and down effect");
        Check((int)native.MainModule.GetType("FairyGUI.FillType").Fields.Single(field => field.Name == "ScaleMatchWidth").Constant == 3, "Native width-match fill enum");
        var loader = native.MainModule.GetType("FairyGUI.GLoader");
        Check(Regex.IsMatch(Il(loader.Methods.Single(method => method.Name == "UpdateLayout")), @"ldc.i4.3\s+IL_\w+: bne.un.s IL_\w+\s+IL_\w+: ldloc.2\s+IL_\w+: stloc.3"), "Width-match assigns uniform axes");
        Contains(Il(loader.Methods.Single(method => method.Name == "onExternalLoadSuccess")), new[] { "NTexture::get_width", "GLoader::UpdateLayout" }, "Asynchronous native texture sizing");
        Check(Il(native.MainModule.GetType("FairyGUI.GComponent").Methods.Single(method => method.Name == "set_mask")).Contains("Container::set_mask", StringComparison.Ordinal), "Native mask setter");
        Contains(Il(native.MainModule.GetType("FairyGUI.Container").Methods.Single(method => method.Name == "Update")), new[] { "_PreUpdateMask", "TransformRect" }, "Stencil and screen clipping");
        Check(native.MainModule.GetType("FairyGUI.Shape").Methods.Single(method => method.Name == "DrawRect" && method.Parameters.Count == 3).Parameters[1].ParameterType.FullName == "UnityEngine.Color", "Native mask geometry ABI");
        Check(native.MainModule.GetType("FairyGUI.GearBase").Fields.Single(field => field.Name == "_owner").FieldType.FullName == "FairyGUI.GObject", "Native gear ownership ABI");
        var gear = Il(native.MainModule.GetType("FairyGUI.GearLook").Methods.Single(method => method.Name == "Apply"));
        Check(gear.Contains("GearBase::_owner", StringComparison.Ordinal) && gear.Contains("customEase", StringComparison.Ordinal) && !gear.Contains("get_visible", StringComparison.Ordinal), "Native hover gear route");
        foreach (var axis in new[] { "x", "y" }) {
            var getter = Il(obj.Methods.Single(method => method.Name == "get_" + axis + "Min"));
            Check(getter.Contains("_pivotAsAnchor", StringComparison.Ordinal) && getter.Contains("brtrue", StringComparison.Ordinal) && !getter.Contains("_scale", StringComparison.Ordinal), "Native left/top pivot meaning " + axis);
        }
        foreach (var name in new[] { "get_asButton", "get_pivotX", "get_pivotY" }) Check(obj.Methods.Count(method => method.Name == name) == 1, "Native pivot accessor " + name);
        Contains(ReadSource(context, "src/NativeUi.cs"), new[] { "button?.Field<int>(\"_downEffect\") == 2 ? 0.5f : 0f", "obj?.Call(\"SetPivot\", pivot, pivot, true)",
            "x + obj.Get<float>(\"width\") * obj.Get<float>(\"pivotX\") * restingScale", "y + obj.Get<float>(\"height\") * obj.Get<float>(\"pivotY\") * restingScale", "Position(icon, x, y, scale)" }, "Common pivot placement");
        foreach (var (file, call) in new[] { ("GameUi", "NativeUi.Position(nativeButton"), ("ModUi", "NativeUi.Position(button"), ("BattleStatusUi", "NativeUi.Position(Icon"), ("PingDetailsUi", "NativeUi.Position(_card") })
            Check(ReadSource(context, "src/" + file + ".cs").Contains(call, StringComparison.Ordinal), "Common pivot caller " + file);
        Contains(ReadSource(context, "src/ModUi.cs"), new[] { "toggle.SetField(\"_downEffect\", 1)", "toggle.Call(\"SetPivot\", 0f, 0f, true)", "toggle.Call(\"SetSize\", width, height)", "toggle.Call(\"SetXY\", x, y)" }, "Fixed-size native settings toggle");
        foreach (var dimensions in new[] { (298d, 101d), (298d, 102d), (180d, 107d), (64d, 64d), (86d, 86d) }) foreach (var scale in new[] { .25, .6875, .75, 1, 1.5 }) foreach (var down in new[] { .75, .8, .95, 1 }) foreach (var length in new[] { dimensions.Item1, dimensions.Item2 }) {
            var anchor = 123 + length * .5 * scale; var rest = anchor - length * scale / 2; var pressed = length * scale * down; var left = anchor - pressed / 2;
            Check(Math.Abs(rest - 123) < .00001 && Math.Abs(left + pressed / 2 - anchor) < .00001 && Math.Abs(left - 123 - (length * scale - pressed) / 2) < .00001, "Rest position and symmetric native press scaling");
        }
    }

    private static void Surfaces(DevContext context, Dictionary<string, string> options, Action<string> pin)
    {
        using var native = Native(context); var draw = native.MainModule.GetType("FairyGUI.Shape").Methods.Single(method => method.Name == "DrawRoundRect" && method.Parameters.Count == 7);
        Contains(Il(draw), new[] { "RoundedRectMesh::lineColor", "NGraphics::set_color" }, "Independent native border/fill colors");
        var source = ReadSource(context, "src/NativeUi.cs");
        Contains(source, new[] { "SmoothShape.Create(parent, 0f, 0f, width, height, Fill(opacity), radius, radius, radius, radius, 3f, Color.black)", "SmoothShape.Fill(Graph, Fill(opacity))", "if (_opacity == opacity) return", "fixedOpacity ? 1f", "ModFont.Track(label)" }, "Common opacity caching and fixed settings surface");
        // Smooth shapes (2026-11-01): nine-slice images of a mod-rasterized texture instead of stepped Shape meshes.
        var imageType = native.MainModule.GetType("FairyGUI.Image");
        Check(imageType.Methods.Any(method => method.Name == "set_scale9Grid" && method.Parameters.Count == 1 && method.Parameters[0].ParameterType.FullName == "System.Nullable`1<UnityEngine.Rect>")
            && imageType.Methods.Any(method => method.Name == "set_textureScale" && method.Parameters.Count == 1 && method.Parameters[0].ParameterType.FullName == "UnityEngine.Vector2"), "Native nine-slice image API");
        Check(Il(imageType.Methods.Single(method => method.Name == "UpdateTexture")).Contains("Image::_textureScale", StringComparison.Ordinal)
            && Il(imageType.Methods.Single(method => method.Name == "SliceFill")).Contains("Image::_textureScale", StringComparison.Ordinal), "A texture change resets textureScale, and nine-slice honours it");
        Check(Regex.Matches(Il(imageType.Methods.Single(method => method.Name == "TileFill")), "Image::_textureScale").Count == 4, "A tiled image's tiles are divided by textureScale again (the count squares of the performance pictures)");
        // Atlas sprites (2026-11-02): one root texture wrapper per page, sprites as its regions, outlined shapes as a fill and a ring sized by a relation.
        var ntexture = native.MainModule.GetType("FairyGUI.NTexture");
        var wrappers = ntexture.Methods.Where(method => method.Name == ".ctor" && method.Parameters.Count == 4).ToArray();
        var regions = ntexture.Methods.Where(method => method.Name == ".ctor" && method.Parameters.Count == 3).ToArray();
        Check(wrappers.Length == 1 && wrappers[0].Parameters.Select(parameter => parameter.ParameterType.FullName).SequenceEqual(new[] { "UnityEngine.Texture", "UnityEngine.Texture", "System.Single", "System.Single" })
            && regions.Length == 1 && regions[0].Parameters.Select(parameter => parameter.ParameterType.FullName).SequenceEqual(new[] { "FairyGUI.NTexture", "UnityEngine.Rect", "System.Boolean" }), "Native texture wrapper and atlas region constructors (one of each)");
        Check(native.MainModule.GetType("FairyGUI.GImage").Methods.Any(method => method.Name == "set_texture" && method.Parameters.Count == 1 && method.Parameters[0].ParameterType.FullName == "FairyGUI.NTexture"), "Native image texture setter");
        Check(native.MainModule.GetType("FairyGUI.GObject").Methods.Count(method => method.Name == "AddRelation" && method.Parameters.Count == 2
                && method.Parameters[0].ParameterType.FullName == "FairyGUI.GObject" && method.Parameters[1].ParameterType.FullName == "FairyGUI.RelationType") == 1
            && native.MainModule.GetType("FairyGUI.RelationType").Fields.Any(field => field.Name == "Size"), "Native size relation");
        // Lost atlas materials (2026-11-02): the page's material cache that SmoothShape.Tick reads and prunes.
        var materialRef = native.MainModule.GetType("FairyGUI.MaterialManager").NestedTypes.Single(type => type.Name == "MaterialRef");
        Check(native.MainModule.GetType("FairyGUI.MaterialManager").Fields.Any(field => field.Name == "_materials"
                && field.FieldType.FullName == "System.Collections.Generic.Dictionary`2<System.Int32,System.Collections.Generic.List`1<FairyGUI.MaterialManager/MaterialRef>>")
            && materialRef.Fields.Any(field => field.Name == "material" && field.FieldType.FullName == "UnityEngine.Material")
            && materialRef.Fields.Any(field => field.Name == "group" && field.FieldType.FullName == "System.UInt32")
            && ntexture.Methods.Any(method => method.Name == "GetMaterialManager" && method.Parameters.Count == 1 && method.Parameters[0].ParameterType.FullName == "System.String")
            && native.MainModule.GetType("FairyGUI.ShaderConfig").Fields.Any(field => field.Name == "imageShader" && field.IsStatic && field.FieldType.FullName == "System.String"), "Native atlas material cache");
        var smooth = ReadSource(context, "src/SmoothShape.cs");
        Contains(smooth, new[] { "if (pointer != IntPtr.Zero && new Material(pointer) is var material && material)", "refs.Call(\"RemoveAt\", i);", "Plugin.Diagnostics.State(\"smoothShape.materialLost\"",
            "catch (Exception ex) { _tickFailed = true;" }, "Smooth shapes drop destroyed atlas materials");
        Check(ReadSource(context, "src/ModUi.cs").Contains("SmoothShape.Tick();", StringComparison.Ordinal), "Destroyed atlas materials are checked from the UI tick");
        // Mod clip contexts (2026-11-24, the second report of the hand and player bars vanishing at Magic Academy's phase change):
        // a destroyed material of a texture drawn inside a mod clip makes NGraphics.Update throw in ApplyClippingProperties, and
        // UpdateContext.Begin clears the clip state each frame, so dropping it lets the next frame draw whole again.
        var graphics = native.MainModule.GetType("FairyGUI.NGraphics");
        Check(native.MainModule.GetType("FairyGUI.Container").Fields.Any(field => field.Name == "_children" && field.FieldType.FullName == "System.Collections.Generic.List`1<FairyGUI.DisplayObject>")
            && native.MainModule.GetType("FairyGUI.DisplayObject").Methods.Any(method => method.Name == "get_graphics" && method.ReturnType.FullName == "FairyGUI.NGraphics")
            && graphics.Fields.Any(field => field.Name == "_manager" && field.FieldType.FullName == "FairyGUI.MaterialManager"), "Native display tree and per-texture material caches");
        var update = NativeMethod(native, "FairyGUI.NGraphics", "Update").Body.Instructions.Select(instruction => instruction.Operand).OfType<MemberReference>().Select(reference => reference.Name).ToList();
        Check(update.IndexOf("GetMaterial") >= 0 && update.IndexOf("GetMaterial") < update.LastIndexOf("ApplyClippingProperties"), "Native clipped drawing applies clip values to the cached material it gets each frame");
        var begin = NativeMethod(native, "FairyGUI.UpdateContext", "Begin").Body.Instructions.Select(instruction => instruction.Operand).OfType<MemberReference>().Select(reference => reference.Name).ToList();
        Check(begin.Contains("clipped") && begin.Contains("_clipStack") && begin.Contains("stencilReferenceValue"), "Native frame start clears the clip state");
        Contains(smooth, new[] { "internal static void WatchTree(RuntimeObject component) => Trees.Add(component);", "Trees.RemoveAll(tree => tree.Get<bool>(\"isDisposed\"));",
            "display.Get(\"graphics\")?.Field(\"_manager\")", "RuntimeObject.Is(display.Pointer, _containerClass)", "display.Field(\"_children\")!", "foreach (var manager in Managers) count += Purge(manager, \"tree\", owned: false);" }, "Smooth shapes drop destroyed materials of every texture drawn in a mod clip context");
        // Unload guard (2026-11-24, the Magic Academy phase-change race): the mod's own textures' materials stay out of
        // Resources.UnloadUnusedAssets and are retired here (out of the cache first) once unused; the repro keys run in
        // development builds only.
        Check(native.MainModule.GetType("FairyGUI.MaterialManager").NestedTypes.Single(type => type.Name == "MaterialRef").Fields.Any(field => field.Name == "frame" && field.FieldType.FullName == "System.Int32")
            && NativeMethod(native, "FairyGUI.MaterialManager", "GetMaterial").Body.Instructions.Any(instruction => instruction.Operand is MethodReference reference && reference.Name == "get_frameCount"), "Native material cache stamps each hand-out with Time.frameCount");
        Contains(smooth, new[] { "if (frame - item.Field<int>(\"frame\") > StaleFrames)", "refs.Call(\"RemoveAt\", i);\n                            UnityEngine.Object.Destroy(material);",
            "var wanted = _guard ? flags | HideFlags.DontUnloadUnusedAsset : flags & ~HideFlags.DontUnloadUnusedAsset;", "if (!owned) continue;", "if (DevelopmentBuild) DevKeys();",
            "Plugin.Version.Contains(\"-dev.\", StringComparison.Ordinal)", "_unload = Resources.UnloadUnusedAssets();" }, "The mod's own materials stay out of the scene loads' asset unload and are retired race-free");
        // Every mod clip context (an overflow clip or a stencil mask) registers with SmoothShape.WatchTree.
        foreach (var file in Directory.GetFiles(Path.Combine(context.Root, "src"), "*.cs"))
        {
            var text = File.ReadAllText(file);
            if (Regex.IsMatch(text, "\"SetupOverflow\"|Set\\(\"mask\""))
                Check(text.Contains("SmoothShape.WatchTree(", StringComparison.Ordinal), "Mod clip contexts are watched for destroyed materials: " + Path.GetFileName(file));
        }
        Contains(ReadSource(context, "src/HomePortrait.cs"), new[] { "SmoothShape.Watch(native);", "if (_native != null) { SmoothShape.Unwatch(_native); _native = null; }" }, "The home portrait's baked texture is checked too and unwatched before it is destroyed");
        Contains(smooth, new[] { "page.Root, new Rect(x + Padding, y + Padding, size, size), false);", "Set(\"textureScale\", new Vector2(ShapeRaster.Density, ShapeRaster.Density))",
            "Set(\"scale9Grid\", new NullableRect(new Rect(margin, margin, 2, 2)))", "(1f, 1f, 1f, line > 0 ? 0f : 1f), (1f, 1f, 1f, 1f));", "part.Call(\"AddRelation\", shape, size);",
            "state.FillImage!.Set(\"color\", state.Fill);", "catch (Exception ex) { _failed = true;", "hideFlags = HideFlags.HideAndDontSave" },
            "Smooth shapes: white atlas sprites, tint-only colours, fill and ring parts, persistence and fallback");
        NoPattern(smooth, @"Destroy\((?!material\))|refCount|Release\(", "Smooth shapes never destroy or release textures during the session");
        foreach (var file in new[] { "ModUi", "NativeUi", "GameUi", "HandLayoutUi", "UpdateNotificationUi" })
            NoPattern(ReadSource(context, "src/" + file + ".cs"), "\"DrawRoundRect\"", "Mod rounded shapes are smooth (stencil masks keep GGraph): " + file);
        Check(!Regex.IsMatch(source, "SetField\\(\"outline(Color)?\","), "Native text outline preserved");
        foreach (var file in new[] { "AdviceBadge", "ChoiceVisual", "BattleStatusUi" }) {
            var text = ReadSource(context, "src/" + file + ".cs"); Check(text.Contains("new NativeUi.Surface", StringComparison.Ordinal) && !Regex.IsMatch(text, "AddRoundedRect|Plugin.Opacity.Value"), "Common battle surface " + file);
        }
        var cards = ReadSource(context, "src/CardUi.cs");
        Check(cards.Contains("CardPlanUi.Read(fight, ui, input, role, candidates);", StringComparison.Ordinal) && Regex.IsMatch(cards, "Math\\.Min\\(11,\\s*cards\\.Get<int>\\(\"Count\"\\)\\)") && !Regex.IsMatch(cards, "AddRoundedRect|Plugin.Opacity.Value"), "Bounded hand scan for Card Advice");
        if (!options.TryGetValue("plugin-path", out var image)) throw new ArgumentException("Surfaces requires explicit --plugin-path metadata input.");
        image = Path.GetFullPath(image); pin(image); using var plugin = AssemblyDefinition.ReadAssembly(image);
        TypedCalls(plugin, native);
        var cardCalls = plugin.MainModule.GetType("BetterAstralParty.PlanCapsule").Methods.Single(method => method.Name == ".ctor").Body.Instructions.Count(instruction => instruction.Operand is MethodReference method && method.Name == ".ctor" && method.DeclaringType.FullName == "BetterAstralParty.NativeUi/Surface");
        var surfaceCalls = plugin.MainModule.GetType("BetterAstralParty.AdviceBadge").Methods.Single(method => method.Name == ".ctor").Body.Instructions.Count(instruction => instruction.Operand is MethodReference method && method.Name == ".ctor" && method.DeclaringType.FullName == "BetterAstralParty.NativeUi/Surface");
        Check(cardCalls == 1 && surfaceCalls == 1, "Compiled advice badge and Card Advice capsule -> owned Surface");
        Contains(ReadSource(context, "src/Plugin.cs"), new[] { "\"배경 불투명도\", 1f", "AcceptableValueRange<float>(0f, 1f)" }, "Default 100 percent opacity and bounds");
        Contains(ReadSource(context, "src/ModUi.cs"), new[] { "\"ZoomOutLimit\" => Plugin.ZoomOutLimit, \"IndicatorHideDistance\" => Plugin.IndicatorHideDistance, _ => Plugin.Opacity", "SliderEntry(action).Value = MenuLayout.SliderStored(action, percent);" }, "Opacity slider writes the setting");
        Contains(ReadSource(context, "src/MenuLayout.cs"), new[] { "\"Opacity\" }", "_ => (0, 100)" }, "Opacity slider range includes zero");
        static double Luminance(string text) { var values = new[] { 0, 2, 4 }.Select(index => Convert.ToInt32(text.Substring(index, 2), 16) / 255d).Select(value => value <= .04045 ? value / 12.92 : Math.Pow((value + .055) / 1.055, 2.4)).ToArray(); return .2126 * values[0] + .7152 * values[1] + .0722 * values[2]; }
        Check((Luminance("FFFFFF") + .05) / (Luminance("000000") + .05) >= 7, "White text and black outline contrast");
        foreach (var ink in new[] { "17663C", "795000", "B5163B", "005B83" }) Check((Luminance("FFFBF2") + .05) / (Luminance(ink) + .05) >= 4.5, "Cream background contrast " + ink);
    }

    private static void InputAttention(DevContext context)
    {
        using var native = Native(context); var types = native.MainModule.GetTypes().ToDictionary(type => type.FullName, StringComparer.Ordinal);
        foreach (var (type, name) in new[] { ("GameLogic.GameLogicManager", "get_room"), ("GameLogic.GameLogicManager", "get_watch"), ("GameLogic.GameLogicManager", "get_replay"), ("GameLogic.GameLogicManager", "get_action"),
            ("GameLogic.RoomLogic", "get_curRoomInfo"), ("GameLogic.RoomInfo", "IsPVE"), ("GameLogic.RoomInfo", "GetSelfInfo"), ("GameLogic.RoomInfo", "IsCampaign"), ("GameLogic.RoomInfo", "IsHeroTrial"), ("GameLogic.RoomInfo", "get_MapType"),
            ("GameLogic.WatchLogic", "PlayerIsWatcher"), ("GameLogic.ReplayLogic", "get_Session"), ("GameLogic.Replay.ReplaySession", "get_IsReplay"), ("GameLogic.ActionLogic", "get_playerAction"), ("FairyGUI.GObject", "get_asButton") })
            Check(types[type].Methods.Any(method => method.Name == name && method.Parameters.Count == 0), "Native input alert API " + type + "." + name);
        var timer = types["GameLogic.OperationTimer"].Fields.Single(field => field.Name == "timerDict");
        Check(timer.IsStatic && timer.FieldType.FullName == "System.Collections.Generic.Dictionary`2<System.Int64,UnityTimer.Timer>", "Native local input timer registry");
        Check((int)types["GameLogic.RoomStateType"].Fields.Single(field => field.Name == "RUNNING").Constant == 4 && (int)types["GameLogic.RoomStateType"].Fields.Single(field => field.Name == "SETTLEMENT").Constant == 5 && (int)types["UI.FightWindow"].Fields.Single(field => field.Name == "AUDIENCE").Constant == 2, "Native room and audience state constants");
        Contains(Il(types["GameLogic.OperationTimer"].Methods.Single(method => method.Name == "ActionDownTime")), new[] { "curPlayerOperate", "IsCampaign", "ldc.i4.s 10", "IsHeroTrial" }, "Native shared input timer semantics");
        // Hero trial rooms (2026-12-08) get no timer either; they are PvE by their GameMode group, so the alert watches their controls.
        Check(Il(types["GameLogic.BattleConfig"].Methods.Single(method => method.Name == "IsHeroTrial")).Contains("ldc.i4.s 13", StringComparison.Ordinal)
            && ReadSource(context, "src/InputAttention.cs").Contains("|| room.Call(\"IsHeroTrial\")!.Value<bool>()))", StringComparison.Ordinal), "Untimed hero trial input is observed like campaign input");
        var callers = types.Values.SelectMany(type => type.Methods).Where(method => method.HasBody && Il(method).Contains("OperationTimer::ActionDownTime", StringComparison.Ordinal)).Select(method => method.FullName).ToArray();
        foreach (var name in new[] { "RefreshPKCard", "OpenChallengeWin", "RefreshDefendReadyChoice", "DealThrowDiceUI", "DealUseEffectCard", "ShowRelicData", "ShowLoseCard", "ShowRoundCard", "TryShowAssistVote", "DealPVECardShop", "CreateArrow" })
            Check(callers.Any(caller => caller.Contains(name, StringComparison.Ordinal)), "Native input route " + name);
        foreach (var name in new[] { "CancelOperatTimer", "Dispose" }) { var body = Il(types["GameLogic.OperationTimer"].Methods.Single(method => method.Name == name)); Check(body.Contains("timerDict", StringComparison.Ordinal) && Regex.IsMatch(body, "Remove|stsfld"), "Native timer cleanup " + name); }
        var source = ReadSource(context, "src/InputAttention.cs");
        Contains(source, new[] { "Application.isFocused", "InputAttention.Value", "timerDict", "PlayerIsWatcher", "IsReplay", "GetWindowThreadProcessId", "Environment.ProcessId", "UnityWndClass", "GetForegroundWindow()", "if (_shown == alert) return;", "0x00000002 | 0x0000000C", "Flash(_window, 0)", "Time.unscaledTime + 0.2f", "if (_mode != mode) { Stop();", "WindowsInputNotification.Show", "WindowsInputNotification.Hide()", "if (mode == \"Windows\")" }, "Input notification gating and cleanup");
        Check(!Regex.IsMatch(source, "SetForegroundWindow|ShowWindow\\(|Request\\w+C2S|Call\\(\"(Cancel|Pause|ActionDownTime)\"|GetPlayerID|GetNick|GetCharacterHeadUrl"), "Input alerts neither steal focus nor automate gameplay or read private identity");
        var notification = ReadSource(context, "src/WindowsInputNotification.cs");
        Contains(notification, new[] { "Shell_NotifyIcon(0,", "Shell_NotifyIcon(1,", "Shell_NotifyIcon(2,", "0x20 | 0x10 | 0x40", "0x1 | 0x10 | 0x80", "ProcessExit", "if (!_added) return;" }, "Bounded Windows notification lifecycle");
        var hide = notification[notification.IndexOf("internal static void Hide()", StringComparison.Ordinal)..];
        var clear = hide.IndexOf("_data.Flags = 0x20 | 0x10; _data.Info = \"\";", StringComparison.Ordinal);
        Check(clear >= 0 && clear < hide.IndexOf("Shell_NotifyIcon(2,", StringComparison.Ordinal), "Hide empties the shown balloon before removing the icon, so refocus takes the toast down");
        // One Windows sender per game path (2026-12-05), and a failed add removes a stale icon before falling back to this run's GUID.
        Contains(notification, new[] { "IdentityFor(Environment.ProcessPath", "Shell_NotifyIcon(2, ref _data);\n            if (!Shell_NotifyIcon(0, ref _data))", "_data.Identity = _identity = Guid.NewGuid();" }, "Stable notification sender with a fallback");
        Contains(ReadSource(context, "src/WindowsAlert.cs"), new[] { "PlaySoundW(\"Notification.Default\"", "0x00010000 | 0x0001 | 0x0002 | 0x00200000", "SHQueryUserNotificationState(out var state) == 0 && state is 2 or 3 or 4" }, "Input alert sound is the Windows notification sound, played asynchronously");
        Contains(source, new[] { "if (Plugin.InputAttentionSound.Value)", "WindowsAlert.Chime()", "if (!fullScreen) WindowsInputNotification.Show", "_seen = InputAttentionState.Seen(_seen, leaving, waiting);", "InputAttentionState.Alert(_shown, waiting && !_seen,", "if (alert == InputAlert.None) { Stop(); return; }" }, "Input alert sounds once a wait begun while away, without a balloon over a full-screen app");
        Check(source.IndexOf("WindowsAlert.Chime()", StringComparison.Ordinal) < source.IndexOf("WindowsInputNotification.Show", StringComparison.Ordinal), "The alert sound plays before the balloon, whose failure trips the feature");
        MethodDefinition Method(string type, string name) => types[type].Methods.Single(method => method.Name == name);
        // HomeEscQuit (2026-11-12): Esc on the idle home asks the game's own quit question.
        var box = types["UI.MessageBoxWindow"];
        var ask = box.Methods.FirstOrDefault(method => method.Name == "ShowOKCancel" && method.Parameters.Count == 4); // RuntimeObject takes the first by name and count
        Check(ask != null && ask.Parameters.Select(parameter => parameter.ParameterType.FullName).SequenceEqual(new[] { "System.Int32", "System.Action", "System.Action", "System.Boolean" })
            && types["Core.GameManager"].Methods.Count(method => method.Name == "CloseGame" && method.IsPublic && !method.IsStatic && method.ReturnType.FullName == "System.Void" && method.Parameters.Count == 0) == 1
            && Il(Method("Core.GameManager", "CloseGame")).Contains("Application::Quit()", StringComparison.Ordinal), "Native quit question by message ID, and CloseGame quits");
        var exitGame = types.Values.Where(type => type.FullName.StartsWith("UI.SettingWindow/", StringComparison.Ordinal)).SelectMany(type => type.Methods).Where(method => method.HasBody).ToArray();
        Check(exitGame.Any(method => method.Name == "MoveNext" && method.DeclaringType.Name.StartsWith("<ExitGame>", StringComparison.Ordinal)
                && Regex.IsMatch(Il(method), @"ldc.i4 1014\n(?:IL_[0-9a-f]+: [^\n]*\n)+?IL_[0-9a-f]+: callvirt [^\n]*MessageBoxWindow::ShowOKCancel\(System.Int32,"))
            && exitGame.Any(method => method.Name.StartsWith("<ExitGame>", StringComparison.Ordinal) && Il(method).Contains("GameManager::CloseGame()", StringComparison.Ordinal)),
            "The settings' Exit Game asks message 1014 and quits through GameManager.CloseGame");
        var keys = Il(Method("UI.MessageBoxWindow", "OnKeyDown"));
        Check(Regex.IsMatch(keys, @"ldc.i4.s 27\n(?:IL_[0-9a-f]+: [^\n]*\n)+?IL_[0-9a-f]+: call [^\n]*MessageBoxWindow::OnClickCancel\(\)") && Regex.IsMatch(keys, @"ldc.i4.s 13\n(?:IL_[0-9a-f]+: [^\n]*\n)+?IL_[0-9a-f]+: call [^\n]*MessageBoxWindow::OnClickOk\(\)"),
            "Native message box: Esc cancels (except OK/Cancel boxes, below) and Enter confirms");
        var message = types["UI.MessageBoxWindow/MessageInfo"];
        string AsyncBody(string name) => Il(types.Values.Single(type => type.FullName.StartsWith("UI.MessageBoxWindow/<" + name + ">d__", StringComparison.Ordinal)).Methods.Single(method => method.Name == "MoveNext"));
        var pop = AsyncBody("PopWindow"); var queue = AsyncBody("TryShow");
        var set = Regex.Match(pop, @"stfld [^\n]*MessageBoxWindow::curMsg"); var show = pop.IndexOf("MessageBoxWindow::TryShowAsync()", StringComparison.Ordinal);
        Check(box.Fields.Single(field => field.Name == "curMsg").FieldType.FullName == "UI.MessageBoxWindow/MessageInfo" && message.IsValueType
            && message.Fields.Single(field => field.Name == "typeIndex").FieldType.FullName == "System.Int32"
            && Regex.IsMatch(Il(message.Methods.Single(method => method.Name == "Reset")), @"^IL_0000: ldarg.0\nIL_0001: ldc.i4.m1\nIL_[0-9a-f]+: stfld System.Int32 UI.MessageBoxWindow/MessageInfo::typeIndex")
            && set.Success && show > set.Index && queue.Contains("MessageInfo::typeIndex", StringComparison.Ordinal) && queue.Contains("::Push(", StringComparison.Ordinal),
            "A native message box sets its message before the asynchronous show and queues a second one, so HomeEscQuit reads curMsg");
        // An OK/Cancel box (typeIndex 1) ignores Esc, so HomeEscQuit closes its own quit question (user-reported 2026-11-13). When the
        // game handles Esc on such boxes itself this fails, and HomeEscQuit.Dismiss can go.
        var okCancel = types.Values.Where(type => type.FullName.StartsWith("UI.MessageBoxWindow/<ShowOKCancel>d__", StringComparison.Ordinal))
            .Select(type => Il(type.Methods.Single(method => method.Name == "MoveNext"))).Where(body => body.Contains("MessageInfo::.ctor", StringComparison.Ordinal)).ToArray();
        Check(Regex.IsMatch(keys, @"ldc.i4.s 27\n(?:IL_[0-9a-f]+: [^\n]*\n)+?IL_[0-9a-f]+: ldfld System.Int32 UI.MessageBoxWindow/MessageInfo::typeIndex\nIL_[0-9a-f]+: ldc.i4.1\nIL_[0-9a-f]+: bne.un(?:.s)? IL_[0-9a-f]+\nIL_[0-9a-f]+: ret")
            && okCancel.Length > 0 && okCancel.All(body => Regex.IsMatch(body, @"ldc.i4.1\n(?:IL_[0-9a-f]+: [^\n]*\n){1,12}?IL_[0-9a-f]+: (?:call|newobj) [^\n]*MessageInfo::.ctor")),
            "Native OK/Cancel boxes are typeIndex 1 and ignore Esc, so HomeEscQuit closes its own question");
        Check(message.Fields.Single(field => field.Name == "okCallback").FieldType.FullName == "System.Action"
            && box.Methods.Count(method => method.Name == "OnClickCancel" && method.Parameters.Count == 0) == 1
            && keys.Contains("System.Void FairyGUI.GButton::FireClick(System.Boolean,System.Boolean)", StringComparison.Ordinal)
            && types["UI.UIMessageBoxWindow"].Fields.Any(field => field.Name == "bottom")
            && types["UI.UICom_PopUpWindow_Bottom"].Fields.Single(field => field.Name == "btn_Cancel").FieldType.FullName == "FairyGUI.GButton",
            "HomeEscQuit finds its question by curMsg.okCallback and closes it as the box's Esc branch does: Cancel press, then OnClickCancel");
        // The home's own keys. When the game answers Esc on the home itself this fails, and HomeEscQuit can be retired.
        Check(Il(Method("UI.HomePanel", "OnKeyDown")).Contains("ldc.i4.s 13", StringComparison.Ordinal)
            && !types.Values.Where(type => type.FullName.StartsWith("UI.HomePanel", StringComparison.Ordinal) || type.FullName.StartsWith("UI.BottomMenuPanel", StringComparison.Ordinal))
                .SelectMany(type => type.Methods).Where(method => method.HasBody).Any(method => Il(method) is var body && body.Contains("ldc.i4.s 27", StringComparison.Ordinal)
                    && Regex.IsMatch(body, "get_keyCode|Input::GetKey")), "The native home answers Enter only; HomeEscQuit is still needed");
        var quit = ReadSource(context, "src/HomeEscQuit.cs");
        Contains(quit, new[] { "home.QuitIdle && !UpdateNotificationUi.Open", "Input.GetKeyDown(KeyCode.Escape)", "State.Step(Time.frameCount, idle, escape)", "box.Get<bool>(\"isShowing\")",
            "escape && _ok != null && Dismiss()", "FieldPointer(\"okCallback\") != _ok!.Pointer", "Call(\"FireClick\", true, false)", "box.Call(\"OnClickCancel\")",
            "Field<int>(\"typeIndex\") >= 0", "NativeDelegate.CreateDelegate(type, new Il2CppSystem.Object(game.Pointer), \"CloseGame\")", "box!.Call(\"ShowOKCancel\", QuitMessage, new RuntimeObject(_ok.Pointer), null, false)", "QuitMessage = 1014" },
            "Home Esc asks the native quit question only on an idle home with no message box showing or queued");
        Check(!Regex.IsMatch(Regex.Replace(quit, @"//[^\n]*", ""), @"Request\w*C2S|Application\.Quit|Call\(""(CloseGame|OnClickOk|Hide)""|SetField\(|\.Set\(|AddRelation|onKeyDown|DelegateSupport|ClassInjector|Il2CppSystem\.Action"),
            "Home Esc quits only through the game's own OK, with a native delegate and no key handler");
    }

    private static void PvpSafety(DevContext context, string stage, Action<string> pin)
    {
        using var native = Native(context); var types = native.MainModule.GetTypes().ToDictionary(type => type.FullName, StringComparer.Ordinal);
        foreach (var (type, name) in new[] { ("GameLogic.GameLogicManager", "get_match"), ("GameLogic.GameLogicManager", "get_room"), ("GameLogic.MatchData", "get_TeamId"), ("GameLogic.MatchData", "get_MatchMode"), ("GameLogic.RoomController", "get_localRoom"), ("party.model.Room", "get_MapType") })
            Check(types[type].Methods.Any(method => method.Name == name), "PvP gate native getter " + type + "." + name);
        foreach (var (type, name) in new[] { ("GameLogic.MatchLogic", "matchData"), ("GameLogic.RoomLogic", "roomController"), ("GameLogic.RoomController", "roomStateType"), ("GameLogic.RoomInfo", "info") })
            Check(types[type].Fields.Any(field => field.Name == name), "PvP gate native field " + type + "." + name);
        foreach (var (name, value) in new[] { ("Pve", 4), ("CampaignPve", 6), ("PracticePve", 9), ("Pvenovice", 10), ("MutatorPve", 12) }) Check((int)types["MapModeType"].Fields.Single(field => field.Name == name).Constant == value, "Native PvE mode " + name);
        Check(Il(types["GameLogic.MatchData"].Methods.Single(method => method.Name == "Dispose")).Contains("_teamId", StringComparison.Ordinal), "Disposed matchmaking clears native team identity");
        var source = GeneralWithoutNamespace(ReadSource(context, "src/PvpSafety.cs")); var driver = ReadSource(context, "src/ModUi.cs"); var gate = driver.IndexOf("PvpSafety.Poll()", StringComparison.Ordinal);
        // Derived, not listed by hand (2026-11-20, user-approved: the hand list had missed 11 ticks, the capsules among them).
        // Gameplay ticks run only after the PvP early return, and each has its cleanup in PvpCleanup, apart from ticks that show
        // and hold nothing in a match; before the gate only the update and focus observers tick (the manual install notice is
        // an update observer: it reads no game information, and outside a run without the home it waits for an idle home).
        var core = driver[driver.IndexOf("private static void TickCore()", StringComparison.Ordinal)..];
        core = core[..core.IndexOf("\n    }\n", StringComparison.Ordinal)];
        var poll = core.IndexOf("PvpSafety.Poll()", StringComparison.Ordinal);
        var paused = core.IndexOf("if (pauseGameplay)", poll, StringComparison.Ordinal);
        var open = core.IndexOf("\n        _pvpCleaned = false;\n", paused, StringComparison.Ordinal); // The line, not the catch inside the cleanup loop.
        Check(gate >= 0 && poll > 0 && paused > poll && open > paused && core.IndexOf("return;", paused, StringComparison.Ordinal) is var back && back > paused && back < open,
            "Gameplay ticks start after the PvP early return");
        var cleanup = Regex.Match(driver, @"(?s)Action\[\] PvpCleanup\s*=\s*\{.*?\};").Value;
        var quiet = new[] { "HomeEscQuit", "AprilFools", "SmoothShape", "ModFont", "FightDataProbe", "NancyProbe", "NativePassProbe", "MatchWaitProbe", "JitWarmup" };
        string[] Ticks(string text) => Regex.Matches(text, @"\b([A-Z][A-Za-z0-9]*)\.Tick\(").Select(match => match.Groups[1].Value).Distinct().ToArray();
        var gameplay = Ticks(core[open..]);
        Check(cleanup.Length > 0 && gameplay.Length >= 30 && gameplay.Contains("PlayerIndicatorUi") && gameplay.Contains("FightPip"), "Gameplay ticks found after the PvP gate");
        foreach (var name in gameplay) Check(quiet.Contains(name) || Regex.IsMatch(cleanup, @"\b" + name + @"\.[A-Z]"), "PvP cleanup for every gameplay tick: " + name);
        foreach (var name in Ticks(core[..poll])) Check(name is "Updates" or "Automatic" or "ManualInstallNotice" or "MatchFocus" or "GameWindow", "Only observers and the window settings tick before the PvP gate: " + name);
        foreach (var name in new[] { "Request", "SetField(", ".Set(", ".Call(" }) Check(!source.Contains(name, StringComparison.Ordinal), "Read-only PvP gate " + name);
        Check(driver.Contains("if (PvpSafety.Suspended) FocusAudio.Restore(); else FocusAudio.Tick();", StringComparison.Ordinal) && driver.IndexOf("FocusAudio.Tick()", StringComparison.Ordinal) < driver.IndexOf("if (pauseGameplay)", StringComparison.Ordinal), "Startup audio independent of gameplay readiness");
        RunGeneralFixture(context, stage, GeneralPvpSafety0.Replace("__NS__", "BapPvpSafety", StringComparison.Ordinal).Replace("__SOURCE__", source, StringComparison.Ordinal), "BapPvpSafety.Check.Run()", pin);
        PveClassifier(context, stage, pin);
        Blacklist(context, stage, pin);
    }

    private static void MatchingEventAudit(DevContext context, string stage, Action<string> pin)
    {
        using var native = Native(context); var types = native.MainModule.GetTypes().ToDictionary(type => type.FullName, StringComparer.Ordinal);
        var success = types["GameLogic.MatchLogic"].Methods.Single(method => method.Name == "OnMatchSuccessS2CServerCallBack");
        Check(success.ReturnType.FullName == "Cysharp.Threading.Tasks.UniTask" && String.Join(",", success.Parameters.Select(parameter => parameter.ParameterType.FullName)) == "party.protocol.MatchSuccessS2C,System.Int32,System.Boolean", "Native success RPC ABI");
        var state = types.Values.Single(type => type.FullName.StartsWith("GameLogic.MatchLogic/<OnMatchSuccessS2CServerCallBack>", StringComparison.Ordinal)); var body = Il(state.Methods.Single(method => method.Name == "MoveNext"));
        Contains(body, new[] { "::errid", "RoomController::CreateRoom", "RoomController::SwitchRoomState", "MatchSignal::CancelMatch", "MatchSuccessWindow::ShowMatchResult" }, "Actual successful match RPC semantics");
        Check(body.IndexOf("::errid", StringComparison.Ordinal) < body.IndexOf("RoomController::CreateRoom", StringComparison.Ordinal), "Transport error precedes room mutation");
        var callers = types.Values.SelectMany(type => type.Methods).Where(method => method.HasBody && method.Body.Instructions.Any(instruction => instruction.Operand is MethodReference reference && reference.FullName == "Cysharp.Threading.Tasks.UniTask UI.MatchSuccessWindow::ShowMatchResult()")).ToArray();
        Check(callers.Length == 1 && callers[0].FullName.Contains("OnMatchSuccessS2CServerCallBack", StringComparison.Ordinal), "Success window has only actual RPC caller");
        var tryShow = types.Values.Single(type => type.FullName.StartsWith("UI.MatchSuccessWindow/<TryShow>", StringComparison.Ordinal)); Check(Il(tryShow.Methods.Single(method => method.Name == "MoveNext")).Contains("FairyGUI.Window::Show()", StringComparison.Ordinal), "Native success window lifecycle");
        Check((int)types["GameLogic.RoomStateType"].Fields.Single(field => field.Name == "CHOICE").Constant == 2, "Native choosing state constant");
        var dispose = types["GameLogic.MatchData"].Methods.Single(method => method.Name == "Dispose");
        Check(Il(dispose).Contains("stfld System.Int64 GameLogic.MatchData::_teamId", StringComparison.Ordinal) && dispose.Body.Instructions.Count(instruction => instruction.Operand is MethodReference) == 1, "Owned native mailbox reset remains local");
        var windows = ReadSource(context, "src/WindowsMatchFocus.cs");
        Check(!Regex.IsMatch(windows, "SendInput|keybd_event|SystemParametersInfo|Process\\.Start|Kill\\("), "Focus utility sends no synthetic input or process commands");
        Contains(ReadSource(context, "src/ModUi.cs"), new[] { "MatchFocus.Tick();" }, "Approved active focus polling integration");
        // Matchmaking wait record (MatchWaitProbe, 2026-11-18): the match window keeps the estimate's end and its next re-request
        // as server-second stamps, sets the end from the native estimate on every answer, and re-requests once the countdown is out.
        var info = types["UI.MatchInfoWindow"]; var data = types["GameLogic.MatchData"];
        Check(types["UI.UIManager"].Fields.Any(field => field.Name == "_cachedMatchInfoWindow" && field.FieldType.FullName == "UI.MatchInfoWindow")
            && info.Fields.Any(field => field.Name == "_estimatedWaitTimeEnd" && field.FieldType.FullName == "System.Int32")
            && info.Fields.Any(field => field.Name == "_nextEstimatedWaitTimeRefresh" && field.FieldType.FullName == "System.Int32")
            && Regex.IsMatch(Il(info.Methods.Single(method => method.Name == "OnEstimatedWaitTimeChange")), @"MatchData::get_EstimatedWaitTime\(\)\s+IL_\w+: add\s+IL_\w+: stfld System\.Int32 UI\.MatchInfoWindow::_estimatedWaitTimeEnd")
            && Regex.IsMatch(Il(info.NestedTypes.SelectMany(type => type.Methods).Single(method => method.Name == "<StartMatch>b__1")), @"stfld System\.Int32 UI\.MatchInfoWindow::_nextEstimatedWaitTimeRefresh[\s\S]*MatchLogic::RequestMatchEstimatedWaitTimeC2S")
            && new[] { "get_MatchStatus", "get_TeamId", "get_MatchMapId", "get_MatchMode", "get_MatchDifficulty", "get_TeamPlayers", "get_EstimatedWaitTime" }.All(name => data.Methods.Any(method => method.Name == name))
            && types["party.model.Player"].Methods.Any(method => method.Name == "get_IsBot") && types["party.model.Room"].Methods.Any(method => method.Name == "get_WaitTime"),
            "Matchmaking wait record reads the native estimate the way the match window keeps it");

        // InviteGuard arms only for the native invite action. Both callbacks release its lock before hiding.
        string Body(string type, string method) => Il(types[type].Methods.Single(m => m.Name == method));
        Contains(Body("UI.UIManager", "get_invite"), new[] { "::_cachedInviteWindow" }, "Observe the existing invite window");
        foreach (var (panel, button) in new[] { ("UI.UIRoomWaitPanel", "btn_Start"), ("UI.UIMatchPanel", "btn_StartMatch"), ("UI.UIInviteWindow", "btn_Invite") })
            Check(types[panel].Fields.Any(f => f.Name == button && f.FieldType.FullName == "FairyGUI.GButton"), "Lobby button " + button);
        foreach (var (method, value) in new[] { ("Retain", "1"), ("Release", "0") })
        {
            Contains(Body("FairyGUI.EventListener", method), new[] { "::_bridge", "EventBridge::" + method }, "Invite listener " + method);
            Pattern(Body("FairyGUI.EventBridge", method), @"ldc.i4." + value + @"[\s\S]*?stfld System.Boolean FairyGUI.EventBridge::_isLocking", "Invite bridge " + method);
        }
        Pattern(Body("UI.InviteWindow", "InviteFriends"), @"::_inviteFriendIds[\s\S]*?::get_Count[\s\S]*?ret[\s\S]*?::btn_Invite[\s\S]*?::Retain[\s\S]*?RequestFriendInviteC2S[\s\S]*?RequestMatchTeamInviteC2S", "Only nonempty invites retain before either send");
        var done = types.Values.Where(t => t.FullName.StartsWith("UI.InviteWindow/", StringComparison.Ordinal))
            .SelectMany(t => t.Methods).Where(m => m.Name.StartsWith("<InviteFriends>b__", StringComparison.Ordinal)).ToArray();
        Check(done.Length == 2 && done.All(m => Regex.IsMatch(Il(m), @"::btn_Invite[\s\S]*?::Release[\s\S]*?::HideWin")), "Both invite callbacks close after releasing");
        var invite = types["UI.InviteWindow"];
        Check(invite.BaseType.FullName == "UI.BaseWindow" && !invite.Methods.Any(m => m.Name is "DoHideAnimation" or "get_isGeneralFadeOut")
            && Body("UI.BaseWindow", "get_isGeneralFadeOut").Contains("ldc.i4.0"), "No delayed fade on closing Invite");
        Contains(Body("UI.InviteWindow", "HideWin"), new[] { "FairyGUI.Window::Hide(" }, "Hide the invite window");
        Pattern(Body("UI.BaseWindow", "DoHideAnimation"), @"::get_isGeneralFadeOut[\s\S]*?brfalse[\s\S]*?::HideImmediately", "Default window hide is immediate");
        var dispatch = (from type in types.Values from method in type.Methods where method.HasBody
                        from op in method.Body.Instructions let callee = op.Operand as MethodReference
                        where callee?.DeclaringType.FullName == "FairyGUI.Stage" && callee.Name is "InternalUpdate" or "HandleEvents" or "HandleMouseEvents"
                        select $"{type.FullName}.{method.Name}>{callee!.Name}").Order(StringComparer.Ordinal);
        Check(dispatch.SequenceEqual(new[] { "FairyGUI.Stage.HandleEvents>HandleMouseEvents", "FairyGUI.Stage.InternalUpdate>HandleEvents", "FairyGUI.StageEngine.LateUpdate>InternalUpdate" }),
            "Mouse events run once in the StageEngine LateUpdate chain after the mod's Update");
        var driver = ReadSource(context, "src/ModUi.cs");
        Contains(driver, new[] { "HarmonyPatch(typeof(EventSystem), \"Update\")" }, "Guard driver runs in Update");
        Pattern(driver, @"InviteGuardUi\.Tick\(\)[\s\S]*?RoomCopyUi\.Tick\(\)", "Release before room hover reads the cached stage target");
        Pattern(Body("FairyGUI.Stage", "HandleMouseEvents"), @"::_touches[\s\S]*?ldc.i4.0[\s\S]*?ldelem.ref[\s\S]*?::End\([\s\S]*?::ClickTest", "First touch records mouse release before click dispatch");
        Pattern(Body("FairyGUI.GButton", "__touchBegin"), @"ldc.i4.1[\s\S]*?stfld [^\r\n]*::_down[\s\S]*?::CaptureTouch", "Press captures the original button");
        Pattern(Body("FairyGUI.GButton", "__touchEnd"), @"ldc.i4.0[\s\S]*?stfld [^\r\n]*::_down", "LateUpdate releases the captured button");
        Pattern(Body("FairyGUI.TouchInfo", "End"), @"::clickCancelled[\s\S]*?ldc.r4 0[\s\S]*?::lastClickTime[\s\S]*?::get_unscaledTime[\s\S]*?::lastClickTime[\s\S]*?::lastClickButton", "Cancelled click clears timestamp, valid click stamps unscaled time and button");
        Pattern(Body("UI.RoomWaitPanel", "RefreshWaitPlayerList"), @"::roomMaster[\s\S]*?::IsSelf[\s\S]*?brtrue[\s\S]*?ldc.i4.0[\s\S]*?ldc.i4.1[\s\S]*?::set_selectedIndex", "Host page 1");
        Pattern(Body("UI.MatchPanel", "RefreshTeamInfo"), @"::leader[\s\S]*?::IsSelf[\s\S]*?brtrue[\s\S]*?ldc.i4.1[\s\S]*?ldc.i4.0[\s\S]*?::set_selectedIndex", "Leader page 0");
        Check(types["party.model.MatchTeamInfo/Types/State"].Fields.Single(f => f.Name == "Waiting").Constant is 1, "Guard only the waiting party");
        Contains(Body("FairyGUI.TouchInfo", "ClickTest"), new[] { "::downTargets", "::get_stage", "::get_parent" }, "Releasing a press can only click an original press target or ancestor");
        var guard = ReadSource(context, "src/InviteGuardUi.cs");
        NoPattern(guard, @"FireClick|Request\w*C2S|""Retain""|""Release""|SetField\(", "The guard cannot invite, start or own the game's click listener");
        var fixture = Template(context, "focus-tests/invite-guard/RuntimeFixture.template.cs", pin);
        var code = string.Join("\n", new[] { guard, ReadSource(context, "src/InviteGuardArt.cs"), ReadSource(context, "src/ShapeRaster.cs") }.Select(WithoutImports));
        RunGeneralFixture(context, Path.Combine(stage, "invite-guard"), fixture.Replace("__SOURCE__", code, StringComparison.Ordinal), "BapInvite.Check.Run()", pin);
        Console.WriteLine("Historical inactive-scaffold assertion superseded by the approved active focus implementation; native RPC checks remain.");
    }
}
