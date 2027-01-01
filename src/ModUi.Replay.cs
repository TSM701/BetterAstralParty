using UnityEngine;

namespace BetterAstralParty;

internal static partial class ModUi
{
    private static void PreviewReplayError()
    {
        if (ReplayKeeper.RestoreBusy)
        {
            DevMenu.Note(ModText.DevMenuReplayBusy);
            Plugin.Diagnostics.Write("devMenu replayErrors busy");
            return;
        }
        _replayRow.NextPreview();
        _replayBadge!.Show(ReplayDisplay);
        var step = _replayRow.PreviewStep;
        DevMenu.Note(ModText.DevMenuReplayErrors(step));
        Plugin.Diagnostics.Write($"devMenu replayErrors step={step}");
    }

    // The existing button owns all input. Its non-interactive child keeps the native press tint
    // off the artwork and travels with the row when the settings list moves.
    private sealed class ReplayBadge
    {
        internal readonly RuntimeObject Button;
        private readonly RuntimeObject _caption, _paper, _words, _track, _count, _cell;
        private RuntimeObject? _mark, _tip;
        internal ReplayResult? Shown { get; private set; }
        private float _width;
        private bool _tipVisible;

        internal ReplayBadge(RuntimeObject button)
        {
            Button = button;
            _caption = Group(button, 216, 32);
            _paper = Shape(_caption, 0, 0, 216, 32, Color.white, 16, 16, 16, 16, 2.5f, Color.black);
            _words = Label(_caption, "", 0, 184, 32, 16, Color.black);
            _cell = Group(button, 64, 32);
            _cell.Call("SetXY", 402f, 8f);
            _track = Shape(_cell, 0, 0, 64, 32, Color.white, 16, 16, 16, 16, 2.5f, Color.black);
            _count = Label(_cell, "", 27, 31, 32, 21, Color.black);
        }

        private static RuntimeObject Group(RuntimeObject parent, float width, float height)
        {
            var group = NativeUi.Component(parent, width, height);
            group.Set("touchable", false);
            return group;
        }

        private static RuntimeObject Label(RuntimeObject parent, string text, float x, float width, float height, int size, Color ink)
        {
            var label = NativeUi.Label(parent, text, x, 0, width, height, size);
            label.Set("singleLine", true);
            label.Set("autoSize", 3);
            label.Set("verticalAlign", 1);
            Plain(label, ink);
            return label;
        }

        internal void Show(ReplayResult result)
        {
            if (Shown == result) return;
            ShowTip(false);
            GameUi.Dispose(_tip); _tip = null;
            var (key, fill) = result.Phase switch
            {
                ReplayPhase.Queued => ("복사 중", Color.white),
                ReplayPhase.Restoring => ("복원 중", Color.white),
                ReplayPhase.Empty => ("복원할 항목 없음", new Color(240 / 255f, 238 / 255f, 232 / 255f)),
                ReplayPhase.Done => ("복원 완료", new Color(115 / 255f, 227 / 255f, 161 / 255f)),
                ReplayPhase.Partial => ("일부 복원", new Color(1, 204 / 255f, 9 / 255f)),
                ReplayPhase.Failed => ("복원 실패", new Color(1, 134 / 255f, 126 / 255f)),
                _ => ("", Color.white)
            };
            _caption.Set("visible", key.Length != 0);
            _words.Set("text", ModText.Text(key));
            _width = key.Length == 0 ? 0 : Math.Clamp(2 * MathF.Ceiling((FullWidth(_words) + 24) / 2), 80, 184);
            _caption.Call("SetXY", 402 - _width, 8f);
            _paper.Call("SetSize", _width + 32, 32f);
            _words.Call("SetSize", _width, 32f);
            Button.Call("GetChild", "title")!.Call("SetSize", 402 - _width - 18 - 8, 48f);
            SmoothShape.Fill(_track, fill);
            var count = result.Count;
            _count.Set("text", count);
            GameUi.Dispose(_mark);
            const int side = ShapeRaster.ReplaySize;
            _mark = SmoothShape.MaskImage("replay." + result.Phase, side * ShapeRaster.Density, () => ShapeRaster.ReplayMark(result.Phase));
            if (_mark != null)
            {
                _cell.Call("AddChild", _mark);
                _mark.Set("color", Color.black);
                _mark.Call("SetSize", (float)side, (float)side);
                _mark.Call("SetXY", (count.Length == 0 ? 32f : 21f) - side / 2, 16f - side / 2);
            }
            Shown = result;
        }

        internal bool Hover(Vector2 pointer)
        {
            if (Shown is not { Code: not null } state) return false;
            var local = Button.Result<Vector2, Vector2>("GlobalToLocal", pointer);
            return state.Hover(local.x, local.y, _width);
        }

        internal void ShowTip(bool show)
        {
            show &= Shown?.Code != null;
            if (show == _tipVisible) return;
            _tipVisible = show;
            if (!show) { _tip?.Set("visible", false); return; }
            // The sheet is outside the scrolling clip. The first visible row may have no room above it.
            var origin = _sheet!.Result<Vector2, Vector2>("GlobalToLocal", Button.Result<Vector2, Vector2>("LocalToGlobal", Vector2.zero));
            bool below = origin.y < MenuLayout.SettingsY + 50;
            _tip ??= MakeTip(Shown!.Value.Code!);
            _tip.Call("SetXY", origin.x, origin.y + (below ? 60f : -50f));
            var left = _tip.Call("GetChildAt", 1)!.Get<float>("x");
            _tip.Call("GetChildAt", 0)!.Call("SetXY", MathF.Max(402 - _width / 2, left + 16), below ? 0f : 38f);
            _tip.Set("visible", true);
        }

        private static RuntimeObject MakeTip(string code)
        {
            var tip = Group(_sheet!, 466, 38);
            var dark = new Color(36 / 255f, 33 / 255f, 29 / 255f);
            var tail = Shape(tip, 0, 0, 11.31f, 11.31f, dark, 0, 0, 0, 0);
            tail.Call("SetPivot", .5f, .5f, true);
            tail.Set("rotation", 45f);
            var body = Shape(tip, 0, 0, 160, 38, dark, 9, 9, 9, 9);
            var title = Label(tip, "오류 코드", 0, 160, 38, 16, Color.white);
            var value = Label(tip, code, 0, 100, 38, 16, new Color(1, 206 / 255f, 23 / 255f));
            var cw = MathF.Ceiling(FullWidth(value)) + 4;
            var tw = MathF.Ceiling(FullWidth(title)) + 4;
            var width = cw + tw + 20;
            body.Call("SetSize", width, 38f);
            body.Call("SetXY", 466 - width, 0f);
            title.Call("SetSize", tw, 38f);
            title.Call("SetXY", 466 - width + 8, 0f);
            value.Call("SetSize", cw, 38f);
            value.Call("SetXY", 466 - cw - 8, 0f);
            return tip;
        }
    }
}
