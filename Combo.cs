using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace QuickTap
{
    // Themed drop-down list that replaces the system ComboBox.
    class FlatCombo : Control
    {
        public readonly List<object> Items = new List<object>();
        public event EventHandler SelectedIndexChanged;
        int index = -1; bool hover;
        public static int OpenCount;   // background animation pauses while a list is open
        ToolStripDropDown popup; DateTime closedAt;

        public FlatCombo()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
            TabStop = true;
        }
        public int SelectedIndex
        {
            get { return index < Items.Count ? index : -1; }
            set
            {
                int v = value < 0 || value >= Items.Count ? -1 : value;
                if (v == index) { Invalidate(); return; }
                index = v; Invalidate();
                if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
            }
        }
        public object SelectedItem { get { return SelectedIndex < 0 ? null : Items[index]; } set { SelectedIndex = Items.IndexOf(value); } }
        public void Clear() { Items.Clear(); index = -1; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            if (Parent != null) ButtonRenderer.DrawParentBackground(g, ClientRectangle, this);
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            bool open = popup != null && popup.Visible, active = hover || Focused || open;
            Color textColor = Theme.Fore;
            int style = Theme.Shape;
            if (style == Theme.XP)
            {
                using (var b = new SolidBrush(Color.White)) g.FillRectangle(b, r);
                using (var pen = new Pen(Luna.Border)) g.DrawRectangle(pen, r);
                Luna.ArrowButton(g, new Rectangle(Width - Theme.S(23), 2, Theme.S(21), Height - 4), hover, open, false, true);
            }
            else if (style == Theme.Win7)
            {
                // glass box with a separate arrow button
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = Aero.Round(r, Theme.S(3)))
                {
                    using (var b = new LinearGradientBrush(ClientRectangle, Theme.Dark ? Color.FromArgb(78, 104, 134) : Color.White, Theme.Dark ? Color.FromArgb(38, 54, 74) : Color.FromArgb(205, 226, 246), 90f)) g.FillPath(b, path);
                    using (var pen = new Pen(active ? Color.FromArgb(60, 127, 177) : Color.FromArgb(112, 140, 165))) g.DrawPath(pen, path);
                }
                using (var pen = new Pen(Color.FromArgb(120, 112, 140, 165))) g.DrawLine(pen, Width - Theme.S(28), 4, Width - Theme.S(28), Height - 5);
            }
            else if (style == Theme.Blocks)
            {
                Bevel(g, ClientRectangle, hover ? Color.FromArgb(150, 150, 150) : Theme.Button, open);
                textColor = active ? Color.FromArgb(255, 255, 85) : Color.White;
            }
            else if (style == Theme.Cyber)
            {
                using (var b = new SolidBrush(Theme.Field)) g.FillRectangle(b, r);
                using (var pen = new Pen(active ? Glitch.Pink : Color.FromArgb(0, 150, 140))) g.DrawRectangle(pen, r);
                using (var b = new SolidBrush(Glitch.Cyan)) g.FillRectangle(b, 0, 0, Theme.S(3), Height);
            }
            else
            {
                int radius = style == Theme.Win11 ? 5 : style == Theme.Roblox || style == Theme.Phoenix ? 10 : 0;
                Color fill = style == Theme.Win10 ? Theme.Field : hover ? Theme.Button : Theme.Field;
                Color edge = style == Theme.Phoenix ? (active ? Theme.Highlight : Color.FromArgb(175, 85, 30)) : style == Theme.Win10 ? (active ? Theme.Accent : Color.FromArgb(153, 153, 153)) : style == Theme.Roblox ? (active ? Theme.Accent : Theme.Field) : (Theme.Dark ? Color.FromArgb(70, 70, 70) : Color.FromArgb(214, 214, 214));
                using (var bf = new SolidBrush(fill))
                using (var pen = new Pen(edge, style == Theme.Win10 ? 2 : 1))
                {
                    if (radius > 0)
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        using (var path = Aero.Round(r, Theme.S(radius))) { g.FillPath(bf, path); g.DrawPath(pen, path); }
                    }
                    else { g.FillRectangle(bf, r); g.DrawRectangle(pen, 1, 1, Width - 2, Height - 2); }
                }
                // Windows 11 marks focus with an accent underline
                if (style == Theme.Win11 && active) using (var b = new SolidBrush(Theme.Accent)) g.FillRectangle(b, Theme.S(4), Height - 3, Width - Theme.S(8), 2);
            }
            var text = new Rectangle(Theme.S(8), 0, Width - Theme.S(38), Height);
            using (var font = ItemFont())
                TextRenderer.DrawText(g, SelectedItem == null ? "" : SelectedItem.ToString(), font, text, textColor, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
            int x = Width - Theme.S(14), y = Height / 2, u = Theme.S(4);
            if (style == Theme.XP) { }
            else if (style == Theme.Win7 || style == Theme.Blocks)
            {
                g.SmoothingMode = SmoothingMode.None;
                using (var b = new SolidBrush(textColor)) g.FillPolygon(b, new[] { new Point(x - u, y - u / 2), new Point(x + u + 1, y - u / 2), new Point(x, y + u) });
            }
            else
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var pen = new Pen(style == Theme.Roblox ? Theme.Accent : Theme.Fore, style == Theme.Win10 ? 1 : Theme.S(2)))
                    g.DrawLines(pen, new[] { new Point(x - u, y - u / 2), new Point(x, y + u / 2), new Point(x + u, y - u / 2) });
            }
        }

        static void Bevel(Graphics g, Rectangle r, Color fill, bool sunk)
        {
            int e = Math.Max(2, Theme.S(3));
            g.SmoothingMode = SmoothingMode.None;
            using (var b = new SolidBrush(Color.Black)) g.FillRectangle(b, r);
            r.Inflate(-2, -2);
            using (var b = new SolidBrush(fill)) g.FillRectangle(b, r);
            using (var b = new SolidBrush(Color.FromArgb(90, sunk ? Color.Black : Color.White))) { g.FillRectangle(b, r.X, r.Y, r.Width, e); g.FillRectangle(b, r.X, r.Y, e, r.Height); }
            using (var b = new SolidBrush(Color.FromArgb(90, sunk ? Color.White : Color.Black))) { g.FillRectangle(b, r.X, r.Bottom - e, r.Width, e); g.FillRectangle(b, r.Right - e, r.Y, e, r.Height); }
        }

        Font ItemFont() { return Theme.Shape == Theme.XP ? Luna.Font(Font.Size, false) : Theme.Shape == Theme.Blocks || Theme.Shape == Theme.Cyber ? new Font("Consolas", Font.Size, FontStyle.Bold) : new Font(Font, FontStyle.Regular); }

        static Color MenuBack
        {
            get
            {
                if (Theme.Hidden) return Theme.Field;
                if (Theme.Shape == Theme.Win10) return Theme.Dark ? Color.FromArgb(43, 43, 43) : Color.FromArgb(242, 242, 242);
                if (Theme.Shape == Theme.Win7) return Theme.Dark ? Color.FromArgb(34, 48, 66) : Color.FromArgb(246, 249, 253);
                if (Theme.Shape == Theme.Win11) return Theme.Dark ? Color.FromArgb(44, 44, 44) : Color.FromArgb(249, 249, 249);
                if (Theme.Shape == Theme.Blocks) return Color.FromArgb(58, 58, 58);
                if (Theme.Shape == Theme.Cyber) return Theme.Field;
                if (Theme.Shape == Theme.Phoenix) return Theme.Field;
                return Color.FromArgb(57, 59, 61);
            }
        }
        static Color MenuEdge
        {
            get
            {
                if (Theme.Shape == Theme.XP) return Color.Black;
                if (Theme.Shape == Theme.Win7) return Color.FromArgb(120, 145, 170);
                if (Theme.Shape == Theme.Blocks) return Color.Black;
                if (Theme.Shape == Theme.Cyber) return Glitch.Cyan;
                if (Theme.Shape == Theme.Phoenix) return Color.FromArgb(255, 140, 30);
                if (Theme.Shape == Theme.Roblox) return Color.FromArgb(96, 98, 100);
                return Theme.Dark ? Color.FromArgb(100, 100, 100) : Color.FromArgb(190, 190, 190);
            }
        }

        // One row of the open menu, drawn differently for every style.
        void DrawRow(Graphics g, Rectangle r, string label, bool hot, bool selected)
        {
            Color textColor = Theme.Fore; int textLeft = Theme.S(12);
            using (var b = new SolidBrush(MenuBack)) g.FillRectangle(b, r);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var inner = new Rectangle(r.X + Theme.S(4), r.Y + Theme.S(2), r.Width - Theme.S(8) - 1, r.Height - Theme.S(4));
            switch (Theme.Shape)
            {
                case Theme.Win10:
                    // full width rows, selected one is filled with the accent colour
                    Color row = selected ? (hot ? ControlPaint.Light(Theme.Accent, 0.2f) : Theme.Accent) : hot ? (Theme.Dark ? Color.FromArgb(65, 65, 65) : Color.FromArgb(218, 218, 218)) : MenuBack;
                    using (var b = new SolidBrush(row)) g.FillRectangle(b, r);
                    if (selected) textColor = Color.White;
                    break;
                case Theme.XP:
                    if (hot) using (var b = new SolidBrush(Luna.C(0x316AC5))) g.FillRectangle(b, r);
                    textColor = hot ? Color.White : Color.Black;
                    textLeft = Theme.S(6);
                    break;
                case Theme.Win7:
                    // icon gutter and a glossy blue highlight
                    int gutter = Theme.S(28); textLeft = gutter + Theme.S(8);
                    using (var pen = new Pen(Color.FromArgb(90, 120, 150, 180))) g.DrawLine(pen, r.X + gutter, r.Y, r.X + gutter, r.Bottom);
                    if (hot)
                        using (var path = Aero.Round(inner, Theme.S(3)))
                        {
                            using (var b = new LinearGradientBrush(inner, Theme.Dark ? Color.FromArgb(90, 140, 190) : Color.FromArgb(240, 248, 255), Theme.Dark ? Color.FromArgb(50, 95, 140) : Color.FromArgb(184, 214, 251), 90f)) g.FillPath(b, path);
                            using (var pen = new Pen(Color.FromArgb(125, 162, 206))) g.DrawPath(pen, path);
                        }
                    if (selected) Tick(g, new Point(r.X + gutter / 2, r.Y + r.Height / 2), Theme.Fore);
                    break;
                case Theme.Win11:
                    // rounded pills with a short accent bar
                    if (hot || selected) using (var path = Aero.Round(inner, Theme.S(4))) using (var b = new SolidBrush(Theme.Hidden ? Theme.Button : Theme.Dark ? Color.FromArgb(61, 61, 61) : Color.FromArgb(237, 237, 237))) g.FillPath(b, path);
                    if (selected) using (var b = new SolidBrush(Theme.Accent)) g.FillRectangle(b, inner.X, inner.Y + inner.Height / 4, Theme.S(3), inner.Height / 2);
                    textLeft = Theme.S(16);
                    break;
                case Theme.Blocks:
                    // every row is a stone block, arrows point at the hovered one
                    Bevel(g, r, hot ? Color.FromArgb(126, 136, 191) : selected ? Color.FromArgb(60, 133, 39) : Theme.Button, false);
                    textColor = hot ? Color.FromArgb(255, 255, 85) : Color.White;
                    textLeft = Theme.S(10);
                    if (hot) label = "> " + label;
                    break;
                case Theme.Cyber:
                    // terminal rows: hovered one is torn into two colours
                    textColor = selected ? Glitch.Cyan : Color.White;
                    if (hot)
                    {
                        using (var b = new SolidBrush(Color.FromArgb(90, Glitch.Pink))) g.FillRectangle(b, r.X, r.Y, r.Width, r.Height / 2);
                        using (var b = new SolidBrush(Color.FromArgb(60, Glitch.Cyan))) g.FillRectangle(b, r.X + Theme.S(7), r.Y + r.Height / 2, r.Width, r.Height / 2);
                    }
                    label = (selected ? "[x] " : "[ ] ") + label;
                    textLeft = Theme.S(8);
                    break;
                case Theme.Phoenix:
                    // fire sweeps across the hovered row, a feather marks the chosen one
                    if (hot) using (var path = Aero.Round(inner, Theme.S(8))) using (var b = new LinearGradientBrush(inner, Color.FromArgb(225, 70, 5), Color.FromArgb(90, 30, 10), 0f)) g.FillPath(b, path);
                    if (selected)
                    {
                        int cx = r.X + Theme.S(14), cy = r.Y + r.Height / 2, u = Theme.S(7);
                        using (var b = new SolidBrush(Color.FromArgb(255, 200, 61))) g.FillPolygon(b, new[] { new Point(cx, cy - u), new Point(cx + u / 2, cy), new Point(cx, cy + u), new Point(cx - u / 2, cy) });
                    }
                    textColor = selected ? Color.FromArgb(255, 215, 90) : Color.White;
                    textLeft = Theme.S(28);
                    break;
                default:
                    // large rounded rows with a round radio mark
                    if (hot) using (var path = Aero.Round(inner, Theme.S(8))) using (var b = new SolidBrush(Color.FromArgb(79, 82, 85))) g.FillPath(b, path);
                    int d = Theme.S(12);
                    var mark = new Rectangle(r.Right - d - Theme.S(14), r.Y + (r.Height - d) / 2, d, d);
                    using (var pen = new Pen(selected ? Theme.Accent : Color.FromArgb(150, 150, 150), 2)) g.DrawEllipse(pen, mark);
                    if (selected) { mark.Inflate(-Theme.S(3), -Theme.S(3)); using (var b = new SolidBrush(Theme.Accent)) g.FillEllipse(b, mark); }
                    textColor = Color.White;
                    break;
            }
            var t = new Rectangle(r.X + textLeft, r.Y, r.Width - textLeft - Theme.S(Theme.Shape == Theme.Roblox ? 34 : 6), r.Height);
            using (var font = ItemFont())
                TextRenderer.DrawText(g, label, font, t, textColor, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
        }
        static void Tick(Graphics g, Point c, Color color)
        {
            int u = Theme.S(4);
            using (var pen = new Pen(color, 2)) g.DrawLines(pen, new[] { new Point(c.X - u, c.Y), new Point(c.X - 1, c.Y + u - 1), new Point(c.X + u + 1, c.Y - u) });
        }

        void Open()
        {
            // the click that closed the list must not reopen it
            if (Items.Count == 0 || (DateTime.UtcNow - closedAt).TotalMilliseconds < 200) return;
            int row = Theme.S(Theme.Shape == Theme.XP ? 21 : Theme.Shape == Theme.Phoenix ? 34 : Theme.Shape == Theme.Win10 ? 30 : Theme.Shape == Theme.Win7 ? 25 : Theme.Shape == Theme.Win11 ? 34 : Theme.Shape == Theme.Blocks ? 32 : 38);
            var list = new MenuList(Items.Count, SelectedIndex, row, Width - 2, MenuBack, delegate(Graphics g, Rectangle r, int i, bool hot)
            {
                DrawRow(g, r, Items[i].ToString(), hot, i == SelectedIndex);
            }) { Font = Font };
            list.Picked += delegate(int i) { popup.Close(); SelectedIndex = i; Sounds.Play(Sounds.Kind.Click); };
            list.Cancelled += delegate { popup.Close(); };
            var host = new ToolStripControlHost(list) { Margin = Padding.Empty, Padding = Padding.Empty, AutoSize = false, Size = list.Size };
            if (popup != null) popup.Dispose();
            popup = new ToolStripDropDown { Padding = new Padding(1), BackColor = MenuEdge, DropShadowEnabled = true };
            popup.Items.Add(host);
            OpenCount++;
            popup.Closed += delegate { OpenCount--; closedAt = DateTime.UtcNow; Invalidate(); };
            popup.Show(this, new Point(0, Height + 1));
            if (Theme.Shape == Theme.Win11 || Theme.Shape == Theme.Roblox || Theme.Shape == Theme.Phoenix)
                using (var path = Aero.Round(new Rectangle(0, 0, popup.Width, popup.Height), Theme.S(Theme.Shape == Theme.Win11 ? 6 : 10))) popup.Region = new Region(path);
            list.Focus(); Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e) { Focus(); if (e.Button == MouseButtons.Left) Open(); base.OnMouseDown(e); }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override bool IsInputKey(Keys k) { return k == Keys.Up || k == Keys.Down || base.IsInputKey(k); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Down && SelectedIndex < Items.Count - 1) SelectedIndex++;
            else if (e.KeyCode == Keys.Up && SelectedIndex > 0) SelectedIndex--;
            else if (e.KeyCode == Keys.Space) Open();
            base.OnKeyDown(e);
        }
        protected override void Dispose(bool disposing) { if (disposing && popup != null) popup.Dispose(); base.Dispose(disposing); }
    }
}
