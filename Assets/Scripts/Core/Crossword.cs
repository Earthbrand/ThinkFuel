// Think Fuel: Crossword. Pure C# like the other games, so it can be tested on its own.
// Clues come from Resources/Words/clues.txt ("WORD|Clue", one per line), loaded into WordData.Clues.
// Each puzzle is a free-form crossword built from a seed: words cross each other on a square grid,
// with no two words touching side by side except where they cross.
using System;
using System.Collections.Generic;
using System.Linq;

namespace ThinkFuel.Core
{
    public class Crossword : IPuzzle
    {
        public class Entry
        {
            public int Number; public bool Across; public string Answer, Clue; public int[] Cells;
            public string Label { get { return Number + (Across ? " ACROSS" : " DOWN"); } }
        }

        public readonly int N, level;
        public string Name { get { return "Crossword"; } }
        public string Rules { get { return "Fill the grid from the clues. Tap a square to pick it; tap it again to switch between across and down. Type with the keyboard; the clue bar shows the word you're on."; } }
        public int Size { get { return N; } }
        public char[] Solution;            // '\0' = black square
        public char[] Cells;               // what the player has typed
        public int[] Numbers;              // clue number shown in a square, 0 = none
        public List<Entry> Entries = new List<Entry>();
        public HashSet<int> Revealed = new HashSet<int>();   // squares given by hints (locked)
        public int Cursor; public bool Across = true;

        /// <summary>Level 0: 7 x 7, about 6 words. 1: 8 x 8, about 8 (the daily). 2: 9 x 9, about 10.</summary>
        public Crossword(Rng r, int level = 1)
        {
            this.level = Lv.C(level);
            N = new[] { 7, 8, 9 }[this.level];
            int target = new[] { 6, 8, 10 }[this.level];
            var pool = WordData.Clues.Keys.Where(w => w.Length >= 3 && w.Length <= N).ToList();
            pool.Sort(StringComparer.Ordinal);          // dictionary order differs between runs; keep it fixed
            int best = -1; List<Placed> bestSet = null;
            for (int attempt = 0; attempt < 40; attempt++)
            {
                var set = Build(r, pool, target);
                if (set.Count > best) { best = set.Count; bestSet = set; }
                if (set.Count >= target) break;
            }
            Finish(bestSet);
        }

        struct Placed { public string Word; public int Row, Col; public bool Across; }

        List<Placed> Build(Rng r, List<string> pool, int target)
        {
            var grid = new char[N * N]; var acrossUsed = new bool[N * N]; var downUsed = new bool[N * N];
            var placed = new List<Placed>(); var used = new HashSet<string>();
            // The first word goes across the middle row.
            var starters = pool.Where(w => w.Length >= N - 2).ToList();
            var first = r.Pick(starters);
            int fr = N / 2, fc = r.Range(N - first.Length + 1);
            Put(grid, acrossUsed, downUsed, placed, used, first, fr, fc, true);
            for (int tries = 0; tries < 600 && placed.Count < target; tries++)
            {
                var w = r.Pick(pool);
                if (used.Contains(w)) continue;
                var spots = new List<Placed>(); int most = 0;
                for (int dir = 0; dir < 2; dir++)
                    for (int row = 0; row < N; row++)
                        for (int col = 0; col < N; col++)
                        {
                            int x = Fits(grid, acrossUsed, downUsed, w, row, col, dir == 0);
                            if (x <= 0) continue;
                            var p = new Placed { Word = w, Row = row, Col = col, Across = dir == 0 };
                            if (x > most) { most = x; spots.Clear(); }
                            if (x == most) spots.Add(p);
                        }
                if (spots.Count == 0) continue;
                var s = r.Pick(spots);
                Put(grid, acrossUsed, downUsed, placed, used, s.Word, s.Row, s.Col, s.Across);
            }
            return placed;
        }

        /// <summary>Number of crossings if the word fits here (0 or less: it doesn't).</summary>
        int Fits(char[] g, bool[] au, bool[] du, string w, int row, int col, bool across)
        {
            int dr = across ? 0 : 1, dc = across ? 1 : 0;
            int er = row + dr * (w.Length - 1), ec = col + dc * (w.Length - 1);
            if (er >= N || ec >= N) return 0;
            int br = row - dr, bc = col - dc, ar = er + dr, ac = ec + dc;
            if (br >= 0 && bc >= 0 && g[br * N + bc] != '\0') return 0;   // square before the word must be empty
            if (ar < N && ac < N && g[ar * N + ac] != '\0') return 0;      // and the square after it
            int cross = 0;
            for (int k = 0; k < w.Length; k++)
            {
                int r = row + dr * k, c = col + dc * k, i = r * N + c;
                if (g[i] != '\0')
                {
                    if (g[i] != w[k] || (across ? au[i] : du[i])) return 0;
                    cross++;
                }
                else
                {
                    // An empty square: nothing may touch it from the sides (that would make a stray word).
                    if (across) { if ((r > 0 && g[i - N] != '\0') || (r < N - 1 && g[i + N] != '\0')) return 0; }
                    else { if ((c > 0 && g[i - 1] != '\0') || (c < N - 1 && g[i + 1] != '\0')) return 0; }
                }
            }
            return cross == w.Length ? 0 : cross;
        }

        void Put(char[] g, bool[] au, bool[] du, List<Placed> placed, HashSet<string> used, string w, int row, int col, bool across)
        {
            for (int k = 0; k < w.Length; k++)
            {
                int i = (row + (across ? 0 : k)) * N + col + (across ? k : 0);
                g[i] = w[k]; if (across) au[i] = true; else du[i] = true;
            }
            placed.Add(new Placed { Word = w, Row = row, Col = col, Across = across }); used.Add(w);
        }

        /// <summary>Centres the words on the grid, numbers the squares and builds the clue list.</summary>
        void Finish(List<Placed> set)
        {
            int minR = set.Min(p => p.Row), minC = set.Min(p => p.Col);
            int maxR = set.Max(p => p.Row + (p.Across ? 0 : p.Word.Length - 1)), maxC = set.Max(p => p.Col + (p.Across ? p.Word.Length - 1 : 0));
            int shiftR = (N - 1 - maxR - minR) / 2, shiftC = (N - 1 - maxC - minC) / 2;
            Solution = new char[N * N]; Cells = new char[N * N]; Numbers = new int[N * N];
            var starts = new Dictionary<int, List<Placed>>();
            foreach (var p0 in set)
            {
                var p = p0; p.Row += shiftR; p.Col += shiftC;
                int start = p.Row * N + p.Col;
                for (int k = 0; k < p.Word.Length; k++) Solution[start + (p.Across ? k : k * N)] = p.Word[k];
                if (!starts.ContainsKey(start)) starts[start] = new List<Placed>();
                starts[start].Add(p);
            }
            int num = 0;
            foreach (var start in starts.Keys.OrderBy(x => x))
            {
                Numbers[start] = ++num;
                foreach (var p in starts[start])
                    Entries.Add(new Entry
                    {
                        Number = num, Across = p.Across, Answer = p.Word, Clue = WordData.Clues[p.Word],
                        Cells = Enumerable.Range(0, p.Word.Length).Select(k => start + (p.Across ? k : k * N)).ToArray()
                    });
            }
            Entries = Entries.OrderBy(e => e.Across ? 0 : 1).ThenBy(e => e.Number).ToList();
            var e0 = Entries[0]; Cursor = e0.Cells[0]; Across = e0.Across;
        }

        public bool IsLetter(int i) { return i >= 0 && i < Solution.Length && Solution[i] != '\0'; }

        /// <summary>The word the cursor is in, in the current direction (or the other one if there's none).</summary>
        public Entry Current
        {
            get
            {
                return Entries.FirstOrDefault(e => e.Across == Across && e.Cells.Contains(Cursor))
                    ?? Entries.FirstOrDefault(e => e.Cells.Contains(Cursor));
            }
        }

        /// <summary>Tap a square: pick it; tapping the picked square again switches across/down.</summary>
        public void Tap(int i)
        {
            if (!IsLetter(i)) return;
            bool hasA = Entries.Any(e => e.Across && e.Cells.Contains(i)), hasD = Entries.Any(e => !e.Across && e.Cells.Contains(i));
            if (i == Cursor && hasA && hasD) Across = !Across;
            else { Cursor = i; if (Across && !hasA) Across = false; else if (!Across && !hasD) Across = true; }
        }

        /// <summary>Picks a clue: its first empty square (or its first square if it's full).</summary>
        public void Pick(Entry e)
        {
            Across = e.Across;
            var empty = e.Cells.Where(c => Cells[c] == '\0').ToList();
            Cursor = empty.Count > 0 ? empty[0] : e.Cells[0];
        }

        /// <summary>Types a letter in the cursor square, then moves to the word's next empty square.
        /// Finishing a word jumps to the next word with an empty square; retyping a full word just steps along it.</summary>
        public void Type(char ch)
        {
            if (!char.IsLetter(ch)) return;
            var e = Current; if (e == null) return;
            Across = e.Across;
            bool wasFull = e.Cells.All(c => Cells[c] != '\0');
            if (!Revealed.Contains(Cursor)) Cells[Cursor] = char.ToUpperInvariant(ch);
            int k = Array.IndexOf(e.Cells, Cursor);
            if (wasFull) { if (k + 1 < e.Cells.Length) Cursor = e.Cells[k + 1]; return; }
            for (int j = k + 1; j < e.Cells.Length; j++) if (Cells[e.Cells[j]] == '\0') { Cursor = e.Cells[j]; return; }
            var gap = e.Cells.Where(c => Cells[c] == '\0').ToList();
            if (gap.Count > 0) { Cursor = gap[0]; return; }
            NextWord(e);
        }

        /// <summary>Moves to the next word (in clue order) that still has an empty square.</summary>
        public void NextWord(Entry from = null)
        {
            from = from ?? Current;
            int at = Entries.IndexOf(from);
            for (int s = 1; s <= Entries.Count; s++)
            {
                var e = Entries[(at + s) % Entries.Count];
                if (e.Cells.Any(c => Cells[c] == '\0')) { Pick(e); return; }
            }
        }

        public void PrevWord()
        {
            int at = Entries.IndexOf(Current);
            Pick(Entries[(at - 1 + Entries.Count) % Entries.Count]);
        }

        /// <summary>Delete: clears the cursor square, or if it's empty, steps back and clears that one.</summary>
        public void Back()
        {
            var e = Current; if (e == null) return;
            if (Cells[Cursor] != '\0' && !Revealed.Contains(Cursor)) { Cells[Cursor] = '\0'; return; }
            int k = Array.IndexOf(e.Cells, Cursor);
            if (k > 0) { Cursor = e.Cells[k - 1]; if (!Revealed.Contains(Cursor)) Cells[Cursor] = '\0'; }
        }

        public bool IsSolved()
        {
            for (int i = 0; i < Solution.Length; i++) if (Solution[i] != '\0' && Cells[i] != Solution[i]) return false;
            return true;
        }

        /// <summary>Hint: fills in one square, in the current word if it has a wrong or empty one.</summary>
        public int[] Hint()
        {
            var e = Current;
            var order = (e != null ? e.Cells : new int[0]).Concat(Enumerable.Range(0, Solution.Length));
            foreach (int i in order)
                if (IsLetter(i) && Cells[i] != Solution[i])
                {
                    Cells[i] = Solution[i]; Revealed.Add(i);
                    if (i == Cursor && e != null) { var gap = e.Cells.Where(c => Cells[c] == '\0').ToList(); if (gap.Count > 0) Cursor = gap[0]; }
                    return new[] { i };
                }
            return new int[0];
        }

        public void Reset()
        {
            for (int i = 0; i < Cells.Length; i++) if (!Revealed.Contains(i)) Cells[i] = '\0';
            Pick(Entries[0]);
        }
        public int StateOf(int i) { return Cells[i]; }
        public List<int> Wrong() { return Enumerable.Range(0, Solution.Length).Where(i => IsLetter(i) && Cells[i] != '\0' && Cells[i] != Solution[i]).ToList(); }
    }
}
