using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace QuickTap
{
    static class Aero
    {
        static Color Top { get { return Theme.Dark ? Color.FromArgb(24, 58, 92) : Color.FromArgb(166, 210, 245); } }
        static Color Bottom { get { return Theme.Dark ? Color.FromArgb(18, 24, 34) : Color.FromArgb(232, 248, 240); } }
        public static Color At(float t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return Color.FromArgb((int)(Top.R + (Bottom.R - Top.R) * t), (int)(Top.G + (Bottom.G - Top.G) * t), (int)(Top.B + (Bottom.B - Top.B) * t));
        }
        // Sky gradient with diagonal glass reflections.
        public static void Paint(Graphics g, Rectangle r)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            using (var b = new LinearGradientBrush(r, Top, Bottom, 90f)) g.FillRectangle(b, r);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var glare = new SolidBrush(Color.FromArgb(Theme.Dark ? 16 : 55, Color.White)))
            {
                int w = r.Width, h = r.Height;
                g.FillPolygon(glare, new[] { new Point(w / 5, 0), new Point(w / 2, 0), new Point(0, h / 2), new Point(0, h / 5) });
                g.FillPolygon(glare, new[] { new Point(w * 3 / 4, 0), new Point(w * 7 / 8, 0), new Point(0, h * 7 / 8), new Point(0, h * 3 / 4) });
            }
        }
        public static GraphicsPath Round(Rectangle r, int radius)
        {
            var p = new GraphicsPath(); int d = radius * 2;
            p.AddArc(r.Left, r.Top, d, d, 180, 90); p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure(); return p;
        }
    }

    // Glossy Aero button; the base colour is taken from BackColor.
    class GlassButton : Button
    {
        bool hover, pressed;
        protected override void OnClick(EventArgs e) { Sounds.Play(Sounds.Kind.Click); base.OnClick(e); }
        public GlassButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { pressed = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
        // Flat square button with the colours of the standard Windows 10 one.
        void PaintSystem(Graphics g, string tag)
        {
            g.SmoothingMode = SmoothingMode.None;
            bool dark = Theme.Dark, tab = tag == "tab" || tag == "tabOn", solid = tag == "accent" || tag == "danger";
            Color fill = BackColor, border = dark ? Color.FromArgb(120, 120, 120) : Color.FromArgb(173, 173, 173);
            if (tab) { fill = Theme.Back; if (hover) fill = Theme.Button; }
            else if (solid) { border = fill; if (hover) border = dark ? Color.White : Color.Black; if (pressed) fill = ControlPaint.Dark(fill, 0.05f); }
            else if (pressed) { fill = dark ? Color.FromArgb(102, 102, 102) : Color.FromArgb(204, 228, 247); border = Color.FromArgb(0, 84, 153); }
            else if (hover) { fill = dark ? Color.FromArgb(69, 69, 69) : Color.FromArgb(229, 241, 251); border = Theme.Accent; }
            using (var b = new SolidBrush(fill)) g.FillRectangle(b, ClientRectangle);
            if (!tab) using (var pen = new Pen(border)) g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            if (tag == "tabOn") using (var b = new SolidBrush(Theme.Accent)) g.FillRectangle(b, 4, Height - Theme.S(3), Width - 8, Theme.S(3));
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, ForeColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
        void Caption(Graphics g, Font font, Color color, Rectangle r)
        {
            TextRenderer.DrawText(g, Text, font, r, color, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
        // Windows 11 and Roblox: rounded flat buttons.
        void PaintRounded(Graphics g, string tag)
        {
            bool win11 = Theme.Shape == Theme.Win11, dark = Theme.Dark;
            bool tab = tag == "tab" || tag == "tabOn", solid = tag == "accent" || tag == "danger";
            Color fill = BackColor;
            if (hover) fill = dark ? ControlPaint.Light(fill, 0.25f) : ControlPaint.Dark(fill, 0.02f);
            if (pressed) fill = ControlPaint.Dark(fill, 0.08f);
            using (var path = Aero.Round(new Rectangle(0, 0, Width - 1, Height - 1), Theme.S(win11 ? 5 : 9)))
            {
                if (!tab || hover) using (var b = new SolidBrush(tab ? Theme.Button : fill)) g.FillPath(b, path);
                if (win11 && !tab && !solid) using (var pen = new Pen(dark ? Color.FromArgb(62, 62, 62) : Color.FromArgb(214, 214, 214))) g.DrawPath(pen, path);
            }
            if (tag == "tabOn")
            {
                int w = win11 ? Theme.S(20) : Width - Theme.S(16);
                using (var b = new SolidBrush(Theme.Accent)) g.FillRectangle(b, (Width - w) / 2, Height - Theme.S(4), w, Theme.S(3));
            }
            Caption(g, Font, ForeColor, ClientRectangle);
        }
        // Blocky bevelled stone buttons.
        void PaintBlock(Graphics g, string tag)
        {
            g.SmoothingMode = SmoothingMode.None;
            Color fill = tag == "accent" || tag == "danger" ? BackColor : Theme.Button;
            if (hover) fill = ControlPaint.Light(fill, 0.3f);
            bool sunk = pressed || tag == "tabOn";
            int e = Math.Max(2, Theme.S(3));
            using (var b = new SolidBrush(Color.Black)) g.FillRectangle(b, ClientRectangle);
            var r = new Rectangle(2, 2, Width - 4, Height - 4);
            using (var b = new SolidBrush(sunk ? ControlPaint.Dark(fill, 0.1f) : fill)) g.FillRectangle(b, r);
            using (var hi = new SolidBrush(Color.FromArgb(sunk ? 0 : 90, Color.White))) { g.FillRectangle(hi, r.X, r.Y, r.Width, e); g.FillRectangle(hi, r.X, r.Y, e, r.Height); }
            using (var lo = new SolidBrush(Color.FromArgb(110, Color.Black))) { g.FillRectangle(lo, r.X, r.Bottom - e, r.Width, e); g.FillRectangle(lo, r.Right - e, r.Y, e, r.Height); }
            using (var font = new Font(Text.Length > 2 ? "Consolas" : Font.FontFamily.Name, Font.Size, FontStyle.Bold))
            {
                var shadow = ClientRectangle; shadow.Offset(Theme.S(2), Theme.S(2));
                Caption(g, font, Color.FromArgb(40, 40, 40), shadow);
                Caption(g, font, ForeColor, ClientRectangle);
            }
        }
        // Cut-corner neon buttons with split-colour text.
        void PaintCyber(Graphics g, string tag)
        {
            g.SmoothingMode = SmoothingMode.None;
            bool solid = tag == "accent" || tag == "danger", on = hover || tag == "tabOn";
            int c = Theme.S(8), w = Width - 1, h = Height - 1;
            var shape = new[] { new Point(c, 0), new Point(w, 0), new Point(w, h - c), new Point(w - c, h), new Point(0, h), new Point(0, c) };
            using (var b = new SolidBrush(solid ? BackColor : Theme.Button)) g.FillPolygon(b, shape);
            using (var pen = new Pen(on ? Glitch.Pink : Glitch.Cyan, on ? 2 : 1)) g.DrawPolygon(pen, shape);
            var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
            using (var font = new Font(Text.Length > 2 ? "Consolas" : Font.FontFamily.Name, Font.Size, FontStyle.Bold))
                if (hover || solid || tag == "tabOn") Glitch.Text(g, Text, font, ClientRectangle, Color.White, flags);
                else Caption(g, font, Color.White, ClientRectangle);
        }
        // Wing-shaped buttons with a fire gradient.
        void PaintPhoenix(Graphics g, string tag)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool solid = tag == "accent" || tag == "danger", on = hover || tag == "tabOn";
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            int big = Math.Min(Theme.S(14), Math.Min(Width, Height) / 2 - 1), small = Theme.S(3);
            using (var path = new GraphicsPath())
            {
                path.AddArc(r.X, r.Y, big * 2, big * 2, 180, 90);
                path.AddArc(r.Right - small * 2, r.Y, small * 2, small * 2, 270, 90);
                path.AddArc(r.Right - big * 2, r.Bottom - big * 2, big * 2, big * 2, 0, 90);
                path.AddArc(r.X, r.Bottom - small * 2, small * 2, small * 2, 90, 90);
                path.CloseFigure();
                Color top = tag == "danger" ? Color.FromArgb(200, 20, 20) : solid || on ? Color.FromArgb(255, 170, 30) : Color.FromArgb(92, 38, 14);
                Color bottom = tag == "danger" ? Color.FromArgb(110, 0, 0) : solid || on ? Color.FromArgb(205, 40, 5) : Color.FromArgb(52, 18, 8);
                if (pressed) { var t = top; top = bottom; bottom = t; }
                using (var b = new LinearGradientBrush(ClientRectangle, top, bottom, 90f)) g.FillPath(b, path);
                using (var pen = new Pen(on || solid ? Color.FromArgb(255, 215, 90) : Color.FromArgb(175, 85, 30))) g.DrawPath(pen, path);
            }
            Caption(g, Font, Color.White, ClientRectangle);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            ButtonRenderer.DrawParentBackground(g, ClientRectangle, this);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            string tag = Tag as string;
            if (Theme.Style == Theme.XP) { Luna.Button(g, this, tag, hover, pressed); return; }
            if (Theme.Hidden) { Secret.PaintButton(g, this, tag, hover, pressed); return; }
            if (Theme.Shape == Theme.Win10) { PaintSystem(g, tag); return; }
            if (Theme.Shape == Theme.Blocks) { PaintBlock(g, tag); return; }
            if (Theme.Shape == Theme.Cyber) { PaintCyber(g, tag); return; }
            if (Theme.Shape == Theme.Phoenix) { PaintPhoenix(g, tag); return; }
            if (Theme.Shape != Theme.Win7) { PaintRounded(g, tag); return; }
            bool idleTab = tag == "tab" && !hover;
            Color c = BackColor;
            if (hover) c = ControlPaint.Light(c, 0.35f);
            if (pressed) c = ControlPaint.Dark(c, 0.05f);
            using (var path = Aero.Round(r, Theme.S(6)))
            {
                int alpha = idleTab ? 60 : 215;
                using (var b = new SolidBrush(Color.FromArgb(alpha, c))) g.FillPath(b, path);
                var top = new Rectangle(1, 1, Width - 3, Math.Max(2, Height / 2));
                using (var shine = Aero.Round(top, Theme.S(5)))
                using (var b = new LinearGradientBrush(new Rectangle(0, 0, Width, top.Height + 2), Color.FromArgb(Theme.Dark ? 70 : 170, Color.White), Color.FromArgb(Theme.Dark ? 15 : 50, Color.White), 90f))
                    g.FillPath(b, shine);
                using (var pen = new Pen(Color.FromArgb(idleTab ? 60 : 130, Theme.Dark ? Color.White : Color.FromArgb(30, 80, 130)))) g.DrawPath(pen, path);
            }
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, ForeColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    class GlassPanel : Panel
    {
        public GlassPanel() { SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer, true); }
    }
}
