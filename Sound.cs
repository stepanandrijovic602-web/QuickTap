using System;
using System.Collections.Generic;
using System.IO;
using System.Media;

namespace QuickTap
{
    // All sounds are synthesised here; every style has its own voice.
    static class Sounds
    {
        public static bool Enabled = true;
        public static int Volume = 50;
        public enum Kind { Click, Start, Stop, Secret }
        static readonly Dictionary<string, SoundPlayer> cache = new Dictionary<string, SoundPlayer>();
        const int Rate = 22050;

        // wave: 0 sine, 1 square, 2 triangle, 3 noise
        struct Voice { public int Wave; public double Base, Slide; public int Ms; public Voice(int w, double f, double slide, int ms) { Wave = w; Base = f; Slide = slide; Ms = ms; } }
        static Voice For(int style)
        {
            switch (style)
            {
                case Theme.Win10: return new Voice(0, 1200, 0, 35);
                case Theme.Win7: return new Voice(0, 880, 220, 90);
                case Theme.Win11: return new Voice(2, 700, 120, 55);
                case Theme.Blocks: return new Voice(3, 300, -120, 60);
                case Theme.Roblox: return new Voice(0, 420, 520, 60);
                case Theme.Cyber: return new Voice(1, 1500, -1100, 70);
                case Theme.Phoenix: return new Voice(2, 330, 660, 130);
                case Theme.Matrix: return new Voice(1, 990, 0, 30);
                case Theme.Space: return new Voice(0, 1400, -900, 140);
                case Theme.Sakura: return new Voice(0, 1568, 0, 120);
                case Theme.Retro: return new Voice(1, 440, 0, 45);
                case Theme.XP: return new Voice(2, 587, 294, 80);
                case Theme.Ocean: return new Voice(0, 260, 380, 100);
                case Theme.Forest: return new Voice(2, 520, -90, 60);
                case Theme.Sunset: return new Voice(0, 660, -160, 110);
                case Theme.Black: return new Voice(0, 180, 0, 40);
                default: return new Voice(0, 1046, 260, 75);
            }
        }

        public static void Play(Kind kind)
        {
            if (!Enabled || Volume <= 0) return;
            try
            {
                string key = kind + " " + Theme.Style + " " + Volume;
                SoundPlayer player;
                if (!cache.TryGetValue(key, out player))
                {
                    var v = For(Theme.Style);
                    double[] notes; int ms = v.Ms;
                    if (kind == Kind.Start) { notes = new[] { 1.0, 1.5 }; ms = 80; }
                    else if (kind == Kind.Stop) { notes = new[] { 1.5, 1.0 }; ms = 80; }
                    else if (kind == Kind.Secret) { notes = new[] { 1.0, 1.25, 1.5, 2.0 }; ms = 110; }
                    else notes = new[] { 1.0 };
                    player = cache[key] = new SoundPlayer(Wav(v, notes, ms, Volume / 100.0));
                    player.Load();
                }
                player.Play();
            }
            catch (Exception) { }   // no sound device: stay silent
        }

        static MemoryStream Wav(Voice v, double[] notes, int ms, double volume)
        {
            int per = Rate * ms / 1000, total = per * notes.Length;
            var s = new MemoryStream(); var w = new BinaryWriter(s);
            w.Write("RIFF".ToCharArray()); w.Write(36 + total * 2); w.Write("WAVEfmt ".ToCharArray());
            w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write("data".ToCharArray()); w.Write(total * 2);
            var rnd = new Random(1);
            foreach (double note in notes)
            {
                double phase = 0, noise = 0;
                for (int i = 0; i < per; i++)
                {
                    double t = (double)i / per;
                    phase += (v.Base * note + v.Slide * t) / Rate;
                    double x = Math.Sin(phase * Math.PI * 2);
                    if (v.Wave == 1) x = Math.Sign(x) * 0.5;
                    else if (v.Wave == 2) x = Math.Asin(x) * 2 / Math.PI;
                    else if (v.Wave == 3) { if (i % 6 == 0) noise = rnd.NextDouble() * 2 - 1; x = noise * 0.7 + x * 0.3; }
                    double envelope = Math.Min(1, i / 60.0) * Math.Pow(1 - t, 2);
                    w.Write((short)(x * envelope * volume * 12000));
                }
            }
            s.Position = 0; return s;
        }
    }
}
