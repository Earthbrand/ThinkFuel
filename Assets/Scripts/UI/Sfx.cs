// Think Fuel sound effects (OrbitNorth sound standard, Dec 11 2026).
// Every clip is a WAV in Resources/Audio/Sfx, synthesized from code by Tools/Audio/Make-Sounds.ps1, so OrbitNorth owns
// them outright (AUDIO-LICENSES.md). Names follow the standard (<thing>_<event>; name_1, name_2... are variations picked
// at random) and Tools/Audio/sounds.json lists them all for the sound board.
// This decides how loud each sound plays, how soon it may repeat and how many may overlap. Settings has the studio's two
// sliders, Music (default 70%) and Sound effects (default 80%), saved on the phone as thinkfuel.music and thinkfuel.sfx.
// Think Fuel has no music yet; the Music slider is kept for when it does.
using System.Collections.Generic;
using UnityEngine;

namespace ThinkFuel.UI
{
    public static class Sfx
    {
        // ---------- the sounds ----------
        // Menus:    ui_tap, ui_back, ui_open, ui_error, ui_reward, ui_unlock (every OrbitNorth game has these six), message_in
        // Actions:  key_press, piece_place, card_move (3 variations), word_found, ship_sunk
        // Progress: puzzle_solve, level_up
        public static readonly string[] All = { "ui_tap", "ui_back", "ui_open", "ui_error", "ui_reward", "ui_unlock", "message_in",
            "key_press", "piece_place", "card_move", "word_found", "ship_sunk", "puzzle_solve", "level_up" };

        /// <summary>How soon a sound may play again, how many may overlap, and how much its pitch wanders.</summary>
        struct Rule { public float gap, wobble; public int max; }
        static Rule R(float gap, int max, float wobble) { return new Rule { gap = gap, max = max, wobble = wobble }; }
        static readonly Dictionary<string, Rule> Rules = new Dictionary<string, Rule>
        {
            { "ui_tap", R(.03f, 2, .02f) }, { "ui_back", R(.03f, 2, .02f) }, { "ui_open", R(.05f, 1, 0) }, { "ui_error", R(.15f, 1, 0) },
            { "ui_reward", R(.2f, 1, 0) }, { "ui_unlock", R(.5f, 1, 0) }, { "message_in", R(.5f, 1, 0) },
            { "key_press", R(.02f, 3, .04f) }, { "piece_place", R(.03f, 3, .04f) }, { "card_move", R(.03f, 3, .03f) },
            { "word_found", R(.15f, 1, 0) }, { "ship_sunk", R(.5f, 1, 0) }, { "puzzle_solve", R(.5f, 1, 0) }, { "level_up", R(1f, 1, 0) },
        };

        // ---------- volume (the two Settings sliders) ----------
        const string SfxKey = "thinkfuel.sfx", MusicKey = "thinkfuel.music";

        /// <summary>Sound effects slider, 0..1 (default 0.8).</summary>
        public static float Volume
        {
            get { Migrate(); return Mathf.Clamp01(PlayerPrefs.GetFloat(SfxKey, .8f)); }
            set { PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }
        /// <summary>Music slider, 0..1 (default 0.7). Think Fuel has no music yet.</summary>
        public static float MusicVolume
        {
            get { return Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, .7f)); }
            set { PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        /// <summary>Players from before the sliders: sound OFF becomes 0, LOW/MED/HIGH become 35/65/100%.</summary>
        static void Migrate()
        {
            if (PlayerPrefs.HasKey(SfxKey) || (!PlayerPrefs.HasKey("tf.sfx") && !PlayerPrefs.HasKey("tf.vol"))) return;
            float v = PlayerPrefs.GetInt("tf.sfx", 1) == 0 ? 0 : new[] { .35f, .65f, 1f }[Mathf.Clamp(PlayerPrefs.GetInt("tf.vol", 1), 0, 2)];
            PlayerPrefs.SetFloat(SfxKey, v); PlayerPrefs.DeleteKey("tf.sfx"); PlayerPrefs.DeleteKey("tf.vol"); PlayerPrefs.Save();
        }

        // ---------- playing ----------
        const int VoiceCount = 8;
        static GameObject host;
        static AudioSource[] voices; static string[] voiceName; static int nextVoice;
        static readonly Dictionary<string, AudioClip[]> clips = new Dictionary<string, AudioClip[]>();
        static readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        static int lastFrame = -1;

        static void Ensure()
        {
            if (host != null) return;
            host = new GameObject("Sfx"); if (Application.isPlaying) Object.DontDestroyOnLoad(host);
            voices = new AudioSource[VoiceCount]; voiceName = new string[VoiceCount];
            for (int i = 0; i < VoiceCount; i++) { voices[i] = host.AddComponent<AudioSource>(); voices[i].playOnAwake = false; }
            // Sounds are only heard through an AudioListener; add one if the scene has none.
            if (Object.FindAnyObjectByType<AudioListener>() == null) host.AddComponent<AudioListener>();
        }

        /// <summary>The clip, or its variations name_1, name_2 ... (one is picked at random).</summary>
        static AudioClip[] Clips(string name)
        {
            AudioClip[] c; if (clips.TryGetValue(name, out c)) return c;
            var list = new List<AudioClip>();
            var one = Resources.Load<AudioClip>("Audio/Sfx/" + name); if (one != null) list.Add(one);
            for (int i = 1; i <= 9; i++) { var v = Resources.Load<AudioClip>("Audio/Sfx/" + name + "_" + i); if (v == null) break; list.Add(v); }
            c = list.ToArray(); clips[name] = c;
            if (c.Length == 0) Debug.LogWarning("Sfx: no clip for " + name);
            return c;
        }

        /// <summary>Silences the game while a full-screen ad plays (the ad has its own sound).</summary>
        public static void Mute(bool mute) { AudioListener.pause = mute; }

        /// <summary>Plays a sound by name (see the list at the top).</summary>
        public static void Play(string name)
        {
            float vol = Volume; if (vol <= .001f) return;
            Ensure();
            Rule rule; if (!Rules.TryGetValue(name, out rule)) rule = R(.05f, 2, 0);
            float now = Time.unscaledTime; float last;
            if (lastPlayed.TryGetValue(name, out last) && now - last < rule.gap && now >= last) return;
            int playing = 0;
            for (int i = 0; i < VoiceCount; i++) if (voiceName[i] == name && voices[i] != null && voices[i].isPlaying) playing++;
            if (playing >= rule.max) return;
            var set = Clips(name); if (set.Length == 0) return;
            int vce = FreeVoice(); var s = voices[vce]; voiceName[vce] = name;
            s.clip = set[Random.Range(0, set.Length)];
            s.volume = vol;
            s.pitch = 1f + Random.Range(-rule.wobble, rule.wobble);
            s.Play();
            lastPlayed[name] = now; lastFrame = Time.frameCount;
        }

        static int FreeVoice()
        {
            for (int k = 0; k < VoiceCount; k++) { int i = (nextVoice + k) % VoiceCount; if (!voices[i].isPlaying) { nextVoice = (i + 1) % VoiceCount; return i; } }
            int steal = nextVoice; nextVoice = (nextVoice + 1) % VoiceCount; return steal;   // all busy: the round-robin slot gives way
        }

        /// <summary>The plain button tap: skipped when the button already played its own sound this frame.</summary>
        public static void Tap() { if (lastFrame != Time.frameCount) Play("ui_tap"); }
        /// <summary>A menu or dialog opening: skipped when something else (a message chime, an error) just played.</summary>
        public static void Open() { IfQuiet("ui_open"); }
        /// <summary>Plays a sound unless another one already played this frame.</summary>
        public static void IfQuiet(string name) { if (lastFrame != Time.frameCount) Play(name); }
    }
}
