using System;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace StandUpReminder
{
    internal static class Program
    {
        // Also used by the installer to detect a running copy.
        public const string MutexName = "StandUpReminder_SingleInstance";

        [STAThread]
        private static void Main(string[] args)
        {
            using var mutex = new Mutex(true, MutexName, out bool isFirstInstance);
            if (!isFirstInstance)
            {
                // Already running: ask that copy to open its Settings window, then quit.
                NativeMethods.PostMessage(NativeMethods.HWND_BROADCAST, NativeMethods.WM_SHOWME, IntPtr.Zero, IntPtr.Zero);
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool launchedAtStartup = args.Any(a => a.Equals("--startup", StringComparison.OrdinalIgnoreCase));
            // --fast: treat every "minute" as one second. Handy for testing.
            bool fastMode = args.Any(a => a.Equals("--fast", StringComparison.OrdinalIgnoreCase));

            Application.Run(new TrayAppContext(launchedAtStartup, fastMode));
            GC.KeepAlive(mutex);
        }
    }
}
