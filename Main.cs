using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using System.Xml.Serialization;

[assembly: AssemblyTitle("QuickTap")]
[assembly: AssemblyProduct("QuickTap — автоклікер і макроси")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace QuickTap
{
    class MainForm : Form
    {
        Config cfg = Config.Load();
        readonly Engine engine = new Engine();
        readonly Hooks hooks = new Hooks();
        readonly System.Windows.Forms.Timer glitcher = new System.Windows.Forms.Timer { Interval = 150 };
        readonly System.Collections.Generic.List<Keys> typed = new System.Collections.Generic.List<Keys>();
        int claudeClicks, phoenixClicks, aboutClicks, titleClicks;
        const int EggCount = 15;
        Label about;
        readonly NotifyIcon tray = new NotifyIcon();
        readonly System.Windows.Forms.Timer ticker = new System.Windows.Forms.Timer { Interval = 200 };
        Panel clickPage, macroPage, authorsPage;
        Button tabClick, tabMacro, tabAuthors, start, record, play, keyBtn, macroKey;
        FlatCombo button, type, target, stopMode, macros, speed, hz, repeat;
        FlatNumber cpsBox, hours, mins, secs, millis, jitter, stopValue, repeatValue;
        FlatSlider cps; Label status, summary, pointsInfo, stopUnit;
        bool loading, playing;
        int countdown, confirmedMs = -1;

        public MainForm()
        {
            Text = "QuickTap"; AutoScaleMode = AutoScaleMode.None; Font = Theme.Font(9.5f, false);
            using (var g = CreateGraphics()) Theme.Scale = g.DpiX / 96f;
            FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
            ClientSize = new Size(Theme.S(380), Theme.S(540)); StartPosition = FormStartPosition.CenterScreen;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Build(); Fill();
            tray.Icon = Icon; tray.Text = "QuickTap";
            tray.DoubleClick += delegate { Restore(); };
            var menu = new ContextMenuStrip();
            menu.Items.Add("Відкрити", null, delegate { Restore(); });
            menu.Items.Add("Вихід", null, delegate { Close(); });
            tray.ContextMenuStrip = menu;
            engine.Finished = delegate { if (IsHandleCreated) BeginInvoke((Action)OnFinished); };
            hooks.Hotkey = OnHotkey;
            ticker.Tick += delegate { Tick(); }; ticker.Start();
            // animate the glitch background only while idle and visible
            glitcher.Tick += delegate { if (Glitch.Animate && (Theme.Style == Theme.Cyber || Theme.Style == Theme.Phoenix || Theme.Style == Theme.Matrix || Theme.Style == Theme.Space || Theme.Style == Theme.Sakura || Theme.Style == Theme.Ocean) && Visible && CanFocus && WindowState == FormWindowState.Normal && !Busy && FlatCombo.OpenCount == 0 && Party.Current == null && !authorsPage.Visible) Invalidate(true); };
            glitcher.Start();
            Shown += delegate { if (Environment.OSVersion.Platform == PlatformID.Win32NT) hooks.Install(); };
            FormClosing += delegate { engine.Finished = null; engine.Stop(); hooks.StopRecording(); Read(); cfg.Save(); hooks.Dispose(); tray.Visible = false; };
        }

        // compose the whole window off screen, so animated backgrounds do not flicker
        protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x02000000; return p; } }
        protected override void OnPaintBackground(PaintEventArgs e) { Theme.PaintBack(e.Graphics, ClientRectangle); }

        void Restore() { Show(); WindowState = FormWindowState.Normal; Activate(); tray.Visible = false; }

        void Build()
        {
            tabClick = Theme.Btn(this, "Клікер", 8, 8, 78, 34, delegate { ShowPage(0); });
            tabMacro = Theme.Btn(this, "Макроси", 90, 8, 96, 34, delegate { ShowPage(1); });
            tabAuthors = Theme.Btn(this, "Автори", 190, 8, 78, 34, delegate { ShowPage(2); });
            tabClick.Font = tabMacro.Font = tabAuthors.Font = Theme.Font(10.5f, true);
            var statsButton = Theme.Btn(this, "Σ", 292, 10, 36, 30, delegate
            {
                var s = cfg.Stats;
                MessageBox.Show(this, string.Format("Кліків: {0}\nНатискань клавіш: {1}\nПіковий CPS: {2}\nЗапусків: {3}\nПовторів макросів: {4}\nЗаписів: {5}\nМакросів збережено: {6}", s.Clicks, s.Keys, s.PeakCps, s.Runs, s.Loops, s.Recordings, cfg.Macros.Count), "Статистика");
            });
            new ToolTip().SetToolTip(statsButton, "Статистика");
            Theme.Btn(this, "⚙", 334, 10, 38, 30, delegate
            {
                if (Busy) return;
                using (var d = new SettingsDialog(cfg)) if (d.ShowDialog(this) == DialogResult.OK)
                {
                    if (d.Imported != null) Load_(d.Imported);
                    cfg.Save(); Recolor();
                }
            });

            clickPage = new GlassPanel { Left = 0, Top = Theme.S(52), Width = Theme.S(380), Height = Theme.S(390) };
            authorsPage = new GlassPanel { Left = 0, Top = Theme.S(52), Width = Theme.S(380), Height = Theme.S(480), Visible = false };
            Controls.Add(authorsPage);
            var head = Theme.Label(authorsPage, "Автори", 16, 4, 348, null); head.Height = Theme.S(40); head.Font = Theme.Font(17, true); head.TextAlign = ContentAlignment.MiddleCenter;
            AnimCard[] cards = { new ClaudeCard(), new PhoneixCard() };
            for (int i = 0; i < cards.Length; i++)
            {
                var card = cards[i]; bool first = i == 0;
                card.Left = Theme.S(16); card.Top = Theme.S(52 + i * 192); card.Width = Theme.S(348); card.Height = Theme.S(180);
                card.Click += delegate { CardClick(first); };
                authorsPage.Controls.Add(card);
            }
            head.Click += delegate { if (++titleClicks == 5) { titleClicks = 0; Egg("title", false, "Ти знайшов заголовок :)"); } };
            about = Theme.Label(authorsPage, "Версія: реліз 1.0", 16, 444, 348, "muted"); about.TextAlign = ContentAlignment.MiddleCenter;
            about.Click += delegate { if (++aboutClicks == 7) { aboutClicks = 0; Unlock(Theme.Space, "version"); } };
            macroPage = new GlassPanel { Left = 0, Top = Theme.S(52), Width = Theme.S(380), Height = Theme.S(390), Visible = false };
            Controls.Add(clickPage); Controls.Add(macroPage);

            var p = clickPage;
            Theme.Label(p, "Режим", 16, 6, 160, "muted"); Theme.Label(p, "Тип кліку", 196, 6, 160, "muted");
            button = Theme.Combo(p, 16, 30, 168, "Ліва", "Права", "Середня", "Клавіатура");
            type = Theme.Combo(p, 196, 30, 168, "Одинарний", "Подвійний", "Утримання");
            var keyLabel = Theme.Label(p, "Клавіші клавіатури", 16, 66, 200, null);
            keyBtn = Theme.Btn(p, "", 244, 62, 120, 30, delegate
            {
                if (Busy) return;
                using (var d = new KeysDialog(cfg)) d.ShowDialog(this);
                UpdateKeys();
            });
            // the key list is offered only in keyboard mode
            keyLabel.Visible = keyBtn.Visible = false;
            button.SelectedIndexChanged += delegate { keyLabel.Visible = keyBtn.Visible = button.SelectedIndex == 3; };
            Theme.Label(p, "Інтервал:  год / хв / с / мс", 16, 100, 300, "muted");
            hours = Theme.Number(p, 16, 124, 78, 0, 99, cfg.Hours); mins = Theme.Number(p, 106, 124, 78, 0, 59, cfg.Minutes);
            secs = Theme.Number(p, 196, 124, 78, 0, 59, cfg.Seconds); millis = Theme.Number(p, 286, 124, 78, 0, 999, cfg.Millis);
            Theme.Label(p, "CPS (кліків/с), впишіть свій:", 16, 156, 240, null);
            cpsBox = Theme.Number(p, 264, 153, 100, 1, 1000, 10); cpsBox.Height = Theme.S(26);
            cpsBox.ValueChanged += delegate { if (!loading) SetCps((int)cpsBox.Value, false); };
            cps = new FlatSlider { Left = Theme.S(8), Top = Theme.S(181), Width = Theme.S(364), Height = Theme.S(28) };
            p.Controls.Add(cps);
            cps.Scroll += delegate { SetCps(cps.Value, true); };
            EventHandler iv = delegate
            {
                if (loading) return;
                cfg.Cps = 0;
                UpdateCps(true);
                if (secs.Value == 1 && millis.Value == 337 && !cfg.Found.Contains("leet")) Egg("leet", false, "1337! Ти еліта");
            };
            hours.ValueChanged += iv; mins.ValueChanged += iv; secs.ValueChanged += iv; millis.ValueChanged += iv;
            Theme.Label(p, "Випадковий розкид, ± мс", 16, 214, 200, null);
            jitter = Theme.Number(p, 264, 214, 100, 0, 60000, cfg.Jitter);
            Theme.Label(p, "Де клікати", 16, 248, 200, "muted");
            target = Theme.Combo(p, 16, 272, 216, "Біля курсора", "За списком точок");
            Theme.Btn(p, "Точки…", 244, 270, 120, 30, delegate
            {
                if (Busy) return;
                using (var d = new PointsDialog(cfg)) d.ShowDialog(this);
                UpdatePoints();
            });
            pointsInfo = Theme.Label(p, "", 16, 302, 340, "muted");
            Theme.Label(p, "Коли зупинитися", 16, 326, 200, "muted");
            stopMode = Theme.Combo(p, 16, 350, 180, "Вручну", "Після кількості", "Через час");
            stopValue = Theme.Number(p, 208, 350, 100, 1, 1000000, cfg.StopCount);
            stopUnit = Theme.Label(p, "", 314, 350, 60, null);
            stopMode.SelectedIndexChanged += delegate
            {
                if (!loading) { if (cfg.StopMode == 1) cfg.StopCount = (int)stopValue.Value; if (cfg.StopMode == 2) cfg.StopSeconds = (int)stopValue.Value; }
                cfg.StopMode = stopMode.SelectedIndex;
                stopValue.Visible = cfg.StopMode != 0;
                stopValue.Value = cfg.StopMode == 2 ? cfg.StopSeconds : cfg.StopCount;
                stopUnit.Text = cfg.StopMode == 1 ? "разів" : cfg.StopMode == 2 ? "с" : "";
            };

            p = macroPage;
            Theme.Label(p, "Бібліотека макросів", 16, 6, 200, "muted");
            macros = Theme.Combo(p, 16, 30, 348);
            macros.SelectedIndexChanged += delegate { if (!loading) { ReadMacro(); cfg.Current = macros.SelectedIndex; FillMacro(); } };
            Theme.Btn(p, "Новий", 16, 62, 80, 30, delegate { if (Busy) return; ReadMacro(); AddMacro(new Macro { Name = "Макрос " + (cfg.Macros.Count + 1) }); });
            Theme.Btn(p, "Назва", 104, 62, 80, 30, delegate { Rename(); });
            Theme.Btn(p, "Видалити", 192, 62, 80, 30, delegate
            {
                if (Busy || MessageBox.Show(this, "Видалити «" + Current.Name + "»?", "QuickTap", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                cfg.Macros.RemoveAt(cfg.Current); if (cfg.Macros.Count == 0) cfg.Macros.Add(new Macro());
                cfg.Current = 0; FillList();
            });
            Theme.Btn(p, "Події…", 280, 62, 84, 30, delegate { if (Busy) return; using (var d = new EventsDialog(Current)) d.ShowDialog(this); FillMacro(); cfg.Save(); });
            summary = Theme.Label(p, "", 16, 100, 348, "muted");
            record = Theme.Btn(p, "", 16, 128, 168, 44, delegate { ToggleRecord(); });
            play = Theme.Btn(p, "", 196, 128, 168, 44, delegate { if (!Busy) { countdown = cfg.Delay; playing = true; } else StopAll(); });
            Theme.Label(p, "Швидкість", 16, 186, 160, "muted"); Theme.Label(p, "Запис руху, Гц", 196, 186, 160, "muted");
            speed = Theme.Combo(p, 16, 210, 168, "0.25×", "0.5×", "0.75×", "1×", "1.5×", "2×", "3×", "4×");
            hz = Theme.Combo(p, 196, 210, 168, "30", "60", "120", "144");
            Theme.Label(p, "Повторювати", 16, 246, 200, "muted");
            repeat = Theme.Combo(p, 16, 270, 180, "Кількість разів", "Протягом, с", "Безкінечно");
            repeatValue = Theme.Number(p, 208, 270, 156, 1, 1000000, 1);
            repeat.SelectedIndexChanged += delegate { repeatValue.Visible = repeat.SelectedIndex != 2; };
            Theme.Label(p, "Власна клавіша макросу", 16, 308, 200, null);
            macroKey = Theme.Btn(p, "", 244, 304, 120, 30, delegate
            {
                if (Busy) return;
                using (var k = new KeyDialog(true)) if (k.ShowDialog(this) == DialogResult.OK)
                {
                    int r = k.Result;
                    if (r != 0 && (r == cfg.KeyClick || r == cfg.KeyRecord || r == cfg.KeyPlay || cfg.Macros.Exists(m => m != Current && m.Hotkey == r))) { MessageBox.Show(this, "Ця клавіша вже зайнята."); return; }
                    Current.Hotkey = r; macroKey.Text = Theme.KeyName(r);
                }
            });
            Theme.Btn(p, "Імпорт…", 16, 348, 168, 30, delegate { Import(); });
            Theme.Btn(p, "Експорт…", 196, 348, 168, 30, delegate { Export(); });

            start = Theme.Btn(this, "", 16, 450, 348, 56, delegate { if (Busy) StopAll(); else if (Prepare()) { playing = false; if (cfg.Target == 1) RunClick(); else countdown = cfg.Delay; } });
            start.Font = Theme.Font(14, true);
            status = Theme.Label(this, "", 16, 510, 348, "muted"); status.TextAlign = ContentAlignment.MiddleCenter;
        }

        // Easter eggs
        void CardClick(bool claude)
        {
            if (claude)
            {
                if (++claudeClicks < 3) return;
                claudeClicks = 0;
                string[] lines = { "Клац-клац. Це я, Claude!", "Мишка просить відпустку", "Кліків у тебе: " + cfg.Stats.Clicks, "404: палець не знайдено" };
                Egg("claude3", false, lines[new Random().Next(lines.Length)]);
            }
            else
            {
                phoenixClicks++;
                if (phoenixClicks == 5) Egg("phoneix5", true, "Phoneix відроджується!");
                if (phoenixClicks < 10) return;
                phoenixClicks = 0;
                cfg.PhoenixUnlocked = true; cfg.Style = Theme.Phoenix; Recolor(); cfg.Save();
                Egg("phoneix10", true, "Тему «Фенікс» відкрито!");
            }
        }
        // Remembers a found egg and throws a party.
        void Egg(string id, bool fire, string text)
        {
            if (!cfg.Found.Contains(id)) cfg.Found.Add(id);
            UpdateAbout(); cfg.Save();
            Sounds.Play(Sounds.Kind.Secret);
            new Party(this, fire, text).Show();
        }
        void Unlock(int style, string id)
        {
            if (Busy) return;
            if (!cfg.Secrets.Contains(style)) cfg.Secrets.Add(style);
            cfg.Style = style; Recolor();
            Egg(id, false, "Стиль «" + Secret.Names[style - Theme.Matrix] + "» відкрито!");
        }
        void UpdateAbout() { about.Text = "Версія: реліз 1.0  •  пасхалок: " + cfg.Found.Count + "/" + EggCount; }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            typed.Add(keyData & Keys.KeyCode);
            if (typed.Count > 10) typed.RemoveAt(0);
            string tail = string.Join(" ", typed.ConvertAll(k => k.ToString()).ToArray());
            if (tail.EndsWith("Up Up Down Down Left Right Left Right B A")) { typed.Clear(); Egg("konami", false, "+30 життів!"); }
            else if (Busy) { }
            else if (tail.EndsWith("G L I T C H")) { typed.Clear(); cfg.Style = Theme.Cyber; Recolor(); Egg("glitch", false, "GL1TCH: ОК"); }
            else if (tail.EndsWith("M A T R I X")) { typed.Clear(); Unlock(Theme.Matrix, "matrix"); }
            else if (tail.EndsWith("S A K U R A")) { typed.Clear(); Unlock(Theme.Sakura, "sakura"); }
            else if (tail.EndsWith("W I N D9 D5")) { typed.Clear(); Unlock(Theme.Retro, "win95"); }
            else if (tail.EndsWith("C L A U D E")) { typed.Clear(); Egg("hello", false, "Привіт! Я тут :)"); }
            else if (tail.EndsWith("P H O N E I X")) { typed.Clear(); Egg("call", true, "Phoneix почув тебе!"); }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        void ShowPage(int page)
        {
            if (Busy) return;
            if (Party.Current != null) Party.Current.Close();
            clickPage.Visible = page == 0; macroPage.Visible = page == 1; authorsPage.Visible = page == 2;
            start.Visible = page == 0; status.Visible = page != 2;
            tabClick.Tag = page == 0 ? "tabOn" : "tab"; tabMacro.Tag = page == 1 ? "tabOn" : "tab"; tabAuthors.Tag = page == 2 ? "tabOn" : "tab";
            Recolor();
        }

        void Recolor()
        {
            Theme.Resolve(cfg.Theme, cfg.Style); BackColor = Theme.Back; ForeColor = Theme.Fore;
            TopMost = cfg.TopMost; Opacity = Math.Min(cfg.Opacity / 100.0, Theme.Glass ? 0.96 : 1.0);
            Sounds.Enabled = cfg.Sound; Sounds.Volume = cfg.Volume; Glitch.Animate = cfg.Animations;
            bool busy = engine.Running || countdown > 0;
            start.Tag = busy ? "danger" : "accent";
            record.Tag = hooks.Recording != null ? "danger" : null;
            play.Tag = busy ? "danger" : "accent";
            Theme.Apply(this); Invalidate(true);
            start.Text = (busy ? "СТОП" : "СТАРТ") + "   " + Theme.KeyName(cfg.KeyClick);
            record.Text = (hooks.Recording != null ? "Зупинити запис  " : "● Записати  ") + Theme.KeyName(cfg.KeyRecord);
            play.Text = (busy ? "■ Стоп  " : "▶ Відтворити  ") + Theme.KeyName(cfg.KeyPlay);
        }

        Macro Current { get { return cfg.Macros[cfg.Current]; } }
        bool Busy { get { return engine.Running || countdown > 0 || hooks.Recording != null; } }

        void Fill()
        {
            loading = true;
            button.SelectedIndex = cfg.Button; type.SelectedIndex = cfg.ClickType; target.SelectedIndex = cfg.Target;
            stopMode.SelectedIndex = cfg.StopMode;
            stopValue.Visible = cfg.StopMode != 0;
            loading = false;
            UpdateKeys();
            UpdateCps(true); UpdatePoints(); FillList(); ShowPage(0); UpdateAbout();
        }
        // Shows settings loaded from a file.
        void Load_(Config c)
        {
            cfg = c; loading = true;
            hours.Value = c.Hours; mins.Value = c.Minutes; secs.Value = c.Seconds; millis.Value = c.Millis; jitter.Value = c.Jitter;
            stopValue.Value = c.StopMode == 2 ? c.StopSeconds : c.StopCount;
            loading = false;
            Fill();
        }
        void UpdateKeys()
        {
            keyBtn.Text = cfg.KeyList.Count == 0 ? "немає" : cfg.KeyList.Count == 1 ? Theme.KeyName(cfg.KeyList[0]) : "Клавіш: " + cfg.KeyList.Count;
        }
        void UpdatePoints() { pointsInfo.Text = "Збережено точок: " + cfg.Points.Count + " (обходяться по черзі)"; }
        // An exact rate typed or dragged by the user; the interval fields only show it rounded.
        void SetCps(int value, bool updateBox)
        {
            cfg.Cps = value;
            int ms = (int)Math.Round(1000.0 / value);
            loading = true;
            hours.Value = mins.Value = 0; secs.Value = ms / 1000; millis.Value = ms % 1000;
            cps.Value = value; if (updateBox) cpsBox.Value = value;
            loading = false;
        }
        // Brings the slider and the CPS box in line with the interval.
        void UpdateCps(bool move)
        {
            double ms = Math.Max(1, (double)(hours.Value * 3600000 + mins.Value * 60000 + secs.Value * 1000 + millis.Value));
            int v = cfg.Cps > 0 ? cfg.Cps : (int)Math.Max(1, Math.Min(1000, Math.Round(1000.0 / ms)));
            if (!move) return;
            bool was = loading; loading = true;
            cps.Value = v; cpsBox.Value = v;
            loading = was;
        }
        void FillList()
        {
            loading = true; macros.Clear();
            foreach (var m in cfg.Macros) macros.Items.Add(m);
            macros.SelectedIndex = cfg.Current; loading = false; FillMacro();
        }
        void FillMacro()
        {
            var m = Current;
            speed.SelectedIndex = m.Speed; hz.SelectedItem = m.Hz.ToString(); repeat.SelectedIndex = m.RepeatMode;
            repeatValue.Value = Math.Max(1, Math.Min(1000000, m.RepeatValue)); repeatValue.Visible = m.RepeatMode != 2;
            macroKey.Text = Theme.KeyName(m.Hotkey);
            double total = 0; foreach (var e in m.Events) total += e.Delay;
            summary.Text = m.Events.Count == 0 ? "Порожній макрос. Натисніть «Записати»." : string.Format("Подій: {0}, тривалість: {1:0.0} с", m.Events.Count, total / 1000);
        }
        void ReadMacro()
        {
            if (cfg.Current >= cfg.Macros.Count) return;
            var m = Current;
            m.Speed = speed.SelectedIndex; m.Hz = int.Parse((string)hz.SelectedItem ?? "60");
            m.RepeatMode = repeat.SelectedIndex; m.RepeatValue = (int)repeatValue.Value;
        }
        void Read()
        {
            cfg.Button = button.SelectedIndex; cfg.ClickType = type.SelectedIndex; cfg.Target = target.SelectedIndex;
            cfg.Hours = (int)hours.Value; cfg.Minutes = (int)mins.Value; cfg.Seconds = (int)secs.Value; cfg.Millis = (int)millis.Value;
            cfg.Jitter = (int)jitter.Value;
            if (cfg.StopMode == 1) cfg.StopCount = (int)stopValue.Value; if (cfg.StopMode == 2) cfg.StopSeconds = (int)stopValue.Value;
            ReadMacro();
        }

        void AddMacro(Macro m) { cfg.Macros.Add(m); cfg.Current = cfg.Macros.Count - 1; FillList(); cfg.Save(); }
        void Rename()
        {
            if (Busy) return;
            using (var d = new Dialog("Назва макросу", 320, 110))
            {
                var t = new TextBox { Left = Theme.S(16), Top = Theme.S(18), Width = Theme.S(288), Text = Current.Name }; d.Controls.Add(t);
                var ok = Theme.Btn(d, "OK", 204, 60, 100, 34, delegate { d.DialogResult = DialogResult.OK; }); ok.Tag = "accent"; d.AcceptButton = ok;
                Theme.Apply(d);
                if (d.ShowDialog(this) == DialogResult.OK && t.Text.Trim() != "") { ReadMacro(); Current.Name = t.Text.Trim(); FillList(); cfg.Save(); }
            }
        }
        void Export()
        {
            if (Busy) return; ReadMacro();
            string name = string.Join("_", Current.Name.Split(Path.GetInvalidFileNameChars()));
            using (var d = new SaveFileDialog { Filter = "Макрос QuickTap (*.qtm)|*.qtm", FileName = name + ".qtm" })
                if (d.ShowDialog(this) == DialogResult.OK)
                    try { using (var s = File.Create(d.FileName)) new XmlSerializer(typeof(Macro)).Serialize(s, Current); }
                    catch (Exception e) { MessageBox.Show(this, "Не вдалося зберегти: " + e.Message); }
        }
        void Import()
        {
            if (Busy) return; ReadMacro();
            using (var d = new OpenFileDialog { Filter = "Макрос QuickTap (*.qtm)|*.qtm" })
                if (d.ShowDialog(this) == DialogResult.OK)
                    try
                    {
                        Macro m; using (var s = File.OpenRead(d.FileName)) m = (Macro)new XmlSerializer(typeof(Macro)).Deserialize(s);
                        if (m.Speed < 0 || m.Speed >= Engine.Speeds.Length) m.Speed = 3;
                        if (m.Hz != 30 && m.Hz != 60 && m.Hz != 120 && m.Hz != 144) m.Hz = 60;
                        if (m.RepeatMode < 0 || m.RepeatMode > 2) m.RepeatMode = 0;
                        m.Hotkey = 0; AddMacro(m);
                    }
                    catch (Exception) { MessageBox.Show(this, "Це не файл макросу QuickTap."); }
        }

        bool Prepare()
        {
            Read();
            if (cfg.Button == 3 && cfg.KeyList.Count == 0) { MessageBox.Show(this, "Додайте клавішу («Клавіші клавіатури») або виберіть кнопку миші."); return false; }
            if (cfg.Target == 1 && cfg.Button < 3 && cfg.Points.Count == 0) { MessageBox.Show(this, "Додайте хоча б одну точку («Точки…»)."); return false; }
            int ms = (int)Math.Min(int.MaxValue, cfg.IntervalMs);
            if (cfg.ConfirmFast && ms < 10 && cfg.ClickType != 2 && confirmedMs != ms)
            {
                if (MessageBox.Show(this, "Понад 100 кліків/с може «підвісити» деякі програми. Зупинити можна клавішею " + Theme.KeyName(cfg.KeyClick) + " або Esc. Продовжити?", "Дуже висока швидкість", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return false;
                confirmedMs = ms;
            }
            return true;
        }
        void RunClick() { cfg.Save(); engine.Click(cfg); Started(); }
        void RunPlay()
        {
            ReadMacro(); cfg.Save();
            if (Current.Events.Count == 0) { status.Text = "Макрос порожній"; Recolor(); return; }
            engine.Play(Current, cfg.Stats); Started();
        }
        void Started()
        {
            Recolor(); Sounds.Play(Sounds.Kind.Start);
            if (cfg.ToTray) { tray.Visible = true; Hide(); }
        }
        void StopAll() { countdown = 0; engine.Stop(); status.Text = ""; Recolor(); }
        void OnFinished()
        {
            if (engine.Running) return;
            if (tray.Visible) Restore();
            Sounds.Play(Sounds.Kind.Stop); status.Text = "Зупинено. Виконано: " + engine.Done; FillMacro(); Recolor(); cfg.Save();
            if (cfg.Stats.Clicks >= 10000 && !cfg.Found.Contains("10000")) Egg("10000", false, "10 000 кліків! Легенда!");
            else if (cfg.Stats.Clicks >= 1000 && !cfg.Found.Contains("1000")) Egg("1000", false, "1000 кліків!");
        }
        void ToggleRecord()
        {
            if (hooks.Recording != null)
            {
                var m = hooks.Recording; hooks.StopRecording();
                // the click on the "stop" button itself is not part of the macro
                if (Bounds.Contains(Cursor.Position))
                {
                    int i = m.Events.FindLastIndex(e => e.Type == Ev.ButtonDown);
                    if (i >= 0 && Bounds.Contains(new Point(m.Events[i].X, m.Events[i].Y))) m.Events.RemoveRange(i, m.Events.Count - i);
                }
                cfg.Stats.Recordings++; status.Text = "Записано"; FillMacro(); cfg.Save();
            }
            else
            {
                if (engine.Running || countdown > 0) return;
                if (Current.Events.Count > 0 && ContainsFocus && MessageBox.Show(this, "Перезаписати «" + Current.Name + "»?", "QuickTap", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                ReadMacro(); hooks.Record(Current); status.Text = "Триває запис…";
            }
            Recolor();
        }

        int lastShown = -1; DateTime nextSecond;
        void Tick()
        {
            if (countdown > 0)
            {
                if (countdown != lastShown) { lastShown = countdown; nextSecond = DateTime.UtcNow.AddSeconds(1); status.Text = "Старт через " + countdown + "… наведіть курсор"; if (playing) summary.Text = status.Text; Recolor(); }
                else if (DateTime.UtcNow >= nextSecond)
                {
                    countdown--;
                    if (countdown == 0) { lastShown = -1; status.Text = ""; if (playing) { FillMacro(); RunPlay(); } else RunClick(); }
                }
            }
            else
            {
                lastShown = -1;
                if (engine.Running) status.Text = "Працює: " + engine.Done + "  (Esc — стоп)";
                if (hooks.Recording != null) status.Text = summary.Text = "Триває запис… подій: " + hooks.Recording.Events.Count;
            }
        }

        // Called from the keyboard hook: answer fast, do the work later.
        bool OnHotkey(Keys k)
        {
            if (Form.ActiveForm != null && Form.ActiveForm != this) return false;   // a dialog is open
            if (Visible && !CanFocus) return false;
            // while something is running, stop keys work even with Ctrl / Shift / Alt held down
            if (engine.Running || countdown > 0)
            {
                Keys bare = k & Keys.KeyCode;
                if (bare == Keys.Escape || (int)bare == cfg.KeyClick) k = bare;
            }
            int code = (int)k; Action a = null;
            if (k == Keys.Escape) { if (engine.Running || countdown > 0) a = StopAll; }
            else if (code == cfg.KeyClick) a = delegate
            {
                if (hooks.Recording != null) return;
                if (engine.Running || countdown > 0) StopAll(); else if (Prepare()) RunClick();
            };
            else if (code == cfg.KeyRecord) a = ToggleRecord;
            else
            {
                int i = code == cfg.KeyPlay ? cfg.Current : cfg.Macros.FindIndex(m => m.Hotkey == code && code != 0);
                if (i >= 0) a = delegate
                {
                    if (hooks.Recording != null) return;
                    if (engine.Running || countdown > 0) { StopAll(); return; }
                    ReadMacro(); if (i != cfg.Current) { cfg.Current = i; FillList(); }
                    RunPlay();
                };
            }
            if (a == null) return false;
            BeginInvoke(a); return true;
        }

        [STAThread]
        static void Main()
        {
            bool first;
            using (var mutex = new System.Threading.Mutex(true, "QuickTap.Single", out first))
            {
                if (!first) { MessageBox.Show("QuickTap уже запущено."); return; }
                if (Environment.OSVersion.Platform == PlatformID.Win32NT) Native.SetProcessDPIAware();
                Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm());
            }
        }
    }
}
