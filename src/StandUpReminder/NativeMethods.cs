using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace StandUpReminder
{
    internal static class NativeMethods
    {
        public static readonly IntPtr HWND_BROADCAST = new IntPtr(0xffff);
        public static readonly int WM_SHOWME = RegisterWindowMessage("StandUpReminder_ShowSettings");

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int RegisterWindowMessage(string message);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct LASTINPUTINFO
        {
            public uint cbSize;
            public uint dwTime;
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetLastInputInfo(ref LASTINPUTINFO info);

        /// <summary>How long since the last keyboard or mouse input.</summary>
        public static TimeSpan GetIdleTime()
        {
            var info = new LASTINPUTINFO { cbSize = (uint)Marshal.SizeOf(typeof(LASTINPUTINFO)) };
            if (!GetLastInputInfo(ref info)) return TimeSpan.Zero;
            uint idleMs = unchecked((uint)Environment.TickCount - info.dwTime);
            return TimeSpan.FromMilliseconds(idleMs);
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        /// <summary>Rounded window corners on Windows 11 (ignored on Windows 10).</summary>
        public static void TryRoundCorners(IntPtr hwnd)
        {
            try
            {
                int round = 2; // DWMWCP_ROUND
                DwmSetWindowAttribute(hwnd, 33 /* DWMWA_WINDOW_CORNER_PREFERENCE */, ref round, sizeof(int));
            }
            catch
            {
                // Older Windows: square corners are fine.
            }
        }
    }

    /// <summary>Hidden window that hears "open settings" from a second launch of the app.</summary>
    internal sealed class MessageWindow : NativeWindow, IDisposable
    {
        public event EventHandler ShowRequested;

        public MessageWindow()
        {
            CreateHandle(new CreateParams { Caption = "StandUpReminder_MessageWindow" });
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_SHOWME)
            {
                ShowRequested?.Invoke(this, EventArgs.Empty);
            }
            base.WndProc(ref m);
        }

        public void Dispose() => DestroyHandle();
    }
}
