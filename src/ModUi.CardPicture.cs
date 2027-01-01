using UnityEngine;

namespace BetterAstralParty;

// The picture under the help of 카드 추천's two choices (user-decided 2026-12-23: what a solid and a dashed outline mean has to be
// seen in the settings window; settings_modes.py of artifacts/cc/card-combo-drafts): three small cards as the battle would
// outline them, the battle's own capsule and cords, and what each group of cards leads to. A real example (CardPlanLayout).
// One picture for both sides and all choices, made when it is first wanted.
internal static partial class ModUi
{
    private const float MiniWidth = 46, MiniHeight = 64, MiniTop = 222, StageScale = .63f;
    private const int MiniPieces = 8;
    private static readonly Color CardYellow = new(1f, 226 / 255f, 0f), CardInk = new(20 / 255f, 18 / 255f, 16 / 255f), CardRed = new(224 / 255f, 20 / 255f, 62 / 255f), CardTeal = new(0f, 150 / 255f, 160 / 255f);
    private static RuntimeObject? _pictureArea;
    private static CardPicture? _cardPicture;

    private sealed class CardPicture
    {
        internal readonly RuntimeObject Root;
        private readonly RuntimeObject[] _cards = new RuntimeObject[3], _rings = new RuntimeObject[3], _panels = new RuntimeObject[3], _swords = new RuntimeObject[3], _shields = new RuntimeObject[3];
        private readonly RuntimeObject[][] _inks = new RuntimeObject[3][], _fills = new RuntimeObject[3][];
        private readonly RuntimeObject _dashes, _film, _line, _dashedLine;
        private readonly RuntimeObject[] _words = new RuntimeObject[2], _figures = new RuntimeObject[2];
        private readonly PlanCapsule _capsule;

        internal CardPicture(RuntimeObject helpArea)
        {
            Root = Picture(helpArea);
            // The capsule and its cords at the battle's sizes, under one scale.
            var stage = NativeUi.Component(Root, 0, 0);
            stage.Call("SetScale", StageScale, StageScale);
            RuntimeObject inks = NativeUi.Component(stage, 0, 0), fills = NativeUi.Component(stage, 0, 0);
            var ranges = new[] { "3~10", "2~6", "1~3" };
            for (var i = 0; i < 3; i++)
            {
                _inks[i] = new RuntimeObject[MiniPieces]; _fills[i] = new RuntimeObject[MiniPieces];
                for (var piece = 0; piece < MiniPieces; piece++) { _inks[i][piece] = CardPlanUi.Piece(inks, "cardPlan.cord.dark", 12); _fills[i][piece] = CardPlanUi.Piece(fills, "cardPlan.cord", 7); }
                var card = _cards[i] = NativeUi.Component(Root, MiniWidth, MiniHeight);
                _rings[i] = Shape(card, -6, -6, MiniWidth + 12, MiniHeight + 12, CardYellow, 11, 11, 11, 11, 1.5f, CardInk);
                Shape(card, 0, 0, MiniWidth, MiniHeight, Color.white, 6, 6, 6, 6, 2f, Color.black);
                _panels[i] = Shape(card, 4, 4, MiniWidth - 8, MiniHeight - 24, DieAttack, 3, 3, 3, 3);
                _swords[i] = Mark(card, "cardPlan.sword", new (float X, float Y)[] { (0, -12.5f), (2, -10), (2, 3), (5.5f, 3), (5.5f, 6), (1.5f, 6), (1.5f, 11.5f), (-1.5f, 11.5f), (-1.5f, 6), (-5.5f, 6), (-5.5f, 3), (-2, 3), (-2, -10) }
                    .Select(point => ((point.X - point.Y) * .7071f, (point.X + point.Y) * .7071f)).ToArray());
                _shields[i] = Mark(card, "cardPlan.shield", new[] { (-9f, -10f), (0f, -13f), (9f, -10f), (8f, 3f), (0f, 12f), (-8f, 3f) });
                PictureLabel(card, ranges[i], -10, MiniHeight - 20, MiniWidth + 20, 18, 13, 1);
            }
            const int size = 84 * ShapeRaster.Density;
            _dashes = SmoothShape.MaskImage("cardPlan.dashed.small", size, () => ShapeRaster.Dashed(size, (MiniWidth / 2 + 3.5f) * ShapeRaster.Density, (MiniHeight / 2 + 3.5f) * ShapeRaster.Density, 9 * ShapeRaster.Density,
                10 * ShapeRaster.Density, 6 * ShapeRaster.Density, (6 * ShapeRaster.Density, 1.3f * ShapeRaster.Density, CardInk.r, CardInk.g, CardInk.b), (3.4f * ShapeRaster.Density, 0, CardYellow.r, CardYellow.g, CardYellow.b)))
                ?? throw new TypeLoadException("SmoothShape masks unavailable");
            _cards[2].Call("AddChildAt", _dashes, 0);
            _dashes.Call("SetSize", 84f, 84f);
            _dashes.Call("SetXY", (MiniWidth - 84) / 2, (MiniHeight - 84) / 2);
            _film = Shape(_cards[2], 0, 0, MiniWidth, MiniHeight, new(8 / 255f, 8 / 255f, 12 / 255f, .6f), 6, 6, 6, 6);
            _dashedLine = NativeUi.Component(_cards[2], 0, 0);
            for (var i = 0; i < 5; i++) Shape(_dashedLine, -6 + i * 12.75f, MiniHeight + 11, 7, 2.4f, CardInk, 1, 1, 1, 1);
            _line = Shape(Root, 26, MiniTop + MiniHeight + 11, 100, 2.4f, CardInk, 1, 1, 1, 1);
            for (var i = 0; i < 2; i++) { _words[i] = PictureLabel(Root, "", 0, 301, 160, 22, 13, 0, RangeText); _figures[i] = PictureLabel(Root, "", 0, 301, 80, 22, 16, 0, CardRed); }
            _capsule = new(stage, fixedOpacity: true);
        }

        private static RuntimeObject Mark(RuntimeObject card, string key, (float X, float Y)[] points)
        {
            const int size = 28 * ShapeRaster.Density;
            var mark = SmoothShape.MaskImage(key, size, () => ShapeRaster.Polygon(size, points.Select(point => ((point.X + 14) * ShapeRaster.Density, (point.Y + 14) * ShapeRaster.Density)).ToArray(), 0)) ?? throw new TypeLoadException("SmoothShape masks unavailable");
            card.Call("AddChild", mark);
            mark.Call("SetSize", 28f, 28f);
            mark.Call("SetXY", MiniWidth / 2 - 14, 4 + (MiniHeight - 24) / 2 - 14);
            return mark;
        }

        internal void Show(bool attack, CardAim aim)
        {
            var (now, middle, then) = attack ? CardPlanLayout.ExampleAttack : CardPlanLayout.ExampleDefend;
            var color = attack ? CardRed : CardTeal;
            bool both = aim == CardAim.Both, saved = aim == CardAim.Save;
            var cards = saved ? 2 : 3;
            float X(int card) => card < 2 || aim == CardAim.Best ? 32 + 64 * card : 186;
            _capsule.Write(PlanCapsule.Word, ModText.Text(attack ? "KO" : "내 KO"));
            _capsule.Write(PlanCapsule.Now, now + "%"); _capsule.Write(PlanCapsule.Main, (aim == CardAim.Best ? then : middle) + "%"); _capsule.Write(PlanCapsule.Best, then + "%");
            _capsule.Paint(color); _capsule.LayOut(0, both ? 1 : 0);
            var middleX = Math.Max(PictureLeft + _capsule.Width(0, both ? 1 : 0) * StageScale / 2, Enumerable.Range(0, cards).Average(X) + MiniWidth / 2);
            _capsule.Root.Call("SetXY", middleX / StageScale, 178 / StageScale);
            Span<(float X, float Y)> path = stackalloc (float, float)[MiniPieces + 1];
            Span<(float X, float Y, float EndX, float EndY)> pieces = stackalloc (float, float, float, float)[MiniPieces];
            for (var i = 0; i < 3; i++)
            {
                _cards[i].Call("SetXY", X(i), MiniTop);
                _rings[i].Set("visible", i < 2 || aim == CardAim.Best);
                SmoothShape.Fill(_panels[i], attack ? DieAttack : DieDefense);
                _swords[i].Set("visible", attack); _shields[i].Set("visible", !attack);
                float fromX = (middleX + (i - (cards - 1) / 2f) * 26) / StageScale, fromY = 192 / StageScale, toX = (X(i) + MiniWidth / 2) / StageScale, toY = (MiniTop - 4) / StageScale;
                for (var at = 0; at <= MiniPieces; at++)
                {
                    float u = (float)at / MiniPieces, v = 1 - u, a = v * v * v, b = 3 * v * v * u, c = 3 * v * u * u, d = u * u * u;
                    path[at] = (a * fromX + b * (fromX + (toX - fromX) * .6f) + (c + d) * toX, a * fromY + b * (fromY + 14) + c * (toY - 25) + d * toY);
                }
                var dashed = both && i == 2;
                var used = i >= cards ? 0 : dashed ? CardPlanLayout.Dashes(path, pieces) : MiniPieces;
                if (!dashed) for (var at = 0; at < MiniPieces; at++) pieces[at] = (path[at].X, path[at].Y, path[at + 1].X, path[at + 1].Y);
                for (var at = 0; at < MiniPieces; at++)
                {
                    _inks[i][at].Set("visible", at < used); _fills[i][at].Set("visible", at < used);
                    if (at >= used) continue;
                    _inks[i][at].Set("color", CardInk); _fills[i][at].Set("color", CardYellow);
                    CardPlanUi.Place(_inks[i][at], pieces[at], dashed ? 2 : 1); CardPlanUi.Place(_fills[i][at], pieces[at], dashed ? 0 : 1);
                }
            }
            _dashes.Set("visible", both); _dashedLine.Set("visible", both); _film.Set("visible", saved);
            var solid = both || saved ? 2 : 3;
            _line.Call("SetSize", X(solid - 1) + MiniWidth + 6 - 26, 2.4f);
            Tell(0, ModText.CardGroup(both ? 1 : 0), (aim == CardAim.Best ? then : middle) + "%", (26 + X(solid - 1) + MiniWidth + 6) / 2, color);
            Tell(1, aim == CardAim.Best ? "" : ModText.CardGroup(both ? 2 : 3), both ? then + "%" : "", X(2) + MiniWidth / 2, color);
        }

        // A group's words and figure, together in the middle under it.
        private void Tell(int group, string words, string figure, float centre, Color color)
        {
            _words[group].Set("text", words); _figures[group].Set("text", figure);
            Plain(_figures[group], color);
            var first = words.Length == 0 ? 0 : MathF.Round(_words[group].Get<float>("textWidth"));
            var second = figure.Length == 0 ? 0 : _figures[group].Get<float>("textWidth") + 3;
            var left = MenuLayout.TextLeft(centre, first + second);
            _words[group].Set("x", left); _figures[group].Set("x", left + first + 3);
        }
    }

    private static bool PlaceCardPicture(string action, string? option)
    {
        var shown = action is "CardAdviceAttack" or "CardAdviceDefend" && _pictureArea != null;
        if (shown) (_cardPicture ??= new(_pictureArea!)).Show(action == "CardAdviceAttack", CardPlanner.Aim(option ?? AimMode(action)));
        _cardPicture?.Root.Set("visible", shown);
        return shown;
    }
}
