namespace BetterAstralParty;

// Session-only circuit breakers. Saved user preferences are never overwritten.
internal static class Compatibility
{
    private static readonly Dictionary<string, string> Blocked = new();
    // Development builds only: settings the development menu's settingUnavailable shows as unavailable, to check that state's
    // look. Like a tripped breaker it gates the feature, but no cleanup runs and the next press brings it back.
    private static readonly HashSet<string> Previewed = new();
    internal static int Revision { get; private set; }
    internal static void TogglePreview(string feature)
    {
        if (!Previewed.Remove(feature)) Previewed.Add(feature);
        Revision++;
    }
    internal static string? Reason(string feature)
    {
        if (Blocked.TryGetValue(feature, out var reason)) return ModText.Text(reason);
        if (Previewed.Contains(feature)) return ModText.Text("사용 불가 미리보기 · 디버깅 모드에서 다시 눌러 복구");
        // A part switch is unavailable whenever the breaker of the feature that draws it has tripped.
        if (feature is "KoCardHover" or "KoSpectator" or "KoShownTarget") return Reason("KoDiceTarget");
        if (feature is "KoDiceTarget" or "EncounterAdvice" or "DefenseAdvice" or "CardAdvice") return Reason("ActionAdvice");
        if (feature is "CardAdviceAttack" or "CardAdviceDefend") return Reason("CardAdvice");
        if (feature is "ShootingStarShow") return Reason("ShootingStar") ?? Reason("ActionAdvice");
        if (feature is "CounterSound" or "CounterAnimation" or "CounterIcons") return Reason("CounterIndicators");
        if (feature is "StatusHand" or "StatusEffects") return Reason("BattleStatus");
        if (feature is "PlayerTabHand" or "PlayerTabRole" or "PlayerTabSkill") return Reason("PlayerTab");
        if (feature is "AutoThanksDelay") return Reason("AutoThanks");
        if (feature is "AutoThanksRange") return Reason("AutoThanks");
        if (feature is "InputAttentionSound") return Reason("InputAttention");
        if (feature is "WindowRatio" or "WindowSize") return Reason("GameWindow"); // GameWindow.Feature: both ride one window hook.
        // ManualInstallNotice: a run whose shared UI broke is the one that needs it most.
        if (feature is not ("MuteUnfocused" or "MatchFocus" or "Diagnostics" or "Notices" or "ManualInstallNotice")
            && Blocked.TryGetValue("CoreUi", out reason)) return ModText.Text(reason);
        return null;
    }
    internal static bool Allowed(string feature) => Reason(feature) == null;
    internal static void Block(string feature, Exception error, params Action[] cleanup)
    {
        var reason = error switch
        {
            MissingFieldException => "게임 필드 변경 · 로그 확인",
            MissingMethodException => "게임 함수 변경 · 로그 확인",
            InvalidCastException => "게임 API 타입 변경 · 로그 확인",
            TypeLoadException => "필수 타입·UI 없음 · 로그 확인",
            _ => "호환성 오류 · 재시작 필요"
        };
        if (!Blocked.TryAdd(feature, reason)) return;
        Revision++;
        try { Plugin.Logger.LogWarning($"[Compatibility] blocked={feature}; {error}"); } catch { }
        try { Plugin.Diagnostics.Error("Compatibility." + feature, error); } catch { }
        foreach (var action in cleanup)
        {
            try { action(); }
            catch (Exception ex) { try { Plugin.Logger.LogWarning($"[Compatibility] cleanup={feature}; {ex}"); } catch { } }
        }
    }
}
