using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace QuickTap
{
    // Palette-driven styles: ids 7-10 are hidden, ids 11-16 are always available.
    static class Secret
    {
        public static readonly string[] Names = { "Матриця", "Космос", "Сакура", "Windows 95", "Windows XP", "Океан", "Ліс", "Захід сонця", "Чорний", "Лаванда" };
        static readonly int[] Accent = { 0x008F2A, 0x6C4CF0, 0xD6457C, 0x000080, 0x2F8A2F, 0x007F93, 0x3E8E41, 0xD9532C, 0x555555, 0x7B5CD6 };
        static readonly int[] Back = { 0x020A02, 0x070A1C, 0xFFE9F1, 0xC0C0C0, 0xECE9D8, 0x06283D, 0x14251A, 0x2A1436, 0x000000, 0xF1ECFC };
        static readonly int[] Field = { 0x061806, 0x151A36, 0xFFFFFF, 0xFFFFFF, 0xFFFFFF, 0x0B3954, 0x1E3526, 0x3D1F4A, 0x101010, 0xFFFFFF };
        static readonly int[] Button = { 0x0B2A0B, 0x232A55, 0xFFD3E2, 0xC0C0C0, 0xF7F6EF, 0x11506F, 0x2C4A35, 0x5A2A5E, 0x1C1C1C, 0xE2D8FA };
        static readonly int[] Muted = { 0x49B85C, 0xA9B2E8, 0x8C4460, 0x303030, 0x3F3F36, 0x9FD3E6, 0xA9CDB0, 0xF0B7C4, 0x9A9A9A, 0x5E5282 };
        static Color C(int rgb) { return Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255); }
        static int I { get { return Theme.Style - Theme.Matrix; } }
        public static Color AccentColor { get { return C(Accent[I]); } }
        public static Color BackColor { get { return C(Back[I]); } }
        public static Color FieldColor { get { return C(Field[I]); } }
        public static Color ButtonColor { get { return C(Button[I]); } }
        public static Color MutedColor { get { return C(Muted[I]); } }
        public static Color HighlightColor { get { return Theme.Style == Theme.Matrix ? C(0x39FF6A) : Theme.Style == Theme.Space ? C(0xB9A6FF) : Theme.Style == Theme.XP ? C(0x0A5AD6) : Theme.Style == Theme.Ocean ? C(0x4FE0F0) : Theme.Style == Theme.Forest ? C(0x8FE08A) : Theme.Style == Theme.Sunset ? C(0xFFB35C) : Theme.Style == Theme.Black ? Color.White : AccentColor; } }

        public static void Paint(Graphics g, Rectangle r)
        {
            g.Clear(BackColor);
            if (r.Width <= 0 || r.Height <= 0) return;
            double t = Glitch.Time;
            var rnd = new Random(21);
            if (Theme.Style >= Theme.XP) { Scenery(g, r, t); return; }
            if (Theme.Style == Theme.Matrix)
            {
                int cell = Theme.S(16);
                using (var font = new Font("Consolas", 9))
                    for (int x = 0; x < r.Width; x += cell)
                    {
                        int rows = r.Height / cell + 12;
                        double head = (rnd.Next(rows) + t * (5 + rnd.Next(8))) % rows;
                        int top = (int)head;
                        float shift = (float)(head - top) * cell;
                        for (int k = 0; k < 9; k++)
                        {
                            string ch = ((char)('0' + new Random(x * 31 + (top - k) * 7).Next(43))).ToString();
                            using (var b = new SolidBrush(Color.FromArgb(k == 0 ? 130 : 80 - k * 8, 60, 255, 100))) g.DrawString(ch, font, b, x, (top - k) * cell + shift);
                        }
                    }
            }
            else if (Theme.Style == Theme.Space)
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var b = new SolidBrush(Color.FromArgb(40, 150, 80, 220))) g.FillEllipse(b, -r.Width / 3, r.Height / 2, r.Width, r.Height / 2);
                using (var b = new SolidBrush(Color.FromArgb(30, 40, 150, 230))) g.FillEllipse(b, r.Width / 3, -r.Height / 6, r.Width, r.Height / 2);
                for (int i = 0; i < 110; i++)
                {
                    int x = rnd.Next(r.Width), y = rnd.Next(r.Height), s = rnd.Next(1, 4);
                    int alpha = (int)(150 + 90 * Math.Sin(t * (1 + i % 5 * 0.4) + i));
                    float drift = (float)((x + t * s * 3) % r.Width);
                    using (var b = new SolidBrush(Color.FromArgb(alpha, Color.White))) g.FillEllipse(b, drift, y, s, s);
                }
            }
            else if (Theme.Style == Theme.Sakura)
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                for (int i = 0; i < 28; i++)
                {
                    int x = rnd.Next(r.Width), y0 = rnd.Next(r.Height), s = rnd.Next(Theme.S(7), Theme.S(15));
                    float y = (float)((y0 + t * Theme.S(16 + i % 6 * 5)) % (r.Height + s * 2)) - s;
                    var state = g.Save();
                    g.TranslateTransform(x + (float)Math.Sin(t * 1.3 + i) * Theme.S(12), y); g.RotateTransform((float)(rnd.Next(360) + t * (30 + i % 4 * 15)));
                    using (var b = new SolidBrush(Color.FromArgb(150, 250, 130, 170))) g.FillEllipse(b, -s / 2, -s / 4, s, s / 2 + 1);
                    g.Restore(state);
                }
            }
        }

        static void Scenery(Graphics g, Rectangle r, double t)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var rnd = new Random(4);
            if (Theme.Style == Theme.Ocean)
            {
                for (int layer = 0; layer < 3; layer++)
                {
                    var points = new System.Collections.Generic.List<PointF> { new PointF(0, r.Height) };
                    for (int x = 0; x <= r.Width + 8; x += 8)
                        points.Add(new PointF(x, r.Height - Theme.S(52 - layer * 14) + (float)Math.Sin(x / (double)Theme.S(34) + t * (1.2 + layer * 0.5) + layer * 2) * Theme.S(8)));
                    points.Add(new PointF(r.Width + 8, r.Height));
                    using (var b = new SolidBrush(Color.FromArgb(60 + layer * 25, 40, 170, 200))) g.FillPolygon(b, points.ToArray());
                }
            }
            else if (Theme.Style == Theme.Forest)
            {
                for (int i = 0; i < 26; i++)
                {
                    int x = rnd.Next(r.Width), h = rnd.Next(Theme.S(30), Theme.S(75)), w = h / 2;
                    using (var b = new SolidBrush(Color.FromArgb(110, 40, 110 + rnd.Next(60), 60)))
                        g.FillPolygon(b, new[] { new Point(x - w / 2, r.Bottom), new Point(x, r.Bottom - h), new Point(x + w / 2, r.Bottom) });
                }
            }
            else if (Theme.Style == Theme.Sunset)
            {
                using (var b = new LinearGradientBrush(r, BackColor, C(0x8A2E3B), 90f)) g.FillRectangle(b, r);
                int s = Theme.S(150);
                using (var b = new SolidBrush(Color.FromArgb(90, 255, 170, 70))) g.FillEllipse(b, r.Width / 2 - s / 2, r.Height - s / 2, s, s);
                using (var b = new SolidBrush(C(0x8A2E3B)))
                    for (int i = 0; i < 6; i++) g.FillRectangle(b, 0, r.Height - Theme.S(8 + i * 11), r.Width, Theme.S(1 + (5 - i) / 2));
            }
            else if (Theme.Style == Theme.Lavender)
            {
                for (int i = 0; i < 16; i++)
                {
                    int s = rnd.Next(Theme.S(30), Theme.S(110));
                    using (var b = new SolidBrush(Color.FromArgb(28, 123, 92, 214))) g.FillEllipse(b, rnd.Next(r.Width) - s / 2, rnd.Next(r.Height) - s / 2, s, s);
                }
            }
        }

        public static void PaintButton(Graphics g, Button button, string tag, bool hover, bool pressed)
        {
            var r = new Rectangle(0, 0, button.Width - 1, button.Height - 1);
            bool solid = tag == "accent" || tag == "danger", on = tag == "tabOn";
            Color fill = solid ? button.BackColor : ButtonColor;
            if (Theme.Style == Theme.Retro)
            {
                g.SmoothingMode = SmoothingMode.None;
                bool sunk = pressed || on;
                using (var b = new SolidBrush(hover && !solid ? Color.FromArgb(212, 212, 212) : fill)) g.FillRectangle(b, r);
                Color light = sunk ? Color.Black : Color.White, shade = sunk ? Color.White : Color.Black;
                using (var p = new Pen(light, 2)) { g.DrawLine(p, 1, 1, r.Right - 1, 1); g.DrawLine(p, 1, 1, 1, r.Bottom - 1); }
                using (var p = new Pen(shade, 2)) { g.DrawLine(p, 0, r.Bottom, r.Right, r.Bottom); g.DrawLine(p, r.Right, 0, r.Right, r.Bottom); }
            }
            else
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int[] radii = { 2, 13, 10, 0, 4, 14, 6, 10, 1, 16 };
                int radius = Math.Max(1, Theme.S(radii[I]));
                using (var path = Aero.Round(r, Math.Min(radius, r.Height / 2 - 1)))
                {
                    if (hover) fill = ControlPaint.Light(fill, 0.25f);
                    using (var b = new SolidBrush(fill)) g.FillPath(b, path);
                    using (var p = new Pen(on || hover ? HighlightColor : Color.FromArgb(90, HighlightColor), on ? 2 : 1)) g.DrawPath(p, path);
                }
            }
            TextRenderer.DrawText(g, button.Text, button.Font, button.ClientRectangle, button.ForeColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }
}
