using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace StandUpReminder
{
    internal static class Theme
    {
        public static readonly Color Accent = Color.FromArgb(0x0F, 0x76, 0x6E);
        public static readonly Color AccentHover = Color.FromArgb(0x11, 0x5E, 0x59);
        public static readonly Color AccentSoft = Color.FromArgb(0xEC, 0xF5, 0xF3);
        public static readonly Color Text = Color.FromArgb(0x1B, 0x1F, 0x23);
        public static readonly Color Muted = Color.FromArgb(0x4B, 0x55, 0x63);
        public static readonly Color Border = Color.FromArgb(0xD1, 0xD5, 0xDB);
        public static readonly Color Divider = Color.FromArgb(0xE5, 0xE7, 0xEB);
        public static readonly Color Window = Color.FromArgb(0xF3, 0xF4, 0xF6);
        public static readonly Color HoverFill = Color.FromArgb(0xF3, 0xF4, 0xF6);
        public static readonly Color OffTrack = Color.FromArgb(0x6B, 0x72, 0x80);

        public static Font Regular(float pt) => new Font("Segoe UI", pt, FontStyle.Regular);
        public static Font Bold(float pt) => new Font("Segoe UI", pt, FontStyle.Bold);
        public static Font Semibold(float pt) => new Font("Segoe UI Semibold", pt, FontStyle.Regular);

        public static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            var path = new GraphicsPath();
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            if (d <= 0.5f)
            {
                path.AddRectangle(r);
                return path;
            }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        /// <summary>Draws the app's logo: a rounded square with an up arrow.</summary>
        public static void DrawLogo(Graphics g, RectangleF r, Color background)
        {
            using (var path = RoundRect(r, r.Width * 0.24f))
            using (var brush = new SolidBrush(background))
            {
                g.FillPath(brush, path);
            }
            using var pen = new Pen(Color.White, Math.Max(1.5f, r.Width * 0.11f))
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round,
            };
            float cx = r.X + r.Width / 2;
            g.DrawLine(pen, cx, r.Y + r.Height * 0.76f, cx, r.Y + r.Height * 0.27f);
            g.DrawLines(pen, new[]
            {
                new PointF(r.X + r.Width * 0.29f, r.Y + r.Height * 0.48f),
                new PointF(cx, r.Y + r.Height * 0.27f),
                new PointF(r.X + r.Width * 0.71f, r.Y + r.Height * 0.48f),
            });
        }

        /// <summary>Scale factor for the screen's DPI (1.0 at 100%).</summary>
        public static float DpiScale(Control c)
        {
            using var g = c.CreateGraphics();
            return g.DpiX / 96f;
        }
    }

    internal static class AppIcons
    {
        private static Icon Load(string name, Size size)
        {
            using Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
            return s == null ? SystemIcons.Application : new Icon(s, size);
        }

        public static Icon Tray() => Load("app.ico", SystemInformation.SmallIconSize);
        public static Icon TrayPaused() => Load("app-paused.ico", SystemInformation.SmallIconSize);
        public static Icon Window() => Load("app.ico", SystemInformation.IconSize);
    }
}
