using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("QuickTap Setup")]
[assembly: AssemblyProduct("QuickTap")]
[assembly: AssemblyVersion("1.0.0.0")]

// Per-user installer and uninstaller with its own animated window. No administrator rights needed.
class Setup : Form
{
    const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\QuickTap";
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    class Step { public string Name; public Action Run; public Step(string n, Action a) { Name = n; Run = a; } }
    enum Page { Options, Working, Done }

    readonly bool remove;
    Page page = Page.Options;
    readonly List<Step> steps = new List<Step>();
    int current; double stepStart, doneAt; float shown;
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly Timer timer = new Timer { Interval = 30 };

    TextBox path; CheckBox desktop, menu, launch, data; Button browse, main, cancel, close;
    Point drag; bool dragging;
    float scale = 1;

    int S(int v) { return (int)Math.Round(v * scale); }
    double Now { get { return clock.Elapsed.TotalSeconds; } }

    // ---------- work ----------
    static string Folder(Environment.SpecialFolder f) { return Environment.GetFolderPath(f); }
    static string DesktopLink { get { return Path.Combine(Folder(Environment.SpecialFolder.DesktopDirectory), "QuickTap.lnk"); } }
    static string MenuLink { get { return Path.Combine(Folder(Environment.SpecialFolder.Programs), "QuickTap.lnk"); } }
    static string RemoveLink { get { return Path.Combine(Folder(Environment.SpecialFolder.Programs), "Видалити QuickTap.lnk"); } }

    static void Shortcut(string file, string target, string arguments)
    {
        var type = Type.GetTypeFromProgID("WScript.Shell");
        object shell = Activator.CreateInstance(type);
        object link = type.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { file });
        var lt = link.GetType();
        lt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, link, new object[] { target });
        lt.InvokeMember("Arguments", BindingFlags.SetProperty, null, link, new object[] { arguments });
        lt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, link, new object[] { Path.GetDirectoryName(target) });
        lt.InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
    }

    string Target { get { return path.Text.Trim(); } }

    void PlanInstall()
    {
        string dir = Path.GetFullPath(Target), app = Path.Combine(dir, "QuickTap.exe"), uninstaller = Path.Combine(dir, "Uninstall.exe");
        steps.Add(new Step("Створення папки", delegate { Directory.CreateDirectory(dir); }));
        steps.Add(new Step("Копіювання програми", delegate
        {
            using (var source = Assembly.GetExecutingAssembly().GetManifestResourceStream("app"))
            using (var file = File.Create(app)) source.CopyTo(file);
        }));
        steps.Add(new Step("Створення деінсталятора", delegate
        {
            File.Copy(Application.ExecutablePath, uninstaller, true);
        }));
        bool d = desktop.Checked, m = menu.Checked;
        steps.Add(new Step("Ярлики", delegate
        {
            if (d) Shortcut(DesktopLink, app, "");
            if (m) { Shortcut(MenuLink, app, ""); Shortcut(RemoveLink, uninstaller, "/uninstall"); }
        }));
        steps.Add(new Step("Реєстрація в Windows", delegate
        {
            using (var k = Registry.CurrentUser.CreateSubKey(UninstallKey))
            {
                k.SetValue("DisplayName", "QuickTap");
                k.SetValue("DisplayVersion", "1.0");
                k.SetValue("Publisher", "Claude, Phoneix");
                k.SetValue("DisplayIcon", app);
                k.SetValue("InstallLocation", dir);
                k.SetValue("UninstallString", "\"" + uninstaller + "\" /uninstall");
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                k.SetValue("EstimatedSize", (int)((new FileInfo(app).Length + new FileInfo(uninstaller).Length) / 1024), RegistryValueKind.DWord);
            }
        }));
    }

    void PlanRemove()
    {
        string dir = Path.GetDirectoryName(Application.ExecutablePath), app = Path.Combine(dir, "QuickTap.exe");
        // fails first, before anything else is touched, if the program is still running
        steps.Add(new Step("Видалення програми", delegate { if (File.Exists(app)) File.Delete(app); }));
        steps.Add(new Step("Видалення ярликів", delegate { File.Delete(DesktopLink); File.Delete(MenuLink); File.Delete(RemoveLink); }));
        bool wipe = data.Checked;
        steps.Add(new Step(wipe ? "Видалення налаштувань" : "Збереження налаштувань", delegate
        {
            if (!wipe) return;
            string folder = Path.Combine(Folder(Environment.SpecialFolder.ApplicationData), "QuickTap");
            foreach (string name in new[] { "settings.xml", "settings.xml.bad", "settings.xml.tmp" }) File.Delete(Path.Combine(folder, name));
            if (Directory.Exists(folder) && Directory.GetFileSystemEntries(folder).Length == 0) Directory.Delete(folder);
        }));
        steps.Add(new Step("Очищення реєстру", delegate
        {
            using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true)) if (k != null) k.DeleteValue("QuickTap", false);
            Registry.CurrentUser.DeleteSubKey(UninstallKey, false);
        }));
    }

    void Begin()
    {
        try
        {
            steps.Clear();
            if (remove) PlanRemove();
            else
            {
                if (Target.Length == 0 || !Path.IsPathRooted(Target)) { MessageBox.Show("Вкажіть повний шлях до папки."); return; }
                PlanInstall();
            }
        }
        catch (Exception e) { MessageBox.Show("Неправильний шлях: " + e.Message); return; }
        current = 0; shown = 0; stepStart = Now; Show_(Page.Working);
    }

    void Tick_()
    {
        if (page == Page.Working)
        {
            // each step gets a short moment on screen so the progress is readable
            if (Now - stepStart >= 0.55)
            {
                try { steps[current].Run(); }
                catch (Exception e)
                {
                    Show_(Page.Options);
                    MessageBox.Show((remove ? "Не вдалося видалити." : "Не вдалося встановити.") + " Закрийте QuickTap (і в треї теж) та спробуйте ще раз.\n\n" + e.Message, "QuickTap");
                    return;
                }
                current++; stepStart = Now;
                if (current >= steps.Count) { doneAt = Now; Show_(Page.Done); }
            }
            if (page == Page.Working)
            {
                float goal = (float)((current + Math.Min(1, (Now - stepStart) / 0.55)) / steps.Count);
                shown += (goal - shown) * 0.25f;
            }
        }
        Invalidate();
    }

    void Show_(Page p)
    {
        page = p;
        bool o = p == Page.Options;
        path.Visible = browse.Visible = desktop.Visible = menu.Visible = o && !remove;
        data.Visible = o && remove;
        main.Visible = o; cancel.Visible = o;
        launch.Visible = p == Page.Done && !remove;
        close.Visible = p == Page.Done;
        Invalidate();
    }

    void Finish()
    {
        if (!remove && launch.Checked)
            try { Process.Start(Path.Combine(Path.GetFullPath(Target), "QuickTap.exe")); }
            catch (Exception e) { MessageBox.Show("Не вдалося запустити: " + e.Message); }
        Close();
    }

    // The running uninstaller removes itself a moment after it exits; the folder goes only if empty.
    void SelfDelete()
    {
        try
        {
            string self = Application.ExecutablePath;
            Process.Start(new ProcessStartInfo("cmd.exe", "/c ping 127.0.0.1 -n 3 >nul & del \"" + self + "\" & rmdir \"" + Path.GetDirectoryName(self) + "\"")
            { CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = Path.GetTempPath() });
        }
        catch (Exception) { }
    }

    // ---------- window ----------
    Button Btn(string text, int x, int y, int w, bool primary, EventHandler click)
    {
        var b = new Button { Text = text, Left = S(x), Top = S(y), Width = S(w), Height = S(36), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand,
            BackColor = primary ? Color.FromArgb(232, 89, 12) : Color.FromArgb(48, 40, 82), ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 10) };
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(255, 120, 30) : Color.FromArgb(70, 60, 115);
        b.Click += click; Controls.Add(b); return b;
    }
    CheckBox Check(string text, int y, bool value)
    {
        var c = new CheckBox { Text = text, Left = S(220), Top = S(y), Width = S(320), Height = S(26), Checked = value, ForeColor = Color.White, BackColor = Body };
        Controls.Add(c); return c;
    }
    static readonly Color Body = Color.FromArgb(22, 18, 40);

    Setup(bool uninstall)
    {
        remove = uninstall;
        Text = remove ? "Видалення QuickTap" : "Встановлення QuickTap 1.0";
        using (var g = CreateGraphics()) scale = g.DpiX / 96f;
        AutoScaleMode = AutoScaleMode.None; Font = new Font("Segoe UI", 9.5f);
        FormBorderStyle = FormBorderStyle.None; ClientSize = new Size(S(580), S(380)); StartPosition = FormStartPosition.CenterScreen;
        BackColor = Body; DoubleBuffered = true;
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }

        path = new TextBox { Left = S(222), Top = S(136), Width = S(240), BorderStyle = BorderStyle.FixedSingle, BackColor = Color.FromArgb(40, 34, 68), ForeColor = Color.White,
            Text = Path.Combine(Folder(Environment.SpecialFolder.LocalApplicationData), "Programs" + Path.DirectorySeparatorChar + "QuickTap") };
        Controls.Add(path);
        browse = Btn("Огляд…", 472, 130, 84, false, delegate { using (var d = new FolderBrowserDialog()) if (d.ShowDialog() == DialogResult.OK) path.Text = Path.Combine(d.SelectedPath, "QuickTap"); });
        desktop = Check("Ярлик на робочому столі", 184, true);
        menu = Check("Ярлики в меню «Пуск» (і деінсталятор)", 214, true);
        data = Check("Видалити також налаштування й макроси", 170, false);
        launch = Check("Запустити QuickTap", 280, true);
        main = Btn(remove ? "Видалити" : "Встановити", 416, 322, 140, true, delegate { Begin(); });
        cancel = Btn("Скасувати", 296, 322, 110, false, delegate { Close(); });
        close = Btn("Готово", 416, 322, 140, true, delegate { Finish(); });

        MouseDown += delegate(object s, MouseEventArgs e)
        {
            if (CloseBox.Contains(e.Location) && page != Page.Working) { Close(); return; }
            dragging = true; drag = e.Location;
        };
        MouseMove += delegate(object s, MouseEventArgs e) { if (dragging) Location = new Point(Left + e.X - drag.X, Top + e.Y - drag.Y); };
        MouseUp += delegate { dragging = false; };
        FormClosing += delegate(object s, FormClosingEventArgs e) { if (page == Page.Working && e.CloseReason == CloseReason.UserClosing) e.Cancel = true; };
        FormClosed += delegate { timer.Dispose(); if (remove && page == Page.Done) SelfDelete(); };
        timer.Tick += delegate { Tick_(); }; timer.Start();
        Show_(Page.Options);
    }

    Rectangle CloseBox { get { return new Rectangle(Width - S(40), S(6), S(32), S(28)); } }

    void Write(Graphics g, string text, float size, bool bold, Color color, int x, int y, int w, int h, TextFormatFlags flags)
    {
        using (var f = new Font(bold ? "Segoe UI Semibold" : "Segoe UI", size))
            TextRenderer.DrawText(g, text, f, new Rectangle(S(x), S(y), S(w), S(h)), color, flags | TextFormatFlags.NoPrefix);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float t = (float)Now;
        var side = new Rectangle(0, 0, S(196), Height);
        using (var b = new LinearGradientBrush(side, Color.FromArgb(40, 16, 62), Color.FromArgb(150, 45, 8), 90f)) g.FillRectangle(b, side);
        // rising embers
        var rnd = new Random(8);
        for (int i = 0; i < 46; i++)
        {
            float speed = 0.06f + (float)rnd.NextDouble() * 0.16f, start = (float)rnd.NextDouble(), x = rnd.Next(side.Width - S(8));
            float life = (start + t * speed) % 1f, s = S(2) + (1 - life) * S(4);
            Color c = i % 3 == 0 ? Color.Gold : i % 3 == 1 ? Color.Orange : Color.FromArgb(200, 170, 255);
            using (var b = new SolidBrush(Color.FromArgb((int)(210 * (1 - life)), c))) g.FillEllipse(b, x + (float)Math.Sin(t * 2 + i) * S(6), side.Height * (1 - life), s, s);
        }
        // logo: cursor inside turning orbits
        float cx = side.Width / 2f, cy = S(120);
        for (int ring = 0; ring < 3; ring++)
        {
            float r = S(38 + ring * 13), a = t * (70 - ring * 18) * (ring % 2 == 0 ? 1 : -1);
            using (var p = new Pen(Color.FromArgb(150 - ring * 35, 255, 210, 150), S(2))) { g.DrawArc(p, cx - r, cy - r, r * 2, r * 2, a, 100); g.DrawArc(p, cx - r, cy - r, r * 2, r * 2, a + 180, 60); }
        }
        float pulse = 1 + 0.05f * (float)Math.Sin(t * 4), u = S(1) * pulse;
        using (var b = new SolidBrush(Color.White))
            g.FillPolygon(b, new[] { new PointF(cx - 12 * u, cy - 22 * u), new PointF(cx - 12 * u, cy + 17 * u), new PointF(cx - 3 * u, cy + 9 * u), new PointF(cx + 4 * u, cy + 23 * u), new PointF(cx + 12 * u, cy + 19 * u), new PointF(cx + 5 * u, cy + 5 * u), new PointF(cx + 17 * u, cy + 5 * u) });
        Write(g, "QuickTap", 19, true, Color.White, 0, 205, 196, 40, TextFormatFlags.HorizontalCenter);
        Write(g, "реліз 1.0", 10, false, Color.FromArgb(255, 215, 170), 0, 245, 196, 24, TextFormatFlags.HorizontalCenter);
        Write(g, "Claude  •  Phoneix", 9, false, Color.FromArgb(230, 200, 220), 0, 348, 196, 22, TextFormatFlags.HorizontalCenter);
        if (page != Page.Working) Write(g, "✕", 11, false, Color.FromArgb(190, 180, 220), 540, 8, 32, 24, TextFormatFlags.HorizontalCenter);

        if (page == Page.Options)
        {
            Write(g, remove ? "Видалити QuickTap?" : "Ласкаво просимо!", 18, true, Color.White, 216, 34, 340, 40, TextFormatFlags.Left);
            Write(g, remove ? "Програму та її ярлики буде прибрано з комп’ютера." : "Автоклікер і записувач макросів. Права адміністратора не потрібні.",
                10, false, Color.FromArgb(180, 172, 215), 217, 74, 345, 40, TextFormatFlags.Left | TextFormatFlags.WordBreak);
            if (!remove) Write(g, "Папка встановлення", 9, true, Color.FromArgb(255, 180, 110), 217, 116, 300, 20, TextFormatFlags.Left);
        }
        else if (page == Page.Working)
        {
            Write(g, remove ? "Видалення…" : "Встановлення…", 18, true, Color.White, 216, 34, 340, 40, TextFormatFlags.Left);
            for (int i = 0; i < steps.Count; i++)
            {
                int y = 92 + i * 34;
                var dot = new Rectangle(S(218), S(y), S(20), S(20));
                if (i < current) Tick(g, dot, 1);
                else if (i == current)
                    using (var p = new Pen(Color.Orange, S(3))) g.DrawArc(p, dot.X + 2, dot.Y + 2, dot.Width - 4, dot.Height - 4, t * 360 % 360, 260);
                else using (var p = new Pen(Color.FromArgb(80, 72, 120), S(2))) g.DrawEllipse(p, dot.X + 2, dot.Y + 2, dot.Width - 4, dot.Height - 4);
                Write(g, steps[i].Name, 10, i == current, i <= current ? Color.White : Color.FromArgb(130, 122, 165), 248, y, 310, 22, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            }
            Bar(g, shown, t);
        }
        else
        {
            float k = (float)Math.Min(1, (Now - doneAt) / 0.7);
            float pop = 1 - (1 - k) * (1 - k);
            int r = (int)(S(52) * pop);
            var circle = new Rectangle(S(388) - r, S(120) - r, r * 2, r * 2);
            if (r > 4) Tick(g, circle, pop);
            // confetti burst
            var c = new Random(12);
            double age = Now - doneAt;
            if (age < 1.6)
                for (int i = 0; i < 40; i++)
                {
                    double angle = c.NextDouble() * Math.PI * 2, speed = 60 + c.Next(150);
                    float x = (float)(S(388) + Math.Cos(angle) * speed * age * scale), y = (float)(S(120) + (Math.Sin(angle) * speed * age + 90 * age * age) * scale);
                    Color color = i % 3 == 0 ? Color.Gold : i % 3 == 1 ? Color.OrangeRed : Color.MediumPurple;
                    using (var b = new SolidBrush(Color.FromArgb((int)(255 * (1 - age / 1.6)), color))) g.FillEllipse(b, x, y, S(6), S(6));
                }
            Write(g, remove ? "QuickTap видалено" : "Готово!", 18, true, Color.White, 216, 188, 344, 40, TextFormatFlags.HorizontalCenter);
            Write(g, remove ? (data.Checked ? "Налаштування та макроси теж видалено." : "Макроси й налаштування збережено.") : "Деінсталятор лежить поруч із програмою (Uninstall.exe) і в меню «Пуск».",
                10, false, Color.FromArgb(180, 172, 215), 226, 230, 324, 44, TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak);
        }
        using (var p = new Pen(Color.FromArgb(90, 80, 140))) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
    }

    void Tick(Graphics g, Rectangle r, float k)
    {
        using (var b = new LinearGradientBrush(r, Color.FromArgb(90, 210, 130), Color.FromArgb(30, 140, 90), 90f)) g.FillEllipse(b, r);
        float w = r.Width;
        var a = new PointF(r.X + w * 0.27f, r.Y + w * 0.52f); var m = new PointF(r.X + w * 0.44f, r.Y + w * 0.69f); var z = new PointF(r.X + w * 0.74f, r.Y + w * 0.36f);
        using (var p = new Pen(Color.White, Math.Max(2, w * 0.1f)))
        {
            float first = Math.Min(1, k * 2), second = Math.Max(0, k * 2 - 1);
            g.DrawLine(p, a, new PointF(a.X + (m.X - a.X) * first, a.Y + (m.Y - a.Y) * first));
            if (second > 0) g.DrawLine(p, m, new PointF(m.X + (z.X - m.X) * second, m.Y + (z.Y - m.Y) * second));
        }
    }

    void Bar(Graphics g, float value, float t)
    {
        var track = new Rectangle(S(218), S(300), S(338), S(16));
        using (var b = new SolidBrush(Color.FromArgb(48, 40, 82))) g.FillRectangle(b, track);
        int w = (int)(track.Width * Math.Max(0, Math.Min(1, value)));
        if (w > 1)
        {
            var fill = new Rectangle(track.X, track.Y, w, track.Height);
            using (var b = new LinearGradientBrush(track, Color.FromArgb(232, 60, 5), Color.FromArgb(255, 200, 60), 0f)) g.FillRectangle(b, fill);
            var state = g.Save(); g.SetClip(fill);
            using (var b = new SolidBrush(Color.FromArgb(70, Color.White)))
                for (int x = track.X - S(40) + (int)(t * S(60)) % S(28); x < track.Right; x += S(28))
                    g.FillPolygon(b, new[] { new Point(x, track.Bottom), new Point(x + S(10), track.Y), new Point(x + S(20), track.Y), new Point(x + S(10), track.Bottom) });
            g.Restore(state);
        }
        Write(g, (int)Math.Round(value * 100) + "%", 10, true, Color.White, 218, 324, 338, 22, TextFormatFlags.HorizontalCenter);
    }

    [STAThread]
    static void Main(string[] args)
    {
        try { SetProcessDPIAware(); } catch (Exception) { }
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new Setup(args.Length > 0 && args[0] == "/uninstall"));
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetProcessDPIAware();
}
