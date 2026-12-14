// Think Fuel sound effects, synthesized from code (OrbitNorth sound standard, Dec 11 2026).
// Gritty comic style: impacts instead of beeps, paper flicks and swishes, brassy stabs, all pushed through saturation and
// a light bit-crush like an old speaker. Run Make-Sounds.ps1 to rebuild every file in Assets/Resources/Audio/Sfx.
// Written for C# 5 so PowerShell's Add-Type can compile it on any Windows PC.
using System;
using System.Collections.Generic;
using System.IO;

namespace ThinkFuelAudio
{
    public static class Sfx
    {
        const int Rate = 44100;
        static Random noise;

        // Peak levels from the standard: menu sounds about 0.45, everyday actions 0.6 to 0.8, big moments up to 0.95.
        const float Menu = .45f;

        /// <summary>Builds every sound into dir (made if missing). Returns the file names written.</summary>
        public static string[] BuildAll(string dir)
        {
            Directory.CreateDirectory(dir);
            var made = new List<string>();
            Action<string, float[], float> save = (name, data, peak) => { Wav(Path.Combine(dir, name + ".wav"), Finish(data, peak)); made.Add(name + ".wav"); };

            // ---------- Menus (the six studio sounds, plus a message chime) ----------
            Seed(1); var tapHp = new HighPass();
            save("ui_tap", Make(.045f, t => tapHp.Run(Noise()) * Env(t, .002f, .035f) * .55f + Sine(t, 2600) * Decay(t, .004f) * .15f, 1.5f, 3), Menu);

            Seed(2); var backBp = new BandPass(.3f, .06f);   // a paper flick that falls away, with a soft low knock
            save("ui_back", Make(.12f, t => backBp.Run(Noise()) * Env(t, .01f, .09f) * 1.3f + Sine(t, Lerp(420, 200, t / .06f)) * Decay(t, .025f) * .45f, 1.6f, 2), Menu);

            Seed(3); var openBp = new BandPass(.4f, .1f);    // a quick upward swish and a bright blip
            save("ui_open", Make(.16f, t => openBp.Run(Noise()) * Env(t, .03f, .1f) * .9f + (t > .05f ? Sine(t, Lerp(700, 1150, (t - .05f) / .05f)) * Decay(t - .05f, .04f) * .35f : 0), 1.6f, 2), Menu);

            Seed(4);
            save("ui_error", Make(.3f, t => Sine(t, Lerp(420, 130, t / .14f) + 25 * Sine(t, 30)) * Decay(t, .09f) * .9f + Sine(t, 70) * Decay(t, .05f) * .5f, 2.4f, 2), Menu);

            Seed(5);                                            // two brass notes up and a coin glint
            save("ui_reward", Make(.42f, t => (Brass(t, 659.3f, .1f) + Brass(t - .08f, 987.8f, .22f)) * .45f
                + (t > .08f ? (Sine(t, 2637) + .4f * Sine(t, 3951)) * Decay(t - .08f, .07f) * .18f : 0), 2.2f, 2), Menu);

            Seed(6); var clank = new HighPass();               // a latch clank, then a short brass rise
            save("ui_unlock", Make(.6f, t => (t < .06f ? clank.Run(Noise()) * Decay(t, .012f) * .8f + Sine(t, 1400) * Decay(t, .02f) * .3f : 0)
                + (Brass(t - .08f, 523.3f, .1f) + Brass(t - .16f, 784f, .1f) + Brass(t - .24f, 1046.5f, .26f)) * .4f, 2.2f, 2), Menu);

            Seed(7); var msgHp = new HighPass();
            save("message_in", Make(.5f, t => (t < .05f ? msgHp.Run(Noise()) * Env(t, .003f, .05f) * .5f : 0)
                + (t > .04f ? (Sine(t, 1046.5f) + .5f * Sine(t, 2093f) + .2f * Sine(t, 3140f)) * Decay(t - .04f, .13f) * .45f : 0), 1.7f, 2), .5f);

            // ---------- Actions ----------
            Seed(8); var keyHp = new HighPass();
            save("key_press", Make(.05f, t => keyHp.Run(Noise()) * Decay(t, .006f) * .6f + Sine(t, 1900) * Decay(t, .01f) * .25f + Sine(t, 180) * Decay(t, .012f) * .35f, 2f, 3), .6f);

            Seed(9);
            save("piece_place", Make(.12f, t => Sine(t, Lerp(150, 55, t / .08f)) * Decay(t, .04f) * .95f + Noise() * Decay(t, .006f) * .5f, 2.6f, 2), .7f);

            float[] cardTone = { .35f, .3f, .4f }; float[] cardLen = { .13f, .12f, .14f };
            for (int v = 0; v < 3; v++)                          // three flicks so a run of moves doesn't sound robotic
            {
                Seed(20 + v); var bp = new BandPass(cardTone[v], .08f); float len = cardLen[v];
                save("card_move_" + (v + 1), Make(len, t => bp.Run(Noise()) * Env(t, .035f, len) * 1.6f + Noise() * Decay(t, .004f) * .15f, 1.6f, 2), .65f);
            }

            Seed(10);
            save("word_found", Make(.34f, t => (Brass(t, 523.3f, .16f) + Brass(t - .09f, 784f, .24f)) * .45f, 2.2f, 2), .75f);

            Seed(11); var powLp = new LowPass(.25f);
            save("ship_sunk", Make(.5f, t => Noise() * Decay(t, .03f) * .9f + powLp.Run(Noise()) * Decay(t, .18f) * .9f
                + Sine(t, Lerp(110, 40, t / .3f)) * Decay(t, .16f) * 1.1f, 3.2f, 3), .95f);

            // ---------- Progress ----------
            Seed(12);
            save("puzzle_solve", Make(.75f, t =>
            {
                float v = 0; float[] f = { 392f, 523.3f, 659.3f, 784f };
                for (int k = 0; k < 4; k++) v += Brass(t - k * .09f, f[k], k == 3 ? .5f : .14f);
                return v * .42f;
            }, 2.2f, 2), .9f);

            Seed(13);
            save("level_up", Make(1.1f, t =>
            {
                float v = 0; float[] f = { 392f, 392f, 523.3f, 659.3f, 784f }; float[] at = { 0, .11f, .22f, .33f, .5f };
                for (int k = 0; k < 5; k++) v += Brass(t - at[k], f[k], k == 4 ? .55f : .09f, k == 4);
                return v * .4f + (t > .5f ? Noise() * Decay(t - .5f, .08f) * .12f : 0);
            }, 2.4f, 2), .95f);

            return made.ToArray();
        }

        // ---------- shaping ----------
        static void Seed(int s) { noise = new Random(7000 + s); }

        /// <summary>A brassy stab: a bright buzzy note with a quick swell and a little vibrato. Silent before t = 0.</summary>
        static float Brass(float t, float f, float len, bool vibrato = false)
        {
            if (t < 0 || t > len + .08f) return 0;
            float ff = f * (1 + (vibrato ? .012f * Sine(t, 6) : 0));
            float saw = 0; for (int h = 1; h <= 6; h++) saw += Sine(t, ff * h) / h;
            return saw * Env(t, .012f, len + .08f);
        }

        /// <summary>Renders a sound: drive pushes it into soft distortion; crush holds every n-th sample (lo-fi grit).</summary>
        static float[] Make(float seconds, Func<float, float> wave, float drive, int crush)
        {
            int n = (int)Math.Ceiling(seconds * Rate);
            var data = new float[n]; float held = 0; float norm = (float)Math.Tanh(drive);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float v = (float)Math.Tanh(wave(t) * drive) / norm;
                if (i % Math.Max(1, crush) == 0) held = (float)Math.Round(v * 96) / 96;
                data[i] = held;
            }
            return data;
        }

        /// <summary>The standard's clean-up: remove DC, trim the silent tail, a 5 ms fade, then scale to the target peak.</summary>
        static float[] Finish(float[] a, float peak)
        {
            double mean = 0; foreach (var x in a) mean += x; mean /= Math.Max(1, a.Length);
            for (int i = 0; i < a.Length; i++) a[i] -= (float)mean;
            int end = a.Length; while (end > 1 && Math.Abs(a[end - 1]) < .002f) end--;
            var b = new float[end]; Array.Copy(a, b, end);
            int fade = Math.Min(end, (int)(Rate * .005f));
            for (int i = 0; i < fade; i++) b[end - 1 - i] *= i / (float)fade;
            float max = 0; foreach (var x in b) max = Math.Max(max, Math.Abs(x));
            if (max > 0) for (int i = 0; i < b.Length; i++) b[i] *= peak / max;
            return b;
        }

        /// <summary>Writes 16-bit mono PCM at 44.1 kHz.</summary>
        static void Wav(string path, float[] s)
        {
            using (var w = new BinaryWriter(File.Create(path)))
            {
                int bytes = s.Length * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + bytes); w.Write(new[] { 'W', 'A', 'V', 'E' });
                w.Write(new[] { 'f', 'm', 't', ' ' }); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(bytes);
                foreach (var x in s) w.Write((short)Math.Round(Math.Max(-1, Math.Min(1, x)) * 32767));
            }
        }

        // Simple one-pole filters for shaping noise into paper and swish sounds.
        class LowPass { readonly float k; float y; public LowPass(float k) { this.k = k; } public float Run(float x) { y += k * (x - y); return y; } }
        class HighPass { float lx, y; public float Run(float x) { y = .85f * (y + x - lx); lx = x; return y; } }
        class BandPass { readonly LowPass a, b; public BandPass(float hi, float lo) { a = new LowPass(hi); b = new LowPass(lo); } public float Run(float x) { float h = a.Run(x); return h - b.Run(h); } }

        static float Sine(float t, float f) { return (float)Math.Sin(2 * Math.PI * f * t); }
        static float Noise() { return (float)(noise.NextDouble() * 2 - 1); }
        static float Lerp(float a, float b, float k) { return a + (b - a) * Math.Max(0, Math.Min(1, k)); }
        static float Decay(float t, float tau) { return (float)Math.Exp(-t / tau); }
        static float Env(float t, float attack, float length) { return t < attack ? t / attack : Math.Max(0, Math.Min(1, 1 - (t - attack) / (length - attack))); }
    }
}
