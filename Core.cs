using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace QuickTap
{
    static class Native
    {
        public const int INPUT_MOUSE = 0, INPUT_KEYBOARD = 1;
        public static readonly IntPtr Mine = new IntPtr(0x51544150);
        [StructLayout(LayoutKind.Sequential)] public struct MOUSEINPUT { public int dx, dy; public int mouseData; public uint dwFlags, time; public IntPtr dwExtraInfo; }
        [StructLayout(LayoutKind.Sequential)] public struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public IntPtr dwExtraInfo; }
        [StructLayout(LayoutKind.Explicit)] public struct UNION { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }
        [StructLayout(LayoutKind.Sequential)] public struct INPUT { public int type; public UNION u; }
        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int x, y; }
        [StructLayout(LayoutKind.Sequential)] public struct MSLL { public POINT pt; public int mouseData; public uint flags, time; public IntPtr extra; }
        [StructLayout(LayoutKind.Sequential)] public struct KBDLL { public int vk, scan; public uint flags, time; public IntPtr extra; }
        public delegate IntPtr HookProc(int code, IntPtr w, IntPtr l);
        [DllImport("user32.dll", SetLastError = true)] public static extern uint SendInput(uint n, INPUT[] inputs, int size);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vk);
        [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
        [DllImport("user32.dll")] public static extern uint MapVirtualKey(uint code, uint type);
        [DllImport("user32.dll")] public static extern IntPtr SetWindowsHookEx(int id, HookProc p, IntPtr mod, uint thread);
        [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
        [DllImport("kernel32.dll")] public static extern IntPtr GetModuleHandle(string name);
        [DllImport("winmm.dll")] public static extern uint timeBeginPeriod(uint ms);
        [DllImport("winmm.dll")] public static extern uint timeEndPeriod(uint ms);
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();

        static void Send(INPUT i) { SendInput(1, new INPUT[] { i }, Marshal.SizeOf(typeof(INPUT))); }

        // button: 0 left, 1 right, 2 middle, 3/4 side buttons
        public static void Button(int button, bool down)
        {
            INPUT i = new INPUT(); i.type = INPUT_MOUSE;
            uint[] d = { 0x0002, 0x0008, 0x0020, 0x0080, 0x0080 }, u = { 0x0004, 0x0010, 0x0040, 0x0100, 0x0100 };
            i.u.mi.dwFlags = down ? d[button] : u[button];
            if (button >= 3) i.u.mi.mouseData = button - 2;
            i.u.mi.dwExtraInfo = Mine; Send(i);
        }
        public static void Wheel(int delta, bool horizontal)
        {
            INPUT i = new INPUT(); i.type = INPUT_MOUSE;
            i.u.mi.dwFlags = horizontal ? 0x1000u : 0x0800u; i.u.mi.mouseData = delta; i.u.mi.dwExtraInfo = Mine; Send(i);
        }
        public static void Key(int vk, bool down, bool extended)
        {
            INPUT i = new INPUT(); i.type = INPUT_KEYBOARD;
            i.u.ki.wVk = (ushort)vk; i.u.ki.wScan = (ushort)MapVirtualKey((uint)vk, 0);
            i.u.ki.dwFlags = (down ? 0u : 2u) | (extended ? 1u : 0u); i.u.ki.dwExtraInfo = Mine; Send(i);
        }
    }

    public class ClickPoint { public int X, Y; }
    public enum Ev { Move, ButtonDown, ButtonUp, Wheel, HWheel, KeyDown, KeyUp }
    public class MacroEvent { public Ev Type; public double Delay; public int X, Y, Code; public bool Extended; }
    public class Macro
    {
        public string Name = "Макрос 1";
        public int Hotkey = 0;
        public int Speed = 3;          // index in Engine.Speeds
        public int Hz = 60;
        public int RepeatMode = 0;     // 0 count, 1 seconds, 2 forever
        public int RepeatValue = 1;
        public List<MacroEvent> Events = new List<MacroEvent>();
        public override string ToString() { return Name; }
    }
    public class Stats { public long Clicks, Keys, Runs, Loops, Recordings; public double PeakCps; }
    public class Config
    {
        public int Button = 0, ClickType = 0, ExtraKey = 0;
        public int Cps = 0;            // typed clicks per second; 0 = use the interval fields
        public List<int> KeyList = new List<int>();
        public int Hours = 0, Minutes = 0, Seconds = 0, Millis = 100, Jitter = 0;
        public int Target = 0, StopMode = 0, StopCount = 100, StopSeconds = 60;
        public List<ClickPoint> Points = new List<ClickPoint>();
        public int KeyClick = (int)Keys.F7, KeyRecord = (int)Keys.F8, KeyPlay = (int)Keys.F9;
        public int Theme = 0;          // 0 system, 1 light, 2 dark
        public bool Sound = true, Animations = true, ConfirmFast = true;
        public int Volume = 50, Opacity = 100, Delay = 3;
        public bool PhoenixUnlocked = false;
        public List<string> Found = new List<string>();     // easter eggs found
        public List<int> Secrets = new List<int>();         // unlocked hidden styles
        public int Style = 0;          // 0 Windows 10, 1 Windows 7, 2 Windows 11, 3 Minecraft, 4 Roblox
        public bool TopMost = false, ToTray = false;
        public List<Macro> Macros = new List<Macro>();
        public int Current = 0;
        public Stats Stats = new Stats();

        // with a portable.txt next to the program, settings stay in its own "data" folder
        public static string Dir
        {
            get
            {
                string here = Path.GetDirectoryName(Application.ExecutablePath);
                if (File.Exists(Path.Combine(here, "portable.txt"))) return Path.Combine(here, "data");
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "QuickTap");
            }
        }
        static string File_ { get { return Path.Combine(Dir, "settings.xml"); } }
        public static Config Load()
        {
            Config c = null;
            try { if (File.Exists(File_)) using (var s = File.OpenRead(File_)) c = (Config)new XmlSerializer(typeof(Config)).Deserialize(s); }
            catch (Exception) { try { File.Copy(File_, File_ + ".bad", true); } catch (Exception) { } }
            if (c == null) c = new Config();
            c.Fix();
            return c;
        }
        // Repairs values from older or hand-edited files.
        public void Fix()
        {
            var c = this;
            c.Volume = Math.Max(0, Math.Min(100, c.Volume)); c.Opacity = Math.Max(40, Math.Min(100, c.Opacity)); c.Delay = Math.Max(1, Math.Min(10, c.Delay));
            if (c.Theme < 0 || c.Theme > 2) c.Theme = 0;
            if (c.Button < 0 || c.Button > 3) c.Button = 0; if (c.ClickType < 0 || c.ClickType > 2) c.ClickType = 0;
            if (c.Target < 0 || c.Target > 1) c.Target = 0; if (c.StopMode < 0 || c.StopMode > 2) c.StopMode = 0;
            if (c.ExtraKey != 0) { c.KeyList.Add(c.ExtraKey); c.ExtraKey = 0; }   // settings from 1.3
            c.Macros.RemoveAll(m => m == null);
            foreach (var m in c.Macros)
            {
                if (m.Speed < 0 || m.Speed > 7) m.Speed = 3;
                if (m.Hz != 30 && m.Hz != 60 && m.Hz != 120 && m.Hz != 144) m.Hz = 60;
                if (m.RepeatMode < 0 || m.RepeatMode > 2) m.RepeatMode = 0;
                if (m.Events == null) m.Events = new List<MacroEvent>();
                m.Events.RemoveAll(e => e == null || (e.Type == Ev.ButtonDown || e.Type == Ev.ButtonUp) && (e.Code < 0 || e.Code > 4));
            }
            if (c.Macros.Count == 0) c.Macros.Add(new Macro());
            if (c.Current < 0 || c.Current >= c.Macros.Count) c.Current = 0;
        }
        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                using (var s = File.Create(File_ + ".tmp")) new XmlSerializer(typeof(Config)).Serialize(s, this);
                File.Copy(File_ + ".tmp", File_, true); File.Delete(File_ + ".tmp");
            }
            catch (Exception) { }
        }
        public double IntervalMs { get { if (Cps > 0) return 1000.0 / Math.Min(1000, Cps); return Math.Max(1.0, Hours * 3600000.0 + Minutes * 60000.0 + Seconds * 1000.0 + Millis); } }
    }

    class Engine
    {
        public static readonly double[] Speeds = { 0.25, 0.5, 0.75, 1, 1.5, 2, 3, 4 };
        Thread thread; volatile bool stop;
        readonly ManualResetEvent wake = new ManualResetEvent(false);
        public bool Running { get { return thread != null && thread.IsAlive; } }
        public Action Finished;
        public long Done;

        public void Stop()
        {
            stop = true; wake.Set();
            if (thread != null && thread != Thread.CurrentThread) thread.Join(1000);
        }
        void Start(Action body)
        {
            if (Running) return;
            stop = false; wake.Reset(); Done = 0;
            thread = new Thread(delegate()
            {
                Native.timeBeginPeriod(1);
                try { body(); }
                finally { Native.timeEndPeriod(1); if (Finished != null) Finished(); }
            });
            thread.IsBackground = true; thread.Priority = ThreadPriority.AboveNormal; thread.Start();
        }
        // Precise wait until the stopwatch reaches 'until' ms. false = stopped.
        bool WaitUntil(Stopwatch sw, double until)
        {
            while (!stop)
            {
                double left = until - sw.Elapsed.TotalMilliseconds;
                if (left <= 0) return true;
                if (left > 2) wake.WaitOne((int)Math.Min(left - 1.5, 100000)); else Thread.SpinWait(50);
            }
            return false;
        }

        public void Click(Config c)
        {
            Stats st = c.Stats;
            int button = c.Button, type = c.ClickType, jitter = c.Jitter, mode = c.StopMode;
            int count = c.StopCount; double limit = c.StopSeconds * 1000.0, interval = c.IntervalMs;
            int[] keys = button == 3 ? c.KeyList.ToArray() : new int[0]; int k = 0;   // keys belong to keyboard mode only
            var points = c.Target == 1 && button < 3 ? c.Points.ToArray() : new ClickPoint[0];
            Start(delegate()
            {
                st.Runs++;
                var rnd = new Random(); var sw = Stopwatch.StartNew();
                double next = 0, windowStart = 0; int inWindow = 0, p = 0;
                while (!stop)
                {
                    if (mode == 2 && sw.Elapsed.TotalMilliseconds >= limit) break;
                    if (points.Length > 0) { Native.SetCursorPos(points[p].X, points[p].Y); p = (p + 1) % points.Length; }
                    if (type == 2)
                    {
                        // Hold: press once and keep it until stopped or the time limit.
                        foreach (int combo in keys) { Press(combo, true); st.Keys++; }
                        if (button < 3) { Native.Button(button, true); st.Clicks++; }
                        Done = 1;
                        if (mode == 2) WaitUntil(sw, limit); else wake.WaitOne();
                        if (button < 3) Native.Button(button, false);
                        for (int i = keys.Length - 1; i >= 0; i--) Press(keys[i], false);
                        break;
                    }
                    int key = 0;
                    if (keys.Length > 0) { key = keys[k]; k = (k + 1) % keys.Length; }
                    if (key != 0 && button == 3)
                    {
                        // keyboard only: double type presses the key twice
                        // keep the key down briefly: many programs miss an instant press
                        double press = Math.Min(30, interval / (2 * (type + 1)));
                        for (int n = 0; n <= type; n++)
                        {
                            Press(key, true);
                            WaitUntil(sw, sw.Elapsed.TotalMilliseconds + press);
                            Press(key, false); st.Keys++;
                            if (n < type) WaitUntil(sw, sw.Elapsed.TotalMilliseconds + press);
                        }
                    }
                                        if (button < 3)
                        for (int n = 0; n <= type; n++) { Native.Button(button, true); Native.Button(button, false); st.Clicks++; inWindow++; }
                    Done++;
                    double now = sw.Elapsed.TotalMilliseconds;
                    if (now - windowStart >= 1000) { st.PeakCps = Math.Max(st.PeakCps, Math.Round(inWindow * 1000 / (now - windowStart))); windowStart = now; inWindow = 0; }
                    if (mode == 1 && Done >= count) break;
                    double step = interval + (jitter > 0 ? (rnd.NextDouble() * 2 - 1) * jitter : 0);
                    next += Math.Max(1.0, step);
                    if (next < now - 50) next = now;   // do not burst after a stall
                    if (mode == 2 && next >= limit) { WaitUntil(sw, limit); break; }
                    if (!WaitUntil(sw, next)) break;
                }
            });
        }

        // A key with optional Ctrl / Shift / Alt, stored as System.Windows.Forms.Keys.
        static void Press(int combo, bool down)
        {
            Keys all = (Keys)combo; int code = (int)(all & Keys.KeyCode);
            var mods = new List<int>();
            if ((all & Keys.Control) != 0) mods.Add(0x11);
            if ((all & Keys.Shift) != 0) mods.Add(0x10);
            if ((all & Keys.Alt) != 0) mods.Add(0x12);
            if (down) foreach (int m in mods) Native.Key(m, true, false);
            Native.Key(code, down, IsExtended(code));
            if (!down) for (int i = mods.Count - 1; i >= 0; i--) Native.Key(mods[i], false, false);
        }

        public void Play(Macro m, Stats st)
        {
            var events = m.Events.ToArray(); double speed = Speeds[m.Speed]; int mode = m.RepeatMode, value = m.RepeatValue;
            if (events.Length == 0) return;
            Start(delegate()
            {
                st.Runs++;
                var keys = new Dictionary<int, bool>(); var buttons = new List<int>();
                var sw = Stopwatch.StartNew(); double next = 0, limit = value * 1000.0;
                try
                {
                    while (!stop)
                    {
                        foreach (var e in events)
                        {
                            next += e.Delay / speed;
                            if (mode == 1 && next >= limit) { WaitUntil(sw, limit); return; }
                            if (!WaitUntil(sw, next)) return;
                            switch (e.Type)
                            {
                                case Ev.Move: Native.SetCursorPos(e.X, e.Y); break;
                                case Ev.ButtonDown: Native.SetCursorPos(e.X, e.Y); Native.Button(e.Code, true); buttons.Add(e.Code); st.Clicks++; break;
                                case Ev.ButtonUp: Native.SetCursorPos(e.X, e.Y); Native.Button(e.Code, false); buttons.Remove(e.Code); break;
                                case Ev.Wheel: Native.Wheel(e.Code, false); break;
                                case Ev.HWheel: Native.Wheel(e.Code, true); break;
                                case Ev.KeyDown: Native.Key(e.Code, true, e.Extended); keys[e.Code] = e.Extended; st.Keys++; break;
                                case Ev.KeyUp: Native.Key(e.Code, false, e.Extended); keys.Remove(e.Code); break;
                            }
                        }
                        Done++; st.Loops++;
                        if (mode == 0 && Done >= value) return;
                        next += 10;
                    }
                }
                finally
                {
                    foreach (var b in buttons) Native.Button(b, false);
                    foreach (var k in keys) Native.Key(k.Key, false, k.Value);
                }
            });
        }
        public static bool IsExtended(int vk) { return (vk >= 0x21 && vk <= 0x2E) || vk == 0x5B || vk == 0x5C || vk == 0x6F || vk == 0xA3 || vk == 0xA5; }
    }

    // Global keyboard and mouse hooks: hotkeys and macro recording.
    class Hooks : IDisposable
    {
        Native.HookProc kp, mp; IntPtr kh, mh;
        readonly Stopwatch sw = new Stopwatch();
        double lastTime, lastMove;
        readonly List<int> downKeys = new List<int>(), downButtons = new List<int>(), swallowed = new List<int>();
        public Func<Keys, bool> Hotkey;      // return true to swallow
        public Macro Recording;

        public void Install()
        {
            kp = Keyboard; mp = Mouse;
            IntPtr mod = Native.GetModuleHandle(null);
            kh = Native.SetWindowsHookEx(13, kp, mod, 0);
            mh = Native.SetWindowsHookEx(14, mp, mod, 0);
        }
        public void Dispose() { if (kh != IntPtr.Zero) Native.UnhookWindowsHookEx(kh); if (mh != IntPtr.Zero) Native.UnhookWindowsHookEx(mh); }

        public void Record(Macro m) { m.Events.Clear(); downKeys.Clear(); downButtons.Clear(); Recording = m; sw.Reset(); sw.Start(); lastTime = 0; lastMove = -1000; }
        public void StopRecording()
        {
            if (Recording == null) return;
            // close anything still held so playback never sticks
            foreach (var k in downKeys.ToArray()) Add(Ev.KeyUp, 0, 0, k, Engine.IsExtended(k));
            var last = Recording.Events.Count > 0 ? Recording.Events[Recording.Events.Count - 1] : null;
            foreach (var b in downButtons.ToArray()) Add(Ev.ButtonUp, last == null ? 0 : last.X, last == null ? 0 : last.Y, b, false);
            Recording = null;
        }
        void Add(Ev t, int x, int y, int code, bool ext)
        {
            // one hour at most; keep what was recorded until the user stops
            if (sw.Elapsed.TotalMinutes > 60 && t == Ev.Move) return;
            double now = sw.Elapsed.TotalMilliseconds;
            Recording.Events.Add(new MacroEvent { Type = t, Delay = Math.Round(now - lastTime, 1), X = x, Y = y, Code = code, Extended = ext });
            lastTime = now;
            
        }

        static Keys Modifiers()
        {
            Keys m = Keys.None;
            if ((Native.GetAsyncKeyState(0x11) & 0x8000) != 0) m |= Keys.Control;
            if ((Native.GetAsyncKeyState(0x10) & 0x8000) != 0) m |= Keys.Shift;
            if ((Native.GetAsyncKeyState(0x12) & 0x8000) != 0) m |= Keys.Alt;
            return m;
        }
        IntPtr Keyboard(int code, IntPtr w, IntPtr l)
        {
            if (code >= 0)
            {
                var k = (Native.KBDLL)Marshal.PtrToStructure(l, typeof(Native.KBDLL));
                if (k.extra != Native.Mine)
                {
                    bool down = (int)w == 0x100 || (int)w == 0x104, ext = (k.flags & 1) != 0;
                    if (!down && swallowed.Remove(k.vk)) return (IntPtr)1;
                    if (down && swallowed.Contains(k.vk)) return (IntPtr)1;   // auto-repeat
                    if (down && Hotkey != null && Hotkey((Keys)k.vk | Modifiers())) { swallowed.Add(k.vk); return (IntPtr)1; }
                    if (Recording != null)
                    {
                        if (down) { if (!downKeys.Contains(k.vk)) downKeys.Add(k.vk); Add(Ev.KeyDown, 0, 0, k.vk, ext); }
                        else if (downKeys.Remove(k.vk)) Add(Ev.KeyUp, 0, 0, k.vk, ext);
                    }
                }
            }
            return Native.CallNextHookEx(kh, code, w, l);
        }
        IntPtr Mouse(int code, IntPtr w, IntPtr l)
        {
            if (code >= 0 && Recording != null)
            {
                var m = (Native.MSLL)Marshal.PtrToStructure(l, typeof(Native.MSLL));
                if (m.extra != Native.Mine)
                {
                    int msg = (int)w, hi = (short)(m.mouseData >> 16), x = m.pt.x, y = m.pt.y, b = -1; bool down = false;
                    if (msg == 0x200)
                    {
                        double now = sw.Elapsed.TotalMilliseconds;
                        if (now - lastMove >= 1000.0 / Recording.Hz) { lastMove = now; Add(Ev.Move, x, y, 0, false); }
                    }
                    else if (msg == 0x201 || msg == 0x202) { b = 0; down = msg == 0x201; }
                    else if (msg == 0x204 || msg == 0x205) { b = 1; down = msg == 0x204; }
                    else if (msg == 0x207 || msg == 0x208) { b = 2; down = msg == 0x207; }
                    else if (msg == 0x20B || msg == 0x20C) { b = 2 + hi; down = msg == 0x20B; }
                    else if (msg == 0x20A) Add(Ev.Wheel, x, y, hi, false);
                    else if (msg == 0x20E) Add(Ev.HWheel, x, y, hi, false);
                    if (b >= 0 && b <= 4)
                    {
                        if (down) { downButtons.Add(b); Add(Ev.ButtonDown, x, y, b, false); }
                        else if (downButtons.Remove(b)) Add(Ev.ButtonUp, x, y, b, false);
                    }
                }
            }
            return Native.CallNextHookEx(mh, code, w, l);
        }
    }
}
