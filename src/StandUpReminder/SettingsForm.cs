using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace StandUpReminder
{
    internal sealed class SettingsForm : Form
    {
        private static readonly int[] Presets = { 30, 45, 60, 90 };

        public event EventHandler Saved;

        private readonly AppSettings settings;
        private readonly float s;
        private readonly TextBox minutesBox;
        private readonly FlatButton[] presetButtons;
        private readonly ToggleSwitch startupToggle;
        private readonly ToggleSwitch soundToggle;
        private readonly ToggleSwitch awayToggle;
        private readonly Rectangle intervalCard;
        private readonly Rectangle behaviourCard;
        private const int RowHeight = 66;
        private int minutes;

        public SettingsForm(AppSettings settings)
        {
            this.settings = settings;
            minutes = settings.IntervalMinutes;

            AutoScaleMode = AutoScaleMode.None;
            Text = "StandUp Reminder · Settings";
            Icon = AppIcons.Window();
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Window;
            ForeColor = Theme.Text;
            Font = Theme.Regular(9.75f);
            DoubleBuffered = true;

            s = Theme.DpiScale(this);
            ClientSize = new Size(S(520), S(530));

            // --- Interval ---------------------------------------------------
            AddLabel("Remind me to stand up every", Theme.Semibold(10.5f), Theme.Text, Theme.Window, 24, 18);
            intervalCard = new Rectangle(S(24), S(48), S(472), S(76));

            var minus = new FlatButton
            {
                Text = "−", Font = Theme.Regular(15f), Radius = 8 * s,
                Bounds = new Rectangle(S(40), S(64), S(44), S(44)),
                AccessibleName = "Decrease by 5 minutes",
            };
            var plus = new FlatButton
            {
                Text = "+", Font = Theme.Regular(15f), Radius = 8 * s,
                Bounds = new Rectangle(S(436), S(64), S(44), S(44)),
                AccessibleName = "Increase by 5 minutes",
            };
            minus.Click += (_, __) => SetMinutes(StepDown(minutes));
            plus.Click += (_, __) => SetMinutes(minutes + 5);
            Controls.Add(minus);
            Controls.Add(plus);

            minutesBox = new TextBox
            {
                Font = Theme.Bold(24f),
                BorderStyle = BorderStyle.None,
                TextAlign = HorizontalAlignment.Center,
                MaxLength = 3,
                BackColor = Theme.Window,
                ForeColor = Theme.Text,
                Width = S(92),
                AccessibleName = "Minutes between reminders",
            };
            minutesBox.Location = new Point(S(170), intervalCard.Y + (intervalCard.Height - minutesBox.Height) / 2 - S(2));
            minutesBox.KeyPress += MinutesBox_KeyPress;
            minutesBox.TextChanged += MinutesBox_TextChanged;
            minutesBox.Leave += (_, __) => CommitTypedMinutes();
            Controls.Add(minutesBox);

            var unit = AddLabel("minutes", Theme.Regular(11.25f), Theme.Muted, Color.White, 0, 0);
            unit.Location = new Point(minutesBox.Right + S(12), intervalCard.Y + (intervalCard.Height - unit.Height) / 2);

            AddLabel("Type any value from 1 to 240 minutes, or pick a quick option:",
                Theme.Regular(9f), Theme.Muted, Theme.Window, 24, 134);

            presetButtons = new FlatButton[Presets.Length];
            for (int i = 0; i < Presets.Length; i++)
            {
                int value = Presets[i];
                var b = new FlatButton
                {
                    Text = $"{value} min",
                    Font = Theme.Regular(9.75f),
                    Surface = Theme.Window,
                    Radius = 18 * s,
                    Bounds = new Rectangle(S(24 + i * 120), S(160), S(112), S(36)),
                };
                b.Click += (_, __) => SetMinutes(value);
                presetButtons[i] = b;
                Controls.Add(b);
            }

            // --- Behaviour --------------------------------------------------
            AddLabel("Behaviour", Theme.Semibold(10.5f), Theme.Text, Theme.Window, 24, 218);
            behaviourCard = new Rectangle(S(24), S(246), S(472), S(RowHeight * 3));
            startupToggle = AddToggleRow(0, "Start with Windows", "Runs quietly in the tray when you log in.");
            soundToggle = AddToggleRow(1, "Play a sound", "A soft chime when the reminder pops up.");
            awayToggle = AddToggleRow(2, "Reset the timer when I'm away",
                $"If the PC is locked, asleep or idle for {settings.AwayMinutes}+ minutes.");

            bool startupOn;
            try { startupOn = StartupManager.IsEnabled(); } catch { startupOn = false; }
            startupToggle.Checked = startupOn;
            soundToggle.Checked = settings.PlaySound;
            awayToggle.Checked = settings.ResetWhenAway;

            // --- Footer -----------------------------------------------------
            string version = typeof(SettingsForm).Assembly.GetName().Version.ToString(3);
            var versionLabel = AddLabel($"Version {version}", Theme.Regular(9f), Theme.Muted, Theme.Window, 24, 0);
            versionLabel.Top = S(474) + (S(36) - versionLabel.Height) / 2;

            var cancel = new FlatButton
            {
                Text = "Cancel", Surface = Theme.Window, Radius = 6 * s,
                Bounds = new Rectangle(S(296), S(474), S(96), S(36)),
            };
            var save = new FlatButton
            {
                Text = "Save", Primary = true, Surface = Theme.Window, Radius = 6 * s,
                Font = Theme.Semibold(9.75f),
                Bounds = new Rectangle(S(400), S(474), S(96), S(36)),
            };
            cancel.Click += (_, __) => Close();
            save.Click += (_, __) => SaveAndClose();
            Controls.Add(cancel);
            Controls.Add(save);
            AcceptButton = save;
            CancelButton = cancel;

            SetMinutes(minutes);
        }

        private int S(int value) => (int)Math.Round(value * s);

        private static int StepDown(int value)
        {
            // From 7 go to 5, from 5 go to 1, then stay at 1.
            if (value <= 5) return AppSettings.MinInterval;
            return value % 5 == 0 ? value - 5 : value - value % 5;
        }

        private Label AddLabel(string text, Font font, Color color, Color back, int x, int y)
        {
            var label = new Label
            {
                Text = text,
                Font = font,
                ForeColor = color,
                BackColor = back,
                AutoSize = true,
                UseMnemonic = false,
                Location = new Point(S(x), S(y)),
            };
            Controls.Add(label);
            return label;
        }

        private ToggleSwitch AddToggleRow(int index, string title, string hint)
        {
            int top = 246 + index * RowHeight;
            var titleLabel = AddLabel(title, Theme.Regular(10.5f), Theme.Text, Color.White, 40, top + 13);
            AddLabel(hint, Theme.Regular(9f), Theme.Muted, Color.White, 40, top + 36);
            var toggle = new ToggleSwitch
            {
                Bounds = new Rectangle(S(436), S(top + 21), S(44), S(24)),
                AccessibleName = title,
            };
            titleLabel.Click += (_, __) => toggle.Checked = !toggle.Checked;
            Controls.Add(toggle);
            return toggle;
        }

        private void SetMinutes(int value)
        {
            minutes = Math.Max(AppSettings.MinInterval, Math.Min(AppSettings.MaxInterval, value));
            string text = minutes.ToString();
            if (minutesBox.Text != text) minutesBox.Text = text;
            UpdatePresets();
        }

        private void UpdatePresets()
        {
            for (int i = 0; i < Presets.Length; i++)
            {
                presetButtons[i].Selected = Presets[i] == minutes;
            }
        }

        private void MinutesBox_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == '\r')
            {
                CommitTypedMinutes();
                return; // let the form's Save button handle Enter
            }
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true;
        }

        private void MinutesBox_TextChanged(object sender, EventArgs e)
        {
            if (int.TryParse(minutesBox.Text, out int n) &&
                n >= AppSettings.MinInterval && n <= AppSettings.MaxInterval)
            {
                minutes = n;
                UpdatePresets();
            }
        }

        private void CommitTypedMinutes()
        {
            // Anything out of range or empty snaps back to the nearest valid value.
            if (int.TryParse(minutesBox.Text, out int n)) SetMinutes(n);
            else SetMinutes(minutes);
        }

        private void SaveAndClose()
        {
            CommitTypedMinutes();
            settings.IntervalMinutes = minutes;
            settings.PlaySound = soundToggle.Checked;
            settings.ResetWhenAway = awayToggle.Checked;
            try
            {
                settings.Save();
                StartupManager.SetEnabled(startupToggle.Checked);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Your settings could not be saved:\n" + ex.Message,
                    "StandUp Reminder", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Saved?.Invoke(this, EventArgs.Empty);
            Close();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Activate();
            minutesBox.Focus();
            minutesBox.SelectAll();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            DrawCard(g, intervalCard);
            DrawCard(g, behaviourCard);

            // Shaded field with an accent underline behind the minutes box
            var field = new Rectangle(minutesBox.Left - S(6), intervalCard.Y + S(12),
                minutesBox.Width + S(12), intervalCard.Height - S(24));
            using (var brush = new SolidBrush(Theme.Window)) g.FillRectangle(brush, field);
            using (var accent = new SolidBrush(Theme.Accent))
            {
                g.FillRectangle(accent, field.X, field.Bottom - S(2), field.Width, S(2));
            }

            using var divider = new Pen(Theme.Divider);
            for (int i = 1; i < 3; i++)
            {
                int y = behaviourCard.Y + S(RowHeight * i);
                g.DrawLine(divider, behaviourCard.X + S(1), y, behaviourCard.Right - S(1), y);
            }
        }

        private void DrawCard(Graphics g, Rectangle r)
        {
            using var path = Theme.RoundRect(new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1), 8 * s);
            using (var brush = new SolidBrush(Color.White)) g.FillPath(brush, path);
            using var pen = new Pen(Theme.Divider);
            g.DrawPath(pen, path);
        }
    }
}
