using System;
using System.Drawing;
using System.Windows.Forms;

namespace QuickTap
{
    // The open list: fully double buffered, with its own scroll bar.
    class MenuList : Control
    {
        public delegate void RowPainter(Graphics g, Rectangle r, int index, bool hot);
        readonly int count, rowHeight, visible;
        readonly RowPainter paint;
        int top, hot, grab = -1;
        public event Action<int> Picked;
        public event Action Cancelled;

        public MenuList(int count, int selected, int rowHeight, int width, Color back, RowPainter paint)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque | ControlStyles.Selectable, true);
            this.count = count; this.rowHeight = rowHeight; this.paint = paint; BackColor = back;
            visible = Math.Min(8, count); hot = Math.Max(0, selected);
            Size = new Size(width, rowHeight * visible);
            top = Clamp(selected - visible / 2);
        }
        bool Scrolls { get { return count > visible; } }
        int BarWidth { get { return Scrolls ? Theme.S(10) : 0; } }
        int Clamp(int v) { return Math.Max(0, Math.Min(count - visible, v)); }
        Rectangle Thumb
        {
            get
            {
                int h = Math.Max(Theme.S(24), Height * visible / count);
                return new Rectangle(Width - BarWidth + 2, (Height - h) * top / Math.Max(1, count - visible), BarWidth - 4, h);
            }
        }
        int RowAt(Point p) { return p.X < 0 || p.X >= Width - BarWidth || p.Y < 0 || p.Y >= Height ? -1 : Math.Min(count - 1, top + p.Y / rowHeight); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            for (int i = 0; i < visible; i++)
            {
                var r = new Rectangle(0, i * rowHeight, Width - BarWidth, rowHeight);
                var state = g.Save(); paint(g, r, top + i, top + i == hot); g.Restore(state);
            }
            if (Scrolls)
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;
                using (var b = new SolidBrush(Color.FromArgb(grab >= 0 ? 230 : 140, Theme.Highlight))) g.FillRectangle(b, Thumb);
            }
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (grab >= 0)
            {
                int free = Math.Max(1, Height - Thumb.Height);
                top = Clamp((int)Math.Round((double)(e.Y - grab) * (count - visible) / free)); Invalidate();
            }
            else { int i = RowAt(e.Location); if (i >= 0 && i != hot) { hot = i; Invalidate(); } }
            base.OnMouseMove(e);
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (Scrolls && e.X >= Width - BarWidth)
            {
                if (Thumb.Contains(Thumb.X, e.Y)) grab = e.Y - Thumb.Y;
                else { top = Clamp(top + (e.Y < Thumb.Y ? -visible : visible)); }
                Invalidate();
            }
            base.OnMouseDown(e);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (grab >= 0) { grab = -1; Invalidate(); }
            else { int i = RowAt(e.Location); if (i >= 0 && Picked != null) Picked(i); }
            base.OnMouseUp(e);
        }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            top = Clamp(top - Math.Sign(e.Delta) * 2);
            int i = RowAt(e.Location); if (i >= 0) hot = i;
            Invalidate(); base.OnMouseWheel(e);
        }
        protected override bool IsInputKey(Keys k) { return k == Keys.Up || k == Keys.Down || k == Keys.Enter || k == Keys.Escape || base.IsInputKey(k); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Up || e.KeyCode == Keys.Down)
            {
                hot = Math.Max(0, Math.Min(count - 1, hot + (e.KeyCode == Keys.Up ? -1 : 1)));
                if (hot < top) top = hot; if (hot >= top + visible) top = hot - visible + 1;
                Invalidate();
            }
            if (e.KeyCode == Keys.Enter && Picked != null) Picked(hot);
            if (e.KeyCode == Keys.Escape && Cancelled != null) Cancelled();
            base.OnKeyDown(e);
        }
    }
}
