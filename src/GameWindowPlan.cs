namespace BetterAstralParty;

// Window ratio and size memory (issue #22, user-decided 2026-12-05): the game shows 16:9 and crops any other shape, so a dragged
// edge keeps the client area at 16:9, and the last dragged size returns on the next start.
internal static class GameWindowPlan
{
    internal const int MinWidth = 480;

    // A WM_SIZING rect (outer window) made 16:9 inside the frame. Edges (WMSZ_*): 1 left, 2 right, 3 top, 4 top-left,
    // 5 top-right, 6 bottom, 7 bottom-left, 8 bottom-right. The dragged edges move and the opposite ones stay; a top or bottom
    // drag widens both sides alike, since only widening to the right pushed the window off the screen (simulated 2026-12-05).
    internal static (int Left, int Top, int Right, int Bottom) Fit(int edge, (int Left, int Top, int Right, int Bottom) rect, int frameWidth, int frameHeight)
    {
        if (edge is < 1 or > 8) return rect;
        var width = rect.Right - rect.Left - frameWidth;
        var height = rect.Bottom - rect.Top - frameHeight;
        var left = edge is 1 or 4 or 7;
        var top = edge is 3 or 4 or 5;
        // A side sets its own axis; a corner follows whichever axis asks for the larger window.
        var byWidth = edge is 1 or 2 || edge is not (3 or 6) && (long)width * 9 >= (long)height * 16;
        if (byWidth) { width = Math.Max(width, MinWidth); height = (int)Math.Round(width * 9 / 16.0); }
        else { height = Math.Max(height, MinWidth * 9 / 16); width = (int)Math.Round(height * 16 / 9.0); }
        var outerWidth = width + frameWidth;
        var outerHeight = height + frameHeight;
        var x = left ? rect.Right - outerWidth : edge is 3 or 6 ? rect.Left + (rect.Right - rect.Left - outerWidth) / 2 : rect.Left;
        return (x, top ? rect.Bottom - outerHeight : rect.Top, x + outerWidth, top ? rect.Bottom : rect.Top + outerHeight);
    }

    internal static bool Is16By9((int Width, int Height) client) => Math.Abs((long)client.Width * 9 - (long)client.Height * 16) <= 16;

    // A size Windows set past WM_SIZING (a snap stretching the window to the screen's full height), made 16:9 by its height,
    // or by the width it may take when that is too wide.
    internal static (int Width, int Height) Refit((int Width, int Height) client, int maxWidth, int maxHeight)
    {
        var height = Math.Min(client.Height, maxHeight);
        var width = (int)Math.Round(height * 16 / 9.0);
        if (width > maxWidth) { width = maxWidth; height = (int)Math.Round(width * 9 / 16.0); }
        return (width, height);
    }

    // A saved client size that no longer fits the monitor shrinks with its ratio kept.
    internal static (int Width, int Height) Clamp((int Width, int Height) size, int maxWidth, int maxHeight)
    {
        var scale = Math.Min(1.0, Math.Min(maxWidth / (double)size.Width, maxHeight / (double)size.Height));
        return (Math.Max(1, (int)(size.Width * scale)), Math.Max(1, (int)(size.Height * scale)));
    }

    // Keeps a span of the given length inside [low, high], moving it as little as possible.
    internal static int Inside(int start, int length, int low, int high) => Math.Max(low, Math.Min(start, high - length));

    internal static (int Width, int Height)? Parse(string? text)
    {
        var parts = (text ?? "").Split('x');
        return parts.Length == 2 && int.TryParse(parts[0], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var width)
            && int.TryParse(parts[1], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var height)
            && width is >= 100 and <= 20000 && height is >= 100 and <= 20000 ? (width, height) : null;
    }

    internal static string Format((int Width, int Height) size) =>
        size.Width.ToString(System.Globalization.CultureInfo.InvariantCulture) + "x" + size.Height.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
