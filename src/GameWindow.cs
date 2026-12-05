using System.Runtime.InteropServices;
using UnityEngine;

namespace BetterAstralParty;

// Keep 16:9 while an edge is dragged and bring back the last dragged size (issue #22, user-decided 2026-12-05; both hold in PvP).
// The window procedure runs only user32 calls and cached fields, never IL2CPP, Unity or the config, and never throws: an
// exception crossing into native code ends the game. The tick does everything else.
internal static class GameWindow
{
    internal const string Feature = "GameWindow";
    private delegate IntPtr WindowProc(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
    private static readonly WindowProc Proc = Handle; // Kept alive for the native thunk.
    private static readonly IntPtr ProcPointer = Marshal.GetFunctionPointerForDelegate(Proc);
    private static IntPtr _window, _original;
    private static bool _ratio, _moved, _stuck, _restored, _exitHooked;
    private static Exception? _fault;
    private static float _nextPoll;
    private static (int Width, int Height) _last;

    internal static void Tick()
    {
        try
        {
            if (_fault is { } fault) { _fault = null; throw new InvalidOperationException("Window procedure failed", fault); }
            var ratio = Plugin.WindowRatio.Value;
            var size = Plugin.WindowSize.Value;
            if (!Compatibility.Allowed(Feature) || !ratio && !size) { Unhook(); return; }
            if (!_moved && Time.unscaledTime < _nextPoll) return;
            _nextPoll = Time.unscaledTime + 0.5f;
            if (_window == IntPtr.Zero || !IsWindow(_window)) { _window = IntPtr.Zero; Hook(); if (_window == IntPtr.Zero) return; }
            // A frame means a window the player can drag; borderless and exclusive full screen have none.
            var framed = (GetWindowLongPtrW(_window, -16).ToInt64() & 0x00C00000) == 0x00C00000; // WS_CAPTION
            _ratio = ratio && framed;
            if (!size || !framed || IsIconic(_window) || IsZoomed(_window)) { _moved = false; return; }
            var client = Client(_window);
            if (_moved)
            {
                _moved = false;
                // Windows' own snaps skip WM_SIZING: a bottom edge dragged to the screen's edge stretches the window to its full
                // height (simulated 2026-12-05: 1564x1000).
                if (_ratio && !GameWindowPlan.Is16By9(client)) client = Refit(client);
                if (client != _last) Save(client);
            }
            // The game sets its own size at login, so the saved one returns once the home has been reached.
            else if (!_restored) { if (!GameUi.HomeSeen) return; _restored = true; Restore(); client = Client(_window); }
            // A size that changed without a drag while the game's settings window is open is the game's resolution: it wins and
            // clears ours. Other changes, such as the two seen on 2026-12-05 while EZ2ON ran full screen, keep the saved size.
            else if (client != _last && Plugin.WindowSizeSaved.Value != "" && GameUi.Root is { } root
                && GameUi.Find(root, "SettingWindow", maxDepth: 1) != null)
            {
                Plugin.WindowSizeSaved.Value = "";
                Plugin.Diagnostics.State("window.size", "cleared " + GameWindowPlan.Format(client));
            }
            _last = client;
        }
        catch (Exception ex) { Compatibility.Block(Feature, ex, Unhook); }
    }

    private static void Hook()
    {
        if (_stuck) return;
        var window = InputAttention.FindWindow();
        // Only the thread that runs the window may swap its procedure; every message then arrives on this thread.
        if (window == IntPtr.Zero || GetWindowThreadProcessId(window, out _) != GetCurrentThreadId()) return;
        _original = GetWindowLongPtrW(window, -4); // GWLP_WNDPROC
        if (_original == IntPtr.Zero) throw new InvalidOperationException("Game window procedure unreadable: " + Marshal.GetLastWin32Error());
        Marshal.SetLastPInvokeError(0);
        if (SetWindowLongPtrW(window, -4, ProcPointer) == IntPtr.Zero && Marshal.GetLastPInvokeError() != 0)
            throw new InvalidOperationException("Game window procedure not replaced: " + Marshal.GetLastPInvokeError());
        _window = window;
        _last = Client(window);
        if (!_exitHooked)
        {
            _exitHooked = true;
            AppDomain.CurrentDomain.ProcessExit += (_, _) => { try { Unhook(); } catch { /* process is exiting */ } };
        }
        Plugin.Diagnostics.State("window.hook", "on");
    }

    internal static void Unhook()
    {
        var window = _window;
        _ratio = _moved = false;
        if (window == IntPtr.Zero) return;
        _window = IntPtr.Zero;
        if (!IsWindow(window)) return;
        if (GetWindowLongPtrW(window, -4) == ProcPointer) SetWindowLongPtrW(window, -4, _original);
        // Another procedure was set after ours and still calls it: keep forwarding, and never hook again this run.
        else _stuck = true;
        Plugin.Diagnostics.State("window.hook", _stuck ? "chained" : "off");
    }

    private static IntPtr Handle(IntPtr window, uint message, IntPtr wParam, IntPtr lParam)
    {
        var original = _original;
        if (message == 0x0082) // WM_NCDESTROY: the original goes back before the window does.
        {
            if (GetWindowLongPtrW(window, -4) == ProcPointer) SetWindowLongPtrW(window, -4, original);
            _window = IntPtr.Zero;
            return CallWindowProcW(original, window, message, wParam, lParam);
        }
        var result = CallWindowProcW(original, window, message, wParam, lParam);
        try
        {
            if (message == 0x0232) _moved = true; // WM_EXITSIZEMOVE
            else if (message == 0x0214 && _ratio && lParam != IntPtr.Zero) // WM_SIZING, after the game's own handling
            {
                if (!GetWindowRect(window, out var outer) || !GetClientRect(window, out var inner)) return result;
                var frameWidth = outer.Right - outer.Left - inner.Right;
                var frameHeight = outer.Bottom - outer.Top - inner.Bottom;
                var fit = GameWindowPlan.Fit(wParam.ToInt32(), (Marshal.ReadInt32(lParam, 0), Marshal.ReadInt32(lParam, 4),
                    Marshal.ReadInt32(lParam, 8), Marshal.ReadInt32(lParam, 12)), frameWidth, frameHeight);
                Marshal.WriteInt32(lParam, 0, fit.Left); Marshal.WriteInt32(lParam, 4, fit.Top);
                Marshal.WriteInt32(lParam, 8, fit.Right); Marshal.WriteInt32(lParam, 12, fit.Bottom);
                return (IntPtr)1;
            }
        }
        catch (Exception error) { _fault ??= error; }
        return result;
    }

    private static void Save((int Width, int Height) client)
    {
        Plugin.WindowSizeSaved.Value = GameWindowPlan.Format(client);
        Plugin.Diagnostics.State("window.size", "saved " + Plugin.WindowSizeSaved.Value);
    }

    private static void Restore()
    {
        if (GameWindowPlan.Parse(Plugin.WindowSizeSaved.Value) is not { } saved || saved == Client(_window)) return;
        if (!GetWindowRect(_window, out var outer) || !GetClientRect(_window, out var inner)) return;
        var monitor = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (!GetMonitorInfoW(MonitorFromWindow(_window, 2), ref monitor)) return; // MONITOR_DEFAULTTONEAREST
        var frameWidth = outer.Right - outer.Left - inner.Right;
        var frameHeight = outer.Bottom - outer.Top - inner.Bottom;
        var work = monitor.Work;
        var size = GameWindowPlan.Clamp(saved, work.Right - work.Left - frameWidth, work.Bottom - work.Top - frameHeight);
        var width = size.Width + frameWidth;
        var height = size.Height + frameHeight;
        var x = GameWindowPlan.Inside(outer.Left, width, work.Left, work.Right);
        var y = GameWindowPlan.Inside(outer.Top, height, work.Top, work.Bottom);
        if (!SetWindowPos(_window, IntPtr.Zero, x, y, width, height, 0x0004 | 0x0010)) // SWP_NOZORDER | SWP_NOACTIVATE
            throw new InvalidOperationException("Saved window size not applied: " + Marshal.GetLastWin32Error());
        Plugin.Diagnostics.State("window.size", "restored " + GameWindowPlan.Format(size));
    }

    private static (int Width, int Height) Refit((int Width, int Height) client)
    {
        if (!GetWindowRect(_window, out var outer) || !GetClientRect(_window, out var inner)) return client;
        var monitor = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (!GetMonitorInfoW(MonitorFromWindow(_window, 2), ref monitor)) return client;
        var frameWidth = outer.Right - outer.Left - inner.Right;
        var frameHeight = outer.Bottom - outer.Top - inner.Bottom;
        var work = monitor.Work;
        var size = GameWindowPlan.Refit(client, work.Right - work.Left - frameWidth, work.Bottom - work.Top - frameHeight);
        var width = size.Width + frameWidth;
        var height = size.Height + frameHeight;
        if (!SetWindowPos(_window, IntPtr.Zero, GameWindowPlan.Inside(outer.Left, width, work.Left, work.Right),
                GameWindowPlan.Inside(outer.Top, height, work.Top, work.Bottom), width, height, 0x0004 | 0x0010)) // SWP_NOZORDER | SWP_NOACTIVATE
            throw new InvalidOperationException("Window ratio not refitted: " + Marshal.GetLastWin32Error());
        Plugin.Diagnostics.State("window.size", "refit " + GameWindowPlan.Format(size));
        return Client(_window);
    }

    private static (int Width, int Height) Client(IntPtr window) => GetClientRect(window, out var rect) ? (rect.Right, rect.Bottom) : default;

    [StructLayout(LayoutKind.Sequential)] private struct Rect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct MonitorInfo { public int Size; public Rect Monitor, Work; public uint Flags; }
    [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr window);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] private static extern bool IsZoomed(IntPtr window);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr GetWindowLongPtrW(IntPtr window, int index);
    [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr SetWindowLongPtrW(IntPtr window, int index, IntPtr value);
    [DllImport("user32.dll")] private static extern IntPtr CallWindowProcW(IntPtr procedure, IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr window, out Rect rect);
    [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr window, out Rect rect);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr window, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool GetMonitorInfoW(IntPtr monitor, ref MonitorInfo info);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);
}
