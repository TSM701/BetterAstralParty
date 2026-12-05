using BetterAstralParty;

// Window ratio and size memory (issue #22, 2026-12-05): every dragged edge leaves a 16:9 client area with the opposite edges in
// place, a saved size shrinks to fit with its ratio, and the input-wait balloon keeps one Windows sender per game path.
static class GameWindowCheck
{
    internal static void Run()
    {
        void Check(bool value, string name) { if (!value) throw new Exception("Game window regression: " + name); }

        const int frameWidth = 16, frameHeight = 39;
        var start = (Left: 100, Top: 100, Right: 100 + frameWidth + 1000, Bottom: 100 + frameHeight + 700);
        for (var edge = 1; edge <= 8; edge++)
        {
            var fit = GameWindowPlan.Fit(edge, start, frameWidth, frameHeight);
            var width = fit.Right - fit.Left - frameWidth;
            var height = fit.Bottom - fit.Top - frameHeight;
            Check(Math.Abs(width * 9 - height * 16) <= 16, "edge " + edge + " keeps 16:9 (" + width + "x" + height + ")");
            Check(edge is 1 or 4 or 7 ? fit.Right == start.Right : edge is 3 or 6 ? Math.Abs(fit.Left + fit.Right - start.Left - start.Right) <= 1 : fit.Left == start.Left,
                "edge " + edge + " keeps the opposite side, or the middle for a top or bottom drag");
            Check(edge is 3 or 4 or 5 ? fit.Bottom == start.Bottom : fit.Top == start.Top, "edge " + edge + " keeps the opposite top or bottom");
        }
        Check(GameWindowPlan.Fit(2, start, frameWidth, frameHeight).Right == start.Right, "a right drag keeps a 1000-wide client");
        Check(GameWindowPlan.Fit(6, start, frameWidth, frameHeight).Bottom == start.Bottom
            && GameWindowPlan.Fit(6, start, frameWidth, frameHeight) is var bottom && bottom.Right - bottom.Left - frameWidth == 1244, "a bottom drag widens to match 700 high");
        var tiny = GameWindowPlan.Fit(8, (0, 0, frameWidth + 50, frameHeight + 20), frameWidth, frameHeight);
        Check(tiny.Right - frameWidth >= GameWindowPlan.MinWidth, "a window never shrinks below the minimum");
        Check(GameWindowPlan.Fit(0, start, frameWidth, frameHeight) == start && GameWindowPlan.Fit(9, start, frameWidth, frameHeight) == start, "unknown edges pass through");

        // A snap past WM_SIZING (seen 2026-12-05: a bottom edge dragged to the screen's edge left 1564x1000) is made 16:9 again.
        Check(GameWindowPlan.Is16By9((1280, 720)) && GameWindowPlan.Is16By9((1682, 946)) && !GameWindowPlan.Is16By9((1564, 1000)), "16:9 test");
        Check(GameWindowPlan.Refit((1564, 1000), 1904, 1001) == (1778, 1000) && GameWindowPlan.Refit((960, 1040), 900, 1000) == (900, 506), "snapped sizes refit to 16:9 inside the screen");
        Check(GameWindowPlan.Clamp((1280, 720), 1900, 1000) == (1280, 720), "a size that fits stays");
        var clamped = GameWindowPlan.Clamp((2560, 1440), 1900, 1000);
        Check(clamped.Width <= 1900 && clamped.Height <= 1000 && Math.Abs(clamped.Width * 9 - clamped.Height * 16) <= 16, "a size too large shrinks with its ratio");
        Check(GameWindowPlan.Inside(1500, 800, 0, 1920) == 1120 && GameWindowPlan.Inside(-50, 800, 0, 1920) == 0 && GameWindowPlan.Inside(300, 800, 0, 1920) == 300, "the window stays on its monitor");

        Check(GameWindowPlan.Parse("1280x720") == (1280, 720) && GameWindowPlan.Format((1137, 640)) == "1137x640", "saved size round trip");
        foreach (var text in new[] { null, "", "1280", "1280x", "x720", "0x0", "99x720", "1280x720x1", "-1280x720", "1280 x 720", "１２８０x720" })
            Check(GameWindowPlan.Parse(text) is null, "rejects " + (text ?? "null"));

        var identity = WindowsInputNotification.IdentityFor(@"E:\Games\Astral Party\AstralParty_INT.exe");
        Check(identity == WindowsInputNotification.IdentityFor(@"e:\games\astral party\astralparty_int.exe") && identity != Guid.Empty,
            "one notification sender per game path");
        Check(identity != WindowsInputNotification.IdentityFor(@"D:\Moved\AstralParty_INT.exe"), "a moved game gets its own sender");
    }
}
