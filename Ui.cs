using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace QuickTap
{
    static class Theme
    {
        public const int Win10 = 0, Win7 = 1, Win11 = 2, Blocks = 3, Roblox = 4, Cyber = 5, Phoenix = 6, Matrix = 7, Space = 8, Sakura = 9, Retro = 10,
            XP = 11, Ocean = 12, Forest = 13, Sunset = 14, Black = 15, Lavender = 16;
        public static bool Hidden { get { return Style >= Matrix; } }
        public static int Shape { get { return Style == XP ? XP : Hidden ? Win11 : Style; } }
        public static bool Dark;
        public static int Style;
        public static bool Glass { get { return Style == Win7; } }
        public static float Scale = 1;
        static Color C(int rgb) { return Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255); }
        // one row per style: Win10, Win7, Win11, Minecraft, Roblox
        static Color Pick(int[] light, int[] dark) { return C((Dark ? dark : light)[Shape]); }
        public static Color Accent { get { if (Hidden) return Secret.AccentColor; return Pick(new[] { 0x0078D7, 0x0078D7, 0x005FB8, 0x3C8527, 0x00B06F, 0xC4007A, 0xE8590C }, new[] { 0x0078D7, 0x0078D7, 0x0067C0, 0x3C8527, 0x00B06F, 0xC4007A, 0xE8590C }); } }
        public static Color Highlight { get { if (Hidden) return Secret.HighlightColor; return Style == Blocks ? C(0xFFFF55) : Style == Cyber ? Glitch.Cyan : Style == Phoenix ? C(0xFFC83D) : Accent; } }
        public static Color Danger { get { return C(Style == Blocks ? 0xA02B2B : 0xE81123); } }
        public static Color Back { get { if (Hidden) return Secret.BackColor; return Pick(new[] { 0xFFFFFF, 0xFFFFFF, 0xF3F3F3, 0x3B2A1C, 0xF2F4F5, 0x0A0A12, 0x1A0A07 }, new[] { 0x202020, 0x202020, 0x202020, 0x3B2A1C, 0x232527, 0x0A0A12, 0x1A0A07 }); } }
        public static Color Fore { get { return Style == Matrix ? C(0x7CFF94) : Dark ? Color.White : Color.Black; } }
        public static Color Field { get { if (Hidden) return Secret.FieldColor; return Pick(new[] { 0xFFFFFF, 0xFFFFFF, 0xFFFFFF, 0x000000, 0xFFFFFF, 0x12121F, 0x2B1109 }, new[] { 0x333333, 0x333333, 0x2D2D2D, 0x000000, 0x393B3D, 0x12121F, 0x2B1109 }); } }
        public static Color Button { get { if (Hidden) return Secret.ButtonColor; return Pick(new[] { 0xE1E1E1, 0xD6EAFA, 0xFBFBFB, 0x727272, 0xE3E5E8, 0x181828, 0x4A1D0C }, new[] { 0x333333, 0x344A64, 0x2D2D2D, 0x727272, 0x393B3D, 0x181828, 0x4A1D0C }); } }
        public static Color Muted { get { if (Hidden) return Secret.MutedColor; return Pick(new[] { 0x696969, 0x374B5F, 0x5F5F5F, 0xC8C8C8, 0x606162, 0x7FE9DF, 0xFFC977 }, new[] { 0xA0A0A0, 0xAFC3D7, 0xC5C5C5, 0xC8C8C8, 0xBDBEBE, 0x7FE9DF, 0xFFC977 }); } }
        public static int S(int v) { return (int)Math.Round(v * Scale); }
        public static void Resolve(int mode, int style)
        {
            Style = style >= 0 && style <= Lavender ? style : Win10;
            Dark = mode == 2 || Style == Blocks || Style == Roblox || Style == Cyber || Style == Phoenix;
            if (Hidden) { Dark = Style == Matrix || Style == Space || Style == Ocean || Style == Forest || Style == Sunset || Style == Black; return; }
            if (mode != 0 || Style == Blocks || Style == Roblox || Style == Cyber || Style == Phoenix) return;
            try
            {
                object v = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1);
                Dark = v is int && (int)v == 0;
            }
            catch (Exception) { }
        }

        static Bitmap soil;
        // Original procedural pixel texture for the block style.
        static Bitmap Soil()
        {
            if (soil != null) return soil;
            int[] shades = { 0x3B2A1C, 0x46321F, 0x33241A, 0x523B27, 0x2C1F16 };
            var rnd = new Random(7); soil = new Bitmap(S(64), S(64));
            using (var g = Graphics.FromImage(soil))
                for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++)
                    using (var b = new SolidBrush(C(shades[rnd.Next(shades.Length)])))
                        g.FillRectangle(b, x * soil.Width / 16, y * soil.Height / 16, soil.Width / 16 + 1, soil.Height / 16 + 1);
            return soil;
        }
        static readonly Dictionary<Size, Bitmap> cache = new Dictionary<Size, Bitmap>();
        static readonly Dictionary<Size, string> stamps = new Dictionary<Size, string>();
        public static void PaintBack(Graphics g, Rectangle r)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            string stamp = Style + " " + Dark + " " + (long)(Glitch.Time * 7);
            Bitmap bmp; string old;
            if (!cache.TryGetValue(r.Size, out bmp)) cache[r.Size] = bmp = new Bitmap(r.Width, r.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            if (!stamps.TryGetValue(r.Size, out old) || old != stamp)
            {
                using (var canvas = Graphics.FromImage(bmp)) Render(canvas, new Rectangle(Point.Empty, r.Size));
                stamps[r.Size] = stamp;
            }
            g.DrawImageUnscaled(bmp, r.Location);
        }
        static void Render(Graphics g, Rectangle r)
        {
            if (Style == XP) Luna.Paint(g, r);
            else if (Hidden) Secret.Paint(g, r);
            else if (Glass) Aero.Paint(g, r);
            else if (Style == Blocks) using (var b = new TextureBrush(Soil())) g.FillRectangle(b, r);
            else if (Style == Cyber) Glitch.Paint(g, r);
            else if (Style == Phoenix) Flame.Paint(g, r);
            else g.Clear(Back);
        }
        public static void Apply(Control root)
        {
            foreach (Control c in root.Controls)
            {
                var b = c as Button;
                if (b != null)
                {
                    b.FlatStyle = FlatStyle.Flat; b.UseVisualStyleBackColor = false;
                    string tag = b.Tag as string;
                    b.FlatAppearance.BorderSize = 0;
                    b.BackColor = tag == "accent" ? Accent : tag == "danger" ? Danger : tag == "tab" ? Back : tag == "tabOn" ? Field : Button;
                    b.ForeColor = tag == "accent" || tag == "danger" ? Color.White : tag == "tabOn" ? Highlight : Fore;
                }
                else if (c is FlatCombo) { c.BackColor = Color.Transparent; c.ForeColor = Fore; c.Invalidate(); }
                else if (c is AnimCard) c.Invalidate();
                else if (c is FlatNumber) { c.BackColor = Color.Transparent; ((FlatNumber)c).Restyle(); }
                else if (c is FlatSlider) { c.BackColor = Color.Transparent; c.Invalidate(); }
                else if (c is TextBox || c is ListBox) { c.BackColor = Field; c.ForeColor = Fore; }
                else if (c is DataGridView)
                {
                    var g = (DataGridView)c;
                    g.BackgroundColor = Back; g.GridColor = Button; g.BorderStyle = BorderStyle.None; g.EnableHeadersVisualStyles = false;
                    g.DefaultCellStyle.BackColor = Field; g.DefaultCellStyle.ForeColor = Fore; g.DefaultCellStyle.SelectionBackColor = Accent;
                    g.ColumnHeadersDefaultCellStyle.BackColor = Back; g.ColumnHeadersDefaultCellStyle.ForeColor = Fore;
                    g.RowHeadersVisible = false;
                }
                else { c.BackColor = Color.Transparent; c.ForeColor = (c.Tag as string) == "muted" ? Muted : Fore; }
                if (c is Panel) Apply(c);
            }
        }
        public static Font Font(float size, bool bold) { return new Font(bold ? "Segoe UI Semibold" : "Segoe UI", size); }

        public static Label Label(Control p, string text, int x, int y, int w, string tag)
        {
            var l = new Label { Text = text, Left = S(x), Top = S(y), Width = S(w), Height = S(22), Tag = tag, TextAlign = ContentAlignment.MiddleLeft };
            p.Controls.Add(l); return l;
        }
        public static Button Btn(Control p, string text, int x, int y, int w, int h, EventHandler click)
        {
            var b = new GlassButton { Text = text, Left = S(x), Top = S(y), Width = S(w), Height = S(h), TabStop = false };
            b.Click += click; p.Controls.Add(b); return b;
        }
        public static FlatCombo Combo(Control p, int x, int y, int w, params object[] items)
        {
            var c = new FlatCombo { Left = S(x), Top = S(y), Width = S(w), Height = S(28) };
            c.Items.AddRange(items); p.Controls.Add(c); return c;
        }
        public static FlatNumber Number(Control p, int x, int y, int w, int min, int max, int value)
        {
            var n = new FlatNumber(min, max, value) { Left = S(x), Top = S(y), Width = S(w), Height = S(28) };
            p.Controls.Add(n); return n;
        }
        public static string KeyName(int k)
        {
            if (k == 0) return "немає";
            Keys all = (Keys)k, code = all & Keys.KeyCode;
            string name = code.ToString();
            if (code >= Keys.D0 && code <= Keys.D9) name = name.Substring(1);
            return ((all & Keys.Control) != 0 ? "Ctrl+" : "") + ((all & Keys.Alt) != 0 ? "Alt+" : "") + ((all & Keys.Shift) != 0 ? "Shift+" : "") + name;
        }
    }

    class Dialog : Form
    {
        public Dialog(string title, int w, int h)
        {
            Text = title; AutoScaleMode = AutoScaleMode.None; Font = Theme.Font(9.5f, false);
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
            ClientSize = new Size(Theme.S(w), Theme.S(h)); StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Back; ForeColor = Theme.Fore; KeyPreview = true; DoubleBuffered = true;
        }
        protected override void OnPaintBackground(PaintEventArgs e) { Theme.PaintBack(e.Graphics, ClientRectangle); }
    }

    // Waits for a key press and returns it.
    class KeyDialog : Dialog
    {
        public int Result;
        public KeyDialog(bool allowModifiers, bool loneModifier = false) : base("Вибір клавіші", 320, 130)
        {
            Theme.Label(this, "Натисніть клавішу. Esc — скасувати.", 16, 20, 290, null);
            Theme.Btn(this, "Без клавіші", 16, 70, 140, 34, delegate { Result = 0; DialogResult = DialogResult.OK; });
            Theme.Apply(this);
            KeyUp += delegate(object s, KeyEventArgs e)
            {
                if (loneModifier && (e.KeyCode == Keys.ControlKey || e.KeyCode == Keys.ShiftKey || e.KeyCode == Keys.Menu)) { Result = (int)e.KeyCode; DialogResult = DialogResult.OK; }
            };
            KeyDown += delegate(object s, KeyEventArgs e)
            {
                e.SuppressKeyPress = true;
                if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; return; }
                if (e.KeyCode == Keys.ControlKey || e.KeyCode == Keys.ShiftKey || e.KeyCode == Keys.Menu) { if (allowModifiers) return; }
                Result = allowModifiers ? (int)e.KeyData : (int)e.KeyCode; DialogResult = DialogResult.OK;
            };
        }
        protected override bool ProcessDialogKey(Keys k) { OnKeyDown(new KeyEventArgs(k)); return true; }
    }

    // Semi-transparent overlay over all monitors; one click picks a point.
    class PickOverlay : Form
    {
        public Point Result;
        public PickOverlay()
        {
            FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual; Bounds = SystemInformation.VirtualScreen;
            BackColor = Color.Black; Opacity = 0.35; TopMost = true; ShowInTaskbar = false; Cursor = Cursors.Cross; KeyPreview = true;
            var l = new Label { ForeColor = Color.White, AutoSize = true, Font = Theme.Font(16, true), Left = 40, Top = 40, Text = "Клацніть у потрібному місці (Esc — скасувати)" };
            Controls.Add(l);
            MouseDown += delegate { Result = Cursor.Position; DialogResult = DialogResult.OK; };
            KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) DialogResult = DialogResult.Cancel; };
        }
    }

    class PointsDialog : Dialog
    {
        public PointsDialog(Config cfg) : base("Точки кліку", 340, 360)
        {
            var g = new DataGridView { Left = Theme.S(12), Top = Theme.S(12), Width = Theme.S(316), Height = Theme.S(290), AllowUserToAddRows = false, AllowUserToResizeRows = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
            g.Columns.Add("x", "X"); g.Columns.Add("y", "Y"); Controls.Add(g);
            foreach (var p in cfg.Points) g.Rows.Add(p.X, p.Y);
            Theme.Btn(this, "Додати точку", 12, 314, 140, 34, delegate
            {
                Opacity = 0; if (Owner != null) Owner.Opacity = 0;
                using (var o = new PickOverlay()) if (o.ShowDialog(this) == DialogResult.OK) { Point pt = o.Result; g.Rows.Add(pt.X, pt.Y); }
                Opacity = 1; if (Owner != null) Owner.Opacity = 1;
            }).Tag = "accent";
            Theme.Btn(this, "Видалити", 160, 314, 100, 34, delegate { foreach (DataGridViewRow r in g.SelectedRows) g.Rows.Remove(r); });
            Theme.Btn(this, "OK", 268, 314, 60, 34, delegate { Close(); });
            FormClosing += delegate
            {
                g.EndEdit(); cfg.Points.Clear();
                foreach (DataGridViewRow r in g.Rows)
                {
                    int x, y;
                    if (int.TryParse(Convert.ToString(r.Cells[0].Value), out x) && int.TryParse(Convert.ToString(r.Cells[1].Value), out y)) cfg.Points.Add(new ClickPoint { X = x, Y = y });
                }
            };
            Theme.Apply(this);
        }
    }

    class KeysDialog : Dialog
    {
        public KeysDialog(Config cfg) : base("Клавіші клавіатури", 340, 360)
        {
            var keys = new List<int>(cfg.KeyList);
            var list = new ListBox { Left = Theme.S(12), Top = Theme.S(12), Width = Theme.S(316), Height = Theme.S(230), BorderStyle = BorderStyle.FixedSingle, Font = Theme.Font(11, false), IntegralHeight = false };
            Action refresh = delegate { list.Items.Clear(); foreach (int k in keys) list.Items.Add(Theme.KeyName(k)); };
            refresh(); Controls.Add(list);
            var hint = Theme.Label(this, "Натискаються по черзі. В режимі «Утримання» — всі разом.", 12, 248, 316, "muted"); hint.Height = Theme.S(56);
            Theme.Btn(this, "Додати клавішу", 12, 314, 140, 34, delegate
            {
                using (var d = new KeyDialog(true, true)) if (d.ShowDialog(this) == DialogResult.OK && d.Result != 0) { keys.Add(d.Result); refresh(); }
            }).Tag = "accent";
            Theme.Btn(this, "Видалити", 160, 314, 100, 34, delegate { if (list.SelectedIndex >= 0) { keys.RemoveAt(list.SelectedIndex); refresh(); } });
            Theme.Btn(this, "OK", 268, 314, 60, 34, delegate { cfg.KeyList = keys; Close(); });
            Theme.Apply(this);
            list.BackColor = Theme.Field; list.ForeColor = Theme.Fore;
        }
    }

    class EventsDialog : Dialog
    {
        static string Describe(MacroEvent e)
        {
            string[] b = { "ЛКМ", "ПКМ", "СКМ", "Бічна 1", "Бічна 2" };
            switch (e.Type)
            {
                case Ev.Move: return "Рух миші";
                case Ev.ButtonDown: return b[e.Code] + " натиснуто";
                case Ev.ButtonUp: return b[e.Code] + " відпущено";
                case Ev.Wheel: return "Колесо " + (e.Code > 0 ? "вгору" : "вниз");
                case Ev.HWheel: return "Колесо вбік";
                case Ev.KeyDown: return "Клавіша " + Theme.KeyName(e.Code) + " ↓";
                default: return "Клавіша " + Theme.KeyName(e.Code) + " ↑";
            }
        }
        public EventsDialog(Macro m) : base("Події: " + m.Name, 500, 440)
        {
            var list = new List<MacroEvent>(m.Events);
            var g = new DataGridView { Left = Theme.S(12), Top = Theme.S(12), Width = Theme.S(476), Height = Theme.S(370), AllowUserToAddRows = false, AllowUserToResizeRows = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, VirtualMode = true };
            g.Columns.Add("a", "Дія"); g.Columns.Add("d", "Затримка, мс"); g.Columns.Add("x", "X"); g.Columns.Add("y", "Y");
            g.Columns[0].ReadOnly = true; g.Columns[0].FillWeight = 200;
            foreach (DataGridViewColumn c in g.Columns) c.SortMode = DataGridViewColumnSortMode.NotSortable;
            g.CellValueNeeded += delegate(object s, DataGridViewCellValueEventArgs a)
            {
                var e = list[a.RowIndex];
                a.Value = a.ColumnIndex == 0 ? (object)Describe(e) : a.ColumnIndex == 1 ? (object)e.Delay : a.ColumnIndex == 2 ? (object)e.X : (object)e.Y;
            };
            g.CellValuePushed += delegate(object s, DataGridViewCellValueEventArgs a)
            {
                double v; if (!double.TryParse(Convert.ToString(a.Value), out v)) return;
                var e = list[a.RowIndex];
                if (a.ColumnIndex == 1) e.Delay = Math.Max(0, v); else if (a.ColumnIndex == 2) e.X = (int)v; else if (a.ColumnIndex == 3) e.Y = (int)v;
            };
            g.RowCount = list.Count; Controls.Add(g);
            Theme.Btn(this, "Видалити вибрані", 12, 394, 160, 34, delegate
            {
                var idx = new List<int>(); foreach (DataGridViewRow r in g.SelectedRows) idx.Add(r.Index);
                idx.Sort(); idx.Reverse(); foreach (int i in idx) list.RemoveAt(i);
                g.RowCount = 0; g.RowCount = list.Count;
            });
            Theme.Btn(this, "Зберегти", 368, 394, 120, 34, delegate { g.EndEdit(); m.Events = list; Close(); }).Tag = "accent";
            Theme.Apply(this);
        }
    }
}
