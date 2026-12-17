using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace QuickTap
{
    // Animated author card. Time-based, so speed does not depend on frame rate.
    abstract class AnimCard : Control
    {
        readonly Timer timer = new Timer { Interval = 90 };
        readonly Stopwatch clock = Stopwatch.StartNew();
        float flash = -10;
        protected AnimCard()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            SetStyle(ControlStyles.StandardDoubleClick, false);   // count every click
            Cursor = Cursors.Hand;
            timer.Tick += delegate
            {
                var f = FindForm();
                if (Glitch.Animate && Visible && f != null && f.Visible && f.WindowState != FormWindowState.Minimized) Invalidate();
            };
            timer.Start();
        }
        protected float Time { get { return (float)clock.Elapsed.TotalSeconds; } }
        float Motion { get { if (Glitch.Animate) still = Time; return still; } }
        float still = 1;
        protected override void OnClick(EventArgs e) { flash = Time; base.OnClick(e); }
        protected override void Dispose(bool disposing) { if (disposing) timer.Dispose(); base.Dispose(disposing); }

        protected abstract void Scene(Graphics g, float t);

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            if (Parent != null) ButtonRenderer.DrawParentBackground(g, ClientRectangle, this);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float t = Motion;
            using (var shape = Aero.Round(new Rectangle(0, 0, Width - 1, Height - 1), Theme.S(12)))
            {
                var state = g.Save();
                g.SetClip(shape);
                Scene(g, t);
                // ring that spreads out after a click
                float age = Time - flash;
                if (age < 0.7f)
                {
                    float r = Width * age / 0.7f;
                    using (var pen = new Pen(Color.FromArgb((int)(200 * (1 - age / 0.7f)), Color.White), Theme.S(3))) g.DrawEllipse(pen, Width / 2 - r, Height / 2 - r, r * 2, r * 2);
                }
                g.Restore(state);
                using (var pen = new Pen(Color.FromArgb(90, Color.White))) g.DrawPath(pen, shape);
            }
        }

        protected static void Glow(Graphics g, float x, float y, float radius, Color color, int alpha)
        {
            if (radius < 1) return;
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(x - radius, y - radius, radius * 2, radius * 2);
                using (var b = new PathGradientBrush(path))
                {
                    b.CenterColor = Color.FromArgb(alpha, color); b.SurroundColors = new[] { Color.FromArgb(0, color) };
                    g.FillPath(b, path);
                }
            }
        }
        // Name with a light sweep running across it.
        protected void Title(Graphics g, string name, string role, float t, Color baseColor, Color light)
        {
            using (var font = Theme.Font(19, true))
            using (var small = Theme.Font(9, false))
            {
                var format = new StringFormat { Alignment = StringAlignment.Center };
                var box = new RectangleF(0, Height - Theme.S(52), Width, Theme.S(36));
                using (var b = new SolidBrush(baseColor)) g.DrawString(name, font, b, box, format);
                float sweep = (t * 0.45f % 1.6f) * Width - Width * 0.3f;
                var state = g.Save();
                g.SetClip(new RectangleF(sweep, box.Y, Theme.S(36), box.Height), CombineMode.Intersect);
                using (var b = new SolidBrush(light)) g.DrawString(name, font, b, box, format);
                g.Restore(state);
                using (var b = new SolidBrush(Color.FromArgb(170, Color.White))) g.DrawString(role, small, b, new RectangleF(0, Height - Theme.S(20), Width, Theme.S(18)), format);
            }
        }
    }

    // A slowly turning constellation around a pulsing core.
    class ClaudeCard : AnimCard
    {
        protected override void Scene(Graphics g, float t)
        {
            using (var b = new LinearGradientBrush(ClientRectangle, Color.FromArgb(18, 16, 48), Color.FromArgb(58, 30, 66), 60f)) g.FillRectangle(b, ClientRectangle);
            var rnd = new Random(5);
            for (int i = 0; i < 45; i++)
            {
                float x = rnd.Next(Width), y = rnd.Next(Height), phase = (float)rnd.NextDouble() * 6.28f;
                int a = (int)(70 + 60 * Math.Sin(t * 2 + phase));
                using (var b = new SolidBrush(Color.FromArgb(a, Color.White))) g.FillEllipse(b, x, y, 2, 2);
            }
            float cx = Width / 2f, cy = Height * 0.37f, unit = Theme.Scale;
            Glow(g, cx, cy, (46 + 6 * (float)Math.Sin(t * 1.7)) * unit, Color.FromArgb(255, 160, 110), 150);
            const int n = 16;
            var p = new PointF[n];
            for (int i = 0; i < n; i++)
            {
                float orbit = i % 3, angle = i * 6.283f / n * 3 + t * (0.55f - orbit * 0.14f) * (i % 2 == 0 ? 1 : -1);
                float rx = (44 + orbit * 40) * unit, ry = (18 + orbit * 13) * unit;
                p[i] = new PointF(cx + rx * (float)Math.Cos(angle), cy + ry * (float)Math.Sin(angle));
            }
            float reach = 70 * unit;
            for (int i = 0; i < n; i++)
                for (int j = i + 1; j < n; j++)
                {
                    float dx = p[i].X - p[j].X, dy = p[i].Y - p[j].Y, d = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (d >= reach) continue;
                    using (var pen = new Pen(Color.FromArgb((int)(150 * (1 - d / reach)), 190, 170, 255))) g.DrawLine(pen, p[i], p[j]);
                }
            for (int i = 0; i < n; i++)
            {
                Color c = i % 3 == 0 ? Color.FromArgb(255, 190, 130) : i % 3 == 1 ? Color.FromArgb(150, 210, 255) : Color.FromArgb(230, 170, 255);
                Glow(g, p[i].X, p[i].Y, 9 * unit, c, 170);
                using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, p[i].X - 2 * unit, p[i].Y - 2 * unit, 4 * unit, 4 * unit);
                // pulses travelling from the core
                float k = (t * 0.6f + i * 0.21f) % 1f;
                if (i % 2 == 0) using (var b = new SolidBrush(Color.FromArgb((int)(220 * (1 - k)), c))) g.FillEllipse(b, cx + (p[i].X - cx) * k - 2, cy + (p[i].Y - cy) * k - 2, 4, 4);
            }
            using (var b = new SolidBrush(Color.FromArgb(255, 236, 220))) { float r = (6 + (float)Math.Sin(t * 1.7)) * unit; g.FillEllipse(b, cx - r, cy - r, r * 2, r * 2); }
            Title(g, "Claude", "код і дизайн", t, Color.FromArgb(215, 200, 255), Color.White);
        }
    }

    // A firebird flapping its wings above rising embers.
    class PhoneixCard : AnimCard
    {
        protected override void Scene(Graphics g, float t)
        {
            using (var b = new LinearGradientBrush(ClientRectangle, Color.FromArgb(24, 6, 4), Color.FromArgb(110, 28, 6), 90f)) g.FillRectangle(b, ClientRectangle);
            float u = Theme.Scale, cx = Width / 2f, cy = Height * 0.34f + 5 * u * (float)Math.Sin(t * 3);
            var rnd = new Random(3);
            for (int i = 0; i < 55; i++)
            {
                float speed = 0.15f + (float)rnd.NextDouble() * 0.35f, start = (float)rnd.NextDouble(), x = rnd.Next(Width);
                float life = (start + t * speed) % 1f;
                x += 9 * u * (float)Math.Sin(t * 2 + i);
                Color c = i % 3 == 0 ? Color.Gold : i % 3 == 1 ? Color.Orange : Color.OrangeRed;
                float s = (1 - life) * 4 * u + 1;
                using (var b = new SolidBrush(Color.FromArgb((int)(220 * (1 - life)), c))) g.FillEllipse(b, x, Height * (1 - life), s, s);
            }
            Glow(g, cx, cy, (80 + 8 * (float)Math.Sin(t * 5)) * u, Color.FromArgb(255, 120, 20), 130);

            float flap = (float)Math.Sin(t * 3);
            var saved = g.Save();
            g.TranslateTransform(cx, cy); g.ScaleTransform(u, u);
            // tail: three waving flames
            for (int i = -1; i <= 1; i++)
            {
                float sway = 9 * (float)Math.Sin(t * 4 + i * 1.6f);
                Feather(g, new PointF(0, 12), new PointF(i * 14 - 8, 30), new PointF(i * 24 + sway, 56 - Math.Abs(i) * 8), new PointF(i * 6 + 6, 26), Color.FromArgb(230, 60, 5), Color.FromArgb(40, 255, 190, 40));
            }
            // wings: layers of feathers on both sides
            for (int side = -1; side <= 1; side += 2)
                for (int k = 4; k >= 0; k--)
                {
                    float spread = 98 - k * 13, lift = -26 * flap - 14 + k * 11 + 3 * (float)Math.Sin(t * 6 + k);
                    var root = new PointF(side * 4, -2 + k * 2);
                    var tip = new PointF(side * spread, lift);
                    Feather(g, root, new PointF(side * spread * 0.35f, lift - 30 + k * 3), tip, new PointF(side * spread * 0.45f, 8 + k * 4 - 8 * flap),
                        Color.FromArgb(255, 90 + k * 30, 10), Color.FromArgb(150, 255, 225, 80));
                }
            // body, head, beak, crest
            using (var body = new GraphicsPath())
            {
                body.AddBezier(0, -20, 13, -8, 11, 12, 0, 22);
                body.AddBezier(0, 22, -11, 12, -13, -8, 0, -20);
                using (var b = new SolidBrush(Color.FromArgb(255, 205, 60))) g.FillPath(b, body);
            }
            using (var b = new SolidBrush(Color.FromArgb(255, 225, 110))) g.FillEllipse(b, -7, -30, 14, 14);
            using (var b = new SolidBrush(Color.FromArgb(230, 90, 10))) g.FillPolygon(b, new[] { new PointF(5, -26), new PointF(15, -22), new PointF(5, -20) });
            using (var pen = new Pen(Color.FromArgb(255, 160, 30), 2))
                for (int i = 0; i < 3; i++) g.DrawBezier(pen, -2, -29, -6 - i * 3, -38, -10 - i * 5, -34 - i * 2, -13 - i * 6 + 3 * (float)Math.Sin(t * 5 + i), -40 + i * 5);
            using (var b = new SolidBrush(Color.FromArgb(60, 10, 0))) g.FillEllipse(b, 1, -26, 3, 3);
            g.Restore(saved);
            Title(g, "Phoneix", "відроджується з вогню", t, Color.FromArgb(255, 180, 60), Color.FromArgb(255, 250, 210));
        }

        static void Feather(Graphics g, PointF root, PointF upper, PointF tip, PointF lower, Color inner, Color outer)
        {
            using (var path = new GraphicsPath())
            {
                path.AddBezier(root, upper, upper, tip);
                path.AddBezier(tip, lower, lower, root);
                if (Math.Abs(tip.X - root.X) + Math.Abs(tip.Y - root.Y) < 2) return;
                using (var b = new LinearGradientBrush(root, tip, inner, outer)) g.FillPath(b, path);
                using (var pen = new Pen(Color.FromArgb(90, 255, 230, 120))) g.DrawPath(pen, path);
            }
        }
    }
}
