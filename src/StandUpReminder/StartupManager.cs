using System;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace StandUpReminder
{
    /// <summary>Start-with-Windows, via the per-user Run key (no admin rights needed).</summary>
    internal static class StartupManager
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "StandUpReminder"; // the installer writes the same value

        private static string Command => $"\"{Application.ExecutablePath}\" --startup";

        public static bool IsEnabled()
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(ValueName) is string;
        }

        public static void SetEnabled(bool enabled)
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (enabled) key.SetValue(ValueName, Command);
            else key.DeleteValue(ValueName, throwOnMissingValue: false);
        }

        /// <summary>If start-up is on but points at an exe that no longer exists, point it here.</summary>
        public static void RepairIfBroken()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(RunKey);
                if (!(key?.GetValue(ValueName) is string value)) return;
                string exe = value.Trim();
                if (exe.StartsWith("\""))
                {
                    int end = exe.IndexOf('"', 1);
                    exe = end > 0 ? exe.Substring(1, end - 1) : exe.Trim('"');
                }
                if (!File.Exists(exe)) SetEnabled(true);
            }
            catch
            {
                // Not critical.
            }
        }
    }
}
