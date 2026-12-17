using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace QuickTap
{
    // Themed number box with up / down buttons (replaces NumericUpDown).
    class FlatNumber : Control
    {
        readonly TextBox box = new TextBox { BorderStyle = BorderStyle.None };
        readonly Timer repeat = new Timer();
        int min, max = 100, value, hover = -1, down = -1;
        bool writing;
        public event EventHandler ValueChanged;

        public FlatNumber(int minimum, int maximum, int start)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            min = minimum; max = maximum; value = Clamp(start);
            Controls.Add(box); Write();
            box.TextChanged += delegate
            {
                int v;
                if (!writing && int.TryParse(box.Text, out v)) Set(v, false);
            };
            box.KeyPress += delegate(object s, KeyPressEventArgs e) { if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true; };
            box.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Up) { Set(value + 1, true); e.Handled = true; }
                if (e.KeyCode == Keys.Down) { Set(value - 1, true); e.Handled = true; }
            };
            box.MouseWheel += delegate(object s, MouseEventArgs e) { Set(value + Math.Sign(e.Delta), true); };
            box.GotFocus += delegate { Invalidate(); };
            box.LostFocus += delegate { Write(); Invalidate(); };
            repeat.Tick += delegate { repeat.Interval = 60; Set(value + (down == 0 ? 1 : -1), true); };
        }
        public decimal Value { get { return value; } set { Set((int)value, true); } }

        int Clamp(int v) { return Math.Max(min, Math.Min(max, v)); }
        void Write() { writing = true; box.Text = value.ToString(CultureInfo.InvariantCulture); writing = false; }
        void Set(int v, bool rewrite)
        {
            v = Clamp(v);
            bool changed = v != value; value = v;
            if (rewrite) Write();
            if (changed && ValueChanged != null) ValueChanged(this, EventArgs.Empty);
        }

        int ButtonWidth { get { return Theme.S(22); } }
        Rectangle Half(int i) { int h = (Height - 4) / 2; return new Rectangle(Width - ButtonWidth - 2, 2 + i * h, ButtonWidth, h); }

        public void Restyle()
        {
            box.BackColor = Theme.Field; box.ForeColor = Theme.Shape == Theme.Blocks ? Color.White : Theme.Fore;
            box.Font = Theme.Shape == Theme.XP ? Luna.Font(Font.Size, false) : Theme.Shape == Theme.Blocks || Theme.Shape == Theme.Cyber ? new Font("Consolas", Font.Size, FontStyle.Bold) : new Font(Font, FontStyle.Regular);
            Arrange(); Invalidate();
        }
        void Arrange() { box.SetBounds(Theme.S(7), (Height - box.PreferredHeight) / 2, Math.Max(10, Width - ButtonWidth - Theme.S(11)), box.PreferredHeight); }
        protected override void OnSizeChanged(EventArgs e) { base.OnSizeChanged(e); Arrange(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            if (Parent != null) ButtonRenderer.DrawParentBackground(g, ClientRectangle, this);
            int style = Theme.Shape; bool focus = box.Focused;
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            int radius = style == Theme.Win11 ? 5 : style == Theme.Roblox || style == Theme.Phoenix ? 9 : style == Theme.Win7 ? 3 : 0;
            Color edge = focus ? Theme.Highlight : Theme.Dark ? Color.FromArgb(105, 105, 110) : Color.FromArgb(160, 160, 165);
            if (style == Theme.Blocks) edge = focus ? Color.White : Color.FromArgb(160, 160, 160);
            if (style == Theme.Cyber) edge = focus ? Glitch.Pink : Color.FromArgb(0, 150, 140);
            if (style == Theme.Phoenix && !focus) edge = Color.FromArgb(175, 85, 30);
            if (style == Theme.Win11 && !focus) edge = Theme.Dark ? Color.FromArgb(70, 70, 70) : Color.FromArgb(214, 214, 214);
            if (style == Theme.Roblox && !focus) edge = Theme.Field;
            if (style == Theme.XP) edge = Luna.Border;
            using (var fill = new SolidBrush(Theme.Field))
            using (var pen = new Pen(edge, style == Theme.Blocks ? 2 : 1))
            {
                if (radius > 0)
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using (var path = Aero.Round(r, Theme.S(radius))) { g.FillPath(fill, path); g.DrawPath(pen, path); }
                }
                else { g.FillRectangle(fill, r); g.DrawRectangle(pen, r); }
            }
            if (style == Theme.Win11 && focus) using (var b = new SolidBrush(Theme.Accent)) g.FillRectangle(b, Theme.S(4), Height - 3, Width - Theme.S(8), 2);
            if (style == Theme.Cyber) using (var b = new SolidBrush(Glitch.Cyan)) g.FillRectangle(b, 0, 0, Theme.S(3), Height);
            for (int i = 0; i < 2; i++) PaintArrow(g, i);
        }

        void PaintArrow(Graphics g, int i)
        {
            var r = Half(i); int style = Theme.Shape; bool on = hover == i, press = down == i;
            Color arrow = Theme.Fore;
            if (style == Theme.XP) { Luna.ArrowButton(g, r, on, press, i == 0, i == 1); return; }
            g.SmoothingMode = SmoothingMode.None;
            if (style == Theme.Win10)
            {
                Color c = press ? (Theme.Dark ? Color.FromArgb(102, 102, 102) : Color.FromArgb(204, 228, 247)) : on ? (Theme.Dark ? Color.FromArgb(69, 69, 69) : Color.FromArgb(229, 241, 251)) : Theme.Button;
                using (var b = new SolidBrush(c)) g.FillRectangle(b, r.X, r.Y, r.Width, r.Height - 1);
            }
            else if (style == Theme.Win7)
            {
                Color top = Theme.Dark ? Color.FromArgb(90, 120, 155) : Color.White, bottom = Theme.Dark ? Color.FromArgb(44, 64, 90) : Color.FromArgb(188, 216, 244);
                if (on) bottom = Color.FromArgb(120, 185, 240);
                using (var b = new LinearGradientBrush(r, press ? bottom : top, press ? top : bottom, 90f)) g.FillRectangle(b, r);
                using (var pen = new Pen(Color.FromArgb(112, 140, 165))) g.DrawRectangle(pen, r.X, r.Y, r.Width - 1, r.Height - 1);
            }
            else if (style == Theme.Blocks)
            {
                Color c = on ? Color.FromArgb(126, 136, 191) : Theme.Button;
                using (var b = new SolidBrush(c)) g.FillRectangle(b, r);
                using (var b = new SolidBrush(press ? Color.Black : ControlPaint.Light(c))) g.FillRectangle(b, r.X, r.Y, r.Width, 2);
                using (var b = new SolidBrush(Color.Black)) g.FillRectangle(b, r.X, r.Bottom - 2, r.Width, 2);
                arrow = on ? Color.FromArgb(255, 255, 85) : Color.White;
            }
            else
            {
                if (on)
                {
                    Color c = style == Theme.Roblox ? Theme.Accent : style == Theme.Cyber ? Color.FromArgb(120, Glitch.Pink) : style == Theme.Phoenix ? Theme.Accent : Theme.Dark ? Color.FromArgb(70, 70, 70) : Color.FromArgb(232, 232, 232);
                    using (var b = new SolidBrush(c)) g.FillRectangle(b, r);
                }
                arrow = style == Theme.Cyber ? Glitch.Cyan : style == Theme.Roblox ? (on ? Color.White : Theme.Accent) : style == Theme.Phoenix ? (on ? Color.White : Theme.Highlight) : Theme.Fore;
            }
            int x = r.X + r.Width / 2, y = r.Y + r.Height / 2, u = Theme.S(3), d = i == 0 ? -1 : 1;
            var points = new[] { new Point(x - u, y - d * u / 2), new Point(x, y + d * u / 2 + d), new Point(x + u, y - d * u / 2) };
            if (style == Theme.Win7 || style == Theme.Blocks || style == Theme.Cyber)
                using (var b = new SolidBrush(arrow)) g.FillPolygon(b, points);
            else
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var pen = new Pen(arrow, Math.Max(1.5f, Theme.Scale * 1.5f))) g.DrawLines(pen, points);
            }
        }

        int Hit(Point p) { return Half(0).Contains(p) ? 0 : Half(1).Contains(p) ? 1 : -1; }
        protected override void OnMouseMove(MouseEventArgs e) { int h = Hit(e.Location); if (h != hover) { hover = h; Invalidate(); } base.OnMouseMove(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = -1; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            down = Hit(e.Location);
            if (down >= 0 && e.Button == MouseButtons.Left) { Set(value + (down == 0 ? 1 : -1), true); repeat.Interval = 400; repeat.Start(); Invalidate(); }
            else box.Focus();
            base.OnMouseDown(e);
        }
        protected override void OnMouseUp(MouseEventArgs e) { repeat.Stop(); down = -1; Invalidate(); base.OnMouseUp(e); }
        protected override void Dispose(bool disposing) { if (disposing) repeat.Dispose(); base.Dispose(disposing); }
    }

    // Themed slider (replaces TrackBar).
    class FlatSlider : Control
    {
        int value = 1; bool drag;
        public int Minimum = 1, Maximum = 1000;
        public event EventHandler Scroll;

        public FlatSlider()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
        }
        public int Value { get { return value; } set { this.value = Math.Max(Minimum, Math.Min(Maximum, value)); Invalidate(); } }

        int Pad { get { return Theme.S(10); } }
        void Move_(int v)
        {
            int old = value; Value = v;
            if (value != old && Scroll != null) Scroll(this, EventArgs.Empty);
        }
        void FromMouse(int x) { Move_(Minimum + (int)Math.Round((double)(x - Pad) / Math.Max(1, Width - 2 * Pad) * (Maximum - Minimum))); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            if (Parent != null) ButtonRenderer.DrawParentBackground(g, ClientRectangle, this);
            int style = Theme.Shape, cy = Height / 2;
            int x = Pad + (int)((long)(value - Minimum) * (Width - 2 * Pad) / Math.Max(1, Maximum - Minimum));
            int th = Theme.S(style == Theme.Blocks ? 8 : style == Theme.Roblox ? 6 : style == Theme.Win10 ? 2 : 4);
            var track = new Rectangle(Pad, cy - th / 2, Width - 2 * Pad, th);
            Color rest = style == Theme.Blocks ? Color.Black : style == Theme.Cyber ? Color.FromArgb(40, 40, 62) : Theme.Dark ? Color.FromArgb(100, 100, 104) : Color.FromArgb(185, 185, 190);
            using (var b = new SolidBrush(rest)) g.FillRectangle(b, track);
            using (var b = new SolidBrush(style == Theme.Cyber ? Glitch.Cyan : Theme.Accent)) g.FillRectangle(b, track.X, track.Y, x - track.X, track.Height);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int s = Theme.S(8);
            var knob = new Rectangle(x - s, cy - s, s * 2, s * 2);
            if (style == Theme.XP)
            {
                int hw = Theme.S(5);
                var thumb = new[] { new Point(x - hw, cy - s - 2), new Point(x + hw, cy - s - 2), new Point(x + hw, cy + s / 2), new Point(x, cy + s + 3), new Point(x - hw, cy + s / 2) };
                using (var b = new SolidBrush(Luna.C(0xF5F4EA))) g.FillPolygon(b, thumb);
                using (var pen = new Pen(Luna.C(0x778892))) g.DrawPolygon(pen, thumb);
                using (var pen = new Pen(Luna.C(drag ? 0xF8B330 : 0x21A121), 2)) g.DrawLine(pen, x - hw + 1, cy - s - 1, x + hw - 1, cy - s - 1);
            }
            else if (style == Theme.Win10)
                using (var b = new SolidBrush(drag ? Theme.Fore : Theme.Accent)) g.FillRectangle(b, x - s / 2, cy - s - 2, s, s * 2 + 4);
            else if (style == Theme.Win7)
            {
                using (var b = new LinearGradientBrush(knob, Color.White, Color.FromArgb(130, 190, 240), 90f)) g.FillEllipse(b, knob);
                using (var pen = new Pen(Color.FromArgb(60, 127, 177))) g.DrawEllipse(pen, knob);
            }
            else if (style == Theme.Blocks)
            {
                g.SmoothingMode = SmoothingMode.None;
                var k = new Rectangle(x - s * 2 / 3, cy - s - 2, s * 4 / 3, s * 2 + 4);
                using (var b = new SolidBrush(Color.Black)) g.FillRectangle(b, k);
                k.Inflate(-2, -2);
                using (var b = new SolidBrush(drag ? Color.FromArgb(126, 136, 191) : Color.FromArgb(150, 150, 150))) g.FillRectangle(b, k);
            }
            else if (style == Theme.Cyber)
            {
                var diamond = new[] { new Point(x, cy - s - 1), new Point(x + s, cy), new Point(x, cy + s + 1), new Point(x - s, cy) };
                using (var b = new SolidBrush(Glitch.Pink)) g.FillPolygon(b, diamond);
                using (var pen = new Pen(Glitch.Cyan, 2)) g.DrawPolygon(pen, diamond);
            }
            else if (style == Theme.Phoenix)
            {
                var fire = new[] { new Point(x, cy - s - 4), new Point(x + s, cy + 1), new Point(x + s / 2, cy + s), new Point(x - s / 2, cy + s), new Point(x - s, cy + 1) };
                using (var b = new SolidBrush(Color.OrangeRed)) g.FillPolygon(b, fire);
                using (var b = new SolidBrush(Color.Gold)) g.FillEllipse(b, x - s / 2, cy - 1, s, s);
            }
            else
            {
                using (var b = new SolidBrush(style == Theme.Roblox ? Color.White : Theme.Dark ? Color.FromArgb(69, 69, 69) : Color.White)) g.FillEllipse(b, knob);
                if (style == Theme.Win11)
                {
                    using (var pen = new Pen(Color.FromArgb(150, 150, 150))) g.DrawEllipse(pen, knob);
                    var dot = knob; dot.Inflate(-s / 2, -s / 2);
                    using (var b = new SolidBrush(Theme.Accent)) g.FillEllipse(b, dot);
                }
            }
        }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { Focus(); drag = true; FromMouse(e.X); Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseMove(MouseEventArgs e) { if (drag) FromMouse(e.X); base.OnMouseMove(e); }
        protected override void OnMouseUp(MouseEventArgs e) { drag = false; Invalidate(); base.OnMouseUp(e); }
        protected override bool IsInputKey(Keys k) { return k == Keys.Left || k == Keys.Right || base.IsInputKey(k); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Left) Move_(value - 1);
            if (e.KeyCode == Keys.Right) Move_(value + 1);
            base.OnKeyDown(e);
        }
    }
}
