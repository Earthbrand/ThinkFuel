// Think Fuel: word games. Pure C# like Puzzles.cs, so they can be tested on their own.
// Word lists come from WordData, which the app fills from Resources/Words at start-up:
//   valid5.txt    every 5-letter word accepted as a Five Letters guess (ENABLE + SCOWL, filtered)
//   answers5.txt  common 5-letter words that can be the hidden word (SCOWL size 35, no plurals)
//   hive.txt      common words (SCOWL size 50) of 4+ letters, at most 7 different letters, no S
//   themes.txt    Word Search themes: "THEME: WORD, WORD, ..." one per line
//   clues.txt     Crossword answers and clues: "WORD|Clue" one per line (written for Think Fuel)
//   groups.txt    Four Groups categories: "difficulty|family|NAME: WORD, ..." (written for Think Fuel)
// Word lists: SCOWL/ESDB, Copyright 2000-2026 Kevin Atkinson (see Resources/Words/WORDLIST-LICENSE.txt),
// and ENABLE (public domain). Offensive words were filtered out when the lists were built.
using System;
using System.Collections.Generic;
using System.Linq;

namespace ThinkFuel.Core
{
    public static class WordData
    {
        public static string[] Answers5 = new string[0];
        public static HashSet<string> Valid5 = new HashSet<string>();
        public static string[] Hive = new string[0];
        public static List<KeyValuePair<string, string[]>> Themes = new List<KeyValuePair<string, string[]>>();
        public static Dictionary<string, string> Clues = new Dictionary<string, string>();   // Crossword: WORD -> clue
        public static List<GroupDef> Groups = new List<GroupDef>();                          // Four Groups categories
        /// <summary>Every known word (the big list plus five-letter words), for checks like Scramble's.</summary>
        public static HashSet<string> Dictionary = new HashSet<string>();
        public static bool Loaded { get; private set; }

        /// <summary>Loads the lists; read(name) returns a file's text (the app passes Resources.Load).</summary>
        public static void Load(Func<string, string> read)
        {
            Func<string, string[]> lines = n => (read(n) ?? "").Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).Where(s => s.Length > 0).ToArray();
            Answers5 = lines("answers5").Select(w => w.ToUpperInvariant()).ToArray();
            Valid5 = new HashSet<string>(lines("valid5").Select(w => w.ToUpperInvariant()));
            foreach (var w in Answers5) Valid5.Add(w);
            Hive = lines("hive").Select(w => w.ToUpperInvariant()).ToArray();   // the big word list (from Word Hive's days)
            Dictionary = new HashSet<string>(Hive); Dictionary.UnionWith(Valid5);
            Groups = new List<GroupDef>();
            foreach (var l in lines("groups"))
            {
                if (l.StartsWith("#")) continue;
                var parts = l.Split(new[] { '|' }, 3); if (parts.Length < 3) continue;
                int colon = parts[2].IndexOf(':'); int d; if (colon < 0 || !int.TryParse(parts[0], out d)) continue;
                var words = parts[2].Substring(colon + 1).Split(',').Select(w => w.Trim().ToUpperInvariant()).Where(w => w.Length > 0 && w.Length <= 9).Distinct().ToArray();   // longer words don't fit a tile
                if (words.Length >= 4) Groups.Add(new GroupDef { Difficulty = d, Family = parts[1].Trim(), Name = parts[2].Substring(0, colon).Trim(), Words = words });
            }
            Themes = lines("themes").Select(l =>
            {
                int c = l.IndexOf(':');
                return new KeyValuePair<string, string[]>(l.Substring(0, c).Trim(),
                    l.Substring(c + 1).Split(',').Select(w => w.Trim().ToUpperInvariant()).Where(w => w.Length > 0).ToArray());
            }).Where(t => t.Value.Length >= 8).ToList();
            Clues = new Dictionary<string, string>();
            foreach (var l in lines("clues"))
            {
                int bar = l.IndexOf('|'); if (bar < 3) continue;
                var w = l.Substring(0, bar).Trim().ToUpperInvariant(); var clue = l.Substring(bar + 1).Trim();
                if (w.All(ch => ch >= 'A' && ch <= 'Z') && clue.Length > 0 && !Clues.ContainsKey(w)) Clues[w] = clue;
            }
            Loaded = Clues.Count >= 100 && Answers5.Length > 0 && Hive.Length > 0 && Themes.Count > 0 && Groups.Count >= 20;
        }
    }

    /// <summary>Word Search: find the theme's words hidden in a letter grid.
    /// Level 0: 8 x 8, 6 words, across and down only. 1: 10 x 10, 8 words, plus diagonals (the daily).
    /// 2: 12 x 12, 10 words, any direction including backwards.</summary>
    public class WordSearch : IPuzzle
    {
        public readonly int N, Count, level;
        public string Name { get { return "Word Search"; } }
        public string Rules { get { return "Find every word in the list. Drag from the first letter to the last; words run across, down or diagonally, forwards or backwards."; } }
        public int Size { get { return N; } }
        public string Theme;
        public char[] Letters;
        public List<string> Words = new List<string>();
        public Dictionary<string, int[]> Where = new Dictionary<string, int[]>(); // word -> its cells
        public HashSet<string> Found = new HashSet<string>();
        public HashSet<int> Revealed = new HashSet<int>();                       // first letters shown by hints
        static readonly int[,] Dirs = { { 0, 1 }, { 1, 0 }, { 1, 1 }, { -1, 1 }, { 0, -1 }, { -1, 0 }, { -1, -1 }, { 1, -1 } };

        public WordSearch(Rng r, int level = 1) : this(r, level, null, null) { }

        /// <summary>themeName/words: a set theme (holiday dailies); null picks one of the regular themes.</summary>
        public WordSearch(Rng r, int level, string themeName, string[] words)
        {
            this.level = Lv.C(level); N = new[] { 8, 10, 12 }[this.level]; Count = new[] { 6, 8, 10 }[this.level];
            Letters = new char[N * N];
            var theme = words != null ? new KeyValuePair<string, string[]>(themeName, words) : r.Pick(WordData.Themes);
            Theme = theme.Key;
            var pool = r.Shuffle(theme.Value.Where(w => w.Length >= 3 && w.Length <= N).Distinct().ToList());
            const string Fill = "EEEEAAAIIOOTTNNSSRRLLDDUCMPHGBYFWKV";
            while (true)
            {
                Array.Clear(Letters, 0, Letters.Length); Words.Clear(); Where.Clear();
                foreach (var w in pool.OrderByDescending(x => x.Length))
                {
                    if (Words.Count == Count) break;
                    if (Place(r, w)) Words.Add(w);
                }
                if (Words.Count >= Math.Min(Count, pool.Count) - 1) break;
            }
            for (int i = 0; i < Letters.Length; i++) if (Letters[i] == '\0') Letters[i] = Fill[r.Range(Fill.Length)];
            Words.Sort(StringComparer.Ordinal);
        }

        bool Place(Rng r, string w)
        {
            for (int attempt = 0; attempt < 200; attempt++)
            {
                int dirs = level == 0 ? 2 : level == 1 ? 4 : 8;   // across+down | +diagonals | +backwards
                int d = r.Range(dirs);
                int dr = Dirs[d, 0], dc = Dirs[d, 1];
                int row = r.Range(N), col = r.Range(N);
                int er = row + dr * (w.Length - 1), ec = col + dc * (w.Length - 1);
                if (er < 0 || er >= N || ec < 0 || ec >= N) continue;
                var cells = new int[w.Length]; bool ok = true;
                for (int k = 0; k < w.Length && ok; k++)
                {
                    int i = (row + dr * k) * N + col + dc * k; cells[k] = i;
                    ok = Letters[i] == '\0' || Letters[i] == w[k];
                }
                if (!ok) continue;
                for (int k = 0; k < w.Length; k++) Letters[cells[k]] = w[k];
                Where[w] = cells; return true;
            }
            return false;
        }

        /// <summary>The cells from a to b if they lie on one straight line (across, down or diagonal), else null.</summary>
        public int[] Line(int a, int b)
        {
            int ar = a / N, ac = a % N, br = b / N, bc = b % N, dr = Math.Sign(br - ar), dc = Math.Sign(bc - ac);
            int len = Math.Max(Math.Abs(br - ar), Math.Abs(bc - ac)) + 1;
            if (ar != br && ac != bc && Math.Abs(br - ar) != Math.Abs(bc - ac)) return null;
            var cells = new int[len];
            for (int k = 0; k < len; k++) cells[k] = (ar + dr * k) * N + ac + dc * k;
            return cells;
        }

        /// <summary>The player dragged from a to b: returns the word found, or null.</summary>
        public string Select(int a, int b)
        {
            var cells = Line(a, b); if (cells == null || cells.Length < 2) return null;
            var s = new string(cells.Select(i => Letters[i]).ToArray());
            var rev = new string(s.Reverse().ToArray());
            foreach (var w in Words)
                if (!Found.Contains(w) && (w == s || w == rev) && (Where[w].SequenceEqual(cells) || Where[w].SequenceEqual(cells.Reverse())))
                { Found.Add(w); return w; }
            return null;
        }

        public bool IsFoundCell(int i) { return Found.Any(w => Where[w].Contains(i)); }
        public void Tap(int i) { }
        public bool IsSolved() { return Found.Count == Words.Count; }
        public int[] Hint()
        {
            var w = Words.FirstOrDefault(x => !Found.Contains(x) && !Revealed.Contains(Where[x][0]));
            if (w == null) return new int[0];
            Revealed.Add(Where[w][0]); return new[] { Where[w][0] };
        }
        public void Reset() { Found.Clear(); Revealed.Clear(); }
        public int StateOf(int i) { return Revealed.Contains(i) ? 1 : 0; }
        public List<int> Wrong() { return new List<int>(); }
    }

    /// <summary>Five Letters: guess the hidden 5-letter word in 6 tries.
    /// After each guess: 2 = right letter, right spot; 1 = in the word, wrong spot; 0 = not in the word.</summary>
    public class FiveLetters : IPuzzle
    {
        public const int Len = 5;
        public const int Rows = 6;   // rows on screen; after six guesses the board scrolls up
        public readonly int Tries;   // par: level 0/1/2 = 5, 4, 3 guesses (the daily is medium: 4). There's no limit.
        public string Name { get { return "Five Letters"; } }
        public string Rules { get { return "Guess the hidden five-letter word. Keep going until you get it: the fewer guesses, the more points (par is " + Tries + "). Green: right letter, right spot. Yellow: in the word, wrong spot. Grey: not in the word."; } }
        public int Size { get { return Len; } }
        public string Answer;
        public List<string> Guesses = new List<string>();
        public List<int[]> Marks = new List<int[]>();
        /// <summary>The row being typed: one slot per square ('\0' = empty). Squares can be filled in any order:
        /// tap a square to put the cursor there, or tap a filled square to clear it (Mike, Dec 2 2026).</summary>
        public char[] Slots = new char[Len];
        public int Cursor;                       // where the next letter goes (Len = past the end, row full)
        public string Typing { get { return new string(Slots.Select(ch => ch == '\0' ? ' ' : ch).ToArray()).TrimEnd(); } }
        bool RowFull { get { return Slots.All(ch => ch != '\0'); } }
        public char[] HintLetters = new char[Len]; // revealed by hints, shown above the board

        public FiveLetters(Rng r, int level = 1) { Tries = 5 - Lv.C(level); Answer = r.Pick(WordData.Answers5); }
        /// <summary>A set answer (holiday dailies). It must be in the word list so it can be guessed.</summary>
        public FiveLetters(string answer, int level = 1) { Tries = 5 - Lv.C(level); Answer = answer.ToUpperInvariant(); }

        public bool Lost { get { return false; } }   // you can't run out: play until it's solved
        public bool Over { get { return IsSolved(); } }
        public int Turns { get { return Guesses.Count; } }
        /// <summary>Points for a daily solved in this many guesses: 200 for one, 25 less for each extra, at least 50.</summary>
        public static int TurnPoints(int turns) { return Math.Max(50, 200 - 25 * (Math.Max(1, turns) - 1)); }

        /// <summary>Puts a letter at the cursor, then moves to the next empty square (to the right first).</summary>
        public void Type(char c)
        {
            if (Over || !char.IsLetter(c)) return;
            if (Cursor >= Len) { Cursor = Array.IndexOf(Slots, '\0'); if (Cursor < 0) { Cursor = Len; return; } }
            Slots[Cursor] = char.ToUpperInvariant(c);
            int next = -1;
            for (int i = Cursor + 1; i < Len && next < 0; i++) if (Slots[i] == '\0') next = i;
            if (next < 0) next = Array.IndexOf(Slots, '\0');
            Cursor = next < 0 ? Len : next;
        }

        /// <summary>DEL: clears the nearest letter before the cursor (or the last letter when the row is full).</summary>
        public void Back()
        {
            for (int i = Math.Min(Cursor, Len) - 1; i >= 0; i--)
                if (Slots[i] != '\0') { Slots[i] = '\0'; Cursor = i; return; }
            for (int i = Len - 1; i >= 0; i--)
                if (Slots[i] != '\0') { Slots[i] = '\0'; Cursor = i; return; }
        }

        /// <summary>Tapping a square of the typing row: a filled square is cleared; either way the cursor moves there.</summary>
        public void TapSlot(int i)
        {
            if (Over || i < 0 || i >= Len) return;
            Slots[i] = '\0'; Cursor = i;
        }

        /// <summary>Submits the typed word. Returns null if accepted, else why not.</summary>
        public string Enter()
        {
            if (Over) return "Game over";
            if (!RowFull) return "Not enough letters";
            var word = new string(Slots);
            if (!WordData.Valid5.Contains(word)) return "Not in the word list";
            Guesses.Add(word); Marks.Add(Score(word, Answer)); Slots = new char[Len]; Cursor = 0;
            return null;
        }

        public static int[] Score(string guess, string answer)
        {
            var m = new int[Len]; var left = new List<char>();
            for (int i = 0; i < Len; i++) if (guess[i] == answer[i]) m[i] = 2; else left.Add(answer[i]);
            for (int i = 0; i < Len; i++) if (m[i] == 0 && left.Remove(guess[i])) m[i] = 1;
            return m;
        }

        /// <summary>Best colour so far for a keyboard key: -1 unused, 0 grey, 1 yellow, 2 green.</summary>
        public int KeyState(char c)
        {
            int best = -1;
            for (int g = 0; g < Guesses.Count; g++)
                for (int i = 0; i < Len; i++) if (Guesses[g][i] == c) best = Math.Max(best, Marks[g][i]);
            return best;
        }

        public void Tap(int i) { }
        public bool IsSolved() { return Guesses.Count > 0 && Guesses[Guesses.Count - 1] == Answer; }
        public int[] Hint()
        {
            for (int i = 0; i < Len; i++)
                if (HintLetters[i] == '\0' && !Guesses.Any(g => g[i] == Answer[i])) { HintLetters[i] = Answer[i]; return new int[0]; }
            return new int[0];
        }
        public void Reset() { Slots = new char[Len]; Cursor = 0; }
        public int StateOf(int i) { return 0; }
        public List<int> Wrong() { return new List<int>(); }
    }

    /// <summary>Word Hive: make words from 7 letters. Every word uses the centre letter and has 4+ letters;
    /// letters can repeat. Points: 1 for a 4-letter word, else its length; +7 for using all 7 letters.</summary>
    public class WordHive : IPuzzle
    {
        public string Name { get { return "Word Hive"; } }
        public string Rules { get { return "Make words of 4 or more letters from the hive. Every word must use the centre letter; letters can repeat. Use all 7 for a bonus. Reach the goal to finish."; } }
        public int Size { get { return 7; } }
        public char Centre;
        public char[] Outer = new char[6];
        public List<string> Answers = new List<string>();
        public List<string> Found = new List<string>();
        public string Typing = "";
        public int Goal, Max;
        public List<string> HintsShown = new List<string>(); // "TR..." starts revealed by hints

        /// <summary>Level 0/1/2: reach 20%, 30% or 45% of all the points (the daily uses 30%).</summary>
        public WordHive(Rng r, int level = 1)
        {
            var hive = WordData.Hive;
            var pangrams = hive.Where(w => w.Distinct().Count() == 7 && w.Length <= 9).ToList();
            for (int attempt = 0; ; attempt++)
            {
                var p = r.Pick(pangrams); var letters = p.Distinct().ToList();
                char c = letters[r.Range(7)];
                var set = new HashSet<char>(letters);
                var ans = hive.Where(w => w.IndexOf(c) >= 0 && w.All(set.Contains)).ToList();
                if ((ans.Count >= 15 && ans.Count <= 60) || attempt > 60)
                {
                    Centre = c; Outer = r.Shuffle(letters.Where(x => x != c).ToList()).ToArray(); Answers = ans;
                    Max = ans.Sum(Points); Goal = Math.Max(10, (int)Math.Round(Max * new[] { .2, .3, .45 }[Lv.C(level)]));
                    return;
                }
            }
        }

        /// <summary>A set pangram (holiday dailies): its 7 letters, with a centre letter that gives 15 to 60 words.
        /// Returns null if the word doesn't work, so the caller can fall back to a regular hive.</summary>
        public static WordHive Themed(Rng r, int level, string pangram)
        {
            pangram = pangram.ToUpperInvariant();
            var letters = pangram.Distinct().ToList();
            if (letters.Count != 7 || Array.IndexOf(WordData.Hive, pangram) < 0) return null;
            var set = new HashSet<char>(letters);
            var centres = r.Shuffle(letters.ToList());
            foreach (var c in centres)
            {
                var ans = WordData.Hive.Where(w => w.IndexOf(c) >= 0 && w.All(set.Contains)).ToList();
                if (ans.Count < 15 || ans.Count > 60) continue;
                var h = new WordHive();
                h.Centre = c; h.Outer = r.Shuffle(letters.Where(x => x != c).ToList()).ToArray(); h.Answers = ans;
                h.Max = ans.Sum(h.Points); h.Goal = Math.Max(10, (int)Math.Round(h.Max * new[] { .2, .3, .45 }[Lv.C(level)]));
                return h;
            }
            return null;
        }
        WordHive() { }

        public int Points(string w) { return (w.Length == 4 ? 1 : w.Length) + (w.Distinct().Count() == 7 ? 7 : 0); }
        public int Score { get { return Found.Sum(Points); } }
        public bool IsPangram(string w) { return w.Distinct().Count() == 7; }

        public void Type(char c) { if (Typing.Length < 15) Typing += c; }
        public void Back() { if (Typing.Length > 0) Typing = Typing.Substring(0, Typing.Length - 1); }
        public void Shuffle(Rng r) { Outer = r.Shuffle(Outer.ToList()).ToArray(); }

        /// <summary>Submits the typed word. Returns null if accepted, else why not.</summary>
        public string Enter()
        {
            var w = Typing; Typing = "";
            if (w.Length < 4) return "Too short";
            if (w.IndexOf(Centre) < 0) return "Missing the centre letter";
            if (Found.Contains(w)) return "Already found";
            if (!Answers.Contains(w)) return "Not in the word list";
            Found.Add(w); Found.Sort(StringComparer.Ordinal);
            return null;
        }

        public void Tap(int i) { }
        public bool IsSolved() { return Score >= Goal; }
        public int[] Hint()
        {
            var w = Answers.Where(x => !Found.Contains(x)).OrderBy(x => x.Length).FirstOrDefault(x => !HintsShown.Any(h => x.StartsWith(h.TrimEnd('.'))));
            if (w != null) HintsShown.Add(w.Substring(0, 2) + new string('.', w.Length - 2));
            return new int[0];
        }
        public void Reset() { Typing = ""; }
        public int StateOf(int i) { return 0; }
        public List<int> Wrong() { return new List<int>(); }
    }
}
