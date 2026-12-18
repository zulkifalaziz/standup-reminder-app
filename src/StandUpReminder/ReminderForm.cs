using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace StandUpReminder
{
    /// <summary>The "Time to stand up" pop-up. Stays on top until you answer it.</summary>
    internal sealed class ReminderForm : Form
    {
        private enum Answer { None, Standing, Snooze }

        public event EventHandler Standing;
        public event EventHandler Snoozed;

        private readonly float s;
        private readonly int sittingMinutes;
        private readonly FlatButton standButton;
        private readonly FlatButton snoozeButton;
        private readonly Font headerFont;
        private readonly Font titleFont;
        private readonly Font bodyFont;
        private Answer answer = Answer.None;

        public ReminderForm(int sittingMinutes, int snoozeMinutes)
        {
            this.sittingMinutes = sittingMinutes;

            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            TopMost = true;
            ShowInTaskbar = false;
            BackColor = Color.White;
            Text = "Time to stand up";
            Icon = AppIcons.Window();
            DoubleBuffered = true;

            s = Theme.DpiScale(this);
            ClientSize = new Size(S(420), S(412));

            headerFont = Theme.Semibold(9.75f);
            titleFont = Theme.Bold(21f);
            bodyFont = Theme.Regular(11.25f);

            standButton = new FlatButton
            {
                Primary = true,
                Text = "I'm standing",
                Font = Theme.Semibold(11.25f),
                Bounds = new Rectangle(S(32), S(336), S(210), S(44)),
                Radius = 8 * s,
            };
            snoozeButton = new FlatButton
            {
                Text = $"Snooze {snoozeMinutes} min",
                Font = Theme.Regular(11.25f),
                Bounds = new Rectangle(S(252), S(336), S(136), S(44)),
                Radius = 8 * s,
            };
            standButton.Click += (_, __) => { answer = Answer.Standing; Close(); };
            snoozeButton.Click += (_, __) => { answer = Answer.Snooze; Close(); };

            Controls.Add(standButton);
            Controls.Add(snoozeButton);
            AcceptButton = standButton;
            CancelButton = snoozeButton;
        }

        private int S(int value) => (int)Math.Round(value * s);
        private float F(float value) => value * s;

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ClassStyle |= 0x20000; // CS_DROPSHADOW
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.TryRoundCorners(Handle);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Activate();
            standButton.Focus();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Header: logo, app name, time
            Theme.DrawLogo(g, new RectangleF(F(32), F(28), F(24), F(24)), Theme.Accent);
            var headerRect = new Rectangle(S(64), S(28), S(324), S(24));
            TextRenderer.DrawText(g, "StandUp Reminder", headerFont, headerRect, Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, DateTime.Now.ToShortTimeString(), headerFont, headerRect, Theme.Muted,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            // Illustration panel
            var panel = new RectangleF(F(32), F(70), F(356), F(120));
            using (var path = Theme.RoundRect(panel, F(10)))
            using (var brush = new SolidBrush(Theme.AccentSoft))
            {
                g.FillPath(brush, path);
            }
            DrawStretchingFigure(g, panel.X + (panel.Width - F(96)) / 2, panel.Y + F(8));

            // Title and message
            TextRenderer.DrawText(g, "Time to stand up", titleFont,
                new Rectangle(S(32), S(204), S(356), S(42)), Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            string minutes = sittingMinutes == 1 ? "1 minute" : $"{sittingMinutes} minutes";
            string message = $"You've been sitting for {minutes}. Stand, stretch and walk around " +
                             "for a couple of minutes. Your back will thank you.";
            TextRenderer.DrawText(g, message, bodyFont,
                new Rectangle(S(32), S(252), S(356), S(76)), Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);

            // Thin border (Windows 10 has no border on borderless windows)
            using var border = new Pen(Theme.Divider);
            g.SmoothingMode = SmoothingMode.None;
            g.DrawRectangle(border, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
        }

        /// <summary>A simple person with raised arms, inside a 96×104 box.</summary>
        private void DrawStretchingFigure(Graphics g, float x, float y)
        {
            using var pen = new Pen(Theme.Accent, F(4))
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round,
            };
            PointF P(float px, float py) => new PointF(x + F(px), y + F(py));
            g.DrawEllipse(pen, x + F(39), y + F(7), F(18), F(18));
            g.DrawLine(pen, P(48, 27), P(48, 65));
            g.DrawLine(pen, P(48, 36), P(26, 10));
            g.DrawLine(pen, P(48, 36), P(70, 10));
            g.DrawLine(pen, P(48, 65), P(36, 98));
            g.DrawLine(pen, P(48, 65), P(60, 98));
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            // Closing the pop-up any other way (Alt+F4, Esc) counts as a snooze, never as standing.
            if (answer == Answer.Standing) Standing?.Invoke(this, EventArgs.Empty);
            else Snoozed?.Invoke(this, EventArgs.Empty);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                headerFont.Dispose();
                titleFont.Dispose();
                bodyFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
