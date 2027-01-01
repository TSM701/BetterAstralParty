using UnityEngine;

namespace BetterAstralParty;

// Pictures under the help text, like the Delay Range's time line (round 8, user-chosen 2026-12-13, drafts r8-2 and r8-3 in
// artifacts/cc/thanks-range-drafts; the zoom-out graph r8-1 was declined as unreadable at a glance): Automatic Updates as
// 확인 -> 받기 -> 적용, yellow where it runs by itself, and Target to Show as an attack die strip with the two kinds of target.
// The body keeps two lines above the picture; a failure gives the body its full height back.
internal static partial class ModUi
{
    private static readonly Color DiePink = new(1f, 0.769f, 0.729f), DieAttack = new(0.91f, 0.278f, 0.29f), DieDefense = new(0.157f, 0.667f, 0.667f),
        BonusText = new(0.745f, 0.275f, 0.235f), KoRed = new(224 / 255f, 20 / 255f, 62 / 255f), KindHover = new(1f, 0.941f, 0.698f);
    private static RuntimeObject? _updatePicture, _updateNext, _koPicture;
    private static readonly RuntimeObject?[] UpdateBoxes = new RuntimeObject?[3], UpdateAuto = new RuntimeObject?[3], UpdateButton = new RuntimeObject?[3], KoKinds = new RuntimeObject?[2];

    // Both pictures span the body's width, 18 to 342 (user-reported 2026-12-13 on dev.10: the rows started at three
    // different x), and every word sits vertically centred in the box it labels.
    private const float PictureLeft = 18, PictureRight = 342;
    private const float PictureTextHeight = 64; // Two 30-unit lines with native padding. A taller clip shows a slice of the third line at rest.

    private static void CreatePictureHelp(RuntimeObject helpArea)
    {
        (_pictureArea, _cardPicture, _optimizationPicture) = (helpArea, null, null);
        Array.Clear(OptimizationPictures);
        _updatePicture = Picture(helpArea);
        const float box = 84, step = (PictureRight - PictureLeft - box) / 2, extra = 10;
        for (var i = 0; i < 3; i++)
        {
            var centre = PictureLeft + box / 2 + i * step;
            var width = i == 1 ? box + 2 * extra : box; // Give Download room without moving the three captions.
            var x = centre - width / 2;
            UpdateBoxes[i] = Shape(_updatePicture, x, 200, width, 40, Color.white, 12, 12, 12, 12, 2f, Color.black);
            PictureLabel(_updatePicture, ModText.UpdateStep(i), x + 4, 200, width - 8, 40, 16, 1).Set("autoSize", 3);
            // Both words are made once, the button's in grey, and only shown or hidden (the native text colour is never read).
            UpdateAuto[i] = PictureLabel(_updatePicture, ModText.UpdateStepBy(true), centre - 60, 246, 120, 20, 13, 1);
            UpdateButton[i] = PictureLabel(_updatePicture, ModText.UpdateStepBy(false), centre - 60, 246, 120, 20, 13, 1, RangeText);
            if (i < 2) Arrow(_updatePicture, step - box - extra - 8, false, RangeText).Call("SetXY", x + width + 4, 215f);
        }
        _updateNext = PictureLabel(_updatePicture, ModText.UpdateNextLaunch, PictureRight - box / 2 - 60, 264, 120, 18, 12, 1, RangeText);

        // The example: the defense die at 2 or less and a card bonus of +1~3, so 7 is needed: 6 always KOs, 4 and 5 only
        // with a good bonus, 1 to 3 never. Rows as the fight view shows the two kinds: the lit faces of both dice tied to the word between them.
        _koPicture = Picture(helpArea);
        PictureLabel(_koPicture, ModText.KoExample, PictureLeft, 162, PictureRight - PictureLeft, 20, 13, 0, RangeText);
        // Centre each group over its own caption so "Depends on bonus" cannot run into "Always KO".
        const float die = 34, pitch = die + 8;
        var column = PictureLeft;
        foreach (var (first, last, group, color) in new[] { (1, 3, 0, RangeText), (4, 5, 1, BonusText), (6, 6, 2, RangeDeadline) })
        {
            var width = first == last ? PictureRight - column : 120f;
            var span = (last - first) * pitch + die;
            var left = column + (width - span) / 2;
            System.Diagnostics.Debug.Assert(width >= span && width >= 72 && column + width <= PictureRight);
            for (var face = first; face <= last; face++)
            {
                var x = left + (face - first) * pitch;
                Shape(_koPicture, x, 186, die, die, face == 6 ? DieAttack : face >= 4 ? DiePink : Color.white, 8, 8, 8, 8, 2f, Color.black);
                PictureLabel(_koPicture, face.ToString(), x, 186, die, die, 18, 1, face == 6 ? Color.white : face >= 4 ? (Color?)null : RangeText);
            }
            Shape(_koPicture, left, 225, span, 2, color, 1, 1, 1, 1);
            PictureLabel(_koPicture, ModText.KoDieGroup(group), column, 229, width, 18, 12, 1, color).Set("autoSize", 3);
            column += width + 6;
        }
        for (var i = 0; i < 2; i++)
        {
            var top = 252 + i * 40f;
            KoKinds[i] = Shape(_koPicture, PictureLeft - 8, top, PictureRight - PictureLeft + 16, 36, KindHover, 10, 10, 10, 10);
            PictureLabel(_koPicture, ModText.KoKindNote(i == 1), PictureRight - 140, top, 140, 36, 12, 2, RangeText);
            const float disc = 22, word = PictureLeft + 3 * disc + 6, pill = 72;
            // From the middle of the first face to the middle of the last.
            Shape(_koPicture, word - 6 + disc / 2 - (i == 1 ? 3 : 1) * disc, top + 12, (i == 1 ? 4 : 2) * disc + pill + 12, 12, KoRed, 6, 6, 6, 6, 1.5f, Color.black);
            for (var n = 0; n < (i == 1 ? 5 : 3); n++)
            {
                var defense = n < 2;
                float x = defense ? word + pill + 6 + n * disc : word - 6 - (n - 1) * disc;
                Shape(_koPicture, x, top + 7, disc, disc, defense ? DieDefense : DieAttack, 11, 11, 11, 11, 2f, Color.black);
                PictureLabel(_koPicture, (defense ? n + 1 : 8 - n).ToString(), x, top + 7, disc, disc, 14, 1, Color.white);
            }
            Shape(_koPicture, word, top + 4, pill, 28, i == 1 ? Color.white : KoRed, 14, 14, 14, 14, 2f, Color.black);
            PictureLabel(_koPicture, ModText.Text(i == 1 ? "KO 가능?" : "KO 가능"), word, top + 4, pill, 28, 15, 1, i == 1 ? KoRed : Color.white);
        }
    }

    private static RuntimeObject Picture(RuntimeObject helpArea)
    {
        var picture = NativeUi.Component(helpArea, 360, MenuLayout.HelpHeight);
        picture.Set("touchable", false);
        picture.Set("visible", false);
        return picture;
    }

    // One line in the help box's plain text, centred in its height: align 0 left, 1 centre, 2 right; dark unless a colour is given.
    private static RuntimeObject PictureLabel(RuntimeObject parent, string text, float x, float y, float width, float height, int size, int align, Color? color = null)
    {
        var label = NativeUi.Label(parent, text, MathF.Round(x), MathF.Round(y), width, height, size);
        label.Set("singleLine", true);
        GameUi.StyleText(label, size, align: align);
        Plain(label, color);
        label.Set("verticalAlign", 1);
        label.Set("autoSize", 0);
        return label;
    }

    // After SetHelp's body and ShowRangeHelp: shows the hovered row's picture or choice's picture and shortens the body to
    // two lines; with no picture the viewport keeps the height ShowRangeHelp gave it.
    private static void ShowPictureHelp(string action, string? option)
    {
        try { PlacePictureHelp(Compatibility.Reason(action) == null ? action : "", option); }
        catch (Exception ex) { DropPictureHelp(ex); }
    }

    private static void PlacePictureHelp(string action, string? option)
    {
        bool update = action == "AutoUpdate" && _updatePicture != null, ko = action == "KoShownTarget" && _koPicture != null;
        _updatePicture?.Set("visible", update);
        _koPicture?.Set("visible", ko);
        if (update)
        {
            // A choice shows its own steps; the row shows the saved switches, a combination outside the steps included.
            var (check, download, apply) = option == null
                ? (Plugin.AutomaticChecks.Value, Plugin.Automatic.AutoDownload, Plugin.Automatic.ApplyAfterExit) : MenuLayout.AutoUpdateValues(option);
            var auto = new[] { check, download, apply };
            for (var step = 0; step < 3; step++)
            {
                SmoothShape.Fill(UpdateBoxes[step]!, auto[step] ? ChildOn : Color.white);
                UpdateAuto[step]!.Set("visible", auto[step]);
                UpdateButton[step]!.Set("visible", !auto[step]);
            }
            _updateNext!.Set("visible", apply);
        }
        if (ko)
            for (var i = 0; i < 2; i++) KoKinds[i]!.Set("visible", option == (i == 0 ? "Sure" : "Best"));
        if (PlaceCardPicture(action, option) | PlaceOptimizationPicture(action) || update || ko) _helpViewport!.Call("SetSize", 324f, PictureTextHeight);
    }

    private static void DropPictureHelp(Exception ex)
    {
        Plugin.Diagnostics.Error("HelpPicture", ex);
        GameUi.Dispose(_updatePicture);
        GameUi.Dispose(_koPicture);
        GameUi.Dispose(_cardPicture?.Root);
        foreach (var picture in OptimizationPictures) GameUi.Dispose(picture?.Root);
        Array.Clear(OptimizationPictures);
        _updatePicture = _koPicture = _pictureArea = null; _cardPicture = null; _optimizationPicture = null;
        _helpViewport?.Call("SetSize", 324f, MenuLayout.HelpHeight - 96f);
    }
}
