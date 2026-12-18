using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace StandUpReminder
{
    /// <summary>A rounded, flat button. Primary = filled with the accent colour.</summary>
    internal sealed class FlatButton : Button
    {
        private bool hover;
        private bool selected;

        public bool Primary { get; set; }
        /// <summary>Background behind the rounded corners.</summary>
        public Color Surface { get; set; } = Color.White;
        public float Radius { get; set; } = 8;

        /// <summary>Shows the button as chosen (used for the preset pills).</summary>
        public bool Selected
        {
            get => selected;
            set { selected = value; AccessibleDescription = value ? "Selected" : null; Invalidate(); }
        }

        public FlatButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            UseVisualStyleBackColor = false;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Surface);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            bool filled = Primary || selected;
            Color fill = filled ? (hover ? Theme.AccentHover : Theme.Accent) : (hover ? Theme.HoverFill : Color.White);
            Color text = filled ? Color.White : Theme.Text;

            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = Theme.RoundRect(r, Radius))
            {
                using (var brush = new SolidBrush(fill)) g.FillPath(brush, path);
                if (!filled)
                {
                    using var pen = new Pen(Theme.Border, 1f);
                    g.DrawPath(pen, path);
                }
            }

            if (Focused && ShowFocusCues)
            {
                var fr = RectangleF.Inflate(r, -2.5f, -2.5f);
                using var path = Theme.RoundRect(fr, Math.Max(1, Radius - 2));
                using var pen = new Pen(filled ? Color.White : Theme.Accent, 2f);
                g.DrawPath(pen, path);
            }

            TextRenderer.DrawText(g, Text, Font, ClientRectangle, text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }

    /// <summary>An on/off switch. It is a CheckBox underneath, so keyboard and screen readers work.</summary>
    internal sealed class ToggleSwitch : CheckBox
    {
        public Color Surface { get; set; } = Color.White;

        public ToggleSwitch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            AutoSize = false;
            Cursor = Cursors.Hand;
        }

        protected override void OnCheckedChanged(EventArgs e) { Invalidate(); base.OnCheckedChanged(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Surface);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var track = new RectangleF(1, 1, Width - 3, Height - 3);
            using (var path = Theme.RoundRect(track, track.Height / 2))
            using (var brush = new SolidBrush(Checked ? Theme.Accent : Theme.OffTrack))
            {
                g.FillPath(brush, path);
            }

            float pad = track.Height * 0.17f;
            float d = track.Height - pad * 2;
            float x = Checked ? track.Right - pad - d : track.X + pad;
            using (var knob = new SolidBrush(Color.White))
            {
                g.FillEllipse(knob, x, track.Y + pad, d, d);
            }

            if (Focused && ShowFocusCues)
            {
                using var path = Theme.RoundRect(RectangleF.Inflate(track, -0.5f, -0.5f), track.Height / 2);
                using var pen = new Pen(Theme.Text, 1.5f) { DashStyle = DashStyle.Dot };
                g.DrawPath(pen, path);
            }
        }
    }
}
