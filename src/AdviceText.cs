using System.Security;
using System.Text.RegularExpressions;

namespace BetterAstralParty;

// Presentation only: calculation results and their uncertainty remain unchanged.
internal static class AdviceText
{
    internal static string Quick(string text)
    {
        // Tokenize plain text, not encoded entities: styling the 183 in &#183; breaks parsing.
        text = ModText.Text(text);
        var result = new System.Text.StringBuilder();
        var cursor = 0;
        foreach (Match match in Regex.Matches(text, @"-?[0-9]+(?:[.,][0-9]+)?(?:~[0-9]+(?:[.,][0-9]+)?)?%?"))
        {
            result.Append(SecurityElement.Escape(text[cursor..match.Index]));
            var warning = match.Value.EndsWith('%') && match.Value != "0%";
            result.Append(warning ? $"<font color='#B5163B'>{match.Value}</font>" : match.Value);
            cursor = match.Index + match.Length;
        }
        result.Append(SecurityElement.Escape(text[cursor..]));
        return result.ToString();
    }

    internal static string Grey(string text) => $"<font color='#786E60'>{SecurityElement.Escape(ModText.Text(text))}</font>";

    internal static string CardTitle(string title) => title.TrimEnd('*') switch
    {
        "효과 있음" => "이득",
        "조건부 이득" => "조건부",
        "효과 없음 · 보존" => "보존",
        "더 싼 카드 우선" => "저비용 우선",
        var other => other
    };

    internal const float HoverSlide = 8f;

    // The figure appears once the server has decided the hit, as the dice show starts, and stays until the result step starts
    // (user-requested 2026-11-08: in the logged fights that came 2.8-6.2 s later), then fades out in half a second.
    // DamageLifetime caps a hit whose result step is never seen; resultAfter < 0 means not seen yet.
    internal const float DamageLifetime = 10f;
    internal static float DamageEnd(float resultAfter) => resultAfter < 0 ? DamageLifetime : Math.Min(resultAfter + 0.5f, DamageLifetime);
    // Keep the entrance intact; fade out during the last half-second before end.
    internal static float DamageAlpha(float elapsed, float end, bool lethal = false) =>
        elapsed < 0.5f ? (lethal ? 1f : Reveal(elapsed, 0.12f)) : 1 - Reveal(elapsed - (end - 0.5f), 0.5f);

    // Anchor is inside the panel: clear the whole panel, including the entrance slide.
    internal static float HoverAbovePanel(float anchorY, float height, float scale) =>
        -anchorY - height * scale - HoverSlide - 12f;

    internal static float Reveal(float elapsed, float duration = 0.16f)
    {
        var t = Math.Clamp(elapsed / duration, 0f, 1f);
        return 1 - (1 - t) * (1 - t);
    }

    // Relic cutIn scale keys: .5 → 1.1 (11 frames), → .95 (9), → 1 (10), at 60 fps.
    // Skip the original 0.4s entrance delay: combat recommendations must be immediate.
    internal static float RecommendationScale(float elapsed)
    {
        static float Ease(float x) => 1 - (1 - x) * (1 - x);
        if (elapsed < 0) return 0.5f;
        if (elapsed < 11f / 60) return 0.5f + 0.6f * Ease(elapsed / (11f / 60));
        if (elapsed < 20f / 60) return 1.1f - 0.15f * Ease((elapsed - 11f / 60) / (9f / 60));
        if (elapsed < 0.5f) return 0.95f + 0.05f * Ease((elapsed - 20f / 60) / (10f / 60));
        return 1f;
    }
}
