using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace QuickTap
{
    // Drawing for the Windows XP (Luna) look.
    static class Luna
    {
        public static Color C(int rgb) { return Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255); }
        public static readonly Color Border = C(0x7F9DB9);
        public static Font Font(float size, bool bold) { return new Font("Tahoma", size, bold ? FontStyle.Bold : FontStyle.Regular); }

        static void Fill(Graphics g, Rectangle r, int top, int bottom)
        {
            using (var b = new LinearGradientBrush(new Rectangle(r.X, r.Y - 1, Math.Max(1, r.Width), r.Height + 2), C(top), C(bottom), 90f)) g.FillRectangle(b, r);
        }

        // Window body: blue caption strip behind the tabs and a blue frame.
        public static void Paint(Graphics g, Rectangle r)
        {
            g.Clear(C(0xECE9D8));
            int h = Theme.S(49), w = Theme.S(3);
            if (r.Height < Theme.S(250)) return;   // small dialogs stay plain
            var head = new Rectangle(0, 0, r.Width, h);
            using (var b = new LinearGradientBrush(head, C(0x0058E6), C(0x0058E6), 90f))
            {
                b.InterpolationColors = new ColorBlend { Colors = new[] { C(0x0997FF), C(0x0053EE), C(0x0050EE), C(0x0066FF), C(0x003DD7) }, Positions = new[] { 0f, 0.12f, 0.6f, 0.9f, 1f } };
                g.FillRectangle(b, head);
            }
            using (var b = new SolidBrush(C(0x0855DD))) { g.FillRectangle(b, 0, h, w, r.Height); g.FillRectangle(b, r.Width - w, h, w, r.Height); g.FillRectangle(b, 0, r.Height - w, r.Width, w); }
        }

        // The pale blue square button used by lists and spinners.
        public static void ArrowButton(Graphics g, Rectangle r, bool hover, bool pressed, bool up, bool down)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = Aero.Round(new Rectangle(r.X, r.Y, r.Width - 1, r.Height - 1), Math.Max(1, Theme.S(2))))
            {
                var state = g.Save(); g.SetClip(path, CombineMode.Intersect);
                if (pressed) Fill(g, r, 0x8EA9EE, 0xB9CDFB);
                else if (hover) Fill(g, r, 0xFDFEFF, 0xB0D0FC);
                else Fill(g, r, 0xE1EAFE, 0xAEC8F7);
                g.Restore(state);
                using (var p = new Pen(C(0x9DB5E0))) g.DrawPath(p, path);
            }
            int x = r.X + r.Width / 2, y = r.Y + r.Height / 2, u = Math.Max(2, Math.Min(Theme.S(4), r.Height / 3)), d = up ? -1 : 1;
            using (var p = new Pen(C(0x4D6185), Math.Max(2f, Theme.S(2))))
                g.DrawLines(p, new[] { new Point(x - u, y - d * u / 2), new Point(x, y + d * u / 2), new Point(x + u, y - d * u / 2) });
        }

        public static void Button(Graphics g, Button b, string tag, bool hover, bool pressed)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(0, 0, b.Width - 1, b.Height - 1);
            bool tab = tag == "tab" || tag == "tabOn", start = tag == "accent", stop = tag == "danger";
            using (var path = Aero.Round(r, Theme.S(start || stop ? 6 : 3)))
            {
                var state = g.Save(); g.SetClip(path, CombineMode.Intersect);
                if (start) Fill(g, r, pressed ? 0x2C7A2C : hover ? 0x72D272 : 0x5EBE5E, pressed ? 0x3C9A3C : 0x247524);
                else if (stop) Fill(g, r, hover ? 0xF59075 : 0xE9775A, 0xB62D0E);
                else if (pressed) Fill(g, r, 0xD6D4C8, 0xEDEBE0);
                else if (tag == "tab" && !hover) Fill(g, r, 0xF4F3EE, 0xD9D6C6);
                else Fill(g, r, 0xFFFFFF, 0xE3DFCF);
                if (tag == "tabOn" || tab && hover) using (var o = new SolidBrush(C(0xFFC73C))) g.FillRectangle(o, 0, 0, b.Width, Theme.S(4));
                g.Restore(state);
                using (var p = new Pen(C(start ? 0x1F5C1F : stop ? 0x7A1C08 : tab ? 0x919B9C : 0x003C74))) g.DrawPath(p, path);
            }
            // inner glow: orange under the mouse, blue for the focused choice
            if (!tab && !start && !stop && hover && !pressed)
                using (var path = Aero.Round(new Rectangle(2, 2, r.Width - 4, r.Height - 4), Theme.S(2)))
                using (var p = new Pen(C(0xF8B330), 2)) g.DrawPath(p, path);
            var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
            using (var font = Font(b.Font.Size, start || stop || tag == "tabOn"))
            {
                if (start || stop) { var shadow = b.ClientRectangle; shadow.Offset(1, 2); TextRenderer.DrawText(g, b.Text, font, shadow, C(0x23401F), flags); }
                TextRenderer.DrawText(g, b.Text, font, b.ClientRectangle, start || stop ? Color.White : Color.Black, flags);
            }
        }
    }
}
