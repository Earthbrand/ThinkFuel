// Sound effects. Every sound is built in code at start-up (comic-style thwacks, paper flicks, brass stabs),
// so there are no audio files to license or ship.
// LATER (Mike, Dec 1 2026): replace these with a free sound pack (e.g. Kenney.nl, free for commercial use)
// processed to match the gritty comic look. Mike downloads the pack; keep the same sound names. Settings turn them on or off and set the volume (PlayerPrefs).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ThinkFuel.UI
{
    public static class Sfx
    {
        const int Rate = 44100;
        static AudioSource src;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static int lastFrame = -1;
        static readonly System.Random noise = new System.Random(7);

        public static bool On { get { return PlayerPrefs.GetInt("tf.sfx", 1) == 1; } set { PlayerPrefs.SetInt("tf.sfx", value ? 1 : 0); PlayerPrefs.Save(); } }
        /// <summary>0 low, 1 medium, 2 high.</summary>
        public static int Level { get { return Mathf.Clamp(PlayerPrefs.GetInt("tf.vol", 1), 0, 2); } set { PlayerPrefs.SetInt("tf.vol", value); PlayerPrefs.Save(); } }
        static float Volume { get { return new[] { .35f, .65f, 1f }[Level]; } }

        static void Ensure()
        {
            if (src != null) return;
            var go = new GameObject("Sfx"); if (Application.isPlaying) UnityEngine.Object.DontDestroyOnLoad(go);
            src = go.AddComponent<AudioSource>(); src.playOnAwake = false;
            // Sounds are only heard through an AudioListener; add one if the scene has none.
            if (UnityEngine.Object.FindAnyObjectByType<AudioListener>() == null) go.AddComponent<AudioListener>();
            Build();
        }

        /// <summary>Plays a named sound (tap, key, place, card, good, error, solve, pow, level, message).</summary>
        /// <summary>Silences the game while a full-screen ad plays (the ad has its own sound).</summary>
        public static void Mute(bool mute) { AudioListener.pause = mute; }

        public static void Play(string name)
        {
            if (!On) return;
            Ensure();
            AudioClip c; if (!clips.TryGetValue(name, out c)) return;
            lastFrame = Time.frameCount;
            src.PlayOneShot(c, Volume);
        }

        /// <summary>The plain button tap: skipped when the button already played its own sound this frame.</summary>
        public static void Tap() { if (lastFrame != Time.frameCount) Play("tap"); }

        // ---------- the sounds ----------
        // Gritty comic style: impacts instead of beeps, paper flicks and swishes, brassy stabs, a cartoon "bonk",
        // all pushed through saturation and a light bit-crush like an old speaker.
        static void Build()
        {
            var tapHp = new HighPass(); var keyHp = new HighPass(); var cardBp = new BandPass(.35f, .08f);
            clips["tap"] = Make("tap", .045f, t => tapHp.Run(Noise()) * Env(t, .002f, .035f) * .55f + Sine(t, 2600) * Decay(t, .004f) * .15f, 1.5f, 3);
            clips["key"] = Make("key", .05f, t => keyHp.Run(Noise()) * Decay(t, .006f) * .6f + Sine(t, 1900) * Decay(t, .01f) * .25f + Sine(t, 180) * Decay(t, .012f) * .35f, 2f, 3);
            clips["place"] = Make("place", .12f, t => Sine(t, Lerp(150, 55, t / .08f)) * Decay(t, .04f) * .95f + Noise() * Decay(t, .006f) * .5f, 2.6f, 2);
            clips["card"] = Make("card", .13f, t => cardBp.Run(Noise()) * Env(t, .035f, .13f) * 1.6f + Noise() * Decay(t, .004f) * .15f, 1.6f, 2);
            clips["good"] = Make("good", .34f, t => (Brass(t, 523.3f, .16f) + Brass(t - .09f, 784f, .24f)) * .45f, 2.2f, 2);
            clips["error"] = Make("error", .3f, t => Sine(t, Lerp(420, 130, t / .14f) + 25 * Sine(t, 30)) * Decay(t, .09f) * .9f + Sine(t, 70) * Decay(t, .05f) * .5f, 2.4f, 2);
            clips["solve"] = Make("solve", .75f, t =>
            {
                float v = 0; float[] f = { 392f, 523.3f, 659.3f, 784f };
                for (int k = 0; k < 4; k++) v += Brass(t - k * .09f, f[k], k == 3 ? .5f : .14f);
                return v * .42f;
            }, 2.2f, 2);
            var powLp = new LowPass(.25f);
            clips["pow"] = Make("pow", .5f, t => (Noise() * Decay(t, .03f) * .9f + powLp.Run(Noise()) * Decay(t, .18f) * .9f
                + Sine(t, Lerp(110, 40, t / .3f)) * Decay(t, .16f) * 1.1f), 3.2f, 3);
            clips["level"] = Make("level", 1.1f, t =>
            {
                float v = 0; float[] f = { 392f, 392f, 523.3f, 659.3f, 784f }; float[] at = { 0, .11f, .22f, .33f, .5f };
                for (int k = 0; k < 5; k++) v += Brass(t - at[k], f[k], k == 4 ? .55f : .09f, k == 4);
                return v * .4f + Noise() * Decay(Math.Max(0, t - .5f), .08f) * (t > .5f ? .12f : 0);
            }, 2.4f, 2);
            var msgHp = new HighPass();
            clips["message"] = Make("message", .5f, t => (t < .05f ? msgHp.Run(Noise()) * Env(t, .003f, .05f) * .5f : 0)
                + (t > .04f ? (Sine(t, 1046.5f) + .5f * Sine(t, 2093f) + .2f * Sine(t, 3140f)) * Decay(t - .04f, .13f) * .45f : 0), 1.7f, 2);
        }

        /// <summary>A brassy stab: a bright buzzy note with a quick swell and a little vibrato. Silent before t = 0.</summary>
        static float Brass(float t, float f, float len, bool vibrato = false)
        {
            if (t < 0 || t > len + .08f) return 0;
            float ff = f * (1 + (vibrato ? .012f * Sine(t, 6) : 0));
            float saw = 0; for (int h = 1; h <= 6; h++) saw += Sine(t, ff * h) / h;
            return saw * Env(t, .012f, len + .08f);
        }

        /// <summary>Builds a clip: drive pushes it into soft distortion; crush holds every n-th sample (lo-fi grit).</summary>
        static AudioClip Make(string name, float seconds, Func<float, float> wave, float drive = 1, int crush = 1)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n]; float held = 0; float norm = (float)Math.Tanh(drive);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float v = (float)Math.Tanh(wave(t) * drive) / norm;            // saturation, louder input = more crunch
                if (i % Math.Max(1, crush) == 0) held = Mathf.Round(v * 96) / 96;   // sample-and-hold plus coarse levels
                float fade = Mathf.Clamp01((n - i) / (Rate * .005f));       // 5 ms fade-out: no click at the end
                data[i] = Mathf.Clamp(held * fade * .9f, -1, 1);
            }
            var c = AudioClip.Create("sfx_" + name, n, 1, Rate, false);
            c.SetData(data, 0);
            return c;
        }

        // Simple one-pole filters for shaping noise into paper and swish sounds.
        class LowPass { readonly float k; float y; public LowPass(float k) { this.k = k; } public float Run(float x) { y += k * (x - y); return y; } }
        class HighPass { float lx, y; public float Run(float x) { y = .85f * (y + x - lx); lx = x; return y; } }
        class BandPass { readonly LowPass a, b; public BandPass(float hi, float lo) { a = new LowPass(hi); b = new LowPass(lo); } public float Run(float x) { float h = a.Run(x); return h - b.Run(h); } }

        static float Sine(float t, float f) { return Mathf.Sin(2 * Mathf.PI * f * t); }
        static float Square(float t, float f) { return Mathf.Sin(2 * Mathf.PI * f * t) >= 0 ? 1 : -1; }
        static float Noise() { return (float)(noise.NextDouble() * 2 - 1); }
        static float Lerp(float a, float b, float k) { return a + (b - a) * Mathf.Clamp01(k); }
        static float Decay(float t, float tau) { return Mathf.Exp(-t / tau); }
        static float Env(float t, float attack, float length) { return t < attack ? t / attack : Mathf.Clamp01(1 - (t - attack) / (length - attack)); }

        /// <summary>A short run of notes, each `step` apart, ringing for `ring` seconds (a bright square edge if punchy).</summary>
        static float Notes(float t, float[] freqs, float step, float ring, bool punchy = false)
        {
            float v = 0;
            for (int k = 0; k < freqs.Length; k++)
            {
                float u = t - k * step; if (u < 0) break;
                float len = k == freqs.Length - 1 ? ring * 1.6f : ring;
                if (u > len) continue;
                float tone = Sine(u, freqs[k]) * .8f + (punchy ? .2f * Square(u, freqs[k]) : .2f * Sine(u, freqs[k] * 2));
                v += tone * Env(u, .006f, len);
            }
            return v;
        }
    }
}
