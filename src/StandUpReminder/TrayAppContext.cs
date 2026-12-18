using System;
using System.Drawing;
using System.Media;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

namespace StandUpReminder
{
    /// <summary>
    /// The app itself: a tray icon, a one-second timer that counts sitting time,
    /// and the reminder pop-up when the interval is reached.
    /// </summary>
    internal sealed class TrayAppContext : ApplicationContext
    {
        private const int SnoozeMinutes = 5;
        private static readonly TimeSpan PauseLength = TimeSpan.FromHours(1);

        private readonly bool fastMode;
        private readonly AppSettings settings;
        private readonly NotifyIcon tray;
        private readonly ContextMenuStrip menu;
        private readonly ToolStripMenuItem statusItem;
        private readonly ToolStripMenuItem pauseItem;
        private readonly Timer timer;
        private readonly Control invoker;
        private readonly MessageWindow messageWindow;
        private readonly Icon normalIcon;
        private readonly Icon pausedIcon;

        private TimeSpan sitting = TimeSpan.Zero;
        private DateTime lastTick = DateTime.UtcNow;
        private DateTime? pausedUntil;
        private bool locked;
        private DateTime lockedAt;
        private ReminderForm reminder;
        private SettingsForm settingsForm;

        public TrayAppContext(bool launchedAtStartup, bool fastMode)
        {
            this.fastMode = fastMode;
            settings = AppSettings.Load();
            StartupManager.RepairIfBroken();

            invoker = new Control();
            invoker.CreateControl();

            normalIcon = AppIcons.Tray();
            pausedIcon = AppIcons.TrayPaused();

            statusItem = new ToolStripMenuItem { Enabled = false };
            var standItem = new ToolStripMenuItem("I'm standing now (restart timer)", null, (_, __) => RestartTimer());
            pauseItem = new ToolStripMenuItem("Pause for 1 hour", null, (_, __) => TogglePause());
            var settingsItem = new ToolStripMenuItem("Settings…", null, (_, __) => ShowSettings());
            var quitItem = new ToolStripMenuItem("Quit", null, (_, __) => Quit());
            settingsItem.Font = new Font(settingsItem.Font, FontStyle.Bold);

            menu = new ContextMenuStrip();
            menu.Items.AddRange(new ToolStripItem[]
            {
                statusItem, new ToolStripSeparator(), standItem, pauseItem, settingsItem,
                new ToolStripSeparator(), quitItem,
            });
            menu.Opening += (_, __) => RefreshMenu();

            tray = new NotifyIcon
            {
                Icon = normalIcon,
                ContextMenuStrip = menu,
                Text = "StandUp Reminder",
                Visible = true,
            };
            tray.MouseUp += Tray_MouseUp;

            messageWindow = new MessageWindow();
            messageWindow.ShowRequested += (_, __) => ShowSettings();

            SystemEvents.SessionSwitch += SystemEvents_SessionSwitch;

            timer = new Timer { Interval = 1000 };
            timer.Tick += (_, __) => Tick();
            timer.Start();
            UpdateTrayText();

            if (!launchedAtStartup)
            {
                tray.ShowBalloonTip(5000, "StandUp Reminder is running",
                    $"Next reminder in {settings.IntervalMinutes} min. Find me in the tray by the clock " +
                    "(click ^ if you don't see me).", ToolTipIcon.Info);
            }
        }

        private TimeSpan Minutes(double m) => fastMode ? TimeSpan.FromSeconds(m) : TimeSpan.FromMinutes(m);
        private TimeSpan Interval => Minutes(settings.IntervalMinutes);
        private TimeSpan AwayThreshold => TimeSpan.FromMinutes(settings.AwayMinutes);
        private int SnoozeFor => Math.Min(SnoozeMinutes, settings.IntervalMinutes);

        private void Tick()
        {
            var now = DateTime.UtcNow;
            var delta = now - lastTick;
            lastTick = now;

            // A big gap between ticks means the PC was asleep or hibernating.
            if (delta > TimeSpan.FromSeconds(30) || delta < TimeSpan.Zero)
            {
                if (settings.ResetWhenAway) sitting = TimeSpan.Zero;
                delta = TimeSpan.Zero;
            }

            if (pausedUntil.HasValue)
            {
                if (now < pausedUntil.Value)
                {
                    UpdateTrayText();
                    return;
                }
                Resume();
            }

            if (reminder != null || locked)
            {
                UpdateTrayText();
                return;
            }

            // (Skipped in --fast test mode, so a test isn't reset while you sit and watch.)
            if (settings.ResetWhenAway && !fastMode && NativeMethods.GetIdleTime() >= AwayThreshold)
            {
                sitting = TimeSpan.Zero; // no keyboard or mouse for a while: you're not at the desk
                UpdateTrayText();
                return;
            }

            sitting += delta;
            if (sitting >= Interval) ShowReminder();
            UpdateTrayText();
        }

        private void ShowReminder()
        {
            if (reminder != null) return;

            int sat = fastMode ? settings.IntervalMinutes : Math.Max(1, (int)Math.Floor(sitting.TotalMinutes));
            reminder = new ReminderForm(sat, SnoozeFor);
            reminder.Standing += (_, __) => sitting = TimeSpan.Zero;
            reminder.Snoozed += (_, __) => sitting = Interval - Minutes(SnoozeFor);
            reminder.FormClosed += (_, __) =>
            {
                var closed = reminder;
                reminder = null;
                lastTick = DateTime.UtcNow;
                invoker.BeginInvoke(new Action(() => closed?.Dispose()));
                UpdateTrayText();
            };

            if (settings.PlaySound) SystemSounds.Asterisk.Play();
            reminder.Show();
        }

        private void RestartTimer()
        {
            sitting = TimeSpan.Zero;
            if (pausedUntil.HasValue) Resume();
            UpdateTrayText();
        }

        private void TogglePause()
        {
            if (pausedUntil.HasValue)
            {
                Resume();
            }
            else
            {
                pausedUntil = DateTime.UtcNow + PauseLength;
                sitting = TimeSpan.Zero;
                tray.Icon = pausedIcon;
            }
            UpdateTrayText();
        }

        private void Resume()
        {
            pausedUntil = null;
            sitting = TimeSpan.Zero;
            tray.Icon = normalIcon;
        }

        private void ShowSettings()
        {
            if (settingsForm != null)
            {
                if (settingsForm.WindowState == FormWindowState.Minimized) settingsForm.WindowState = FormWindowState.Normal;
                settingsForm.Activate();
                return;
            }
            settingsForm = new SettingsForm(settings);
            settingsForm.Saved += (_, __) => UpdateTrayText();
            settingsForm.FormClosed += (_, __) =>
            {
                var closed = settingsForm;
                settingsForm = null;
                invoker.BeginInvoke(new Action(() => closed?.Dispose()));
            };
            settingsForm.Show();
        }

        private string StatusText()
        {
            if (pausedUntil.HasValue)
            {
                return $"Paused until {pausedUntil.Value.ToLocalTime().ToShortTimeString()}";
            }
            if (reminder != null) return "Time to stand up!";

            var left = Interval - sitting;
            if (left < TimeSpan.Zero) left = TimeSpan.Zero;
            if (fastMode) return $"Next stand-up in {Math.Ceiling(left.TotalSeconds)} s (test mode)";
            int mins = (int)Math.Ceiling(left.TotalMinutes);
            return $"Next stand-up in {Math.Max(1, mins)} min";
        }

        private void RefreshMenu()
        {
            statusItem.Text = StatusText();
            pauseItem.Text = pausedUntil.HasValue ? "Resume reminders" : "Pause for 1 hour";
        }

        private void UpdateTrayText()
        {
            // The tray tooltip is limited to 63 characters.
            string text = "StandUp Reminder\n" + StatusText();
            if (text.Length > 63) text = text.Substring(0, 63);
            if (tray.Text != text) tray.Text = text;
            if (menu.Visible) RefreshMenu();
        }

        private void Tray_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            // Show the same menu on left-click as on right-click.
            typeof(NotifyIcon)
                .GetMethod("ShowContextMenu", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(tray, null);
        }

        private void SystemEvents_SessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            // This event can arrive on another thread: hop back to the UI thread.
            invoker.BeginInvoke(new Action(() =>
            {
                if (e.Reason == SessionSwitchReason.SessionLock)
                {
                    locked = true;
                    lockedAt = DateTime.UtcNow;
                }
                else if (e.Reason == SessionSwitchReason.SessionUnlock)
                {
                    locked = false;
                    lastTick = DateTime.UtcNow;
                    if (settings.ResetWhenAway && DateTime.UtcNow - lockedAt >= AwayThreshold)
                    {
                        sitting = TimeSpan.Zero;
                    }
                    UpdateTrayText();
                }
            }));
        }

        private void Quit()
        {
            ExitThread();
        }

        protected override void ExitThreadCore()
        {
            timer.Stop();
            SystemEvents.SessionSwitch -= SystemEvents_SessionSwitch;
            reminder?.Close();
            settingsForm?.Close();
            tray.Visible = false;
            base.ExitThreadCore();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Dispose();
                tray.Dispose();
                menu.Dispose();
                messageWindow.Dispose();
                invoker.Dispose();
                normalIcon.Dispose();
                pausedIcon.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
