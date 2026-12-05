using System.Runtime.InteropServices;

namespace BetterAstralParty;

// Shared by Input Alert and Match Focus: the Windows notification sound, and whether a full-screen app has the screen.
internal static class WindowsAlert
{
    // SND_ALIAS | SND_ASYNC | SND_NODEFAULT | SND_SYSTEM: the Windows notification sound at the system sounds volume.
    internal static bool Chime() => PlaySoundW("Notification.Default", IntPtr.Zero, 0x00010000 | 0x0001 | 0x0002 | 0x00200000);

    // QUNS_BUSY, QUNS_RUNNING_D3D_FULL_SCREEN, QUNS_PRESENTATION_MODE: Windows holds notifications back for the app in front.
    internal static bool FullScreenApp() => SHQueryUserNotificationState(out var state) == 0 && state is 2 or 3 or 4;

    [DllImport("winmm.dll", CharSet = CharSet.Unicode)] private static extern bool PlaySoundW(string sound, IntPtr module, uint flags);
    [DllImport("shell32.dll")] private static extern int SHQueryUserNotificationState(out int state);
}
