using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace QuickTap
{
    static class Autostart
    {
        const string Key = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public static bool Enabled
        {
            get
            {
                try { using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(Key)) return k != null && k.GetValue("QuickTap") != null; }
                catch (Exception) { return false; }
            }
            set
            {
                try
                {
                    using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Key))
                        if (value) k.SetValue("QuickTap", "\"" + Application.ExecutablePath + "\""); else k.DeleteValue("QuickTap", false);
                }
                catch (Exception e) { MessageBox.Show("Не вдалося змінити автозапуск: " + e.Message); }
            }
        }
    }

    // Settings split into four pages.
    class SettingsDialog : Dialog
    {
        public Config Imported;    // set when the user loads settings from a file

        public SettingsDialog(Config cfg) : base("Налаштування", 380, 420)
        {
            string[] titles = { "Вигляд", "Звук", "Клавіші", "Інше" };
            bool resetStats = false;
            var pages = new Panel[4]; var tabs = new Button[4];
            Action<int> show = delegate(int n)
            {
                for (int i = 0; i < 4; i++) { pages[i].Visible = i == n; tabs[i].Tag = i == n ? "tabOn" : "tab"; }
                Theme.Apply(this); Invalidate(true);
            };
            for (int i = 0; i < 4; i++)
            {
                int n = i;
                tabs[i] = Theme.Btn(this, titles[i], 10 + i * 91, 8, 87, 32, delegate { show(n); });
                pages[i] = new GlassPanel { Left = 0, Top = Theme.S(48), Width = Theme.S(380), Height = Theme.S(316) };
                Controls.Add(pages[i]);
            }

            // --- look
            var p = pages[0];
            Theme.Label(p, "Тема", 16, 10, 160, null);
            var theme = Theme.Combo(p, 214, 8, 150, "Як у Windows", "Світла", "Темна"); theme.SelectedIndex = cfg.Theme;
            var ids = new List<int> { 0, 1, 2, 3, 4, 5 };
            for (int id = Theme.XP; id <= Theme.Lavender; id++) ids.Add(id);
            if (cfg.PhoenixUnlocked) ids.Add(Theme.Phoenix);
            foreach (int id in cfg.Secrets) if (id >= Theme.Matrix && id <= Theme.Retro && !ids.Contains(id)) ids.Add(id);
            Theme.Label(p, "Стиль", 16, 48, 160, null);
            var style = Theme.Combo(p, 214, 46, 150, "Windows 10", "Windows 7", "Windows 11", "Minecraft", "Roblox", "Glitch");
            foreach (int id in ids) if (id > Theme.Cyber) style.Items.Add(id == Theme.Phoenix ? "Фенікс" : Secret.Names[id - Theme.Matrix]);
            style.SelectedIndex = Math.Max(0, ids.IndexOf(cfg.Style));
            Theme.Label(p, "Непрозорість вікна, %", 16, 90, 190, null);
            var opacity = Theme.Number(p, 264, 88, 100, 40, 100, cfg.Opacity);
            var animate = Check(p, "Анімації фону та карток", 128, cfg.Animations);
            var top = Check(p, "Поверх усіх вікон", 160, cfg.TopMost);

            // --- sound
            p = pages[1];
            var sound = Check(p, "Звуки увімкнені", 10, cfg.Sound);
            Theme.Label(p, "Гучність, %", 16, 48, 190, null);
            var volume = Theme.Number(p, 264, 46, 100, 0, 100, cfg.Volume);
            Theme.Btn(p, "Прослухати", 16, 90, 160, 34, delegate
            {
                bool on = Sounds.Enabled; int v = Sounds.Volume, s = Theme.Style;
                Sounds.Enabled = true; Sounds.Volume = (int)volume.Value; Theme.Style = ids[style.SelectedIndex];
                Sounds.Play(Sounds.Kind.Secret);
                Sounds.Enabled = on; Sounds.Volume = v; Theme.Style = s;
            });
            var hint = Theme.Label(p, "Кожен стиль звучить по-своєму. Під час клікання звуки не грають на кожен клік.", 16, 134, 348, "muted"); hint.Height = Theme.S(60);

            // --- hotkeys
            p = pages[2];
            string[] names = { "Клікер старт/стоп", "Запис макросу", "Відтворення" };
            int[] keys = { cfg.KeyClick, cfg.KeyRecord, cfg.KeyPlay };
            var keyButtons = new Button[3];
            for (int i = 0; i < 3; i++)
            {
                int n = i; Theme.Label(p, names[n], 16, 12 + n * 42, 180, null);
                keyButtons[n] = Theme.Btn(p, Theme.KeyName(keys[n]), 224, 8 + n * 42, 140, 32, delegate
                {
                    using (var k = new KeyDialog(true)) if (k.ShowDialog(this) == DialogResult.OK && k.Result != 0)
                    {
                        if (Array.IndexOf(keys, k.Result) >= 0 && keys[n] != k.Result) { MessageBox.Show("Ця клавіша вже зайнята."); return; }
                        keys[n] = k.Result; keyButtons[n].Text = Theme.KeyName(k.Result);
                    }
                });
            }
            Theme.Btn(p, "Стандартні клавіші", 16, 144, 200, 34, delegate
            {
                keys[0] = (int)Keys.F7; keys[1] = (int)Keys.F8; keys[2] = (int)Keys.F9;
                for (int i = 0; i < 3; i++) keyButtons[i].Text = Theme.KeyName(keys[i]);
            });

            // --- behaviour and data
            p = pages[3];
            Theme.Label(p, "Відлік перед стартом, с", 16, 10, 200, null);
            var delay = Theme.Number(p, 264, 8, 100, 1, 10, cfg.Delay);
            var tray = Check(p, "Згортати в трей під час роботи", 46, cfg.ToTray);
            var autostart = Check(p, "Запускати разом із Windows", 76, Autostart.Enabled);
            var confirm = Check(p, "Попереджати про понад 100 кліків/с", 106, cfg.ConfirmFast);
            Theme.Btn(p, "Експорт налаштувань", 16, 150, 170, 34, delegate
            {
                using (var d = new SaveFileDialog { Filter = "Налаштування QuickTap (*.xml)|*.xml", FileName = "QuickTap.xml" })
                    if (d.ShowDialog(this) == DialogResult.OK)
                        try { using (var s = File.Create(d.FileName)) new XmlSerializer(typeof(Config)).Serialize(s, cfg); }
                        catch (Exception e) { MessageBox.Show("Не вдалося зберегти: " + e.Message); }
            });
            Theme.Btn(p, "Імпорт налаштувань", 194, 150, 170, 34, delegate
            {
                using (var d = new OpenFileDialog { Filter = "Налаштування QuickTap (*.xml)|*.xml" })
                    if (d.ShowDialog(this) == DialogResult.OK)
                        try
                        {
                            Config c; using (var s = File.OpenRead(d.FileName)) c = (Config)new XmlSerializer(typeof(Config)).Deserialize(s);
                            c.Fix(); Imported = c; DialogResult = DialogResult.OK;
                        }
                        catch (Exception) { MessageBox.Show("Це не файл налаштувань QuickTap."); }
            });
            Theme.Btn(p, "Скинути статистику", 16, 192, 170, 34, delegate
            {
                if (MessageBox.Show("Обнулити всю статистику?", "QuickTap", MessageBoxButtons.YesNo) == DialogResult.Yes) resetStats = true;
            });

            Theme.Btn(this, "Зберегти", 244, 372, 120, 36, delegate
            {
                if (resetStats) cfg.Stats = new Stats();
                cfg.KeyClick = keys[0]; cfg.KeyRecord = keys[1]; cfg.KeyPlay = keys[2];
                cfg.Theme = theme.SelectedIndex; cfg.Style = ids[style.SelectedIndex];
                cfg.Opacity = (int)opacity.Value; cfg.Animations = animate.Checked; cfg.TopMost = top.Checked;
                cfg.Sound = sound.Checked; cfg.Volume = (int)volume.Value;
                cfg.Delay = (int)delay.Value; cfg.ToTray = tray.Checked; cfg.ConfirmFast = confirm.Checked;
                if (autostart.Checked != Autostart.Enabled) Autostart.Enabled = autostart.Checked;
                DialogResult = DialogResult.OK;
            }).Tag = "accent";
            Theme.Btn(this, "Скасувати", 116, 372, 120, 36, delegate { DialogResult = DialogResult.Cancel; });
            show(0);
        }

        static CheckBox Check(Control p, string text, int y, bool value)
        {
            var c = new CheckBox { Text = text, Left = Theme.S(16), Top = Theme.S(y), Width = Theme.S(348), Height = Theme.S(26), Checked = value };
            p.Controls.Add(c); return c;
        }
    }
}
