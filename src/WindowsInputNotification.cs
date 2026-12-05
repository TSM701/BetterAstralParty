using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace BetterAstralParty;

// Native notification-area balloon; no shortcut/registry registration or game window hooks.
internal static class WindowsInputNotification
{
    private static NotifyIconData _data;
    private static bool _added;
    // One Windows sender per game path (2026-12-05): a GUID per run registered a new sender with Windows at every launch.
    private static Guid _identity = IdentityFor(Environment.ProcessPath ?? "");
    internal static Guid IdentityFor(string path) =>
        new(SHA256.HashData(Encoding.UTF8.GetBytes("BetterAstralParty.InputNotification|" + path.ToUpperInvariant())).AsSpan(0, 16));

    static WindowsInputNotification()
    {
        AppDomain.CurrentDomain.ProcessExit += (_, _) => { try { Hide(); } catch { /* process is exiting */ } };
    }

    internal static void Show(IntPtr window, string message)
    {
        Hide();
        if (_added) throw new InvalidOperationException("Previous input notification could not be removed.");
        _data = new NotifyIconData
        {
            Size = (uint)Marshal.SizeOf<NotifyIconData>(), Window = window,
            Flags = 0x20 | 0x2 | 0x4, // NIF_GUID | NIF_ICON | NIF_TIP
            Identity = _identity,
            Icon = LoadIcon(IntPtr.Zero, (IntPtr)32512), // shared IDI_APPLICATION; do not destroy
            Tip = "BetterAstralParty", Info = "", Title = ""
        };
        if (!Shell_NotifyIcon(0, ref _data))
        {
            // An icon of this GUID left by a killed game, or one Windows keeps for another path: remove it and retry, then use
            // this run's own GUID as before.
            Shell_NotifyIcon(2, ref _data);
            if (!Shell_NotifyIcon(0, ref _data))
            {
                _data.Identity = _identity = Guid.NewGuid();
                if (!Shell_NotifyIcon(0, ref _data)) throw new InvalidOperationException("Input notification icon could not be added.");
            }
        }
        _added = true;
        _data.Flags = 0x20 | 0x10 | 0x40; // GUID | INFO | REALTIME: never queue stale input waits
        _data.Info = message;
        _data.Title = "Astral Party · BetterAstralParty";
        _data.InfoFlags = 0x1 | 0x10 | 0x80; // INFO | NOSOUND | RESPECT_QUIET_TIME
        if (!Shell_NotifyIcon(1, ref _data))
        {
            Hide();
            throw new InvalidOperationException("Input notification could not be sent.");
        }
    }

    internal static void Hide()
    {
        if (!_added) return;
        // Windows 11 keeps a shown toast on screen after NIM_DELETE; an empty NIF_INFO takes it down first (observed 2026-10-23).
        _data.Flags = 0x20 | 0x10; _data.Info = ""; _data.Title = ""; // GUID | INFO
        Shell_NotifyIcon(1, ref _data);
        // Retain ownership on failure so a later tick can retry removal.
        if (Shell_NotifyIcon(2, ref _data)) _added = false;
    }

    // NOTIFYICONDATAW, current x64 ABI (976 bytes). Unicode buffers include their terminators.
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct NotifyIconData
    {
        public uint Size;
        public IntPtr Window;
        public uint Id, Flags, Callback;
        public IntPtr Icon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Tip;
        public uint State, StateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Info;
        public uint Version;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string Title;
        public uint InfoFlags;
        public Guid Identity;
        public IntPtr BalloonIcon;
    }

    [DllImport("shell32.dll", EntryPoint = "Shell_NotifyIconW", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool Shell_NotifyIcon(uint action, ref NotifyIconData data);
    [DllImport("user32.dll", EntryPoint = "LoadIconW")]
    private static extern IntPtr LoadIcon(IntPtr instance, IntPtr name);
}
