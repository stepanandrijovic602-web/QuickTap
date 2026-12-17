using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace QuickTap
{
    static class Glitch
    {
        public static readonly Color Cyan = Color.FromArgb(0, 255, 234), Pink = Color.FromArgb(255, 0, 153);
        static readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        public static bool Animate = true;
        static double frozen;
        public static double Time { get { if (Animate) frozen = clock.Elapsed.TotalSeconds; return frozen; } }
        // Scanlines plus a few displaced colour bars that move with each frame.
        public static void Paint(Graphics g, Rectangle r)
        {
            g.Clear(Theme.Back);
            using (var line = new Pen(Color.FromArgb(22, 22, 34)))
                for (int y = r.Top; y < r.Bottom; y += 4) g.DrawLine(line, r.Left, y, r.Right, y);
            double t = Time;
            var rnd = new Random(1);
            for (int i = 0; i < 6; i++)
            {
                int y = rnd.Next(Math.Max(1, r.Height)), h = rnd.Next(2, Theme.S(9)), x = rnd.Next(Math.Max(1, r.Width)), w = rnd.Next(Theme.S(30), Theme.S(180));
                // glide sideways, with a brief twitch now and then
                x = (int)((x + t * Theme.S(12 + i * 7) * (i % 2 == 0 ? 1 : -1)) % r.Width);
                if (x < 0) x += r.Width;
                if ((t + i * 0.37) % 2.3 < 0.08) x += Theme.S(14);
                using (var b = new SolidBrush(Color.FromArgb(70, i % 2 == 0 ? Cyan : Pink))) g.FillRectangle(b, x - w / 2, y, w, h);
            }
        }
        // Text split into cyan and pink ghosts.
        public static void Text(Graphics g, string text, Font font, Rectangle r, Color color, TextFormatFlags flags)
        {
            var a = r; a.Offset(-2, 0); var b = r; b.Offset(2, 1);
            TextRenderer.DrawText(g, text, font, a, Cyan, flags);
            TextRenderer.DrawText(g, text, font, b, Pink, flags);
            TextRenderer.DrawText(g, text, font, r, color, flags);
        }
    }

    // Short particle show on top of the main window.
    class Party : Form
    {
        const double Duration = 3.2;
        class Bit { public float X, Y, Vx, Vy, Spin, Sway; public Color Color; public int Size; }
        readonly List<Bit> bits = new List<Bit>();
        readonly Timer timer = new Timer { Interval = 45 };
        readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        readonly string message;
        readonly bool fire;
        public static Party Current;   // only one show at a time

        public Party(Form owner, bool fire, string text)
        {
            if (Current != null) Current.Close();
            Current = this;
            this.fire = fire; message = text; Owner = owner; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual;
            Bounds = owner.RectangleToScreen(owner.ClientRectangle);
            BackColor = TransparencyKey = Color.FromArgb(1, 2, 3); DoubleBuffered = true;
            var rnd = new Random();
            Color[] colors = fire ? new[] { Color.Red, Color.OrangeRed, Color.DarkOrange, Color.Gold }
                : Theme.Style == Theme.Matrix ? new[] { Color.Lime, Color.LimeGreen, Color.PaleGreen }
                : Theme.Style == Theme.Sakura ? new[] { Color.HotPink, Color.LightPink, Color.DeepPink }
                : Theme.Style == Theme.Space ? new[] { Color.White, Color.LightSkyBlue, Color.Plum, Color.Gold }
                : new[] { Color.DeepSkyBlue, Color.HotPink, Color.Gold, Color.LimeGreen, Color.MediumPurple };
            for (int i = 0; i < 90; i++)
                bits.Add(new Bit
                {
                    X = rnd.Next(Math.Max(1, Width)), Y = fire ? Height + rnd.Next(Height / 3) : -rnd.Next(Height / 3),
                    Vx = rnd.Next(-30, 30), Vy = (fire ? -1 : 1) * Height * (float)(0.45 + rnd.NextDouble() * 0.6),
                    Spin = rnd.Next(-240, 240), Sway = (float)(rnd.NextDouble() * 6.28),
                    Color = colors[rnd.Next(colors.Length)], Size = rnd.Next(Theme.S(8), Theme.S(18))
                });
            EventHandler follow = delegate { if (owner.WindowState != FormWindowState.Minimized) Bounds = owner.RectangleToScreen(owner.ClientRectangle); };
            owner.LocationChanged += follow; owner.SizeChanged += follow;
            timer.Tick += delegate { if (clock.Elapsed.TotalSeconds > Duration) Close(); else Invalidate(); };
            Click += delegate { Close(); };
            FormClosed += delegate
            {
                owner.LocationChanged -= follow; owner.SizeChanged -= follow;
                timer.Dispose(); if (Current == this) Current = null; Dispose();
            };
            timer.Start();
        }
        // clicks pass through the show to the window below
        protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x20; return p; } }
        protected override bool ShowWithoutActivation { get { return true; } }

        static PointF[] Star(float r)
        {
            var p = new PointF[10];
            for (int i = 0; i < 10; i++)
            {
                double a = -Math.PI / 2 + i * Math.PI / 5; float d = i % 2 == 0 ? r : r * 0.45f;
                p[i] = new PointF((float)Math.Cos(a) * d, (float)Math.Sin(a) * d);
            }
            return p;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            // no smoothing: blended edges would pick up the transparency key colour
            var g = e.Graphics;
            float t = (float)clock.Elapsed.TotalSeconds;
            int n = 0;
            foreach (var b in bits)
            {
                float x = b.X + b.Vx * t + (float)Math.Sin(t * 4 + b.Sway) * Theme.S(10), y = b.Y + b.Vy * t, s = b.Size;
                var state = g.Save();
                g.TranslateTransform(x, y);
                using (var brush = new SolidBrush(b.Color))
                {
                    if (fire)
                    {
                        g.FillPolygon(brush, new[] { new PointF(0, -s), new PointF(s * 0.55f, 0), new PointF(s * 0.35f, s * 0.55f), new PointF(-s * 0.35f, s * 0.55f), new PointF(-s * 0.55f, 0) });
                        g.FillEllipse(Brushes.Gold, -s * 0.2f, 0, s * 0.4f, s * 0.45f);
                    }
                    else if (Theme.Style == Theme.Matrix) using (var f = new Font("Consolas", s * 0.8f, FontStyle.Bold, GraphicsUnit.Pixel)) g.DrawString(((char)('0' + (n + (int)(t * 8)) % 43)).ToString(), f, brush, 0, 0);
                    else
                    {
                        g.RotateTransform(b.Spin * t);
                        if (Theme.Style == Theme.Sakura) { g.FillEllipse(brush, -s / 2, -s / 4, s, s / 2); g.FillEllipse(brush, -s / 4, -s / 2, s / 2, s); }
                        else if (n % 3 == 0 || Theme.Style == Theme.Space) g.FillPolygon(brush, Star(s * 0.6f));
                        else g.FillRectangle(brush, -s / 2, -s / 5, s, s * 2 / 5);
                    }
                }
                g.Restore(state); n++;
            }
            Banner(g, t);
        }

        void Banner(Graphics g, float t)
        {
            using (var font = Theme.Font(14, true))
            using (var small = Theme.Font(9, true))
            {
                var size = TextRenderer.MeasureText(message, font);
                int w = Math.Min(Width - 8, Math.Max(Theme.S(240), size.Width + Theme.S(40))), h = Theme.S(78);
                // the banner slides up into place
                float k = Math.Min(1, t * 3);
                var box = new Rectangle((Width - w) / 2, (int)(Height * 0.70f + (1 - k) * Theme.S(90)), w, h);
                Color a = fire ? Color.FromArgb(150, 30, 5) : Color.FromArgb(48, 24, 100), b = fire ? Color.FromArgb(40, 8, 4) : Color.FromArgb(14, 10, 36);
                using (var path = Aero.Round(box, Theme.S(16)))
                {
                    using (var brush = new System.Drawing.Drawing2D.LinearGradientBrush(box, a, b, 90f)) g.FillPath(brush, path);
                    using (var pen = new Pen(fire ? Color.Gold : Color.Plum, Theme.S(3))) g.DrawPath(pen, path);
                }
                var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis;
                TextRenderer.DrawText(g, "★  СЕКРЕТ ЗНАЙДЕНО  ★", small, new Rectangle(box.X, box.Y + Theme.S(8), w, Theme.S(22)), fire ? Color.Gold : Color.Plum, flags);
                TextRenderer.DrawText(g, message, font, new Rectangle(box.X + 6, box.Y + Theme.S(32), w - 12, Theme.S(38)), Color.White, flags);
            }
        }
    }
}

namespace QuickTap
{
    // Secret phoenix style: dark embers with fire rising from the bottom.
    static class Flame
    {
        public static void Paint(Graphics g, Rectangle r)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            using (var b = new System.Drawing.Drawing2D.LinearGradientBrush(r, Theme.Back, Color.FromArgb(105, 28, 6), 90f)) g.FillRectangle(b, r);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var rnd = new Random(11);
            for (int i = 0; i < 14; i++)
            {
                int w = rnd.Next(Theme.S(30), Theme.S(70)), h = rnd.Next(Theme.S(14), Theme.S(44));
                int x = rnd.Next(r.Width) - w / 2, y = r.Bottom + Theme.S(5);
                h = (int)(h * (1 + 0.22 * Math.Sin(Glitch.Time * 4 + i * 1.3)));
                using (var b = new SolidBrush(Color.FromArgb(75, i % 2 == 0 ? Color.OrangeRed : Color.Orange)))
                    g.FillPolygon(b, new[] { new Point(x, y), new Point(x + w / 3, y - h / 2), new Point(x + w / 2, y - h), new Point(x + w * 3 / 4, y - h / 3), new Point(x + w, y) });
            }
            for (int i = 0; i < 40; i++)
            {
                int x = rnd.Next(r.Width), y0 = rnd.Next(r.Height), s = rnd.Next(2, 5);
                float y = (float)(((y0 - Glitch.Time * Theme.S(18 + i % 5 * 7)) % r.Height + r.Height) % r.Height);
                x += (int)(Math.Sin(Glitch.Time * 2 + i) * Theme.S(5));
                using (var b = new SolidBrush(Color.FromArgb(150, i % 3 == 0 ? Color.Gold : Color.OrangeRed))) g.FillEllipse(b, x, y, s, s);
            }
        }
    }
}
