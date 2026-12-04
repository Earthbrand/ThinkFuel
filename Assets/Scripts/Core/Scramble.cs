// Think Fuel: Scramble (replaced Word Hive, Mike Dec 2 2026).
// Five words from one theme, shortest first, each with its letters mixed up. Tap the letters in order to rebuild
// each word; tap a placed letter to take it back. Words come from the Word Search themes (themes.txt), or from a
// holiday's word list on holidays. Words that can be rearranged into another real word are skipped, so every
// scramble has one answer.
using System;
using System.Collections.Generic;
using System.Linq;

namespace ThinkFuel.Core
{
    public class Scramble : IPuzzle
    {
        public const int Count = 5;
        public readonly int level;
        public string Name { get { return "Scramble"; } }
        public string Rules { get { return "Unscramble five words that share a theme, shortest first. Tap the letters in order to spell each word; tap a placed letter to send it back. A row turns green when it's right."; } }
        public int Size { get { return Count; } }
        public string Theme;
        public string[] Answers = new string[Count];
        public char[][] Letters = new char[Count][];     // the scrambled tiles of each word
        public int[][] Placed = new int[Count][];        // tile index in each answer square, -1 = empty
        public bool[] Done = new bool[Count];
        public HashSet<string> Revealed = new HashSet<string>();   // "word:square" given by hints
        public int Active;                               // the word being worked on

        public Scramble(Rng r, int level = 1)
        {
            this.level = Lv.C(level);
            var themes = WordData.Themes.Where(t => Usable(t.Value).Count >= Count).ToList();
            if (themes.Count == 0) throw new InvalidOperationException("no themes");
            var t0 = r.Pick(themes);
            Setup(r, t0.Key, t0.Value);
        }

        /// <summary>A set theme and word list (holiday dailies). Returns null if fewer than five words fit.</summary>
        public static Scramble Themed(Rng r, int level, string theme, string[] words)
        {
            var s = new Scramble(level);
            if (Usable(words, s.level).Count < Count) return null;
            s.Setup(r, theme, words);
            return s;
        }

        Scramble(int level) { this.level = Lv.C(level); }

        static readonly int[] MaxLen = { 6, 8, 10 }, MinLen = { 3, 4, 5 };

        List<string> Usable(IEnumerable<string> words) { return Usable(words, level); }

        /// <summary>Words that suit this level and have only one arrangement in the dictionary.</summary>
        static List<string> Usable(IEnumerable<string> words, int level)
        {
            return words.Select(w => w.ToUpperInvariant().Trim())
                .Where(w => w.Length >= MinLen[level] && w.Length <= MaxLen[level] && w.All(char.IsLetter) && w.Distinct().Count() > 1 && !HasOtherAnagram(w))
                .Distinct().ToList();
        }

        static Dictionary<string, int> anagramCounts; static int countedFrom;
        static string Key(string w) { var a = w.ToCharArray(); Array.Sort(a); return new string(a); }
        static bool HasOtherAnagram(string w)
        {
            if (anagramCounts == null || countedFrom != WordData.Dictionary.Count)
            {
                anagramCounts = new Dictionary<string, int>(); countedFrom = WordData.Dictionary.Count;
                foreach (var h in WordData.Dictionary) { var k = Key(h); int n; anagramCounts.TryGetValue(k, out n); anagramCounts[k] = n + 1; }
            }
            int c; anagramCounts.TryGetValue(Key(w), out c);
            return c > (WordData.Dictionary.Contains(w) ? 1 : 0);
        }

        void Setup(Rng r, string theme, IEnumerable<string> words)
        {
            Theme = theme.ToUpperInvariant();
            var pool = Usable(words);
            // Prefer five different lengths, so the words grow; fall back to any five.
            var pick = new List<string>();
            foreach (var g in r.Shuffle(pool).GroupBy(w => w.Length).OrderBy(g => g.Key)) pick.Add(g.First());
            if (pick.Count >= Count) pick = r.Shuffle(pick).Take(Count).ToList();
            else foreach (var w in r.Shuffle(pool)) { if (pick.Count >= Count) break; if (!pick.Contains(w)) pick.Add(w); }
            Answers = pick.OrderBy(w => w.Length).ThenBy(w => w, StringComparer.Ordinal).ToArray();
            for (int k = 0; k < Count; k++)
            {
                var w = Answers[k]; char[] mix;
                int tries = 0;
                do { mix = r.Shuffle(w.ToList()).ToArray(); } while (new string(mix) == w && ++tries < 20);
                Letters[k] = mix;
                Placed[k] = Enumerable.Repeat(-1, w.Length).ToArray();
            }
            Active = 0;
        }

        public void Tap(int k) { if (k >= 0 && k < Count && !Done[k]) Active = k; }
        public string Typed(int k) { return new string(Placed[k].Select(t => t < 0 ? ' ' : Letters[k][t]).ToArray()); }
        public bool TileUsed(int k, int t) { return Placed[k].Contains(t); }

        /// <summary>Tap a scrambled tile of word k: it goes into the first empty square.</summary>
        public void TapTile(int k, int t)
        {
            if (Done[k] || TileUsed(k, t)) return;
            Active = k;
            int slot = Array.IndexOf(Placed[k], -1); if (slot < 0) return;
            Placed[k][slot] = t;
            Check(k);
        }

        /// <summary>Tap an answer square of word k: its letter goes back (letters from hints stay).</summary>
        public void TapSlot(int k, int s)
        {
            if (Done[k] || Placed[k][s] < 0 || Revealed.Contains(k + ":" + s)) return;
            Active = k; Placed[k][s] = -1;
        }

        void Check(int k)
        {
            if (Placed[k].All(t => t >= 0) && Typed(k) == Answers[k])
            {
                Done[k] = true;
                for (int j = 0; j < Count; j++) if (!Done[(k + j) % Count]) { Active = (k + j) % Count; break; }
            }
        }

        /// <summary>True when word k is full but wrong (the row shows red).</summary>
        public bool FullWrong(int k) { return !Done[k] && Placed[k].All(t => t >= 0); }

        public bool IsSolved() { return Done.All(d => d); }

        /// <summary>Hint: puts the next right letter in the active word (clearing a wrong letter first).
        /// Returns the word number so the screen can mark it.</summary>
        public int[] Hint()
        {
            int k = Done[Active] ? Array.IndexOf(Done, false) : Active; if (k < 0) return new int[0];
            var w = Answers[k];
            for (int s = 0; s < w.Length; s++)
            {
                int t = Placed[k][s];
                if (t >= 0 && Letters[k][t] == w[s]) continue;
                // Clear this square and any later ones, then place the right letter from an unused tile.
                for (int j = s; j < w.Length; j++) if (!Revealed.Contains(k + ":" + j)) Placed[k][j] = -1;
                for (int u = 0; u < Letters[k].Length; u++)
                    if (Letters[k][u] == w[s] && !TileUsed(k, u)) { Placed[k][s] = u; Revealed.Add(k + ":" + s); break; }
                Active = k; Check(k);
                return new[] { k };
            }
            return new int[0];
        }

        public void Reset()
        {
            for (int k = 0; k < Count; k++)
            {
                Done[k] = false;
                for (int s = 0; s < Placed[k].Length; s++) if (!Revealed.Contains(k + ":" + s)) Placed[k][s] = -1;
                Check(k);
            }
            Active = Array.IndexOf(Done, false); if (Active < 0) Active = 0;
        }
        public int StateOf(int i) { return Done[i] ? 1 : 0; }
        public List<int> Wrong() { return Enumerable.Range(0, Count).Where(FullWrong).ToList(); }
    }
}
